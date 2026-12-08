using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace ThreeRealms
{
    internal sealed class CharacterSkill
    {
        internal readonly int Code, Maximum;
        internal readonly string Label, Help;

        internal CharacterSkill(int code, string label, string help, int maximum)
        {
            Code=code; Label=label; Help=help; Maximum=maximum;
        }
    }

    internal static class CharacterSkills
    {
        private const int EffectVersion = 0x33, EffectStart = 0x2C4, EffectCount = 0x2C8, ProficiencyOpcode = 233;
        private const uint OriginalClassFlags = 0x1F8, PointMask = 7;
        private static readonly int[] SectionPointers = { 0x2A0, 0x2A8, 0x2B0, 0x2B8, 0x2BC };
        private static readonly int[] PositionFields = { 0x78, 0x7C, 0x80, 0x84, 0x9C };

        private static CharacterSkill Weapon(int code, string label)
        {
            return new CharacterSkill(code,label,"決定使用這類武器時能獲得的專擅加成。命中、傷害與攻擊次數依遊戲和職業規則計算。",7);
        }

        internal static readonly CharacterSkill[] WeaponProficiencies = {
            Weapon(89,"手半劍"), Weapon(90,"長劍"), Weapon(91,"短劍"), Weapon(92,"斧"),
            Weapon(93,"雙手劍"), Weapon(94,"武士刀"), Weapon(95,"彎刀／脇差／忍者刀"), Weapon(96,"匕首"),
            Weapon(97,"戰錘"), Weapon(115,"棍棒"), Weapon(98,"矛"), Weapon(99,"戟"),
            Weapon(100,"連枷／晨星錘"), Weapon(101,"釘頭錘"), Weapon(102,"長棍"),
            Weapon(103,"弩"), Weapon(104,"長弓"), Weapon(105,"短弓"), Weapon(106,"飛鏢"), Weapon(107,"投石索"),
            new CharacterSkill(111,"雙手武器風格","使用雙手近戰武器時適用，會影響揮擊速度、傷害與重擊。",7),
            new CharacterSkill(112,"劍盾風格","單手武器搭配盾牌時適用，會加強對遠程攻擊的防禦。",7),
            new CharacterSkill(113,"單手武器風格","單手近戰武器且副手空著時適用，會影響防禦與重擊。",7),
            new CharacterSkill(114,"雙武器風格","兩手各持一把武器時適用，降低主手及副手的命中懲罰。",7)
        };

        internal static readonly CharacterSkill[] RogueSkills = {
            new CharacterSkill(0x6A,"扒竊","影響從他人身上偷取物品的成功率。",255),
            new CharacterSkill(0x67,"開鎖","影響打開上鎖門與容器的能力。",255),
            new CharacterSkill(0x69,"尋找／解除陷阱","影響發現及拆除陷阱的能力。",255),
            new CharacterSkill(0x68,"無聲移動","與躲藏陰影共同影響潛行。",255),
            new CharacterSkill(0x45,"躲藏陰影","與無聲移動共同影響潛行。",255),
            new CharacterSkill(0x64,"偵測幻象","啟用偵測時，影響識破附近幻象效果的能力。",255),
            new CharacterSkill(0x65,"設置陷阱","影響設置陷阱的成功率。仍需角色已有陷阱能力及使用次數。",255),
            new CharacterSkill(0x66,"鄉野傳奇","各職業皆可由此調整辨識物品的基礎值。遊戲還會計算智力、智慧與其他加成。",100)
        };

        private static void CheckCreature(byte[] creature)
        {
            if (creature == null || creature.Length < Actor.HeaderSize || Encoding.ASCII.GetString(creature,0,8) != "CRE V1.0")
                throw new InvalidDataException("此角色的 CRE V1.0 格式無法辨識。");
        }

        private static CharacterSkill Find(CharacterSkill[] skills, int code)
        {
            var skill=Array.Find(skills,s=>s.Code==code);
            if (skill==null) throw new ArgumentOutOfRangeException("code");
            return skill;
        }

        internal static int GetRogueSkill(byte[] creature, int code)
        {
            CheckCreature(creature);
            return creature[Find(RogueSkills,code).Code];
        }

        internal static byte[] SetRogueSkill(byte[] creature, int code, int value)
        {
            var skill=Find(RogueSkills,code);
            if (GetRogueSkill(creature,code)==value) return creature;
            if (value<0 || value>skill.Maximum) throw new ArgumentOutOfRangeException("value");
            var next=(byte[])creature.Clone();
            next[code]=(byte)value;
            return next;
        }

        internal static bool HasOldProficiency(byte[] creature, int code)
        {
            CheckCreature(creature);
            return (code<111 || code>114) && (BitConverter.ToUInt32(creature,0x10) & OriginalClassFlags)!=0;
        }

        internal static string ProficiencyIssue(byte[] creature)
        {
            try { new Inventory(creature); return null; }
            catch (InvalidDataException ex) { return ex.Message; }
        }

        internal static string ProficiencyIssue(byte[] creature, int code)
        {
            var table=new ProficiencyTable(creature);
            int count=table.LearnedRecords(code).Take(2).Count();
            return count>1 ? "此項有兩筆以上永久專擅紀錄，請先確認模組資料。" : null;
        }

        internal static int GetProficiency(byte[] creature, int code, bool oldClass=false)
        {
            Find(WeaponProficiencies,code);
            if (oldClass && !HasOldProficiency(creature,code)) return 0;
            var table = new ProficiencyTable(creature);
            int shift = oldClass ? 3 : 0;
            return table.LearnedRecords(code).Select(at => (int)((table.Points(at)>>shift) & PointMask)).DefaultIfEmpty().Max();
        }

        internal static byte[] SetProficiency(byte[] creature, int code, int value, bool oldClass=false)
        {
            var skill=Find(WeaponProficiencies,code);
            if (value<0 || value>skill.Maximum) throw new ArgumentOutOfRangeException("value");
            if (oldClass && !HasOldProficiency(creature,code))
                throw new InvalidOperationException("此項沒有原職業專擅點數欄位。");
            var table=new ProficiencyTable(creature);
            int shift=oldClass ? 3 : 0;
            int[] records=table.LearnedRecords(code).Take(2).ToArray();
            if (records.Length>1) throw new InvalidOperationException("此項有兩筆以上永久專擅紀錄，請先確認模組資料。");
            int at=records.Length==0 ? -1 : records[0];
            uint previous=at<0 ? 0 : table.Points(at);
            uint points=(previous & ~(PointMask<<shift)) | ((uint)value<<shift);
            if (previous==points) return creature;
            new Inventory(creature);
            if (at>=0)
            {
                var next=(byte[])creature.Clone();
                SaveData.PutUInt32(next,at+table.AmountOffset,points);
                return next;
            }
            return table.Append(code,points);
        }

        // EE party creatures store learned weapon pips as saved opcode 233 effects.
        // Read the persistent, source-free set records and leave spell/item effects intact.
        private sealed class ProficiencyTable
        {
            private readonly byte[] data;
            private readonly bool v2;
            private readonly int count, start, stride;
            internal int AmountOffset { get { return v2 ? 0x14 : 4; } }

            internal ProficiencyTable(byte[] creature)
            {
                CheckCreature(creature);
                data=creature;
                if (data[EffectVersion]>1) throw new InvalidDataException("此角色的效果資料格式無法辨識。");
                count=BitConverter.ToInt32(data,EffectCount);
                // The empty table has no records to preserve. Use the EE format for its first effect.
                v2=data[EffectVersion]==1 || count==0;
                stride=v2 ? 264 : 48;
                start=count==0 ? data.Length : BitConverter.ToInt32(data,EffectStart);
                if (count<0 || start<Actor.HeaderSize || start+(long)count*stride>data.Length)
                    throw new InvalidDataException("角色的效果區段超出檔案範圍。");
            }

            internal uint Points(int at) { return BitConverter.ToUInt32(data,at+AmountOffset); }

            internal IEnumerable<int> LearnedRecords(int code)
            {
                for (int i=0; i<count; i++)
                {
                    int at=start+i*stride;
                    if (v2 ? LearnedV2(at,code) : LearnedV1(at,code)) yield return at;
                }
            }

            // Some original BG2 records retain unused bytes after a blank resref's NUL.
            private bool LearnedV2(int at, int code)
            {
                return BitConverter.ToUInt32(data,at+8)==ProficiencyOpcode && BitConverter.ToUInt32(data,at+0x18)==(uint)code &&
                    BitConverter.ToUInt32(data,at+0x0C)<=1 && BitConverter.ToUInt32(data,at+0x10)==0 &&
                    BitConverter.ToUInt32(data,at+0x1C)==9 && BitConverter.ToUInt32(data,at+0x20)==0 &&
                    BitConverter.ToUInt32(data,at+0x24)==100 && data[at+0x28]==0 &&
                    BitConverter.ToUInt32(data,at+0x38)==0 &&
                    (BitConverter.ToUInt32(data,at+0x54) & ~2u)==0 &&
                    BitConverter.ToUInt32(data,at+0x88)==0 && data[at+0x8C]==0;
            }

            private bool LearnedV1(int at, int code)
            {
                return BitConverter.ToUInt16(data,at)==ProficiencyOpcode && BitConverter.ToUInt32(data,at+8)==(uint)code &&
                    data[at+2]<=1 && data[at+3]==0 && data[at+0x0C]==9 && (data[at+0x0D] & ~2)==0 &&
                    BitConverter.ToUInt32(data,at+0x0E)==0 && BitConverter.ToUInt16(data,at+0x12)==100 &&
                    data[at+0x14]==0 && BitConverter.ToUInt32(data,at+0x24)==0;
            }

            internal byte[] Append(int code, uint points)
            {
                int at=start+count*stride;
                var next=new byte[checked(data.Length+stride)];
                Buffer.BlockCopy(data,0,next,0,at);
                Buffer.BlockCopy(data,at,next,at+stride,data.Length-at);
                if (v2)
                {
                    next[EffectVersion]=1;
                    SaveData.PutUInt32(next,at+8,ProficiencyOpcode);
                    next[at+0x1C]=9;
                    next[at+0x24]=100;
                    foreach (int field in PositionFields) SaveData.PutUInt32(next,at+field,UInt32.MaxValue);
                    next[at+0xC4]=1;
                }
                else
                {
                    next[at]=ProficiencyOpcode;
                    next[at+2]=1;
                    next[at+0x0C]=9;
                    next[at+0x12]=100;
                }
                SaveData.PutUInt32(next,at+AmountOffset,points);
                SaveData.PutUInt32(next,at+AmountOffset+4,(uint)code);
                SaveData.PutUInt32(next,EffectStart,(uint)start);
                SaveData.PutUInt32(next,EffectCount,checked((uint)count+1));
                foreach (int field in SectionPointers)
                {
                    uint pointer=BitConverter.ToUInt32(data,field);
                    if (pointer!=UInt32.MaxValue && pointer>=at)
                        SaveData.PutUInt32(next,field,checked(pointer+(uint)stride));
                }
                new Inventory(next);
                return next;
            }
        }
    }
}
