using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text;

namespace ThreeRealms
{
    internal static class ResourceChecks
    {
        static void Check(bool expected, string label)
        {
            if (!expected) throw new InvalidDataException(label);
        }

        static void Add(ZipArchive zip, string path, byte[] bytes)
        {
            using(var entry=zip.CreateEntry(path,CompressionLevel.Fastest).Open())entry.Write(bytes,0,bytes.Length);
        }

        static string ItemPath(string game, ItemDesign design)
        {
            return Path.Combine(game,"override",design.Code+".itm");
        }

        static string TextPath(string game, string language)
        {
            return Path.Combine(game,"lang",language,"dialog.tlk");
        }

        static void CheckEffectLookups(string temporary)
        {
            string fixture = Path.Combine(temporary, "effect-resource-choices");
            string locale = Path.Combine(fixture, "lang", "zh_TW");
            string overrides = Path.Combine(fixture, "override");
            Directory.CreateDirectory(locale);
            Directory.CreateDirectory(overrides);
            using (var key = new BinaryWriter(File.Create(Path.Combine(fixture, "chitin.key"))))
            {
                key.Write(Encoding.ASCII.GetBytes("KEY V1  "));
                key.Write(new byte[8]);
                key.Write(24);
                key.Write(24);
            }
            string textFile = Path.Combine(locale, "dialog.tlk");
            WriteLookupDialog(textFile, "", "中毒了", "毒素抗性", "疾病");
            File.WriteAllText(Path.Combine(overrides, "gender.ids"),
                "IDS V1.0\n3\n0x9 SUMMONED_DEMON // stock value\n9 DEMON_ALIAS\n42 MY_CUSTOM_CREATURE");
            File.WriteAllText(Path.Combine(overrides, "alignmen.ids"), "15\n 0x03 MASK_EVIL\n0x11 LAWFUL_GOOD");
            File.WriteAllText(Path.Combine(overrides, "kit.ids"), "IDS\n-2147483648 WILDMAGE");
            File.WriteAllText(Path.Combine(overrides, "race.ids"),
                "IDS V1.0\n113 OGRE\n122 LYCANTHROPE\n129 TROLL\n530 MOD_CREATURE");
            File.WriteAllText(Path.Combine(overrides, "class.ids"), "IDS V1.0\n202 LONG_BOW\n202 MAGE_ALL");
            string customTextFile = Path.Combine(fixture, "custom.tlk");
            WriteLookupDialog(customTextFile, "", "受到毒素影響");
            var catalog = new ResourceCatalog(fixture, "zh_TW", customTextFile);

            var genders = catalog.EffectCreatureChoices(7).ToArray();
            Check(genders.Length == 2 && genders[0].Value == 9 && genders[0].Label == "召喚的惡魔" &&
                genders[0].Help.Contains("DEMON_ALIAS") && genders[1].Value == 42 &&
                genders[1].Label == "MY CUSTOM CREATURE", "effect IDS hex, aliases and custom override");
            Check(catalog.EffectCreatureChoices(8).First().Label == "所有邪惡陣營" &&
                catalog.EffectCreatureChoices(9).Single().Label == "狂野法師" &&
                catalog.EffectCreatureChoices(9).Single().Value == 0x80000000L &&
                !catalog.EffectCreatureChoices(UInt32.MaxValue).Any(), "effect IDS fallback, signed encoding, unknown table");
            var races = catalog.EffectCreatureChoices(4).ToDictionary(choice => choice.Value);
            Check(races[113].Label == "食人魔" && races[113].Help.Contains("OGRE") &&
                races[122].Label == "獸化人類" && races[122].Help.Contains("LYCANTHROPE") &&
                races[129].Label == "巨魔（食人魔類）" && races[129].Help.Contains("TROLL") &&
                races[530].Label == "MOD CREATURE", "effect race localization, search aliases and unknown symbols");
            var role = catalog.EffectCreatureChoices(5).Single();
            Check(role.Value == 202 && role.Label == "所有法師類" &&
                role.Help.Contains("LONG_BOW") && role.Help.Contains("MAGE_ALL"),
                "effect class alias prefers the creature matching rule");
            Check(catalog.FindEffectTexts("#1", 20).Single().Value == "受到毒素影響" &&
                catalog.FindEffectTexts("3", 20).Single().Value == "疾病", "effect TLK exact, custom and base fallback");
            Check(catalog.FindEffectTexts("毒素", 1).Single().Key == 1 &&
                catalog.FindEffectTexts("毒素", 2).Select(row => row.Key).SequenceEqual(new[] { 1, 2 }) &&
                !catalog.FindEffectTexts("毒", 20).Any() && !catalog.FindEffectTexts("99", 20).Any(),
                "effect TLK search, result limit and invalid reference");
        }

