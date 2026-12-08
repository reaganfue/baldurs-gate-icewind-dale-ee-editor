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
        private static readonly Regex StockSpeedLine=new Regex(
            @"(?im)^[ \t]*(?:[-–—•][ \t]*)?(?:移[動动]速度(?:加倍|翻倍)|(?:doubles (?:the wearer's )?movement (?:rate|speed)|movement (?:rate|speed) doubled))[。.]?[ \t]*(?:\n|$)",
            RegexOptions.CultureInvariant);
        private static readonly Regex EmptyEquipmentHeading=new Regex(
            @"\A\s*(?:裝備能力|装备能力|Equipped abilities|Combat abilities)\s*[:：]\s*\z",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        internal static string Format(ItemDesign design, ResourceCatalog catalog)
        {
            ItemInfo item = design.Inspect();
            var attacks = item.Abilities.Where(IsAttack).ToArray();
            var sections = ItemDescriptionNumbers.Sections(design.Data, item, attacks).ToList();
            int numberSectionCount = sections.Count;
            var damageLines = new List<string>();
            var wearing = EquipmentEffects.Read(design.Data)
                .Select(effect => DescribeEffect(effect, catalog, design.Game)+Conditions(effect,false)).GroupBy(line => line)
                .Select(group => group.Count() == 1 ? group.Key : group.Key + " × " + Number(group.Count())).ToArray();
            if (wearing.Length > 0)
                sections.Add("【配戴效果】\n" + String.Join("\n", wearing));

            for (int index = 0; index < attacks.Length; index++)
            {
                ItemAbility attack = attacks[index];
                var triggers = new List<byte[]>();
                foreach (byte[] effect in EquipmentEffects.Read(design.Data, attack.Offset))
                {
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
                byte[][] effects=EquipmentEffects.Read(design.Data,ability.Offset);
                if(effects.Length==0)continue;
                sections.Add("【使用效果（第"+Number(abilityIndex)+"項能力）】\n"+String.Join("\n",effects.Select(effect=>
                    DescribeEffect(effect,catalog,design.Game)+Conditions(effect,false))));
            }
            if (damageLines.Count > 0) sections.Insert(numberSectionCount, String.Join("\n", damageLines));
            string notes=design.TemplateNotes;
            if(!String.IsNullOrWhiteSpace(notes) && item.ItemType==4)
            {
                notes=StockSpeedLine.Replace(notes,"").Trim();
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
                string name = info == null ? spell.Resource : SpellTitle(info);
                string level = spell.Level == 0 ? "依攻擊者等級" : "等級 " + Number(spell.Level);
                string line = "• 瞬發「" + name + "」（" + StrikeSpell.TargetLabel(spell.Target) + "，" + level
                    + "）— 機率 " + Number(spell.Chance) + "%";
                return !includeDetail || info == null ? line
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
            int opcode = ItemBytes.U16(effect, 0);
            if (opcode == 146 || opcode == 148 || opcode == 206)
            {
                string id=EffectSemantics.Resource(effect);
                if (id.Length > 0 && !id.Any(Char.IsControl))
                {
                    SpellInfo spell = FindSpell(catalog, id);
                    return (opcode == 206 ? "免疫法術" : "施放法術") + "「" + (spell == null ? id : SpellTitle(spell)) + "」";
                }
            }
            if (opcode == 177)
            {
                string id=EffectSemantics.Resource(effect);
                if (id.Length > 0 && !id.Any(Char.IsControl)) return "套用效果 [" + id + "]";
            }
            return EffectSemantics.Describe(gameId,effect);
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
            return SpellPicker.DisplayTitle(spell).Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' ');
        }

        private static string Number<T>(T value) where T : IFormattable
        {
            return value.ToString(null, CultureInfo.InvariantCulture);
        }
    }
}
