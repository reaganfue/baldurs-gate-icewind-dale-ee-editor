using System;
using System.Collections.Generic;
using System.Globalization;

namespace ThreeRealms
{
    internal static class ItemDescriptionNumbers
    {
        private const uint TwoHanded = 1u << 1;
        private static readonly string[] DamageTypes =
        {
            "未指定", "穿刺", "鈍擊", "揮砍", "投射", "徒手（非致命）", "穿刺／鈍擊", "穿刺／揮砍", "鈍擊／揮砍", "鈍擊投射"
        };

        internal static IEnumerable<string> Sections(byte[] data, ItemInfo item, ItemAbility[] attacks,
            IReadOnlyDictionary<int, string[]> creatureModifiers)
        {
            var fields = new List<string>();
            if (item.IsDesignWeapon)
            {
                string proficiency = ItemRequirements.DescribeProficiency(data);
                fields.Add("武器特長類別：" + (proficiency.StartsWith("代碼 ", StringComparison.Ordinal) ? "特殊" : proficiency));
                fields.Add("使用類別：" + ((item.Flags & TwoHanded) != 0 ? "雙手" : "單手"));
            }

            fields.Add("重量：" + Number(item.Weight));
            fields.Add("附魔等級：" + WithModifiers(Number(item.Enchantment), creatureModifiers, 344));
            fields.Add("使用條件：" + ItemRequirements.DescribeMinimums(data));
            if ((item.Flags & Inventory.MovableFlag) == 0) fields.Add("無法移動或丟棄");
            if ((item.Flags & 1u) != 0) fields.Add("關鍵物品");
            if ((item.Flags & 0x10u) != 0) fields.Add("詛咒：裝備後無法卸下");
            fields.Add("價格（金幣）：" + Number(item.Price));
            if (item.StackLimit > 1) fields.Add("最大堆疊量：" + Number(item.StackLimit));
            yield return String.Join("\n", fields);

            for (int index = 0; index < attacks.Length; index++)
            {
                var attack = attacks[index];
                bool launcher = attack.AttackType == 4;
                string dice = Number(attack.DiceCount) + "D" + Number(attack.DiceSize);
                string damage = attack.DiceCount == 0 ? Signed(attack.DamageBonus) :
                    dice + (attack.DamageBonus == 0 ? "" : Signed(attack.DamageBonus));
                string damageType = attack.DamageType < DamageTypes.Length
                    ? DamageTypes[attack.DamageType] : "特殊";
                if (launcher)
                {
                    damage = attack.DiceCount == 0 ? "由彈藥決定" + (attack.DamageBonus == 0 ? "" : "，" + damage) :
                        damage + "（武器本身）";
                    damageType = "依彈藥";
                }
                yield return String.Join("\n", new[]
                {
                    "【武器攻擊（" + AttackTitle(attack, index) + "）】",
                    "零級命中值：" + WithModifiers(Signed(attack.ToHitBonus), creatureModifiers, 178, omitZero: true),
                    "傷害力：" + WithModifiers(damage, creatureModifiers, 179, omitZero: true),
                    "傷害類型：" + damageType,
                    "武器速度：" + Number(attack.Speed),
                    "射程：" + Number(attack.Range)
                });
            }
        }

        private static string WithModifiers(string baseValue, IReadOnlyDictionary<int, string[]> modifiers, int opcode,
            bool omitZero = false)
        {
            string[] values;
            if (!modifiers.TryGetValue(opcode, out values)) return baseValue;
            string suffix = String.Join("，", values);
            return omitZero && baseValue == "0" ? suffix : baseValue + "，" + suffix;
        }

        internal static IEnumerable<string> InventoryFlags(uint flags)
        {
            yield return "攜帶旗標：" + ((flags & Inventory.MovableFlag) != 0 ? "可移動／丟棄" : "不可移動／丟棄");
            if ((flags & 1u) != 0) yield return "關鍵物品：是";
            if ((flags & 0x10u) != 0) yield return "詛咒：裝備後無法卸下";
        }

        internal static string AttackTitle(ItemAbility attack, int index)
        {
            string name = attack.AttackType == 1 ? "近戰" : attack.AttackType == 2 ? "遠程" : "發射器";
            return Number(index + 1) + ". " + name;
        }

        internal static string DescribeAttackAmmunition(ItemAbility attack,UiLanguage language=null)
        {
            var ui=language ?? new UiLanguage();
            if (attack.AttackType == 4) return ui.Text("需搭配彈藥");
            if (attack.AttackType != 2) return null;
            switch (attack.RequiredLauncher)
            {
                case 0: return ui.Text("免裝彈藥");
                case 1: return ui.Text("需搭配弓");
                case 2: return ui.Text("需搭配弩");
                case 3: return ui.Text("需搭配投石索");
                default: return ui.Text("所需發射器代碼 ") + Number(attack.RequiredLauncher);
            }
        }

        internal static string DescribeAttackProjectile(byte[] data, ItemAbility attack,UiLanguage language=null)
        {
            var ui=language ?? new UiLanguage();
            string ammo = DescribeAttackAmmunition(attack,ui);
            if (ammo == null) return "";
            // ITM V1 stores the projectile value and the three firing-animation flags separately.
            var fields = new List<string> { ammo, ui.Text("投射物欄位 ") + Number(ItemBytes.U16(data, attack.Offset + 0x2A)) };
            if (ItemBytes.U16(data, attack.Offset + 0x32) == 1) fields.Add(ui.Text("箭矢動畫"));
            if (ItemBytes.U16(data, attack.Offset + 0x34) == 1) fields.Add(ui.Text("弩矢動畫"));
            if (ItemBytes.U16(data, attack.Offset + 0x36) == 1) fields.Add(ui.Text("投石彈動畫"));
            return String.Join("　｜　", fields);
        }

        private static string Signed(short value)
        {
            return value.ToString("+0;-0;0", CultureInfo.InvariantCulture);
        }

        private static string Number<T>(T value) where T : IFormattable
        {
            return value.ToString(null, CultureInfo.InvariantCulture);
        }
    }
}
