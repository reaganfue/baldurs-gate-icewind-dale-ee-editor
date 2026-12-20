using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;
using System.Threading;

namespace ThreeRealms
{
    // The baseline covers the complete playable slot, including its area archive and portraits.
    internal sealed class SaveSession
    {
        internal string Target { get; private set; }
        internal SaveData Game { get; private set; }
        internal readonly bool Cloud;
        private readonly bool full;
        private readonly string folder;
        private readonly Dictionary<string, string> baseline;
        private readonly string quickStamp;
        private string publishedCloudSlot;
        private static readonly StringComparer Names = StringComparer.OrdinalIgnoreCase;
        private static readonly Regex TemporaryName = new Regex(@"^\.editor-[0-9a-f]{32}(?:\.previous)?(?:\.tmp)?$",RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private const string Conflict = "遊戲或其他程式已變更這個存檔。請重新載入，再套用修改。";

        internal SaveSession(string target)
        {
            Target = Path.GetFullPath(target);
            folder = Path.GetDirectoryName(Target);
            Cloud = Names.Equals(Path.GetExtension(Target), ".cloud");
            CheckRegular(Target);
            full = !Cloud && Directory.EnumerateFiles(folder, "*.sav").Any();
            quickStamp = Fingerprint();
            baseline = new Dictionary<string, string>(Names);
            using (var primary = File.Open(Target, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                foreach (string file in Files()) baseline.Add(Relative(file), HashFile(file));
                byte[] data = Slot.ReadGam(Target);
                if (!Cloud && Digest(data) != baseline[Relative(Target)]) throw new IOException(Conflict);
                Game = SaveData.Parse(data);
            }
            if (Fingerprint() != quickStamp) throw new IOException(Conflict);
        }

        internal bool ValidForGuide(SaveSession original)
        {
            if(!Names.Equals(Target,original.Target) || original.full && !full) return false;
            // A standalone GAM is supported. Never downgrade a complete slot to one
            // while the game is replacing its area archive.
            return (!full && !Cloud) || IwdContainers.Read(this,null,null).ArchiveRead;
        }

        internal bool ExternallyChanged()
        {
            try { return Fingerprint() != quickStamp; }
            catch (IOException) { return true; }
            catch (UnauthorizedAccessException) { return true; }
        }
        internal bool ContentChanged()
        {
            if (ExternallyChanged()) return true;
            try { return Files().Any(file=>HashFile(file)!=baseline[Relative(file)]); }
            catch (IOException) { return true; }
            catch (UnauthorizedAccessException) { return true; }
            catch (KeyNotFoundException) { return true; }
        }

        // The caller holds both snapshots until all selected values have reached the draft.
        internal bool HoldForComparison(ICollection<FileStream> held)
        {
            try
            {
                if (ExternallyChanged()) return false;
                foreach (string file in Files())
                {
                    string expected;
                    if (!baseline.TryGetValue(Relative(file),out expected)) return false;
                    var input = File.Open(file,FileMode.Open,FileAccess.Read,FileShare.Read);
                    held.Add(input);
                    if (Hash(input)!=expected) return false;
                }
                return true;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
            catch (InvalidDataException) { return false; }
        }

        private string Relative(string path) { return path.Substring(folder.Length + (folder.EndsWith("\\") ? 0 : 1)); }
        private static void CheckRegular(string path)
        {
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) == 0) return;
            FindData info;
            IntPtr handle=FindFirstFile(path,out info);
            if(handle!=new IntPtr(-1))
            {
                FindClose(handle);
                // Windows Files On-Demand placeholders are safe to read through their normal paths.
                if((info.Tag & 0xffff0fffU) == 0x9000001aU) return;
            }
            throw new IOException("存檔含有連至其他位置的檔案或資料夾，無法建立完整備份：" + path);
        }
        [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
        private struct FindData
        {
            internal uint Attributes;
            internal System.Runtime.InteropServices.ComTypes.FILETIME Created,Accessed,Modified;
            internal uint SizeHigh,SizeLow,Tag,Unused;
            [MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)] internal string Name;
            [MarshalAs(UnmanagedType.ByValTStr,SizeConst=14)] internal string ShortName;
        }
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,EntryPoint="FindFirstFileW")]
        private static extern IntPtr FindFirstFile(string path,out FindData info);
        [DllImport("kernel32.dll")]
        private static extern bool FindClose(IntPtr handle);
        private static IEnumerable<string> Walk(string root,bool directories)
        {
            foreach (string entry in Directory.GetFileSystemEntries(root))
            {
                if (TemporaryName.IsMatch(Path.GetFileName(entry))) continue;
                var attr = File.GetAttributes(entry);
                if ((attr & FileAttributes.ReparsePoint) != 0) CheckRegular(entry);
                if ((attr & FileAttributes.Directory) == 0) { if (!directories) yield return entry; }
                else
                {
                    if (directories) yield return entry;
                    foreach (string child in Walk(entry,directories)) yield return child;
                }
            }
        }
        private List<string> Files()
        {
            if (!File.Exists(Target)) throw new FileNotFoundException(Conflict, Target);
            if (!Cloud && Directory.EnumerateFiles(folder, "*.sav").Any() != full) throw new IOException(Conflict);
            return (full ? Walk(folder,false) : new[] {Target}).OrderBy(s => s, Names).ToList();
        }
        private string Fingerprint()
        {
            var result = new StringBuilder();
            if(full) foreach(string directory in Walk(folder,true).OrderBy(s=>s,Names))result.Append(directory).Append("\\|\n");
            foreach (string file in Files())
            {
                var fi = new FileInfo(file);
                result.Append(file).Append('|').Append(fi.Length).Append('|').Append(fi.LastWriteTimeUtc.Ticks).Append('\n');
            }
            return result.ToString();
        }
        private static string Hash(Stream stream)
        {
            using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(stream));
        }
        private static string HashFile(string path)
        {
            using (var stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete)) return Hash(stream);
        }
        private static string Digest(byte[] bytes) { using (var stream = new MemoryStream(bytes, false)) return Hash(stream); }

        // Only invoked after the user presses Save. Cloud originals stay under Steam's ownership.
        internal string Commit(GameProfile profile, string backupRoot, string cloudDestination, out string resultingPath)
        {
            resultingPath = Target;
            byte[] changed = Game.Bytes;
            SaveData.Parse(changed);
            string newDigest = Digest(changed);
            string pathHash = Digest(Encoding.UTF8.GetBytes(Target.ToUpperInvariant())).Replace("-", "");
            using (var mutex = new Mutex(false, @"Local\ThreeGamesSave-" + pathHash))
            {
                bool held = false;
                try
                {
                    try { held = mutex.WaitOne(0); } catch (AbandonedMutexException) { held = true; }
                    if (!held) throw new IOException("另一個修改器正在儲存同一個槽位。");
                    if (publishedCloudSlot != null)
                        throw new IOException("這份雲端草稿已另存，請先核對本機槽：" + publishedCloudSlot);
                    var locks = new Dictionary<string, FileStream>(Names);
                    try
                    {
                        var paths = Files();
                        if (!new HashSet<string>(paths.Select(Relative), Names).SetEquals(baseline.Keys)) throw new IOException(Conflict);
                        foreach (string file in paths)
                        {
                            FileShare sharing = !Cloud && Names.Equals(file, Target) ? FileShare.Read | FileShare.Delete : FileShare.Read;
                            var stream = File.Open(file, FileMode.Open, FileAccess.Read, sharing);
                            locks.Add(Relative(file), stream);
                            if (Hash(stream) != baseline[Relative(file)]) throw new IOException(Conflict);
                        }
                        if (Cloud ? Digest(Slot.ReadGam(Target)) == newDigest : baseline[Relative(Target)] == newDigest) return null;
                        string batch = Path.Combine(backupRoot, profile.Id, DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + "-" + Guid.NewGuid().ToString("N").Substring(0,8));
                        string name = Cloud ? Path.GetFileNameWithoutExtension(Target) : new DirectoryInfo(folder).Name;
                        string backup = Path.Combine(batch, name);
                        // Never put a backup inside the slot tree being snapshotted.
                        if (full && Path.GetFullPath(backup).StartsWith(folder.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase)) throw new IOException("備份位置不能在目前的存檔槽裡。");
                        // An interrupted copy must never look like a completed single-GAM backup.
                        // Match the 28-character final directory so legacy MAX_PATH
                        // limits do not reject an otherwise valid long cloud filename.
                        string stage = Path.Combine(backupRoot, profile.Id, Guid.NewGuid().ToString("N").Substring(0,20) + ".partial");
                        string copying = Path.Combine(stage, name);
                        Directory.CreateDirectory(copying);
                        if(full) foreach(string directory in Walk(folder,true))Directory.CreateDirectory(Path.Combine(copying,Relative(directory)));
                        foreach (var entry in locks)
                        {
                            string copy = Path.Combine(copying, entry.Key);
                            Directory.CreateDirectory(Path.GetDirectoryName(copy));
                            entry.Value.Position = 0;
                            using (var output = new FileStream(copy, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                            { entry.Value.CopyTo(output); output.Flush(true); }
                            if (HashFile(copy) != baseline[entry.Key]) throw new IOException("備份驗證失敗，請檢查可用空間。");
                        }
                        if (Fingerprint() != quickStamp) throw new IOException(Conflict);
                        Directory.Move(stage, batch);
                        if (Cloud)
                        {
                            resultingPath = Slot.ExportCloud(Target, cloudDestination, changed).GamPath;
                            publishedCloudSlot = resultingPath;
                        }
                        else ReplaceLocal(changed, newDigest, backup);
                        return backup;
                    }
                    finally { foreach (var stream in locks.Values) stream.Dispose(); }
                }
                finally { if (held) mutex.ReleaseMutex(); }
            }
        }
        private void ReplaceLocal(byte[] bytes, string newDigest, string backup)
        {
            string tmp = Path.Combine(folder, ".editor-" + Guid.NewGuid().ToString("N"));
            string displaced = tmp + ".previous";
            try
            {
                using (var stream = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                { stream.Write(bytes, 0, bytes.Length); stream.Flush(true); }
                if (HashFile(tmp) != newDigest) throw new IOException("暫存檔驗證失敗。");
                if (!new HashSet<string>(Files().Where(p => !Names.Equals(p,tmp)).Select(Relative),Names).SetEquals(baseline.Keys))
                    throw new IOException(Conflict);
                File.Replace(tmp, Target, displaced);
                if (HashFile(displaced) != baseline[Relative(Target)])
                {
                    string preserved = Path.Combine(backup, "同時寫入的版本.GAM");
                    File.Copy(displaced, preserved, false);
                    using (var final = File.Open(Target, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete))
                    {
                        if (Hash(final) == newDigest)
                        {
                            File.Replace(displaced, Target, tmp);
                            if (HashFile(tmp) != newDigest) File.Copy(tmp, Path.Combine(backup,"再次寫入的版本.GAM"));
                        }
                    }
                    throw new IOException(Conflict + " 同時寫入的版本保存在 " + preserved);
                }
                if (HashFile(Target) != newDigest) throw new IOException("寫入後槽位再次變更，原始備份位於 " + backup);
                File.Delete(displaced);
            }
            catch
            {
                if (!File.Exists(Target) && File.Exists(displaced)) File.Move(displaced, Target);
                throw;
            }
            finally { if (File.Exists(tmp)) File.Delete(tmp); }
        }
    }
}
