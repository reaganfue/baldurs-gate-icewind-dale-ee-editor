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
        internal StoryChoice[] EditableChoices { get; private set; }
        internal bool GuideOnly { get { return EditableChoices.Length==0 && Choices.Length!=0; } }

        // A documented stage can identify a route without authorizing a draft change.
        internal static StoryRule Guide(string key,string category,string title,string description,string source,params StoryChoice[] stages)
        {
            return Guide(key,category,title,description,source,"",stages);
        }

        internal static StoryRule Guide(string key,string category,string title,string description,string source,
            string related,params StoryChoice[] stages)
        {
            return new StoryRule(key,category,title,description,source,related,stages) {
                EditableChoices=new StoryChoice[0]
            };
        }

        internal StoryRule(string key,string category,string title,string description,string sources,
            string related,params StoryChoice[] choices)
        {
            Key = key;
            Category = category;
            Title = title;
            Description = description;
            Sources = sources;
            Related = (related ?? "").Split(new[] { ' ' },StringSplitOptions.RemoveEmptyEntries);
            Choices = EditableChoices = choices;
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
