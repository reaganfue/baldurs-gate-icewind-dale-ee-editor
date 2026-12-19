using System;
using System.Collections.Generic;
using System.Linq;

namespace ThreeRealms
{
    // A goal is a set of preconditions, never the actions of the response.
    internal sealed class BranchPlan
    {
        internal readonly string Title, Key, Source;
        internal readonly QuestStep Step;
        internal string Evidence, Note, Blocked;
        internal ComparisonChange[] Fields = new ComparisonChange[0];
        internal ComparisonChange[] Changes { get { return Fields.Where(c=>c.Before!=c.After).ToArray(); } }
        internal bool Available { get { return Blocked==null && Fields.Length>0; } }
        readonly GlobalVariables variables;

        BranchPlan(string title,string key,string source,QuestStep step,GlobalVariables variables)
        {
            Title=title;
            Key=key;
            Source=source;
            Step=step;
            this.variables=variables;
            Evidence=source;
            Note=step.Note;
        }

        public override string ToString() { return Title+(Blocked==null ? "" : "　（僅查閱）"); }

        internal static BranchPlan[] For(QuestFlow flow,WorldReferences index,GlobalVariables variables,
            Func<string,StoryRule> lookup)
        {
            var plans=new List<BranchPlan>();
            var items=ImportItem.Rules.Where(i=>i.Followup!=null).ToArray();
            bool shared=flow.Steps.Any(s=>s.Key=="BD_HAVE_SOD" && s.Source=="AR0808.BCS");
            foreach(var item in items)
            {
                var node=flow.Steps.FirstOrDefault(s=>s.Key==item.Variable && s.Source==item.Followup && s.Value==1);
                if(node==null && !shared) continue;
                var plan=new BranchPlan(item.Name+"　配置前置",item.Variable,item.Followup,node ?? flow.Steps[0],variables);
                plan.Note="只核對這件物品和共用的 BD_HAVE_SOD。共同條件也可能影響其他已登記的物品。"+
                    "不搬移或發放裝備，不會代填後續的 2。";
                var matches=BranchEvidence.Locate(index,item.Variable,item.Followup,1);
                if(matches.Length!=1 || !matches[0].Simple || !matches[0].Exact ||
                    !Pair(matches[0],"BD_HAVE_SOD",1,item.Variable,1) ||
                    !matches[0].Actions.Any(a=>Same(a.Name,item.Variable) && a.Instruction.Kind=="寫入" && a.Instruction.Value==2))
                    plan.Blocked="本機沒有唯一、完整的兩項配置條件。"+(item.Code=="BDROBE05" ? "艾德溫另有換袍條件。" : "請查看卡關分析。");
                else plan.Populate(matches[0],lookup);
                plans.Add(plan);
            }
            if(plans.Count!=0) return plans.ToArray();

            foreach(var step in flow.Steps)
            {
                var plan=new BranchPlan(step.Title,step.Key,step.Source,step,variables);
                plans.Add(plan);
                if(step.Source=="BDTEERA.DLG" && step.Key=="BD_TO_THE_BANK" && step.Value==2 && step.Reply==14)
                {
                    plan.CheckBankReply(index,lookup);
                    continue;
                }
                if(!step.Value.HasValue || flow.Shared(step))
                {
                    plan.Blocked="缺少唯一參照值，或有多個分支共用相同值。請先查卡關分析，不推定要走的路線。";
                    continue;
                }
                var places=BranchEvidence.Locate(index,step.Key,step.Source,step.Value);
                if(places.Length==0 || places.Any(p=>!p.Exact))
                {
                    plan.Blocked="缺少直接對應的前置。增量、結果值與同變數的其他位置不能用來反推分支。";
                    continue;
                }
                var first=places[0];
                if(step.Source=="BD4100.BCS" && step.Key=="BD_OPHYLIS_HAD_GOLD")
                {
                    plan.Blocked="請直接選擇按原記帳金額返還或按固定數額發放的分支，核對結算前置。";
                    continue;
                }
                if(step.Source=="BD4100.BCS" && step.Key=="BD_RESTORE_GOLD")
                {
                    plan.Note="只設定結算前置，不改金幣與 BD_TAKEN_GOLD。原版腳本按原記帳加追加額或固定 2,000 金幣處理，模組可能不同。";
                    if(places.Length!=1 || !first.Simple || (step.Value!=1 && step.Value!=2) ||
                        !Pair(first,"BD_RESTORE_GOLD",0,"BD_OPHYLIS_HAD_GOLD",step.Value==1 ? 1 : 0) ||
                        !first.Actions.Any(a=>Same(a.Name,step.Key) && a.Instruction.Kind=="寫入" && a.Instruction.Value==step.Value))
                        plan.Blocked="無法唯一核對本機金幣結算的兩項前置及後續動作。";
                    else plan.Populate(first,lookup);
                    continue;
                }
                if(first.PlainOpening && index.DialogueState(step.Source,first.State).Length==0)
                {
                    plan.Blocked="對話檔重名或開場無法定位，請核對本機來源。";
                    continue;
                }
                bool opening=places.All(p=>p.PlainOpening && p.State==first.State);
                if(!opening && (places.Length!=1 || !first.Simple))
                {
                    plan.Blocked="有多個可能位置，或涉及擇一、場景、對話選項等額外條件。請先核對來源。";
                    continue;
                }
                if(first.Conditions.Length<2 || !first.Conditions.All(c=>c.Instruction.RequiresValue) ||
                    !first.Conditions.Any(c=>Same(c.Name,step.Key) && c.Instruction.Value==step.Value))
                {
                    plan.Blocked="這個節點沒有可唯一核對的多欄等值前置。單欄可從「前往紀錄」查看。";
                    continue;
                }
                if(step.Source=="DRIZZT.DLG" && step.Key=="HELPDRIZZT")
                {
                    if(!opening || first.State!=(step.Value==1 ? 6 : 5) ||
                        !Pair(first,"HELPDRIZZT",step.Value.Value,"DRIZZTGNOLLS",12))
                    {
                        plan.Blocked="本機崔斯特對話與戰後條件不符，請先核對來源。";
                        continue;
                    }
                    plan.Note="只調整戰後開場的協助紀錄與豺狼人計數。原版計數 13 是回應後的結果，模組可能不同。"+
                        "不會擊殺豺狼人、復活崔斯特、改變敵對關係或重播已結束的對話。";
                }
                plan.Populate(first,lookup);
            }
            return plans.ToArray();
        }

