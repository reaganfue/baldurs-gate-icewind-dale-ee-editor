using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace ThreeRealms
{
    internal static class ItemDescriptionEffects
    {
        internal const string Start = "【物品數值】", End = "【物品數值結束】";
        private static readonly string[] DamageNames =
        {
            "酸蝕", "冰冷", "電擊", "火焰", "穿刺", "毒素", "魔法", "投射", "揮砍", "魔法火焰", "魔法冰冷", "非致命"
        };
        private static readonly Dictionary<uint, string> DefenseTypes = new Dictionary<uint, string>
        {
            { 1, "鈍擊" }, { 2, "投射" }, { 4, "穿刺" }, { 8, "揮砍" }
        };
        private static readonly Regex StockSpeedLine=new Regex(
            @"(?im)^[ \t]*(?:[-–—•][ \t]*)?(?:移[動动]速度(?:加倍|翻倍)|(?:doubles (?:the wearer's )?movement (?:rate|speed)|movement (?:rate|speed) doubled))[。.]?[ \t]*(?:\n|$)",
            RegexOptions.CultureInvariant);
        private static readonly Regex EmptyEquipmentHeading=new Regex(
            @"\A\s*(?:[裝装][備备](?:能力|效果)|Equipped abilities|Combat abilities)\s*[:：]\s*\z",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex StockHeroArmorLine = new Regex(
            @"(?im)^[ \t]*(?:(?:[-–—•][ \t]*)?(?:免疫毒液和疾病|防护邪恶)|防御等级：[ \t]*2（0 vs 劈砍，4 vs 钝击）)[。.]?[ \t]*(?:\n|$)",
            RegexOptions.CultureInvariant);

        internal static string Format(ItemDesign design, ResourceCatalog catalog)
        {
            ItemInfo item = design.Inspect();
            var attacks = item.Abilities.Where(IsAttack).ToArray();
            var sections = ItemDescriptionNumbers.Sections(design.Data, item, attacks).ToList();
            int numberSectionCount = sections.Count;
            var damageLines = new List<string>();
            var wearing = DescribeWearing(EquipmentEffects.Read(design.Data), catalog, design.Game);
            if (wearing.Length > 0)
                sections.Add("【配戴效果】\n" + String.Join("\n", wearing.Select(line => "• " + line)));

            for (int index = 0; index < attacks.Length; index++)
            {
                ItemAbility attack = attacks[index];
                var triggers = new List<byte[]>();
                foreach (byte[] effect in EquipmentEffects.Read(design.Data, attack.Offset))
                {
                    if (!IsPlayerEffect(effect)) continue;
                    string damage = DescribeHitDamage(effect);
                    if (damage == null) triggers.Add(effect);
                    else damageLines.Add(damage + (attacks.Length == 1 ? "" : "（第" + (index + 1) + "種攻擊）"));
                }
                if (triggers.Count == 0) continue;
                bool includeDetail = triggers.Count <= 8;
                sections.Add("【打擊觸發（" + ItemDescriptionNumbers.AttackTitle(attack, index) + "）】\n" + String.Join("\n\n",
                    triggers.OrderByDescending(Chance).Select(effect => DescribeStrike(effect, catalog, design.Game, includeDetail))));
            }

            int abilityIndex=0;
            foreach(var ability in item.Abilities.Where(a=>!IsAttack(a)))
            {
                abilityIndex++;
                var effects=EquipmentEffects.Read(design.Data,ability.Offset).Where(IsPlayerEffect)
                    .Select(effect => "• " + DescribeEffect(effect,catalog,design.Game) + Conditions(effect,false)).ToArray();
                if(effects.Length==0)continue;
                sections.Add("【使用效果（第"+Number(abilityIndex)+"項能力）】\n"+String.Join("\n",effects));
            }
            if (damageLines.Count > 0) sections.Insert(numberSectionCount, String.Join("\n", damageLines));
            string notes=design.TemplateNotes;
            if(!String.IsNullOrWhiteSpace(notes))
            {
                notes=notes.Replace("\r\n","\n").Replace('\r','\n');
                if (item.ItemType == 4) notes = StockSpeedLine.Replace(notes, "").Trim();
                // These stock lines describe BDCHANCA's unedited effects, which are generated above.
                if (design.Game == "BGEE" && String.Equals(design.Template, "BDCHANCA", StringComparison.OrdinalIgnoreCase))
                    notes = StockHeroArmorLine.Replace(notes, "").Trim();
                if(EmptyEquipmentHeading.IsMatch(notes))notes="";
            }
            if (!String.IsNullOrWhiteSpace(notes))
                sections.Add(ItemStoryText.NotesHeading + "\n" + notes);
            // Avoid forming WeiDU's text delimiter from a mod's spell title or detail.
            string body = String.Join("\n\n", sections).Replace("~~~~~", "～～～～～");
            return Start + "\n" + body + "\n" + End;
        }

        private static bool IsAttack(ItemAbility ability)
        {
            return ability.UseLocation==1 && (ability.AttackType==1 || ability.AttackType==2 || ability.AttackType==4);
        }

        private static bool IsPlayerEffect(byte[] effect)
        {
            switch (ItemBytes.U16(effect, 0))
            {
                case 142: // Show portrait icon
                case 169: // Hide portrait icon
                case 240: // Remove portrait icon
                case 267: // Suppress display of a text string
                    return false;
                case 309: // Internal movement flag used by Boots of Speed in Siege of Dragonspear
                    return !String.Equals(EffectSemantics.Resource(effect), "BDBOOT05", StringComparison.OrdinalIgnoreCase);
                default:
                    return true;
            }
        }

        private static string[] DescribeWearing(byte[][] effects, ResourceCatalog catalog, string gameId)
        {
            var summaries = new List<string>();
            // Keep conditional and unusual records on their own lines. Only group standard,
            // unconditional self-targeted wearing effects that cannot be confused with other modes.
            var physical = effects.Where(effect => ItemBytes.U16(effect, 0) == 0 &&
                DefenseTypes.ContainsKey(ItemBytes.U32(effect, 8)) && EquipmentEffectOptions.Read(effect) != null);
            var combined = new HashSet<byte[]>();
            foreach (var group in physical.GroupBy(effect => ItemBytes.U32(effect, 4)))
            {
                var entries = group.ToArray();
                var types = entries.Select(effect => ItemBytes.U32(effect, 8)).Distinct().OrderBy(mode => mode).ToArray();
                if (types.Length < 2 || types.Length != entries.Length) continue;
                string names = String.Join("、", types.Take(types.Length - 1).Select(mode => DefenseTypes[mode])) +
                    "與" + DefenseTypes[types[types.Length - 1]];
                summaries.Add("對" + names +
                    "的防禦加值：" + Signed(BitConverter.ToInt32(entries[0], 4)));
                combined.UnionWith(entries);
            }

            var immunities = effects.Where(effect => ItemBytes.U16(effect, 0) == 101 &&
                effect[2] == 1 && effect[0x0c] == 2 && Conditions(effect, false).Length == 0 &&
                (ItemBytes.U32(effect, 8) == 25 || ItemBytes.U32(effect, 8) == 78)).ToArray();
            if (immunities.Select(effect => ItemBytes.U32(effect, 8)).Distinct().Count() == 2)
            {
                summaries.Add("免疫中毒與疾病");
                combined.UnionWith(immunities);
            }

            var remaining = effects.Where(effect => IsPlayerEffect(effect) && !combined.Contains(effect)).ToArray();
            Func<byte[], bool> baseAc = effect => ItemBytes.U16(effect, 0) == 0 && ItemBytes.U32(effect, 8) == 16;
            return WearLines(remaining.Where(baseAc), catalog, gameId).Concat(summaries)
                .Concat(WearLines(remaining.Where(effect => !baseAc(effect)), catalog, gameId)).ToArray();
        }

        private static IEnumerable<string> WearLines(IEnumerable<byte[]> effects, ResourceCatalog catalog, string gameId)
        {
            return effects
                .Select(effect => DescribeEffect(effect, catalog, gameId) + Conditions(effect, false)).GroupBy(line => line)
                .Select(group => group.Count() == 1 ? group.Key : group.Key + " × " + Number(group.Count()));
        }

        private static string DescribeHitDamage(byte[] effect)
        {
            if (ItemBytes.U16(effect, 0) != 12 || effect[2] != 2 || ItemBytes.U16(effect, 8) != 0 ||
                ItemBytes.U32(effect, 0x2c) != 0)
                return null;

            int type = ItemBytes.U16(effect, 10), amount = BitConverter.ToInt32(effect, 4);
            string name = type == 0 ? "鈍擊" : null;
            for (int i = 0; i < DamageNames.Length; i++)
                if (type == 1 << i) name = DamageNames[i];
            if (name == null) return null;

            uint dice = ItemBytes.U32(effect, 0x1c), sides = ItemBytes.U32(effect, 0x20);
            string fixedAmount = amount.ToString("+0;-0;0", CultureInfo.InvariantCulture);
            string value = dice == 0 || sides == 0 ? fixedAmount
                : Number(dice) + "d" + Number(sides) + (amount == 0 ? "" : fixedAmount);
            return name + "傷害：" + value + Conditions(effect, false);
        }

        private static string DescribeStrike(byte[] effect, ResourceCatalog catalog, string gameId, bool includeDetail)
        {
            var spell = StrikeSpell.Read(effect);
            if (spell != null)
            {
                SpellInfo info = FindSpell(catalog, spell.Resource);
                string name = SpellTitle(info);
                string level = spell.Level == 0 ? "依攻擊者等級" : "等級 " + Number(spell.Level);
                string line = "• 瞬發" + (name == null ? "特殊法術" : "「" + name + "」") + "（" + StrikeSpell.TargetLabel(spell.Target) + "，" + level
                    + "）— 機率 " + Number(spell.Chance) + "%";
                return !includeDetail || name == null ? line
                    : line + String.Concat(SpellDescriptionLayout.Format(name, info.Description).Select(detail => "\n　" + detail));
            }

            WeaponStrikeEffect status = WeaponStrikeEffects.ReadEffect(effect);
            string label = status != null && status.Template != null ? status.Label : DescribeEffect(effect, catalog,gameId);
            if (status != null && effect[2] != 2) label += "（" + status.Target + "）";
            string entry = "• " + label + Conditions(effect, true);
            return !includeDetail || status == null || status.Template == null ? entry : entry + "\n　" + status.Template.Help;
        }

        private static string DescribeEffect(byte[] effect, ResourceCatalog catalog,string gameId)
        {
            ushort opcode = (ushort)ItemBytes.U16(effect, 0);
            uint amount = ItemBytes.U32(effect, 4), mode = ItemBytes.U32(effect, 8);
            if (opcode == 146 || opcode == 148 || opcode == 206)
            {
                string id=EffectSemantics.Resource(effect);
                string name = id.Length == 0 ? null : SpellTitle(FindSpell(catalog, id));
                return (opcode == 206 ? "免疫" : "施放") + (name == null ? "特定法術" : "法術「" + name + "」");
            }
            if (opcode == 101)
            {
                var blocked = mode <= UInt16.MaxValue ? EffectOpcodeCatalog.Find(gameId, (int)mode) : null;
                return blocked == null ? "免疫特定效果" : "免疫" + blocked.Name;
            }
            if (opcode == 100 || opcode == 177 || opcode == 219)
            {
                var choice = catalog == null ? null
                    : catalog.EffectCreatureChoices(mode).FirstOrDefault(entry => entry.Value == amount);
                string creature = EffectParameterCatalog.CreatureLabel(opcode, mode, amount) ?? (choice == null ? null : choice.Label);
                if (opcode == 177) return creature == null ? "附帶特殊效果" : "對" + creature + "附帶特殊效果";
                if (creature == null) creature = "特定生物";
                string bearer = effect[2] == 1 && effect[0x0c] == 2 ? "穿戴者" : "受護者";
                return opcode == 100 ? creature + "無法以" + bearer + "為目標"
                    : "對抗" + creature + "時，防禦等級與豁免各獲得 +2 加值";
            }
            if (opcode == 144 || opcode == 145)
            {
                var choice = EffectParameterCatalog.Find(gameId, opcode, 2, mode).Choices
                    .FirstOrDefault(entry => entry.Value == mode);
                if (choice != null)
                {
                    if (opcode == 144) return "無法使用「" + choice.Label + "」指令";
                    return (mode == 2 ? "無法使用" : "無法施放") + choice.Label;
                }
            }
            if (opcode == 309) return "附帶特殊效果";
            return EffectSemantics.Describe(gameId,effect,includeRaw:false);
        }

        private static string Conditions(byte[] effect, bool showCertainChance)
        {
            var fields = new List<string>();
            int chance = Chance(effect);
            if (showCertainChance || chance != 100) fields.Add("機率 " + Number(chance) + "%");
            uint duration = ItemBytes.U32(effect, 0x0e);
            if (effect[0x0c] == 0 && duration > 0) fields.Add("持續 " + Number(duration) + " 秒");
            if (effect[0x0c] >= 3 && effect[0x0c] <= 5 && duration > 0)
                fields.Add("延遲 " + Number(duration) + " 秒");
            if ((ItemBytes.U32(effect, 0x24) & 0x1f) != 0) fields.Add("有豁免判定");
            return fields.Count == 0 ? "" : "— " + String.Join("｜", fields);
        }

        private static int Chance(byte[] effect)
        {
            return Math.Max(0, Math.Min(99, (int)effect[0x12]) - effect[0x13] + 1);
        }

        private static SpellInfo FindSpell(ResourceCatalog catalog, string id)
        {
            return catalog == null ? null : catalog.Spells.FirstOrDefault(s =>
                String.Equals(s.Code, id, StringComparison.OrdinalIgnoreCase));
        }

        private static string SpellTitle(SpellInfo spell)
        {
            return spell == null || !SpellPicker.HasTitle(spell) ? null
                : spell.Name.Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' ');
        }

        private static string Signed(int value)
        {
            return value.ToString("+0;-0;0", CultureInfo.InvariantCulture);
        }

        private static string Number<T>(T value) where T : IFormattable
        {
            return value.ToString(null, CultureInfo.InvariantCulture);
        }
    }
}
