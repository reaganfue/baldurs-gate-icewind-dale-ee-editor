using System;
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
        readonly DialogueRoute[] routes;
        readonly WorldReference focus;
        readonly Func<string,WorldEntry> lookup;
        readonly Func<string,StoryRule> findRule;
        readonly ResourceCatalog catalog;
        DialogueRoute[] filtered;
        ReferenceSection section;
        bool binding;
        internal string SelectedName { get; private set; }

        internal DialogueDialog(Font font,DialogueRoute[] routes,WorldReference focus,
            Func<string,WorldEntry> lookup,string slot,string comparison,Func<string,StoryRule> findRule,
            Func<Form,ReferenceSection,StoryRule,string> edit,ResourceCatalog catalog)
        {
            this.routes=routes;
            this.focus=focus;
            this.lookup=lookup;
            this.findRule=findRule;
            this.catalog=catalog;
            Name="DialogueDialog";
            Text="對話分支　｜　"+focus.Source;
            Font=font;
            StartPosition=FormStartPosition.CenterParent;
            MinimizeBox=false;
            ClientSize=new Size(984,640);
            MinimumSize=new Size(780,578);
            BackColor=Color.White;
            ForeColor=ReferenceUi.Ink;
            var body=ReferenceUi.Table();
            body.Padding=new Padding(12);
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            foreach(int height in new[]{34,38,35,-36,31,-64,55,50,38})
                body.RowStyles.Add(height<0 ? new RowStyle(SizeType.Percent,-height) : new RowStyle(SizeType.Absolute,height));
            var title=ReferenceUi.Caption("  "+focus.Source+"　·　"+catalog.Language+"　　　目前槽　"+slot+
                (comparison==null ? "" : "　　　同代對照　"+comparison));
            title.AutoEllipsis=true;
            title.BackColor=ReferenceUi.Plum;
            title.ForeColor=Color.White;
            body.Controls.Add(title,0,0);
            var bar=ReferenceUi.Table(3);
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,176));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,149));
            bar.Controls.Add(ReferenceUi.Caption("台詞、答覆或變數"),0,0);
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
            rows.Name="DialogueRows";
            rows.Columns[5].Visible=comparison!=null;
            rows.DefaultCellStyle.WrapMode=DataGridViewTriState.True;
            rows.RowTemplate.MinimumHeight=30;
            rows.AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.DisplayedCellsExceptHeaders;
            body.Controls.Add(rows,0,5);
            detail.BorderStyle=BorderStyle.None;
            body.Controls.Add(detail,0,6);
            var note=ReferenceUi.Caption("只列可辨認的全域變數。判斷逐條核對，另有其他前置的可能。動作列顯示現值，不會執行。\r\n"+
                "相同結果可能來自不同答覆。無法據此認定曾選哪一句，或保證遊戲會觸發這段對話。");
            note.ForeColor=ReferenceUi.Muted;
            body.Controls.Add(note,0,7);
            var footer=ReferenceUi.Table(5);
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            foreach(int width in new[]{135,135,156,108}) footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,width));
            hint.AutoEllipsis=true;
            footer.Controls.Add(hint,0,0);
            footer.Controls.Add(open,1,0);
            footer.Controls.Add(right,2,0);
            footer.Controls.Add(adjust,3,0);
            var back=ReferenceUi.Button("返回引用","BackFromDialogue");
            back.DialogResult=DialogResult.Cancel;
            CancelButton=back;
            footer.Controls.Add(back,4,0);
            body.Controls.Add(footer,0,8);
            Controls.Add(body);
            search.TextChanged+=delegate { Filter(); };
            picker.SelectedIndexChanged+=delegate { if(!binding) Populate(); };
            previous.Click+=delegate { if(picker.SelectedIndex>0) picker.SelectedIndex--; };
            next.Click+=delegate { if(next.Enabled) picker.SelectedIndex++; };
            rows.CurrentCellChanged+=delegate { if(!binding) Describe(); };
            open.Click+=delegate { Navigate(false); };
            right.Click+=delegate { Navigate(true); };
            adjust.Click+=delegate {
                var rule=EditableRule();
                if(rule==null) return;
                var selected=edit(this,section,rule);
                if(selected==null || DialogResult==DialogResult.Cancel) return;
                SelectedName=selected;
                DialogResult=DialogResult.OK;
            };
            Filter();
        }

        static TextBox Speech(string name,string label)
        {
            return new TextBox {Name=name,AccessibleName=label,Dock=DockStyle.Fill,ReadOnly=true,Multiline=true,
                ScrollBars=ScrollBars.Vertical,BackColor=ReferenceUi.Paper,ForeColor=ReferenceUi.Ink,BorderStyle=BorderStyle.FixedSingle};
        }
        string Words(int id)
        {
            string text=catalog.GetSearchableText(id);
            return "#"+id+"\r\n"+(String.IsNullOrWhiteSpace(text) ? "此語系找不到文字" : text);
        }
        static string Destination(DialogueRoute route)
        {
            if(route.Ends) return "對話結束";
            if(String.IsNullOrWhiteSpace(route.NextDialog) || route.NextState<0) return "去向未明";
            return "前往 "+route.NextDialog+"　狀態 "+route.NextState;
        }
        static string Position(DialogueRoute route)
        {
            return "狀態 "+route.State+"　·　回應 "+route.Transition;
        }
        static string Identified(bool present,int number)
        {
            return present && number==0 ? "未辨認" : number.ToString();
        }
        bool Matches(DialogueRoute route,string query)
        {
            if(query.Length==0) return true;
            Func<string,bool> found=s=>s.IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0;
            return found(Position(route)) || found(Destination(route)) || found(Words(route.ActorText)) ||
                (route.HasReply && found(Words(route.ReplyText))) ||
                route.StateConditions.Concat(route.ReplyConditions).Any(c=>found(c.Name) || found(c.Instruction.Expression)) ||
                route.Actions.Any(a=>found(a.Name) || found(a.Instruction.Expression));
        }
        void Filter()
        {
            var keep=picker.SelectedIndex<0 ? null : filtered[picker.SelectedIndex];
            string query=search.Text.Trim();
            filtered=routes.Where(r=>Matches(r,query)).ToArray();
            binding=true;
            picker.BeginUpdate();
            try
            {
                picker.Items.Clear();
                foreach(var route in filtered)
                    picker.Items.Add(Position(route)+"　｜　"+(route.HasReply ? "答覆 #"+route.ReplyText : "無答覆文字")+"　·　"+Destination(route));
                if(filtered.Length!=0) picker.SelectedIndex=Math.Max(0,Array.IndexOf(filtered,keep));
            }
            finally {picker.EndUpdate(); binding=false;}
            Populate();
        }
        void Populate()
        {
            int at=picker.SelectedIndex;
            previous.Enabled=at>0;
            next.Enabled=at>=0 && at+1<filtered.Length;
            count.Text=(at+1)+" / "+filtered.Length+"　共 "+routes.Length+" 筆";
            binding=true;
            try
            {
                rows.Rows.Clear();
                section=null;
                if(at<0)
                {
                    actor.Clear();
                    reply.Clear();
                    target.Text="沒有符合的分支，請更換或清除搜尋文字。";
                }
                else
                {
                    var route=filtered[at];
                    actor.Text="角色台詞　"+Words(route.ActorText);
                    reply.Text=route.HasReply ? "玩家答覆　"+Words(route.ReplyText) : "無答覆文字";
                    target.Text=Destination(route)+"　　　角色判斷 "+Identified(route.HasStateTrigger,route.StateConditions.Length)+
                        "　回應判斷 "+Identified(route.HasReplyTrigger,route.ReplyConditions.Length)+
                        "　可能動作 "+Identified(route.HasAction,route.Actions.Length)+"　（僅計可辨認的變數）";
                    section=new ReferenceSection("狀態 "+route.State+"　回應",route.Transition,
                        route.StateConditions.Concat(route.ReplyConditions).ToArray());
                    foreach(var condition in route.StateConditions) AddCondition("角色判斷",condition);
                    foreach(var condition in route.ReplyConditions) AddCondition("回應判斷",condition);
                    foreach(var action in route.Actions)
                    {
                        var entry=lookup(action.Name);
                        var row=rows.Rows[rows.Rows.Add("可能動作",entry.Name,action.Instruction.Expression,
                            entry.OriginalText,entry.ValueText,entry.ComparisonText)];
                        Mark(row,action,action.Instruction,entry.Changed,entry.Differs);
                    }
                }
            }
            finally {binding=false;}
            Describe();
        }
        void AddCondition(string label,SectionCondition condition)
        {
            var entry=lookup(condition.Name);
            var result=new ReferenceResult(condition.Instruction,entry,lookup);
            var row=rows.Rows[rows.Rows.Add(label,entry.Name,condition.Instruction.Expression,
                result.SavedText,result.DraftText,result.OtherText)];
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
        StoryRule EditableRule()
        {
            return section==null ? null : SectionDialog.EditableRule(section,Current as SectionCondition,findRule);
        }
        string Values(string key)
        {
            return SectionDialog.Values(lookup(key),rows.Columns[5].Visible);
        }
        void Describe()
        {
            var condition=Current as SectionCondition;
            right.Enabled=condition!=null && condition.Instruction.IsPair;
            open.Enabled=Current!=null;
            open.Text=open.AccessibleName=right.Enabled ? "前往左側變數" : "前往選定紀錄";
            adjust.Enabled=EditableRule()!=null;
            detail.Text=Current==null ? "" : condition==null ? Values(((SectionAction)Current).Name) :
                right.Enabled ? "左　"+Values(condition.Instruction.LeftKey)+"\r\n右　"+Values(condition.Instruction.RightKey) :
                Values(condition.Name);
            hint.Text=section==null ? "" : adjust.Enabled ? "只調整選定的條件。" :
                section.Conditions.Length==0 ? "未辨認出全域變數條件。" : "本分支的條件沒有中文選項。";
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
