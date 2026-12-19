using System;
using System.Collections.Generic;

namespace ThreeRealms
{
    // Only a known true/false pair demonstrates a change. An omitted GLOBAL stays unknown.
    internal sealed class ReferenceResult
    {
        internal readonly WorldReference Instruction;
        internal readonly bool? Saved, Draft, Other;
        internal readonly string Partner;
        internal readonly string SavedText, DraftText, OtherText;

        internal static Dictionary<string,WorldEntry> Index(IEnumerable<WorldEntry> rows)
        {
            var byName=new Dictionary<string,WorldEntry>(StringComparer.OrdinalIgnoreCase);
            foreach(var row in rows)
                if (!byName.ContainsKey(row.Name)) byName.Add(row.Name,row);
            return byName;
        }

        internal ReferenceResult(WorldReference instruction,WorldEntry field,Func<string,WorldEntry> lookup)
        {
            Instruction=instruction;
            if (instruction.IsPair)
            {
                var left=lookup(instruction.LeftKey);
                var right=lookup(instruction.RightKey);
                Partner=String.Equals(field.Name,instruction.LeftKey,StringComparison.OrdinalIgnoreCase) ?
                    instruction.RightKey : instruction.LeftKey;
                if (!ProgressReview.Invalid(left) && !ProgressReview.Invalid(right))
                {
                    Saved=instruction.EvaluatePair(left.Original,right.Original);
                    Draft=instruction.EvaluatePair(left.Value,right.Value);
                }
                if (left.Compared!=null && left.Compared.ReadOnlyReason==null &&
                    right.Compared!=null && right.Compared.ReadOnlyReason==null)
                    Other=instruction.EvaluatePair(left.OtherValue,right.OtherValue);
                SavedText=PairText(Saved,left.OriginalText,right.OriginalText);
                DraftText=PairText(Draft,left.ValueText,right.ValueText);
                OtherText=PairText(Other,left.ComparisonText,right.ComparisonText);
                return;
            }
            if (!instruction.CanEvaluate)
            {
                SavedText=DraftText=OtherText="—";
                return;
            }
            if (!ProgressReview.Invalid(field))
            {
                Saved=instruction.Evaluate(field.Original);
                Draft=instruction.Evaluate(field.Value);
            }
            if (field.Compared!=null && field.Compared.ReadOnlyReason==null)
                Other=instruction.Evaluate(field.OtherValue);
            SavedText=Verdict(Saved,field.OriginalText);
            DraftText=Verdict(Draft,field.ValueText);
            OtherText=Verdict(Other,field.ComparisonText);
        }

        internal bool Changed { get { return Saved.HasValue && Draft.HasValue && Saved!=Draft; } }
        internal bool Differs { get { return Draft.HasValue && Other.HasValue && Draft!=Other; } }
        static string PairText(bool? result,string left,string right)
        {
            return result.HasValue ? Verdict(result,null) : "左 "+left+Environment.NewLine+"右 "+right;
        }
        static string Verdict(bool? result,string unavailable)
        {
            return !result.HasValue ? unavailable : result.Value ? "符合" : "不符合";
        }
    }
}