        static void WriteLookupDialog(string path, params string[] lines)
        {
            var entries = lines.Select(Encoding.UTF8.GetBytes).ToArray();
            using (var writer = new BinaryWriter(File.Create(path)))
            {
                writer.Write(Encoding.ASCII.GetBytes("TLK V1  "));
                writer.Write((ushort)0);
                writer.Write(entries.Length);
                writer.Write(18 + entries.Length * 26);
                int offset = 0;
                foreach (byte[] entry in entries)
                {
                    writer.Write((ushort)(entry.Length == 0 ? 0 : 1));
                    writer.Write(new byte[16]);
                    writer.Write(offset);
                    writer.Write(entry.Length);
                    offset += entry.Length;
                }
                foreach (byte[] entry in entries) writer.Write(entry);
            }
        }

        static void CheckNoOp(string game, string language, ItemDesign design, string exe, params string[] paths)
        {
            byte[][] saved=paths.Select(File.ReadAllBytes).ToArray();
            var timestamps=paths.Select(File.GetLastWriteTimeUtc).ToArray();
            Check(!ItemWorkshop.Apply(game,language,design,exe),"unchanged design must report no-op");
            Check(paths.Select((path,index)=>
                File.ReadAllBytes(path).SequenceEqual(saved[index]) &&
                File.GetLastWriteTimeUtc(path)==timestamps[index]).All(match=>match),
                "unchanged design rewrote the game or installation history");
        }

        static string[] ActiveMods(string log)
        {
            return File.ReadLines(log).Where(line=>line.TrimStart().StartsWith("~",StringComparison.Ordinal)).ToArray();
        }

        static void RecoverCompletedRevision(string game, string language, ItemDesign design, string exe,
            byte[] previousItemBytes)
        {
            string originalMod="TR"+design.Code;
            string revision=Directory.GetDirectories(game,originalMod+"U*").Select(Path.GetFileName).Single();
            string receipt=Path.Combine(game,revision,"editor.sha256");
            string pending=Path.Combine(game,originalMod,"editor.pending");
            string log=Path.Combine(game,"weidu.log"), table=TextPath(game,language);
            byte[] logBefore=File.ReadAllBytes(log), tableBefore=File.ReadAllBytes(table);
            var methods=BindingFlags.NonPublic|BindingFlags.Static;
            // Recreate the on-disk state after WeiDU commits but before the editor saves its receipt.
            string payload=(string)typeof(ItemWorkshop).GetMethod("PayloadHash",methods)
                .Invoke(null,new object[]{design.Data,design.Name,design.Description});
            string package=(string)typeof(ItemWorkshop).GetMethod("PackageHash",methods)
                .Invoke(null,new object[]{game,revision});
            File.WriteAllLines(pending,new[]{revision,ItemWorkshop.Digest(previousItemBytes),payload,package,language});
            File.Delete(receipt);
            ItemWorkshop.Apply(game,language,design,exe);
            Check(!File.Exists(pending) && File.ReadAllText(receipt).Trim()==ItemWorkshop.Digest(File.ReadAllBytes(ItemPath(game,design))),
                "retry did not recover the receipt for a committed revision");
            Check(File.ReadAllBytes(log).SequenceEqual(logBefore) && File.ReadAllBytes(table).SequenceEqual(tableBefore),
                "resuming a committed revision replayed WeiDU");
        }

