using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Threading;
using System.Xml;
using System.Xml.Linq;

namespace ThreeRealms
{
    internal sealed class ItemDesign
    {
        public string Game, Code, Template, Name, Description, Story, TemplateNotes, OriginalDigest;
        public byte[] Data;
        internal bool UseGameText;
        public override string ToString() { return Name + "  [" + Code + "]"; }

        public static ItemDesign FromItem(string game, ItemInfo item)
        {
            var design=new ItemDesign {Game=game, Code="Z7"+Guid.NewGuid().ToString("N").Substring(0,6).ToUpperInvariant(),
                Template=item.Code, Name=item.Name, Description=item.Description, Data=item.CopyData()};
            design.EnableBackpackPickup();
            return design;
        }
        public ItemDesign Copy()
        {
            var copy=(ItemDesign)MemberwiseClone();
            copy.Data=(byte[])Data.Clone();
            return copy;
        }
        public ItemInfo Inspect() { return new ItemInfo(Code,Data,"",false,null,Name); }
        internal bool NeedsBackpackFlag
        {
            get
            {
                uint flags=ItemBytes.U32(Data,0x18);
                if((flags & (Inventory.MovableFlag | 1u))!=0 ||
                    String.IsNullOrWhiteSpace(Encoding.ASCII.GetString(Data,0x3a,8).Split('\0')[0]))return false;
                int type=ItemBytes.U16(Data,0x1c);
                // Regular equipment, ammunition and usable items can be picked up as new designs.
                // Preserve the restrictions for keys, critical items, gold, containers and internal resources.
                return (type>=1 && type<=0x20 && type!=8 && type!=0x1c) ||
                    type==0x22 || type==0x23 || type==0x29 || type==0x2c ||
                    type==0x2f || type==0x31 || type==0x35 || type==0x39 ||
                    (type>=0x3c && type<=0x43) || type==0x45 || type==0x46 || type==0x48 || type==0x49;
            }
        }

        internal bool EnableBackpackPickup()
        {
            if(!NeedsBackpackFlag)return false;
            ItemBytes.PutU32(Data,0x18,ItemBytes.U32(Data,0x18)|Inventory.MovableFlag);
            return true;
        }

        internal bool MatchesInstalled(ItemInfo item)
        {
            if(item==null || !String.Equals(Code,item.Code,StringComparison.OrdinalIgnoreCase) ||
                (UseGameText ? !item.HasDisplayName : Name.Trim()!=item.Name || !SameDescription(Description,item.Description)))return false;
            byte[] actual=item.CopyData();
            if(Data.Length!=actual.Length)return false;
            foreach(int offset in new[]{8,12,0x50,0x54})
                Buffer.BlockCopy(Data,offset,actual,offset,4);
            return Data.SequenceEqual(actual);
        }
        internal void ImportTemplateStory(string description)
        {
            ItemStoryText.Split(description, out Story, out TemplateNotes, Inspect().IsDesignWeapon);
        }
        internal static bool SameDescription(string a,string b)
        {
            return (a??"").Replace("\r\n","\n").Replace('\r','\n')==(b??"").Replace("\r\n","\n").Replace('\r','\n');
        }
    }

    internal static partial class ItemWorkshop
    {
        static readonly int[] TextReferences={8,12,0x50,0x54};

