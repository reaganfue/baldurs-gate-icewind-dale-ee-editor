using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace ThreeRealms
{
    // Embedded CRE offsets in GAM records are absolute. Offsets in each CRE are relative
    // to its own header. Keep the two address spaces separate when an inventory grows.
    public sealed class SaveData
    {
        private const int HeaderSize = 0xB4;
        private const int PartyRecordSize = 0x160;
        private const int FamiliarSize = 400;
        private static readonly int[] SectionOffsets = { 0x20, 0x28, 0x30, 0x38, 0x50, 0x68, 0x6C, 0x78 };
        private readonly byte[] original;
        private readonly List<ActorRecord> records = new List<ActorRecord>();
        private readonly List<Span> regions = new List<Span>();
        public List<Actor> Actors { get; private set; }
        internal GlobalVariables Globals { get; private set; }
        // GAME V2.0/V2.1 header time is in 300 units per game hour.
        internal uint SavedGameTime { get { return BitConverter.ToUInt32(original, 0x08); } }

        // The 12-byte journal table is range-checked when the GAM is opened.
        internal IEnumerable<int> SavedJournal(int section)
        {
            int at=ReadIndex(0x50), count=ReadIndex(0x4c);
            for(int i=0;i<count;i++,at+=12)
                if(original[at+10]==section) yield return BitConverter.ToInt32(original,at);
        }
        // The header's world area can differ from the party's indoor location.
        internal IEnumerable<string> SavedPartyAreas
        {
            get { return records.Where(r=>r.Actor!=null).Select(r=>SaveText(original,r.Entry+0x18,8)); }
        }
        public uint Gold { get; set; }
        public uint ReputationTenths { get; set; }

        public static SaveData Load(string gamPath)
        {
            return new SaveData(File.ReadAllBytes(gamPath));
        }

        public static SaveData Parse(byte[] raw)
        {
            if (raw == null) throw new ArgumentNullException("raw");
            return new SaveData((byte[])raw.Clone());
        }

        internal SaveData SavedCopy() { return Parse(original); }

        private SaveData(byte[] data)
        {
            original = data;
            if (data.Length < HeaderSize) throw new InvalidDataException("存檔標頭不完整。");
            string version = Encoding.ASCII.GetString(data, 0, 8);
            if (version != "GAMEV2.0" && version != "GAMEV2.1")
                throw new InvalidDataException("這個檔案不是支援的 GAME V2.0／V2.1 存檔。");
            if (String.Equals(SaveText(data, 0x94, 8), "PST", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("此存檔屬於《異域鎮魂曲》，請改用對應修改器。");

            Gold = BitConverter.ToUInt32(data, 0x18);
            ReputationTenths = BitConverter.ToUInt32(data, 0x54);
            Actors = new List<Actor>();
            if (ReadIndex(0x24) < 1 || ReadIndex(0x24) > 6)
                throw new InvalidDataException("存檔的隊伍人數應介於 1 至 6 人。");
            ReadActors(0x20, true);
            ReadActors(0x30, false);
            Actors.Sort((left, right) => left.PartyOrder.CompareTo(right.PartyOrder));
            if (Actors.Select(actor => actor.PartyOrder).Distinct().Count() != Actors.Count)
                throw new InvalidDataException("存檔中有重複的隊伍位置。");

            AddTable(0x28, 0x2C, 20);
            AddTable(0x38, 0x3C, GlobalVariables.RowSize);
            AddTable(0x50, 0x4C, 12);
            AddTable(0x6C, 0x70, 12);
            AddTable(0x78, 0x7C, 12);
            int familiar = ReadIndex(0x68);
            if (familiar != 0)
            {
                AddSpan(familiar, FamiliarSize);
                int extra = ReadIndex(familiar + 0x48);
                long count = 0;
                for (int relative = 0x4C; relative < FamiliarSize; relative += 4)
                    count += ReadIndex(familiar + relative);
                AddSpan(extra, count * 8);
            }
            int end = HeaderSize;
            foreach (Span region in regions.OrderBy(region => region.Start))
            {
                if (region.Start < end)
                    throw new InvalidDataException("存檔的資料區段互相重疊。");
                end = region.End;
            }
            Globals = new GlobalVariables(original, ReadIndex(0x38), ReadIndex(0x3C));
            int globalStart = ReadIndex(0x38);
            if (regions.Any(region => region.Start < globalStart && globalStart < region.End))
                Globals.InsertError = "全域變數表的位置落在其他資料內，無法安全新增變數。";
        }

        private int ReadIndex(int offset)
        {
            uint value = BitConverter.ToUInt32(original, offset);
            if (value > Int32.MaxValue) throw new InvalidDataException("存檔的數量或位置超出支援範圍。");
            return (int)value;
        }

        private void AddSpan(int start, long size)
        {
            if (start == 0 && size == 0) return;
            if (start < HeaderSize || start > original.Length || size > original.Length - start)
                throw new InvalidDataException("存檔含有超出檔案範圍的資料區段。");
            if (size > 0) regions.Add(new Span { Start = start, End = start + (int)size });
        }

        private void AddTable(int pointerField, int countField, int size)
        {
            AddSpan(ReadIndex(pointerField), (long)ReadIndex(countField) * size);
        }

        private void ReadActors(int tableField, bool inParty)
        {
            int start = ReadIndex(tableField);
            int count = ReadIndex(tableField + 4);
            AddTable(tableField, tableField + 4, PartyRecordSize);
            for (int i = 0; i < count; i++)
            {
                int entry = start + i * PartyRecordSize;
                int offset = ReadIndex(entry + 4);
                int size = ReadIndex(entry + 8);
                AddSpan(offset, size);
                var record = new ActorRecord { Entry = entry, Start = offset, Size = size };
                records.Add(record);
                if (!inParty) continue;
                if (size < Actor.HeaderSize || Encoding.ASCII.GetString(original, offset, 8) != "CRE V1.0")
                    throw new InvalidDataException("隊伍角色的 CRE V1.0 資料不完整或格式不同。");
                int order = BitConverter.ToUInt16(original, entry + 2);
                if (order > 5) throw new InvalidDataException("存檔的隊伍位置超過六個角色欄。");
                byte[] creature = new byte[size];
                Buffer.BlockCopy(original, offset, creature, 0, size);
                record.Actor = new Actor(creature, order, SaveText(original, entry + 0xC0, 32),
                    SaveText(original, entry + 0x0C, 8));
                Actors.Add(record.Actor);
            }
        }

        internal static string SaveText(byte[] data, int offset, int length)
        {
            int end = Array.IndexOf(data, (byte)0, offset, length);
            return Encoding.UTF8.GetString(data, offset, end < 0 ? length : end - offset).Trim();
        }

        public byte[] Bytes
        {
            get
            {
                var party = records.Where(record => record.Actor != null);
                var parts = party.Select(record => new Replacement {
                    Start = record.Start, Size = record.Size, Data = record.Actor.Creature
                }).ToList();
                Replacement globals = null;
                if (Globals.HasChanges)
                {
                    int start = ReadIndex(0x38);
                    if (start == 0) start = original.Length;
                    if (Globals.InsertError != null) throw new InvalidDataException(Globals.InsertError);
                    globals = new Replacement { Start = start, Size = ReadIndex(0x3C) * GlobalVariables.RowSize,
                        Data = Globals.Encode(original) };
                    parts.Add(globals);
                }
                // An empty GLOBAL table may share the first byte of the next section.
                var ordered = parts.OrderBy(part => part.Start).ThenBy(part => part.Size).ToArray();
                var resized = ordered.Where(part => part.Delta != 0).ToArray();
                int length = checked(original.Length + resized.Sum(record => record.Delta));
                byte[] result = new byte[length];
                int source = 0, target = 0;
                foreach (Replacement part in ordered)
                {
                    int gap = part.Start - source;
                    Buffer.BlockCopy(original, source, result, target, gap);
                    target += gap;
                    if (part == globals)
                    {
                        PutUInt32(result, 0x38, (uint)target);
                        PutUInt32(result, 0x3C, (uint)(part.Data.Length / GlobalVariables.RowSize));
                    }
                    Buffer.BlockCopy(part.Data, 0, result, target, part.Data.Length);
                    if (part != globals)
                    {
                        RestoreEmptyTable(part, result, target, 0x2bc); // inventory
                        if (RestoreEmptyTable(part, result, target, 0x2c4)) // effects
                            result[target + 0x33] = original[part.Start + 0x33];
                    }
                    target += part.Data.Length;
                    source = part.Start + part.Size;
                }
                Buffer.BlockCopy(original, source, result, target, original.Length - source);
                PutUInt32(result, 0x18, Gold);
                PutUInt32(result, 0x54, ReputationTenths);
                foreach (ActorRecord record in party)
                    if (record.Actor.ClearedInventorySlots != 0)
                        ClearQuickReferences(result, Relocate(record.Entry, resized), record.Actor.ClearedInventorySlots);
                if (resized.Length == 0) return result;

                // 0x48 in the GAM header is the current world-map link (often -1).
                // Only the +0x48 within the familiar structure is an absolute offset.
                foreach (int field in SectionOffsets)
                    if (field != 0x38 || globals == null) FixPointer(result, field, resized);
                int familiar = ReadIndex(0x68);
                if (familiar != 0) FixPointer(result, familiar + 0x48, resized);
                foreach (ActorRecord record in records)
                {
                    FixPointer(result, record.Entry + 4, resized);
                    if (record.Actor != null)
                        PutUInt32(result, Relocate(record.Entry + 8, resized), (uint)record.Actor.Creature.Length);
                }
                return result;
            }
        }

        // Adding the first entry can move an empty table to the end of the CRE.
        // On undo, restore the original representation without mutating the draft.
        private bool RestoreEmptyTable(Replacement part, byte[] result, int target, int field)
        {
            if (BitConverter.ToUInt32(original,part.Start+field+4)!=0 ||
                BitConverter.ToUInt32(part.Data,field+4)!=0 ||
                BitConverter.ToInt32(part.Data,field)!=part.Data.Length) return false;
            uint offset = BitConverter.ToUInt32(original,part.Start+field);
            if (part.Delta==0 || offset==0 || offset==uint.MaxValue)
                PutUInt32(result,target+field,offset);
            return true;
        }

        private static void ClearQuickReferences(byte[] data, int entry, ulong clearedSlots)
        {
            for (int i = 0; i < 4; i++)
            {
                int field = entry + 0x8c + 2 * i;
                int id = BitConverter.ToUInt16(data, field);
                bool launcherCleared = id >= 11 && id <= 14 && SlotCleared(clearedSlots, 35 + i);
                if (!SlotCleared(clearedSlots, id) && !launcherCleared) continue;
                PutUInt16(data, field, 10);
                PutUInt16(data, entry + 0x94 + 2 * i, 0);
            }
            for (int i = 0; i < 3; i++)
            {
                int field = entry + 0xb4 + 2 * i;
                if (!SlotCleared(clearedSlots, BitConverter.ToUInt16(data, field))) continue;
                PutUInt16(data, field, UInt16.MaxValue);
                PutUInt16(data, entry + 0xba + 2 * i, UInt16.MaxValue);
            }
        }

        private static bool SlotCleared(ulong slots, int scriptSlot)
        {
            return scriptSlot < 64 && (slots & (1UL << scriptSlot)) != 0;
        }

        private static void PutUInt16(byte[] data, int at, ushort value)
        {
            Buffer.BlockCopy(BitConverter.GetBytes(value), 0, data, at, 2);
        }

        private void FixPointer(byte[] result, int field, Replacement[] resized)
        {
            int pointer = ReadIndex(field);
            if (pointer != 0) PutUInt32(result, Relocate(field, resized), (uint)Relocate(pointer, resized));
        }

        private static int Relocate(int value, Replacement[] resized)
        {
            int result = value;
            foreach (Replacement record in resized)
            {
                if (value < record.Start || (value == record.Start && record.Size != 0)) break;
                if (value < record.Start + record.Size)
                    throw new InvalidDataException("存檔的區段指標落在其他資料內，無法安全調整資料大小。");
                result = checked(result + record.Delta);
            }
            return result;
        }

        internal static void PutUInt32(byte[] data, int at, uint value)
        {
            Buffer.BlockCopy(BitConverter.GetBytes(value), 0, data, at, 4);
        }

        private sealed class ActorRecord
        {
            internal int Entry, Start, Size;
            internal Actor Actor;
        }

        private sealed class Replacement
        {
            internal int Start, Size;
            internal byte[] Data;
            internal int Delta { get { return Data.Length - Size; } }
        }

        private struct Span { internal int Start, End; }
    }

    internal sealed class GlobalVariable
    {
        internal readonly int Offset;
        internal string Name { get; private set; }
        internal int? Original { get; private set; }
        internal int? Value { get; private set; }
        internal bool Changed { get { return Original != Value; } }
        internal string ReadOnlyReason { get; set; }

        internal GlobalVariable(string name, int offset, int? value)
        {
            Name = name;
            Offset = offset;
            Value = Original = value;
        }

        internal void SetValue(int? value)
        {
            if (ReadOnlyReason != null) throw new InvalidOperationException(ReadOnlyReason);
            Value = value;
        }
    }

    internal sealed class GlobalVariables
    {
        internal const int RowSize = 84;
        private const int NameSize = 32;
        private const string InvalidName = "變數名稱限 1 至 32 個可列印的 ASCII 字元，頭尾不可有空白。";
        private readonly List<GlobalVariable> entries = new List<GlobalVariable>();
        private readonly Dictionary<string, GlobalVariable> byName =
            new Dictionary<string, GlobalVariable>(StringComparer.OrdinalIgnoreCase);

        internal IEnumerable<GlobalVariable> Entries { get { return entries.AsReadOnly(); } }
        internal bool HasChanges { get { return entries.Any(row => row.Changed); } }
        internal string InsertError { get; set; }

        internal GlobalVariables(byte[] data, int offset, int count)
        {
            for (int i = 0; i < count; i++, offset += RowSize)
            {
                int end = Array.IndexOf(data, (byte)0, offset, NameSize);
                string name = Encoding.UTF8.GetString(data, offset, end < 0 ? NameSize : end - offset);
                var row = new GlobalVariable(name, offset, BitConverter.ToInt32(data, offset + 0x28));
                // EE saves also use zero for integers. Preserve all other type flags verbatim.
                int type = BitConverter.ToUInt16(data, offset + 0x20);
                if (!ValidName(name)) row.ReadOnlyReason = InvalidName;
                else if (type != 0 && type != 1)
                    row.ReadOnlyReason = "變數型別 " + type + " 無法確認為整數，僅供查閱。";
                var first = Find(name);
                if (first != null)
                    first.ReadOnlyReason = row.ReadOnlyReason = "存檔有同名變數，無法辨認要修改的紀錄。";
                else byName.Add(name, row);
                entries.Add(row);
            }
        }

        private static bool ValidName(string name)
        {
            return !String.IsNullOrEmpty(name) && name.Length <= NameSize && name == name.Trim() &&
                name.All(c => c >= ' ' && c <= '~');
        }

        internal static string NameError(string name) { return ValidName(name) ? null : InvalidName; }

        internal GlobalVariable Find(string name)
        {
            GlobalVariable row;
            return name != null && byName.TryGetValue(name, out row) ? row : null;
        }

        internal void Set(string name, int value)
        {
            if (!ValidName(name)) throw new InvalidOperationException(InvalidName);
            var row = Find(name);
            if (row == null)
            {
                row = new GlobalVariable(name, 0, null);
                entries.Add(row);
                byName.Add(name, row);
            }
            row.SetValue(value);
        }

        internal void Remove(string name)
        {
            var row = Find(name);
            if (row == null) throw new InvalidOperationException("找不到要刪除的全域變數。");
            row.SetValue(null);
            if (!row.Original.HasValue)
            {
                entries.Remove(row);
                byName.Remove(name);
            }
        }

        internal void Revert(string name)
        {
            var row = Find(name);
            if (row == null) throw new InvalidOperationException("找不到要復原的全域變數。");
            if (row.Original.HasValue) row.SetValue(row.Original);
            else Remove(name);
        }

        internal byte[] Encode(byte[] original)
        {
            byte[] data = new byte[checked(entries.Count(row => row.Value.HasValue) * RowSize)];
            int offset = 0;
            foreach (var row in entries)
            {
                if (!row.Value.HasValue) continue;
                if (row.Original.HasValue)
                    Buffer.BlockCopy(original, row.Offset, data, offset, RowSize);
                else Encoding.ASCII.GetBytes(row.Name, 0, row.Name.Length, data, offset);
                if (row.Changed)
                    SaveData.PutUInt32(data, offset + 0x28, unchecked((uint)row.Value.Value));
                offset += RowSize;
            }
            return data;
        }
    }

    public sealed partial class Actor
    {
        internal const int HeaderSize = 0x2D4;
        internal byte[] Creature { get; set; }
        internal ulong ClearedInventorySlots { get; set; }
        internal int PartyOrder { get; private set; }
        public string Name { get; private set; }
        public string CustomName { get; private set; }
        public int NameRef { get { return BitConverter.ToInt32(Creature, 8); } }
        public uint Experience
        {
            get { return BitConverter.ToUInt32(Creature, 0x18); }
            set { SaveData.PutUInt32(Creature, 0x18, value); }
        }

        internal Actor(byte[] data, int order, string customName, string resource)
        {
            Creature = data;
            PartyOrder = order;
            CustomName = customName;
            string script = SaveData.SaveText(data, 0x280, 32);
            Name = customName;
            if (String.IsNullOrWhiteSpace(Name) && !String.Equals(script, "None", StringComparison.OrdinalIgnoreCase))
                Name = script;
            if (String.IsNullOrWhiteSpace(Name)) Name = resource;
            if (String.IsNullOrWhiteSpace(Name)) Name = "隊員 " + (order + 1);
        }

        public override string ToString() { return Name; }

        public int CurrentHP { get { return BitConverter.ToInt16(Creature, 0x24); } set { SetWord(0x24, value); } }
        public int MaxHP { get { return BitConverter.ToInt16(Creature, 0x26); } set { SetWord(0x26, value); } }
        public int Strength { get { return Creature[0x238]; } set { SetByte(0x238, value); } }
        public int ExStrength { get { return Creature[0x239]; } set { SetByte(0x239, value); } }
        public int Intelligence { get { return Creature[0x23A]; } set { SetByte(0x23A, value); } }
        public int Wisdom { get { return Creature[0x23B]; } set { SetByte(0x23B, value); } }
        public int Dexterity { get { return Creature[0x23C]; } set { SetByte(0x23C, value); } }
        public int Constitution { get { return Creature[0x23D]; } set { SetByte(0x23D, value); } }
        public int Charisma { get { return Creature[0x23E]; } set { SetByte(0x23E, value); } }

        private void SetWord(int at, int value)
        {
            if (value < Int16.MinValue || value > Int16.MaxValue) throw new ArgumentOutOfRangeException("value");
            Buffer.BlockCopy(BitConverter.GetBytes((short)value), 0, Creature, at, 2);
        }

        private void SetByte(int at, int value)
        {
            if (value < 0 || value > Byte.MaxValue) throw new ArgumentOutOfRangeException("value");
            Creature[at] = (byte)value;
        }
    }
}
