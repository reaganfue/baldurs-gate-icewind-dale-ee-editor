using System;
using System.IO;
using System.Linq;
using System.Text;
using ThreeRealms;

internal static class CharacterSkillsChecks
{
    static void Require(bool result, string context)
    {
        if (!result) throw new InvalidDataException(context);
    }

    static void Put(byte[] data, int at, uint value)
    {
        SaveData.PutUInt32(data,at,value);
    }

    static int Read(byte[] data, int at) { return BitConverter.ToInt32(data,at); }

    static byte[] Fixture(int version, int count)
    {
        int stride=version==1 ? 264 : 48;
        int slots=Actor.HeaderSize+count*stride;
        var result=new byte[slots+80];
        Encoding.ASCII.GetBytes("CRE V1.0").CopyTo(result,0);
        result[0x33]=(byte)version;
        Put(result,0x2C4,Actor.HeaderSize);
        Put(result,0x2C8,(uint)count);
        Put(result,0x2B8,(uint)slots);
        for(int i=0;i<80;i++)result[slots+i]=255;
        return result;
    }

    static void Effect(byte[] data, int row, int code, uint points, int timing, bool fromItem=false)
    {
        bool v2=data[0x33]!=0;
        int at=Actor.HeaderSize+row*(v2 ? 264 : 48);
        if (v2)
        {
            Put(data,at+8,233);
            data[at+0x0C]=1;
            data[at+0x1C]=(byte)timing;
            data[at+0x24]=100;
            data[at+0x54]=2;
            if (fromItem) { data[at+0x88]=2; data[at+0x8C]=(byte)'Q'; }
        }
        else
        {
            data[at]=233;
            data[at+2]=1;
            data[at+0x0C]=(byte)timing;
            data[at+0x12]=100;
        }
        int amount=at+(v2 ? 0x14 : 4);
        Put(data,amount,points);
        Put(data,amount+4,(uint)code);
    }

