using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32;

namespace ThreeRealms
{
    public sealed class GameProfile
    {
        public static readonly GameProfile[] All = {
            new GameProfile("BGEE", "柏德之門 1：加強版", "Baldur's Gate", 0, "228280", "00766"),
            new GameProfile("BG2EE", "柏德之門 2：加強版", "Baldur's Gate II", 1, "257350", "00783"),
            new GameProfile("IWDEE", "冰風之谷：加強版", "Icewind Dale", 2, "321800", "00798")
        };
        public readonly string Id, Title;
        readonly string gameName, appId, beamdogId;
        readonly int mode;
        const string SteamKey = @"SOFTWARE\Valve\Steam";
        internal static readonly string[] Collections = { "save", "mpsave", "bpsave", "mpbpsave", "sodsave", "mpsodsave" };
        static readonly StringComparer IgnoreCase = StringComparer.OrdinalIgnoreCase;

        GameProfile(string id, string title, string name, int mode, string steam, string beamdog)
        {
            Id = id; Title = title; gameName = name; this.mode = mode; appId = steam; beamdogId = beamdog;
        }
        public override string ToString() { return Title; }
        string StandardProfile { get { return gameName + " - Enhanced Edition"; } }
        string StandardInstall { get { return gameName + " Enhanced Edition"; } }

