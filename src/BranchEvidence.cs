using System;
using System.Collections.Generic;
using System.Linq;

namespace ThreeRealms
{
    // A candidate is a concrete script block or one dialogue state/reply pair.
    // The diagram's parent relationship is never used as an inferred gate.
    internal sealed class BranchEvidence
    {
        internal readonly string Label, Source;
        internal readonly SectionCondition[] Conditions;
        internal readonly SectionAction[] Actions;
        internal readonly bool Simple, Dialogue;
        internal readonly int StateCount;
        internal readonly bool Exact;
        internal readonly bool Derived;
        internal readonly bool PlainOpening;
        internal readonly int State;
        internal readonly DialogueRoute Route;
        internal readonly string Hint = "";

        BranchEvidence(ReferenceSection section, bool exact, string source)
        {
            Source = source;
            Label = section.Label;
            Conditions = section.Conditions;
            Actions = section.Actions;
            Simple = section.SimpleConjunction;
            Hint = section.Unverified ?? "";
            Exact = exact;
        }

        BranchEvidence(DialogueRoute route, bool exact, string formula = null)
        {
            Source = route.Source;
            Dialogue = true;
            Route = route;
            State = route.State;
            PlainOpening = route.HasStateTrigger && route.PlainState && !route.HasReplyTrigger;
            Label = "狀態 " + route.State + (route.Transition<0 ? "　無回應" : "　回應 " + route.Transition) +
                (route.HasReply && route.ReplyText >= 0 ? "　台詞 #" + route.ReplyText : "");
            StateCount = route.StateConditions.Length;
            Derived = formula != null;
            Hint = formula + GateHint("狀態",route.HasStateTrigger,StateCount,route.StateHint) +
                GateHint("回應",route.HasReplyTrigger,route.ReplyConditions.Length,route.ReplyHint);
            Conditions = route.StateConditions.Concat(route.ReplyConditions).ToArray();
            Actions = route.Actions;
            Exact = exact;
        }

        static string GateHint(string origin,bool enabled,int variables,string hint)
        {
            if(!enabled) return "";
            if(hint.Length!=0) return origin+"　"+hint;
            return variables==0 ? origin+"另有未解析的判斷。" : "";
        }

        // A chart can distinguish several replies with the same variable, value and file.
        // Missing or unbound transitions must not fall back to a neighboring branch.
        internal static BranchEvidence[] ForReply(WorldReferences index,BranchEvidence[] locations,int reply)
        {
            return locations.Where(p=>p.Exact && p.Route!=null && p.Route.Transition==reply &&
                index.DialogueState(p.Source,p.State).Contains(p.Route)).ToArray();
        }

        internal static BranchEvidence[] Locate(WorldReferences index, string key, string source, int? value,
            WorldReference focus = null)
        {
            var all = index.Details(key).Where(i => String.Equals(i.Source,source,StringComparison.OrdinalIgnoreCase)
                && (focus == null || i == focus)).ToArray();
            // The number in GlobalGT/LT is a threshold and IncrementGlobal carries a delta.
            var matching = all.Where(i => focus != null || !value.HasValue ||
                i.Evaluate(value) == true || (i.Kind == "寫入" && i.Value == value)).ToArray();
            bool exact = matching.Length != 0;
            var locations = new List<BranchEvidence>();
            var seen = new HashSet<object>();
            if (!exact && value.HasValue)
            {
                // A dialogue may reach a chart value by incrementing a checked counter.
                // Require a single update and literal equality on that very same reply path.
                foreach (var add in all.Where(i=>i.IsIncrement && i.Value.HasValue))
                foreach (var route in index.DialogueRoutes(add))
                {
                    var writes = route.Actions.Where(a=>String.Equals(a.Name,key,StringComparison.OrdinalIgnoreCase)).ToArray();
                    var gates = route.StateConditions.Concat(route.ReplyConditions)
                        .Where(c=>String.Equals(c.Name,key,StringComparison.OrdinalIgnoreCase)).ToArray();
                    if (!route.PlainIncrement || writes.Length!=1 || writes[0].Instruction!=add || gates.Length!=1 ||
                        !gates[0].Instruction.RequiresValue) continue;
                    if (route.StateConditions.Contains(gates[0]) ? !route.PlainState : !route.PlainReply) continue;
                    int previous = gates[0].Instruction.Value.Value;
                    if ((long)previous+add.Value.Value!=value.Value || !seen.Add(route)) continue;
                    string formula = "若前值為 " + previous + " 且執行這個回應，計數為 " + previous + " + " + add.Value + " = " + value + "。";
                    locations.Add(new BranchEvidence(route,false,formula));
                }
                if (locations.Count>0) return locations.ToArray();
            }
            foreach (var instruction in exact ? matching : all)
            {
                var routes = index.DialogueRoutes(instruction);
                if (routes.Length > 0)
                {
                    foreach (var route in routes)
                        if (seen.Add(route)) locations.Add(new BranchEvidence(route,exact));
                    continue;
                }
                foreach (var section in index.Sections(instruction).Concat(index.ActionLocations(instruction)))
                    if (seen.Add(section)) locations.Add(new BranchEvidence(section,exact,instruction.Source));
            }
            return locations.ToArray();
        }

        // Only direct writes or individually evaluable reads. Never fall back to a
        // chart value, an increment, or an unbound DLG action/trigger table row.
        internal static BranchEvidence[] ForValue(WorldReferences index,string key,int value,bool writes)
        {
            var locations=new List<BranchEvidence>();
            var seen=new HashSet<object>();
            foreach(var item in index.Details(key).Where(i=>writes ? i.Kind=="寫入" && i.Value==value :
                i.Evaluate(value)==true))
            {
                if(item.Source.EndsWith(".DLG",StringComparison.OrdinalIgnoreCase))
                {
                    foreach(var route in index.DialogueRoutes(item,includeLines:!writes))
                        if(seen.Add(route) && index.DialogueState(route.Source,route.State).Contains(route))
                            locations.Add(new BranchEvidence(route,true));
                }
                else
                {
                    foreach(var section in writes ? index.ActionLocations(item) : index.Sections(item))
                        if(seen.Add(section)) locations.Add(new BranchEvidence(section,true,item.Source));
                }
            }
            return locations.OrderBy(p=>p.Source,StringComparer.OrdinalIgnoreCase).ToArray();
        }

        internal string Incoming(WorldReferences index,Func<string,string> render=null)
        {
            if(render==null) render=text=>text;
            if(Route==null) return "";
            var parents=index.DialogueParents(Source,State);
            if(parents.Length==0) return "";
            return "\r\n\r\n"+render("可再查上一段（僅列直接接入的對話）")+"\r\n"+String.Join("\r\n",parents.Select(r=>{
                var p=new BranchEvidence(r,true);
                return p.Source+"　"+render(p.Label)+"\r\n"+(p.Conditions.Length==0 ? render("未解析到變數前置") :
                    String.Join("、",p.Conditions.Select(c=>c.Name+"　"+render(c.Instruction.Expression))))+"　"+render(p.Hint);
            }));
        }

        internal string Origin(int i)
        {
            return Dialogue ? (i < StateCount ? "狀態" : "回應") : "判斷";
        }

        public override string ToString() {return Describe(text=>text);}

        internal string Describe(Func<string,string> render)
        {
            var names = Conditions.Select(c => c.Name).Distinct(StringComparer.OrdinalIgnoreCase).Take(4);
            return render(Label) + "　·　" + (Conditions.Length == 0 ? render("未解析出變數前置") : String.Join("、",names));
        }
    }
}
