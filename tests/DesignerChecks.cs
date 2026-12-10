using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using ThreeRealms;

internal static class DesignerChecks
{
    private static void Need(bool success, string message)
    {
        if (!success) throw new InvalidOperationException(message);
    }

    private static IEnumerable<Control> Children(Control parent)
    {
        foreach (Control child in parent.Controls)
        {
            yield return child;
            foreach (var descendant in Children(child)) yield return descendant;
        }
    }

    private static T Field<T>(Control parent, string name) where T : Control
    {
        return Children(parent).OfType<T>().Single(control => control.AccessibleName == name);
    }

    private static bool SameEffects(IEnumerable<byte[]> a, IEnumerable<byte[]> b)
    {
        return a.Select(Convert.ToBase64String).SequenceEqual(b.Select(Convert.ToBase64String));
    }

    private static void CheckOpcodeDescriptions(ResourceCatalog catalog)
    {
        string game = GameProfile.All.Single(profile => profile.IsValidInstall(catalog.Root)).Id;
        CheckEffectParameterPreview(catalog, game);
        CheckLocalizedEffectFields(catalog, game);
        CheckLocalizedWeaponText(catalog, game);
        CheckSpellImmunity(catalog, game);
        CheckCreatureEffects(catalog, game);
        var boot = catalog.Find("BDBOOT05");
        foreach (int opcode in new[] { 142, 176, 309 })
            Need(EffectOpcodeCatalog.Choices(game).Any(choice => choice.Code == opcode), "Missing common opcode.");
        Need(EffectSemantics.ParameterChoices(game, 176, 2).Select(choice => choice.Value)
            .SequenceEqual(new long[] { 0, 1, 2, 5 }), "Movement modes are incomplete.");
        Need(EffectSemantics.ParameterChoices(game, 142, 2).Any(choice =>
            choice.Value == (game == "IWDEE" ? 193 : 195) && choice.Label == "移動速度提高"), "Game-specific icon mapping is wrong.");
        if (game != "BGEE" || boot == null) return;

        var draft = ItemDesign.FromItem(game, boot);
        draft.ImportTemplateStory(boot.Description);
        draft.TemplateNotes = "装备能力：\n–移动速度加倍\n其他範本補充";
        byte[][] worn = EquipmentEffects.Read(draft.Data);
        Need(worn.Any(effect => ItemBytes.U16(effect, 0) == 176), "BDBOOT05 does not contain its expected movement effect.");
        string preview = ItemDescriptionEffects.Format(draft, catalog);
        Need(preview.Contains("移動速度：設定為 30") && !preview.Contains("肖像圖示")
            && !preview.Contains("BDBOOT05") && !preview.Contains("移动速度加倍")
            && preview.Contains("其他範本補充"), "Boot effects did not produce correct, current descriptions.");

        var added = new byte[EquipmentEffects.RecordSize];
        ItemBytes.PutU16(added, 0, 176);
        ItemBytes.PutU32(added, 4, 140);
        ItemBytes.PutU32(added, 8, 2);
        added[2] = 1;
        added[0x0c] = 2;
        added[0x12] = 100;
        draft.Data = EquipmentEffects.Write(draft.Data, worn.Concat(new[] { added }));
        Need(ItemDescriptionEffects.Format(draft, catalog).Contains("移動速度：原速的 140%（不疊加）"),
            "An advanced effect was missing from the generated description.");
        draft.Data = EquipmentEffects.Write(draft.Data, worn.Where(effect => ItemBytes.U16(effect, 0) != 176));
        string after = ItemDescriptionEffects.Format(draft, catalog);
        Need(!after.Contains("移動速度：") && !after.Contains("移动速度加倍") && after.Contains("其他範本補充"),
            "Removing an effect left obsolete mechanics in the description.");
    }

    private static void CheckEffectParameterPreview(ResourceCatalog catalog, string game)
    {
        for (int code = 0; EffectOpcodeCatalog.Find(game, code) != null; code++)
        {
            string guide = EffectParameterGuide.Format(code);
            Need(guide != null, "Missing parameter guide for opcode " + code);
            string[] lines = guide.Split('\n');
            var info = EffectOpcodeCatalog.Find(game, code);
            Need(lines.Length >= 3 && lines[0].StartsWith("實際效果　", StringComparison.Ordinal) &&
                lines[0].Length > 5 && lines[0].Substring(5).TrimEnd('。') != info.Name &&
                lines[1].StartsWith("參數一　", StringComparison.Ordinal) && lines[1].Length > 4 &&
                lines[2].StartsWith("參數二　", StringComparison.Ordinal) && lines[2].Length > 4,
                "Missing gameplay outcome or parameter instructions for opcode " + code);
        }

        using (var dialog = new ItemDesignEditor.ItemEffectFieldsDialog(System.Drawing.SystemFonts.MessageBoxFont,
            WornEffect(0, 0, 0), game, true, catalog))
        {
            var preview = Field<TextBox>(dialog, "效果功能說明");
            var selector = Field<ComboBox>(dialog, "效果類型");
            var hint = Field<Label>(dialog, "目前欄位提示");
            Need(hint.Text.Contains("防禦等級"), "Missing Armor Class hint before changing the effect.");
            selector.SelectedItem = selector.Items.OfType<EffectValueChoice>().Single(choice => choice.Value == 130);
            var amount = Field<NumericUpDown>(dialog, "命中與傷害加值");
            Need(amount.Value == 1 && preview.Text.Contains("目前設定　祝福：命中 +1、武器傷害 +1、士氣 +5") &&
                preview.Text.Contains("參數二　未使用") && hint.Text.Contains("命中與武器傷害") &&
                !hint.Text.Contains("防禦等級"), "Bless must show its default gameplay outcome and replace the old AC hint.");
            amount.Value = 0;
            Need(preview.Text.Contains("目前設定　祝福：士氣 +5"),
                "Changing Bless magnitude to zero must refresh the current result.");

            foreach (var choice in selector.Items.OfType<EffectValueChoice>().ToArray())
            {
                selector.SelectedItem = choice;
                string expected = EffectParameterGuide.Format((int)choice.Value).Replace("\n", Environment.NewLine);
                Need(preview.Text.Contains(expected), "Effect picker did not show the guide for #" + choice.Value);
            }
        }

        using (var dialog = new ItemDesignEditor.ItemEffectFieldsDialog(System.Drawing.SystemFonts.MessageBoxFont,
            WornEffect(20, 0, 0), game, true, catalog))
        {
            var preview = Field<TextBox>(dialog, "效果功能說明");
            var selector = Field<ComboBox>(dialog, "效果類型");
            Need(preview.Text.Contains("參數一　") && preview.Text.Contains("參數二　") &&
                preview.Text.Contains("普通隱形") && preview.Text.Contains("強化隱形") &&
                preview.Text.Contains("弱效隱形"), "Invisibility preview is missing mode guidance.");

            selector.SelectedItem = selector.Items.OfType<EffectValueChoice>().Single(choice => choice.Value == 262);
            Need(preview.Text.Contains("參數一　") && preview.Text.Contains("參數二　") &&
                preview.Text.Contains("23") && !preview.Text.Contains("弱效隱形"),
                "Changing to visual range did not refresh the parameter preview.");

            Field<TextBox>(dialog, "搜尋效果代碼或名稱").Text = "清除戰爭迷霧";
            selector.SelectedItem = selector.Items.OfType<EffectValueChoice>().Single(choice => choice.Value == 268);
            Need(preview.Text.Contains("參數一　未使用") && preview.Text.Contains("參數二　未使用"),
                "The wizard eye preview must identify both unused parameters.");
        }

        using (var dialog = new ItemDesignEditor.ItemEffectFieldsDialog(System.Drawing.SystemFonts.MessageBoxFont,
            WornEffect(65535, 55, 66), game, true, catalog))
        {
            var preview = Field<TextBox>(dialog, "效果功能說明");
            Need(preview.Text.Contains("參數一　用途尚未確認") && preview.Text.Contains("參數二　用途尚未確認"),
                "Unknown existing effects need a parameter guide fallback.");
        }
    }