        static IEnumerable<T> SafeRead<T>(Func<IEnumerable<T>> read)
        {
            try { return read().ToArray(); }
            catch (UnauthorizedAccessException) { }
            catch (SecurityException) { }
            catch (IOException) { }
            catch (ArgumentException) { }
            catch (NotSupportedException) { }
            return new T[0];
        }
        internal static IEnumerable<string> Directories(string dir)
        {
            return SafeRead(() => Directory.GetDirectories(dir));
        }
        static string TextFile(string path)
        {
            return SafeRead(() => new[] { File.ReadAllText(path) }).FirstOrDefault() ?? "";
        }
        static string Value(RegistryKey root, string key, string name)
        {
            return SafeRead(() => {
                using (RegistryKey k = root.OpenSubKey(key))
                    return new[] { k == null ? null : k.GetValue(name) as string };
            }).FirstOrDefault();
        }
        static List<string> Paths(IEnumerable<string> values)
        {
            var unique = new HashSet<string>(IgnoreCase);
            var result = new List<string>();
            foreach (string raw in values)
            {
                if (String.IsNullOrWhiteSpace(raw)) continue;
                string value = Environment.ExpandEnvironmentVariables(raw);
                if (!Path.IsPathRooted(value)) continue;
                string path = SafeRead(() => new[] { Path.GetFullPath(value) }).FirstOrDefault();
                if (path == null) continue;
                if (path.Length > Path.GetPathRoot(path).Length) path = path.TrimEnd('\\','/');
                if (unique.Add(path)) result.Add(path);
            }
            return result;
        }
        static List<string> SteamRoots()
        {
            return Paths(new[] {
                Value(Registry.CurrentUser, SteamKey, "SteamPath"), Value(Registry.LocalMachine, SteamKey, "InstallPath"),
                Value(Registry.LocalMachine, @"SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam")
            });
        }
        static List<string> DocumentRoots()
        {
            const string accounts = @"Software\Microsoft\OneDrive\Accounts";
            var roots = new List<string> {
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                Value(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\User Shell Folders", "Personal"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Documents")
            };
            var oneDrives = new List<string>();
            foreach (string key in new[] { "OneDrive", "OneDriveConsumer", "OneDriveCommercial" })
                oneDrives.Add(Environment.GetEnvironmentVariable(key));
            foreach (string account in SafeRead(() => {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(accounts))
                    return k == null ? new string[0] : k.GetSubKeyNames();
            })) oneDrives.Add(Value(Registry.CurrentUser, accounts + "\\" + account, "UserFolder"));
            roots.AddRange(Paths(oneDrives).Select(p => Path.Combine(p, "Documents")));
            return Paths(roots);
        }
        static string GetLuaName(string install)
        {
            if (String.IsNullOrEmpty(install)) return null;
            var match = Regex.Match(TextFile(Path.Combine(install,"engine.lua")), @"(?m)^[ \t]*engine_name[ \t]*=[ \t]*(?:""(?<title>[^""\r\n]+)""|'(?<title>[^'\r\n]+)')[ \t]*(?:--[^\r\n]*)?\r?$");
            string name = match.Success ? match.Groups["title"].Value : null;
            return ValidFileName(name) ? name : null;
        }
        internal static bool ValidFileName(string name)
        {
            if (String.IsNullOrWhiteSpace(name) || name.EndsWith(" ") || name.EndsWith(".")
                || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return false;
            return !Regex.IsMatch(name, @"^(?:CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])(?:\.|$)", RegexOptions.IgnoreCase);
        }
        public bool IsValidInstall(string path)
        {
            if (String.IsNullOrWhiteSpace(path) || IsSteamDownload(path) || !File.Exists(Path.Combine(path, "chitin.key"))) return false;
            string luaPath = Path.Combine(path, "engine.lua");
            if (File.Exists(luaPath))
            {
                Match match = Regex.Match(TextFile(luaPath), @"(?m)^\s*engine_mode\s*=\s*(\d+)\s*(?:--[^\r\n]*)?\r?$");
                if (match.Success) return match.Groups[1].Value == mode.ToString(CultureInfo.InvariantCulture);
            }
            // Some older EE releases predate engine.lua. A matching Steam app id AND EE language data identify these.
            return TextFile(Path.Combine(path, "steam_appid.txt")).Trim() == appId
                && File.Exists(Path.Combine(path, "lang", "en_US", "dialog.tlk"));
        }
        internal static bool IsSteamDownload(string path)
        {
            var location=new DirectoryInfo(Path.GetFullPath(path));
            for(var dir=location;dir!=null && dir.Parent!=null;dir=dir.Parent)
                if(IgnoreCase.Equals(dir.Name,"downloading") && IgnoreCase.Equals(dir.Parent.Name,"steamapps")) return true;
            return false;
        }
        public List<string> FindInstalls()
        {
            var candidates = new List<string>();
            var libraries = new List<string>();
            foreach (string steam in SteamRoots())
            {
                libraries.Add(steam);
                string vdf = TextFile(Path.Combine(steam, "steamapps", "libraryfolders.vdf"));
                foreach (Match m in Regex.Matches(vdf, @"(?im)^\s*""(?:path|\d+)""\s*""([^""]+)"""))
                    libraries.Add(m.Groups[1].Value.Replace(@"\\", @"\"));
            }
            foreach (string lib in Paths(libraries))
            {
                string apps = Path.Combine(lib, "steamapps");
                Match m = Regex.Match(TextFile(Path.Combine(apps, "appmanifest_" + appId + ".acf")), @"(?i)""installdir""\s*""([^""]+)""");
                if (m.Success && ValidFileName(m.Groups[1].Value)) candidates.Add(Path.Combine(apps, "common", m.Groups[1].Value));
                candidates.Add(Path.Combine(apps, "common", StandardInstall));
            }
            // GOG Galaxy and standalone installers both normally register the install location.
            foreach (RegistryKey hive in new[] { Registry.CurrentUser, Registry.LocalMachine })
            foreach (string prefix in new[] { @"SOFTWARE\", @"SOFTWARE\WOW6432Node\" })
            {
                string subkey = prefix + @"Microsoft\Windows\CurrentVersion\Uninstall";
                foreach (string path in SafeRead(() => {
                    var matches = new List<string>();
                    using (RegistryKey uninstall = hive.OpenSubKey(subkey))
                    {
                        if (uninstall != null) foreach (string product in uninstall.GetSubKeyNames())
                            using (RegistryKey item = uninstall.OpenSubKey(product))
                            {
                                if (item == null) continue;
                                string name = item.GetValue("DisplayName") as string;
                                if (name != null && name.IndexOf(gameName, StringComparison.OrdinalIgnoreCase) >= 0)
                                    matches.Add(item.GetValue("InstallLocation") as string);
                            }
                    }
                    return matches;
                })) candidates.Add(path);
            }
            candidates.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Beamdog Library", beamdogId));
            foreach (string pf in Paths(new[] {Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                                                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)}))
            {
                candidates.Add(Path.Combine(pf, "Beamdog", "Games", beamdogId));
                candidates.Add(Path.Combine(pf, StandardInstall, "Data", beamdogId));
                candidates.Add(Path.Combine(pf, "GOG Galaxy", "Games", StandardInstall));
            }
            return Paths(candidates).Where(IsValidInstall).ToList();
        }
        public List<string> FindSaveRoots(string install)
        {
            string configured = GetLuaName(install);
            var result = new List<string>();
            foreach (string docs in DocumentRoots())
            foreach (string name in new[] { configured, StandardProfile }.Where(s => !String.IsNullOrEmpty(s)).Distinct(IgnoreCase))
            foreach (string collection in Collections)
                result.Add(Path.Combine(docs, name, collection));
            foreach (string steam in SteamRoots())
                foreach (string user in Directories(Path.Combine(steam, "userdata")))
                    result.Add(Path.Combine(user, appId, "remote"));
            return Paths(result);
        }
        public string DefaultLocalSaveRoot(string install, string cloudPath)
        {
            string collection = "save";
            if (!String.IsNullOrEmpty(cloudPath))
                collection = CollectionOfArchive(cloudPath) ?? "save";
            return Path.Combine(DocumentRoots().First(), GetLuaName(install) ?? StandardProfile, collection);
        }
        internal static string CollectionOfArchive(string path)
        {
            string file = Path.GetFileNameWithoutExtension(path);
            return Collections.FirstOrDefault(c => file.StartsWith(c + "_", StringComparison.OrdinalIgnoreCase));
        }
        public bool IsKnownOtherRoot(string path)
        {
            string full = Paths(new[] { path }).FirstOrDefault();
            if (full == null) return false;
            for (var dir = new DirectoryInfo(full); dir != null; dir = dir.Parent)
            {
                foreach (GameProfile other in All)
                    if (other != this && (IgnoreCase.Equals(dir.Name, other.StandardProfile)
                        || IgnoreCase.Equals(dir.Name, other.StandardInstall)
                        || (IgnoreCase.Equals(dir.Name, other.appId) && dir.Parent != null && dir.Parent.Parent != null
                            && IgnoreCase.Equals(dir.Parent.Parent.Name, "userdata"))))
                        return true;
                if (File.Exists(Path.Combine(dir.FullName, "engine.lua")) && All.Any(other => other != this && other.IsValidInstall(dir.FullName)))
                    return true;
                if (IgnoreCase.Equals(dir.Name, "Planescape Torment - Enhanced Edition") || IgnoreCase.Equals(dir.Name, "Icewind Dale II"))
                    return true;
                if (IgnoreCase.Equals(dir.Name, "466300") && dir.Parent != null && dir.Parent.Parent != null
                    && IgnoreCase.Equals(dir.Parent.Parent.Name, "userdata")) return true;
                if (!File.Exists(Path.Combine(dir.FullName, "engine.lua")) && File.Exists(Path.Combine(dir.FullName, "chitin.key"))
                    && File.Exists(Path.Combine(dir.FullName, "dialog.tlk")) && !Directory.Exists(Path.Combine(dir.FullName, "lang")))
                    return true;
            }
            return false;
        }
        public static List<Slot> DiscoverSlots(IEnumerable<string> roots)
        {
            var found = new Dictionary<string,Slot>(IgnoreCase);
            foreach (string root in Paths(roots ?? new string[0]))
            {
                if (File.Exists(root))
                {
                    if (IgnoreCase.Equals(Path.GetFileName(root), "BALDUR.GAM") || IgnoreCase.Equals(Path.GetExtension(root), ".cloud"))
                        AddSlot(found, root);
                    continue;
                }
                if (!Directory.Exists(root)) continue;
                ScanCollection(root, found);
                foreach (string collection in Collections)
                {
                    string nested = Path.Combine(root, collection);
                    if (Directory.Exists(nested)) ScanCollection(nested, found);
                }
            }
            return found.Values.OrderByDescending(s => s.SavedAt).ThenBy(s => s.GamPath, IgnoreCase).ToList();
        }
        static void ScanCollection(string root, Dictionary<string,Slot> found)
        {
            AddSlot(found, Path.Combine(root, "BALDUR.GAM"));
            foreach (string dir in Directories(root))
                if (!Path.GetFileName(dir).StartsWith(".", StringComparison.Ordinal))
                    AddSlot(found, Path.Combine(dir, "BALDUR.GAM"));
            foreach (string cloud in SafeRead(() => Directory.GetFiles(root, "*.cloud")))
                if (CollectionOfArchive(cloud) != null) AddSlot(found, cloud);
        }
        static void AddSlot(Dictionary<string,Slot> found, string path)
        {
            if (found.ContainsKey(path)) return;
            try
            {
                var info = new FileInfo(path);
                if (!info.Exists) return;
                Slot slot = Slot.ReadIfSupported(info);
                if (slot != null) found.Add(path, slot);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (InvalidDataException) { }
            catch (NotSupportedException) { }
        }
    }

    public sealed class Slot
    {
        public readonly string GamPath, Label;
        public readonly DateTime Modified, SavedAt;
        public readonly int PartySize;
        public readonly long Length;
        public readonly bool IsCloud;
        const long MaxGam = 256L * 1024 * 1024;
        const long MaxArchiveContents = 1024L * 1024 * 1024;
        static readonly Dictionary<string,Slot> checkedHeaders = new Dictionary<string,Slot>(StringComparer.OrdinalIgnoreCase);
        private Slot(FileInfo info, DateTime savedAt, int partySize, string publishedPath = null)
        {
            GamPath = publishedPath ?? info.FullName;
            Modified = info.LastWriteTime;
            SavedAt = savedAt;
            PartySize = partySize;
            Length = info.Length;
            IsCloud = IsArchive(info.Name);
            var directory = new DirectoryInfo(Path.GetDirectoryName(GamPath));
            string collection = directory.Parent == null ? "" : directory.Parent.Name;
            Label = IsCloud ? Path.GetFileNameWithoutExtension(info.Name) + " 〔Steam 雲端副本〕"
                : directory.Name + (GameProfile.Collections.Contains(collection, StringComparer.OrdinalIgnoreCase)
                  && !String.Equals(collection, "save", StringComparison.OrdinalIgnoreCase) ? " 〔" + collection + "〕" : "");
        }
        public override string ToString() { return Label; }
        static bool IsArchive(string path) { return String.Equals(Path.GetExtension(path), ".cloud", StringComparison.OrdinalIgnoreCase); }
        static DateTime SavedTime(FileInfo info)
        {
            // The editor rewrites GAM when editing the party. The area archive
            // retains the time of the full game save.
            if (!IsArchive(info.Name))
            {
                var archive = new FileInfo(Path.Combine(info.DirectoryName, "BALDUR.SAV"));
                if (archive.Exists) return archive.LastWriteTime;
            }
            return info.LastWriteTime;
        }
        static int PartySizeFromHeader(byte[] data)
        {
            if (data == null || data.Length < 0xB4) return 0;
            string sig = Encoding.ASCII.GetString(data, 0, 8);
            uint party = BitConverter.ToUInt32(data, 0x24);
            return (sig == "GAMEV2.0" || sig == "GAMEV2.1") && party >= 1 && party <= 6 ? (int)party : 0;
        }
        static ZipArchiveEntry Gam(ZipArchive zip)
        {
            var gam = zip.Entries.Where(e => String.Equals(e.FullName, "BALDUR.GAM", StringComparison.OrdinalIgnoreCase)).ToList();
            if (gam.Count != 1 || gam[0].Length < 8 || gam[0].Length > MaxGam)
                throw new InvalidDataException("存檔壓縮包缺少有效且唯一的 BALDUR.GAM。");
            return gam[0];
        }
        static FileStream OpenRead(string path)
        {
            return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        }
        static byte[] ReadGamBytes(string path, bool headerOnly)
        {
            using (FileStream file = OpenRead(path))
            {
                if (IsArchive(path))
                {
                    using (var zip = new ZipArchive(file, ZipArchiveMode.Read, false, Encoding.UTF8))
                    {
                        var gam = Gam(zip);
                        using (Stream data = gam.Open()) return ReadExactly(data, headerOnly ? 0xB4 : (int)gam.Length);
                    }
                }
                if (file.Length < 8 || file.Length > MaxGam) throw new InvalidDataException("BALDUR.GAM 的大小超出可讀範圍。");
                return ReadExactly(file, headerOnly ? 0xB4 : (int)file.Length);
            }
        }
        static byte[] ReadExactly(Stream stream, int size)
        {
            var bytes = new byte[size];
            int count = 0;
            while (count < size)
            {
                int n = stream.Read(bytes,count,size-count);
                if (n == 0) throw new EndOfStreamException("存檔讀取不完整。");
                count += n;
            }
            return bytes;
        }
        public static byte[] ReadGam(string path)
        {
            byte[] data = ReadGamBytes(path, false);
            if (PartySizeFromHeader(data) == 0) throw new InvalidDataException("不支援這個 GAM 格式。");
            return data;
        }
        internal static Slot ReadIfSupported(FileInfo info)
        {
            DateTime savedAt = SavedTime(info);
            lock (checkedHeaders)
            {
                Slot existing;
                if (checkedHeaders.TryGetValue(info.FullName, out existing) && existing.Modified == info.LastWriteTime
                    && existing.Length == info.Length && existing.SavedAt == savedAt) return existing;
            }
            int partySize = PartySizeFromHeader(ReadGamBytes(info.FullName, true));
            if (partySize == 0) return null;
            var slot = new Slot(info, savedAt, partySize);
            lock (checkedHeaders)
            {
                if (checkedHeaders.Count >= 2048) checkedHeaders.Clear();
                checkedHeaders[info.FullName] = slot;
            }
            return slot;
        }
        public static Slot ExportCloud(string cloudPath, string destRoot, byte[] editedGam)
        {
            int partySize = PartySizeFromHeader(editedGam);
            if (!IsArchive(cloudPath) || partySize == 0) throw new InvalidDataException("雲端存檔或 GAM 格式無效。");
            string root = Path.GetFullPath(destRoot);
            string stage = Path.Combine(root, ".import-" + Guid.NewGuid().ToString("N"));
            using (FileStream file = OpenRead(cloudPath))
            using (var zip = new ZipArchive(file, ZipArchiveMode.Read, false, Encoding.UTF8))
            {
                var original = Gam(zip);
                var saves = zip.Entries.Where(e => String.Equals(e.FullName, "BALDUR.SAV", StringComparison.OrdinalIgnoreCase)).ToList();
                if (saves.Count == 0)
                    throw new InvalidDataException("這份雲端存檔缺少 BALDUR.SAV，無法還原完整槽位。");
                const string invalidSav = "雲端存檔的 BALDUR.SAV 重複或檔頭無效，無法另存本機新槽。";
                if (saves.Count != 1 || saves[0].Length < 8) throw new InvalidDataException(invalidSav);
                using (var input = saves[0].Open())
                    if (Encoding.ASCII.GetString(ReadExactly(input, 8)) != "SAV V1.0")
                        throw new InvalidDataException(invalidSav);
                Directory.CreateDirectory(stage);
                try
                {
                    long total = 0;
                    foreach (ZipArchiveEntry entry in zip.Entries)
                    {
                        if (!GameProfile.ValidFileName(entry.FullName) || entry.Length > MaxArchiveContents - total)
                            throw new InvalidDataException("存檔壓縮包具有無法還原的名稱或大小。");
                        total += entry.Length;
                        string path = Path.Combine(stage,entry.FullName);
                        using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                        {
                            if (entry == original) output.Write(editedGam,0,editedGam.Length);
                            else using (Stream input = entry.Open()) CopyExactly(input,output,entry.Length);
                        }
                    }
                    // Capture metadata before publishing. A failed reread after the
                    // rename must not turn an already-created slot into a failed export.
                    var info = new FileInfo(Path.Combine(stage, original.FullName));
                    var saved = SavedTime(info);
                    info.Refresh();
                    if (info.Length != editedGam.Length) throw new InvalidDataException("存檔讀取不完整。");
                    string target = PublishSlot(stage, root, cloudPath);
                    return new Slot(info, saved, partySize, Path.Combine(target, original.FullName));
                }
                finally
                {
                    if (Directory.Exists(stage)) Directory.Delete(stage, true);
                }
            }
        }
        static void CopyExactly(Stream input, Stream output, long length)
        {
            var buf = new byte[81920];
            while (length > 0)
            {
                int count = input.Read(buf, 0, (int)Math.Min(length, buf.Length));
                if (count == 0) throw new EndOfStreamException("壓縮包資料不完整。");
                output.Write(buf, 0, count);
                length -= count;
            }
            if (input.ReadByte() != -1) throw new InvalidDataException("解壓縮長度與存檔記錄不符。");
        }
        static string PublishSlot(string stage, string root, string cloudPath)
        {
            // Two copies of the editor importing different archives must still reserve distinct slot numbers.
            string key = Path.GetFullPath(root).TrimEnd('\\','/').ToUpperInvariant();
            using (var sha = SHA256.Create())
            using (var gate = new Mutex(false, @"Local\ThreeRealms-Slot-" + BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(key)))))
            {
                bool held = false;
                try
                {
                    try { held = gate.WaitOne(10000); }
                    catch (AbandonedMutexException) { held = true; }
                    if (!held) throw new IOException("其他修改器正在建立槽位，請稍後再試。");
                    return AllocateSlot(stage,root,cloudPath);
                }
                finally { if (held) gate.ReleaseMutex(); }
            }
        }
        static string AllocateSlot(string stage, string root, string cloudPath)
        {
            string original = Path.GetFileNameWithoutExtension(cloudPath);
            string suffix = Regex.Replace(original, @"^(?:[A-Za-z]+_)?[0-9]{9}[-—]?", "");
            if (suffix.Length > 36) suffix = suffix.Substring(0,36);
            suffix = suffix.Trim().Trim('-','—','.');
            suffix = suffix.Length == 0 ? "編輯副本" : suffix + "（編輯副本）";
            int max = 9;
            foreach (string dir in Directory.GetDirectories(root))
            {
                Match m = Regex.Match(Path.GetFileName(dir), @"^(\d{9})(?:[-—]|$)");
                int index;
                if (m.Success && Int32.TryParse(m.Groups[1].Value, out index)) max = Math.Max(max, index);
            }
            for (int id = max + 1; id <= 999999999; id++)
            {
                string target = Path.Combine(root, id.ToString("D9", CultureInfo.InvariantCulture) + "-" + suffix);
                try { Directory.Move(stage,target); return target; }
                catch (IOException) { if (!Directory.Exists(target) && !File.Exists(target)) throw; }
            }
            throw new IOException("沒有可用的本機存檔槽位編號。");
        }
    }
}
