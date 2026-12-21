using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal sealed partial class QuestFlowDialog : Form
    {
        readonly TextBox query=new TextBox {Name="FlowSearch",AccessibleName="搜尋任務、變數或出處",Dock=DockStyle.Fill};
        readonly ComboBox scope=BagLayout.Choices("流程範圍");
        readonly ComboBox book=BagLayout.Choices("遊戲篇章");
        readonly string expansionTitle;
        readonly bool ice;
        readonly Button otherBook=ReferenceUi.Button("跨篇查看","FlowOtherBook");
        QuestFlow firstMain,firstExpansion;
        Bookmark origin;
        readonly Button previousHit=ReferenceUi.Button("上一筆","FlowPreviousHit"),
            nextHit=ReferenceUi.Button("下一筆","FlowNextHit");
        readonly Label hitCount=ReferenceUi.Caption("");
        sealed class Hit
        {
            internal QuestFlow Flow;
            internal int Position;
            internal string Key { get {return Flow.Steps[Position].Key;} }
        }
        readonly List<Hit> hits=new List<Hit>();
        readonly ListBox list=new ListBox {Name="FlowList",AccessibleName="任務清單",Dock=DockStyle.Fill,
            BorderStyle=BorderStyle.None,IntegralHeight=false,DrawMode=DrawMode.OwnerDrawFixed};
        readonly QuestChart chart=new QuestChart();
        readonly UiLanguage ui;
        readonly Label status=ReferenceUi.Caption(""),title=ReferenceUi.Caption(""),stepTitle=ReferenceUi.Caption("");
        readonly Label summary=ReferenceUi.Caption(""),total=ReferenceUi.Caption("");
        readonly TextBox keyText=Readout("FlowKey","變數代碼"),values=Readout("FlowValues","存檔核對"),
            detail=Readout("FlowDetail","節點說明與出處");
        readonly Button guide=ReferenceUi.Button("下一步攻略…","FlowGuide",true),
            open=ReferenceUi.Button("前往紀錄","OpenFlowRecord",true),
            diagnose=ReferenceUi.Button("卡關分析…","FlowDiagnosis",true),
            plan=ReferenceUi.Button("分支預覽…","FlowPlan"),
            people=ReferenceUi.Button("相關人物","FlowPeople"),
            sources=ReferenceUi.Button("查看引用…","FlowSources"),
            parent=ReferenceUi.Button("回上游","FlowParent"),next=ReferenceUi.Button("下一個同值分支","FlowShared");
        readonly QuestFlow[] flows;
        readonly Dictionary<string,StoryRule> rules;
        readonly Dictionary<string,List<string>> peopleByKey;
        GlobalVariables variables;
        readonly GlobalVariables other;
        WorldReferences index;
        internal enum Inspection { Diagnosis, Plan, Guide }
        internal Func<QuestFlow,QuestStep,Inspection,System.Threading.Tasks.Task<WorldReferences>> Diagnose;
        internal void JumpFromGuide(int position,WorldReferences snapshot)
        {
            index=snapshot;
            canRead=true;
            SelectStep(position);
        }
        internal void AppliedPlan(string key)
        {
            SelectedName=key;
            DialogResult=DialogResult.OK;
        }
        internal QuestStep Selection { get { return at<0 || Current==null ? null : Current.Steps[at]; } }
        internal void OpenGuide() {guide.PerformClick();}
        internal int SelectionVersion {get;private set;}
        bool diagnosing;
        bool canRead;
        readonly bool canDiagnose;
        bool binding,cancelled;
        int at=-1;
        QuestFlow Current { get { return list.SelectedItem as QuestFlow ?? pinned; } }
        internal string SelectedName { get; private set; }
        internal bool SourcesRequested { get; private set; }
        internal sealed class Bookmark
        {
            internal QuestFlow Flow;
            internal int Position,Book,Scope,ScrollTop;
            internal string Search,Subject;
            internal int Mode,Level,Trigger,Outcome,Gate;
            internal Bookmark Origin;
            internal bool MatchesPerson(string personKey,bool requireActor)
            {
                var actor=Mode==3 || Mode==4 ? Subject : ActorQuery(StoryCatalog.Query(Search ?? ""));
                return actor==null ? !requireActor :
                    String.Equals(StoryCatalog.Death+actor,personKey,StringComparison.OrdinalIgnoreCase);
            }
            internal string Key { get {return Flow.Steps[Position].Key;} }
        }
        internal Bookmark ProfileLocation { get; private set; }
        internal string ProfileAnchor { get; private set; }

        internal QuestFlowDialog(Font font,string game,QuestFlow[] flows,StoryRule[] rules,string anchor,string slot,string comparison,
            GlobalVariables variables,GlobalVariables other,bool canRead,WorldReferences index,
            Dictionary<string,List<string>> peopleByKey,Bookmark resume,string script,UiLanguage ui,bool pendingScan=false,string variable=null)
        {
            gameId=game;
            this.ui=ui;
            ice=game=="IWDEE";
            expansionTitle=ice ? "Heart of Winter" : game=="BGEE" ? "Dragonspear" : "Throne of Bhaal";
            this.peopleByKey=peopleByKey;
            this.flows=flows;
            this.rules=rules.ToDictionary(r=>r.Key,StringComparer.OrdinalIgnoreCase);
            this.variables=variables;
            this.other=other;
            this.canRead=canRead;
            canDiagnose=canRead || pendingScan;
            this.index=index;
            Text="任務流程";
            Name="QuestFlowDialog";
            Font=font;
            ForeColor=ReferenceUi.Ink;
            BackColor=Color.White;
            ClientSize=new Size(1140,738);
            MinimumSize=new Size(903,561);
            MinimizeBox=false;
            StartPosition=FormStartPosition.CenterParent;
            var body=Stack(36,30,34,34,0,42);
            body.Padding=new Padding(12);
            var header=ReferenceUi.Caption("   任務流程　　　目前槽　"+slot+(comparison==null ? "" : "　　　同代對照　"+comparison));
            Header(header);
            var banner=ReferenceUi.Table(2);
            banner.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            banner.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            banner.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            banner.BackColor=ReferenceUi.Plum;
            banner.Controls.Add(ui.Header(header),0,0);
            otherBook.Margin=new Padding(4,2,3,2);
            otherBook.Width=135;
            otherBook.FlatStyle=FlatStyle.Flat;
            otherBook.FlatAppearance.BorderSize=0;
            otherBook.BackColor=ReferenceUi.Gold;
            otherBook.ForeColor=ReferenceUi.Plum;
            otherBook.Dock=DockStyle.Right;
            banner.Controls.Add(otherBook,1,0);
            body.Controls.Add(banner,0,0);
            var panes=ReferenceUi.Table(3);
            panes.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,24));
            panes.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,44));
            panes.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,32));
            var library=Stack(29,34,34,34,0,28,35);
            library.Padding=new Padding(1,4,8,0);
            library.Controls.Add(ReferenceUi.Caption("搜尋任務、來源或 @人物代號"),0,0);
            library.Controls.Add(query,0,1);
            book.Name="FlowBook";
            book.Items.AddRange(ice ? new[]{"全部篇章",IwdStory.Main,IwdStory.Winter,IwdStory.Trials} :
                game=="BGEE" ? new[]{"全部篇章","一代本篇","龍矛圍城"} :
                new[]{"全部篇章","二代本篇","巴爾王座"});
            book.SelectedIndex=0;
            library.Controls.Add(book,0,2);
            scope.Name="FlowScope";
            scope.Items.AddRange(new[]{"全部流程","有紀錄","有草稿變更","數值相符"});
            if(other!=null) scope.Items.Add("與對照有差異");
            scope.SelectedIndex=0;
            library.Controls.Add(scope,0,3);
            list.ItemHeight=Math.Max(45,Font.Height*2+8);
            list.DrawItem+=DrawFlow;
            library.Controls.Add(list,0,4);
            total.Name="FlowTotals";
            total.ForeColor=ReferenceUi.Muted;
            library.Controls.Add(total,0,5);
            var browse=ReferenceUi.Table(2);
            browse.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
            browse.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
            browse.Controls.Add(previousHit,0,0);
            browse.Controls.Add(nextHit,1,0);
            library.Controls.Add(browse,0,6);
            panes.Controls.Add(library,0,0);

            var middle=Stack(29,30,28,28,0,38);
            middle.Padding=new Padding(3,8,3,0);
            title.Name="FlowTitle";
            title.AutoEllipsis=true;
            Header(title);
            title.Margin=Padding.Empty;
            middle.Controls.Add(title,0,0);
            summary.Name="FlowSummary";
            summary.AutoEllipsis=true;
            middle.Controls.Add(summary,0,1);
            SizeChanged+=delegate {FitTreeHeading();};
            middle.Controls.Add(currentStep,0,2);
            middle.Controls.Add(nextHint,0,3);
            middle.Controls.Add(chart,0,4);
            var nav=ReferenceUi.Table(2);
            nav.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,42));
            nav.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,58));
            nav.Padding=new Padding(0,4,0,0);
            nav.Controls.Add(parent,0,0);
            nav.Controls.Add(next,1,0);
            middle.Controls.Add(nav,0,5);
            panes.Controls.Add(middle,1,0);

            var read=Stack(35,33,123,0,39);
            read.Padding=new Padding(10,8,0,0);
            stepTitle.Name="FlowStepTitle";
            Header(stepTitle);
            read.Controls.Add(stepTitle,0,0);
            keyText.Multiline=false;
            read.Controls.Add(keyText,0,1);
            values.BackColor=ReferenceUi.Paper;
            read.Controls.Add(values,0,2);
            read.Controls.Add(detail,0,3);
            var buttons=ReferenceUi.Table(2);
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
            buttons.Controls.Add(sources,0,0);
            buttons.Controls.Add(open,1,0);
            read.Controls.Add(buttons,0,4);
            panes.Controls.Add(read,2,0);
            body.Controls.Add(MonitorBar(),0,1);
            body.Controls.Add(Strip(mode,subject,branch,stepBox,reset),0,2);
            body.Controls.Add(Strip(level,trigger,outcome,gate,locate),0,3);
            body.Controls.Add(panes,0,4);
            var footer=ReferenceUi.Table(7);
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,163));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,118));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,109));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,109));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,118));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,86));
            status.Name="FlowStatus";
            status.ForeColor=ReferenceUi.Muted;
            status.AutoEllipsis=true;
            hitCount.Name="FlowHits";
            hitCount.BackColor=ReferenceUi.Paper;
            hitCount.TextAlign=ContentAlignment.MiddleCenter;
            footer.Controls.Add(hitCount,0,0);
            footer.Controls.Add(status,1,0);
            var close=ReferenceUi.Button("關閉","CloseFlow");
            close.DialogResult=DialogResult.Cancel;
            close.Click+=delegate {cancelled=true;};
            FormClosing+=delegate {if(DialogResult!=DialogResult.OK) cancelled=true;};
            CancelButton=close;
            footer.Controls.Add(people,2,0);
            footer.Controls.Add(diagnose,3,0);
            footer.Controls.Add(plan,4,0);
            footer.Controls.Add(guide,5,0);
            footer.Controls.Add(close,6,0);
            EventHandler inspect=async (sender,args)=>{
                var step=Selection;
                if(step==null || Diagnose==null || diagnosing || cancelled) return;
                diagnosing=true;
                diagnose.Enabled=plan.Enabled=guide.Enabled=false;
                var button=(Button)sender;
                string caption=button==guide ? "下一步攻略…" : button==plan ? "分支預覽…" : "卡關分析…";
                button.Text=ui.Text(this.index==null ? "讀取條件中…" : "分析中…");
                try
                {
                    var loaded=await Diagnose(Current,step,button==plan ? Inspection.Plan :
                        button==guide ? Inspection.Guide : Inspection.Diagnosis);
                    if(loaded!=null && (loaded!=this.index || !this.canRead) && !cancelled && !IsDisposed && Selection==step)
                    {
                        SetEvidence(savedData,loaded);
                        this.canRead=true;
                        SelectStep(at);
                    }
                }
                finally
                {
                    diagnosing=false;
                    if(!IsDisposed && Visible && !cancelled)
                    {
                        button.Text=ui.Text(caption);
                        diagnose.Enabled=guide.Enabled=Selection!=null && canDiagnose;
                        if(stale) diagnose.Enabled=guide.Enabled=false;
                        plan.Enabled=!ice && diagnose.Enabled && !Moved;
                    }
                }
            };
            diagnose.Click+=inspect;
            plan.Click+=inspect;
            guide.Click+=inspect;
            body.Controls.Add(footer,0,5);
            Controls.Add(body);
            chart.Pick+=SelectStep;
            parent.Click+=delegate {if(at>=0 && Current.Steps[at].Parent>0) SelectStep(Current.Steps[at].Parent-1);};
            next.Click+=delegate {
                if(at<0) return;
                var step=Current.Steps[at];
                for(int i=1;i<Current.Steps.Length;i++)
                {
                    int pos=(at+i)%Current.Steps.Length;
                    var candidate=Current.Steps[pos];
                    if(candidate.Key==step.Key && candidate.Value==step.Value) {SelectStep(pos); return;}
                }
            };
            if(resume!=null && resume.Key==anchor)
            {
                book.SelectedIndex=resume.Book;
                scope.SelectedIndex=resume.Scope;
                query.Text=resume.Search;
                origin=resume.Origin;
            }
            else
            {
                resume=null;
                if(script!=null) query.Text="@"+script;
            }
            SetupBrowser(resume,variable);
            if(resume!=null)
            {
                binding=true;
                level.SelectedIndex=resume.Level;trigger.SelectedIndex=resume.Trigger;
                outcome.SelectedIndex=resume.Outcome;gate.SelectedIndex=resume.Gate;
                binding=false;
            }
            query.TextChanged+=delegate {if(!binding){origin=null; Filter(null);}};
            book.SelectedIndexChanged+=delegate {
                if(binding) return;
                origin=null;
                if(mode.SelectedIndex==4) FillSubjects(Subject);
                Filter(at<0 ? null : Current.Steps[at].Key);
            };
            otherBook.Click+=delegate {ChangeBook();};
            previousHit.Click+=delegate {MoveHit(-1);};
            nextHit.Click+=delegate {MoveHit(1);};
            scope.SelectedIndexChanged+=delegate {if(!binding) Filter(at<0 ? null : Current.Steps[at].Key);};
            list.SelectedIndexChanged+=delegate { if(!binding) {pinned=null;Display(null);} };
            open.Click+=delegate {Finish(open);};
            sources.Click+=delegate {Finish(sources);};
            people.Click+=delegate {Finish(people);};
            ui.Format(book);
            ui.Format(scope);
            ui.BindCaptions(this);
            ui.Observe(this,delegate {
                header.Text=ui.English ? "   Quest map · "+slot+(other==null ? "" : "   Compare: "+comparison) :
                    "   任務流程　　　目前槽　"+slot+(comparison==null ? "" : "　　　同代對照　"+comparison);
                binding=true;
                try {UiLanguage.RefreshLabels(book);UiLanguage.RefreshLabels(scope);}
                finally {binding=false;}
                SyncCaption();
                FormatBrowser(mode.SelectedIndex,Subject);
                Navigation();
                list.Invalidate();
                if(Current!=null) {chart.Translate(ui);MarkChart();}
                RenderHeading();
                RenderSelection();
            });
            Filter(anchor,resume);
        }
        static TextBox Readout(string name,string caption)
        {
            return new TextBox {Name=name,AccessibleName=caption,Dock=DockStyle.Fill,ReadOnly=true,
                Multiline=true,ScrollBars=ScrollBars.Vertical,BackColor=Color.White,BorderStyle=BorderStyle.None};
        }
        static void Header(Label label)
        {
            label.BackColor=ReferenceUi.Plum;
            label.ForeColor=Color.White;
            label.AutoEllipsis=true;
        }
        static TableLayoutPanel Stack(params int[] rows)
        {
            var panel=ReferenceUi.Table();
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            foreach(int h in rows) panel.RowStyles.Add(h==0 ? new RowStyle(SizeType.Percent,100) : new RowStyle(SizeType.Absolute,h));
            return panel;
        }
        void DrawFlow(object sender,DrawItemEventArgs e)
        {
            if(e.Index<0 || e.Index>=list.Items.Count) return;
            var flow=(QuestFlow)list.Items[e.Index];
            bool selected=(e.State & DrawItemState.Selected)!=0;
            using(var brush=new SolidBrush(selected ? ReferenceUi.Plum : e.Index%2==0 ? ReferenceUi.Paper : Color.White))
                e.Graphics.FillRectangle(brush,e.Bounds);
            var rect=Rectangle.Inflate(e.Bounds,-7,-2);
            TextRenderer.DrawText(e.Graphics,(kinds[flow]==0 ? T("未分類 · ","Unclassified · ") : "")+ui.Text(flow.Title),Font,rect,selected ? Color.White : ReferenceUi.Ink,
                TextFormatFlags.WordBreak|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
            e.DrawFocusRectangle();
        }
        bool Includes(QuestStep step)
        {
            var row=variables.Find(step.Key);
            switch(scope.SelectedIndex)
            {
                case 1: return row!=null && row.Value.HasValue;
                case 2: var original=Draft.Find(step.Key); return original!=null && original.Changed;
                case 3: var preview=Draft.Find(step.Key); return preview!=null && preview.ReadOnlyReason==null && step.Value.HasValue && preview.Value==step.Value;
                case 4: return other!=null && WorldEntry.Different(row,other.Find(step.Key));
                default: return true;
            }
        }
        bool Matches(QuestStep step,string text)
        {
            return new[]{step.Key,step.Title,step.Source,step.Note,rules[step.Key].Title}
                .Any(t=>UiLanguage.Matches(t,text));
        }
        static string ActorQuery(string text)
        {
            return text.StartsWith("@",StringComparison.Ordinal) ? text.Substring(1).Trim() : null;
        }
        Bookmark LocationInBook()
        {
            return new Bookmark {Flow=Current,Position=at,Search=query.Text,Book=book.SelectedIndex,
                Scope=scope.SelectedIndex,Mode=mode.SelectedIndex,Subject=Subject,
                Level=level.SelectedIndex,Trigger=trigger.SelectedIndex,Outcome=outcome.SelectedIndex,Gate=gate.SelectedIndex,Origin=origin,ScrollTop=-chart.AutoScrollPosition.Y};
        }
        QuestFlow Destination()
        {
            if(Current==null || at<0) return null;
            if(Current.Book==QuestBook.Main) return firstExpansion;
            if(Current.Book==QuestBook.Expansion) return firstMain;
            return null;
        }
        void ChangeBook()
        {
            if(cancelled || binding || SelectedName!=null) return;
            var back=origin;
            var destination=Destination();
            if(back==null && destination==null) return;
            // Preserve the exact node, even for multiple branches sharing one key and value.
            origin=back==null ? LocationInBook() : null;
            binding=true;
            try
            {
                book.SelectedIndex=back!=null ? back.Book : destination.Book==QuestBook.Main ? 1 : 2;
                if(back!=null) scope.SelectedIndex=back.Scope;
            }
            finally {binding=false;}
            Filter(back==null ? null : back.Key,back,destination);
        }
        void Filter(string anchor,Bookmark resume=null,QuestFlow destination=null,bool preserve=false)
        {
            var previous=Current;
            pinned=null;
            string text=StoryCatalog.Query(query.Text);
            string actor=ActorQuery(text);
            binding=true;
            list.BeginUpdate();
            try
            {
                list.Items.Clear();
                hits.Clear();
                firstMain=firstExpansion=null;
                foreach(var flow in flows)
                {
                    bool hidden=book.SelectedIndex!=0 && flow.Book!=QuestBook.Both &&
                        book.SelectedIndex!=(flow.Book==QuestBook.Main ? 1 : flow.Book==QuestBook.Expansion ? 2 : 3);
                    if(hidden && (actor==null || (flow.Book==QuestBook.Main ? firstMain : firstExpansion)!=null)) continue;
                    bool whole=text.Length==0 || UiLanguage.Matches(flow.Title,text) || UiLanguage.Matches(flow.Summary,text);
                    int before=hits.Count;
                    for(int i=0;i<flow.Steps.Length;i++)
                    {
                        var step=flow.Steps[i];
                        if(!Includes(step) || !MatchesSubject(flow,step)) continue;
                        List<string> scripts;
                        bool matches=actor==null ? whole || Matches(step,text) :
                            peopleByKey.TryGetValue(step.Key,out scripts) && scripts.Contains(actor,StringComparer.OrdinalIgnoreCase);
                        if(!matches || !StatusMatches(flow,i)) continue;
                        if(actor!=null)
                        {
                            if(flow.Book==QuestBook.Main && firstMain==null) firstMain=flow;
                            if(flow.Book==QuestBook.Expansion && firstExpansion==null) firstExpansion=flow;
                        }
                        if(hidden) break;
                        hits.Add(new Hit {Flow=flow,Position=i});
                    }
                    if(hits.Count>before) list.Items.Add(flow);
                }
                var exact=hits.FirstOrDefault(h=>String.Equals(h.Key,anchor,StringComparison.OrdinalIgnoreCase) || String.Equals(h.Key,text,StringComparison.OrdinalIgnoreCase));
                if(resume!=null && list.Items.Contains(resume.Flow)) list.SelectedItem=resume.Flow;
                else if(preserve && resume!=null) pinned=resume.Flow;
                else if(destination!=null && list.Items.Contains(destination)) list.SelectedItem=destination;
                else if(list.Items.Count>0)
                    list.SelectedItem=previous!=null && list.Items.Contains(previous) &&
                        (exact==null || hits.Any(h=>h.Flow==previous && h.Key==exact.Key)) ? previous :
                        exact!=null ? exact.Flow : list.Items[0];
            }
            finally {list.EndUpdate();binding=false;}
            // The player may have followed an upstream step outside the current search hits.
            Display(anchor,anchor!=null && Current==previous ? at : -1,resume);
        }

        void FitTreeHeading()
        {
            if(summary.Parent==null || IsDisposed || Disposing) return;
            var middle=(TableLayoutPanel)summary.Parent;
            // Keep the location and next step visible even in the smallest supported window.
            bool compact=ClientSize.Height<600 && Current!=null;
            middle.RowStyles[1].Height=compact ? 0 : 30;
            middle.RowStyles[5].Height=compact ? 34 : 38;
            title.AccessibleDescription=summary.Text;
        }
        void RenderHeading()
        {
            var flow=Current;
            total.Text=ui.English ? list.Items.Count+" / "+flows.Length+" quests" : "顯示 "+list.Items.Count+" / "+flows.Length+" 條流程";
            if(mode.SelectedIndex==5)
            {
                int n=hits.Select(h=>h.Key).Distinct(StringComparer.OrdinalIgnoreCase).Count();
                if(n==0 && VariableKey!=null && level.SelectedIndex==0 && trigger.SelectedIndex==0 &&
                    outcome.SelectedIndex==0 && gate.SelectedIndex==0 && scope.SelectedIndex==0) n=1;
                total.Text=list.Items.Count+T(" 條流程 · "," quests · ")+n+T(" 個代碼"," codes");
            }
            title.Text=flow==null ? (ui.English ? "  No quests found" : "  找不到相符的任務") :
                "  "+ui.Text(flow.Title)+"　·　"+flow.Steps.Length+(ui.English ? " steps" : " 個節點");
            summary.Text=flow==null ? (ui.English ? "Try a shorter search or a wider filter." :
                "請縮短搜尋字詞或放寬篇章、紀錄篩選。") : ui.Text(flow.Summary);
            FitTreeHeading();
        }
        void Display(string anchor,int preferred=-1,Bookmark resume=null)
        {
            var flow=Current;
            at=-1;
            Navigation();
            chart.SetRoute(flow,NoSnapshot ? EmptyGlobals : Draft);
            chart.Translate(ui);
            MarkChart();
            RenderHeading();
            string text=StoryCatalog.Query(query.Text);
            var matches=hits.Where(h=>h.Flow==flow);
            var found=matches.FirstOrDefault(h=>h.Position==preferred) ??
                matches.FirstOrDefault(h=>String.Equals(h.Key,anchor,StringComparison.OrdinalIgnoreCase)) ??
                matches.FirstOrDefault(h=>String.Equals(h.Key,text,StringComparison.OrdinalIgnoreCase)) ??
                matches.FirstOrDefault();
            SelectStep(resume!=null && resume.Flow==flow ? resume.Position : found==null ? -1 : found.Position);
            if(resume!=null && resume.Flow==flow && resume.ScrollTop>0)
                chart.RestoreView(at,resume.ScrollTop);
            if(anchor!=null && flow!=null && !flows.Any(f=>f.Steps.Any(s=>String.Equals(s.Key,anchor,StringComparison.OrdinalIgnoreCase))))
                status.Text=T("未收錄此代碼，可改查其他任務。","No linked quest for this code.")+" "+anchor;
        }

        void MoveHit(int direction)
        {
            if(hits.Count==0 || Current==null) return;
            int n=hits.FindIndex(h=>h.Flow==Current && h.Position==at);
            if(n<0)
            {
                // Browsing a parent or sibling is allowed even outside the current search.
                n=direction>0 ? hits.FindIndex(h=>h.Flow==Current && h.Position>at) :
                    hits.FindLastIndex(h=>h.Flow==Current && h.Position<at);
                if(n<0) n=direction>0 ? hits.FindLastIndex(h=>h.Flow==Current)+1 :
                    hits.FindIndex(h=>h.Flow==Current)-1;
            }
            else n+=direction;
            var hit=hits[(n+hits.Count)%hits.Count];
            if(hit.Flow!=Current)
            {
                pinned=null;
                binding=true;
                try {list.SelectedItem=hit.Flow;}
                finally {binding=false;}
                Display(hit.Key,hit.Position);
                return;
            }
            SelectStep(hit.Position);
        }
        void SelectStep(int position)
        {
            SelectionVersion++;
            at=position;
            Locate();
            chart.Highlight(at);
            RenderSelection();
        }
        void RenderSelection()
        {
            var flow=Current;
            var step=at<0 ? null : flow.Steps[at];
            var destination=Destination();
            otherBook.Visible=origin!=null || destination!=null;
            otherBook.AccessibleName=otherBook.Text=origin!=null ? ui.Text("回原分支") :
                ui.English ? (destination==null ? "Switch campaign" : destination.Book==QuestBook.Main ? "Main campaign" :
                    expansionTitle) :
                destination==null ? "跨篇查看" : "看"+book.Items[destination.Book==QuestBook.Main ? 1 : 2];
            int match=hits.FindIndex(h=>h.Flow==flow && h.Position==at);
            hitCount.Text=ui.English ? (match<0 ? hits.Count+" matches" : "Match "+(match+1)+" / "+hits.Count) :
                match<0 ? (hits.Count==0 ? "無符合節點" : "查看上下游　符合 "+hits.Count+" 筆") :
                "符合節點　"+(match+1)+" / "+hits.Count;
            if(stale && verified) hitCount.Text=T("舊快照 · ","Stale · ")+hitCount.Text;
            previousHit.Enabled=nextHit.Enabled=hits.Count>(match<0 ? 0 : 1);
            locate.Enabled=step!=null && !stale;
            open.Enabled=step!=null;
            List<string> linked;
            int count=step!=null && peopleByKey.TryGetValue(step.Key,out linked) ? linked.Count : 0;
            people.Enabled=count>0;
            people.AccessibleName=people.Text=ui.English ? (count>0 ? "NPCs ("+count+")…" : "No links") :
                count>0 ? "相關人物 "+count+"…" : "尚無關聯";
            sources.Enabled=step!=null && canRead;
            diagnose.Enabled=guide.Enabled=step!=null && canDiagnose && !diagnosing;
            if(stale) diagnose.Enabled=guide.Enabled=false;
            plan.Enabled=!ice && diagnose.Enabled && !Moved;
            parent.Enabled=step!=null && step.Parent>0;
            next.Enabled=step!=null && flow.Shared(step);
            status.Text=ui.English ? "Choice and reward unconfirmed." : "數值相符不代表已選過該分支或領過獎勵。";
            if(NoSnapshot) status.Text=T("未能讀取，請重試。","Unreadable. Please retry.");
            else if(stale) status.Text=T("資料過期，僅供對照。","Stale. For reference only.");
            else if(match<0 && step!=null) status.Text=T("已不符合篩選，仍保留目前節點。","Outside filter. Selection retained.");
            if(step==null)
            {
                stepTitle.Text=keyText.Text=values.Text=detail.Text="";
                EmptySubject();
                return;
            }
            var rule=rules[step.Key];
            stepTitle.Text="  "+(at+1).ToString("00")+"　"+ui.Text(step.Title);
            keyText.Text=step.Key;
            values.Text=NoSnapshot ? T("未能讀取存檔。","Save unavailable.") : ui.Compare(rule,variables,other,Moved ? baseline.Game.Globals : null)+"\r\n"+
                (ui.English ? (step.Value.HasValue ? "Reference: "+step.Value+(flow.Shared(step) ? " (shared value)" : "") : "Check original value") :
                step.Value.HasValue ? "參照　"+step.Value+(flow.Shared(step) ? "　多個分支共用此值" : "") : "僅核對原值");
            string evidence=index==null ? "尚未核對本機索引" :
                index.Sources(step.Key).Contains(step.Source,StringComparer.OrdinalIgnoreCase) ? "本機有此引用" : "本機未找到此引用";
            detail.Text=Explain()+(step.Reply>=0 ? T("回應 ","Reply ")+step.Reply+"\r\n" : "")+(ui.English ? ui.Text(step.Kind)+" · "+ui.Text(step.Title)+"\r\n"+ui.Text(step.Note)+"\r\n\r\n"+
                (step.Parent==0 ? "" : "Parent: "+ui.Text(flow.Steps[step.Parent-1].Title)+"\r\n")+
                "Source: "+step.Source+"\r\n"+(index==null ? "Index not checked" :
                index.Sources(step.Key).Contains(step.Source,StringComparer.OrdinalIgnoreCase) ? "Reference found" : "Reference not found")+
                "\r\n\r\n"+ui.Text(rule.Title)+"\r\n"+ui.Text(rule.Description)+
                (canRead ? "" : canDiagnose ? "\r\nUse Conditions to continue indexing." : "\r\nLoad game data to inspect sources.") :
                step.Kind+"　"+step.Title+"\r\n"+step.Note+"\r\n\r\n"+
                (step.Parent==0 ? "" : "上游　"+flow.Steps[step.Parent-1].Title+"\r\n")+
                "出處　"+step.Source+"\r\n"+evidence+"\r\n\r\n"+rule.Title+"\r\n"+rule.Description+
                (canRead ? "" : canDiagnose ? "\r\n\r\n可按「卡關分析…」接續本次索引查詢。" :
                    "\r\n\r\n請先載入遊戲圖鑑，才能查看引用或分析卡關條件。"));
        }
        void Finish(Button action)
        {
            // Late WinForms button events can reset DialogResult before invoking Click.
            if(cancelled) {DialogResult=DialogResult.Cancel;return;}
            if(SelectedName!=null) {DialogResult=DialogResult.OK;return;}
            if(!action.Enabled) return;
            if(action==open && at<0 && VariableKey!=null)
            {
                SelectedName=VariableKey;
                DialogResult=DialogResult.OK;
                return;
            }
            if(action==people && Person!=null && at<0)
            {
                ProfileAnchor=SelectedName=StoryCatalog.Death+Person;
                DialogResult=DialogResult.OK;
                return;
            }
            if(at<0 || Current==null) return;
            SourcesRequested=action==sources;
            SelectedName=Current.Steps[at].Key;
            if(action==people)
            {
                ProfileLocation=LocationInBook();
                string actor=Person ?? ActorQuery(StoryCatalog.Query(query.Text));
                List<string> linked;
                if(actor!=null && peopleByKey.TryGetValue(SelectedName,out linked))
                {
                    string exact=linked.FirstOrDefault(s=>String.Equals(s,actor,StringComparison.OrdinalIgnoreCase));
                    if(exact!=null) ProfileAnchor=StoryCatalog.Death+exact;
                }
            }
            DialogResult=DialogResult.OK;
        }
    }
}