    private static void CheckLocalizedEffectFields(ResourceCatalog catalog, string game)
    {
        int translatedChoices = 0;
        for (ushort opcode = 0; opcode < 368; opcode++)
        {
            for (int index = 1; index <= 3; index++)
            {
                var field = EffectEditorFields.Find(game, catalog, opcode, index, 0, 0);
                if (index <= 2)
                    Need(field != null && !String.IsNullOrWhiteSpace(field.Help), "Known effect lacks field guidance: " + opcode);
                if (field == null || field.Choices.Length == 0) continue;
                Need(field.Choices.All(option => !String.IsNullOrWhiteSpace(option.Label)) &&
                    field.Choices.Length == field.Choices.Select(option => unchecked((uint)option.Value)).Distinct().Count(),
                    "Effect choice has a missing name or duplicate value: #" + opcode + ", field " + index);
                translatedChoices++;
            }
        }
        Need(translatedChoices >= 120, "Editor did not load the localized menus.");
        Console.WriteLine(game + " localized settings: 368 guides; " + translatedChoices + " fields with named choices.");

        var invisible = WornEffect(20, 0, 2);
        using (var dialog = new ItemDesignEditor.ItemEffectFieldsDialog(System.Drawing.SystemFonts.MessageBoxFont,
            invisible, game, true, catalog))
        {
            var mode = Field<ComboBox>(dialog, "隱形類型");
            Need(((EffectValueChoice)mode.SelectedItem).Label == "弱效隱形" &&
                Field<TextBox>(dialog, "效果功能說明").Text.Contains("隱形類型 弱效隱形"),
                "Invisibility mode did not show a localized setting in menu and preview.");
            Need(ReadEffectDraft(dialog).SequenceEqual(invisible), "A translated dropdown changed the record.");
        }

        var projectile = WornEffect(83, 0, 319);
        var field83 = EffectEditorFields.Find(game, catalog, 83, 2, 319, 0);
        Need(field83.Choices.Any(choice => choice.Value == 319 && choice.Label == "蛛網投射物") &&
            EffectEditorFields.Settings(game, catalog, projectile, true).Contains("蛛網投射物"),
            "Projectile immunity requires the current installation's named PROJECTL projectile.");
        var glow = EffectEditorFields.Find(game, catalog, 140, 1, 0, 0);
        Need(glow.Choices.Any(choice => choice.Value == 2 && choice.Label == "箭矢"),
            "Visual projectile index must apply the format's +1 offset.");

        var school = EffectEditorFields.Find(game, catalog, 204, 2, 1, 0);
        var proficiencies = EffectEditorFields.Find(game, catalog, 233, 2, 90, 0);
        Need(school.Choices.Any(choice => choice.Value == 1 && choice.Label.Contains("防護")) &&
            proficiencies.Choices.Any(choice => choice.Value == 90 && choice.Label.Contains("長劍")) &&
            !proficiencies.Choices.Any(choice => choice.Value == 65536 + 99),
            "School and proficiency options must use installed labels and exclude the unsafe halberd increment.");

        var state = WornEffect(328, 0, 72);
        ItemBytes.PutU32(state, 0x2c, 1);
        using (var dialog = new ItemDesignEditor.ItemEffectFieldsDialog(System.Drawing.SystemFonts.MessageBoxFont,
            state, game, true, catalog))
        {
            var preview = Field<TextBox>(dialog, "效果功能說明");
            Need(preview.Text.Contains("無法隱形"), "Extended spell state must use SPLSTATE.IDS.");
            var special = Children(dialog).OfType<ComboBox>().Single(control =>
                control.Items.OfType<EffectValueChoice>().Any(choice => choice.Label.Contains("SPLSTATE")));
            special.SelectedItem = special.Items.OfType<EffectValueChoice>().Single(choice => choice.Value == 0);
            Need(!preview.Text.Split('\n').Any(line => line.Contains("目前欄位") && line.Contains("無法隱形")) &&
                ItemBytes.U32(ReadEffectDraft(dialog), 8) == 72 &&
                ItemBytes.U32(ReadEffectDraft(dialog), 0x2c) == 0, "Changing state table must retain the original raw code.");
        }

        var item = catalog.Find("SW1H01");
        Need(EffectEditorReferences.ResolvedTitle(game, catalog, "ITM", item.Code) == item.Name,
            "Item resource title should come from the active localization.");
        Need(catalog.EffectCreatures.Any(pair => !String.IsNullOrWhiteSpace(pair.Value)) &&
            catalog.ExternalEffects.Any(pair => EffectOpcodeCatalog.Find(game, (int)pair.Value) != null),
            "CRE and EFF titles must be indexed from the game resources.");
        var restriction = WornEffect(180, 1, 0);
        System.Text.Encoding.ASCII.GetBytes(item.Code).CopyTo(restriction, 0x14);
        string references = EffectEditorReferences.Details(game, catalog, 180, restriction, false);
        Need(references.Contains(item.Name), "Effect references must show a resolved item name.");
    }

