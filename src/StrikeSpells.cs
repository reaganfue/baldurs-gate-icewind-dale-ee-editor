using System;
using System.IO;
using System.Text;

namespace ThreeRealms
{
    internal enum StrikeCastTarget { HitCreature, Attacker, HitPoint }

    internal sealed class StrikeSpell
    {
        private const ushort CastSpell = 146, CastAtPoint = 148;
        private const byte HitCreature = 2, OriginalCaster = 9;
        internal const int MaxCasterLevel = 99;

        internal string Resource { get; private set; }
        internal int Level { get; private set; }
        internal int Chance { get; private set; }
        internal StrikeCastTarget Target { get; private set; }

        internal static StrikeCastTarget TargetFor(byte abilityTarget)
        {
            if (abilityTarget == 4) return StrikeCastTarget.HitPoint;
            if (abilityTarget == 5 || abilityTarget == 7) return StrikeCastTarget.Attacker;
            return StrikeCastTarget.HitCreature;
        }

        internal static string TargetLabel(StrikeCastTarget target)
        {
            if (target == StrikeCastTarget.HitPoint) return "命中位置";
            if (target == StrikeCastTarget.Attacker) return "攻擊者自身";
            return "命中目標";
        }

        private static bool IsValidResource(string id)
        {
            if (String.IsNullOrWhiteSpace(id) || id.Length > 8 || id.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                return false;
            foreach (char c in id) if (c < 32 || c > 126) return false;
            return true;
        }

        internal static StrikeSpell Read(byte[] effect)
        {
            if (effect == null || effect.Length != 48 || effect[3] != 0
                || effect[12] != 1 || effect[13] != 0 || ItemBytes.U32(effect, 14) != 0
                || effect[18] > 100 || effect[19] != 0 || ItemBytes.U32(effect, 28) != 0
                || ItemBytes.U32(effect, 32) != 0 || ItemBytes.U32(effect, 36) != 0
                || ItemBytes.U32(effect, 40) != 0 || ItemBytes.U32(effect, 44) != 0)
                return null;
            int opcode = ItemBytes.U16(effect, 0);
            StrikeCastTarget target;
            if (opcode == CastAtPoint && effect[2] == OriginalCaster) target = StrikeCastTarget.HitPoint;
            else if (opcode == CastSpell && effect[2] == OriginalCaster) target = StrikeCastTarget.Attacker;
            else if (opcode == CastSpell && effect[2] == HitCreature) target = StrikeCastTarget.HitCreature;
            else return null;
            uint level = ItemBytes.U32(effect, 4);
            uint mode = ItemBytes.U32(effect, 8);
            if (!(level == 0 && mode == 1) && !(opcode == CastSpell && level > 0 && level <= MaxCasterLevel && mode == 2)) return null;
            string id = Encoding.ASCII.GetString(effect, 20, 8).TrimEnd('\0').ToUpperInvariant();
            return !IsValidResource(id) ? null : new StrikeSpell { Resource = id, Level = (int)level, Target = target,
                Chance = Math.Min(100, effect[18] + 1) };
        }

        internal static byte[] Create(string resource, int level, int chance, StrikeCastTarget target = StrikeCastTarget.HitCreature)
        {
            string id = (resource ?? "").ToUpperInvariant();
            if (!IsValidResource(id)) throw new ArgumentException("法術代碼須為 1 至 8 個可用的 ASCII 字元。");
            if (level < 0 || level > MaxCasterLevel || chance < 1 || chance > 100)
                throw new ArgumentOutOfRangeException("level", "施法等級或觸發機率超出範圍。");
            if (target == StrikeCastTarget.HitPoint && level != 0)
                throw new ArgumentException("地點法術瞬發時使用攻擊者等級。");
            var effect = new byte[48];
            effect[0] = target == StrikeCastTarget.HitPoint ? (byte)CastAtPoint : (byte)CastSpell;
            // Target 9 defers the caster-side effect until the weapon projectile
            // hits. For opcode 148 the caster casts at the attack's destination.
            effect[2] = target == StrikeCastTarget.HitCreature ? HitCreature : OriginalCaster;
            effect[4] = (byte)level;
            effect[8] = level == 0 ? (byte)1 : (byte)2;
            effect[12] = 1;
            effect[18] = (byte)(chance - 1);
            Encoding.ASCII.GetBytes(id).CopyTo(effect, 20);
            return effect;
        }
    }
}