    static void Synthetic()
    {
        const int oldOffset=Actor.HeaderSize;
        var creature=Fixture(1,4);
        // Original class was Thief. Preserve original class pips and every other bit.
        Put(creature,0x10,1u<<6);
        Effect(creature,0,90,0x1031,9);
        creature[oldOffset+0x2C]=(byte)' ';
        creature[oldOffset+0x8F]=(byte)'-';
        Effect(creature,1,90,6,2,true);
        Effect(creature,2,91,6,9,true);
        Effect(creature,3,119,2,9);
        var baseline=(byte[])creature.Clone();
        Require(CharacterSkills.ProficiencyIssue(creature)==null,"invalid synthetic CRE");
        Require(CharacterSkills.GetProficiency(creature,90)==1 && CharacterSkills.GetProficiency(creature,90,true)==6,
            "packed active and original class pips");
        Require(CharacterSkills.GetProficiency(creature,91)==0,"item-sourced permanent effect counted as learned");
        Require(CharacterSkills.ProficiencyIssue(creature,90)==null,"transient item effect counted as duplicate");
        Require(!CharacterSkills.HasOldProficiency(creature,114),"weapon styles should share one value");
        Require(ReferenceEquals(CharacterSkills.SetProficiency(creature,90,1),creature),"no-op allocated a replacement");
        var changed=CharacterSkills.SetProficiency(creature,90,4);
        Require(Read(changed,oldOffset+0x14)==0x1034 && changed.Length==creature.Length,"active edit changed other bits");
        Require(changed[oldOffset+0x2C]==(byte)' ' && changed[oldOffset+0x8F]==(byte)'-',
            "original BG2 padding after a blank resref changed");
        var oldChanged=CharacterSkills.SetProficiency(changed,90,5,true);
        Require(Read(oldChanged,oldOffset+0x14)==0x102C && CharacterSkills.GetProficiency(oldChanged,90)==4,
            "original edit changed active class pips");
        var added=CharacterSkills.SetProficiency(oldChanged,114,3);
        int slots=Read(added,0x2B8);
        Require(Read(added,0x2C8)==5 && slots==Read(creature,0x2B8)+264 &&
            CharacterSkills.GetProficiency(added,114)==3,"new style not added or slots pointer not relocated");
        Require(added.Skip(oldOffset+264).Take(264*3).SequenceEqual(creature.Skip(oldOffset+264).Take(264*3)),
            "unrelated, temporary, or item proficiency effect changed");
        Require(added.Skip(slots).SequenceEqual(creature.Skip(Read(creature,0x2B8))),"inventory slots changed");
        Require(baseline.SequenceEqual(creature),"source creature changed");
        var zero=CharacterSkills.SetProficiency(added,114,0);
        Require(CharacterSkills.GetProficiency(zero,114)==0,"style cannot be cleared");

        var legacy=Fixture(0,1);
        Effect(legacy,0,89,1,9);
        var legacyAdded=CharacterSkills.SetProficiency(legacy,90,3);
        Require(legacyAdded[0x33]==0 && legacyAdded.Length==legacy.Length+48 &&
            CharacterSkills.GetProficiency(legacyAdded,89)==1 && CharacterSkills.GetProficiency(legacyAdded,90)==3,
            "legacy effect table not preserved");
        var empty=Fixture(0,0);
        var first=CharacterSkills.SetProficiency(empty,92,5);
        Require(first[0x33]==1 && first.Length==empty.Length+264 &&
            CharacterSkills.GetProficiency(first,92)==5,"first learned proficiency record not added");
        var lore=CharacterSkills.SetRogueSkill(first,0x66,100);
        Require(lore.Where((b,i)=>i!=0x66).SequenceEqual(first.Where((b,i)=>i!=0x66)) &&
            CharacterSkills.GetRogueSkill(lore,0x66)==100,"lore modified another base stat");
        var thief=CharacterSkills.SetRogueSkill(lore,0x6A,225);
        Require(CharacterSkills.GetRogueSkill(thief,0x6A)==225 && CharacterSkills.GetRogueSkill(thief,0x66)==100,
            "thief skill failed to retain a base score above 100");
        var duplicate=Fixture(1,2);
        Effect(duplicate,0,89,1,9);
        Effect(duplicate,1,89,2,9);
        Require(CharacterSkills.ProficiencyIssue(duplicate,89)!=null,"overlapping permanent effects got no explanation");
        try {
            CharacterSkills.SetProficiency(duplicate,89,3);
            throw new Exception("ambiguous learned effects changed");
        } catch (InvalidOperationException) {}
        Console.WriteLine("PASS: dual-class bits, style, legacy, append relocation, unrelated effects and base scores.");
    }

    static void Actual(string path)
    {
        byte[] bytes=Slot.ReadGam(path);
        var save=SaveData.Parse(bytes);
        int migrated=0;
        foreach (var actor in save.Actors)
        {
            byte[] initial=actor.Creature;
            Require(CharacterSkills.ProficiencyIssue(initial)==null,"cannot read creature sections");
            foreach(var skill in CharacterSkills.WeaponProficiencies)
            {
                int before=CharacterSkills.GetProficiency(actor.Creature,skill.Code);
                if(before>0) migrated++;
                int after=before==4 ? 5 : 4;
                if (CharacterSkills.ProficiencyIssue(actor.Creature,skill.Code)!=null) continue;
                var patched=CharacterSkills.SetProficiency(actor.Creature,skill.Code,after);
                Require(CharacterSkills.GetProficiency(patched,skill.Code)==after,"could not write trained proficiency");
                actor.Creature=patched;
            }
            actor.Creature=CharacterSkills.SetRogueSkill(actor.Creature,0x66,100);
        }
        var reopened=SaveData.Parse(save.Bytes);
        Require(reopened.Actors.Count==save.Actors.Count,"party roster changed");
        for(int i=0;i<reopened.Actors.Count;i++)
            Require(reopened.Actors[i].Creature.SequenceEqual(save.Actors[i].Creature),"save relocation changed creature bytes");
        Require(migrated>0,"sample lacked learned weapon points");
        Require(bytes.SequenceEqual(Slot.ReadGam(path)),"fixture source changed");
        Console.WriteLine("PASS: " + Path.GetFileName(path) + ", " + save.Actors.Count + " actors and " + migrated + " existing weapon proficiencies.");
    }

    public static void Main(string[] args)
    {
        Synthetic();
        foreach(var path in args)
            Actual(path);
    }
}
