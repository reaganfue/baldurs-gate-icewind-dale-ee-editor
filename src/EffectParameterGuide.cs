using System.Collections.Generic;

namespace ThreeRealms
{
    // Original field guidance for the EE ITM format. Numeric encodings reference the IESDP.
    // https://gibberlings3.github.io/iesdp/opcodes/bgee.htm
    internal static partial class EffectParameterGuide
    {
        private const string Unused = "未使用，新建效果可填 0。";
        private const string Unknown = "用途尚未確認，編輯既有效果時可沿用原值。";
        internal const string UnknownFields = "實際效果　此代碼的遊戲行為尚未確認。\n參數一　" + Unknown + "\n參數二　" + Unknown;

        private sealed class Entry
        {
            internal readonly string Outcome, First, Second, Note;

            internal Entry(string outcome, string first, string second, string note)
            {
                Outcome = outcome;
                First = first;
                Second = second;
                Note = note;
            }
        }

        private static readonly Dictionary<int, Entry> Entries = Build();

        private static Dictionary<int, Entry> Build()
        {
            var entries = new Dictionary<int, Entry>();
            Add000To089(entries);
            Add090To179(entries);
            Add180To269(entries);
            Add270To367(entries);
            return entries;
        }

        private static void Add(Dictionary<int, Entry> entries, int code, string outcome, string first, string second,
            string note = null)
        {
            entries.Add(code, new Entry(outcome, first, second, note));
        }

        internal static string FieldHelp(int code, int parameter)
        {
            Entry entry;
            if (!Entries.TryGetValue(code, out entry)) return null;
            return parameter == 1 ? entry.First : parameter == 2 ? entry.Second : null;
        }

        internal static string Format(int code, UiLanguage language = null)
        {
            Entry entry;
            if (!Entries.TryGetValue(code, out entry)) return null;
            if (language != null && language.English)
            {
                string guide = "Effect: " + language.Text(entry.Outcome) +
                    "\nParameter 1: " + language.Text(entry.First) + "\nParameter 2: " + language.Text(entry.Second);
                return string.IsNullOrEmpty(entry.Note) ? guide : guide + "\nNote: " + language.Text(entry.Note);
            }
            string text = "實際效果　" + entry.Outcome + "\n參數一　" + entry.First + "\n參數二　" + entry.Second;
            return string.IsNullOrEmpty(entry.Note) ? text : text + "\n補充　" + entry.Note;
        }
    }
}
