using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal sealed class NpcRelationDialog : Form
    {
        readonly ComboBox center=BagLayout.Choices("中心人物"),kind=BagLayout.Choices("關係類型"),
            target=BagLayout.Choices("另一方"),record=BagLayout.Choices("關係紀錄"),node=BagLayout.Choices("來源節點");
        readonly Label title=ReferenceUi.Caption(""),hint=ReferenceUi.Caption("");
        readonly TextBox detail=new TextBox {Name="RelationDetail",AccessibleName="關係分析與紀錄對照",
            ReadOnly=true,Multiline=true,Dock=DockStyle.Fill,BackColor=Color.White,ForeColor=ReferenceUi.Ink,
            BorderStyle=BorderStyle.None,ScrollBars=ScrollBars.Vertical};
        readonly Button pivot=ReferenceUi.Button("以對方為中心","RelationPivot"),
            open=ReferenceUi.Button("開啟任務節點","RelationFlow",true);
        readonly Map chart=new Map();
        readonly Dictionary<string,NpcHistory> roster;
        readonly Dictionary<string,StoryRule> rules;
        readonly GlobalVariables local,other;
        readonly NpcRelation[] links;
        readonly QuestFlow[] flows;
        readonly List<QuestFlowDialog.Bookmark> spots=new List<QuestFlowDialog.Bookmark>();
        readonly string slotCaption;
        NpcRelation[] shown=new NpcRelation[0];
        readonly string[] centers;
        string FocusId { get {return centers[center.SelectedIndex];} }
        NpcRelation Link { get {return target.SelectedIndex<0 ? null : shown[target.SelectedIndex];} }
        bool binding,cancelled;
        internal QuestFlowDialog.Bookmark LocationSelected {get;private set;}
        internal string PersonKey {get;private set;}

        internal NpcRelationDialog(Font font,string game,string anchor,NpcHistory[] all,StoryRule[] story,
            GlobalVariables local,GlobalVariables other,string slot,string comparison,Func<bool> current,string selectedKey)
        {
            this.local=local;
            this.other=other;
            slotCaption="目前槽　"+slot+(other==null ? "" : "　　對照　"+comparison);
            roster=all.ToDictionary(p=>p.Script,StringComparer.OrdinalIgnoreCase);
            rules=story.ToDictionary(r=>r.Key,StringComparer.OrdinalIgnoreCase);
            flows=QuestFlow.For(game);
            links=NpcRelation.For(game).Where(l=>(l.Left==NpcRelation.Player || roster.ContainsKey(l.Left)) &&
                roster.ContainsKey(l.Right) && l.Keys.All(rules.ContainsKey)).ToArray();
            centers=links.SelectMany(l=>new[]{l.Left,l.Right}).Concat(new[]{anchor}).Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(id=>id==NpcRelation.Player ? "" : id).ToArray();
            Name="NpcRelationDialog";
            Text="NPC 關係圖　·　戀愛與衝突";
            Font=font;
            ForeColor=ReferenceUi.Ink;
            BackColor=Color.White;
            ClientSize=new Size(1050,652);
            MinimumSize=new Size(875,556);
            StartPosition=FormStartPosition.CenterParent;
            MinimizeBox=false;
            var body=Stack(40,42,0,44);
            body.Padding=new Padding(13);
            title.Name="RelationTitle";
            title.BackColor=ReferenceUi.Plum;
            title.ForeColor=Color.White;
            title.AutoEllipsis=true;
            body.Controls.Add(title,0,0);
            var tools=Columns(58,0,48,110,58,0,127);
            tools.Padding=new Padding(0,5,0,0);
            tools.Controls.Add(ReferenceUi.Caption("中心"),0,0);
            tools.Controls.Add(center,1,0);
            tools.Controls.Add(ReferenceUi.Caption("類型"),2,0);
            tools.Controls.Add(kind,3,0);
            tools.Controls.Add(ReferenceUi.Caption("對象"),4,0);
            tools.Controls.Add(target,5,0);
            tools.Controls.Add(pivot,6,0);
            body.Controls.Add(tools,0,1);
            var columns=Columns(0,0);
            columns.Controls.Add(chart,0,0);
            var side=Stack(27,35,0,28,36,67);
            side.Padding=new Padding(14,0,0,0);
            side.Controls.Add(ReferenceUi.Caption("關係紀錄　·　切換查看各項條件"),0,0);
            side.Controls.Add(record,0,1);
            side.Controls.Add(detail,0,2);
            side.Controls.Add(ReferenceUi.Caption("來源節點　·　可查閱所有分支"),0,3);
            side.Controls.Add(node,0,4);
            hint.Name="RelationHint";
            hint.ForeColor=ReferenceUi.Muted;
            side.Controls.Add(hint,0,5);
            columns.Controls.Add(side,1,0);
            body.Controls.Add(columns,0,2);
            var bottom=Columns(0,151,117);
            bottom.Padding=new Padding(0,6,0,0);
            var note=ReferenceUi.Caption("只供查閱。連線表示劇情關聯，不代表事件已發生。");
            note.ForeColor=ReferenceUi.Muted;
            bottom.Controls.Add(note,0,0);
            bottom.Controls.Add(open,1,0);
            var close=ReferenceUi.Button("回到履歷","RelationClose");
            close.DialogResult=DialogResult.Cancel;
            CancelButton=close;
            bottom.Controls.Add(close,2,0);
            body.Controls.Add(bottom,0,3);
            Controls.Add(body);
            center.Name="RelationCenter";
            kind.Name="RelationKind";
            target.Name="RelationTarget";
            node.Name="RelationNode";
            record.Name="RelationRecord";
            foreach(var box in new[]{center,kind,target,record,node}) box.DropDownWidth=560;
            foreach(var id in centers) center.Items.Add(LabelFor(id)+(id==NpcRelation.Player ? "" : "　"+id));
            kind.Items.AddRange(new[]{"全部",NpcRelation.Romance,NpcRelation.Conflict,NpcRelation.Bond});
            kind.SelectedIndex=0;
            center.SelectedIndexChanged+=delegate { Rebuild(null); };
            kind.SelectedIndexChanged+=delegate { Rebuild(Link==null ? null : Link.Other(FocusId)); };
            target.SelectedIndexChanged+=delegate { if(!binding) SelectPair(); };
            record.SelectedIndexChanged+=delegate { if(!binding) Describe(); };
            node.SelectedIndexChanged+=delegate { if(!binding) SelectNode(); };
            chart.Choose=i=>target.SelectedIndex=i;
            pivot.Click+=delegate {
                if(Link==null) return;
                var pair=Link;
                int field=record.SelectedIndex, source=node.SelectedIndex;
                center.SelectedIndex=Array.IndexOf(centers,pair.Other(FocusId));
                // Both directions share the same ordered keys and bookmarks for this pair.
                target.SelectedIndex=Array.IndexOf(shown,pair);
                record.SelectedIndex=field;
                node.SelectedIndex=source;
            };
            close.Click+=delegate {cancelled=true;};
            FormClosing+=delegate {if(DialogResult!=DialogResult.OK) cancelled=true;};
            open.Click+=delegate {
                if(cancelled || !Visible || !current()) { DialogResult=DialogResult.Cancel; return; }
                if(node.SelectedIndex<=0 || Link==null) return;
                LocationSelected=spots[node.SelectedIndex-1];
                PersonKey=StoryCatalog.Death+(FocusId==NpcRelation.Player ? Link.Other(FocusId) : FocusId);
                DialogResult=DialogResult.OK;
            };
            center.SelectedIndex=Array.FindIndex(centers,id=>String.Equals(id,anchor,StringComparison.OrdinalIgnoreCase));
            var matches=shown.Where(l=>l.Keys.Contains(selectedKey)).ToArray();
            if(matches.Length==1)
            {
                target.SelectedIndex=Array.IndexOf(shown,matches[0]);
                record.SelectedIndex=Array.IndexOf(matches[0].Keys,selectedKey);
            }
        }

        static TableLayoutPanel Stack(params int[] heights)
        {
            var table=ReferenceUi.Table();
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            foreach(int h in heights) table.RowStyles.Add(h==0 ? new RowStyle(SizeType.Percent,100) : new RowStyle(SizeType.Absolute,h));
            return table;
        }
        static TableLayoutPanel Columns(params int[] widths)
        {
            var table=ReferenceUi.Table(widths.Length);
            foreach(int w in widths) table.ColumnStyles.Add(w==0 ? new ColumnStyle(SizeType.Percent,50) : new ColumnStyle(SizeType.Absolute,w));
            return table;
        }
        string LabelFor(string id) {return id==NpcRelation.Player ? "主角" : roster[id].Name;}

        void Rebuild(string prefer)
        {
            string id=FocusId;
            shown=links.Where(l=>l.Other(id)!=null && (kind.SelectedIndex==0 || kind.Text==l.Kind)).ToArray();
            title.Text="   "+LabelFor(id)+"　·　"+shown.Length+" 段關係　　　"+slotCaption;
            binding=true;
            target.Items.Clear();
            foreach(var l in shown) target.Items.Add(l.Kind+"　"+LabelFor(l.Other(id)));
            target.Enabled=pivot.Enabled=shown.Length!=0;
            if(shown.Length!=0) target.SelectedIndex=Math.Max(0,Array.FindIndex(shown,l=>l.Other(id)==prefer));
            binding=false;
            SelectPair();
        }
        string Signal(string key)
        {
            var row=local.Find(key);
            if(row==null) return "未記錄";
            if(row.ReadOnlyReason!=null) return "無法判讀";
            if(row.Value==null) return row.Changed ? "待刪除" : "未記錄";
            return row.Value+(rules[key].Label(row.Value)==null ? " 未對照" : "");
        }
        void SelectPair()
        {
            var pair=Link;
            binding=true;
            record.Items.Clear();
            if(pair!=null)
                foreach(string key in pair.Keys) record.Items.Add(key+"　"+rules[key].Title);
            record.Enabled=pair!=null;
            if(pair!=null)
            {
                int baseIndex=CoastIndex(pair);
                record.SelectedIndex=baseIndex>=0 && local.Find(pair.Keys[0])==null &&
                    local.Find(pair.Keys[baseIndex])!=null ? baseIndex : 0;
            }
            binding=false;
            Describe();
        }

        static int CoastIndex(NpcRelation pair)
        {
            return pair.Keys[0].StartsWith("BD_") ? Array.IndexOf(pair.Keys,pair.Right+"_ROMANCE") : -1;
        }
        string Summary(NpcRelation pair)
        {
            int earlier=CoastIndex(pair);
            string primary=Signal(pair.Keys[0]);
            if(earlier>=0) return "本篇 "+Signal(pair.Keys[earlier])+"　龍矛 "+primary;
            if(pair.Kind==NpcRelation.Romance && pair.Keys[0].StartsWith("BD_")) return "龍矛 "+primary;
            return primary;
        }

        string Review(NpcRelation pair)
        {
            // Use only explicit, readable flags in the draft. Never infer exclusivity or a winner.
            if(pair.Left==NpcRelation.Player)
            {
                var marked=links.Where(l=>l.Left==NpcRelation.Player).Where(l=>{
                    var row=local.Find(l.Keys[0]);
                    return row!=null && row.ReadOnlyReason==null && row.Value==2;
                }).ToArray();
                if(marked.Length>1 && marked.Contains(pair))
                    return (pair.Keys[0].StartsWith("BD_") ? "龍矛繼續關係" : "二代確認關係")+
                        "　·　草稿同時標記 "+String.Join("、",marked.Select(l=>LabelFor(l.Right)))+
                        "。仍須核對最後選擇。\r\n\r\n";
            }
            if(pair.Kind==NpcRelation.Conflict)
                foreach(string key in pair.Keys)
                {
                    var row=local.Find(key);
                    if(row==null || row.ReadOnlyReason!=null) continue;
                    string warning=StoryCatalog.Overlap(key,row.Value,local);
                    if(warning!=null) return "草稿需核對　·　"+warning+"。\r\n\r\n";
                }
            return "";
        }

        void Describe()
        {
            var pair=Link;
            int pos=record.SelectedIndex;
            string id=FocusId;
            chart.ShowLinks(LabelFor(id),shown.Select(l=>LabelFor(l.Other(id))).ToArray(),
                shown.Select(l=>l.Kind).ToArray(),shown.Select(Summary).ToArray(),
                target.SelectedIndex);
            binding=true;
            spots.Clear();
            node.Items.Clear();
            if(pair!=null && pos>=0)
            {
                string key=pair.Keys[pos];
                var rule=rules[key];
                detail.Text=Review(pair)+pair.Note+"\r\n\r\n"+rule.Title+"\r\n"+key+"\r\n"+StoryValues.Compare(rule,local,other)+
                    "\r\n\r\n"+rule.Description;
                if(pair.Kind==NpcRelation.Conflict)
                {
                    if(pair.Left=="ANOMEN" && (pair.Right=="COR" || pair.Right=="SAERK"))
                    {
                        var shared=rules["ANOMENFINALFIGHT"];
                        detail.AppendText("\r\n\r\n共用交戰紀錄　·　寇爾與塞爾克兩條線都會用到，不能據此判定對手。\r\n"+
                            shared.Key+"\r\n"+StoryValues.Compare(shared,local,other));
                    }
                    detail.AppendText("\r\n\r\n死亡紀錄另查　·　計數不指認擊殺者或目前生死");
                    foreach(var actor in new[]{pair.Left,pair.Right})
                    {
                        var person=roster[actor].Person;
                        detail.AppendText("\r\n"+LabelFor(actor)+"　"+person.Key+"\r\n"+StoryValues.Compare(person,local,other));
                    }
                }
                if(pair.Keys.Length>1)
                    detail.AppendText("\r\n\r\n同一關係的其他紀錄（草稿）\r\n"+String.Join("\r\n",pair.Keys.Where(k=>k!=key)
                        .Select(k=>rules[k].Title+"　"+StoryValues.Describe(rules[k],local.Find(k)))));
                detail.SelectionStart=0;
                detail.ScrollToCaret();
                foreach(var flow in flows)
                    for(int i=0;i<flow.Steps.Length;i++)
                        if(flow.Steps[i].Key==key)
                            spots.Add(new QuestFlowDialog.Bookmark {Flow=flow,Position=i,Search=""});
                node.Items.Add(spots.Count==0 ? "尚未整理來源節點" : "請選擇要查看的來源節點");
                foreach(var spot in spots)
                {
                    var s=spot.Flow.Steps[spot.Position];
                    string book=spot.Flow.Book==QuestBook.Expansion ? "資料片" : spot.Flow.Book==QuestBook.Main ? "本篇" : "跨篇";
                    node.Items.Add(book+"　"+s.Source+"　"+(s.Value.HasValue ? s.Value+"　" : "")+s.Title);
                }
                node.SelectedIndex=0;
            }
            else detail.Text=links.Any(l=>l.Other(id)!=null) ? "這位人物沒有符合篩選的關係。可切回「全部」。" :
                "這個代號尚未整理有明確來源的關係。可切換中心人物，或回到履歷查看其他事件。";
            binding=false;
            node.Enabled=spots.Count>0;
            SelectNode();
        }

        void SelectNode()
        {
            open.Enabled=node.SelectedIndex>0;
            if(open.Enabled)
            {
                var spot=spots[node.SelectedIndex-1];
                var step=spot.Flow.Steps[spot.Position];
                hint.Text=spot.Flow.Title+"\r\n"+step.Title+"　·　"+step.Source;
            }
            else if(spots.Count>0)
            {
                var row=local.Find(spots[0].Key);
                int count=row==null || row.ReadOnlyReason!=null || !row.Value.HasValue ? 0 :
                    spots.Count(b=>b.Flow.Steps[b.Position].Value==row.Value);
                hint.Text="共 "+spots.Count+" 個來源節點　·　"+
                    (count==0 ? "沒有可直接對照的草稿值" : "草稿值相符 "+count+" 處")+
                    "\r\n請依來源選擇，不會依數值代選。";
            }
            else hint.Text="";
        }

        // The combo boxes provide the same selection and navigation without a mouse.
        sealed class Map : Control
        {
            string name="";
            string[] labels=new string[0],kinds,signals;
            int selected;
            internal Action<int> Choose;
            internal Map()
            {
                Name="RelationMap";
                AccessibleName="關係圖，可按上下鍵或用對象清單切換";
                DoubleBuffered=true;
                ResizeRedraw=true;
                Dock=DockStyle.Fill;
                BackColor=ReferenceUi.Paper;
                Margin=Padding.Empty;
                TabStop=true;
            }
            internal void ShowLinks(string root,string[] titles,string[] types,string[] states,int active)
            {
                name=root;
                labels=titles;
                kinds=types;
                signals=states;
                selected=active;
                TabStop=active>=0;
                AccessibleDescription=String.Join("，",labels.Select((label,i)=>kinds[i]+" "+label+" "+signals[i]));
                Invalidate();
            }
            Rectangle Card(int i)
            {
                int row=Math.Min(82,Math.Max(1,(Height-38)/Math.Max(1,labels.Length)));
                int x=Width*37/100;
                return new Rectangle(x,30+(Height-34-row*labels.Length)/2+row*i,Math.Max(1,Width-x-10),Math.Max(1,row-5));
            }
            int Hit(Point p)
            {
                for(int i=0;i<labels.Length;i++) if(Card(i).Contains(p)) return i;
                return -1;
            }
            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);
                Cursor=Hit(e.Location)<0 ? Cursors.Default : Cursors.Hand;
            }
            protected override void OnMouseClick(MouseEventArgs e)
            {
                base.OnMouseClick(e);
                int i=Hit(e.Location);
                if(i>=0 && e.Button==MouseButtons.Left) Choose(i);
            }
            protected override bool IsInputKey(Keys key)
            {
                return key==Keys.Down || key==Keys.Up || base.IsInputKey(key);
            }
            protected override void OnKeyDown(KeyEventArgs e)
            {
                base.OnKeyDown(e);
                if(selected<0 || (e.KeyData!=Keys.Down && e.KeyData!=Keys.Up)) return;
                Choose(Math.Max(0,Math.Min(labels.Length-1,selected+(e.KeyData==Keys.Down ? 1 : -1))));
                e.Handled=true;
            }
            protected override void OnGotFocus(EventArgs e) {base.OnGotFocus(e); Invalidate();}
            protected override void OnLostFocus(EventArgs e) {base.OnLostFocus(e); Invalidate();}
            void Caption(Graphics g,string text,Rectangle area,Color color)
            {
                TextRenderer.DrawText(g,text,Font,area,color,TextFormatFlags.HorizontalCenter|
                    TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix);
            }
            protected override void OnPaint(PaintEventArgs e)
            {
                var g=e.Graphics;
                if(labels.Length==0)
                {
                    Caption(g,"沒有符合條件的連線",ClientRectangle,ReferenceUi.Muted);
                    return;
                }
                Caption(g,"點選或按 ↑ ↓ 切換　·　圖中列出主要紀錄的草稿值",new Rectangle(0,0,Width,28),ReferenceUi.Muted);
                int y=(Height+26)/2;
                var root=new Rectangle(9,y-28,Math.Max(1,Width*29/100-9),56);
                for(int pass=0;pass<2;pass++)
                for(int i=0;i<labels.Length;i++)
                {
                    bool on=i==selected;
                    if(on!=(pass==1)) continue;
                    Rectangle r=Card(i);
                    Color tone=kinds[i]==NpcRelation.Conflict ? Color.FromArgb(151,62,39) :
                        kinds[i]==NpcRelation.Romance ? Color.FromArgb(127,50,98) : Color.FromArgb(20,100,99);
                    int mid=r.Top+r.Height/2,rail=(root.Right+r.Left)/2;
                    using(var pen=new Pen(on ? tone : Color.FromArgb(191,180,173),on ? 3 : 1))
                        g.DrawLines(pen,new[]{new Point(root.Right,y),new Point(rail,y),new Point(rail,mid),new Point(r.Left,mid)});
                    using(var fill=new SolidBrush(on ? tone : Color.White)) g.FillRectangle(fill,r);
                    using(var accent=new SolidBrush(tone)) g.FillRectangle(accent,r.Left,r.Top,5,r.Height);
                    string label=kinds[i]+"　"+labels[i];
                    Color ink=on ? Color.White : tone;
                    var area=Rectangle.Inflate(r,-6,0);
                    if(signals[i].StartsWith("本篇"))
                    {
                        area.Height/=2;
                        Caption(g,label,area,ink);
                        area.Y+=area.Height;
                        Caption(g,signals[i],area,ink);
                    }
                    else Caption(g,label+"　·　"+signals[i],area,ink);
                    if(on && Focused) ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(r,-2,-2),Color.White,tone);
                }
                using(var b=new SolidBrush(ReferenceUi.Plum)) g.FillRectangle(b,root);
                Caption(g,name,root,Color.White);
            }
        }
    }
}
