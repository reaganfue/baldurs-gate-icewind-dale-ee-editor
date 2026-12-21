using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal sealed partial class QuestChart
    {
        sealed class Node : Button
        {
            enum Symbol { Check, Hourglass, Lock, Excluded, Caution, Unknown, Recorded, Stale }
            internal readonly List<Node> Children=new List<Node>();
            internal int ParentNumber,BranchWidth;
            internal bool Active,Match,Shared,Dim,SideEntry,Recommended,Current;
            internal string Caption,Title,ValueText,Number,Actual,Key,ParentHint;
            internal QuestStep Step;
            Symbol symbol;
            Color ink;
            string state,tag;
            static readonly Color Gold=Color.FromArgb(255,211,125);
            static readonly Color Jade=Color.FromArgb(113,224,171);
            static readonly Color Ice=Color.FromArgb(112,207,255);
            static readonly Color Rose=Color.FromArgb(255,140,139);
            static readonly Color Silver=Color.FromArgb(189,193,209);
            internal Color LineColor {get {return Recommended ? Gold : ink;}}
            internal bool Dashed {get {return symbol==Symbol.Excluded || symbol==Symbol.Lock || symbol==Symbol.Stale;}}

            internal void Mark(QuestFact fact,string marker,bool current,bool recommended,bool stale,bool en)
            {
                Current=current;
                Recommended=recommended;
                string shape;
                if(stale)
                {
                    symbol=Symbol.Stale;ink=Silver;
                    state=en ? "Stale" : "資料過期";shape=en ? "Clock" : "時鐘";
                }
                else if(fact.Excluded)
                {
                    symbol=Symbol.Excluded;ink=Rose;
                    state=en ? "Excluded" : "互斥路線";shape=en ? "Slash" : "斜線";
                }
                else if(fact.Conflict || fact.Result==QuestResult.Failed || fact.Result==QuestResult.Missed || fact.Blocked)
                {
                    symbol=Symbol.Caution;ink=fact.Blocked ? Color.FromArgb(255,182,105) : Rose;
                    state=fact.Conflict ? (en ? "Conflict" : "證據衝突") :
                        fact.Blocked ? (en ? "Blocked" : "卡關") :
                        fact.Result==QuestResult.Failed ? (en ? "Failed" : "已失敗") : (en ? "Missed" : "已錯過");
                    shape=en ? "Warning" : "驚嘆號";
                }
                else if(fact.Result==QuestResult.Completed)
                {
                    symbol=Symbol.Check;ink=Jade;
                    state=en ? "Completed" : "已完成";shape=en ? "Check" : "打勾";
                }
                else if(fact.Result==QuestResult.Active)
                {
                    symbol=Symbol.Hourglass;ink=Ice;
                    state=en ? "In progress" : "進行中";shape=en ? "Hourglass" : "沙漏";
                }
                else if(fact.Triggered==false)
                {
                    symbol=Symbol.Lock;ink=Silver;
                    state=en ? "Not triggered" : "未觸發";shape=en ? "Lock" : "鎖";
                }
                else if(fact.Triggered==true)
                {
                    symbol=Symbol.Recorded;ink=Ice;
                    state=en ? "Triggered" : "已觸發";shape=en ? "Dot" : "圓點";
                }
                else
                {
                    symbol=Symbol.Unknown;ink=Color.FromArgb(204,183,229);
                    state=en ? "Unconfirmed" : "待核對";shape=en ? "Question mark" : "問號";
                }
                tag=recommended ? (en ? "Next" : "下一步") : current ? (en ? "Saved" : "已存") : "";
                AccessibleName=Number+" "+Caption+" "+Key+" "+marker+" · "+ValueText;
                AccessibleDescription=ParentHint+" · "+shape+" · "+state+(tag=="" ? "" : " · "+tag);
            }

            static Point[] Frame(int x,int y,int w,int h,int cut)
            {
                return new[]{new Point(x+cut,y),new Point(x+w-cut,y),new Point(x+w,y+cut),
                    new Point(x+w,y+h-cut),new Point(x+w-cut,y+h),new Point(x+cut,y+h),
                    new Point(x,y+h-cut),new Point(x,y+cut)};
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g=e.Graphics;
                g.Clear(Night);
                if(Width<50 || Height<32) return;
                g.SmoothingMode=SmoothingMode.AntiAlias;
                bool selected=Focused || Active;
                var frame=Frame(1,1,Width-3,Height-3,9);
                var baseColor=selected ? Color.FromArgb(74,55,67) :
                    Dim ? Color.FromArgb(37,36,49) : Color.FromArgb(49,47,65);
                using(var fill=new LinearGradientBrush(ClientRectangle,baseColor,Color.FromArgb(34,33,48),90f))
                using(var border=new Pen(selected ? Gold : Color.FromArgb(Current || Recommended ? 225 : 110,LineColor),selected ? 2 : 1))
                {
                    g.FillPolygon(fill,frame);
                    g.DrawPolygon(border,frame);
                }
                if(selected)
                    using(var inner=new Pen(Color.FromArgb(125,Gold)))
                        g.DrawPolygon(inner,Frame(5,5,Width-11,Height-11,7));

                int center=Height/2;
                DrawSeal(g,26,center);
                var flags=TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|
                    TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding;
                var titleColor=selected ? Color.FromArgb(255,235,191) : Dim ? Silver : Color.White;
                TextRenderer.DrawText(g,Number+"   "+Title,Font,new Rectangle(53,4,Width-64,center-3),titleColor,flags);
                var area=new Rectangle(53,center-1,Width-64,center-4);
                if(!string.IsNullOrEmpty(tag))
                {
                    int w=TextRenderer.MeasureText(tag,Font,Size.Empty,flags).Width+19;
                    var label=new Rectangle(area.Right-w,area.Top+2,w,area.Height-4);
                    using(var fill=new SolidBrush(LineColor))
                        g.FillPolygon(fill,Frame(label.X,label.Y,label.Width,label.Height,5));
                    TextRenderer.DrawText(g,tag,Font,label,Night,flags|TextFormatFlags.HorizontalCenter);
                    area.Width-=w+4;
                }
                TextRenderer.DrawText(g,state,Font,area,ink,flags);
            }

            void DrawSeal(Graphics g,int x,int y)
            {
                using(var fill=new SolidBrush(Night))
                using(var pen=new Pen(ink,2))
                {
                    g.FillEllipse(fill,x-16,y-16,32,32);
                    pen.Width=1;
                    g.DrawEllipse(pen,x-16,y-16,32,32);
                    g.DrawPolygon(pen,new[]{new Point(x,y-20),new Point(x+20,y),new Point(x,y+20),new Point(x-20,y)});
                    pen.Width=2;
                    pen.StartCap=pen.EndCap=LineCap.Round;
                    switch(symbol)
                    {
                        case Symbol.Check:
                            g.DrawLines(pen,new[]{new Point(x-7,y),new Point(x-2,y+5),new Point(x+7,y-5)});break;
                        case Symbol.Hourglass:
                            g.DrawLine(pen,x-6,y-7,x+6,y-7);
                            g.DrawLine(pen,x-6,y+7,x+6,y+7);
                            g.DrawLine(pen,x-5,y-6,x+5,y+6);
                            g.DrawLine(pen,x+5,y-6,x-5,y+6);break;
                        case Symbol.Lock:
                            g.DrawArc(pen,x-4,y-8,8,11,180,180);
                            g.DrawRectangle(pen,x-6,y-2,12,9);
                            g.DrawLine(pen,x,y+1,x,y+3);break;
                        case Symbol.Excluded:
                            g.DrawEllipse(pen,x-8,y-8,16,16);
                            g.DrawLine(pen,x-6,y+6,x+6,y-6);break;
                        case Symbol.Stale:
                            g.DrawEllipse(pen,x-8,y-8,16,16);
                            g.DrawLine(pen,x,y-5,x,y);g.DrawLine(pen,x,y,x+4,y+2);break;
                        case Symbol.Recorded:
                            g.DrawEllipse(pen,x-4,y-4,8,8);break;
                        case Symbol.Caution:
                            g.DrawLine(pen,x,y-7,x,y+2);g.DrawLine(pen,x,y+6,x,y+7);break;
                        default:
                            g.DrawArc(pen,x-4,y-7,8,8,180,265);
                            g.DrawLine(pen,x,y+1,x,y+2);g.DrawLine(pen,x,y+6,x,y+7);break;
                    }
                }
            }
        }
    }
}