        // The other report writes the same 2, and a later state only reads it.
        // Authorize the two gates only for this specific, locally verified reply.
        void CheckBankReply(WorldReferences index,Func<string,StoryRule> lookup)
        {
            const string deposit="BD_TEERA_DEPOSITED";
            var replies=index.DialogueState(Source,7).Where(r=>r.Transition==Step.Reply).ToArray();
            var route=replies.Length==1 ? replies[0] : null;
            var places=BranchEvidence.Locate(index,Key,Source,Step.Value).Where(p=>p.Route==route && p.Exact).ToArray();
            if(route==null || route.ActorText!=59930 || route.ReplyText!=59931 ||
                !Same(route.NextDialog,"BDTEERA") || route.NextState!=8 ||
                !index.DialogueState(Source,8).Any(r=>r.ActorText==59936 && r.Transition>=0) ||
                !route.HasStateTrigger || !route.PlainState || !route.HasReplyTrigger || !route.PlainReply ||
                route.StateConditions.Length!=1 || !Same(route.StateConditions[0].Name,Key) ||
                route.ReplyConditions.Length!=1 || !Same(route.ReplyConditions[0].Name,deposit) ||
                !route.HasAction || !route.PlainSet || route.Actions.Length!=1 || !Same(route.Actions[0].Name,Key) ||
                route.Actions[0].Instruction.Value!=2 || places.Length!=1 || !Pair(places[0],Key,1,deposit,1))
            {
                Blocked="本機無法核對蒂拉的帳目回報、兩項等值前置及後續動作。";
                return;
            }
            Evidence=Source+"　"+places[0].Label;
            Note="只預備委託中與已收款兩項。保留失竊紀錄，不移交錢袋、不扣款、不發獎，也不代填回報結果。";
            foreach(string key in new[]{Key,deposit})
            {
                var row=variables.Find(key);
                if(row!=null && (row.ReadOnlyReason!=null || !row.Value.HasValue ||
                    (row.Original.HasValue && row.Original!=0 && row.Original!=1) || (row.Value!=0 && row.Value!=1)))
                {
                    Blocked=key+" 已回報、待刪除或數值不明，請先核對已存進度與草稿。";
                    return;
                }
            }
            Populate(places[0],lookup);
        }

        static bool Same(string a,string b) { return String.Equals(a,b,StringComparison.OrdinalIgnoreCase); }

        static bool Pair(BranchEvidence place,string a,int av,string b,int bv)
        {
            return place.Conditions.Length==2 && place.Conditions.All(c=>c.Instruction.RequiresValue) &&
                place.Conditions.Any(c=>Same(c.Name,a) && c.Instruction.Value==av) &&
                place.Conditions.Any(c=>Same(c.Name,b) && c.Instruction.Value==bv);
        }

        void Populate(BranchEvidence place,Func<string,StoryRule> lookup)
        {
            Evidence=Source+"　"+(place.Dialogue && Step.Reply<0 ? "對話狀態 "+place.State+" 的開場條件" : place.Label);
            var fields=new List<ComparisonChange>();
            foreach(var condition in place.Conditions)
            {
                string key=condition.Name.ToUpperInvariant();
                var rule=lookup(key);
                int value=condition.Instruction.Value.Value;
                if(rule==null || !rule.EditableChoices.Any(c=>c.Value==value) || fields.Any(c=>Same(c.Name,key)) ||
                    key.StartsWith(StoryCatalog.Death,StringComparison.OrdinalIgnoreCase))
                {
                    Blocked=key+" 沒有唯一、可由劇情選項確認的前置值。";
                    return;
                }
                var row=new WorldEntry(key,variables.Find(key),null,true,null);
                var change=new ComparisonChange(row,rule,variables,value);
                if(change.Blocked!=null) Blocked=key+"　"+change.Blocked;
                if(ImportItem.Processed(key,change.Before) || ImportItem.Processed(key,row.Original))
                    Blocked=key+" 已處理（2），重設可能重複配置。請先查物品條件。";
                if(key=="BD_RESTORE_GOLD" && (row.Original.GetValueOrDefault()!=0 || change.Before.GetValueOrDefault()!=0))
                    Blocked="已有金幣結算紀錄或其他非零值，以免重複給付，請先核對原存檔。";
                fields.Add(change);
            }
            Fields=fields.ToArray();
        }

        internal string Apply(SaveSession target,out ComparisonBatch applied)
        {
            applied=null;
            if(!Available || Changes.Length==0 || target==null || target.Game.Globals!=variables)
                return "目前無可套用的調整，請重新核對目標。";
            // Recheck even the satisfied prerequisites that will not be written.
            foreach(var c in Fields)
                if(!c.MatchesPreview(variables,null) || variables.Find(c.Name)!=c.Entry.Local)
                    return c.Name+" 與預覽不同，整批未套用。請返回重新預覽。";
            var batch=new ComparisonBatch(variables,Changes);
            var error=batch.ApplyRelated(target);
            if(error==null) applied=batch;
            return error;
        }
    }
}