        static void ReapplyEarlierItem(string game, string language, ItemDesign design, ItemInfo sword, string exe)
        {
            var second=ItemDesign.FromItem("IWDEE",sword);
            // Shared text makes an in-place edit of the old string references observable in the second item.
            second.Name=design.Name;second.Description=design.Description;
            Check(ItemWorkshop.Apply(game,language,second,exe),"second item did not install");
            string log=Path.Combine(game,"weidu.log"), table=TextPath(game,language);
            string firstPath=ItemPath(game,design), secondPath=ItemPath(game,second);
            var secondBefore=ResourceCatalog.Open(game,language).Find(second.Code);
            var secondWriteTime=File.GetLastWriteTimeUtc(secondPath);
            var activeBefore=ActiveMods(log);
            byte[] firstBefore=File.ReadAllBytes(firstPath);
            Check(secondBefore!=null && secondBefore.Name==design.Name && secondBefore.Description==design.Description,
                "second item's original text was not installed");
            CheckNoOp(game,language,design,exe,log,table,firstPath,secondPath);

            design.Name="第二次套用";
            design.Description="已更新的繁中敘述\n保留原物品代碼";
            ItemBytes.PutU16(design.Data,sword.Abilities[0].Offset+0x1a,17);
            Check(ItemWorkshop.Apply(game,language,design,exe),"earlier item update did not report a change");
            var catalog=ResourceCatalog.Open(game,language);
            var updated=catalog.Find(design.Code);
            var secondAfter=catalog.Find(second.Code);
            Check(updated!=null && updated.Name==design.Name &&
                ItemDesign.SameDescription(updated.Description,design.Description) && updated.Abilities[0].DamageBonus==17,
                "earlier item's name, description or damage did not update at the same resource code");
            Check(secondAfter!=null && secondAfter.CopyData().SequenceEqual(secondBefore.CopyData()) &&
                secondAfter.Name==secondBefore.Name && secondAfter.Description==secondBefore.Description &&
                File.GetLastWriteTimeUtc(secondPath)==secondWriteTime,"updating the earlier item replayed or altered the other item");
            var activeAfter=ActiveMods(log);
            Check(activeAfter.Length==activeBefore.Length+1 && activeAfter.Take(activeBefore.Length).SequenceEqual(activeBefore),
                "the original WeiDU component order changed");
            CheckNoOp(game,language,design,exe,log,table,firstPath,secondPath);
            RecoverCompletedRevision(game,language,design,exe,firstBefore);
            CheckNoOp(game,language,design,exe,log,table,firstPath,secondPath);
        }

        static void CheckLockedTextRetry(string game, string language, ItemInfo sword, string exe)
        {
            var d=ItemDesign.FromItem("IWDEE",sword);
            d.Name="文字表鎖定測試";
            d.Description="用新字串驗證寫入與復原。";
            string itm=ItemPath(game,d), tlk=TextPath(game,language), log=Path.Combine(game,"weidu.log");
            string folder=Path.Combine(game,"TR"+d.Code);
            for (int pass=0;pass<2;pass++)
            {
                var logBefore=File.ReadAllBytes(log);
                var tlkBefore=File.ReadAllBytes(tlk);
                var previous=File.Exists(itm) ? File.ReadAllBytes(itm) : null;
                var packages=Directory.GetDirectories(game,"TR"+d.Code+"*");
                if (pass==1) d.Name+="（更新）";

                string error=null;
                using(File.Open(tlk,FileMode.Open,FileAccess.Read,FileShare.Read))
                {
                    try { ItemWorkshop.Apply(game,language,d,exe); }
                    catch(IOException ex) { error=ex.Message; }
                }
                Check(error!=null && error.Contains("沿用遊戲名稱與說明"),"lock failure did not identify the blocked text table: "+error);
                Check(logBefore.SequenceEqual(File.ReadAllBytes(log)) && tlkBefore.SequenceEqual(File.ReadAllBytes(tlk)) &&
                    (previous==null ? !File.Exists(itm) : File.ReadAllBytes(itm).SequenceEqual(previous)) &&
                    packages.SequenceEqual(Directory.GetDirectories(game,"TR"+d.Code+"*")) &&
                    !File.Exists(Path.Combine(folder,"editor.pending")),"a blocked text table left a partial installation");
                Check(ItemWorkshop.Apply(game,language,d,exe) &&
                    d.MatchesInstalled(ResourceCatalog.Open(game,language).Find(d.Code)),"retry after releasing the text table did not apply");
                CheckNoOp(game,language,d,exe,log,tlk,itm);
            }
        }

