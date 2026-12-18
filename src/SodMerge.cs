using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace ThreeRealms
{
    internal static partial class ItemWorkshop
    {
        const string SodPackage="DlcMerger-v2.1.iemod";
        const string SodPackageHash="EA7584FD7285330CFAA52CFC217677EF4F8CF8151FDEC666EA8AF199E479DB0E";
        const string SodPending="ThreeRealms-SoD.pending";
        const string SodDebug="DlcMerger/merge.debug";

        internal static bool NeedsSodMerge(ResourceCatalog catalog,ItemDesign d)
        {
            if(d.Game!="BGEE" || d.UseGameText || ResourceCatalog.HomeOverridesText(catalog.Root,catalog.Language))
                return false;
            if(!File.Exists(Path.Combine(catalog.Root,"dlc","sod-dlc.zip")) &&
               !File.Exists(Path.Combine(catalog.Root,"sod-dlc.zip")))return false;
            var game=catalog.CustomDialogPath==null ? catalog : ResourceCatalog.Open(catalog.Root,catalog.Language);
            return !CanReuseText(d,game.Find(d.Template));
        }

        // A merge changes all languages and the KEY, independently of any one item's receipt.
        static void CheckSodState(string root)
        {
            string marker=Path.Combine(root,SodPending);
            if(File.Exists(marker))
                throw new IOException("上次整合《龍矛圍城》尚未完成核對。請先保留現況，依使用說明檢查備份，勿重複安裝。\r\n"+File.ReadAllText(marker));
        }

        internal static string MergeSod(string root,string language,string exe)
        {
            return WithResourceLock(root,path=>MergeSodLocked(path.TrimEnd('\\','/'),language,exe));
        }

        // WeiDU 251 util.ml and reg.c resolve USER_DIRECTORY differently from general save discovery.
        // DLC Merger searches that directory first and renames whichever archive it finds there.
        static bool SameWeiDuHome(string root,string home)
        {
            const string key=@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\User Shell Folders";
            string docs=Registry.GetValue(key,"Personal",null) as string;
            if(String.IsNullOrWhiteSpace(docs) || !Path.IsPathRooted(docs))return false;
            string lua=Path.Combine(root,"engine.lua");
            var match=Regex.Match(File.Exists(lua) ? File.ReadAllText(lua) : "",
                @"engine_name[ \t]+=[ \t]+""(.*)""",RegexOptions.IgnoreCase);
            string folder=match.Success ? match.Groups[1].Value : "Baldur's Gate - Enhanced Edition";
            return GameProfile.ValidFileName(folder) &&
                Path.GetFullPath(Path.Combine(docs,folder)).Equals(home,StringComparison.OrdinalIgnoreCase);
        }

        static string SodSource(string root,string language)
        {
            if(!GameProfile.All.Single(p=>p.Id=="BGEE").IsValidInstall(root) ||
               !File.Exists(Path.Combine(root,"Baldur.exe")) || Directory.GetParent(root)==null ||
               !Regex.IsMatch(language??"",@"\A[a-zA-Z]{2}_[a-zA-Z]{2}\z") ||
               !ResourceCatalog.Languages(root).Contains(language,StringComparer.OrdinalIgnoreCase))
                throw new InvalidDataException("請選擇《柏德之門 1：加強版》的安裝目錄與遊戲語系。");
            CheckSodState(root);
            string home=ResourceCatalog.HomeRoot(root);
            if(home==null || !SameWeiDuHome(root,home) || ResourceCatalog.HomeOverridesText(root,language))
                throw new IOException("無法確認玩家資料夾，或玩家文字表優先於遊戲。請先核對玩家資料夾的文字表。");
            string[] archives=PackedDlc.Find(root,home).ToArray();
            if(archives.Length!=1 || !new[]{Path.Combine(root,"dlc","sod-dlc.zip"),Path.Combine(root,"sod-dlc.zip")}
                .Contains(archives[0],StringComparer.OrdinalIgnoreCase))
                throw new IOException("請核對 DLC 位置。只能自動整合遊戲目錄或 dlc 內唯一的 sod-dlc.zip，玩家資料夾與其他 DLC 會保留原狀。");
            foreach(string name in new[]{"sod-dlc.disabled","dlc/sod-dlc.disabled","chitin.original","DlcMerger",
                "weidu_external/backup/DlcMerger","weidu_external/temp/DlcMerger","sod-dlc","data/sod-dlc"})
            {
                string path=Path.Combine(root,name);
                if(File.Exists(path) || Directory.Exists(path))
                    throw new IOException("找到既有的 "+name+"。請核對之前的安裝與備份，已停止自動整合。");
            }
            string log=Path.Combine(root,"weidu.log");
            if(File.Exists(log) && File.ReadLines(log).Any(l=>l.TrimStart().StartsWith("~",StringComparison.Ordinal)))
                throw new IOException("遊戲已有 WeiDU 模組。《龍矛圍城》必須先整合，請先核對模組順序與備份。");
            // Stock locales also ship loose audio. Check actual overwrite targets, including the 2.7 fix.
            using(var archive=ZipFile.OpenRead(archives[0]))
            {
                foreach(string name in archive.Entries.Where(e=>e.Name.Length>0).Select(e=>e.FullName)
                    .Concat(new[]{"override/ui.menu","override/bgee.lua"}))
                {
                    if(!Regex.IsMatch(name,@"\A(?:characters|override|lang/[^/]+/override)/",RegexOptions.IgnoreCase))continue;
                    string path=Path.Combine(root,name);
                    if(File.Exists(path) || Directory.Exists(path))
                        throw new IOException("找到其他覆寫資源，為避免覆蓋已停止整合。請先核對模組與備份。\r\n"+path);
                }
            }
            foreach(var process in Process.GetProcessesByName("Baldur"))
            using(process)
            {
                if(String.Equals(process.MainModule.FileName,Path.Combine(root,"Baldur.exe"),StringComparison.OrdinalIgnoreCase))
                    throw new IOException("請先關閉這份《柏德之門 1》再整合《龍矛圍城》。");
            }
            return archives[0];
        }

        static string FileHash(string path)
        {
            using(var stream=File.OpenRead(path))
            using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(stream)).Replace("-","");
        }

        static IEnumerable<string> GameFiles(string folder)
        {
            if((File.GetAttributes(folder)&FileAttributes.ReparsePoint)!=0)
                throw new IOException("遊戲內含連結資料夾，無法確保備份完整："+folder);
            foreach(string path in Directory.GetFiles(folder))
            {
                if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)
                    throw new IOException("遊戲內含連結檔案，無法確保備份完整："+path);
                yield return path;
            }
            foreach(string dir in Directory.GetDirectories(folder))
                foreach(string file in GameFiles(dir))yield return file;
        }

        static Dictionary<string,string> BackupGame(string root,string backup,long unpacked)
        {
            string[] files=GameFiles(root).ToArray();
            long space=checked(files.Sum(f=>new FileInfo(f).Length)+2*unpacked);
            if(new DriveInfo(Path.GetPathRoot(root)).AvailableFreeSpace<space)
                throw new IOException("備份與整合需要約 "+Math.Ceiling(space/1073741824.0)+" GB 可用空間。請先釋出空間。");
            string staging=backup+".partial";
            if(Directory.Exists(staging) || Directory.Exists(backup))throw new IOException("備份位置已被使用。");
            Directory.CreateDirectory(staging);
            try
            {
                var verified=CopyAndVerify(root,staging,files);
                Directory.Move(staging,backup);
                return verified;
            }
            catch(Exception ex)
            {
                if(!(ex is IOException) && !(ex is UnauthorizedAccessException))throw;
                throw new IOException("備份未完成，尚未整合遊戲。請勿使用這份暫存備份還原：\r\n"+staging+"\r\n"+ex.Message,ex);
            }
        }

        static Dictionary<string,string> CopyAndVerify(string root,string staging,string[] files)
        {
            var hashes=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            foreach(string file in files)
            {
                string dest=Path.Combine(staging,file.Substring(root.Length+1));
                Directory.CreateDirectory(Path.GetDirectoryName(dest));
                File.Copy(file,dest,false);
                hashes.Add(file,FileHash(dest));
            }
            string[] current=GameFiles(root).ToArray();
            if(current.Length!=hashes.Count || current.Any(f=>!hashes.ContainsKey(f) || hashes[f]!=FileHash(f)))
                throw new IOException("遊戲內容與備份不一致，請等更新完成再重試。");
            return hashes;
        }

        // Use the upstream component for SoD only. --yes would also select unrelated components.
        static void RunSodMerge(string root,string language,string exe)
        {
            var start=new ProcessStartInfo {
                FileName=Path.GetFullPath(exe),WorkingDirectory=root,UseShellExecute=false,CreateNoWindow=true,
                RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,
                Arguments="DlcMerger/DlcMerger.tp2 --noautoupdate --no-exit-pause --skip-at-view --use-lang "+
                    language+" --language 0 --force-install 1 --log "+SodDebug};
            using(var proc=Process.Start(start))
            {
                proc.BeginOutputReadLine();proc.BeginErrorReadLine();
                proc.StandardInput.Close();
                proc.WaitForExit();
                string debug=Path.Combine(root,SodDebug),log=Path.Combine(root,"weidu.log");
                if(proc.ExitCode!=0 || !File.Exists(debug) || HasFatalWeiDUError(debug) || !File.Exists(log) ||
                    Regex.IsMatch(ReadWeiDUDebug(debug),@"(?im)^(?:WARNING: Could not patch |.*language selection fix could not be applied)") ||
                    !File.Exists(Path.Combine(root,"weidu_external","backup","DlcMerger","1","UNINSTALL.1")) ||
                    !File.ReadLines(log).Any(line=>Regex.IsMatch(line,@"^\s*~DLCMERGER[\\/]DLCMERGER\.TP2~\s+#0\s+#1(?:\s|$)",RegexOptions.IgnoreCase)))
                    throw new IOException("DLC Merger 未完成整合。請檢視 "+debug);
            }
        }

        static string MergeSodLocked(string root,string language,string exe)
        {
            string zip=SodSource(root,language);
            CheckWeiDU(root,language,exe);
            CheckTextTablesWritable(root,language);
            string packagePath=Path.GetFullPath(Path.Combine(Path.GetDirectoryName(exe),"..",SodPackage));
            if(!File.Exists(packagePath))throw new FileNotFoundException("缺少 tools 中的 "+SodPackage+"。請重新完整解壓修改器。");
            byte[] package=ResourceCatalog.ReadFile(packagePath,1024*1024);
            if(Digest(package)!=SodPackageHash)
                throw new InvalidDataException("隨附的 DLC Merger 2.1 未通過完整性檢查。請重新完整解壓修改器。");

            string translation="lang/"+language+"/dialog.tlk";
            string originalText;
            long size;
            using(var dlc=new PackedDlc(zip))
            {
                if(!dlc.Contains("mod.key") || !dlc.Contains(translation))
                    throw new InvalidDataException("《龍矛圍城》缺少索引或 "+language+" 文字表。請核對已安裝的 DLC 與語系。");
                originalText=Digest(dlc.Read(translation,256*1024*1024));
            }
            using(var archive=ZipFile.OpenRead(zip))
            {
                foreach(var entry in archive.Entries)
                    if(!Regex.IsMatch(entry.FullName,@"\A(?:mod\.key|(?:characters|data|lang|movies|music|override)/[A-Za-z0-9_./ -]*)\z",RegexOptions.IgnoreCase) ||
                        entry.FullName.TrimEnd('/').Split('/').Any(segment=>!GameProfile.ValidFileName(segment)))
                        throw new InvalidDataException("《龍矛圍城》封包內容不符，無法自動整合。");
                size=archive.Entries.Sum(e=>e.Length);
            }
            var before=ResourceCatalog.Open(root,language);
            var controls=new[]{"SW1H01","BDBOW01"}.Select(before.Find).ToArray();
            if(controls.Any(i=>i==null))throw new IOException("無法核對主程式與《龍矛圍城》的物品資源。請先檢查遊戲安裝。");

            string backup=root+".pre-SoD-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N").Substring(0,6);
            string marker=Path.Combine(root,SodPending);
            var hashes=BackupGame(root,backup,size);
            if(SodSource(root,language)!=zip)throw new IOException("DLC 位置已變更，請重新載入。");
            CheckWeiDU(root,language,exe);
            CheckTextTablesWritable(root,language);
            WriteAtomic(marker,Utf8(backup),null);
            try
            {
                using(var mod=new ZipArchive(new MemoryStream(package),ZipArchiveMode.Read))
                    mod.ExtractToDirectory(root);
                RunSodMerge(root,language,exe);
                string key=Path.Combine(root,"chitin.key");
                if(File.Exists(zip) || FileHash(Path.ChangeExtension(zip,"disabled"))!=hashes[zip] ||
                    FileHash(Path.Combine(root,"chitin.original"))!=hashes[key] || FileHash(key)==hashes[key] ||
                    FileHash(Path.Combine(root,translation))!=originalText || PackedDlc.HasPackedText(root) ||
                    ResourceCatalog.HomeOverridesText(root,language))
                    throw new IOException("整合後的 DLC、資源索引或文字表與預期不同。");
                var after=ResourceCatalog.Open(root,language);
                foreach(var item in controls)
                {
                    var current=after.Find(item.Code);
                    if(current==null || current.Name!=item.Name || current.Description!=item.Description ||
                        !current.CopyData().SequenceEqual(item.CopyData()))
                        throw new IOException("整合後無法核對物品 "+item.Code+"。");
                }
                File.Delete(marker);
                return backup;
            }
            catch(Exception ex)
            {
                throw new IOException(ex.Message+"\r\n整合未通過核對，已停止套用。請保留現況與完整備份：\r\n"+backup,ex);
            }
        }
    }
}
