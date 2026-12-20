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
        Check(slot.PartySize == BitConverter.ToUInt32(gam, 0x24), "exported slot roster");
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
    static void SlotMetadata(string root, byte[] oneMember)
    {
        string collection = Path.Combine(root, "local-order", "save");
        string oldSlot = Path.Combine(collection, "000000082-");
        string newSlot = Path.Combine(collection, "000000083-");
        Directory.CreateDirectory(oldSlot);
        Directory.CreateDirectory(newSlot);
        string oldGam = Path.Combine(oldSlot, "BALDUR.GAM");
        string newGam = Path.Combine(newSlot, "BALDUR.GAM");
        string oldSav = Path.Combine(oldSlot, "BALDUR.SAV");
        string newSav = Path.Combine(newSlot, "BALDUR.SAV");
        byte[] twoMembers = new byte[oneMember.Length + 0x160];
        oneMember.CopyTo(twoMembers, 0);
        twoMembers[0x24] = 2;
        File.WriteAllBytes(oldGam, oneMember);
        File.WriteAllBytes(newGam, twoMembers);
        File.WriteAllText(oldSav, "SAV V1.0");
        File.WriteAllText(newSav, "SAV V1.0");
        DateTime oldSave = new DateTime(2026, 1, 12, 12, 0, 0);
        DateTime newSave = oldSave.AddMinutes(20);
        DateTime editorWrite = newSave.AddMinutes(1);
        File.SetLastWriteTime(oldSav, oldSave);
        File.SetLastWriteTime(newSav, newSave);
        File.SetLastWriteTime(oldGam, editorWrite);
        File.SetLastWriteTime(newGam, newSave);

        var slots = GameProfile.DiscoverSlots(new[]{collection});
        Check(slots.Count == 2 && slots[0].GamPath == newGam && slots[0].PartySize == 2 && slots[0].SavedAt == newSave,
            "newer two-member game save should appear first");
        Check(slots[1].GamPath == oldGam && slots[1].PartySize == 1 && slots[1].SavedAt == oldSave && slots[1].Modified == editorWrite,
            "editing an older slot should not change its game save time");

        DateTime laterSave = editorWrite.AddMinutes(1);
        File.SetLastWriteTime(oldSav, laterSave);
        slots = GameProfile.DiscoverSlots(new[]{collection});
        Check(slots[0].GamPath == oldGam && slots[0].SavedAt == laterSave && slots[0].PartySize == 1,
            "refresh area-archive time when GAM has not changed");

        File.Delete(oldSav);
        var standalone = GameProfile.DiscoverSlots(new[]{oldGam}).Single();
        Check(standalone.SavedAt == editorWrite && standalone.PartySize == 1, "standalone GAM metadata fallback");

        File.WriteAllBytes(newGam, oneMember);
        File.SetLastWriteTime(newGam, laterSave);
        var refreshed = GameProfile.DiscoverSlots(new[]{newGam}).Single();
        Check(refreshed.PartySize == 1 && refreshed.SavedAt == newSave, "refresh the GAM party count after overwrite");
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
            Slot foundCloud = GameProfile.DiscoverSlots(new[]{remote}).Single();
            Check(foundCloud.IsCloud && foundCloud.PartySize == 1 && foundCloud.SavedAt == File.GetLastWriteTime(testCloud),
                "cloud slot roster and archive time");
            SlotMetadata(tmp, gam);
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
                Entry(zip, "BALDUR.GAM", gam); Entry(zip, "BALDUR.SAV", Encoding.ASCII.GetBytes("SAV V1.0"));
                Entry(zip, "invalid/name", new byte[]{1});
            }
            try { Slot.ExportCloud(bad,dest,gam); throw new Exception("accepted malformed archive"); }
            catch (InvalidDataException) { }
            Check(Directory.GetDirectories(dest).Length==4, "incomplete import left on disk");
            foreach (var data in new byte[][] { null, new byte[0], new byte[]{83,65,86}, Encoding.ASCII.GetBytes("BAD V1.0") })
            {
                string invalid = Path.Combine(remote,"save_000000004-bad.cloud");
                using (var zip = new ZipArchive(File.Create(invalid),ZipArchiveMode.Create))
                {
                    Entry(zip,"BALDUR.GAM",gam);
                    if (data!=null) Entry(zip,"BALDUR.SAV",data);
                }
                var before = HashFile(invalid);
                try { Slot.ExportCloud(invalid,dest,gam); throw new Exception("Published missing or invalid SAV"); }
                catch (InvalidDataException e) { Check(e.Message.Contains("BALDUR.SAV"), "Missing SAV diagnosis"); }
                Check(HashFile(invalid).SequenceEqual(before) && Directory.GetDirectories(dest).Length==4,
                    "Invalid SAV modified the source or left a partial slot");
            }
            string duplicate = Path.Combine(remote,"save_000000005-duplicate.cloud");
            using (var zip = new ZipArchive(File.Create(duplicate),ZipArchiveMode.Create))
            {
                Entry(zip,"BALDUR.GAM",gam);
                foreach (string name in new[]{"BALDUR.SAV","baldur.sav"})
                    Entry(zip,name,Encoding.ASCII.GetBytes("SAV V1.0"));
            }
            try { Slot.ExportCloud(duplicate,dest,gam); throw new Exception("Accepted duplicate SAV"); }
            catch (InvalidDataException e) { Check(e.Message.Contains("BALDUR.SAV"), "Missing duplicate SAV diagnosis"); }
            Check(Directory.GetDirectories(dest).Length==4,"Duplicate SAV left a partial slot");
            Console.WriteLine("PASS missing, empty, truncated, duplicate and unrecognized SAV rejected without publishing a slot");
            foreach (string cloud in args) RoundTrip(cloud, dest);
            Console.WriteLine("Discovery and export PASS; real archives read " + args.Length);
        }
        finally { Directory.Delete(tmp,true); }
    }
}