    private static void CheckLocalizedWeaponText(ResourceCatalog catalog, string game)
    {
        var design = ItemDesign.FromItem(game, catalog.Find("SW1H01"));
        design.Story = "刃上留著一行舊字。";
        design.TemplateNotes = "這是鍛造者寫下的備註。";
        var immunity = WornEffect(318, 0, 0);
        System.Text.Encoding.ASCII.GetBytes("SPWI304").CopyTo(immunity, 0x14);
        var effects = new[] { WornEffect(7, 1, 0), WornEffect(8, 1, 0), WornEffect(9, 0, 0),
            WornEffect(83, 0, 319), WornEffect(20, 0, 2), WornEffect(78, 2, 4), immunity };
        design.Data = EquipmentEffects.Write(design.Data, effects);

        using (var editor = new ItemDesignEditor())
        {
            editor.SetDesign(design, catalog);
            editor.ApplyDescription(design);
            string description = design.Description;
            Need(description.Contains("免疫蛛網投射物") && description.Contains("弱效隱形") &&
                description.Contains("力量 -2") && description.Contains(catalog.FindSpell("SPWI304").Name),
                "Game text must show the localized projectile, spell, status and actual stat change: " + description);
            Need(!description.Contains("SPLPROT") && !description.Contains("PROJECTL") &&
                !description.Contains("SPWI304") && !description.Contains("套用角色色盤") &&
                !description.Contains("選擇色彩疊層") && !description.Contains("閃爍色彩") &&
                SameEffects(effects, EquipmentEffects.Read(design.Data)),
                "Game-facing description exposed editor internals or changed effect data.");
            Need(description.StartsWith(design.Story, StringComparison.Ordinal) && description.Contains(design.TemplateNotes),
                "Generated wording must preserve story and supplemental text.");

            string destination = Path.Combine(Path.GetTempPath(), "ThreeRealms-TextExport-" + Guid.NewGuid().ToString("N"));
            try
            {
                ItemWorkshop.Export(destination, design);
                string package = Directory.GetDirectories(destination).Single();
                string resourceText = File.ReadAllText(Path.Combine(package, "strings.tra"));
                Need(resourceText.Contains(description) && File.ReadAllBytes(Path.Combine(package, "item.itm")).SequenceEqual(design.Data),
                    "Export must use the same game-facing wording and retain item bytes.");
            }
            finally
            {
                if (Directory.Exists(destination))
                {
                    foreach (string package in Directory.GetDirectories(destination))
                    {
                        foreach (string file in Directory.GetFiles(package)) File.Delete(file);
                        Directory.Delete(package);
                    }
                    Directory.Delete(destination);
                }
            }
        }
    }

    private static void CheckSpellImmunity(ResourceCatalog catalog, string game)
    {
        const string missingCode = "ZZXMISS";
        var fireball = catalog.FindSpell("SPWI304");
        var missile = catalog.FindSpell("SPWI112");
        Need(SpellPicker.HasTitle(fireball) && SpellPicker.HasTitle(missile), "Known spell fixtures are missing.");
        byte[] effect = SpellImmunityEffect(fireball.Code);
        byte[] missing = SpellImmunityEffect(missingCode);
        string label = EffectSemantics.Describe(game, effect, true, catalog);
        Need(label.Contains(fireball.Name) && label.Contains(fireball.Code),
            "The editor summary must identify the actual blocked spell: " + label);

        using (var dialog = new ItemDesignEditor.ItemEffectFieldsDialog(System.Drawing.SystemFonts.MessageBoxFont,
            effect, game, true, catalog))
        {
            var preview = Field<TextBox>(dialog, "效果功能說明");
            var resource = Field<TextBox>(dialog, "免疫法術");
            Need(preview.Text.Contains(fireball.Name) && ReadEffectDraft(dialog).SequenceEqual(effect),
                "Opening the immunity effect must resolve the resource without changing the original record.");
            resource.Text = missile.Code;
            Need(preview.Text.Contains(missile.Name) && !preview.Text.Contains(fireball.Name) &&
                ReadEffectDraft(dialog).SequenceEqual(SpellImmunityEffect(missile.Code)),
                "Changing the spell must update the preview and store only the new resource reference.");
            var opcode = Field<ComboBox>(dialog, "效果類型");
            opcode.SelectedItem = opcode.Items.Cast<EffectValueChoice>().Single(choice => choice.Value == 101);
            opcode.SelectedItem = opcode.Items.Cast<EffectValueChoice>().Single(choice => choice.Value == 206);
            Need(resource.Text == missile.Code && preview.Text.Contains(missile.Name),
                "Switching effect types must restore the selected immunity spell.");
            resource.Text = missingCode;
            Need(preview.Text.Contains("未找到法術資源") && preview.Text.Contains(missingCode) &&
                ReadEffectDraft(dialog).SequenceEqual(missing), "An unresolved reference must remain visible and editable.");
        }

        var design = ItemDesign.FromItem(game, catalog.Find("SW1H01"));
        design.Data = EquipmentEffects.Write(design.Data, new[] { effect, missing });
        string text = ItemDescriptionEffects.Format(design, catalog);
        Need(text.Contains(fireball.Name) && !text.Contains(fireball.Code) &&
            (text.Contains("免疫指定法術") || text.Contains("免疫特定法術")) && !text.Contains(missingCode) &&
            SameEffects(new[] { effect, missing }, EquipmentEffects.Read(design.Data)),
            "The in-game description must resolve known spells, omit resource IDs and preserve the effects.");

        if (game == "BGEE" && catalog.FindSpell("BDBELDIS") != null)
        {
            byte[] disease = SpellImmunityEffect("bdbeldis");
            string diseaseLabel = EffectSemantics.Describe(game, disease, true, catalog);
            Need(diseaseLabel.Contains("疾病（力量、體質各 -2）") && diseaseLabel.Contains("BDBELDIS"),
                "The unnamed BDBELDIS reference must identify the disease and preserve its exact resource.");
            using (var dialog = new ItemDesignEditor.ItemEffectFieldsDialog(System.Drawing.SystemFonts.MessageBoxFont,
                disease, game, true, catalog))
            {
                string preview = Field<TextBox>(dialog, "效果功能說明").Text;
                Need(preview.Contains("疾病（力量、體質各 -2）") && preview.Contains("60 秒") &&
                    ReadEffectDraft(dialog).SequenceEqual(disease),
                    "The BDBELDIS preview must explain its duration without modifying the record.");
            }
        }

        var owner = typeof(ItemDesignEditor);
        const System.Reflection.BindingFlags constructor = System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
        var scopeType = owner.GetNestedType("EffectScope", System.Reflection.BindingFlags.NonPublic);
        var scopes = (System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(scopeType));
        scopes.Add(Activator.CreateInstance(scopeType, constructor, null,
            new object[] { -1, "配戴效果", EquipmentEffectOptions.Equipped() }, null));
        var editorType = owner.GetNestedType("EquipmentEffectDialog", System.Reflection.BindingFlags.NonPublic);
        using (var dialog = (Form)Activator.CreateInstance(editorType, constructor, null,
            new object[] { System.Drawing.SystemFonts.MessageBoxFont, design.Data, scopes, design.Name, game, catalog }, null))
        {
            var list = Field<ListBox>(dialog, "現有效果");
            Need(list.Items.Count == 2 && list.Items[0].ToString().Contains(fireball.Name) &&
                list.Items[1].ToString().Contains(missingCode), "The equipment effects list must distinguish both references.");
        }
    }

