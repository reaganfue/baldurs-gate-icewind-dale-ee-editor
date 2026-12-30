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
            open=ReferenceUi.Button("開啟任務節點","RelationFlow",true),
            bio=ReferenceUi.Button("對方履歷…","RelationBiography");
        readonly Map chart=new Map();
        readonly Dictionary<string,NpcHistory> roster;
        readonly Dictionary<string,StoryRule> rules;
        readonly GlobalVariables local,other;
        readonly NpcRelation[] links;
        readonly QuestFlow[] flows;
        readonly List<QuestFlowDialog.Bookmark> spots=new List<QuestFlowDialog.Bookmark>();
        readonly string slot,comparison;
        readonly UiLanguage ui;
        readonly bool iwd;
        readonly string[] kinds;
        NpcRelation[] shown=new NpcRelation[0];
        readonly string[] centers;
        string FocusId { get {return centers[center.SelectedIndex];} }
        NpcRelation Link { get {return target.SelectedIndex<0 ? null : shown[target.SelectedIndex];} }
        bool binding,cancelled;
        internal QuestFlowDialog.Bookmark LocationSelected {get;private set;}
        internal string PersonKey {get;private set;}
        internal string RelatedKey {get;private set;}
        internal string PreviousPerson {get;private set;}
        internal QuestFlowDialog.Bookmark RelatedSource {get;private set;}

        internal NpcRelationDialog(Font font,string game,string anchor,NpcHistory[] all,StoryRule[] story,
            GlobalVariables local,GlobalVariables other,string slot,string comparison,Func<bool> current,string selectedKey,
            UiLanguage language=null,string previousPerson=null,QuestFlowDialog.Bookmark relatedSource=null)
        {
            this.local=local;
            this.other=other;
            this.slot=slot;
            this.comparison=comparison;
            iwd=game=="IWDEE";
            ui=language ?? new UiLanguage();
            roster=all.ToDictionary(p=>p.Script,StringComparer.OrdinalIgnoreCase);
            rules=story.ToDictionary(r=>r.Key,StringComparer.OrdinalIgnoreCase);
            flows=QuestFlow.For(game);
            links=NpcRelation.For(game).Where(l=>(l.Left==NpcRelation.Player || roster.ContainsKey(l.Left)) &&
                roster.ContainsKey(l.Right) && l.Keys.All(rules.ContainsKey)).ToArray();
            kinds=iwd ? new[]{"全部"}.Concat(links.Select(l=>l.Kind).Distinct()).ToArray() :
                new[]{"全部",NpcRelation.Romance,NpcRelation.Conflict,NpcRelation.Bond};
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
            body.Controls.Add(ui.Header(title),0,0);
            var tools=iwd ? Columns(60,0,52,110,70,0,127) : Columns(58,0,48,110,58,0,127);
            tools.Padding=new Padding(0,5,0,0);
            tools.Controls.Add(Caption("中心","Focus"),0,0);
            tools.Controls.Add(center,1,0);
            tools.Controls.Add(Caption("類型","Type"),2,0);
            tools.Controls.Add(kind,3,0);
            tools.Controls.Add(Caption("對象","Other"),4,0);
            tools.Controls.Add(target,5,0);
            tools.Controls.Add(pivot,6,0);
            body.Controls.Add(tools,0,1);
            var columns=Columns(0,0);
            columns.Controls.Add(chart,0,0);
            var side=Stack(27,35,0,28,36,iwd ? 100 : 67);
            side.Padding=new Padding(14,0,0,0);
            side.Controls.Add(Caption("關係紀錄　·　切換查看各項條件","Related records"),0,0);
            side.Controls.Add(record,0,1);
            side.Controls.Add(detail,0,2);
            side.Controls.Add(Caption(iwd ? "相關任務節點　·　關係出處見上方" : "來源節點　·　可查閱所有分支",
                iwd ? "Related quest nodes · relationship sources above" : "Source nodes · browse all branches"),0,3);
            side.Controls.Add(node,0,4);
            hint.Name="RelationHint";
            hint.ForeColor=ReferenceUi.Muted;
            side.Controls.Add(hint,0,5);
            columns.Controls.Add(side,1,0);
            body.Controls.Add(columns,0,2);
            var bottom=iwd ? Columns(0,142,151,117) : Columns(0,151,117);
            bottom.Padding=new Padding(0,6,0,0);
            var note=Caption("只供查閱。連線表示劇情關聯，不代表事件已發生。","Read only. Check the records to see whether events occurred.");
            note.ForeColor=ReferenceUi.Muted;
            bottom.Controls.Add(note,0,0);
            if(iwd) bottom.Controls.Add(bio,1,0);
            bottom.Controls.Add(open,iwd ? 2 : 1,0);
            var close=ReferenceUi.Button("回到履歷","RelationClose");
            close.DialogResult=DialogResult.Cancel;
            CancelButton=close;
            bottom.Controls.Add(close,iwd ? 3 : 2,0);
            body.Controls.Add(bottom,0,3);
            Controls.Add(body);
            center.Name="RelationCenter";
            kind.Name="RelationKind";
            target.Name="RelationTarget";
            node.Name="RelationNode";
            record.Name="RelationRecord";
            foreach(var box in new[]{center,kind,target,record,node}) box.DropDownWidth=560;
            center.SelectedIndexChanged+=delegate { if(!binding) Rebuild(null); };
            kind.SelectedIndexChanged+=delegate { if(!binding) Rebuild(Link==null ? null : Link.Other(FocusId)); };
            target.SelectedIndexChanged+=delegate { if(!binding) SelectPair(); };
            record.SelectedIndexChanged+=delegate { if(!binding) Describe(); };
            node.SelectedIndexChanged+=delegate { if(!binding) SelectNode(); };
            chart.Choose=i=>target.SelectedIndex=i;
            pivot.Click+=delegate {
                if(Link==null) return;
                var pair=Link;
                int field=record.SelectedIndex, source=node.SelectedIndex;
                string previous=FocusId;
                binding=true;
                center.SelectedIndex=Array.IndexOf(centers,pair.Other(previous));
                binding=false;
                Rebuild(previous,field,source);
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
            bio.Click+=delegate {
                if(cancelled || !Visible || !current() || !bio.Enabled || Link==null) return;
                PersonKey=StoryCatalog.Death+Link.Other(FocusId);
                RelatedKey=Link.Keys[record.SelectedIndex];
                PreviousPerson=FocusId;
                RelatedSource=node.SelectedIndex>0 ? spots[node.SelectedIndex-1] : null;
                DialogResult=DialogResult.OK;
            };
            int initial=Array.FindIndex(centers,id=>String.Equals(id,anchor,StringComparison.OrdinalIgnoreCase));
            ui.Observe(this,delegate {
                Text=L(iwd ? "NPC 關係圖" : "NPC 關係圖　·　戀愛與衝突","NPC relationships");
                pivot.Text=L("以對方為中心","Swap focus");
                pivot.AccessibleName=L("以對方為中心","Focus on the other person");
                bio.Text=L("對方履歷…","Other profile");
                bio.AccessibleName=L("對方履歷…","Open the other person's profile");
                open.Text=L("開啟任務節點","Open quest node");
                open.AccessibleName=open.Text;
                close.Text=L("回到履歷","Back to bio");
                close.AccessibleName=L("回到履歷","Back to profile");
                center.AccessibleName=L("中心人物","Focus person");
                kind.AccessibleName=L("關係類型","Relationship type");
                target.AccessibleName=L("另一方","Other person");
                record.AccessibleName=L("關係紀錄","Related record");
                node.AccessibleName=L("相關任務節點","Related quest node");
                detail.AccessibleName=L("關係分析與紀錄對照","Relationship and record comparison");
                chart.AccessibleName=L("關係圖，可按上下鍵或用對象清單切換","Relationship map. Use Up or Down to change person.");
                int focus=center.SelectedIndex<0 ? initial : center.SelectedIndex;
                int filter=Math.Max(0,kind.SelectedIndex),field=record.SelectedIndex,source=node.SelectedIndex;
                string prefer=Link==null ? null : Link.Other(centers[focus]);
                binding=true;
                center.Items.Clear();
                kind.Items.Clear();
                foreach(var id in centers) center.Items.Add(LabelFor(id)+(id==NpcRelation.Player ? "" : "　"+id));
                kind.Items.AddRange(kinds.Select(KindLabel).ToArray());
                center.SelectedIndex=focus;
                kind.SelectedIndex=filter;
                binding=false;
                Rebuild(prefer,field,source);
            });
            var matches=shown.Where(l=>l.Keys.Contains(selectedKey)).ToArray();
            var selected=matches.FirstOrDefault(l=>l.Other(anchor)==previousPerson) ??
                (iwd || matches.Length==1 ? matches.FirstOrDefault() : null);
            if(selected!=null)
            {
                target.SelectedIndex=Array.IndexOf(shown,selected);
                record.SelectedIndex=Array.IndexOf(selected.Keys,selectedKey);
                if(relatedSource!=null)
                    node.SelectedIndex=spots.FindIndex(s=>s.Flow==relatedSource.Flow && s.Position==relatedSource.Position)+1;
            }
        }

        string L(string zh,string en) {return ui.English ? en : zh;}

        Label Caption(string zh,string en)
        {
            var label=ReferenceUi.Caption(zh);
            ui.Observe(label,()=>label.Text=L(zh,en));
            return label;
        }

        string KindLabel(string value)
        {
            switch(value)
            {
                case IwdRelations.Family: return L(value,"Family");
                case IwdRelations.Lead: return L(value,"Clue");
                case IwdRelations.Aid: return L(value,"Aid");
                case IwdRelations.Allegiance: return L(value,"Allegiance");
                case NpcRelation.Bond: return L(value,"Companions");
                case NpcRelation.Romance: return L(value,"Romance");
                case NpcRelation.Conflict: return L(value,"Conflict");
                default: return ui.Text(value);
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
        string LabelFor(string id) {return id==NpcRelation.Player ? L("主角","Player") : ui.Text(roster[id].Name);}

        void Rebuild(string prefer,int field=-1,int source=0)
        {
            string id=FocusId;
            shown=links.Where(l=>l.Other(id)!=null && (kind.SelectedIndex==0 || kinds[kind.SelectedIndex]==l.Kind)).ToArray();
            title.Text="   "+LabelFor(id)+"　·　"+shown.Length+L(" 段關係　　　目前槽　"," relationships     Current slot: ")+slot+
                (other==null ? "" : L("　　對照　","    Compare: ")+comparison);
            binding=true;
            target.Items.Clear();
            foreach(var l in shown)
            {
                string otherId=l.Other(id);
                target.Items.Add(KindLabel(l.Kind)+"　"+LabelFor(otherId)+(iwd ? "　"+otherId : ""));
            }
            target.Enabled=pivot.Enabled=bio.Enabled=shown.Length!=0;
            if(shown.Length!=0) target.SelectedIndex=Math.Max(0,Array.FindIndex(shown,l=>l.Other(id)==prefer));
            binding=false;
            SelectPair(field,source);
        }
        string Signal(string key)
        {
            var row=local.Find(key);
            if(row==null) return ui.Text("未記錄");
            if(row.ReadOnlyReason!=null) return ui.Text("無法判讀");
            if(row.Value==null) return ui.Text(row.Changed ? "待刪除" : "未記錄");
            return row.Value+(rules[key].Label(row.Value)==null ? " "+ui.Text("未對照") : "");
        }
        void SelectPair(int field=-1,int source=0)
        {
            var pair=Link;
            binding=true;
            record.Items.Clear();
            if(pair!=null)
                foreach(string key in pair.Keys) record.Items.Add(key+"　"+ui.Text(rules[key].Title));
            record.Enabled=pair!=null;
            if(pair!=null)
            {
                int baseIndex=CoastIndex(pair);
                record.SelectedIndex=field>=0 && field<record.Items.Count ? field : baseIndex>=0 && local.Find(pair.Keys[0])==null &&
                    local.Find(pair.Keys[baseIndex])!=null ? baseIndex : 0;
            }
            binding=false;
            Describe(source);
        }

        static int CoastIndex(NpcRelation pair)
        {
            return pair.Keys[0].StartsWith("BD_") ? Array.IndexOf(pair.Keys,pair.Right+"_ROMANCE") : -1;
        }
        string Summary(NpcRelation pair)
        {
            int earlier=CoastIndex(pair);
            string primary=Signal(pair.Keys[0]);
            if(earlier>=0) return L("本篇 ","BG1 ")+Signal(pair.Keys[earlier])+L("　龍矛 ","   SoD ")+primary;
            if(pair.Kind==NpcRelation.Romance && pair.Keys[0].StartsWith("BD_")) return L("龍矛 ","SoD ")+primary;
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
                    return (pair.Keys[0].StartsWith("BD_") ? L("龍矛繼續關係","SoD romance continued") : L("二代確認關係","BG2 commitment"))+
                        L("　·　草稿同時標記 "," · Multiple draft flags for ")+String.Join(L("、",", "),marked.Select(l=>LabelFor(l.Right)))+
                        L("。仍須核對最後選擇。",". Check the final choice.")+"\r\n\r\n";
            }
            if(pair.Kind==NpcRelation.Conflict)
                foreach(string key in pair.Keys)
                {
                    var row=local.Find(key);
                    if(row==null || row.ReadOnlyReason!=null) continue;
                    string warning=StoryCatalog.Overlap(key,row.Value,local);
                    if(warning!=null) return L("草稿需核對　·　","Review draft · ")+ui.Text(warning)+L("。",".")+"\r\n\r\n";
                }
            return "";
        }

        void Describe(int source=0)
        {
            var pair=Link;
            int pos=record.SelectedIndex;
            string id=FocusId;
            chart.ShowLinks(LabelFor(id),shown.Select(l=>LabelFor(l.Other(id))).ToArray(),
                shown.Select(l=>l.Kind).ToArray(),shown.Select(l=>KindLabel(l.Kind)).ToArray(),
                shown.Select(Summary).ToArray(),target.SelectedIndex,ui.English);
            binding=true;
            spots.Clear();
            node.Items.Clear();
            if(pair!=null && pos>=0)
            {
                string key=pair.Keys[pos];
                var rule=rules[key];
                string note=ui.English && pair.EnglishNote!=null ? pair.EnglishNote : ui.Text(pair.Note);
                detail.Text=(iwd ? note+"\r\n"+L("關係出處　","Relationship sources: ")+pair.Evidence : Review(pair)+note)+
                    "\r\n\r\n"+ui.Text(rule.Title)+"\r\n"+key+"\r\n"+ui.Compare(rule,local,other)+
                    "\r\n\r\n"+ui.Text(rule.Description);
                if(!iwd && pair.Kind==NpcRelation.Conflict)
                {
                    if(pair.Left=="ANOMEN" && (pair.Right=="COR" || pair.Right=="SAERK"))
                    {
                        var shared=rules["ANOMENFINALFIGHT"];
                        detail.AppendText("\r\n\r\n"+L("共用交戰紀錄　·　寇爾與塞爾克兩條線都會用到，不能據此判定對手。",
                            "Shared combat record · Both Cor and Saerk use this flag. It cannot identify the opponent.")+"\r\n"+
                            shared.Key+"\r\n"+ui.Compare(shared,local,other));
                    }
                    detail.AppendText("\r\n\r\n"+L("死亡紀錄另查　·　計數不指認擊殺者或目前生死",
                        "Check deaths separately · Counts cannot identify the killer or confirm who is alive."));
                    foreach(var actor in new[]{pair.Left,pair.Right})
                    {
                        var person=roster[actor].Person;
                        detail.AppendText("\r\n"+LabelFor(actor)+"　"+person.Key+"\r\n"+ui.Compare(person,local,other));
                    }
                }
                if(pair.Keys.Length>1)
                    detail.AppendText("\r\n\r\n"+L("同一關係的其他紀錄（草稿）","Other related records (draft)")+"\r\n"+
                        String.Join("\r\n",pair.Keys.Where(k=>k!=key)
                        .Select(k=>ui.Text(rules[k].Title)+"　"+ui.Draft(rules[k],local.Find(k)))));
                detail.SelectionStart=0;
                detail.ScrollToCaret();
                foreach(var flow in flows)
                    for(int i=0;i<flow.Steps.Length;i++)
                        if(flow.Steps[i].Key==key)
                            spots.Add(new QuestFlowDialog.Bookmark {Flow=flow,Position=i,Search=""});
                node.Items.Add(iwd ? (spots.Count==0 ? L("尚未整理相關任務節點","No related quest nodes listed") :
                    L("請選擇相關任務節點","Choose a related quest node")) :
                    (spots.Count==0 ? L("尚未整理來源節點","No source nodes listed") : L("請選擇要查看的來源節點","Choose a source node")));
                foreach(var spot in spots)
                {
                    var s=spot.Flow.Steps[spot.Position];
                    string book=iwd ? ui.Text(rules[s.Key].Category) :
                        spot.Flow.Book==QuestBook.Expansion ? L("資料片","Expansion") : spot.Flow.Book==QuestBook.Main ? L("本篇","Main") : L("跨篇","Both");
                    node.Items.Add(book+"　"+s.Source+"　"+(s.Value.HasValue ? s.Value+"　" : "")+ui.Text(s.Title));
                }
                node.SelectedIndex=source>0 && source<node.Items.Count ? source : 0;
            }
            else detail.Text=links.Any(l=>l.Other(id)!=null) ?
                L("這位人物沒有符合篩選的關係。可切回「全部」。","No relationships match this filter. Choose All to see the other types.") :
                L("這個代號尚未整理有明確來源的關係。可切換中心人物，或回到履歷查看其他事件。",
                    "No sourced relationships are listed for this script ID. Choose another person or return to the profile to see other events.");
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
                hint.Text=ui.Text(spot.Flow.Title)+"\r\n"+ui.Text(step.Title)+"　·　"+step.Source+
                    (iwd ? "\r\n"+ui.Text(step.Note) : "");
            }
            else if(spots.Count>0)
            {
                var row=local.Find(spots[0].Key);
                int count=row==null || row.ReadOnlyReason!=null || !row.Value.HasValue ? 0 :
                    spots.Count(b=>b.Flow.Steps[b.Position].Value==row.Value);
                hint.Text=ui.English ? spots.Count+(spots.Count==1 ? " related quest node · " : " related quest nodes · ")+
                    (count==0 ? "No node matches the draft value" : count+(count==1 ? " matches the draft value" : " match the draft value"))+
                    "\r\nChoose a node by its source." :
                    "共 "+spots.Count+(iwd ? " 個相關任務節點　·　" : " 個來源節點　·　")+
                    (count==0 ? "沒有可直接對照的草稿值" : "草稿值相符 "+count+" 處")+
                    "\r\n請依來源選擇，不會依數值代選。";
            }
            else hint.Text="";
        }

        // The combo boxes provide the same selection and navigation without a mouse.
        sealed class Map : Control
        {
            string name="";
            string[] labels=new string[0],kinds,kindLabels,signals;
            int selected;
            bool english;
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
            internal void ShowLinks(string root,string[] titles,string[] types,string[] captions,string[] states,int active,bool useEnglish)
            {
                name=root;
                labels=titles;
                kinds=types;
                kindLabels=captions;
                signals=states;
                selected=active;
                english=useEnglish;
                TabStop=active>=0;
                AccessibleDescription=String.Join(english ? ", " : "，",labels.Select((label,i)=>kindLabels[i]+" "+label+" "+signals[i]));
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
                    Caption(g,english ? "No matching relationships" : "沒有符合條件的連線",ClientRectangle,ReferenceUi.Muted);
                    return;
                }
                Caption(g,english ? "Click or use ↑ ↓ to browse · Draft record values" : "點選或按 ↑ ↓ 切換　·　圖中列出主要紀錄的草稿值",
                    new Rectangle(0,0,Width,28),ReferenceUi.Muted);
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
                    string label=kindLabels[i]+"　"+labels[i];
                    Color ink=on ? Color.White : tone;
                    var area=Rectangle.Inflate(r,-6,0);
                    if(signals[i].StartsWith(english ? "BG1 " : "本篇"))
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
