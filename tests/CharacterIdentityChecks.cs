using System;
using System.IO;
using System.Linq;
using System.Text;
using ThreeRealms;

internal static class CharacterIdentityChecks
{
    private static void Need(bool value, string details)
    {
        if (!value) throw new Exception(details);
    }

    private static Actor Character(byte classId, uint kit)
    {
        byte[] creature = new byte[Actor.HeaderSize];
        Encoding.ASCII.GetBytes("CRE V1.0").CopyTo(creature, 0);
        creature[0x234] = 3;
        creature[0x237] = 1;
        creature[0x272] = 1;
        creature[0x273] = classId;
        creature[0x275] = 1;
        creature[0x27B] = 0x11;
        SaveData.PutUInt32(creature, 0x28, 0x6100);
        SaveData.PutUInt32(creature, 0x244, kit);
        return new Actor(creature, 0, "測試角色", "");
    }

    private static uint[] Values(CharacterIdentity identity, CharacterIdentityField field)
    {
        return identity.Choices(field).Select(choice => choice.Value).ToArray();
    }

    private static void VerifyCatalog(GameProfile game, ResourceCatalog resources)
    {
        Actor actor = Character(2, 0x40010000);
        var identity = new CharacterIdentity(actor, resources);
        byte[] initial = (byte[])actor.Creature.Clone();
        Need(Values(identity, CharacterIdentityField.Kit).Contains(0x40010000U), game.Id + " Berserker kit");
        Need(Values(identity, CharacterIdentityField.Kit).Contains(0x00004000U), game.Id + " Barbarian kit");
        Need(Values(identity, CharacterIdentityField.RacialEnemy).Length > 10, game.Id + " game-specific racial enemies");
        Need(!identity.Set(CharacterIdentityField.Kit, 0x40010000) && actor.Creature.SequenceEqual(initial), "no-op must be byte-identical");
        Need(identity.Set(CharacterIdentityField.Gender, 2), "update female");
        Need(actor.Creature[0x237] == 2 && actor.Creature[0x275] == 2 &&
            BitConverter.ToUInt32(actor.Creature, 0x28) == 0x6110, "gender fields and female animation");
        Need(identity.Set(CharacterIdentityField.Race, 2) &&
            BitConverter.ToUInt32(actor.Creature, 0x28) == 0x6111, "race and compatible animation");
        Need(identity.Set(CharacterIdentityField.Alignment, 0x31), "update alignment");
        uint enemy = identity.Choices(CharacterIdentityField.RacialEnemy)[1].Value;
        Need(identity.Set(CharacterIdentityField.RacialEnemy, enemy), "update racial enemy");

        Need(identity.Set(CharacterIdentityField.Class, 1) && identity.Get(CharacterIdentityField.Kit) == 0x40000000,
            "class should clear old kit to a valid base kit");
        Need(Values(identity, CharacterIdentityField.Kit).Contains(0x00800000U) &&
            Values(identity, CharacterIdentityField.Kit).Contains(0x00008000U) &&
            !Values(identity, CharacterIdentityField.Kit).Contains(0x40010000U), "mage kit encodings and class filter");
        Need(identity.Set(CharacterIdentityField.Kit, 0x00008000), "apply Wild Mage");
        var expected = (byte[])initial.Clone();
        expected[0x237] = expected[0x275] = expected[0x272] = 2;
        expected[0x273] = 1;
        expected[0x27B] = 0x31;
        expected[0x241] = (byte)enemy;
        SaveData.PutUInt32(expected, 0x28, 0x6111);
        SaveData.PutUInt32(expected, 0x244, 0x8000);
        Need(actor.Creature.SequenceEqual(expected), "only intended bytes should change");
        byte[] modified = actor.Creature;
        try { identity.Set(CharacterIdentityField.Kit, 0x40010000); throw new Exception("accepted incompatible kit"); }
        catch (InvalidDataException) { }
        Need(Object.ReferenceEquals(modified,actor.Creature), "reject invalid kit atomically");

        actor = Character(6, 0x12345678);
        identity = new CharacterIdentity(actor, resources);
        Need(Values(identity, CharacterIdentityField.Kit).Contains(0x12345678U), "legacy/mod kit displayed");
        SaveData.PutUInt32(actor.Creature, 0x28, 0x6404);
        Need(identity.Set(CharacterIdentityField.Gender, 2) && BitConverter.ToUInt32(actor.Creature, 0x28) == 0x6404 &&
            identity.Get(CharacterIdentityField.Kit) == 0x12345678, "preserve special animations and unknown kit");
        actor = Character(7, 0x40000000);
        identity = new CharacterIdentity(actor, resources);
        Need(Values(identity, CharacterIdentityField.Class).SequenceEqual(new[] { 7U }) &&
            Values(identity, CharacterIdentityField.Kit).SequenceEqual(new[] { 0x40000000U }), "multiclass identity preserved");
        actor = Character(4, 0);
        SaveData.PutUInt32(actor.Creature, 0x10, 0x0010);
        identity = new CharacterIdentity(actor, resources);
        Need(Values(identity, CharacterIdentityField.Class).SequenceEqual(new[] { 4U }), "dual-class history preserved");
        Console.WriteLine(game.Id + ": installed kit values, class, race, gender, standard animation and protected identity PASS");
    }

    private static void VerifySave(string path)
    {
        byte[] original = File.ReadAllBytes(path);
        SaveData save = SaveData.Parse(original);
        Actor selected = save.Actors[0];
        byte[][] previousMembers = save.Actors.Select(actor => (byte[])actor.Creature.Clone()).ToArray();
        var identity = new CharacterIdentity(selected, null);
        uint replacement = identity.Get(CharacterIdentityField.Alignment) == 0x31 ? 0x22U : 0x31U;
        Need(identity.Set(CharacterIdentityField.Alignment, replacement), "update actual slot copy");
        SaveData reopened = SaveData.Parse(save.Bytes);
        Need(new CharacterIdentity(reopened.Actors[0], null).Get(CharacterIdentityField.Alignment) == replacement,
            "reopened slot reads changed alignment");
        Need(reopened.Actors.Count == previousMembers.Length, "retain party size");
        for (int index = 1; index < previousMembers.Length; index++)
            Need(reopened.Actors[index].Creature.SequenceEqual(previousMembers[index]), "other character changed");
        Need(File.ReadAllBytes(path).SequenceEqual(original), "slot file changed during isolated roundtrip");
        Console.WriteLine(Path.GetFileName(Path.GetDirectoryName(path)) + ": read-only slot and roundtrip PASS");
    }

    public static int Main(string[] args)
    {
        foreach (var game in GameProfile.All)
            VerifyCatalog(game, new ResourceCatalog(game.FindInstalls().First(), "zh_CN"));
        foreach (string path in args) VerifySave(path);
        return 0;
    }
}
