using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using ThreeRealms;

// Compile with src/Discovery.cs and System.IO.Compression.dll. Optional .cloud arguments are read-only.
internal static class DiscoveryChecks
{
    static void Check(bool value, string message) { if (!value) throw new Exception(message); }
    static byte[] Digest(Stream stream) { using (var sha = SHA256.Create()) return sha.ComputeHash(stream); }
    static byte[] HashFile(string path) { using (var stream = File.OpenRead(path)) return Digest(stream); }
    static void Entry(ZipArchive zip, string name, byte[] bytes)
    {
        using (var stream = zip.CreateEntry(name).Open()) stream.Write(bytes,0,bytes.Length);
    }
    static void RoundTrip(string cloud, string dest)
    {
        byte[] originalHash = HashFile(cloud), gam = Slot.ReadGam(cloud);
        gam[0x18] ^= 1;
        Slot slot = Slot.ExportCloud(cloud, dest, gam);
        Check(File.ReadAllBytes(slot.GamPath).SequenceEqual(gam), "edited GAM differs");
        Check(HashFile(cloud).SequenceEqual(originalHash), "source changed");
        using (var f = File.OpenRead(cloud))
        using (var zip = new ZipArchive(f, ZipArchiveMode.Read, false, Encoding.UTF8))
        {
            string folder = Path.GetDirectoryName(slot.GamPath);
            Check(zip.Entries.Count == Directory.GetFiles(folder).Length, "slot incomplete");
            foreach (var item in zip.Entries.Where(e=>!String.Equals(e.FullName,"BALDUR.GAM",StringComparison.OrdinalIgnoreCase)))
                using (var stream = item.Open())
                    Check(HashFile(Path.Combine(folder,item.FullName)).SequenceEqual(Digest(stream)), "entry changed: " + item.Name);
        }
        Check(GameProfile.DiscoverSlots(new[] {dest, Path.GetDirectoryName(slot.GamPath)}).Count(
            s=>String.Equals(s.GamPath, slot.GamPath, StringComparison.OrdinalIgnoreCase)) == 1,
            "local copy missing or duplicate");
    }
    public static void Main(string[] args)
    {
        string tmp = Path.Combine(Path.GetTempPath(),"ThreeRealms-discovery-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tmp);
        try
        {
            byte[] gam = new byte[0xB4 + 0x160];
            Encoding.ASCII.GetBytes("GAMEV2.1").CopyTo(gam,0);
            gam[0x20] = 0xB4; gam[0x24] = 1;
            string remote = Path.Combine(tmp,"userdata","123456","321800","remote");
            Directory.CreateDirectory(remote);
            string testCloud = Path.Combine(remote, "mpsave_000000002-遠征.cloud");
            using (var zip = new ZipArchive(File.Create(testCloud), ZipArchiveMode.Create))
            {
                Entry(zip, "BALDUR.gam",gam);
                Entry(zip, "BALDUR.SAV", Encoding.ASCII.GetBytes("SAV V1.0"));
                Entry(zip, "PORTRT0.bmp", new byte[] {22,33,44});
            }
            var bg = GameProfile.All[0]; var iwd = GameProfile.All[2];
            Check(bg.IsKnownOtherRoot(testCloud) && !iwd.IsKnownOtherRoot(testCloud), "Steam ownership");
            string local = Path.Combine(tmp, "Icewind Dale - Enhanced Edition");
            string dest = Path.Combine(local, "mpsave");
            Check(bg.IsKnownOtherRoot(dest), "Documents ownership");
            Check(Path.GetFileName(iwd.DefaultLocalSaveRoot(null,testCloud)) == "mpsave", "multiplayer export destination");
            string install = Path.Combine(tmp, "custom-install");
            Directory.CreateDirectory(install);
            File.WriteAllText(Path.Combine(install, "chitin.key"), "KEY V1  ");
            File.WriteAllText(Path.Combine(install, "engine.lua"), "engine_name = \"Baldur's Gate - Test\"\nengine_mode = 0 -- game\n");
            Check(bg.IsValidInstall(install) && !iwd.IsValidInstall(install), "installation mode");
            Check(bg.FindSaveRoots(install).Any(p=>p.Contains("Baldur's Gate - Test")), "engine_name");
            Check(GameProfile.DiscoverSlots(new[]{remote}).Single().IsCloud, "cloud discover");
            RoundTrip(testCloud, dest); RoundTrip(testCloud, dest);
            Check(GameProfile.DiscoverSlots(new[]{local}).Count==2, "separate named copies");
            string otherCloud = Path.Combine(remote, "mpsave_000000010-城鎮.cloud");
            File.Copy(testCloud,otherCloud);
            Parallel.Invoke(()=>Slot.ExportCloud(testCloud,dest,gam),()=>Slot.ExportCloud(otherCloud,dest,gam));
            var slotNumbers = Directory.GetDirectories(dest).Select(d=>Path.GetFileName(d).Substring(0,9)).ToList();
            Check(slotNumbers.Count == 4 && slotNumbers.Distinct().Count() == 4,"concurrent slot allocation");
            string bad = Path.Combine(remote,"save_000000003-bad.cloud");
            using (var zip = new ZipArchive(File.Create(bad),ZipArchiveMode.Create))
            {
                Entry(zip, "BALDUR.GAM", gam); Entry(zip, "BALDUR.SAV", new byte[]{1});
                Entry(zip, "invalid/name", new byte[]{1});
            }
            try { Slot.ExportCloud(bad,dest,gam); throw new Exception("accepted malformed archive"); }
            catch (InvalidDataException) { }
            Check(Directory.GetDirectories(dest).Length==4, "incomplete import left on disk");
            foreach (string cloud in args) RoundTrip(cloud, dest);
            Console.WriteLine("Discovery and export PASS; real archives read " + args.Length);
        }
        finally { Directory.Delete(tmp,true); }
    }
}
