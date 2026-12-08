using System;
using System.IO;
using System.Linq;
using System.Text;
using ThreeRealms;

// Reads the supplied installations (or auto-discovered installations). All item edits stay in memory.
internal static class ItemMagicChecks
{
    static void Need(bool condition, string value) { if (!condition) throw new InvalidDataException(value); }
    static void Matches(byte[] effect, SpellInfo spell, bool active, int chance)
    {
        int opcode=spell.Target==4 ? 148 : 146;
        int target=spell.Target==4 || spell.Target==5 || spell.Target==7 ? (active ? 1 : 9) : 2;
        Need(ItemBytes.U16(effect,0)==opcode && effect[2]==target && ItemBytes.U32(effect,8)==1 &&
            effect[12]==1 && effect[18]==chance-1 && effect[19]==0 &&
            Encoding.ASCII.GetString(effect,20,8).TrimEnd('\0')==spell.Code,"Spell trigger fields");
    }
    static bool EqualEffects(byte[][] a,byte[][] b)
    {
        return a.Length==b.Length && a.Select((v,i)=>v.SequenceEqual(b[i])).All(s=>s);
    }
    static void PreserveRanges(ResourceCatalog cat, SpellInfo spell)
    {
        int hitCount=0, activeCount=0, multiple=0, worn=0, withOtherEffects=0;
        string hitExample=null, activeExample=null;
        foreach (var template in cat.Items)
        {
            byte[] input=template.CopyData();
            var headers=template.Abilities;
            var oldWorn=EquipmentEffects.Read(input);
            var oldEffects=headers.Select(a=>EquipmentEffects.Read(input,a.Offset)).ToArray();
            for(int i=0;i<headers.Count;i++)
            {
                var a=headers[i];
                if (a.UseLocation!=1 || (a.AttackType!=1 && a.AttackType!=2 && a.AttackType!=4) ||
                    oldEffects[i].Length==0 || oldEffects[i].Length>=EquipmentEffects.MaxAbilityEffects) continue;
                var d=ItemDesign.FromItem("BGEE",template);
                ItemMagic.ApplyHit(d,i,spell,33);
                var edited=d.Inspect();
                Need(edited.Abilities.Count==headers.Count && EqualEffects(oldWorn,EquipmentEffects.Read(d.Data)),
                    "Original wearing effects after hit edit "+template.Code);
                for(int j=0;j<headers.Count;j++)
                {
                    var actual=EquipmentEffects.Read(d.Data,edited.Abilities[j].Offset);
                    if(j==i)
                    {
                        Need(actual.Length==oldEffects[j].Length+1 && EqualEffects(oldEffects[j],actual.Take(actual.Length-1).ToArray()),
                            "Original on-hit effects "+template.Code);
                        Matches(actual.Last(),spell,false,33);
                    }
                    else Need(EqualEffects(oldEffects[j],actual),"Other ability effects after hit edit "+template.Code);
                    CheckAbilityHeader(input,headers[j].Offset,d.Data,edited.Abilities[j].Offset,template.Code);
                }
                hitCount++;
                if(oldWorn.Length>0) worn++;
                if(headers.Count>1) multiple++;
                if(oldEffects.Where((v,n)=>n!=i).Any(v=>v.Length>0)) {withOtherEffects++; hitExample=template.Code;}
            }
            if(headers.Count>=3 || template.StackLimit>1 || oldWorn.Length==0 && oldEffects.All(v=>v.Length==0) ||
                headers.Any(a=>a.AttackType==3 && a.UseLocation==3 && a.Charges==0 && a.EffectCount==0 && input[a.Offset+12]==5))
                continue;
            var added=ItemDesign.FromItem("BGEE",template);
            ItemMagic.AddActive(added,spell,3,ItemMagic.Depletion.Keep);
            var activeInfo=added.Inspect();
            Need(activeInfo.Abilities.Count==headers.Count+1 && EqualEffects(oldWorn,EquipmentEffects.Read(added.Data)),
                "Original wearing effects after adding ability "+template.Code);
            for(int j=0;j<headers.Count;j++)
            {
                Need(EqualEffects(oldEffects[j],EquipmentEffects.Read(added.Data,activeInfo.Abilities[j].Offset)),
                    "Other ability effects after active edit "+template.Code);
                CheckAbilityHeader(input,headers[j].Offset,added.Data,activeInfo.Abilities[j].Offset,template.Code);
            }
            Matches(EquipmentEffects.Read(added.Data,activeInfo.Abilities.Last().Offset).Single(),spell,true,100);
            activeCount++;
            if(oldWorn.Length>0 && oldEffects.Any(v=>v.Length>0))activeExample=template.Code;
        }
        Need(hitCount>0 && activeCount>0 && multiple>0 && worn>0 && withOtherEffects>0,"Missing high-risk coverage");
        Console.WriteLine("Preserved existing effects (byte-for-byte): {0} on-hit edits ({1} also have worn effects, {2} multi-ability, {3} with another nonempty ability, e.g. {4}); {5} active abilities added (e.g. {6})",
            hitCount,worn,multiple,withOtherEffects,hitExample,activeCount,activeExample);
    }
    static void CheckAbilityHeader(byte[] before,int a,byte[] after,int b,string code)
    {
        for(int i=0;i<56;i++)
            if(i<0x1e || i>0x21) Need(before[a+i]==after[b+i],"Original ability header "+code);
    }
    static void Run(string root)
    {
        var cat=ResourceCatalog.Open(root); var item=cat.Find("SW1H01");
        Need(item!=null,"Stock longsword"); byte[] original=item.CopyData();
        var d=ItemDesign.FromItem("BGEE",item);
        var beforeWearing=EquipmentEffects.Read(d.Data);
        int weaponIndex=item.Abilities.ToList().FindIndex(a=>a.UseLocation==1 && a.AttackType==1);
        Need(weaponIndex>=0,"Stock melee entry");
        int weaponOffset=item.Abilities[weaponIndex].Offset;
        byte[][] initialEffects=EquipmentEffects.Read(d.Data,weaponOffset);
        SpellInfo point=cat.Spells.Single(s=>s.Code=="SPWI304"); // fireball
        Need(point.Target==4 && ItemMagic.CanUse(point,false) && point.Name!=point.Code,"Fireball metadata");
        SpellInfo single=cat.Spells.First(s=>ItemMagic.CanUse(s,false) && s.Target==1 && SpellPicker.HasTitle(s));
        SpellInfo self=cat.Spells.First(s=>ItemMagic.CanUse(s,false) && s.Target==5 && SpellPicker.HasTitle(s));
        var placeholders=cat.Spells.Where(s=>s.Name.Trim().Equals("<NO TEXT>",StringComparison.OrdinalIgnoreCase)).ToList();
        foreach(SpellInfo blank in placeholders)
            Need(!SpellPicker.Matches(blank,false,"") && !SpellPicker.Matches(blank,false,blank.Code) &&
                SpellPicker.Matches(blank,true,blank.Code.ToUpperInvariant()) && SpellPicker.DisplayTitle(blank)==blank.Code,
                "Placeholder title must be opt-in and display as resource code: "+blank.Code);
        Need(SpellPicker.Matches(point,false,point.Name) && SpellPicker.DisplayTitle(point)==point.Name,
            "Real spell names remain findable");
        foreach (var spell in new[]{point,single,self})
        {
            ItemMagic.ApplyHit(d,weaponIndex,spell,23);
            Matches(EquipmentEffects.Read(d.Data,weaponOffset).Last(),spell,false,23);
        }
        byte[][] attackEffects=EquipmentEffects.Read(d.Data,weaponOffset);
        Need(attackEffects.Length==initialEffects.Length+3 && EqualEffects(attackEffects.Take(initialEffects.Length).ToArray(),initialEffects),
            "Unrelated on-hit effects preserved");
        ItemMagic.AddActive(d,point,7,ItemMagic.Depletion.RechargeOnRest);
        var info=d.Inspect();
        var active=info.Abilities.Last();
        Need(active.AttackType==3 && active.UseLocation==3 && active.Charges==7 && d.Data[active.Offset+12]==4 &&
            ItemBytes.U16(d.Data,active.Offset+14)==point.Range && ItemBytes.U32(d.Data,active.Offset+0x26)==0x800,
            "Active spell metadata");
        Matches(EquipmentEffects.Read(d.Data,active.Offset).Single(),point,true,100);
        Need(EqualEffects(EquipmentEffects.Read(d.Data,weaponOffset),attackEffects),"Original attacks preserved after inserting active header");
        Need(EqualEffects(EquipmentEffects.Read(d.Data),beforeWearing) && item.CopyData().SequenceEqual(original),"Preserve source and worn effects");
        if (info.Abilities.Count<3)
        {
            ItemMagic.AddActive(d,self,0,ItemMagic.Depletion.Keep);
            var a=d.Inspect().Abilities.Last();
            Need(a.Charges==0 && d.Data[a.Offset+12]==5,"Infinite self spell");
            Matches(EquipmentEffects.Read(d.Data,a.Offset).Single(),self,true,100);
        }
        byte[] full=d.Data; bool blocked=false;
        try { ItemMagic.AddActive(d,single,1,ItemMagic.Depletion.Consume); }
        catch(InvalidOperationException) {blocked=true;}
        Need(blocked && ReferenceEquals(full,d.Data),"Fourth ability blocked atomically");
        var passive=cat.Items.FirstOrDefault(i=>i.StackLimit<=1 && i.Abilities.Count==0 && (i.ItemType==10 || i.ItemType==1) &&
            EquipmentEffects.Read(i.CopyData()).Length>0);
        if(passive!=null)
        {
            var ring=ItemDesign.FromItem("BGEE",passive); var buffs=EquipmentEffects.Read(ring.Data);
            ItemMagic.AddActive(ring,single,2,ItemMagic.Depletion.Consume);
            var a=ring.Inspect().Abilities.Single();
            Matches(EquipmentEffects.Read(ring.Data,a.Offset).Single(),single,true,100);
            Need(ItemBytes.U16(ring.Data,a.Offset+0x24)==1 && EqualEffects(buffs,EquipmentEffects.Read(ring.Data)),
                "Passive item equipped effects preserved, single-target active cast");
        }
        Console.WriteLine("{0}: {1} spells, {2} named valid on-hit options, {3} named active options; Fireball={4}, range={5}, icon={6}; hit/active tests PASS",
            Path.GetFileName(root),cat.Spells.Count,cat.Spells.Count(s=>SpellPicker.HasTitle(s) && ItemMagic.CanUse(s,false)),
            cat.Spells.Count(s=>SpellPicker.HasTitle(s) && ItemMagic.CanUse(s,true)),point.Name,point.Range,point.Icon);
        Console.WriteLine("Empty-name sentinel resources checked: "+placeholders.Count);
        PreserveRanges(cat,point);
    }
    public static void Main(string[] args)
    {
        string[] roots=args.Length>0 ? args : GameProfile.All.SelectMany(g=>g.FindInstalls().Take(1)).ToArray();
        Need(roots.Length>0,"No installations to inspect");
        foreach (var root in roots)Run(root);
    }
}
