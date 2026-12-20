using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using ThreeRealms;

// Pass an original GAM and an original .cloud as read-only fixture sources.
// All save, backup and export operations target isolated copies below a unique temporary directory.
internal static class SessionChecks
{
    static void Need(bool condition, string message) { if (!condition) throw new InvalidDataException(message); }
    static string Digest(Stream stream)
    {
        using (var sha = SHA256.Create()) return Convert.ToBase64String(sha.ComputeHash(stream));
    }
    static string Hash(string file) { using (var s = File.OpenRead(file)) return Digest(s); }
    static uint ChangedGold(uint before) { return before == 9999 ? 1111u : 9999u; }
    static void Conflict(Action action)
    {
        try { action(); }
        catch (IOException e)
        {
            Need(e.Message.Contains("重新載入"), "Conflict message: " + e.Message);
            return;
        }
        throw new InvalidDataException("A conflicting write was accepted");
    }
    static void Local(string tmp, string source)
    {
        var profile = GameProfile.All[2];
        string folder = Directory.CreateDirectory(Path.Combine(tmp, "save", "000000001-local")).FullName;
        string gam = Path.Combine(folder, "BALDUR.GAM"), sav = Path.Combine(folder, "BALDUR.SAV");
        string portrait = Path.Combine(folder, "PORTRT0.BMP");
        string nested = Path.Combine(Directory.CreateDirectory(Path.Combine(folder, "sub")).FullName, "map.bin");
        Directory.CreateDirectory(Path.Combine(folder,"sub","empty"));
        string backups = Path.Combine(tmp, "backups");
        File.Copy(source, gam); File.WriteAllBytes(sav, new byte[] { 83,65,86,32,86,49,46,48,42 });
        File.WriteAllBytes(portrait, new byte[] { 66,77,240,2 });
        File.WriteAllBytes(nested, new byte[] { 1,2,3 });
        var files = new[] { gam, sav, portrait, nested }.ToDictionary(f => f.Substring(folder.Length+1), Hash);
        var session = new SaveSession(gam);
        string result;
        Need(!session.Cloud && !session.ExternallyChanged(), "New local baseline");
        Need(session.Commit(profile, backups, null, out result) == null && result == gam && !Directory.Exists(backups), "Unchanged local save");
        uint expected = ChangedGold(session.Game.Gold);
        session.Game.Gold = expected;
        string backup = session.Commit(profile, backups, null, out result);
        Need(Directory.Exists(Path.Combine(backup,"sub","empty")), "Empty directory preserved");
        Need(result == gam && SaveData.Load(result).Gold == expected, "Reopen modified local GAM");
        Need(files.All(p => Hash(Path.Combine(backup, p.Key)) == p.Value), "Verified full-slot backup");
        Need(files.Where(p => !p.Key.EndsWith(".GAM")).All(p => Hash(Path.Combine(folder,p.Key)) == p.Value), "Unchanged sibling data");
        var reloaded = new SaveSession(gam);
        Need(reloaded.Commit(profile, backups, null, out result) == null, "Unchanged reload does not rewrite");
        Need(System.Threading.SpinWait.SpinUntil(() => Directory.GetFiles(folder,"*",SearchOption.AllDirectories).Length == files.Count, 2000),
            "Clean slot after replacement");
        int backupFiles = Directory.GetFiles(backups, "*", SearchOption.AllDirectories).Length;
        string beforeConflict = Hash(gam);
        reloaded.Game.Gold++;
        DateTime originalTime = File.GetLastWriteTimeUtc(sav);
        byte[] sibling = File.ReadAllBytes(sav); sibling[sibling.Length-1] ^= 1;
        File.WriteAllBytes(sav,sibling); File.SetLastWriteTimeUtc(sav,originalTime);
        Conflict(delegate { reloaded.Commit(profile, backups, null, out result); });
        Need(Hash(gam) == beforeConflict && Directory.GetFiles(backups,"*",SearchOption.AllDirectories).Length == backupFiles,
            "Same-length, same-timestamp sibling change prevents all writes");
        var another = new SaveSession(gam);
        another.Game.Gold++;
        DateTime originalGamTime = File.GetLastWriteTimeUtc(gam);
        byte[] changedGam = File.ReadAllBytes(gam); changedGam[0x18] ^= 1;
        File.WriteAllBytes(gam,changedGam); File.SetLastWriteTimeUtc(gam, originalGamTime);
        string externalGam = Hash(gam);
        Conflict(delegate { another.Commit(profile, backups, null, out result); });
        Need(Hash(gam) == externalGam, "Preserve same-timestamp external GAM");
        another = new SaveSession(gam); another.Game.Gold++;
        File.WriteAllBytes(Path.Combine(folder, "NEW.BMP"),new byte[]{ 45 });
        Need(another.ExternallyChanged(), "Detect newly created sibling before save");
        Conflict(delegate { another.Commit(profile, backups, null, out result); });
        Console.WriteLine("PASS local full-slot backup, nested sibling and portrait, unchanged commit, reread, same-time SAV/GAM conflicts, new file detection");
    }

