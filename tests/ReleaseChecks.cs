using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ThreeRealms;

// Read-only inputs: game id, private game copy, complete cloud fixture with
// two or more actors, and optional catalog language and installed item code.
// Catalog lookup can read player overrides. Never write to DefaultLocalSaveRoot.
// Every write is inside the new scratch folder.
internal static class ReleaseChecks
{
    static void Need(bool ok, string message)
    {
        if (!ok) throw new InvalidDataException(message);
    }

    static Dictionary<string,byte[]> Snapshot(string folder)
    {
        return Directory.GetFiles(folder,"*",SearchOption.AllDirectories)
            .ToDictionary(p => p.Substring(folder.Length+1),File.ReadAllBytes,StringComparer.OrdinalIgnoreCase);
    }

    static void Verify(string folder, Dictionary<string,byte[]> expected)
    {
        var actual = Snapshot(folder);
        Need(actual.Count==expected.Count && expected.All(e=>actual.ContainsKey(e.Key)
            && e.Value.SequenceEqual(actual[e.Key])), "Different files in " + Path.GetFileName(folder));
    }

    static void RoundTrip(GameProfile profile, string game, string cloud, string language, string custom, string temp)
    {
        var input = File.ReadAllBytes(cloud);
        var original = Slot.ReadGam(cloud);
        string root = Path.Combine(temp,"save"), backups = Path.Combine(temp,"backups"), result;
        var other = Slot.ExportCloud(cloud,root,original);
        var control = Snapshot(Path.GetDirectoryName(other.GamPath));
        var copy = new SaveSession(cloud);
        uint gold = copy.Game.Gold==1234 ? 1235u : 1234u;
        copy.Game.Gold = gold;
        string cloudBackup = copy.Commit(profile,backups,root,out result);
        Need(input.SequenceEqual(File.ReadAllBytes(Path.Combine(cloudBackup,Path.GetFileName(cloud))))
            && result!=other.GamPath, "Cloud backup or destination mismatch");
        var slot = new SaveSession(result);
        string folder = Path.GetDirectoryName(result);
        var baseline = Snapshot(folder);
        Need(slot.Game.Gold==gold && slot.Game.Actors.Count>=2, "Expected an exported multi-member slot");
        var catalog = ResourceCatalog.Open(game,language);
        var arrows = catalog.Find("AROW01");
        Need(arrows!=null && arrows.StackLimit>=3 && Inventory.CanAdd(arrows),"Expected stackable arrows");
        var item = catalog.Find(custom ?? "SW1H01");
        Need(item!=null && Inventory.CanAdd(item), "Need a movable item");
        int index = slot.Game.Actors.FindIndex(a=>new Inventory(a.Creature).FreeSpaces>=2);
        Need(index>=0, "Need two free backpack slots");
        int untouched = index==0 ? 1 : 0;
        var actor = slot.Game.Actors[index];
        var reference = (byte[])slot.Game.Actors[untouched].Creature.Clone();
        int dex = actor.Dexterity==15 ? 16 : 15;
        actor.Dexterity = dex;
        int oldBonus = new ActorBonuses(actor.Creature).Get(ActorBonus.Damage);
        int bonus = oldBonus==9 ? 10 : 9;
        actor.Creature = new ActorBonuses(actor.Creature).Set(ActorBonus.Damage,bonus);
        int count = new Inventory(actor.Creature).Entries.Count(e=>e.Code==item.Code);
        int arrowCount = new Inventory(actor.Creature).Entries.Where(e=>e.Code==arrows.Code).Sum(e=>e.Charge1);
        actor.Creature = new Inventory(actor.Creature).Add(arrows,3);
        actor.Creature = new Inventory(actor.Creature).Add(item,1);
        const string name = "TR_RELEASE_CHECK";
        Need(slot.Game.Globals.Find(name)==null, "Expected missing test variable");
        slot.Game.Globals.Set(name,0);
        Verify(folder,baseline);
        string backup = slot.Commit(profile,backups,null,out result);
        Verify(backup,baseline);
        var reread = new SaveSession(result);
        var changed = reread.Game.Actors[index];
        Need(changed.Dexterity==dex && new ActorBonuses(changed.Creature).Get(ActorBonus.Damage)==bonus
            && new Inventory(changed.Creature).Entries.Count(e=>e.Code==item.Code)==count+1
            && new Inventory(changed.Creature).Entries.Where(e=>e.Code==arrows.Code).Sum(e=>e.Charge1)==arrowCount+3
            && reread.Game.Globals.Find(name).Value==0 && reread.Game.Gold==gold
            && reference.SequenceEqual(reread.Game.Actors[untouched].Creature), "Combined save mismatch");
        changed.Creature = new ActorBonuses(changed.Creature).Set(ActorBonus.Damage,oldBonus);
        reread.Game.Globals.Remove(name);
        reread.Commit(profile,backups,null,out result);
        var latest = new SaveSession(result);
        Need(latest.Game.Globals.Find(name)==null && latest.Game.Actors[index].Dexterity==dex
            && new ActorBonuses(latest.Game.Actors[index].Creature).Get(ActorBonus.Damage)==oldBonus
            && reference.SequenceEqual(latest.Game.Actors[untouched].Creature), "Remove changed unrelated data");
        // Restore exactly as a player would, keeping the changed slot separate.
        Directory.Move(folder,Path.Combine(temp,"retained"));
        foreach (var file in Directory.GetFiles(backup,"*",SearchOption.AllDirectories))
        {
            string path = Path.Combine(folder,file.Substring(backup.Length+1));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.Copy(file,path);
        }
        Verify(folder,baseline);
        Verify(Path.GetDirectoryName(other.GamPath),control);
        Need(new SaveSession(result).Game.Gold==gold && File.ReadAllBytes(cloud).SequenceEqual(input),
            "Restored GAM or source archive mismatch");
        Console.WriteLine("PASS {0} file roundtrip: {1} actors, item {2}, arrows +3, {3} restored files, control and cloud unchanged",
            profile.Id,slot.Game.Actors.Count,item.Code,baseline.Count);
    }

    public static int Main(string[] args)
    {
        if (args.Length<3 || args.Length>5) throw new ArgumentException("Game ID, game copy, .cloud, optional language and item code");
        var temp = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"ThreeRealms-Release-"+Guid.NewGuid().ToString("N")));
        try
        {
            RoundTrip(GameProfile.All.Single(g=>g.Id==args[0]),args[1],args[2],args.ElementAtOrDefault(3),
                args.ElementAtOrDefault(4),temp.FullName);
            return 0;
        }
        catch(Exception e) { Console.Error.WriteLine(e); return 1; }
        finally { temp.Delete(true); }
    }
}