    private static byte[] SpellImmunityEffect(string spellCode)
    {
        byte[] record = WornEffect(206, 0xF00080, 0);
        System.Text.Encoding.ASCII.GetBytes(spellCode, 0, spellCode.Length, record, 0x14);
        return record;
    }

    private static void CheckCreatureEffects(ResourceCatalog catalog, string game)
    {
        foreach (ushort opcode in new ushort[] { 55, 100, 109, 175, 177, 178, 179, 185, 219, 238, 283, 319, 344 })
        {
            var effect = WornEffect(opcode, 122, 4);
            string label = EffectSemantics.Describe(game, effect, false, catalog);
            Need(label.Contains("獸化人類") && EffectParameterCatalog.CreatureIdsFile(opcode, 4) == "RACE.IDS",
                "Missing creature classification for opcode #" + opcode);
        }

        CheckCreatureDamageLayout(catalog, game);
        CheckCreatureWeaponDescription(catalog, game);

        var original = WornEffect(344, 129, 4);
        ItemBytes.PutU32(original, 0x2c, 3);
        using (var dialog = new ItemDesignEditor.ItemEffectFieldsDialog(System.Drawing.SystemFonts.MessageBoxFont,
            original, game, true, catalog))
        {
            var preview = Field<TextBox>(dialog, "效果功能說明");
            var selection = Field<ComboBox>(dialog, "指定生物");
            var selector = Field<ComboBox>(dialog, "生物比對方式");
            var level = Field<NumericUpDown>(dialog, "武器附魔等級");
            CheckCreatureAmountPositions(selection, level, selector);
            Need(preview.Text.Contains("巨魔（食人魔類）") && preview.Text.Contains("RACE.IDS") &&
                preview.Text.Contains("附魔等級 3"), "Stock race selections and the level must appear in the preview.");
            var choices = selection.Items.OfType<EffectValueChoice>().ToArray();
            foreach (string query in new[] { "食人魔類", "TROLL", "129", "0x81" })
                Need(ItemDesignEditor.ItemEffectFieldsDialog.SearchParameterChoices(choices, query).First().Key == "129",
                    "Search failed to locate TROLL by alias, original name or code: " + query);
            Need(choices.Single(x => x.Value == 113).Label == "食人魔", "OGRE must be a distinct entry.");

            selector.SelectedItem = selector.Items.OfType<EffectValueChoice>().Single(choice => choice.Value == 3);
            Need(!preview.Text.Contains("目前設定　攻擊巨魔"), "A RACE selection must not survive unchanged in GENERAL.");
            selector.SelectedItem = selector.Items.OfType<EffectValueChoice>().Single(choice => choice.Value == 4);
            Need(((EffectValueChoice)selection.SelectedItem).Value == 129, "Switching back must restore the original RACE selection.");

            selection.SelectedItem = selection.Items.OfType<EffectValueChoice>().Single(choice => choice.Value == 122);
            level.Value = 4;
            Need(preview.Text.Contains("攻擊獸化人類時，以附魔等級 4"), "Changing race or enchantment did not refresh preview.");
            level.Value = -1;
            Need(preview.Text.Contains("附魔等級 -1"), "The signed enchantment field must match the preview.");
            level.Value = 4;
            var expected = WornEffect(344, 122, 4);
            ItemBytes.PutU32(expected, 0x2c, 4);
            Need(ReadEffectDraft(dialog).SequenceEqual(expected), "Changing race or enchantment changed unrelated record bytes.");

            selection.Text = "70001";
            Need(preview.Text.Contains("70001") && ItemBytes.U32(ReadEffectDraft(dialog), 4) == 70001,
                "Unlisted mod classifications must stay editable and retain their raw value.");
        }

        foreach (ushort opcode in new ushort[] { 318, 324, 326 })
        {
            var effect = WornEffect(opcode, 129, 104);
            string label = EffectSemantics.Describe(game, effect, false, catalog);
            Need(label.Contains("種族") && label.Contains("巨魔（食人魔類）"), "SPLPROT conditional targeting must use the active game's table.");
            Need(EffectCreatureConditions.Find(catalog, opcode, 1, 1).IsUnused, "A fixed SPLPROT clause must ignore P1.");
        }

        if (game == "BGEE")
        {
            var bow = catalog.Find("BDBOW01");
            if (bow != null)
            {
                var effects = EquipmentEffects.Read(ItemDesign.FromItem(game, bow).Data).Where(effect =>
                    ItemBytes.U16(effect, 0) == 178 || ItemBytes.U16(effect, 0) == 179).ToArray();
                Need(effects.Length > 0 && effects.All(effect =>
                    ItemBytes.U32(effect, 0x2c) == 2 && EffectSemantics.Describe(game, effect, false, catalog).Contains("+2")),
                    "BDBOW01 must show the creature-specific hit and damage bonuses from its inline Special field.");
            }
            CheckStockCreatureWeaponNotes(catalog, game);
        }
    }

