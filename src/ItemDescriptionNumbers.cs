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

        internal static IEnumerable<string> Sections(byte[] data, ItemInfo item, ItemAbility[] attacks)
        {
            var fields = new List<string>();
            if (item.IsDesignWeapon)
            {
                fields.Add("武器特長類別：" + ItemRequirements.DescribeProficiency(data));
                fields.Add("使用類別：" + ((item.Flags & TwoHanded) != 0 ? "雙手" : "單手"));
            }

            fields.Add("重量：" + Number(item.Weight));
            fields.Add("附魔等級：" + Number(item.Enchantment));
            fields.Add("使用條件：" + ItemRequirements.DescribeMinimums(data));
            fields.AddRange(InventoryFlags(item.Flags));
            fields.Add("價格（金幣）：" + Number(item.Price));
            if (item.StackLimit > 1) fields.Add("最大堆疊量：" + Number(item.StackLimit));
            yield return String.Join("\n", fields);

            for (int index = 0; index < attacks.Length; index++)
            {
                var attack = attacks[index];
                bool launcher = attack.AttackType == 4;
                string dice = Number(attack.DiceCount) + "d" + Number(attack.DiceSize);
                string damageType = attack.DamageType < DamageTypes.Length
                    ? DamageTypes[attack.DamageType] : "原有類型（代碼 " + Number(attack.DamageType) + "）";
                if (launcher)
                {
                    dice = attack.DiceCount == 0 ? "由彈藥決定" : dice + "（發射器設定）";
                    damageType = "依彈藥（發射器設定：" + damageType + "）";
                }
                yield return String.Join("\n", new[]
                {
                    "【武器攻擊（" + AttackTitle(attack, index) + "）】",
                    "命中加值：" + Signed(attack.ToHitBonus),
                    "固定傷害加值：" + Signed(attack.DamageBonus),
                    "傷害骰：" + dice,
                    "傷害類型：" + damageType,
                    "武器速度：" + Number(attack.Speed),
                    "射程：" + Number(attack.Range)
                });
            }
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

        internal static string DescribeAttackAmmunition(ItemAbility attack)
        {
            if (attack.AttackType == 4) return "需搭配彈藥";
            if (attack.AttackType != 2) return null;
            switch (attack.RequiredLauncher)
            {
                case 0: return "免裝彈藥";
                case 1: return "需搭配弓";
                case 2: return "需搭配弩";
                case 3: return "需搭配投石索";
                default: return "所需發射器代碼 " + Number(attack.RequiredLauncher);
            }
        }

        internal static string DescribeAttackProjectile(byte[] data, ItemAbility attack)
        {
            string ammo = DescribeAttackAmmunition(attack);
            if (ammo == null) return "";
            // ITM V1 stores the projectile value and the three firing-animation flags separately.
            var fields = new List<string> { ammo, "投射物欄位 " + Number(ItemBytes.U16(data, attack.Offset + 0x2A)) };
            if (ItemBytes.U16(data, attack.Offset + 0x32) == 1) fields.Add("箭矢動畫");
            if (ItemBytes.U16(data, attack.Offset + 0x34) == 1) fields.Add("弩矢動畫");
            if (ItemBytes.U16(data, attack.Offset + 0x36) == 1) fields.Add("投石彈動畫");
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