        static void ApplyUsingGameText(string game, string language, ItemInfo sword, string exe, string drafts)
        {
            var draft=ItemDesign.FromItem("IWDEE",sword);
            draft.Name="保留在草稿的名稱";
            draft.Description="保留在草稿的說明";
            draft.UseGameText=true;
            var saved=ItemWorkshop.Load(ItemWorkshop.Save(drafts,draft),"IWDEE");
            Check(saved.UseGameText && saved.Name==draft.Name && saved.Description==draft.Description,
                "existing text selection or draft text was lost");

            string table=TextPath(game,language);
            byte[] before=File.ReadAllBytes(table);
            using(File.Open(table,FileMode.Open,FileAccess.Read,FileShare.Read))
            {
                Check(ItemWorkshop.Apply(game,language,saved,exe),"existing text install with locked table");
                var installed=ResourceCatalog.Open(game,language).Find(saved.Code);
                Check(saved.MatchesInstalled(installed) && Inventory.CanAdd(installed) &&
                    installed.Name==sword.Name && installed.Description==sword.Description,"stock text install");
                ItemBytes.PutU32(saved.Data,0x34,234567);
                Check(ItemWorkshop.Apply(game,language,saved,exe),"existing text update with locked table");
                var updated=ResourceCatalog.Open(game,language).Find(saved.Code);
                Check(saved.MatchesInstalled(updated) && updated.Price==234567 &&
                    updated.Name==installed.Name && updated.Description==installed.Description &&
                    before.SequenceEqual(File.ReadAllBytes(table)),"number-only update changed existing text or TLK");
            }

            saved.UseGameText=false;
            Check(ItemWorkshop.Apply(game,language,saved,exe) &&
                saved.MatchesInstalled(ResourceCatalog.Open(game,language).Find(saved.Code)),"restoring custom text after unlock");
        }

        static void PackedCopyTest(string game, ItemInfo sword, string language, string exe)
        {
            string dir=Path.Combine(game,"dlc");Directory.CreateDirectory(dir);
            string addon=Path.Combine(dir,"fixture-dlc-"+Guid.NewGuid().ToString("N")+".zip");
            byte[] original=sword.CopyData();
            ItemBytes.PutU32(original,0x34,1234567);
            byte[] key=new byte[24+12+14+10], bif=new byte[36+original.Length];
            Buffer.BlockCopy(Encoding.ASCII.GetBytes("KEY V1  "),0,key,0,8);
            ItemBytes.PutU32(key,8,1);ItemBytes.PutU32(key,12,1);ItemBytes.PutU32(key,16,24);ItemBytes.PutU32(key,20,36);
            ItemBytes.PutU32(key,24,(uint)bif.Length);ItemBytes.PutU32(key,28,50);ItemBytes.PutU16(key,32,10);
            Buffer.BlockCopy(Encoding.ASCII.GetBytes("QTEST001"),0,key,36,8);ItemBytes.PutU16(key,44,1005);
            Buffer.BlockCopy(Encoding.ASCII.GetBytes("check.bif"),0,key,50,9);
            Buffer.BlockCopy(Encoding.ASCII.GetBytes("BIFFV1  "),0,bif,0,8);ItemBytes.PutU32(bif,8,1);ItemBytes.PutU32(bif,16,20);
            ItemBytes.PutU32(bif,24,36);ItemBytes.PutU32(bif,28,(uint)original.Length);ItemBytes.PutU16(bif,32,1005);
            Buffer.BlockCopy(original,0,bif,36,original.Length);
            string tlkFile=TextPath(game,language);
            byte[] tlk=File.ReadAllBytes(tlkFile);
            ItemDesign inherited;
            using(var zip=ZipFile.Open(addon,ZipArchiveMode.Create))
            {
                Add(zip,"mod.key",key);Add(zip,"check.bif",bif);Add(zip,"lang/"+language+"/dialog.tlk",tlk);
            }
            try
            {
                var withDlc=ResourceCatalog.Open(game,language);
                var packed=withDlc.Find("QTEST001");
                Check(packed!=null&&packed.Price==1234567,"packed KEY / BIF / ITM / TLK");
                inherited=ItemDesign.FromItem("IWDEE",packed);
                ItemBytes.PutU32(inherited.Data,0x34,1234568);
                Check(ItemWorkshop.Apply(game,language,inherited,exe),"packed design did not install");
                Check(ResourceCatalog.Open(game,language).Find(inherited.Code).Price==1234568,"packed design inherited stringrefs");
                CheckNoOp(game,language,inherited,exe,tlkFile,ItemPath(game,inherited),Path.Combine(game,"weidu.log"));
                ItemBytes.PutU32(inherited.Data,0x34,1234569);
                Check(ItemWorkshop.Apply(game,language,inherited,exe),"packed design did not update");
                Check(ResourceCatalog.Open(game,language).Find(inherited.Code).Price==1234569,"packed update failed to read back");
                Check(tlk.SequenceEqual(File.ReadAllBytes(tlkFile)),"unchanged base TLK");
                inherited.Name="變更新字串";
                try {ItemWorkshop.Apply(game,language,inherited,exe);throw new Exception("unmerged string conflict accepted");} catch(IOException) {}
            }
            finally { File.Delete(addon); }
            Check(ItemWorkshop.Apply(game,language,inherited,exe),"old fallback install could not transition to WeiDU");
            var adopted=ResourceCatalog.Open(game,language).Find(inherited.Code);
            Check(adopted!=null && adopted.Name==inherited.Name && adopted.Price==1234569,
                "fallback transition did not preserve the resource code and price");
            CheckNoOp(game,language,inherited,exe,tlkFile,ItemPath(game,inherited),Path.Combine(game,"weidu.log"));
        }

