using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace ThreeRealms
{
    // Real buttons keep the route accessible by keyboard as well as by mouse.
    internal sealed class QuestChart : Panel
    {
        sealed class Node : Button
        {
            internal int ParentNumber,Depth;
            internal bool Active,Match,Shared,Dim;
            internal string Caption,ValueText,Number,Actual,Key;
            internal Color Signal;
            internal QuestStep Step;
            protected override void OnPaint(PaintEventArgs e)
            {
                Color ink=Active ? Color.White : Dim ? ReferenceUi.Muted : ReferenceUi.Ink;
                Color accent=Active ? ReferenceUi.Gold : Signal;
                e.Graphics.Clear(Active ? ReferenceUi.Plum : Color.White);
                using(var brush=new SolidBrush(accent)) e.Graphics.FillRectangle(brush,2,3,4,Height-6);
                using(var pen=new Pen(Focused ? ReferenceUi.Gold : Active ? ReferenceUi.Plum : Color.FromArgb(211,203,211),Focused ? 2 : 1))
                    e.Graphics.DrawRectangle(pen,0,0,Width-1,Height-1);
                var flags=TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.VerticalCenter;
                TextRenderer.DrawText(e.Graphics,Number,Font,new Rectangle(6,0,35,Height),accent,flags|TextFormatFlags.HorizontalCenter);
                TextRenderer.DrawText(e.Graphics,Caption,Font,new Rectangle(44,4,Width-48,Height/2-2),ink,flags);
                TextRenderer.DrawText(e.Graphics,ValueText,Font,new Rectangle(44,Height/2,Width-48,Height/2-4),accent,flags);
            }
        }

        Node[] nodes=new Node[0];
        internal event Action<int> Pick;
        internal QuestChart()
        {
            Name="FlowChart";
            AccessibleName="任務分支，按節點檢視";
            Dock=DockStyle.Fill;
            AutoScroll=true;
            DoubleBuffered=true;
            BackColor=ReferenceUi.Paper;
            Margin=Padding.Empty;
        }
        internal void SetRoute(QuestFlow flow,GlobalVariables variables)
        {
            SuspendLayout();
            try
            {
                foreach(var old in nodes) old.Dispose();
                AutoScrollPosition=Point.Empty;
                nodes=flow==null ? new Node[0] : new Node[flow.Steps.Length];
                for(int i=0;i<nodes.Length;i++)
                {
                    int position=i;
                    var step=flow.Steps[i];
                    int parent=step.Parent;
                    var row=variables.Find(step.Key);
                    bool valid=row!=null && row.ReadOnlyReason==null;
                    bool match=valid && step.Value.HasValue && row.Value==step.Value;
                    string actual=row==null ? "未記錄" : !valid ? "無法判讀" : !row.Value.HasValue ? "待刪除" :
                        (row.Changed ? WorldEntry.Format(row.Original)+" → " : "")+WorldEntry.Format(row.Value);
                    string number=(i+1).ToString("00");
                    var node=new Node {Name="FlowNode"+(i+1),Number=number,Step=step,Actual=actual,
                        Match=match,ParentNumber=parent,Depth=parent==0 ? 0 : nodes[parent-1].Depth+1,
                        Key=step.Key+(step.Value.HasValue ? " = "+step.Value : ""),TabIndex=i,
                        Shared=match && flow.Shared(step),
                        Cursor=Cursors.Hand,FlatStyle=FlatStyle.Flat};
                    node.Click+=delegate {if(Pick!=null) Pick(position);};
                    nodes[i]=node;
                    Controls.Add(node);
                }
            }
            finally { ResumeLayout(); }
            PerformLayout();
        }
        internal void Translate(UiLanguage ui)
        {
            foreach(var node in nodes)
            {
                var step=node.Step;
                node.Caption=ui.Text(step.Kind)+"　"+ui.Text(step.Title);
                node.ValueText=(ui.English ? "Draft " : "草稿 ")+ui.Text(node.Actual)+
                    (step.Value.HasValue ? (ui.English ? " · Ref " : "　參照 ")+step.Value : "")+
                    (node.Match ? (ui.English ? (node.Shared ? " · Shared" : " · Match") :
                    node.Shared ? "　共用值" : "　數值相符") : "");
                node.AccessibleName=node.Number+" "+node.Caption+" "+node.Key+" "+node.ValueText;
                node.AccessibleDescription=node.ParentNumber==0 ? (ui.English ? "Start" : "起始項") :
                    (ui.English ? "From step " : "來自節點 ")+node.ParentNumber;
                node.Invalidate();
            }
        }
        internal void Mark(Func<int,string> caption,Func<int,bool> included,Func<int,Color> signal)
        {
            for(int i=0;i<nodes.Length;i++)
            {
                var n=nodes[i];
                n.Dim=!included(i);
                n.Signal=signal(i);
                n.ValueText=caption(i)+" · "+n.ValueText;
                n.AccessibleName=n.Number+" "+n.Caption+" "+n.Key+" "+n.ValueText;
                n.Invalidate();
            }
        }
        internal void Highlight(int position)
        {
            for(int i=0;i<nodes.Length;i++)
            {
                nodes[i].Active=i==position;
                nodes[i].Invalidate();
            }
            if(position>=0) ScrollControlIntoView(nodes[position]);
            Invalidate();
        }
        internal void RestoreView(int position,int scrollTop)
        {
            if(position<0 || position>=nodes.Length) return;
            AutoScrollPosition=new Point(0,scrollTop);
            // A resized window may no longer fit the original reading position.
            if(!ClientRectangle.Contains(nodes[position].Bounds)) ScrollControlIntoView(nodes[position]);
        }
        protected override void OnLayout(LayoutEventArgs e)
        {
            Arrange();
            base.OnLayout(e);
        }
        void Arrange()
        {
            if(nodes==null || nodes.Length==0) return;
            int height=Math.Max(54,Font.Height*2+16);
            int available=Width-(9+nodes.Length*(height+10)>Height ? SystemInformation.VerticalScrollBarWidth : 0);
            int inset=Math.Min(24,Math.Max(14,(available-260)/Math.Max(1,nodes.Max(b=>b.Depth))));
            for(int i=0;i<nodes.Length;i++)
            {
                var node=nodes[i];
                int left=10+node.Depth*inset;
                node.SetBounds(left+AutoScrollPosition.X,9+i*(height+10)+AutoScrollPosition.Y,
                    Math.Max(180,available-left-12),height);
            }
            Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using(var pen=new Pen(Color.FromArgb(148,116,86),2))
                foreach(var node in nodes)
                {
                    if(node.ParentNumber==0) continue;
                    var parent=nodes[node.ParentNumber-1];
                    int x=parent.Left+8,y=node.Top+node.Height/2;
                    e.Graphics.DrawLines(pen,new[]{new Point(x,parent.Bottom),new Point(x,y),new Point(node.Left-2,y)});
                    e.Graphics.DrawLines(pen,new[]{new Point(node.Left-7,y-4),new Point(node.Left-2,y),new Point(node.Left-7,y+4)});
                }
        }
    }
}
