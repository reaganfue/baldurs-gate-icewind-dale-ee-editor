using System;
using System.IO;
using System.Linq;
using ThreeRealms;

internal static class ItemRequirementChecks
{
    static void Assert(bool condition, string text)
    {
        if (!condition) throw new InvalidDataException(text);
    }

    static void Check(byte[] item)
    {
        uint flags = BitConverter.ToUInt32(item, 0x1E);
        Assert(ItemRequirements.Apply(item, flags, item[0x31]).SequenceEqual(item), "Unedited result is not identical");
        var groups = ItemRequirements.Classes.Concat(ItemRequirements.Multiclasses).Concat(ItemRequirements.Alignments).ToArray();
        Assert(groups.Length == 25 && groups.Select(v => v.Mask).Distinct().Count() == 25, "Group bits");
        // Includes all nonracial class/ethos bits, leaves every race and kit eligibility bit alone.
        Assert(groups.Aggregate(0u,(value,g) => value | g.Mask) == 0x607FFFFFu, "Managed bitmask");
        foreach (var group in groups)
        {
            uint toggled = flags ^ group.Mask;
            byte[] expected = (byte[])item.Clone();
            Buffer.BlockCopy(BitConverter.GetBytes(toggled), 0, expected, 0x1E, 4);
            Assert(ItemRequirements.Apply(item,toggled,item[0x31]).SequenceEqual(expected), "Single-bit preservation " + group);
        }
        byte proficiency = (byte)(item[0x31] == 95 ? 96 : 95);
        byte[] expectedProf = (byte[])item.Clone();
        expectedProf[0x31] = proficiency;
        byte[] other = ItemRequirements.Apply(item, flags, proficiency);
        Assert(expectedProf.SequenceEqual(other) && ItemRequirements.Apply(other,0,proficiency)[0x31] == proficiency,
            "Proficiency byte isolation");
        int[] minimums = { 5, 18, 76, 17, 13, 12, 11, 16 };
        byte[] expectedMinimums = (byte[])item.Clone();
        ItemBytes.PutU16(expectedMinimums, 0x24, 5);
        ItemBytes.PutU16(expectedMinimums, 0x26, 18);
        expectedMinimums[0x28] = 76;
        expectedMinimums[0x2c] = 17;
        expectedMinimums[0x30] = 13;
        expectedMinimums[0x2a] = 12;
        expectedMinimums[0x2e] = 11;
        ItemBytes.PutU16(expectedMinimums, 0x32, 16);
        byte[] withMinimums = ItemRequirements.Apply(item, flags, item[0x31], minimums);
        Assert(expectedMinimums.SequenceEqual(withMinimums), "Minimums changed unrelated fields");
        Assert(ItemRequirements.DescribeMinimums(withMinimums) ==
            "等級 5、力量 18、卓越力量 76%、敏捷 17、體質 13、智力 12、智慧 11、魅力 16",
            "Minimums did not round-trip");
        Assert(ItemRequirements.DescribeMinimums(ItemRequirements.Apply(item, flags, item[0x31], new int[8])) == "無",
            "Zero minimums must clear restrictions");
        Assert(ItemRequirements.DescribeProficiency(ItemRequirements.Apply(item, flags, 104)) == "長弓",
            "Long Bow proficiency description");
        Assert(flags == BitConverter.ToUInt32(item,0x1E), "Template mutated");
    }

    public static int Main(string[] files)
    {
        var mock = new byte[114];
        new Random(45).NextBytes(mock);
        System.Text.Encoding.ASCII.GetBytes("ITM V1  ").CopyTo(mock,0);
        mock[0x31] = 252;
        Check(mock);
        var preserved = ItemRequirements.Apply(mock, UInt32.MaxValue, 252);
        Assert(preserved[0x31] == 252, "Unknown original must survive");
        try { ItemRequirements.Apply(mock,0,253); throw new Exception("Accepted unknown new value"); }
        catch (InvalidDataException) { }
        try { ItemRequirements.Apply(mock, 0, 252, new int[7]); throw new Exception("Accepted wrong field count"); }
        catch (InvalidDataException) { }
        try { ItemRequirements.Apply(mock, 0, 252, new[] { 1, 18, 0, 256, 0, 0, 0, 0 }); throw new Exception("Accepted overflow"); }
        catch (InvalidDataException) { }
        foreach (string file in files)
        {
            byte[] raw = File.ReadAllBytes(file);
            Check(raw);
            Console.WriteLine("{0}: original proficiency {1}; minimum round-trip, single-bit checks and unknown/kit preservation pass",
                Path.GetFileName(file), raw[0x31]);
        }
        return 0;
    }
}