    private static void CheckStockCreatureWeaponNotes(ResourceCatalog catalog, string game)
    {
        foreach (string language in new[] { "zh_CN", "en_US" })
        {
            if (!ResourceCatalog.Languages(catalog.Root).Contains(language)) continue;
            var localized = catalog.Language == language ? catalog : ResourceCatalog.Open(catalog.Root, language);
            var stockBow = localized.Find("BDBOW01");
            if (stockBow == null) continue;
            var bow = ItemDesign.FromItem(game, stockBow);
            bow.ImportTemplateStory(stockBow.Description);
            string description = ItemDescriptionEffects.Format(bow, localized);
            foreach (string prefix in new[] { "零級命中值：", "傷害力：" })
            {
                string stat = StatLine(description, prefix);
                Need(stat.Contains("對矮人 +2") && stat.Contains("對地侏 +2"),
                    "BDBOW01's worn bonuses should appear in the weapon statistics.");
            }
            string diseaseNote = bow.TemplateNotes.Split('\n').First(line => line.StartsWith("–", StringComparison.Ordinal));
            Need(!description.Contains("+3对矮人和侏儒") && !description.Contains("+3 vs. dwarves and gnomes") &&
                description.Contains(diseaseNote), "Duplicate stock damage lines must not remove unrelated notes.");

            var stockSword = localized.Find("SW1H03");
            var sword = ItemDesign.FromItem(game, stockSword);
            sword.ImportTemplateStory(stockSword.Description);
            string swordDescription = ItemDescriptionEffects.Format(sword, localized);
            string hitNote = language == "zh_CN" ? "零级命中值：+1，对变形怪+3" : "THAC0: +1, +3 vs. shapeshifters";
            string damageNote = language == "zh_CN" ? "伤害力：2d4+1，对变形怪+3" : "Damage: 2d4+1, +3 vs. shapeshifters";
            Need(swordDescription.Contains(hitNote) && swordDescription.Contains(damageNote) &&
                !swordDescription.Contains("判斷武器能否傷及目標"),
                "Imported hit/damage rules with no regenerated equivalent must survive the condensed enchantment display.");
        }
    }

    private static void CheckCreatureDamageLayout(ResourceCatalog catalog, string game)
    {
        var original = WornEffect(179, 129, 4);
        ItemBytes.PutU32(original, 0x2c, 2);
        using (var dialog = new ItemDesignEditor.ItemEffectFieldsDialog(System.Drawing.SystemFonts.MessageBoxFont,
            original, game, true, catalog))
        {
            var creature = Field<ComboBox>(dialog, "指定生物");
            var selector = Field<ComboBox>(dialog, "生物比對方式");
            var damage = Field<NumericUpDown>(dialog, "武器傷害加值");
            CheckCreatureAmountPositions(creature, damage, selector);
            Need(damage.Value == 2 && ReadEffectDraft(dialog).SequenceEqual(original),
                "Opening a damage bonus must preserve its stored creature, selector and amount.");
            damage.Value = 4;

            var expected = (byte[])original.Clone();
            ItemBytes.PutU32(expected, 0x2c, 4);
            var record = ReadEffectDraft(dialog);
            Need(record.SequenceEqual(expected), "Editing the amount must write Special and leave raw P1 and P2 intact.");
            var design = ItemDesign.FromItem(game, catalog.Find("SW1H01"));
            design.Data = EquipmentEffects.Write(design.Data, new[] { record });
            string description = ItemDescriptionEffects.Format(design, catalog);
            Need(StatLine(description, "傷害力：").EndsWith("，對食人魔類 +4", StringComparison.Ordinal),
                "The automatic damage stat must include the exact creature bonus: " + description);

            var opcode = Field<ComboBox>(dialog, "效果類型");
            opcode.SelectedItem = opcode.Items.OfType<EffectValueChoice>().Single(choice => choice.Value == 0);
            var grid = (TableLayoutPanel)selector.Parent.Parent;
            Need(grid.GetRow(selector.Parent) == 2 && grid.GetColumn(selector.Parent) == 3,
                "An ordinary effect must restore Parameter 2 to its original cell.");
            opcode.SelectedItem = opcode.Items.OfType<EffectValueChoice>().Single(choice => choice.Value == 179);
            CheckCreatureAmountPositions(creature, damage, selector);
            Need(ReadEffectDraft(dialog).SequenceEqual(expected), "Switching effect types must retain the edited creature damage draft.");

            creature.SelectedItem = creature.Items.OfType<EffectValueChoice>().Single(choice => choice.Value == 122);
            damage.Value = 7;
            selector.SelectedItem = selector.Items.OfType<EffectValueChoice>().Single(choice => choice.Value == 3);
            creature.SelectedItem = creature.Items.OfType<EffectValueChoice>().Single(choice => choice.Value == 4);
            damage.Value = -2;
            var undead = ReadEffectDraft(dialog);
            Need(ItemBytes.U32(undead, 4) == 4 && ItemBytes.U32(undead, 8) == 3,
                "Choosing a different classification must write that table and creature.");
            selector.SelectedItem = selector.Items.OfType<EffectValueChoice>().Single(choice => choice.Value == 4);
            damage.Value = 7;
            var lycanthrope = ReadEffectDraft(dialog);
            design.Data = EquipmentEffects.Write(design.Data, new[] { undead, lycanthrope });
            description = ItemDescriptionEffects.Format(design, catalog);
            string damageLine = StatLine(description, "傷害力：");
            Need(damageLine.Contains("對不死生物 -2") && damageLine.Contains("對獸化人 +7"),
                "Different classifications and signed bonuses must use the same description format: " + description);
        }
    }

    private static string StatLine(string description, string prefix)
    {
        return description.Split('\n').Single(line => line.StartsWith(prefix, StringComparison.Ordinal));
    }