        // args: source IWDEE installation (read only), dedicated temp root, isolated
        // copy inside that root (writable), bundled WeiDU executable.
        public static int Main(string[] args)
        {
            if(args.Length!=4)throw new ArgumentException("Expected source game, temp directory, writable game copy, WeiDU.");
            string game=Path.GetFullPath(args[2]), temporary=Path.GetFullPath(args[1]).TrimEnd(Path.DirectorySeparatorChar);
            Check(temporary.StartsWith(Path.GetTempPath(),StringComparison.OrdinalIgnoreCase) &&
                game.StartsWith(temporary+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase) &&
                !game.Equals(Path.GetFullPath(args[0]),StringComparison.OrdinalIgnoreCase),"expected isolated temp game");
            CheckEffectLookups(temporary);
            var catalog=ResourceCatalog.Open(args[0]);
            var sword=catalog.Find("SW1H01");
            Check(sword!=null && sword.HasDisplayName && sword.Abilities.Count>0,"read stock weapon");
            var d=ItemDesign.FromItem("IWDEE",sword); d.Name="驗證之劍"; d.Description="測試敘述（繁體中文）";
            string local=Path.Combine(temporary,"draft");
            string file=ItemWorkshop.Save(local,d);
            var before=ItemWorkshop.Load(file,"IWDEE");
            Check(before.Data.SequenceEqual(sword.CopyData()),"draft file");
            int ability=sword.Abilities[0].Offset;
            ItemBytes.PutU16(d.Data,ability+0x1a,14);
            var effect=new byte[48];effect[0]=12;effect[2]=2;effect[0x12]=100;
            var list=EquipmentEffects.Read(d.Data,ability).ToList();
            list.Add(effect);d.Data=EquipmentEffects.Write(d.Data,list,ability);
            Check(EquipmentEffects.Read(d.Data,ability).Last().SequenceEqual(effect),"edit effect range");
            ItemWorkshop.Save(local,d);
            string backup=Directory.GetFiles(Path.Combine(local,"歷次備份"),d.Code+".xml.*.bak").Single();
            Check(ItemWorkshop.ReadBackup(backup,"IWDEE").Data.SequenceEqual(before.Data),"validated draft backup");
            try {ItemWorkshop.Save(local,before);throw new Exception("stale draft save accepted");} catch(IOException) {}
            Check(ItemWorkshop.Apply(game,catalog.Language,d,args[3]),"first item did not install");
            var installed=ResourceCatalog.Open(game,catalog.Language).Find(d.Code);
            Check(installed!=null && installed.Name==d.Name && installed.Description==d.Description && installed.Abilities[0].DamageBonus==14,"deployed item");
            ReapplyEarlierItem(game,catalog.Language,d,sword,args[3]);
            CheckLockedTextRetry(game,catalog.Language,sword,args[3]);
            ApplyUsingGameText(game,catalog.Language,sword,args[3],local);
            PackedCopyTest(game,sword,catalog.Language,args[3]);
            Console.WriteLine("PASS: "+catalog.Items.Count+" stock items; effect IDS and text lookups, draft, effect, guarded backup, independent reapply, interrupted receipt, locked text retry, reuse of game text and packed DLC");
            return 0;
        }
    }
}
