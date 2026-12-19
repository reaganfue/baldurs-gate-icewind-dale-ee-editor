namespace ThreeRealms
{
    // Only a known true/false pair demonstrates a change. An omitted GLOBAL stays unknown.
    internal sealed class ReferenceResult
    {
        internal readonly WorldReference Instruction;
        internal readonly bool? Saved, Draft, Other;

        internal ReferenceResult(WorldReference instruction,WorldEntry field)
        {
            Instruction=instruction;
            if (!instruction.CanEvaluate) return;
            if (!ProgressReview.Invalid(field))
            {
                Saved=instruction.Evaluate(field.Original);
                Draft=instruction.Evaluate(field.Value);
            }
            if (field.Compared!=null && field.Compared.ReadOnlyReason==null)
                Other=instruction.Evaluate(field.OtherValue);
        }

        internal bool Changed { get { return Saved.HasValue && Draft.HasValue && Saved!=Draft; } }
        internal bool Differs { get { return Draft.HasValue && Other.HasValue && Draft!=Other; } }
        internal string Verdict(bool? result,string unavailable)
        {
            if (!Instruction.CanEvaluate) return "—";
            return !result.HasValue ? unavailable : result.Value ? "符合" : "不符合";
        }
    }
}
