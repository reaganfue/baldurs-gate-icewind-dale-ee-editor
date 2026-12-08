using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal static class ItemMagic
    {
        internal enum Depletion { Keep, RechargeOnRest, Consume }
        internal static bool CanUse(SpellInfo spell, bool active)
        {
            if (spell == null || !spell.HasAbilities || string.IsNullOrEmpty(spell.Code) ||
                spell.Code.Length > 8 || spell.Code.Any(c => c < 33 || c > 126)) return false;
            return spell.Target == 1 || spell.Target == 4 || spell.Target == 5 || spell.Target == 7 ||
                (active && spell.Target == 3);
        }

        internal static string TargetName(byte target, bool active)
        {
            if (target == 4) return active ? "指定地點" : "命中位置";
            if (target == 5 || target == 7) return active ? "使用者自身" : "攻擊者自身";
            if (target == 3) return "死亡角色";
            return active ? "指定角色" : "命中目標";
        }

        internal static bool Edit(IWin32Window owner, ItemDesign design, ResourceCatalog catalog, int abilityIndex, bool active)
        {
            if (catalog == null) throw new InvalidOperationException("請先載入這款遊戲的法術資料。");
            if (active) ActiveIndex(design.Inspect(),design.Data); else Weapon(design.Inspect(), abilityIndex);
            using (var picker = new SpellPicker(catalog, active))
            {
                if (picker.ShowDialog(owner) != DialogResult.OK || picker.Spell == null) return false;
                if (active) AddActive(design,picker.Spell,picker.Charges,picker.ChargeMode);
                else ApplyHit(design,abilityIndex,picker.Spell,picker.Chance);
                return true;
            }
        }

        static ItemAbility Weapon(ItemInfo item, int index)
        {
            if (index < 0 || index >= item.Abilities.Count) throw new InvalidOperationException("請先在能力選單選擇武器的攻擊方式。");
            var a = item.Abilities[index];
            if (a.UseLocation != 1 || (a.AttackType != 1 && a.AttackType != 2 && a.AttackType != 4))
                throw new InvalidOperationException("這個能力不是近戰、遠程或發射器攻擊。");
            return a;
        }

        static byte[] Cast(SpellInfo spell, int chance, bool active)
        {
            if (!CanUse(spell, active)) throw new InvalidOperationException("這個法術的目標無法套用到所選能力。");
            if (chance < 1 || chance > 100) throw new ArgumentOutOfRangeException("chance");
            bool point = spell.Target == 4, self = spell.Target == 5 || spell.Target == 7;
            var effect = new byte[EquipmentEffects.RecordSize];
            ItemBytes.PutU16(effect,0,point ? 148 : 146);
            // 9 waits for the weapon projectile to hit. For point/self spells triggered by
            // an item use, 1 runs on the caster even when no creature occupies the selected point.
            effect[2] = (byte)(point || self ? (active ? 1 : 9) : 2);
            ItemBytes.PutU32(effect,8,1); // Instant casting at the wielder's level
            effect[12] = 1;
            effect[18] = (byte)(chance - 1); // Inclusive 0..99 roll in EE
            Encoding.ASCII.GetBytes(spell.Code).CopyTo(effect,20);
            return effect;
        }
        internal static void ApplyHit(ItemDesign design, int index, SpellInfo spell, int chance)
        {
            int at = Weapon(design.Inspect(),index).Offset;
            var original = EquipmentEffects.Read(design.Data,at);
            byte[] effect = Cast(spell,chance,false);
            design.Data = EquipmentEffects.Write(design.Data, original.Concat(new[] {effect}),at);
        }

        static int ActiveIndex(ItemInfo info, byte[] data)
        {
            if (info.StackLimit > 1) throw new InvalidOperationException("堆疊物品會共用數量與充能欄位，無法新增主動能力。");
            int count = info.Abilities.Count;
            for (int i = 0; i < Math.Min(3,count); i++)
            {
                ItemAbility a = info.Abilities[i];
                if (a.AttackType == 3 && a.UseLocation == 3 && a.EffectCount == 0 && a.Charges == 0 &&
                    data[a.Offset + 12] == 5) return i;
            }
            if (count >= 3) throw new InvalidOperationException("此物品的前三個獨立充能欄位都已使用。");
            return count;
        }

        internal static void AddActive(ItemDesign design, SpellInfo spell, int charges, Depletion mode)
        {
            if (charges < 0 || charges > short.MaxValue) throw new ArgumentOutOfRangeException("charges");
            ItemInfo info = design.Inspect();
            int index = ActiveIndex(info,design.Data), count = info.Abilities.Count;
            byte[] effect = Cast(spell,100,true);
            byte[] original = EquipmentEffects.NormalizeWearing(design.Data);
            int baseOffset = count == 0 ? 114 : checked((int)ItemBytes.U32(original,0x64));
            int at = baseOffset + 56 * index;
            byte[] result;
            if (index < count)
            {
                result = (byte[])original.Clone();
                Array.Clear(result,at,56);
            }
            else
            {
                result = new byte[checked(original.Length + 56)];
                Buffer.BlockCopy(original,0,result,0,at);
                Buffer.BlockCopy(original,at,result,at+56,original.Length-at);
                ItemBytes.PutU32(result,0x64,(uint)baseOffset);
                ItemBytes.PutU16(result,0x68,count+1);
                uint effects = ItemBytes.U32(original,0x6a);
                if (effects >= at && effects <= original.Length) ItemBytes.PutU32(result,0x6a,effects + 56);
            }
            result[at] = 3; result[at+2] = 3; // Magical ability usable from the item menu
            string icon = spell.Icon;
            if (string.IsNullOrWhiteSpace(icon)) icon = Encoding.ASCII.GetString(original,0x3a,8).TrimEnd('\0');
            if (string.IsNullOrEmpty(icon) || icon.Length > 8)
                throw new InvalidOperationException("法術與物品都缺少可用的能力圖示。");
            Encoding.ASCII.GetBytes(icon).CopyTo(result,at+4);
            result[at+12] = spell.Target;
            result[at+13] = 1;
            ItemBytes.PutU16(result,at+14,spell.Range);
            ItemBytes.PutU16(result,at+0x22,charges);
            ItemBytes.PutU16(result,at+0x24,charges > 0 && mode == Depletion.Consume ? 1 : 0);
            if (charges > 0 && mode == Depletion.RechargeOnRest) ItemBytes.PutU32(result,at+0x26,0x800);
            ItemBytes.PutU16(result,at+0x2a,1); // Instant carrier. The SPL supplies its own projectile.
            design.Data = EquipmentEffects.Write(result,new[] {effect},at);
        }
    }
}
