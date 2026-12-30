using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace ThreeRealms
{
    // A transition belongs to one state here. Only their combined conditions can enter the draft.
    internal sealed class DialogueDialog : Form
    {
        readonly ComboBox picker=BagLayout.Choices("對話分支");
        readonly TextBox search=new TextBox {Name="DialogueSearch",Dock=DockStyle.Fill,AccessibleName="搜尋台詞、答覆或變數"};
        readonly TextBox actor=Speech("DialogueActor","角色台詞"), reply=Speech("DialogueReply","玩家答覆");
        readonly TextBox detail=Speech("DialogueDetail","選定變數實值");
        readonly Label target=ReferenceUi.Caption(""), count=ReferenceUi.Caption(""), hint=ReferenceUi.Caption("");
        readonly Button previous=ReferenceUi.Button("上一筆","PreviousDialogue"), next=ReferenceUi.Button("下一筆","NextDialogue"),
            open=ReferenceUi.Button("前往選定紀錄","OpenDialogueVariable"),
            right=ReferenceUi.Button("前往右側變數","OpenDialogueRight"),
            adjust=ReferenceUi.Button("調整分支條件…","EditDialogue",true);
        readonly DataGridView rows=BagLayout.Grid("角色與回應條件及動作",
            new[]{"分支內容","變數代碼","條件或可能的動作","已存","草稿","同代對照"},new[]{14,22,31,11,11,12});
        readonly WorldReferences index;
        readonly GlobalVariables variables;
        readonly Label title=ReferenceUi.Caption("");
        readonly string titleSuffix;
        readonly Button follow=ReferenceUi.Button("看下一段","FollowDialogue",true),
            parents=ReferenceUi.Button("查來源","DialogueParents"),
            backStep=ReferenceUi.Button("上一步","DialogueBack"),
            start=ReferenceUi.Button("回起點","DialogueStart");
        sealed class Visit
        {
            internal DialogueRoute[] Routes;
            internal DialogueRoute Selected;
            internal string Query,Scope;
            internal int Row;
        }
        readonly Stack<Visit> history=new Stack<Visit>();
        DialogueRoute[] routes, incoming, destination;
        string scope;
        readonly WorldReference focus;
        readonly Func<string,WorldEntry> lookup;
        readonly Func<string,StoryRule> findRule;
        readonly ResourceCatalog catalog;
        DialogueRoute[] filtered;
        ReferenceSection section;
        bool binding;
        internal string SelectedName { get; private set; }

        readonly UiLanguage ui;
        internal DialogueDialog(Font font,DialogueRoute[] routes,WorldReference focus,
            Func<string,WorldEntry> lookup,string slot,string comparison,Func<string,StoryRule> findRule,
            Func<Form,ReferenceSection,StoryRule,string> edit,ResourceCatalog catalog,WorldReferences index,
            GlobalVariables variables,DialogueRoute anchor=null,UiLanguage language=null)
        {
            ui=language ?? new UiLanguage();
            this.index=index;
            this.variables=variables;
            this.routes=routes;
            scope=anchor==null ? ui.Text("引用分支") : ui.Text("搜尋結果所在段落");
            this.focus=focus;
            this.lookup=lookup;
            this.findRule=findRule;
            this.catalog=catalog;
            Name="DialogueDialog";
            Font=font;
            StartPosition=FormStartPosition.CenterParent;
            MinimizeBox=false;
            ClientSize=new Size(1008,660);
            MinimumSize=new Size(790,601);
            BackColor=Color.White;
            ForeColor=ReferenceUi.Ink;
            var body=ReferenceUi.Table();
            body.Padding=new Padding(12);
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            foreach(int height in new[]{34,38,35,-36,30,37,-64,55,46,38})
                body.RowStyles.Add(height<0 ? new RowStyle(SizeType.Percent,-height) : new RowStyle(SizeType.Absolute,height));
            titleSuffix="　·　"+catalog.Language+ui.Text("　　　目前槽　")+slot+(comparison==null ? "" : ui.Text("　　　同代對照　")+comparison);
            title.Name="DialogueLocation";
            title.AutoEllipsis=true;
            title.BackColor=ReferenceUi.Plum;
            title.ForeColor=Color.White;
            body.Controls.Add(title,0,0);
            var bar=ReferenceUi.Table(3);
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,176));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,149));
            bar.Controls.Add(ReferenceUi.Caption(ui.Text("篩選這組對話")),0,0);
            bar.Controls.Add(search,1,0);
            count.TextAlign=ContentAlignment.MiddleCenter;
            bar.Controls.Add(count,2,0);
            body.Controls.Add(bar,0,1);
            var choose=ReferenceUi.Table(3);
            choose.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            choose.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,95));
            choose.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,95));
            picker.Name="DialoguePicker";
            choose.Controls.Add(picker,0,0);
            choose.Controls.Add(previous,1,0);
            choose.Controls.Add(next,2,0);
            body.Controls.Add(choose,0,2);
            var words=ReferenceUi.Table(2);
            words.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,55));
            words.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,45));
            words.Controls.Add(actor,0,0);
            words.Controls.Add(reply,1,0);
            body.Controls.Add(words,0,3);
            target.Name="DialogueTarget";
            target.AutoEllipsis=true;
            body.Controls.Add(target,0,4);
            var navigation=ReferenceUi.Table(5);
            navigation.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            foreach(int width in new[]{103,103,154,155}) navigation.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,width));
            var path=ReferenceUi.Caption(ui.Text("只瀏覽路徑，不會執行答覆。"));
            path.ForeColor=ReferenceUi.Muted;
            navigation.Controls.Add(path,0,0);
            navigation.Controls.Add(start,1,0);
            navigation.Controls.Add(backStep,2,0);
            navigation.Controls.Add(parents,3,0);
            navigation.Controls.Add(follow,4,0);
            body.Controls.Add(navigation,0,5);
            rows.Name="DialogueRows";
            rows.Columns[5].Visible=comparison!=null;
            rows.DefaultCellStyle.WrapMode=DataGridViewTriState.True;
            rows.RowTemplate.MinimumHeight=30;
            rows.AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.DisplayedCellsExceptHeaders;
            body.Controls.Add(rows,0,6);
            detail.BorderStyle=BorderStyle.None;
            body.Controls.Add(detail,0,7);
            var note=ReferenceUi.Caption(ui.Text("只列可辨認的全域變數。判斷逐條核對，另有其他前置的可能。動作列顯示現值，不會執行。\r\n")+
                ui.Text("相同結果可能來自不同答覆。無法據此認定曾選哪一句，或保證遊戲會觸發這段對話。"));
            note.ForeColor=ReferenceUi.Muted;
            body.Controls.Add(note,0,8);
            var footer=ReferenceUi.Table(5);
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            foreach(int width in new[]{135,135,156,108}) footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,width));
            hint.Name="DialogueHint";
            hint.AutoEllipsis=true;
            footer.Controls.Add(hint,0,0);
            footer.Controls.Add(open,1,0);
            footer.Controls.Add(right,2,0);
            footer.Controls.Add(adjust,3,0);
            var back=ReferenceUi.Button(anchor==null ? ui.Text("返回引用") : ui.Text("返回搜尋"),"BackFromDialogue");
            back.DialogResult=DialogResult.Cancel;
            CancelButton=back;
            footer.Controls.Add(back,4,0);
            body.Controls.Add(footer,0,9);
            Controls.Add(body);
            search.TextChanged+=delegate { if(!binding) Filter(SelectedRoute); };
            follow.Click+=delegate { VisitRoutes(destination,ui.Text("下一段")); };
            parents.Click+=delegate { VisitRoutes(incoming,ui.Text("直接來源")); };
            backStep.Click+=delegate { ReturnTo(false); };
            start.Click+=delegate { ReturnTo(true); };
            picker.SelectedIndexChanged+=delegate { if(!binding) Populate(); };
            previous.Click+=delegate { if(picker.SelectedIndex>0) picker.SelectedIndex--; };
            next.Click+=delegate { if(next.Enabled) picker.SelectedIndex++; };
            rows.CurrentCellChanged+=delegate { if(!binding) Describe(); };
            open.Click+=delegate { Navigate(false); };
            right.Click+=delegate { Navigate(true); };
            adjust.Click+=delegate {
                string reason;
                var rule=EditableRule(out reason);
                if(rule==null) return;
                var selected=edit(this,section,rule);
                if(selected==null || DialogResult==DialogResult.Cancel) return;
                SelectedName=selected;
                DialogResult=DialogResult.OK;
            };
            ui.BindCaptions(this);
            Filter(anchor);
        }

        DialogueRoute SelectedRoute { get { return picker.SelectedIndex<0 ? null : filtered[picker.SelectedIndex]; } }
        void VisitRoutes(DialogueRoute[] items,string caption)
        {
            if(SelectedRoute==null || items==null || items.Length==0) return;
            history.Push(new Visit {Routes=routes,Selected=SelectedRoute,Query=search.Text,Scope=scope,
                Row=rows.CurrentCell==null ? -1 : rows.CurrentCell.RowIndex});
            SetView(items,caption,"",null);
        }
        void ReturnTo(bool first)
        {
            if(history.Count==0) return;
            if(first) while(history.Count>1) history.Pop();
            var previousView=history.Pop();
            SetView(previousView.Routes,previousView.Scope,previousView.Query,previousView.Selected);
            if(previousView.Row>=0 && previousView.Row<rows.RowCount) rows.CurrentCell=rows[0,previousView.Row];
        }
        void SetView(DialogueRoute[] items,string caption,string query,DialogueRoute keep)
        {
            scope=caption;
            routes=items;
            binding=true;
            try { search.Text=query; }
            finally { binding=false; }
            Filter(keep);
        }

        static TextBox Speech(string name,string label)
        {
            return new TextBox {Name=name,AccessibleName=label,Dock=DockStyle.Fill,ReadOnly=true,Multiline=true,
                ScrollBars=ScrollBars.Vertical,BackColor=ReferenceUi.Paper,ForeColor=ReferenceUi.Ink,BorderStyle=BorderStyle.FixedSingle};
        }
        internal static string Words(ResourceCatalog catalog,int id,UiLanguage ui=null)
        {
            string text=catalog.GetSearchableText(id);
            return "#"+id+"\r\n"+(String.IsNullOrWhiteSpace(text) ? (ui==null ? "此語系找不到文字" : ui.Text("此語系找不到文字")) : text);
        }
        string Destination(DialogueRoute route)
        {
            if(route.Transition<0) return ui.Text("這段沒有回應");
            if(route.Ends) return ui.Text("對話結束");
            if(String.IsNullOrWhiteSpace(route.NextDialog) || route.NextState<0) return ui.Text("去向未明");
            return ui.Text("前往 ")+route.NextDialog+ui.Text("　狀態 ")+route.NextState;
        }
        string Position(DialogueRoute route)
        {
            return route.Source+ui.Text("　狀態 ")+route.State+(route.Transition<0 ? "" : ui.Text("　·　回應 ")+route.Transition);
        }
        string Identified(bool present,int number)
        {
            return present && number==0 ? ui.Text("未辨認") : number.ToString();
        }
        bool Matches(DialogueRoute route,string query,Func<string,bool> matchesWords)
        {
            if(query.Length==0) return true;
            Func<string,bool> found=s=>s.IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0;
            return found(Position(route)) || found(Destination(route)) ||
                matchesWords(Words(catalog,route.ActorText,ui)) || (route.HasReply && matchesWords(Words(catalog,route.ReplyText,ui))) ||
                route.StateConditions.Concat(route.ReplyConditions).Any(c=>found(c.Name) || found(c.Instruction.Expression) || found(ui.Evidence(c.Instruction.Expression))) ||
                route.Actions.Any(a=>found(a.Name) || found(a.Instruction.Expression) || found(ui.Evidence(a.Instruction.Expression)));
        }
        void Filter(DialogueRoute keep)
        {
            string query=search.Text.Trim();
            var matchesWords=DialogueSearchDialog.WordMatcher(query);
            filtered=routes.Where(r=>Matches(r,query,matchesWords)).ToArray();
            binding=true;
            picker.BeginUpdate();
            try
            {
                picker.Items.Clear();
                foreach(var route in filtered)
                    picker.Items.Add(Position(route)+ui.Text("　｜　")+(route.HasReply ? ui.Text("答覆 #")+route.ReplyText : ui.Text("無答覆文字"))+"　·　"+Destination(route));
                if(filtered.Length!=0) picker.SelectedIndex=Math.Max(0,Array.IndexOf(filtered,keep));
            }
            finally {picker.EndUpdate(); binding=false;}
            Populate();
        }
        void Populate()
        {
            int at=picker.SelectedIndex;
            var current=SelectedRoute;
            var source=current==null ? "" : current.Source;
            Text=ui.Text("對話分支　｜　")+source;
            title.Text="  "+scope+"　·　"+source+titleSuffix;
            start.Enabled=backStep.Enabled=history.Count>0;
            incoming=current==null ? null : index.DialogueParents(source,current.State);
            destination=current==null || current.Transition<0 || current.Ends ||
                String.IsNullOrWhiteSpace(current.NextDialog) || current.NextState<0 ? null :
                index.DialogueState(current.NextDialog+".DLG",current.NextState);
            parents.Enabled=incoming!=null && incoming.Length>0;
            parents.Text=parents.AccessibleName=parents.Enabled ? ui.Text("查來源（")+incoming.Length+ui.Text("）") : ui.Text("無直接來源");
            follow.Enabled=destination!=null && destination.Length>0;
            bool seen=follow.Enabled && (SameState(current,destination[0]) || history.Any(step=>SameState(step.Selected,destination[0])));
            follow.Text=follow.AccessibleName=follow.Enabled ? (seen ? ui.Text("重訪此段") : ui.Text("看下一段"))+ui.Text("（")+destination.Length+ui.Text("）") :
                destination!=null ? ui.Text(index.MissingDestination(current.NextDialog+".DLG")) : ui.Text("無下一段");
            previous.Enabled=at>0;
            next.Enabled=at>=0 && at+1<filtered.Length;
            count.Text=(at+1)+" / "+filtered.Length+ui.Text("　共 ")+routes.Length+ui.Text(" 筆");
            binding=true;
            try
            {
                rows.Rows.Clear();
                section=null;
                if(at<0)
                {
                    actor.Clear();
                    reply.Clear();
                    target.Text=ui.Text("沒有符合的分支，請更換或清除搜尋文字。");
                }
                else
                {
                    var route=filtered[at];
                    actor.Text=ui.Text("角色台詞　")+Words(catalog,route.ActorText,ui);
                    reply.Text=route.Transition<0 ? ui.Text("沒有回應") : route.HasReply ? ui.Text("玩家答覆　")+Words(catalog,route.ReplyText,ui) : ui.Text("無答覆文字");
                    target.Text=Destination(route)+ui.Text("　　　角色判斷 ")+Identified(route.HasStateTrigger,route.StateConditions.Length)+
                        ui.Text("　回應判斷 ")+Identified(route.HasReplyTrigger,route.ReplyConditions.Length)+
                        ui.Text("　可能動作 ")+Identified(route.HasAction,route.Actions.Length)+ui.Text("　（僅計可辨認的變數）");
                    section=new ReferenceSection(route.Transition<0 ? "狀態" : "狀態 "+route.State+"　回應",
                        route.Transition<0 ? route.State : route.Transition,
                        route.StateConditions.Concat(route.ReplyConditions).ToArray());
                    foreach(var condition in route.StateConditions) AddCondition(ui.Text("角色判斷"),condition);
                    foreach(var condition in route.ReplyConditions) AddCondition(ui.Text("回應判斷"),condition);
                    foreach(var action in route.Actions)
                    {
                        var entry=lookup(action.Name);
                        var row=rows.Rows[rows.Rows.Add(ui.Text("可能動作"),entry.Name,ui.Evidence(action.Instruction.Expression),
                            ui.Text(entry.OriginalText),ui.Text(entry.ValueText),ui.Text(entry.ComparisonText))];
                        Mark(row,action,action.Instruction,entry.Changed,entry.Differs);
                    }
                }
            }
            finally {binding=false;}
            Describe();
        }
        static bool SameState(DialogueRoute a,DialogueRoute b)
        {
            return a.State==b.State && String.Equals(a.Source,b.Source,StringComparison.OrdinalIgnoreCase);
        }
        void AddCondition(string label,SectionCondition condition)
        {
            var entry=lookup(condition.Name);
            var result=new ReferenceResult(condition.Instruction,entry,lookup);
            var row=rows.Rows[rows.Rows.Add(label,entry.Name,ui.Evidence(condition.Instruction.Expression),
                ui.Evidence(result.SavedText),ui.Evidence(result.DraftText),ui.Evidence(result.OtherText))];
            Mark(row,condition,condition.Instruction,result.Changed,result.Differs);
        }
        void Mark(DataGridViewRow row,object item,WorldReference instruction,bool changed,bool differs)
        {
            row.Tag=item;
            if(changed) row.Cells[4].Style.BackColor=ReferenceUi.Gold;
            if(differs) row.Cells[5].Style.BackColor=Color.FromArgb(219,237,249);
            if(instruction==focus) rows.CurrentCell=row.Cells[0];
        }
        object Current { get { return rows.CurrentRow==null ? null : rows.CurrentRow.Tag; } }
        StoryRule EditableRule(out string reason)
        {
            string blocked=null;
            var editable=section==null ? null : SectionDialog.EditableRule(section,Current as SectionCondition,key=>{
                var rule=findRule(key);
                if(rule==null || rule.EditableChoices.Length==0) return null;
                // Match the availability check used by the preview, including ambiguous save rows.
                var change=new ComparisonChange(lookup(key),rule,variables,rule.EditableChoices[0].Value);
                if(change.Blocked==null) return rule;
                if(blocked==null) blocked=change.Blocked;
                return null;
            });
            reason=blocked;
            return editable;
        }
        string Values(string key)
        {
            return SectionDialog.Values(lookup(key),rows.Columns[5].Visible,ui);
        }
        void Describe()
        {
            var condition=Current as SectionCondition;
            right.Enabled=condition!=null && condition.Instruction.IsPair;
            open.Enabled=Current!=null;
            open.Text=open.AccessibleName=right.Enabled ? ui.Text("前往左側變數") : ui.Text("前往選定紀錄");
            string reason;
            adjust.Enabled=EditableRule(out reason)!=null;
            detail.Text=Current==null ? "" : condition==null ? Values(((SectionAction)Current).Name) :
                right.Enabled ? ui.Text("左　")+Values(condition.Instruction.LeftKey)+ui.Text("\r\n右　")+Values(condition.Instruction.RightKey) :
                Values(condition.Name);
            hint.Text=section==null ? "" : adjust.Enabled ? ui.Text("只調整選定的條件。") :
                section.Conditions.Length==0 ? ui.Text("未辨認出全域變數條件。") : ui.Message(reason) ?? ui.Text("本分支的條件沒有中文選項。");
        }
        void Navigate(bool toRight)
        {
            if(Current==null || (toRight && !right.Enabled)) return;
            var condition=Current as SectionCondition;
            SelectedName=lookup(condition==null ? ((SectionAction)Current).Name :
                toRight ? condition.Instruction.RightKey : condition.Name).Name;
            DialogResult=DialogResult.OK;
        }
    }
}