        internal static string DesignsRoot(string game)
        {
            CheckGame(game);
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"物品設計",game);
        }
        static void CheckGame(string game)
        {
            if (game!="BGEE" && game!="BG2EE" && game!="IWDEE") throw new InvalidDataException("無效的遊戲識別。");
        }
        static void Validate(ItemDesign d)
        {
            CheckGame(d.Game);
            if ((d.Story ?? "").Length > 100000 || (d.TemplateNotes ?? "").Length > 100000 || (d.Description ?? "").Length > 100000)
                throw new InvalidDataException("自訂故事與功能說明合計最多 100,000 字元，請縮短故事後再儲存。");
            if (!Regex.IsMatch(d.Code ?? "",@"\AZ7[A-F0-9]{6}\z") || String.IsNullOrWhiteSpace(d.Name) || d.Data == null ||
                d.Data.Length > 16*1024*1024 || d.Name.Length > 1024 ||
                d.Name.Contains("~~~~~") || (d.Description ?? "").Contains("~~~~~"))
                throw new InvalidDataException("請檢查物品代碼、名稱與敘述。文字不能包含連續五個波浪號。");
            d.Inspect();
        }
        internal static string Digest(byte[] bytes)
        {
            using (var sha=SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");
        }
        private static void WriteAtomic(string target, byte[] bytes, string original, string backups=null)
        {
            string folder=Path.GetDirectoryName(target), temporary=target+"."+Guid.NewGuid().ToString("N")+".tmp";
            Directory.CreateDirectory(folder);
            try
            {
                File.WriteAllBytes(temporary,bytes);
                if (original == null) { File.Move(temporary,target); return; }
                using (var check=File.Open(target, FileMode.Open, FileAccess.Read,FileShare.Read | FileShare.Delete))
                using (var sha=SHA256.Create())
                {
                    if (BitConverter.ToString(sha.ComputeHash(check)).Replace("-","") != original)
                        throw new IOException("資料已被其他程式變更，請重新載入。");
                    string backupDir=backups ?? Path.Combine(folder,"歷次備份");
                    Directory.CreateDirectory(backupDir);
                    File.Replace(temporary,target,Path.Combine(backupDir,Path.GetFileName(target)+"."+Guid.NewGuid().ToString("N")+".bak"));
                }
            }
            finally { if(File.Exists(temporary)) File.Delete(temporary); }
        }
        internal static string Save(string root,ItemDesign d)
        {
            Validate(d);
            var xml=new XElement("Item",new XAttribute("game",d.Game),new XAttribute("code",d.Code),
                new XAttribute("template",d.Template),d.UseGameText ? new XAttribute("useGameText",true) : null,
                new XElement("Name",d.Name),new XElement("Description",d.Description??""),
                d.Story==null ? null : new XElement("Story",d.Story),
                d.TemplateNotes==null ? null : new XElement("TemplateNotes",d.TemplateNotes),
                new XElement("Data",Convert.ToBase64String(d.Data)));
            byte[] data=Encoding.UTF8.GetBytes(xml.ToString());
            string path=Path.Combine(root,d.Code+".xml");
            WriteAtomic(path,data,d.OriginalDigest);
            d.OriginalDigest=Digest(data);
            return path;
        }
        internal static ItemDesign Load(string path,string game)
        {
            return ReadDesignFile(path,game,Path.GetFileNameWithoutExtension(path));
        }
        internal static ItemDesign ReadBackup(string path,string game)
        {
            var naming=Regex.Match(Path.GetFileName(path),@"\A(Z7[A-F0-9]{6})\.xml(?:\.[a-f0-9]{32}\.bak)?\z",RegexOptions.IgnoreCase);
            if(!naming.Success) throw new InvalidDataException("物品備份檔名無法辨認。");
            return ReadDesignFile(path,game,naming.Groups[1].Value);
        }
        static ItemDesign ReadDesignFile(string path,string game,string expectedCode)
        {
            if(new FileInfo(path).Length>24*1024*1024) throw new InvalidDataException("物品設計超出檔案大小上限。");
            byte[] bytes=File.ReadAllBytes(path);
            using (var reader=XmlReader.Create(new MemoryStream(bytes),new XmlReaderSettings { DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null }))
            {
                var xml=XElement.Load(reader);
                if((string)xml.Attribute("game")!=game || !String.Equals((string)xml.Attribute("code"),expectedCode,StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("物品設計與遊戲或檔名不符。");
                var design=new ItemDesign { Game=game,Code=(string)xml.Attribute("code"),Template=(string)xml.Attribute("template"),
                    Name=(string)xml.Element("Name"),Description=(string)xml.Element("Description"),Story=(string)xml.Element("Story"),
                    TemplateNotes=(string)xml.Element("TemplateNotes"),UseGameText=(bool?)xml.Attribute("useGameText")??false,
                    Data=Convert.FromBase64String((string)xml.Element("Data")),OriginalDigest=Digest(bytes)};
                Validate(design);
                return design;
            }
        }
        static string PackageName(ItemDesign d) { return "TR"+d.Code; }
        static byte[] Utf8(string text) { return new UTF8Encoding(false).GetBytes(text); }
        static string PackageText(ItemDesign d, string mod, string requiredPackage, bool replacesItem, bool useGameText)
        {
            string prerequisite=requiredPackage==null ? ""
                : "REQUIRE_COMPONENT ~"+requiredPackage+"/setup-"+requiredPackage+".tp2~ 0 @5\n";
            string guard=replacesItem ? "ACTION_IF NOT FILE_EXISTS ~override/"+d.Code+".itm~ BEGIN FAIL @5 END\n"
                : "ACTION_IF FILE_EXISTS_IN_GAME ~"+d.Code+".itm~ BEGIN FAIL @4 END\n";
            return "BACKUP ~"+mod+"/backup~\nAUTHOR ~Three Realms local editor~\n"+
                "LANGUAGE ~Local~ ~local~ ~"+mod+"/strings.tra~\nBEGIN @0\n"+
                "REQUIRE_PREDICATE GAME_IS ~"+d.Game.ToLowerInvariant()+"~ @3\n"+
                prerequisite+guard+
                "COPY ~"+mod+"/item.itm~ ~override/"+d.Code+".itm~\n"+
                (useGameText ? "" : " SAY NAME1 @1 SAY NAME2 @1 SAY UNIDENTIFIED_DESC @2 SAY DESC @2\n");
        }
        static void WritePackage(string folder,ItemDesign d,string mod,string requiredPackage,bool replacesItem,bool useGameText)
        {
            File.WriteAllBytes(Path.Combine(folder,"setup-"+mod+".tp2"),Utf8(PackageText(d,mod,requiredPackage,replacesItem,useGameText)));
            string text=useGameText ? "" : "@1 = ~~~~~"+d.Name+"~~~~~\n@2 = ~~~~~"+(d.Description??"")+"~~~~~\n";
            string tra="@0 = ~"+d.Code+"~\n"+text+
                "@3 = ~Incorrect game edition.~\n@4 = ~Item resource is already in use.~\n"+
                (replacesItem ? "@5 = ~The original custom item must be installed.~\n" : "");
            File.WriteAllBytes(Path.Combine(folder,"strings.tra"),Utf8(tra));
            File.WriteAllBytes(Path.Combine(folder,"item.itm"),d.Data);
        }
        internal static void Export(string destination,ItemDesign d)
        {
            Validate(d);
            StagePackage(destination,d,PackageName(d),null,false);
        }
        static void StagePackage(string destination,ItemDesign d,string mod,string requiredPackage,bool replacesItem,
            bool useGameText=false,string ownerIdentity=null)
        {
            string target=Path.Combine(destination,mod);
            string temporary=Path.Combine(destination,"."+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temporary);
            try
            {
                WritePackage(temporary,d,mod,requiredPackage,replacesItem,useGameText);
                // Publish the first install with its ownership record. Exported packages
                // and subsequent revisions do not own the original component.
                if(ownerIdentity!=null) WriteAtomic(Path.Combine(temporary,"editor.owner"),Utf8(ownerIdentity),null);
                Directory.Move(temporary,target);
            }
            finally
            {
                if (Directory.Exists(temporary)) {
                    foreach (string name in new[] {"item.itm","strings.tra","setup-"+mod+".tp2","editor.owner"}) File.Delete(Path.Combine(temporary,name));
                    Directory.Delete(temporary);
                }
            }
        }
        internal static bool Apply(string root,string language,ItemDesign d,string exe)
        {
            return WithResourceLock(root,path=>ApplyLocked(path,language,d,exe));
        }
        static T WithResourceLock<T>(string root,Func<string,T> operation)
        {
            root=Path.GetFullPath(root);
            string key=Digest(Utf8(root.TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar).ToUpperInvariant()));
            using(var guard=new Mutex(false,"Local\\ThreeRealmsResources-"+key))
            {
                try { if(!guard.WaitOne(0)) throw new IOException("另一個修改器正在套用這款遊戲的物品。"); }
                catch(AbandonedMutexException) { /* The previous process already exited. Recheck files below. */ }
                try { return operation(root); }
                finally {guard.ReleaseMutex();}
            }
        }
        private static void CopyTextReferences(ItemDesign d,ItemInfo source)
        {
            byte[] bytes=source.CopyData();
            foreach(int offset in TextReferences)ItemBytes.PutU32(d.Data,offset,ItemBytes.U32(bytes,offset));
        }

        private static ItemDesign PrepareLocalDesign(ItemDesign draft,ItemInfo current,ResourceCatalog catalog)
        {
            if(!draft.UseGameText)return draft;
            var source=current ?? catalog.Find(draft.Template);
            if(source==null || !source.HasDisplayName)
                throw new IOException("找不到可沿用的遊戲名稱與說明。請核對已套用物品或原範本。");
            var copy=draft.Copy();
            copy.Name=source.Name;
            copy.Description=source.Description;
            CopyTextReferences(copy,source);
            return copy;
        }

        private static bool CanReuseText(ItemDesign d,ItemInfo template)
        {
            return template!=null && template.HasDisplayName &&
                (d.UseGameText || (template.Name==d.Name && ItemDesign.SameDescription(template.Description,d.Description)));
        }

        private static bool ApplyOriginalTextCopy(string root,string language,ItemDesign d)
        {
            var current=ResourceCatalog.Open(root,language);
            var template=current.Find(d.Template);
            if(!CanReuseText(d,template))
                throw new IOException((ResourceCatalog.HomeOverridesText(root,language)
                    ? "玩家資料夾的 "+language+" 文字表優先於遊戲。請先核對玩家文字表，修改器會保留該檔。"
                    : "目前有未整合的 DLC。自動整合只支援《柏德之門 1》的單一《龍矛圍城》封包。")+
                    "若只需修改數值，可勾選「沿用遊戲名稱與說明」。");
            CopyTextReferences(d,template);
            string records=Path.Combine(root,"ThreeRealms-ItemBackups",d.Code);
            string receipt=Path.Combine(records,"sha256.txt");
            string target=Path.Combine(root,"override",d.Code+".itm");
            string existingReceipt=File.Exists(receipt) ? File.ReadAllText(receipt).Trim() : null;
            string[] signatures=existingReceipt==null ? new string[0] : existingReceipt.Split(' ');
            string existingHash=File.Exists(target) ? Digest(File.ReadAllBytes(target)) : null;
            string desired=Digest(d.Data);
            var visible=current.Find(d.Code);
            if(visible!=null && (!visible.IsLoose || !Path.GetFullPath(visible.Path).Equals(Path.GetFullPath(target),StringComparison.OrdinalIgnoreCase)))
                throw new IOException("物品代碼已被其他來源使用，請從範本另建一件設計。");
            if(existingReceipt==null && existingHash!=null)
                throw new IOException("此代碼已被其他物品使用，請另建一件設計。");
            if(existingReceipt!=null && !signatures.Contains(existingHash ?? "NEW"))
                throw new IOException("已套用物品與部署紀錄不同，請先檢查該物品的備份。");
            if(existingHash==desired && signatures.Contains(desired))return false;
            // Both the pre-write and post-write hashes are valid until the item replacement
            // commits, so an interrupted install can be retried without taking ownership
            // of an unrelated replacement.
            Directory.CreateDirectory(records);
            byte[] pending=Utf8((existingHash??"NEW")+" "+desired);
            WriteAtomic(receipt,pending,existingReceipt==null ? null : Digest(File.ReadAllBytes(receipt)));
            WriteAtomic(target,d.Data,existingHash,records);
            WriteAtomic(receipt,Utf8(desired),Digest(pending));
            return true;
        }
        private static bool ApplyLocked(string root,string language,ItemDesign d,string exe)
        {
            Validate(d);
            if(!GameProfile.All.Single(profile=>profile.Id==d.Game).IsValidInstall(root)) throw new InvalidDataException("物品設計與遊戲安裝版本不符。");
            language=ResourceCatalog.Languages(root).FirstOrDefault(name=>name.Equals((language??"").Trim(),StringComparison.OrdinalIgnoreCase));
            if(language==null || !Regex.IsMatch(language,@"\A[A-Za-z0-9_]+\z")) throw new InvalidDataException("請先載入此安裝的遊戲語系。");
            if(d.Game=="BGEE") CheckSodState(root);
            if(ResourceCatalog.HomeOverridesText(root,language) || PackedDlc.HasPackedText(root)) return ApplyOriginalTextCopy(root,language,d.Copy());

            string originalMod=PackageName(d);
            string target=Path.Combine(root,originalMod);
            string pendingFile=Path.Combine(target,"editor.pending");
            string owner=Path.Combine(target,"editor.owner"), identity=d.Game+" "+d.Code;
            bool resumed=false;
            if(File.Exists(pendingFile))
            {
                var pending=InstallPlan.Load(pendingFile,originalMod);
                RecoverFailedTextWrite(root,language,d.Code,exe,pending);
                if(!IsComponentInstalled(root,pending.Mod) && PreviousInstallationMatches(root,d.Code,pending) &&
                   (pending.UseGameText!=d.UseGameText || PendingDesignChanged(root,language,d,pending)))
                    File.Delete(pendingFile);
                else
                {
                    CompleteInstallation(root,language,d.Code,exe,pendingFile,pending);
                    resumed=true;
                }
            }

            var catalog=ResourceCatalog.Open(root,language);
            var current=ReadInstalled(root,catalog,d.Code);
            var deployment=PrepareLocalDesign(d,current,catalog);
            string payload=PayloadHash(deployment.Data,deployment.Name,deployment.Description);
            string previousHash=current==null ? null : Digest(current.CopyData());
            bool update=IsComponentInstalled(root,originalMod);
            if(update)
            {
                if(current==null || previousHash!=ReadReceipt(root,ActiveRevision(root,originalMod)))
                    throw new IOException("已套用的物品與安裝紀錄不符，請先檢查遊戲覆寫檔與備份。");
            }
            else if((current!=null && !HasOriginalTextReceipt(root,d.Code,previousHash)) ||
                    (Directory.Exists(target) && (!File.Exists(owner) || File.ReadAllText(owner)!=identity)))
                throw new IOException("這個物品代碼或模組資料夾已被使用，請核對安裝紀錄。");
            if(current!=null && payload==PayloadHash(current.CopyData(),current.Name,current.Description))
                return resumed;

            CheckWeiDU(root,language,exe);
            if(!d.UseGameText)CheckTextTablesWritable(root,language);
            // A fresh component updates the same resource without WeiDU replaying other installed components.
            string mod=update ? originalMod+"U"+Guid.NewGuid().ToString("N").Substring(0,16).ToUpperInvariant() : originalMod;
            if(update || !Directory.Exists(target))
                StagePackage(root,deployment,mod,update ? originalMod : null,current!=null,d.UseGameText,update ? null : identity);
            else
                WritePackage(target,deployment,originalMod,null,current!=null,d.UseGameText);
            var plan=new InstallPlan(mod,previousHash,payload,PackageHash(root,mod),language,d.UseGameText);
            WriteAtomic(pendingFile,Utf8(plan.ToString()),null);
            CompleteInstallation(root,language,d.Code,exe,pendingFile,plan);
            return true;
        }

        private static bool PendingDesignChanged(string root,string language,ItemDesign draft,InstallPlan pending)
        {
            if(!draft.UseGameText)return pending.Payload!=PayloadHash(draft.Data,draft.Name,draft.Description);
            var catalog=ResourceCatalog.Open(root,language);
            var deployment=PrepareLocalDesign(draft,ReadInstalled(root,catalog,draft.Code),catalog);
            return pending.Payload!=PayloadHash(deployment.Data,deployment.Name,deployment.Description);
        }

        private static void CheckWeiDU(string root,string language,string exe)
        {
            if(!File.Exists(exe) || Digest(File.ReadAllBytes(exe))!="0D17E26E3F3EF5B36796EB0EE8AE73CB851D8B62C9702C2E224DA2945CAAFB75")
                throw new InvalidDataException("找不到隨附的 WeiDU 251.00，或執行檔未通過完整性檢查。");
            string cfg=Path.Combine(root,"weidu.conf");
            if(File.Exists(cfg))
            {
                var match=Regex.Match(File.ReadAllText(cfg),@"(?im)^\s*lang_dir\s*=\s*([^\s;#]+)");
                if(match.Success && !match.Groups[1].Value.Equals(language,StringComparison.OrdinalIgnoreCase))
                    throw new IOException("WeiDU 語系是 "+match.Groups[1].Value+"。請在圖鑑切換至相同語系再套用。");
            }
        }

        private static string ReceiptPath(string root,string mod)
        {
            return Path.Combine(root,mod,"editor.sha256");
        }

        private static string ReadReceipt(string root,string mod)
        {
            if(mod==null)return null;
            string path=ReceiptPath(root,mod);
            return File.Exists(path) ? File.ReadAllText(path).Trim() : null;
        }

        private static bool HasOriginalTextReceipt(string root,string code,string hash)
        {
            string receipt=Path.Combine(root,"ThreeRealms-ItemBackups",code,"sha256.txt");
            return hash!=null && File.Exists(receipt) && File.ReadAllText(receipt).Trim().Split(' ').Contains(hash);
        }

        private static string OverrideItem(string root,string code)
        {
            return Path.Combine(root,"override",code+".itm");
        }

        private static ItemInfo ReadInstalled(string root,string language,string code)
        {
            return ReadInstalled(root,ResourceCatalog.Open(root,language),code);
        }

        private static ItemInfo ReadInstalled(string root,ResourceCatalog catalog,string code)
        {
            string expected=OverrideItem(root,code);
            var item=catalog.Find(code);
            if(item!=null && (!item.IsLoose || !Path.GetFullPath(item.Path).Equals(expected,StringComparison.OrdinalIgnoreCase)))
                throw new IOException("這個物品代碼已被其他資源或語系覆寫使用。");
            if(item==null && File.Exists(expected))
                throw new IOException("遊戲覆寫檔存在，但圖鑑無法讀取這件物品。");
            return item;
        }

        private static IEnumerable<string> InstalledComponents(string root)
        {
            string log=Path.Combine(root,"weidu.log");
            if(!File.Exists(log)) yield break;
            foreach(string line in File.ReadLines(log))
            {
                string mod=EditorComponent(line);
                if(mod!=null)yield return mod;
            }
        }

        private static string EditorComponent(string line)
        {
            var match=Regex.Match(line,@"^\s*~(?:(?<folder>TR[A-F0-9ZU]+)[\\/])?setup-(?<mod>TR[A-F0-9ZU]+)\.tp2~\s+#\d+\s+#0(?:\s|$)",RegexOptions.IgnoreCase);
            if(!match.Success || (match.Groups["folder"].Success &&
                !match.Groups["folder"].Value.Equals(match.Groups["mod"].Value,StringComparison.OrdinalIgnoreCase)))
                return null;
            return match.Groups["mod"].Value.ToUpperInvariant();
        }

        private static bool IsComponentInstalled(string root,string mod)
        {
            return InstalledComponents(root).Contains(mod,StringComparer.OrdinalIgnoreCase);
        }

        private static bool IsRevision(string mod,string originalMod)
        {
            return Regex.IsMatch(mod,@"\A"+Regex.Escape(originalMod)+@"U[A-F0-9]{16}\z");
        }

        private static string ActiveRevision(string root,string originalMod)
        {
            return InstalledComponents(root).LastOrDefault(mod=>mod==originalMod || IsRevision(mod,originalMod));
        }

        private static byte[] WithoutTextReferences(byte[] item)
        {
            byte[] normalized=(byte[])item.Clone();
            foreach(int offset in TextReferences) ItemBytes.PutU32(normalized,offset,0);
            return normalized;
        }

        private static string PayloadHash(byte[] item,string name,string description)
        {
            // WeiDU allocates the four string references. Compare their resolved text instead of the offsets.
            string text=(description??"").Replace("\r\n","\n").Replace('\r','\n');
            return Digest(Utf8(Digest(WithoutTextReferences(item))+Digest(Utf8(name.Trim()))+Digest(Utf8(text))));
        }

        private static string PackageHash(string root,string mod)
        {
            string folder=Path.Combine(root,mod);
            return Digest(Utf8(String.Concat(new[]{"item.itm","strings.tra","setup-"+mod+".tp2"}
                .Select(file=>Digest(File.ReadAllBytes(Path.Combine(folder,file)))))));
        }

        private sealed class InstallPlan
        {
            internal readonly string Mod, Previous, Payload, Package, Language;
            internal readonly bool UseGameText;

            internal InstallPlan(string mod,string previous,string payload,string package,string language,bool useGameText)
            {
                Mod=mod;Previous=previous;Payload=payload;Package=package;Language=language;UseGameText=useGameText;
            }
            public override string ToString()
            {
                string record=String.Join("\n",new[]{Mod,Previous??"NEW",Payload,Package,Language});
                return UseGameText ? record+"\nEXISTING_TEXT" : record;
            }
            internal static InstallPlan Load(string path,string originalMod)
            {
                string[] fields=File.ReadAllLines(path);
                const string sha=@"\A[A-F0-9]{64}\z";
                bool useGameText=fields.Length==6 && fields[5]=="EXISTING_TEXT";
                if((!useGameText && fields.Length!=5) || !Regex.IsMatch(fields[2],sha) || !Regex.IsMatch(fields[3],sha) ||
                   !Regex.IsMatch(fields[4],@"\A[A-Za-z0-9_]+\z") ||
                   !(fields[0]==originalMod && fields[1]=="NEW" ||
                     (fields[0]==originalMod || IsRevision(fields[0],originalMod)) && Regex.IsMatch(fields[1],sha)))
                    throw new InvalidDataException("上次的自製物品安裝紀錄不完整。");
                return new InstallPlan(fields[0],fields[1]=="NEW" ? null : fields[1],fields[2],fields[3],fields[4],useGameText);
            }
        }

        private static bool PreviousInstallationMatches(string root,string code,InstallPlan plan)
        {
            string installed=OverrideItem(root,code);
            string actual=File.Exists(installed) ? Digest(File.ReadAllBytes(installed)) : null;
            if(actual!=plan.Previous)return false;
            string originalMod="TR"+code;
            if(plan.Mod==originalMod)
                return ActiveRevision(root,originalMod)==null &&
                    (actual==null || HasOriginalTextReceipt(root,code,actual));
            return IsComponentInstalled(root,originalMod) &&
                ReadReceipt(root,ActiveRevision(root,originalMod))==actual;
        }

        private static void CheckTextTablesWritable(string root,string language)
        {
            string directory=Path.Combine(root,"lang",language);
            string secondary=Path.Combine(directory,"dialogf.tlk");
            string primary=Path.Combine(directory,"dialog.tlk");
            var tables=File.Exists(secondary) ? new[]{primary,secondary} : new[]{primary};
            foreach(string table in tables)
            {
                try { using(File.Open(table,FileMode.Open,FileAccess.ReadWrite,FileShare.ReadWrite|FileShare.Delete)) {} }
                catch(Exception ex)
                {
                    if(!(ex is IOException) && !(ex is UnauthorizedAccessException))throw;
                    throw new IOException("無法寫入遊戲文字表 "+Path.GetFileName(table)+"。請確認檔案可寫入後再試，或勾選「沿用遊戲名稱與說明」套用物品數值。",ex);
                }
            }
        }

        private static void ValidatePlan(string root,string language,string code,InstallPlan plan)
        {
            if(!String.Equals(plan.Language,language,StringComparison.OrdinalIgnoreCase))
                throw new IOException("上次套用使用 "+plan.Language+" 語系，請先切回該語系完成套用。");
            string owner=Path.Combine(root,"TR"+code,"editor.owner");
            if(!File.Exists(owner) || File.ReadAllText(owner)!=GameProfile.All.Single(p=>p.IsValidInstall(root)).Id+" "+code)
                throw new IOException("無法確認上次套用屬於這款遊戲的物品，請核對安裝紀錄。");
            if(plan.Package!=PackageHash(root,plan.Mod))
                throw new IOException("上次保留的安裝檔已變更，請核對物品備份。");
        }

        private static void ValidateReadOnlyTextPackage(string root,string code,InstallPlan plan)
        {
            string originalMod="TR"+code;
            string requires=plan.Mod==originalMod ? null : originalMod;
            string folder=Path.Combine(root,plan.Mod);
            string game=GameProfile.All.Single(p=>p.IsValidInstall(root)).Id;
            var identity=new ItemDesign {Game=game,Code=code};
            string setup=Path.Combine(folder,"setup-"+plan.Mod+".tp2");
            if(File.ReadAllText(setup)!=PackageText(identity,plan.Mod,requires,plan.Previous!=null,true))
                throw new IOException("沿用遊戲文字的套用檔已變更。請核對安裝紀錄。");

            byte[] item=File.ReadAllBytes(Path.Combine(folder,"item.itm"));
            var table=new DialogTable(Path.Combine(root,"lang",plan.Language,"dialog.tlk"));
            var copy=new ItemInfo(code,item,"",false,table);
            if(!copy.HasDisplayName || plan.Payload!=PayloadHash(item,copy.Name,copy.Description))
                throw new IOException("原先要沿用的遊戲文字已變更。請確認圖鑑與語系後再套用。");
        }

        private static string ReadWeiDUDebug(string path)
        {
            return File.Exists(path) ? File.ReadAllText(path) : "";
        }

        private static bool HasFatalWeiDUError(string debug)
        {
            return Regex.IsMatch(ReadWeiDUDebug(debug),@"(?im)^[ \t]*FATAL ERROR:");
        }

        private static bool BackupRecordEquals(string folder,string file,string expected)
        {
            string path=Path.Combine(folder,file);
            if(!File.Exists(path))return false;
            string actual=File.ReadAllText(path).Replace('\\','/');
            if(expected.Length>0 && actual.EndsWith("\n",StringComparison.Ordinal))
                actual=actual.Substring(0,actual.EndsWith("\r\n",StringComparison.Ordinal) ? actual.Length-2 : actual.Length-1);
            return actual.Equals(expected,StringComparison.OrdinalIgnoreCase);
        }

        private static bool HasRollbackBackup(string root,string code,InstallPlan plan)
        {
            string resource="override/"+code+".itm";
            string backup=Path.Combine(root,plan.Mod,"backup","0");
            string tlkPath="~./lang/"+plan.Language+"/dialog.tlk~";
            if(File.Exists(Path.Combine(root,"lang",plan.Language,"dialogf.tlk")))
                tlkPath+=" ~./lang/"+plan.Language+"/dialogf.tlk~";
            if(!BackupRecordEquals(backup,"TLKPATH.0",tlkPath) ||
                !BackupRecordEquals(backup,"UNINSTALL.0",resource) ||
                !BackupRecordEquals(backup,"MOVE.0","") || !BackupRecordEquals(backup,"OTHER.0","") ||
                File.Exists(Path.Combine(backup,"UNSETSTR.0")) ||
                File.Exists(Path.Combine(backup,"override."+code+".itm")))return false;
            string item=Path.Combine(backup,code+".itm");
            return plan.Previous==null ? !File.Exists(item) && BackupRecordEquals(backup,"MAPPINGS.0","") :
                File.Exists(item) && Digest(File.ReadAllBytes(item))==plan.Previous &&
                BackupRecordEquals(backup,"MAPPINGS.0",resource+"TB#\"SPACE\""+plan.Mod+"/backup/0/"+code+".itm");
        }

        private static void RecoverFailedTextWrite(string root,string language,string code,string exe,InstallPlan plan)
        {
            if(!IsComponentInstalled(root,plan.Mod))return;
            string debug=ReadWeiDUDebug(Path.Combine(root,plan.Mod,"setup.debug"));
            var failure=Regex.Match(debug,@"(?im)^[ \t]*FATAL ERROR:[^\r\n]*[\\/]+lang[\\/]+"+
                Regex.Escape(plan.Language)+@"[\\/]+(dialogf?\.tlk):[ \t]*(?:Permission denied|Access is denied|Sharing violation)");
            if(!failure.Success)return;

            ValidatePlan(root,language,code,plan);
            string originalMod="TR"+code;
            string log=Path.Combine(root,"weidu.log");
            string[] before=File.ReadAllLines(log);
            string lastEntry=before.Last(line=>line.TrimStart().StartsWith("~",StringComparison.Ordinal));
            if(EditorComponent(lastEntry)!=plan.Mod || !HasRollbackBackup(root,code,plan) || ReadReceipt(root,plan.Mod)!=null)
                throw new IOException("上次未能寫入遊戲文字表。無法確認可只復原這一件物品，請核對模組順序與備份。");

            string previous=InstalledComponents(root).LastOrDefault(mod=>mod!=plan.Mod &&
                (mod==originalMod || IsRevision(mod,originalMod)));
            bool validPrevious=plan.Mod==originalMod ? previous==null &&
                (plan.Previous==null || HasOriginalTextReceipt(root,code,plan.Previous)) :
                previous!=null && IsComponentInstalled(root,originalMod) && ReadReceipt(root,previous)==plan.Previous;
            var current=ReadInstalled(root,language,code);
            string package=Path.Combine(root,plan.Mod,"item.itm");
            byte[] item=current==null ? null : current.CopyData();
            if(!validPrevious || item==null || !WithoutTextReferences(item).SequenceEqual(WithoutTextReferences(File.ReadAllBytes(package))))
                throw new IOException("上次套用的物品或前一版本已變更，請核對備份。");

            // Both name fields and both description fields are set in the generated WeiDU package.
            int name=BitConverter.ToInt32(item,8), desc=BitConverter.ToInt32(item,0x50);
            var table=new DialogTable(Path.Combine(root,"lang",language,failure.Groups[1].Value));
            if(name<0 || desc<0 || name!=BitConverter.ToInt32(item,12) || desc!=BitConverter.ToInt32(item,0x54) ||
                (table.ContainsReference(name) && table.ContainsReference(desc)))
                throw new IOException("無法確認上次套用有尚未寫入的文字，請核對遊戲文字表與模組紀錄。");

            CheckWeiDU(root,language,exe);
            // With dialogf.tlk, WeiDU may rewrite both tables even during uninstall.
            if(failure.Groups[1].Value.Equals("dialogf.tlk",StringComparison.OrdinalIgnoreCase))
                CheckTextTablesWritable(root,language);
            if(!before.SequenceEqual(File.ReadAllLines(log)))
                throw new IOException("復原前模組紀錄已變動，請關閉其他安裝程式後重試。");
            RunWeiDU(root,language,plan.Mod,exe,false);
            if(!PreviousInstallationMatches(root,code,plan))
                throw new IOException("解除未完成的套用後，前一版本與備份紀錄不符。");
        }

        private static void CompleteInstallation(string root,string language,string code,string exe,string pendingFile,InstallPlan plan)
        {
            ValidatePlan(root,language,code,plan);
            string originalMod="TR"+code;
            if(!IsComponentInstalled(root,plan.Mod))
            {
                if(!PreviousInstallationMatches(root,code,plan))
                    throw new IOException("上次套用後的遊戲資料與安裝紀錄不一致。");
                CheckWeiDU(root,language,exe);
                if(plan.UseGameText)ValidateReadOnlyTextPackage(root,code,plan);
                else CheckTextTablesWritable(root,language);
                try { RunWeiDU(root,language,plan.Mod,exe,true); }
                catch(IOException)
                {
                    RecoverFailedTextWrite(root,language,code,exe,plan);
                    throw;
                }
            }

            // A finished WeiDU run may precede its receipt if the process stops unexpectedly.
            string applied=ReadReceipt(root,plan.Mod);
            string debug=Path.Combine(root,plan.Mod,"setup.debug");
            if(applied==null && HasFatalWeiDUError(debug))
                throw new IOException("WeiDU 尚未完成上次套用。請檢視 "+debug);
            var current=ReadInstalled(root,language,code);
            if(current==null || ActiveRevision(root,originalMod)!=plan.Mod ||
                plan.Payload!=PayloadHash(current.CopyData(),current.Name,current.Description))
                throw new IOException("套用後讀回的物品與設計不同，請檢查遊戲資源與模組紀錄。");
            string digest=Digest(current.CopyData());
            if(applied!=null && applied!=digest)
                throw new IOException("物品的安裝收據已由其他來源變更。");
            if(applied==null)
                WriteAtomic(ReceiptPath(root,plan.Mod),Utf8(digest),null);
            File.Delete(pendingFile);
        }

        private static void RunWeiDU(string root,string language,string mod,string exe,bool install)
        {
            string logName=install ? "setup.debug" : "setup.recovery.debug";
            string debug=Path.Combine(root,mod,logName);
            string action=install ? "--yes --force-install 0" : "--force-uninstall 0";
            var p=new ProcessStartInfo {
                FileName=Path.GetFullPath(exe),WorkingDirectory=Path.GetFullPath(root),UseShellExecute=false,CreateNoWindow=true,
                RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,
                Arguments=mod+"/setup-"+mod+".tp2 --noautoupdate --no-exit-pause --skip-at-view --use-lang "+language+
                     " --language 0 "+action+" --log "+mod+"/"+logName};
            using (var proc=Process.Start(p)) {
                proc.StandardInput.WriteLine("Q"); proc.StandardInput.Close();
                proc.BeginOutputReadLine(); proc.BeginErrorReadLine(); proc.WaitForExit();
                if(proc.ExitCode!=0 || IsComponentInstalled(root,mod)!=install ||
                    !File.Exists(debug) || HasFatalWeiDUError(debug))
                    throw new IOException("WeiDU 未完成"+(install ? "套用" : "復原")+"。請檢視 "+debug);
            }
        }
    }
}
