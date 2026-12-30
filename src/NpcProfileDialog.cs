using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal sealed class NpcProfileDialog : Form
    {
        readonly Button relations=ReferenceUi.Button("關係圖…","ProfileRelations");
        internal void OpenRelations() {relations.PerformClick();}
        readonly TextBox search=new TextBox { Name="ProfileSearch",AccessibleName="尋找人物、代號或事件",Dock=DockStyle.Fill };
        readonly ComboBox scope=BagLayout.Choices("履歷範圍");
        readonly ListBox people=new ListBox {Name="ProfilePeople",AccessibleName="人物清單",Dock=DockStyle.Fill,
            BorderStyle=BorderStyle.None,IntegralHeight=false,DrawMode=DrawMode.OwnerDrawFixed};
        readonly TextBox id=Readout("ProfileId","死亡變數代碼"),summary=Readout("ProfileSummary","人物簡介"),
            key=Readout("ProfileKey","選取的變數"),values=Readout("ProfileValues","紀錄對照"),detail=Readout("ProfileDetail","關聯與出處");
        readonly Label title=ReferenceUi.Caption(""),total=ReferenceUi.Caption(""),status=ReferenceUi.Caption("");
        readonly DataGridView grid=BagLayout.Grid("人物紀錄",new[]{"人物事件","已存","草稿","對照"},new[]{55,15,15,15});
        readonly Button open=ReferenceUi.Button("前往紀錄","ProfileOpen",true),
            allFlows=ReferenceUi.Button("此人任務…","ProfileAllFlows"),
            sources=ReferenceUi.Button("查看引用…","ProfileSources"),flow=ReferenceUi.Button("任務流程…","ProfileFlow");
        readonly GlobalVariables local,other;
        readonly bool canRead;
        readonly NpcHistory[] all;
        readonly UiLanguage ui;
        readonly HashSet<string> routes;
        const string Linked="此節點相關人物", Mapped="有任務流程";
        readonly string eventKey;
        bool busy;
        bool cancelled;
        NpcHistory Current { get {return people.SelectedItem as NpcHistory;} }
        internal string SelectedName { get; private set; }
        internal string SelectedPerson { get; private set; }
        internal bool FlowRequested { get; private set; }
        internal QuestFlowDialog.Bookmark RelationLocation { get; private set; }
        internal Func<Form,DialogResult> InspectRelation;
        // A queued button click may reset DialogResult before FormClosing is raised.
        internal void InvalidateProfile() { cancelled=true; }
        internal string FilterScript { get; private set; }
        internal bool UsedFallback { get; private set; }
        internal bool SourcesRequested { get; private set; }

        internal NpcProfileDialog(Font font,string game,StoryRule[] roster,StoryRule[] story,string anchor,string slot,
            string comparison,GlobalVariables local,GlobalVariables other,bool canRead,string eventKey,UiLanguage ui)
        {
            this.ui=ui;
            this.eventKey=eventKey;
            this.local=local;
            this.other=other;
            this.canRead=canRead;
            all=NpcHistory.For(roster,story,NpcPortrait.For(game),local,other);
            routes=new HashSet<string>(QuestFlow.For(game).SelectMany(f=>f.Steps).Select(s=>s.Key),StringComparer.OrdinalIgnoreCase);
            Name="NpcProfileDialog";
            Text="NPC 個人履歷";
            Font=font;
            ForeColor=ReferenceUi.Ink;
            BackColor=Color.White;
            ClientSize=new Size(1090,681);
            MinimumSize=new Size(906,586);
            MinimizeBox=false;
            StartPosition=FormStartPosition.CenterParent;

            var body=Stack(38,0,42);
            body.Padding=new Padding(12);
            var header=ReferenceUi.Caption("   個人履歷　　　目前槽　"+slot+(other==null ? "" : "　　　同代對照　"+comparison));
            header.BackColor=ReferenceUi.Plum;
            header.ForeColor=Color.White;
            header.AutoEllipsis=true;
            body.Controls.Add(ui.Header(header),0,0);
            var panes=Split(24);
            var library=Stack(29,34,35,0,30);
            library.Padding=new Padding(1,5,8,0);
            library.Controls.Add(ReferenceUi.Caption("搜尋人物、代號或事件"),0,0);
            library.Controls.Add(search,0,1);
            scope.Name="ProfileScope";
            scope.Items.AddRange(new[]{"全部人物","人物專題","有相關劇情","目前有紀錄","有草稿變更"});
            if(other!=null) scope.Items.Add("與對照有差異");
            scope.Items.Add(Mapped);
            if(eventKey!=null) scope.Items.Add(Linked);
            scope.SelectedIndex=eventKey==null ? 0 : scope.Items.Count-1;
            library.Controls.Add(scope,0,2);
            people.ItemHeight=Math.Max(49,Font.Height*2+10);
            people.DrawItem+=DrawPerson;
            library.Controls.Add(people,0,3);
            total.ForeColor=ReferenceUi.Muted;
            library.Controls.Add(total,0,4);
            panes.Controls.Add(library,0,0);

            var dossier=Stack(35,62,0,33,141);
            dossier.Padding=new Padding(6,6,0,5);
            var heading=Split(49);
            heading.BackColor=ReferenceUi.Paper;
            title.Name="ProfileTitle";
            title.AutoEllipsis=true;
            title.Padding=new Padding(5,0,0,0);
            heading.Controls.Add(title,0,0);
            id.Multiline=false;
            id.BackColor=ReferenceUi.Paper;
            heading.Controls.Add(id,1,0);
            dossier.Controls.Add(heading,0,0);
            dossier.Controls.Add(summary,0,1);
            grid.Name="ProfileRecords";
            grid.Columns[3].Visible=other!=null;
            grid.RowTemplate.MinimumHeight=grid.RowTemplate.Height;
            grid.DefaultCellStyle.WrapMode=DataGridViewTriState.True;
            grid.AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.DisplayedCellsExceptHeaders;
            dossier.Controls.Add(grid,0,2);
            key.Multiline=false;
            key.BackColor=ReferenceUi.Paper;
            dossier.Controls.Add(key,0,3);
            var read=Split(41);
            values.BackColor=ReferenceUi.Paper;
            read.Controls.Add(values,0,0);
            read.Controls.Add(detail,1,0);
            dossier.Controls.Add(read,0,4);
            panes.Controls.Add(dossier,1,0);
            body.Controls.Add(panes,0,1);
            var footer=ReferenceUi.Table(7);
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            foreach(int width in new[]{98,109,109,109,109,83}) footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,width));
            status.ForeColor=ReferenceUi.Muted;
            status.Name="ProfileStatus";
            status.AutoEllipsis=true;
            footer.Controls.Add(status,0,0);
            bool hasRelations=NpcRelation.For(game).Length!=0;
            relations.Enabled=false;
            footer.Controls.Add(relations,1,0);
            footer.Controls.Add(allFlows,2,0);
            footer.Controls.Add(flow,3,0);
            footer.Controls.Add(sources,4,0);
            footer.Controls.Add(open,5,0);
            var close=ReferenceUi.Button("關閉","CloseProfile");
            close.DialogResult=DialogResult.Cancel;
            close.Click+=delegate {cancelled=true;};
            FormClosing+=delegate {if(DialogResult!=DialogResult.OK) cancelled=true;};
            CancelButton=close;
            footer.Controls.Add(close,6,0);
            body.Controls.Add(footer,0,2);
            Controls.Add(body);
            search.TextChanged+=delegate {if(!busy) Filter(null);};
            scope.SelectedIndexChanged+=delegate {if(!busy) Filter(Current==null ? null : Current.Person.Key);};
            people.SelectedIndexChanged+=delegate {if(!busy) Display();};
            grid.CurrentCellChanged+=delegate {if(!busy) ShowRecord();};
            open.Click+=delegate {Finish(open);};
            sources.Click+=delegate {Finish(sources);};
            flow.Click+=delegate {Finish(flow);};
            allFlows.Click+=delegate {Finish(allFlows);};
            string cameFrom=null, relatedPerson=null, relatedKey=null;
            QuestFlowDialog.Bookmark relatedSource=null;
            relations.Click+=delegate {
                var person=Current;
                Func<bool> active=()=>!cancelled && !IsDisposed && Visible && DialogResult==DialogResult.None &&
                    SelectedName==null && person==Current;
                if(person==null || !active() || InspectRelation==null) return;
                bool returning=person.Person.Key==relatedPerson && key.Text==relatedKey;
                using(var map=new NpcRelationDialog(Font,game,person.Script,all,story,local,other,slot,comparison,active,key.Text,ui,
                    returning ? cameFrom : null,returning ? relatedSource : null))
                {
                    if(InspectRelation(map)!=DialogResult.OK || !active()) return;
                    if(map.RelatedKey!=null)
                    {
                        cameFrom=map.PreviousPerson;
                        relatedPerson=map.PersonKey;
                        relatedKey=map.RelatedKey;
                        relatedSource=map.RelatedSource;
                        ShowRelatedPerson(map.PersonKey,map.RelatedKey);
                        return;
                    }
                    if(map.LocationSelected==null) return;
                    RelationLocation=map.LocationSelected;
                    SelectedName=RelationLocation.Key;
                    SelectedPerson=map.PersonKey;
                    FlowRequested=true;
                    DialogResult=DialogResult.OK;
                }
            };
            people.SelectedIndexChanged+=delegate {relations.Enabled=hasRelations && Current!=null;};
            ui.Format(scope);
            ui.BindCaptions(this);
            ui.Observe(this,delegate {
                if(game=="IWDEE") relations.Text=ui.English ? "Relations…" : "關係圖…";
                header.Text=ui.English ? "   NPC profile · "+slot+(other==null ? "" : "   Compare: "+comparison) :
                    "   個人履歷　　　目前槽　"+slot+(other==null ? "" : "　　　同代對照　"+comparison);
                busy=true;
                try {UiLanguage.RefreshLabels(scope);}
                finally {busy=false;}
                people.Invalidate();
                Display(true);
            });
            Filter(anchor);
        }

        void ShowRelatedPerson(string personKey,string recordKey)
        {
            busy=true;
            try
            {
                scope.SelectedIndex=0;
                search.Text=personKey.Substring(StoryCatalog.Death.Length);
            }
            finally {busy=false;}
            Filter(personKey);
            if(Current==null || Current.Person.Key!=personKey) return;
            int pos=Array.FindIndex(Current.Records,r=>r.Key==recordKey);
            if(pos>=0) grid.CurrentCell=grid[0,pos];
        }
        static TextBox Readout(string name,string caption)
        {
            return new TextBox {Name=name,AccessibleName=caption,Dock=DockStyle.Fill,ReadOnly=true,
                Multiline=true,ScrollBars=ScrollBars.Vertical,BackColor=Color.White,BorderStyle=BorderStyle.None};
        }
        static TableLayoutPanel Stack(params int[] heights)
        {
            var panel=ReferenceUi.Table();
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            foreach(int h in heights) panel.RowStyles.Add(h==0 ? new RowStyle(SizeType.Percent,100) : new RowStyle(SizeType.Absolute,h));
            return panel;
        }
        static TableLayoutPanel Split(int left)
        {
            var panel=ReferenceUi.Table(2);
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,left));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100-left));
            return panel;
        }
        void DrawPerson(object sender,DrawItemEventArgs e)
        {
            if(e.Index<0 || e.Index>=people.Items.Count) return;
            var p=(NpcHistory)people.Items[e.Index];
            bool selected=(e.State & DrawItemState.Selected)!=0;
            using(var brush=new SolidBrush(selected ? ReferenceUi.Plum : e.Index%2==0 ? ReferenceUi.Paper : Color.White))
                e.Graphics.FillRectangle(brush,e.Bounds);
            var area=Rectangle.Inflate(e.Bounds,-7,-2);
            area.Height/=2;
            const TextFormatFlags flags=TextFormatFlags.EndEllipsis|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|
                TextFormatFlags.SingleLine;
            TextRenderer.DrawText(e.Graphics,DisplayNameFor(p),Font,area,selected ? Color.White : ReferenceUi.Ink,flags);
            area.Y+=area.Height;
            string mark=p.Pending ? "草稿" : p.Portrait!=null ? "專題" : p.Records.Length>1 ? "劇情" : "計數";
            TextRenderer.DrawText(e.Graphics,ui.Text(mark)+"　"+p.Script,Font,area,selected ? ReferenceUi.Gold : ReferenceUi.Muted,flags);
            e.DrawFocusRectangle();
        }
        string DisplayNameFor(NpcHistory item)
        {
            return item.Portrait==null ? item.Name : ui.Text(item.Name);
        }
        bool Includes(NpcHistory item)
        {
            if((string)scope.SelectedItem==Linked) return item.Records.Any(r=>r.Key==eventKey);
            if((string)scope.SelectedItem==Mapped) return item.Records.Any(r=>routes.Contains(r.Key));
            switch(scope.SelectedIndex)
            {
                case 1:return item.Portrait!=null;
                case 2:return item.Records.Length>1;
                case 3:return item.Recorded;
                case 4:return item.Pending;
                case 5:return item.Different;
                default:return true;
            }
        }
        void Filter(string anchor)
        {
            string query=StoryCatalog.Query(search.Text);
            var entries=all.Where(p=>Includes(p) && p.MatchIndex(query,UiLanguage.StoryTitle)>=0).ToArray();
            busy=true;
            people.BeginUpdate();
            try
            {
                people.Items.Clear();
                people.Items.AddRange(entries);
                var person=entries.FirstOrDefault(p=>p.Person.Key==anchor) ??
                    entries.FirstOrDefault(p=>String.Equals(p.Script,query,StringComparison.OrdinalIgnoreCase) ||
                        String.Equals(p.Person.Key,query,StringComparison.OrdinalIgnoreCase)) ??
                    entries.FirstOrDefault(p=>p.Name==query) ?? entries.FirstOrDefault();
                if(person!=null) people.SelectedItem=person;
            }
            finally {people.EndUpdate();busy=false;}
            Display();
        }
        void Display(bool preserve=false)
        {
            var p=Current;
            int current=grid.CurrentRow==null ? -1 : grid.CurrentRow.Index;
            int top=grid.FirstDisplayedScrollingRowIndex;
            total.Text=ui.English ? people.Items.Count+" / "+all.Length+" IDs" : "顯示 "+people.Items.Count+" / "+all.Length+" 個代號";
            busy=true;
            try
            {
                grid.Rows.Clear();
                title.Text=id.Text=summary.Text="";
                if(p!=null)
                {
                    title.Text=ui.English ? DisplayNameFor(p)+" · "+(p.Records.Length-1)+" events, "+
                        p.Records.Count(r=>routes.Contains(r.Key))+" mapped" : p.Name+"　·　"+(p.Records.Length-1)+" 筆劇情，"+
                        p.Records.Count(r=>routes.Contains(r.Key))+" 筆有圖";
                    id.Text=p.Person.Key;
                    summary.Text=ui.English ? (p.Portrait!=null ? ui.Text(p.Portrait.Summary) :
                        "Check this script ID against the death count and dialogue references.") :
                        (p.Name!=p.Person.Title ? "名單顯示「"+p.Person.Title+"」。" : "")+
                        (p.Portrait!=null ? p.Portrait.Summary : p.Records.Length==1 ?
                         "這個代號尚未整理劇情線索。可核對死亡計數，有載入圖鑑時也可查看腳本引用。" :
                         "以下為劇情頁列出的相關紀錄，實際條件請查閱各自的對話與腳本。");
                    int selected=Math.Max(0,p.MatchIndex(StoryCatalog.Query(search.Text),UiLanguage.StoryTitle));
                    if(preserve && current>=0) selected=current;
                    else if((string)scope.SelectedItem==Linked) selected=Array.FindIndex(p.Records,r=>r.Key==eventKey);
                    else if((string)scope.SelectedItem==Mapped && selected==0) selected=Array.FindIndex(p.Records,r=>routes.Contains(r.Key));
                    foreach(var rule in p.Records)
                    {
                        var row=new WorldEntry(rule.Key,local.Find(rule.Key),other==null ? null : other.Find(rule.Key),true,null);
                        bool extension=rule!=p.Person && p.Portrait!=null && !p.Portrait.Keys.Contains(rule.Key,StringComparer.OrdinalIgnoreCase);
                        string caption=rule==p.Person ? ui.Text("死亡計數") :
                            (extension ? (ui.English ? "Linked · " : "延伸｜") : "")+ui.Caption(rule.Title);
                        if(routes.Contains(rule.Key)) caption=(ui.English ? "Map · " : "流程｜")+caption;
                        int i=grid.Rows.Add(caption,ui.Text(row.OriginalText),ui.Text(row.ValueText),
                            ui.Text(other==null ? "未選對照" : row.ComparisonText));
                        grid.Rows[i].Tag=rule.Key;
                        if(row.Changed) grid[2,i].Style.BackColor=ReferenceUi.Gold;
                        if(other!=null && row.Differs) grid[3,i].Style.BackColor=Color.LightCyan;
                    }
                    grid.CurrentCell=grid[0,selected];
                    if(preserve && top>=0 && top<grid.Rows.Count)
                    {
                        int shown=Math.Max(1,grid.DisplayedRowCount(false));
                        grid.FirstDisplayedScrollingRowIndex=Math.Min(selected,Math.Max(top,selected-shown+1));
                    }
                }
            }
            finally {busy=false;}
            ShowRecord();
        }
        void ShowRecord()
        {
            var person=Current;
            var rule=person==null || grid.CurrentRow==null ? null : person.Records[grid.CurrentRow.Index];
            open.Enabled=rule!=null;
            sources.Enabled=rule!=null && canRead;
            flow.Enabled=rule!=null && routes.Contains(rule.Key);
            allFlows.Enabled=person!=null && person.Records.Any(r=>routes.Contains(r.Key));
            if(rule==null)
            {
                key.Text=values.Text=detail.Text="";
                status.Text=ui.Text("沒有符合的人物，請清除搜尋或切換篩選範圍。");
                return;
            }
            key.Text=rule.Key;
            values.Text=ui.Compare(rule,local,other);
            detail.Text=(ui.English ? ui.Caption(rule.Title)+" · " : "")+person.Association(rule,ui.Text)+"\r\n"+
                ui.Text(rule.Description)+(ui.English ? "\r\nSource: " : "\r\n出處　")+ui.Sources(rule.Sources);
            status.Text=ui.English ? "Links do not prove order or who killed an NPC." : "關聯供查閱，無法據此推斷事件順序或擊殺者。";
            if(!flow.Enabled && rule!=person.Person) status.Text=ui.English ? "No map. See the record." : "這筆劇情尚未整理流程。可前往紀錄核對條件。";
        }
        void Finish(Button action)
        {
            // WinForms can reset the form result to None before dispatching a queued button click.
            if(cancelled) {DialogResult=DialogResult.Cancel; return;}
            if(SelectedName!=null) {DialogResult=DialogResult.OK; return;}
            if(!action.Enabled || grid.CurrentRow==null || Current==null) return;
            SelectedName=(string)grid.CurrentRow.Tag;
            SelectedPerson=Current.Person.Key;
            FlowRequested=action==flow || action==allFlows;
            if(action==allFlows)
            {
                FilterScript=Current.Script;
                UsedFallback=!routes.Contains(SelectedName);
                if(UsedFallback) SelectedName=Current.Records.First(r=>routes.Contains(r.Key)).Key;
            }
            SourcesRequested=action==sources;
            DialogResult=DialogResult.OK;
        }
    }
}