    private static void CheckCreatureWeaponDescription(ResourceCatalog catalog, string game)
    {
        var design = ItemDesign.FromItem(game, catalog.Find("SW1H01"));
        var attack = design.Inspect().Abilities.First(ability => ability.AttackType == 1 && ability.UseLocation == 1);
        ItemBytes.PutU16(design.Data, attack.Offset + 0x14, 1);
        ItemBytes.PutU16(design.Data, attack.Offset + 0x16, 4);
        ItemBytes.PutU16(design.Data, attack.Offset + 0x18, 2);
        ItemBytes.PutU16(design.Data, attack.Offset + 0x1a, 1);
        var hit = WornEffect(178, 122, 4);
        var damage = WornEffect(179, 122, 4);
        var enchantment = WornEffect(344, 122, 4);
        ItemBytes.PutU32(hit, 0x2c, 4);
        ItemBytes.PutU32(damage, 0x2c, 4);
        ItemBytes.PutU32(enchantment, 0x2c, 20);
        design.Data = EquipmentEffects.Write(design.Data, new[] { hit, damage, enchantment });

        var onHit = WornEffect(179, 129, 4);
        onHit[0x0c] = 0;
        onHit[0x12] = 39;
        ItemBytes.PutU32(onHit, 0x0e, 6);
        ItemBytes.PutU32(onHit, 0x2c, 8);
        design.Data = EquipmentEffects.Write(design.Data, new[] { onHit }, attack.Offset);
        design.Story = "劍刃上刻著鍛造者的名字。";
        const string notes = "零級命中值：只有在月光下對狼人更有效。\n這柄劍是家族的傳家寶。";
        design.TemplateNotes = notes;
        byte[] before = (byte[])design.Data.Clone();

        using (var editor = new ItemDesignEditor())
        {
            editor.SetDesign(design, catalog);
            editor.ApplyDescription(design);
            string text = design.Description;
            // The manually retained stat note is in a separate generated section.
            string automatic = text.Substring(0, text.IndexOf(ItemStoryText.NotesHeading, StringComparison.Ordinal));
            Need(StatLine(automatic, "零級命中值：") == "零級命中值：+1，對獸化人 +4" &&
                StatLine(automatic, "傷害力：") == "傷害力：2D4+1，對獸化人 +4" &&
                StatLine(automatic, "附魔等級：").EndsWith("，對獸化人 +20", StringComparison.Ordinal) &&
                !text.Contains("判斷武器能否傷及目標") && !text.Contains("武器傷害 +4"),
                "Creature effects should use concise weapon stat lines: " + text);
            Need(automatic.Split('\n').Any(line => line.StartsWith("• ", StringComparison.Ordinal) &&
                line.Contains("食人魔類") && line.Contains("+8") && line.Contains("機率 40%")) &&
                !StatLine(automatic, "傷害力：").Contains("+8"),
                "An on-hit damage bonus must retain its chance and stay out of the static stat line: " + text);
            Need(text.StartsWith(design.Story + "\n", StringComparison.Ordinal) && text.Contains(notes) &&
                design.TemplateNotes == notes && before.SequenceEqual(design.Data),
                "Updating displayed effects must keep player-written text and item data intact.");
        }
    }

    private static void CheckCreatureAmountPositions(Control creature, Control amount, Control selector)
    {
        var grid = (TableLayoutPanel)creature.Parent.Parent;
        Need(grid.GetRow(creature.Parent) == 2 && grid.GetColumn(creature.Parent) == 1 &&
            grid.GetRow(amount.Parent) == 2 && grid.GetColumn(amount.Parent) == 3 &&
            grid.GetRow(selector.Parent) == 5 && grid.RowStyles[5].Height > 0,
            "Creature and amount must share the Parameter 1 / Parameter 2 row, with a separate visible category row.");
    }