    static void InterruptedBackup(string tmp, string source)
    {
        // Under the launcher's .NET Framework path limit, GAM fits in the backup
        // but the last sibling does not. The source paths all fit.
        string slot = Directory.CreateDirectory(Path.Combine(tmp,"short")).FullName;
        string gam = Path.Combine(slot,"BALDUR.GAM"), result;
        File.Copy(source,gam);
        File.WriteAllText(Path.Combine(slot,"BALDUR.SAV"),"SAV V1.0");
        string last = Path.Combine(slot,new string('z',230-slot.Length)+".bmp");
        File.WriteAllText(last,"control");
        string original = Hash(gam);
        var edit = new SaveSession(gam);
        uint expected = edit.Game.Gold = ChangedGold(edit.Game.Gold);
        string root = Path.Combine(tmp,"backups-for-interruption");
        var profile = GameProfile.All[0];
        try
        {
            edit.Commit(profile,root,null,out result);
            throw new InvalidDataException("Long backup path did not interrupt the copy");
        }
        catch (PathTooLongException) { }
        Need(Hash(gam)==original && edit.Game.Gold==expected, "Backup failure changed the source or draft");
        string profileRoot = Path.Combine(root,profile.Id);
        Need(Directory.GetDirectories(profileRoot).All(p=>p.EndsWith(".partial")),
            "Interrupted backup was published as a complete backup");
        File.Delete(last);
        var retry = new SaveSession(gam);
        retry.Game.Gold = expected;
        string saved = retry.Commit(profile,root,null,out result);
        Need(Hash(Path.Combine(saved,"BALDUR.GAM"))==original && File.Exists(Path.Combine(saved,"BALDUR.SAV"))
            && SaveData.Load(gam).Gold==expected, "Backup retry or reread failed");
        Console.WriteLine("PASS interrupted backup kept separate, original and draft preserved, retry verified");
    }

    static void Cloud(string tmp, string source)
    {
        var profile = GameProfile.All[2];
        string root = Directory.CreateDirectory(Path.Combine(tmp,"remote")).FullName;
        string cloud = Path.Combine(root,Path.GetFileName(source));
        File.Copy(source,cloud);
        string original = Hash(cloud);
        string backups = Path.Combine(tmp,"cloud-backups"), dest = Path.Combine(tmp,"exports","save"), result;
        var session = new SaveSession(cloud);
        Need(session.Cloud && !session.ExternallyChanged(), "Cloud session");
        Need(session.Commit(profile, backups, dest, out result) == null && !Directory.Exists(dest) && !Directory.Exists(backups), "Unchanged cloud save");
        uint expected = ChangedGold(session.Game.Gold); session.Game.Gold = expected;
        string backup = session.Commit(profile, backups, dest, out result);
        Need(Hash(Path.Combine(backup,Path.GetFileName(cloud))) == original && Hash(cloud) == original, "Cloud archive backup");
        Need(SaveData.Load(result).Gold == expected && result.StartsWith(dest + Path.DirectorySeparatorChar), "Exported local GAM reopened");
        string saved = Path.GetDirectoryName(result);
        // Simulate losing the success response before the editor can switch to the local slot.
        string replay;
        try
        {
            session.Commit(profile,backups,dest,out replay);
            throw new InvalidOperationException("Retry must report the already saved destination");
        }
        catch (IOException e) { Need(e.Message.Contains(saved), "Retry must identify the published slot"); }
        Need(Directory.GetDirectories(dest).Length==1, "Retry of the same cloud draft duplicated a published slot");
        int siblings = 0;
        using (var file = File.OpenRead(source))
        using (var z = new ZipArchive(file,ZipArchiveMode.Read,false,System.Text.Encoding.UTF8))
            foreach (var entry in z.Entries.Where(e => !e.Name.Equals("BALDUR.GAM",StringComparison.OrdinalIgnoreCase)))
                using (var s = entry.Open())
                {
                    Need(Hash(Path.Combine(saved,entry.Name)) == Digest(s), "Exported ZIP sibling: " + entry.Name);
                    siblings++;
                }
        Need(siblings >= 1 && Directory.GetFiles(saved).Length == siblings+1, "Complete export");
        var local = new SaveSession(result);
        Need(!local.Cloud && local.Game.Gold == expected && local.Commit(profile,backups,null,out result) == null, "Exported slot editable");
        Console.WriteLine("PASS real cloud archive unchanged, verified backup and exported GAM plus " + siblings + " identical entries; reopen as playable local slot");
    }
    public static int Main(string[] args)
    {
        if (args.Length != 2) throw new ArgumentException("Usage: SessionChecks <unpacked.gam> <archive.cloud>");
        string originalGam = Hash(args[0]), originalCloud = Hash(args[1]);
        string tmp = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"ThreeRealms-SessionChecks-"+Guid.NewGuid().ToString("N"))).FullName;
        try
        {
            Local(tmp,args[0]); Cloud(tmp,args[1]); InterruptedBackup(tmp,args[0]);
            Need(Hash(args[0]) == originalGam && Hash(args[1]) == originalCloud, "Fixture source changed");
            Console.WriteLine("PASS SHA256 of both source fixtures unchanged");
            return 0;
        }
        catch (Exception e)
        {
            Console.Error.WriteLine(e.GetType().Name + ": " + e.Message);
            Console.Error.WriteLine(e.StackTrace);
            return 1;
        }
        finally { Directory.Delete(tmp,true); }
    }
}
