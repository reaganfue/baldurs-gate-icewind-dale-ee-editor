using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;

namespace ThreeRealms
{
    // All names are virtual paths inside the container. No entry is extracted by name.
    internal sealed class PackedDlc : IDisposable
    {
        readonly ZipArchive zip;
        readonly Dictionary<string,ZipArchiveEntry> entries=new Dictionary<string,ZipArchiveEntry>(StringComparer.OrdinalIgnoreCase);
        public string FileName { get; private set; }
        public static IEnumerable<string> Find(string root, string home)
        {
            foreach(string folder in new[]{home,root,Path.Combine(root,"dlc"),Path.Combine(root,"workshop")})
            {
                if(!Directory.Exists(folder))continue;
                bool workshop=Path.GetFileName(folder).Equals("workshop",StringComparison.OrdinalIgnoreCase);
                foreach(string file in Directory.EnumerateFiles(folder,workshop?"*.mod":"*.zip").OrderBy(p=>p,StringComparer.OrdinalIgnoreCase))
                    if(Path.GetFileName(file).IndexOf("dlc",StringComparison.OrdinalIgnoreCase)>=0)yield return file;
            }
        }
        public PackedDlc(string filename)
        {
            FileName=filename;
            // Framework's ZIP reader can scan an entire preallocated Steam placeholder.
            // Validate the bounded ZIP footer before allowing it to inspect large files.
            using(var input=ResourceCatalog.OpenForRead(filename))
            {
                if(input.Length<22 || input.ReadByte()!=0x50 || input.ReadByte()!=0x4b)
                    throw new InvalidDataException("DLC ZIP 尚未下載完成或格式無效。");
                int length=(int)Math.Min(input.Length,65557);byte[] tail;
                input.Position=input.Length-length;
                using(var reader=new BinaryReader(input, System.Text.Encoding.ASCII,true))
                    tail=reader.ReadBytes(length);
                bool footer=false;
                for(int i=tail.Length-22;i>=0;i--)
                    if(tail[i]==0x50 && tail[i+1]==0x4b && tail[i+2]==5 && tail[i+3]==6 &&
                        i+22+BitConverter.ToUInt16(tail,i+20)==tail.Length) { footer=true;break; }
                if(!footer)throw new InvalidDataException("DLC ZIP 目錄不完整。");
            }
            var archive=ResourceCatalog.OpenForRead(filename);
            try { zip=new ZipArchive(archive,ZipArchiveMode.Read,false); }
            catch { archive.Dispose();throw; }
            try { foreach(var e in zip.Entries) if(!String.IsNullOrEmpty(e.Name))entries[Normalize(e.FullName)]=e; }
            catch { zip.Dispose();throw; }
        }
        static string Normalize(string n) { return n.Replace('\\','/').TrimStart('/'); }
        public bool ReplacesText { get {return entries.Keys.Any(n=>n.StartsWith("lang/",StringComparison.OrdinalIgnoreCase) && n.EndsWith("/dialog.tlk",StringComparison.OrdinalIgnoreCase));} }
        public static bool HasPackedText(string root)
        {
            foreach(string path in Find(root,ResourceCatalog.HomeRoot(root)))
                using(var dlc=new PackedDlc(path))
                    if(dlc.Contains("mod.key") && dlc.ReplacesText) return true;
            return false;
        }
        public bool Contains(string name) {return entries.ContainsKey(Normalize(name));}
        public byte[] Read(string name,int limit)
        {
            ZipArchiveEntry e;
            if(!entries.TryGetValue(Normalize(name),out e)) throw new FileNotFoundException("DLC 中缺少 "+name);
            if(e.Length>limit)throw new InvalidDataException("DLC 資源過大："+name);
            using(var input=e.Open())using(var output=new MemoryStream((int)e.Length))
            { input.CopyTo(output);if(output.Length!=e.Length)throw new InvalidDataException("DLC 資源不完整。");return output.ToArray(); }
        }
        public IEnumerable<string> FilesUnder(string prefix)
        {
            return entries.Keys.Where(k=>k.StartsWith(prefix,StringComparison.OrdinalIgnoreCase) && k.LastIndexOf('/')==prefix.Length-1);
        }
        public Stream OpenBif(string name)
        {
            ZipArchiveEntry e;
            if(!entries.TryGetValue(Normalize(name),out e))throw new FileNotFoundException("DLC 封存找不到 "+name);
            if(e.Length>Int32.MaxValue)throw new InvalidDataException("DLC 的 BIF 超出支援大小。");
            // A ZipArchive entry is forward-only. Keep small BIFs in memory and use
            // an automatically removed scratch file for larger archives.
            Stream output=e.Length<=32*1024*1024 ? (Stream)new MemoryStream((int)e.Length) :
                new FileStream(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".tmp"),
                    FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None,81920,FileOptions.DeleteOnClose);
            try { using(var input=e.Open())input.CopyTo(output);output.Position=0;return output; }
            catch { output.Dispose();throw; }
        }
        public void Dispose() {zip.Dispose();}
    }
}