    private static byte[] ReadEffectDraft(ItemDesignEditor.ItemEffectFieldsDialog dialog)
    {
        var method = dialog.GetType().GetMethod("ReadFields",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        return (byte[])method.Invoke(dialog, new object[] { true });
    }

    private static void CheckArmorDescription(ResourceCatalog catalog)
    {
        var draft = ItemDesign.FromItem("BGEE", catalog.Find("CHAN01"));
        draft.Template = "BDCHANCA";
        draft.TemplateNotes = "装备效果：\n– 免疫毒液和疾病\n– 防护邪恶\n\n防御等级：2（0 vs 劈砍，4 vs 钝击）\n保留的補充";
        var effects = new[] {
            WornEffect(0, 20, 16), WornEffect(0, 20, 1), WornEffect(0, 20, 2),
            WornEffect(0, 20, 4), WornEffect(0, 20, 8), WornEffect(0, 2, 8),
            WornEffect(101, 0, 25), WornEffect(101, 0, 78),
            WornEffect(7, 1, 0), WornEffect(7, 2, 1), WornEffect(7, 3, 2),
            WornEffect(142, 0, 30), WornEffect(169, 0, 6), WornEffect(267, 31238, 78),
            WornEffect(100, 9, 7), WornEffect(219, 3, 8), WornEffect(173, 100, 0),
            WornEffect(144, 0, 1), WornEffect(145, 0, 0), WornEffect(65535, 55, 66)
        };
        effects[5][0x12] = 24; // A restricted modifier must stay separate from the group.
        draft.Data = EquipmentEffects.Write(draft.Data, effects);
        string preview = ItemDescriptionEffects.Format(draft, catalog);
        Need(preview.Contains("對鈍擊、投射、穿刺與揮砍的防禦加值：+20")
            && preview.Contains("機率 25%") && preview.Contains("免疫中毒與疾病")
            && preview.Contains("毒素抗性：+100%") && preview.Contains("防禦等級與豁免各獲得 +2")
            && preview.Contains("召喚的惡魔無法以穿戴者為目標") && preview.Contains("保留的補充"),
            "The protection summary lost a documented effect or condition: " + preview);
        Need(!preview.Contains("參數一") && !preview.Contains("參數二") && !preview.Contains("65535")
            && !preview.Contains("抑制指定文字訊息") && !preview.Contains("肖像圖示") && !preview.Contains("套用角色色盤")
            && !preview.Contains("防御等级") && !preview.Contains("防护邪恶")
            && SameEffects(effects, EquipmentEffects.Read(draft.Data)),
            "The description shows implementation details or changed the underlying data.");
    }

    private static byte[] WornEffect(int opcode, uint value, uint mode)
    {
        var effect = new byte[EquipmentEffects.RecordSize];
        ItemBytes.PutU16(effect, 0, opcode);
        ItemBytes.PutU32(effect, 4, value);
        ItemBytes.PutU32(effect, 8, mode);
        effect[2] = 1;
        effect[0x0c] = 2;
        effect[0x12] = 100;
        return effect;
    }

    private static void CheckDescription(ResourceCatalog catalog)
    {
        CheckArmorDescription(catalog);
        var spell = catalog.Spells.Single(candidate => candidate.Code.Equals("SPWI112", StringComparison.OrdinalIgnoreCase));
        var design = ItemDesign.FromItem("BGEE", catalog.Find("AX1H05"));
        var attacks = design.Inspect().Abilities.Where(a => a.UseLocation == 1).ToArray();
        Need(attacks.Length == 2 && attacks[0].AttackType != attacks[1].AttackType, "Expected two attack modes.");
        design.Data = EquipmentEffects.Write(design.Data, new[] { EquipmentEffectOptions.Equipped()
            .Single(option => option.Opcode == 44).Create(3) });
        design.Data = EquipmentEffects.Write(design.Data, new[] { StrikeSpell.Create(spell.Code, 9, 37) }, attacks[0].Offset);
        design.Data = EquipmentEffects.Write(design.Data, new[] { WeaponStrikeEffects.Templates
            .Single(template => template.Label == "暈眩").CreateEffect(22, 7) }, attacks[1].Offset);
        using (var editor = new ItemDesignEditor())
        {
            string original = "這是舊設計保留的說明。";
            design.Description = original;
            editor.SetDesign(design, catalog);
            var story = Field<TextBox>(editor, "自製物品敘述");
            var preview = Field<TextBox>(editor, "功能說明（自動）");
            Need(preview.ReadOnly && story.Text == original && design.Story == null &&
                design.Description == original, "Opening a legacy design changed the saved text.");
            Need(preview.Text.Contains("力量加值：+3") && preview.Text.Contains("【打擊觸發（1. ") &&
                preview.Text.Contains("【打擊觸發（2. ") && preview.Text.Contains("瞬發「" + SpellPicker.DisplayTitle(spell)) &&
                preview.Text.Contains("機率 37%") && preview.Text.Contains("暈眩— 機率 22%｜持續 7 秒"),
                "The preview did not describe equipment and both attacks: " + preview.Text);
            story.Text = "斧柄刻下她的名字。\r\n故事的下一行。";
            string combined = design.Description;
            Need(design.Story == "斧柄刻下她的名字。\n故事的下一行。" &&
                ItemDesign.SameDescription(combined, story.Text + "\n\n" + preview.Text), "The story and preview were not composed.");
            editor.SetDesign(design.Copy(), catalog);
            Need(!editor.ApplyDescription(design) && design.Description == combined, "Reopening duplicated the generated description.");
            design.Data = EquipmentEffects.Write(design.Data, new byte[0][]);
            editor.SetDesign(design, catalog);
            Need(editor.ApplyDescription(design) && !design.Description.Contains("力量加值") &&
                design.Description.StartsWith(design.Story, StringComparison.Ordinal), "Removed effects left stale text or changed the story.");
        }
        string lore, notes;
        ItemStoryText.Split("故事\r\n\r\nSTATISTICS:\r\nDamage: 1d6\r\nRequires:\r\n 6 Strength\r\n" +
            "Combat abilities:\r\n– Returns to the wielder's hand when thrown", out lore, out notes);
        Need(lore == "故事" && notes == "Combat abilities:\n– Returns to the wielder's hand when thrown",
            "Template story extraction mixed up mechanics or removed supplemental text.");
        ItemStoryText.Split("故事\n\n【物品數值】\n力量加值：+3\n【範本補充】\n投出後會飛回。\n【物品數值結束】", out lore, out notes);
        Need(lore == "故事" && notes == "投出後會飛回。", "Cloning an existing design duplicated its generated text or lost its notes.");
        ItemStoryText.Split("这使它拥有更佳的弹性。要使用这么强力的弓，需要18点的力量值。\n\n数据资料：\n重量：10",
            out lore, out notes);
        Need(lore == "这使它拥有更佳的弹性。" && notes.Length == 0, "A template-only strength requirement remained in the story.");
    }

    private static void CheckWeaponNumbers(ResourceCatalog catalog)
    {
        var bow = catalog.Find("BOW03");
        var design = ItemDesign.FromItem("BGEE", bow);
        design.ImportTemplateStory(bow.Description);
        Need(!design.Story.Contains("武器特长类别：") && !design.Story.Contains("使用类别：") &&
            !design.Story.Contains("Proficiency Type:"), "The original bow statistics are still in the story editor.");
        using (var editor = new ItemDesignEditor())
        {
            editor.SetDesign(design, catalog);
            var preview = Field<TextBox>(editor, "功能說明（自動）");
            Need(preview.Text.Contains("武器特長類別：長弓") && preview.Text.Contains("使用類別：雙手") &&
                preview.Text.Contains("使用條件：力量 "), "The bow preview did not read proficiency, handedness and the minimum.");
            Field<NumericUpDown>(editor, "重量").Value = 9;
            Field<NumericUpDown>(editor, "附魔等級").Value = 7;
            Field<NumericUpDown>(editor, "命中加值").Value = -4;
            Field<NumericUpDown>(editor, "固定傷害加值").Value = 6;
            Need(preview.Text.Contains("重量：9") && preview.Text.Contains("附魔等級：7") &&
                preview.Text.Contains("零級命中值：-4") && preview.Text.Contains("傷害力：由彈藥決定，+6") &&
                ItemDesign.SameDescription(design.Description, design.Story + "\n\n" + preview.Text),
                "Inline number edits did not immediately update the composed description.");
        }
    }

    private static void Run(string root)
    {
        var catalog = ResourceCatalog.Open(root);
        CheckOpcodeDescriptions(catalog);
        var item = catalog.Find("SW1H01");
        var design = ItemDesign.FromItem("BGEE", item);
        var original = (byte[])design.Data.Clone();
        var spell = catalog.Spells.First(s => ItemMagic.CanUse(s, true) && !String.IsNullOrWhiteSpace(s.Icon));
        CheckDescription(catalog);
        CheckWeaponNumbers(catalog);
        int offset = item.Abilities.First(a => a.AttackType == 1 && a.UseLocation == 1).Offset;
        byte[][] hits = EquipmentEffects.Read(original, offset), equipped = EquipmentEffects.Read(original);
        using (var editor = new ItemDesignEditor())
        {
            int changed = 0;
            editor.Changed += delegate { changed++; };
            string lf = "需求：力量 11\n重量：10\n\n說明";
            design.Description = lf;
            editor.SetDesign(design, catalog);
            editor.Commit();
            var description = Field<TextBox>(editor, "自製物品敘述");
            Need(description.Text == lf.Replace("\n",Environment.NewLine) && design.Description == lf &&
                changed == 0 && original.SequenceEqual(design.Data), "Opening or accepting a design changed its original text/ITM.");
            Field<TextBox>(editor, "自製物品名稱").Text = "測試劍";
            description.Text = "測試敘述\r\n繼續";
            Field<NumericUpDown>(editor, "價格").Value = 12345;
            Field<NumericUpDown>(editor, "固定傷害加值").Value = 11;
            var expected = (byte[])original.Clone();
            ItemBytes.PutU32(expected, 0x34, 12345);
            ItemBytes.PutU16(expected, offset + 0x1a, 11);
            string effectsDescription = ItemDescriptionEffects.Format(design, catalog);
            string expectedDescription = "測試敘述\n繼續" +
                (effectsDescription.Length == 0 ? "" : "\n\n" + effectsDescription);
            Need(changed >= 4 && design.Name == "測試劍" && design.Story == "測試敘述\n繼續" &&
                ItemDesign.SameDescription(design.Story, description.Text) && design.Description == expectedDescription &&
                expected.SequenceEqual(design.Data), "Inline fields changed unrelated data or lost edits.");
            Field<NumericUpDown>(editor, "附魔特效傷害").Value = 12;
            Need(WeaponDamage.Read(design.Data, offset).ExtraAmount == 12 &&
                SameEffects(hits, EquipmentEffects.Read(design.Data, offset).Take(hits.Length)), "Fixed damage broke existing effects.");
            Field<NumericUpDown>(editor, "附魔特效傷害").Value = 0;
            Need(SameEffects(hits, EquipmentEffects.Read(design.Data, offset)), "Removing fixed damage touched other abilities.");
            editor.SetDesign(null, catalog);
            editor.Commit();
        }

        foreach (StrikeCastTarget target in Enum.GetValues(typeof(StrikeCastTarget)))
        {
            int level = target == StrikeCastTarget.HitPoint ? 0 : 12;
            var record = StrikeSpell.Create(spell.Code, level, 36, target);
            var cast = StrikeSpell.Read(record);
            Need(String.Equals(cast.Resource,spell.Code,StringComparison.OrdinalIgnoreCase) && cast.Target == target && cast.Level == level && cast.Chance == 36,
                "Strike spell target, level or chance changed.");
        }
        foreach (var template in WeaponStrikeEffects.Templates)
        {
            var applied = WeaponStrikeEffects.ReadEffect(template.CreateEffect(22, template.Duration));
            Need(applied.Template == template && applied.Chance == 22 && applied.Duration == template.Duration, "Status effect preset mismatch.");
        }

        var blank = new byte[114];
        Buffer.BlockCopy(original, 0, blank, 0, 8);
        Buffer.BlockCopy(original, 0x3a, blank, 0x3a, 8);
        var donor = new ItemDesign { Name = spell.Name, Data = blank };
        ItemMagic.AddActive(donor, spell, 0, ItemMagic.Depletion.Keep);
        var result = ItemActiveAbilities.Add(original, donor.Data, 0);
        var ability = ItemActiveAbilities.Read(result).Last();
        Need(SameEffects(ability.Effects, ItemActiveAbilities.Read(donor.Data)[0].Effects) &&
            SameEffects(EquipmentEffects.Read(result), equipped) && SameEffects(EquipmentEffects.Read(result, offset), hits),
            "Creating an item skill from a spell changed another effect.");
        var withSkill=design.Copy();
        withSkill.Data=result;
        Need(ItemDescriptionEffects.Format(withSkill,catalog).Contains("【使用效果（第1項能力）】"),
            "An advanced effect in an active ability was missing from the generated description.");
        var donorItem = catalog.Items.First(i => i.Abilities.Any(a => a.UseLocation == 3 && a.AttackType == 3 && a.EffectCount > 0) &&
            ItemActiveAbilities.Read(i.CopyData()).Any(a => a.IsDonor));
        var itemAbility = ItemActiveAbilities.Read(donorItem.CopyData()).First(a => a.IsDonor);
        result = ItemActiveAbilities.Replace(result, ability.Index, donorItem.CopyData(), itemAbility.Index);
        Need(SameEffects(ItemActiveAbilities.Read(result).Last().Effects, itemAbility.Effects), "Donor item lost its effect chain.");
        result = ItemActiveAbilities.SetActivation(result, ability.Index, 9, 1);
        var limited = ItemActiveAbilities.Read(result).Last();
        Need(limited.Charges == 9 && limited.Depletion == 1, "Active charges failed to round-trip.");
        var removed = ItemActiveAbilities.Remove(result, ability.Index);
        Need(ItemBytes.U16(removed, 0x68) == item.Abilities.Count &&
            SameEffects(EquipmentEffects.Read(removed), equipped) && SameEffects(EquipmentEffects.Read(removed, offset), hits) &&
            original.SequenceEqual(item.CopyData()), "Active skill removal changed existing ITM data.");
        Console.WriteLine("{0} · {1} / {2} / {3} PASS", Path.GetFileName(root), item.Code, spell.Code, donorItem.Code);
    }

    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length == 0) throw new ArgumentException("Pass the game installation folder(s).");
        try
        {
            foreach (string root in args) Run(root);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.GetType().FullName + ": " + ex.Message);
            Console.Error.WriteLine(ex.StackTrace);
            return 1;
        }
    }
}
