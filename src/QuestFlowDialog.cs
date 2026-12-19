using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal sealed class QuestFlowDialog : Form
    {
        readonly TextBox query=new TextBox {Name="FlowSearch",AccessibleName="搜尋任務、變數或出處",Dock=DockStyle.Fill};
        readonly ComboBox scope=BagLayout.Choices("流程範圍");
        readonly ListBox list=new ListBox {Name="FlowList",AccessibleName="任務清單",Dock=DockStyle.Fill,
            BorderStyle=BorderStyle.None,IntegralHeight=false,DrawMode=DrawMode.OwnerDrawFixed};
        readonly QuestChart chart=new QuestChart();
        readonly Label status=ReferenceUi.Caption(""),title=ReferenceUi.Caption(""),stepTitle=ReferenceUi.Caption("");
        readonly Label summary=ReferenceUi.Caption(""),total=ReferenceUi.Caption("");
        readonly TextBox keyText=Readout("FlowKey","變數代碼"),values=Readout("FlowValues","存檔核對"),
            detail=Readout("FlowDetail","節點說明與出處");
        readonly Button open=ReferenceUi.Button("前往紀錄","OpenFlowRecord",true),
            sources=ReferenceUi.Button("查看引用…","FlowSources"),
            parent=ReferenceUi.Button("回上游","FlowParent"),next=ReferenceUi.Button("下一個同值分支","FlowShared");
        readonly QuestFlow[] flows;
        readonly Dictionary<string,StoryRule> rules;
        readonly GlobalVariables variables,other;
        readonly WorldReferences index;
        readonly bool canRead;
        bool binding;
        int at=-1;
        QuestFlow Current { get { return list.SelectedItem as QuestFlow; } }
        internal string SelectedName { get; private set; }
        internal bool SourcesRequested { get; private set; }

        internal QuestFlowDialog(Font font,QuestFlow[] flows,StoryRule[] rules,string anchor,string slot,string comparison,
            GlobalVariables variables,GlobalVariables other,bool canRead,WorldReferences index)
        {
            this.flows=flows;
            this.rules=rules.ToDictionary(r=>r.Key,StringComparer.OrdinalIgnoreCase);
            this.variables=variables;
            this.other=other;
            this.canRead=canRead;
            this.index=index;
            Text="任務流程";
            Name="QuestFlowDialog";
            Font=font;
            ForeColor=ReferenceUi.Ink;
            BackColor=Color.White;
            ClientSize=new Size(1100,678);
            MinimumSize=new Size(903,561);
            MinimizeBox=false;
            StartPosition=FormStartPosition.CenterParent;
            var body=Stack(36,0,42);
            body.Padding=new Padding(12);
            var header=ReferenceUi.Caption("   任務流程　　　目前槽　"+slot+(comparison==null ? "" : "　　　同代對照　"+comparison));
            Header(header);
            body.Controls.Add(header,0,0);
            var panes=ReferenceUi.Table(3);
            panes.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,24));
            panes.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,44));
            panes.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,32));
            var library=Stack(29,34,35,0,30);
            library.Padding=new Padding(1,4,8,0);
            library.Controls.Add(ReferenceUi.Caption("搜尋任務、代碼或來源"),0,0);
            library.Controls.Add(query,0,1);
            scope.Name="FlowScope";
            scope.Items.AddRange(new[]{"全部流程","有紀錄","有草稿變更"});
            if(other!=null) scope.Items.Add("與對照有差異");
            scope.SelectedIndex=0;
            library.Controls.Add(scope,0,2);
            list.ItemHeight=Math.Max(45,Font.Height*2+8);
            list.DrawItem+=DrawFlow;
            library.Controls.Add(list,0,3);
            total.ForeColor=ReferenceUi.Muted;
            library.Controls.Add(total,0,4);
            panes.Controls.Add(library,0,0);

            var middle=Stack(35,61,0,38);
            middle.Padding=new Padding(3,8,3,0);
            title.Name="FlowTitle";
            title.AutoEllipsis=true;
            title.BackColor=ReferenceUi.Paper;
            middle.Controls.Add(title,0,0);
            summary.Name="FlowSummary";
            summary.AutoEllipsis=true;
            middle.Controls.Add(summary,0,1);
            middle.Controls.Add(chart,0,2);
            var nav=ReferenceUi.Table(2);
            nav.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,42));
            nav.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,58));
            nav.Padding=new Padding(0,4,0,0);
            nav.Controls.Add(parent,0,0);
            nav.Controls.Add(next,1,0);
            middle.Controls.Add(nav,0,3);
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
            body.Controls.Add(panes,0,1);
            var footer=ReferenceUi.Table(2);
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,104));
            status.Name="FlowStatus";
            status.ForeColor=ReferenceUi.Muted;
            status.AutoEllipsis=true;
            footer.Controls.Add(status,0,0);
            var close=ReferenceUi.Button("關閉","CloseFlow");
            close.DialogResult=DialogResult.Cancel;
            CancelButton=close;
            footer.Controls.Add(close,1,0);
            body.Controls.Add(footer,0,2);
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
            query.TextChanged+=delegate {Filter(null);};
            scope.SelectedIndexChanged+=delegate {Filter(at<0 ? null : Current.Steps[at].Key);};
            list.SelectedIndexChanged+=delegate { if(!binding) Display(null); };
            open.Click+=delegate {Finish(false);};
            sources.Click+=delegate {Finish(true);};
            Filter(anchor);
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
            TextRenderer.DrawText(e.Graphics,flow.Title,Font,rect,selected ? Color.White : ReferenceUi.Ink,
                TextFormatFlags.WordBreak|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
            e.DrawFocusRectangle();
        }
        bool Includes(QuestStep step)
        {
            var row=variables.Find(step.Key);
            switch(scope.SelectedIndex)
            {
                case 1: return row!=null && row.Value.HasValue;
                case 2: return row!=null && row.Changed;
                case 3: return WorldEntry.Different(row,other.Find(step.Key));
                default: return true;
            }
        }
        bool Matches(QuestStep step,string text)
        {
            return new[]{step.Key,step.Title,step.Source,step.Note,rules[step.Key].Title}
                .Any(t=>t.IndexOf(text,StringComparison.OrdinalIgnoreCase)>=0);
        }
        void Filter(string anchor)
        {
            var previous=Current;
            string text=StoryCatalog.Query(query.Text);
            binding=true;
            list.BeginUpdate();
            try
            {
                list.Items.Clear();
                foreach(var flow in flows)
                    if(flow.Steps.Any(Includes) && (text.Length==0 || flow.Title.IndexOf(text,StringComparison.OrdinalIgnoreCase)>=0 ||
                        flow.Summary.IndexOf(text,StringComparison.OrdinalIgnoreCase)>=0 || flow.Steps.Any(s=>Matches(s,text))))
                        list.Items.Add(flow);
                var first=list.Items.Cast<QuestFlow>().FirstOrDefault(f=>f.Steps.Any(s=>s.Key==anchor));
                if(list.Items.Count>0) list.SelectedItem=first ?? (previous!=null && list.Items.Contains(previous) ? previous : list.Items[0]);
            }
            finally {list.EndUpdate();binding=false;}
            total.Text="顯示 "+list.Items.Count+" / "+flows.Length+" 條流程";
            Display(anchor);
        }
        void Display(string anchor)
        {
            var flow=Current;
            chart.SetRoute(flow,variables);
            title.Text=flow==null ? "  找不到相符的任務" : "  "+flow.Title+"　·　"+flow.Steps.Length+" 個節點";
            summary.Text=flow==null ? "請縮短搜尋字詞或切換為「全部流程」。" : flow.Summary;
            int pos=-1;
            string text=StoryCatalog.Query(query.Text);
            if(flow!=null)
            {
                pos=Array.FindIndex(flow.Steps,s=>s.Key==anchor);
                if(pos<0 && text.Length!=0) pos=Array.FindIndex(flow.Steps,s=>s.Key==text.ToUpperInvariant());
                if(pos<0 && text.Length!=0) pos=Array.FindIndex(flow.Steps,s=>Matches(s,text));
                if(pos<0) pos=Array.FindIndex(flow.Steps,Includes);
            }
            SelectStep(pos);
            if(anchor!=null && flow!=null && !flow.Steps.Any(s=>s.Key==anchor))
                status.Text="清單未收錄目前選擇的 "+anchor+"，可改查其他任務。連線僅供查閱。";
        }
        void SelectStep(int position)
        {
            at=position;
            chart.Highlight(at);
            var flow=Current;
            var step=at<0 ? null : flow.Steps[at];
            open.Enabled=step!=null;
            sources.Enabled=step!=null && canRead;
            parent.Enabled=step!=null && step.Parent>0;
            next.Enabled=step!=null && flow.Shared(step);
            status.Text="連線表示查閱路徑。數值相符無法證明走過某段劇情、完成任務或領過獎勵。";
            if(step==null)
            {
                stepTitle.Text=keyText.Text=values.Text=detail.Text="";
                return;
            }
            var rule=rules[step.Key];
            stepTitle.Text="  "+(at+1).ToString("00")+"　"+step.Title;
            keyText.Text=step.Key;
            values.Text=StoryValues.Compare(rule,variables,other)+"\r\n"+
                (step.Value.HasValue ? "參照　"+step.Value+(flow.Shared(step) ? "　多個分支共用此值" : "") : "僅核對原值");
            string evidence=index==null ? "尚未核對本機索引" :
                index.Sources(step.Key).Contains(step.Source,StringComparer.OrdinalIgnoreCase) ? "本機有此引用" : "本機未找到此引用";
            detail.Text=step.Kind+"　"+step.Title+"\r\n"+step.Note+"\r\n\r\n"+
                (step.Parent==0 ? "" : "上游　"+flow.Steps[step.Parent-1].Title+"\r\n")+
                "出處　"+step.Source+"\r\n"+evidence+"\r\n\r\n"+rule.Title+"\r\n"+rule.Description+
                (canRead ? "" : "\r\n\r\n圖鑑或索引尚未就緒，暫時無法查看引用。");
        }
        void Finish(bool browse)
        {
            if(at<0 || Current==null || DialogResult==DialogResult.Cancel) return;
            SourcesRequested=browse;
            SelectedName=Current.Steps[at].Key;
            DialogResult=DialogResult.OK;
        }
    }
}
