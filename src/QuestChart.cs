using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace ThreeRealms
{
    // Real buttons keep the route accessible by keyboard as well as by mouse.
    internal sealed partial class QuestChart : Panel
    {
        static readonly Color Night=Color.FromArgb(26,25,38);
        readonly ToolTip tips=new ToolTip();
        Node[] nodes=new Node[0];
        internal event Action<int> Pick;
        internal QuestChart()
        {
            Name="FlowChart";
            AccessibleName="任務分支，按節點檢視";
            Dock=DockStyle.Fill;
            AutoScroll=true;
            DoubleBuffered=true;
            BackColor=Night;
            Margin=Padding.Empty;
            Disposed+=delegate {tips.Dispose();};
        }
        internal void SetRoute(QuestFlow flow,GlobalVariables variables)
        {
            SuspendLayout();
            try
            {
                tips.RemoveAll();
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
                        Match=match,ParentNumber=parent,
                        Key=step.Key+(step.Value.HasValue ? " = "+step.Value : ""),TabIndex=i,
                        Shared=match && flow.Shared(step),
                        Cursor=Cursors.Hand,FlatStyle=FlatStyle.Flat};
                    node.Click+=delegate {if(Pick!=null) Pick(position);};
                    nodes[i]=node;
                    if(parent!=0) nodes[parent-1].Children.Add(node);
                    Controls.Add(node);
                }
                // A narrow subtree needs room for a visible stem at every nested fork.
                for(int i=nodes.Length-1;i>=0;i--)
                {
                    var children=nodes[i].Children;
                    nodes[i].BranchWidth=children.Count==0 ? 190 :
                        children.Max(child=>child.BranchWidth)+(children.Count>1 ? 20 : 0);
                }
            }
            finally { ResumeLayout(); }
            PerformLayout();
        }
        internal void Translate(UiLanguage ui)
        {
            AccessibleName=ui.English ? "Quest tree. Select a step for details." : "任務樹，選取節點檢視詳情";
            foreach(var node in nodes)
            {
                var step=node.Step;
                node.Caption=ui.Text(step.Kind)+"　"+ui.Text(step.Title);
                node.Title=ui.Text(step.Title);
                node.ValueText=(ui.English ? "Draft " : "草稿 ")+ui.Text(node.Actual)+
                    (step.Value.HasValue ? (ui.English ? " · Ref " : "　參照 ")+step.Value : "")+
                    (node.Match ? (ui.English ? (node.Shared ? " · Shared" : " · Match") :
                    node.Shared ? "　共用值" : "　數值相符") : "");
                node.ParentHint=node.ParentNumber==0 ? (ui.English ? "Start" : "起始項") :
                    (ui.English ? "From step " : "來自節點 ")+node.ParentNumber;
                node.Invalidate();
            }
        }
        internal void Mark(int position,QuestFact fact,string marker,bool included,bool current,
            bool recommended,bool stale,bool english)
        {
            var n=nodes[position];
            n.Dim=!included;
            n.Mark(fact,marker,current,recommended,stale,english);
            tips.SetToolTip(n,n.Number+"   "+n.Caption+"\r\n"+marker+"\r\n"+n.Key+"   "+n.ValueText);
            n.Invalidate();
            if(position==nodes.Length-1) Invalidate();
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
            // Reserve the scroll gutter before deciding whether siblings fit side by side.
            // Otherwise showing the scrollbar can change the tree height during layout.
            int width=Math.Max(1,Width-SystemInformation.VerticalScrollBarWidth-24);
            int y=Height<230 ? 7 : 12;
            foreach(var root in nodes.Where(n=>n.ParentNumber==0))
                y=ArrangeBranch(root,12,y,width)+13;
            Invalidate();
        }
        int ArrangeBranch(Node node,int x,int y,int width)
        {
            bool compact=Height<230;
            int height=compact ? Math.Max(50,Font.Height*2+12) : Math.Max(58,Font.Height*2+22);
            node.SetBounds(x+AutoScrollPosition.X,y+AutoScrollPosition.Y,width,height);
            int bottom=y+height;
            int count=node.Children.Count;
            if(count==0) return bottom;
            int column=(width+12)/count-12;
            bool split=count==1 || (column>=Math.Max(201,Font.Height*11) &&
                node.Children.All(child=>child.BranchWidth<=column));
            int indent=20;
            for(int i=0;i<count;i++)
            {
                var child=node.Children[i];
                child.SideEntry=!split;
                if(split)
                    bottom=Math.Max(bottom,ArrangeBranch(child,x+i*(column+12),y+height+(compact && count==1 ? 12 : 22),column));
                else
                    bottom=ArrangeBranch(child,x+indent,bottom+(compact ? 12 : 14),width-indent);
            }
            return bottom;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g=e.Graphics;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            foreach(var node in nodes)
            {
                if(node.ParentNumber==0) continue;
                var parent=nodes[node.ParentNumber-1];
                var color=node.LineColor;
                using(var pen=new Pen(color,node.Recommended || node.Current ? 2.5f : 1.6f))
                using(var tip=new SolidBrush(color))
                {
                    if(node.Dashed) pen.DashStyle=DashStyle.Dash;
                    if(node.SideEntry)
                    {
                        int x=parent.Left+6,y=node.Top+node.Height/2;
                        using(var spine=new Pen(Color.FromArgb(134,117,100),1.5f))
                            g.DrawLine(spine,x,parent.Bottom,x,y);
                        g.DrawLine(pen,x,y,node.Left-3,y);
                        g.FillPolygon(tip,new[]{new Point(node.Left-7,y-4),new Point(node.Left,y),new Point(node.Left-7,y+4)});
                    }
                    else
                    {
                        int source=parent.Left+parent.Width/2,x=node.Left+node.Width/2,y=parent.Bottom+9;
                        if(parent.Children.Count>1)
                        {
                            using(var stem=new Pen(ReferenceUi.Gold,1.6f)) g.DrawLine(stem,source,parent.Bottom,source,y);
                            g.DrawLines(pen,new[]{new Point(source,y),new Point(x,y),new Point(x,node.Top-4)});
                        }
                        else g.DrawLine(pen,x,parent.Bottom,x,node.Top-4);
                        g.FillPolygon(tip,new[]{new Point(x-4,node.Top-7),new Point(x,node.Top),new Point(x+4,node.Top-7)});
                    }
                }
            }
        }
    }
}
