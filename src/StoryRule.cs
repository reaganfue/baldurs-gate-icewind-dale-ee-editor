using System;
using System.Globalization;
using System.Linq;

namespace ThreeRealms
{
    internal sealed class StoryChoice
    {
        internal readonly int Value;
        internal readonly string Label;

        internal StoryChoice(int value,string label)
        {
            Value = value;
            Label = label;
        }
        public override string ToString()
        {
            return Value.ToString(CultureInfo.InvariantCulture) + "  ·  " + Label;
        }
    }

    // A choice only changes this one GLOBAL. Related names are context, never implicit edits.
    internal sealed class StoryRule
    {
        internal readonly string Key, Category, Title, Description, Sources;
        internal readonly string[] Related;
        internal readonly StoryChoice[] Choices;

        internal StoryRule(string key,string category,string title,string description,string sources,
            string related,params StoryChoice[] choices)
        {
            Key = key;
            Category = category;
            Title = title;
            Description = description;
            Sources = sources;
            Related = (related ?? "").Split(new[] { ' ' },StringSplitOptions.RemoveEmptyEntries);
            Choices = choices;
        }
        internal string Label(int? value)
        {
            var match = Choices.FirstOrDefault(c => c.Value == value);
            if (match != null) return match.Label;
            return ImportItem.Processed(Key,value) ? "後續腳本已處理標記" : null;
        }
        internal string Describe(int? value)
        {
            if (value == null) return "未記錄";
            return value.Value.ToString(CultureInfo.InvariantCulture) + "  ·  " + (Label(value) ?? "未對照");
        }
    }
}
