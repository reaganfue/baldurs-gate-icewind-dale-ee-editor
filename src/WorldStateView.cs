using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal sealed class WorldStateView : UserControl
    {
        readonly Preferences preferences;
        readonly TabControl pages = new TabControl { Name = "WorldPages", Dock = DockStyle.Fill, Padding = new Point(14,5) };
        readonly TabPage legacyPage = new TabPage("跨代繼承") { BackColor = Color.White };
        readonly InheritanceView legacy;
        readonly TabPage storyPage = new TabPage("劇情與人物") { BackColor = Color.White },
            npcPage = new TabPage("NPC 死亡紀錄") { BackColor = Color.White };
        readonly StoryView stories, npcs;
        UiLanguage Ui {get {return preferences.Ui;}}
        StoryRule[] rules = new StoryRule[0];
        string inspected;
        readonly TextBox search = new TextBox { Name = "GlobalSearch", AccessibleName = "搜尋名稱或代碼", Dock = DockStyle.Fill };
        readonly ListBox groups = new ListBox { Name = "GlobalGroups", Dock = DockStyle.Fill,
            AccessibleName = "變數分類", IntegralHeight = false, BorderStyle = BorderStyle.FixedSingle };
        readonly DataGridView grid = BagLayout.Grid("全域變數",new[] { "名稱", "變數代碼", "原值", "草稿", "對照" },
            new[] { 29, 42, 15, 15, 15 });
        readonly Button add = ReferenceUi.Button("新增變數…","AddGlobal",true),
            compare = ReferenceUi.Button("比較存檔…","CompareGlobals"), clear = ReferenceUi.Button("結束比較","ClearCompare"),
            scan = ReferenceUi.Button("載入腳本索引","ScanGlobals"), edit = ReferenceUi.Button("修改數值…","EditGlobal",true),
            undo = ReferenceUi.Button("復原","UndoGlobal"), remove = ReferenceUi.Button("刪除","RemoveGlobal"),
            star = ReferenceUi.Button("收藏","StarGlobal"), refs = ReferenceUi.Button("查看引用","GlobalSources");
        readonly Label summary = ReferenceUi.Caption(""), title = ReferenceUi.Caption(""), values = ReferenceUi.Caption("");
        readonly Button globalGuide=ReferenceUi.Button("攻略查詢…","GlobalGuide");
        readonly Button guided = ReferenceUi.Button("看選項","GuidedGlobal");
        readonly Button discover = ReferenceUi.Button("發掘線索…","DiscoverStories");
        int discoveryVersion;
        readonly Button progress = ReferenceUi.Button("檢查進度…","CheckProgress"),
            bring = ReferenceUi.Button("帶入差異…","BringGlobals"),
            revertBatch = ReferenceUi.Button("復原帶入","RevertBatch");
        readonly TextBox code = new TextBox { ReadOnly = true, Name = "GlobalName", AccessibleName = "變數代碼", Dock = DockStyle.Fill },
            detail = new TextBox { ReadOnly = true, Name = "GlobalInfo", AccessibleName = "用途與限制", Multiline = true,
                Dock = DockStyle.Fill, ScrollBars = ScrollBars.Vertical, BorderStyle = BorderStyle.None };
        readonly List<WorldEntry> rows = new List<WorldEntry>(), visible = new List<WorldEntry>();
        readonly List<string> filters = new List<string>();
        GameProfile profile;
        SaveSession target;
        SaveSession comparisonSession;
        SaveData comparison { get { return comparisonSession==null ? null : comparisonSession.Game; } }
        ComparisonBatch lastBatch;
        string otherSlot, filter = WorldEntry.All;
        ResourceCatalog catalog;
        WorldReferences index;
        bool refreshing;
        Task<WorldReferences> pendingIndex;
        bool scanning { get { return pendingIndex!=null; } }
        int scanTicket;
        event Action InspectionInvalidated;
        internal event EventHandler Changed;
        internal event Action<SaveSession> SlotChanged;

        internal WorldStateView(Preferences preferences)
        {
            this.preferences = preferences;
            stories=new StoryView(false,Ui);
            npcs=new StoryView(true,Ui);
            legacy = new InheritanceView(Ui) { Preferences = preferences };
            Name = "WorldState";
            var globals = new TabPage("變數與事件") { BackColor = Color.White, Padding = new Padding(6) };
            globals.Controls.Add(BuildList());
            legacyPage.Controls.Add(legacy);
            pages.TabPages.Add(globals);
            pages.TabPages.Add(legacyPage);
            storyPage.Controls.Add(stories);
            npcPage.Controls.Add(npcs);
            pages.TabPages.Add(storyPage);
            pages.TabPages.Add(npcPage);
            stories.Browse+=ShowQuestFlow;
            npcs.Browse+=ShowNpcProfile;
            foreach (var view in new[] { stories,npcs })
            {
                view.Changed += AfterChange;
                view.Inspect += ShowRaw;
                view.Sources += delegate { LoadIndex(true); };
                view.SearchDialogue += SearchDialogue;
                view.Related += ShowRelated;
                view.Review += ShowProgress;
                view.Compare += Compare;
                view.ClearComparison += delegate { SetComparison(null); };
                view.Bring += BringDifferences;
                view.UndoBatch += UndoBatch;
            }
            Controls.Add(pages);
            grid.Name = "GlobalList";
            grid.VirtualMode = true;
            grid.CellValueNeeded += DisplayValue;
            grid.CellFormatting += delegate(object sender, DataGridViewCellFormattingEventArgs e) {
                if (e.RowIndex >= 0 && e.RowIndex < visible.Count && e.ColumnIndex == 3 && visible[e.RowIndex].Changed)
                {
                    e.CellStyle.BackColor = ReferenceUi.Gold;
                    e.CellStyle.ForeColor = ReferenceUi.Ink;
                }
            };
            grid.CurrentCellChanged += delegate { if (!refreshing) ShowEntry(); };
            grid.CellDoubleClick += delegate(object sender, DataGridViewCellEventArgs e) {
                if (e.RowIndex >= 0 && edit.Enabled) Edit(Current);
            };
            groups.SelectedIndexChanged += delegate {
                if (refreshing || groups.SelectedIndex < 0) return;
                filter = filters[groups.SelectedIndex];
                Filter(null);
            };
            search.TextChanged += delegate { if (!refreshing) Filter(search.Text.Trim()); };
            edit.Click += delegate { Edit(Current); };
            globalGuide.Click+=delegate {if(Current!=null) BrowseStory(Current.Name,false,true);};
            guided.Click += delegate {
                if (Current == null || target == null) return;
                string name = Current.Name;
                if (npcs.HasRule(name) && !stories.HasRule(name))
                {
                    pages.SelectedTab = npcPage;
                    npcs.OpenRule(name);
                }
                else
                {
                    pages.SelectedTab = storyPage;
                    stories.OpenRule(name);
                }
            };
            add.Click += delegate { Edit(null); };
            undo.Click += delegate {
                if (Current == null || !Current.Changed) return;
                string name = Current.Name;
                target.Game.Globals.Revert(name);
                AfterChange(name);
            };
            remove.Click += delegate { Delete(); };
            star.Click += delegate {
                if (Current == null) return;
                string name = Current.Name;
                if (!Favorites.Add(name)) Favorites.Remove(name);
                Rebuild(name);
            };
            scan.Click += delegate { LoadIndex(false); };
            discover.Click += delegate { Discover(); };
            refs.Click += delegate { LoadIndex(true); };
            compare.Click += delegate { Compare(); };
            progress.Click += delegate { ShowProgress(); };
            bring.Click += delegate { BringDifferences(); };
            revertBatch.Click += delegate { UndoBatch(); };
            clear.Click += delegate { SetComparison(null); };
            legacy.Changed += delegate { AfterChange(null); };
            legacy.Imported += delegate(ComparisonBatch batch) { lastBatch=batch; };
            legacy.UndoBatch += UndoBatch;
            legacy.InspectVariable += ShowRaw;
            pages.SelectedIndexChanged += delegate { discoveryVersion++; if (pages.SelectedTab == legacyPage) RefreshLegacy(); };
            VisibleChanged += delegate { discoveryVersion++; if (Visible) RefreshLegacy(); };
            Ui.BindCaptions(this);
            Ui.Observe(this,delegate {
                refreshing=true;
                try
                {
                    for(int i=0;i<filters.Count;i++)
                        groups.Items[i]=Ui.Text(filters[i])+"  "+groupCounts[i];
                }
                finally {refreshing=false;}
                UpdateBatchCaption();
                IndexStatus();
                UpdateSummary();
                ShowEntry();
                grid.Invalidate();
            });
            SetContext(null,null,null);
        }

        void ShowRelated(StoryRule rule)
        {
            GoToRecord(EditRelated(this,rule));
        }
        StoryRule FindRule(string key)
        {
            return stories.FindRule(key) ?? npcs.FindRule(key);
        }
        DialogResult Inspect(Form dialog,IWin32Window owner)
        {
            // A background catalog reload can finish while a nested modal is pumping messages.
            Action cancel=()=>dialog.DialogResult=DialogResult.Cancel;
            InspectionInvalidated+=cancel;
            try { return dialog.ShowDialog(owner); }
            finally { InspectionInvalidated-=cancel; }
        }
        void ShowNpcProfile(string key) { BrowseStory(key,true); }
        void ShowQuestFlow(string key) { BrowseStory(key,false); }

        GameGuideView guidePage;
        internal GameGuideView CreateGuide(Action reveal)
        {
            guidePage=new GameGuideView(Ui);
            guidePage.OpenQuest+=(flow,position,next)=>{
                // One variable may occur in several routes or at several positions in a route.
                var start=new QuestFlowDialog.Bookmark {Flow=flow,Position=position,Search=""};
                BrowseStory(start.Key,false,false,start,next,reveal);
            };
            guidePage.OpenPerson+=(script,relations)=>BrowseStory(StoryCatalog.Death+script,true,false,null,relations,reveal);
            return guidePage;
        }

        void BrowseStory(string key,bool people,bool fromVariable=false,QuestFlowDialog.Bookmark previous=null,
            bool detail=false,Action reveal=null)
        {
            if(target==null || rules.Length==0) return;
            Control owner=reveal==null ? (Control)this : guidePage;
            bool returnToVariables=fromVariable;
            var before=target;
            var source=comparisonSession;
            var game=profile;
            var resources=catalog;
            string slot=Path.GetFileName(before.Cloud ? before.Target : Path.GetDirectoryName(before.Target));
            var roster=npcs.AllRules();
            var actors=NpcHistory.PeopleByEvent(roster,NpcPortrait.For(game.Id));
            string filterScript=null;
            string person=people ? key : null;
            Func<bool> current=()=>target==before && source==comparisonSession && profile==game && catalog==resources;
            // Dispose each modal before handing off, even when following the same event many times.
            while(current())
            {
                bool showSources;
                var other=comparison==null ? null : comparison.Globals;
                bool available=resources!=null && !scanning;
                if(people)
                {
                    using(var dialog=new NpcProfileDialog(Font,game.Id,roster,rules,person,slot,otherSlot,
                        before.Game.Globals,other,available,previous==null ? null : previous.Key,Ui))
                    {
                        dialog.InspectRelation=map=>current() ? Inspect(map,dialog) : DialogResult.Cancel;
                        if(detail)
                        {
                            detail=false;
                            dialog.Shown+=delegate {if(current()) dialog.OpenRelations();};
                        }
                        InspectionInvalidated+=dialog.InvalidateProfile;
                        try
                        {
                            if(Inspect(dialog,owner)!=DialogResult.OK || !current() || dialog.SelectedName==null) return;
                        }
                        finally { InspectionInvalidated-=dialog.InvalidateProfile; }
                        key=dialog.SelectedName;
                        if(dialog.FlowRequested)
                        {
                            person=dialog.SelectedPerson;
                            filterScript=dialog.FilterScript;
                            // A shared event can be reopened through a different person's biography.
                            if(previous!=null && (dialog.UsedFallback || !previous.MatchesPerson(person,filterScript!=null)))
                                previous=null;
                            if(dialog.RelationLocation!=null) previous=dialog.RelationLocation;
                            people=false;
                            continue;
                        }
                        showSources=dialog.SourcesRequested;
                    }
                }
                else
                {
                    using(var dialog=new QuestFlowDialog(Font,game.Id,QuestFlow.For(game.Id),rules,key,slot,otherSlot,
                        before.Game.Globals,other,available,index,actors,previous,filterScript,Ui,resources!=null && scanning,fromVariable ? key : null))
                    {
                        dialog.SetEvidence(before.Game,index);
                        dialog.SourceChanged+=delegate {if(current() && SlotChanged!=null) SlotChanged(before);};
                        dialog.Watch(before,current);
                        if(detail)
                        {
                            detail=false;
                            // The guide action already requests the index and validates the live selection.
                            dialog.Shown+=delegate {if(current()) dialog.OpenGuide();};
                        }
                        else if(resources!=null && index==null)
                            dialog.Shown+=async delegate {
                                Func<bool> visible=()=>current() && !dialog.IsDisposed && dialog.Visible;
                                if(visible() && await ScanIndex(dialog,visible) && visible())
                                    dialog.SetEvidence(dialog.Snapshot.Game,index);
                            };
                        dialog.Diagnose=async (flow,step,mode)=>{
                            var observed=dialog.Snapshot;
                            int version=dialog.SelectionVersion;
                            Func<bool> active=()=>current() && !dialog.IsDisposed && dialog.Visible && observed==dialog.Snapshot && !dialog.Stale &&
                                dialog.DialogResult==DialogResult.None && dialog.Selection==step &&
                                (mode!=QuestFlowDialog.Inspection.Guide || dialog.SelectionVersion==version);
                            if(!active() || resources==null || (index==null && !await ScanIndex(dialog,active)) || !active()) return null;
                            var snapshot=index;
                            if(mode==QuestFlowDialog.Inspection.Plan)
                            {
                                if(game.Id=="IWDEE" || observed!=before || before.ContentChanged()) return snapshot;
                                using(var plan=new BranchPlanDialog(Font,flow,step,snapshot,before,slot,FindRule,
                                    ()=>active() && snapshot==index,Ui))
                                {
                                    Inspect(plan,dialog);
                                    // A comparison or catalog refresh can invalidate navigation after Apply.
                                    // The completed draft and its undo still belong to this same target.
                                    if(plan.Applied!=null && target==before && profile==game)
                                    {
                                        lastBatch=plan.Applied;
                                        AfterChange(plan.SelectedName);
                                        if(active()) dialog.AppliedPlan(plan.SelectedName);
                                    }
                                }
                                return active() ? snapshot : null;
                            }
                            var draft=before.Game.Globals;
                            Func<string,WorldEntry> lookup=name=>new WorldEntry(name,draft.Find(name),
                                other==null ? null : other.Find(name),game.Id!="IWDEE",resources,observed.Game.Globals);
                            var progress=game.Id=="IWDEE" ? new IwdProgress(observed,snapshot,resources) : null;
                            if(mode==QuestFlowDialog.Inspection.Guide)
                            {
                                using(var guide=new QuestGuideDialog(Font,QuestFlow.For(game.Id),flow,step,snapshot,slot,otherSlot,
                                    observed.Game.Globals,other,lookup,FindRule,resources,Ui,()=>active() && snapshot==index,progress,dialog.SavedHeading,observed==before ? null : draft,dialog.AllowPreview))
                                    if(InspectVersion(guide,dialog)==DialogResult.OK && active() && guide.Position>=0)
                                        dialog.JumpFromGuide(guide.Position,snapshot);
                                return active() ? snapshot : null;
                            }
                            using(var report=new BranchDiagnosis(Font,snapshot,step.Key,step.Source,step.Value,null,
                                Ui.Text(step.Title)+(step.Value.HasValue ? "　"+Ui.Text("參照")+" "+step.Value : ""),slot,otherSlot,lookup,FindRule,Ui,progress,game.Id=="IWDEE" ? step.Reply : -1))
                                InspectVersion(report,dialog);
                            return active() ? snapshot : null;
                        };
                        DialogResult result=Inspect(dialog,owner);
                        if(current() && SlotChanged!=null && before.ContentChanged()) SlotChanged(before);
                        if(result!=DialogResult.OK || !current() || dialog.SelectedName==null) return;
                        key=dialog.SelectedName;
                        fromVariable=false;
                        previous=dialog.ProfileLocation;
                        if(previous==null && dialog.ProfileAnchor!=null) {person=dialog.ProfileAnchor;people=true;continue;}
                        if(previous!=null)
                        {
                            person=dialog.ProfileAnchor ?? person;
                            people=true;
                            continue;
                        }
                        showSources=dialog.SourcesRequested;
                    }
                }
                if(reveal!=null) reveal();
                if(!returnToVariables) GoToRecord(key);
                else if(Current==null || !String.Equals(Current.Name,key,StringComparison.OrdinalIgnoreCase)) ShowRaw(key);
                if(showSources && FocusedVariable()==key) LoadIndex(true);
                return;
            }
        }
        DialogResult InspectVersion(Form child,QuestFlowDialog owner)
        {
            Action cancel=()=>child.DialogResult=DialogResult.Cancel;
            owner.VersionChanged+=cancel;
            try {return Inspect(child,owner);}
            finally {owner.VersionChanged-=cancel;}
        }
        void ShowProgress()
        {
            var before = target;
            if (before == null) return;
            string slot=Path.GetFileName(before.Cloud ? before.Target : Path.GetDirectoryName(before.Target));
            var source=comparisonSession;
            var game=profile;
            var resources=catalog;
            Func<bool> current=()=>before==target && game==profile && source==comparisonSession && resources==catalog;
            using (var dialog=new ProgressDialog(Font,slot,otherSlot,rows,rules,FindRule,index,resources!=null,Ui))
            {
                dialog.LoadSources=async ()=>{
                    Func<bool> active=()=>!dialog.IsDisposed && dialog.Visible && current();
                    if (active() && index==null) await ScanIndex(dialog,active);
                    if (!active())
                    {
                        if (!dialog.IsDisposed) dialog.DialogResult=DialogResult.Cancel;
                        return null;
                    }
                    return index;
                };
                // An open review owns feedback for any scan already started on the main page.
                if (scanning) dialog.VisibleChanged+=async delegate {
                    if (dialog.Visible && current()) await dialog.LoadIndex();
                };
                dialog.BrowseSources=key=>{
                    string selected=current() ? ShowReferences(dialog,key) : null;
                    if (!current()) dialog.DialogResult=DialogResult.Cancel;
                    return selected;
                };
                dialog.EditRelated=rule=>{
                    var selected=current() ? EditRelated(dialog,rule) : null;
                    // A nested dialog can run the message loop while the parent reloads its live rows.
                    if (!current()) dialog.DialogResult=DialogResult.Cancel;
                    return selected;
                };
                if (Inspect(dialog,this)==DialogResult.OK && current()) GoToRecord(dialog.SelectedName);
            }
        }
        string EditRelated(IWin32Window owner,StoryRule rule)
        {
            var before = target;
            var game = profile;
            if (before == null || rule == null) return null;
            string slot=Path.GetFileName(before.Cloud ? before.Target : Path.GetDirectoryName(before.Target));
            using (var dialog = new RelatedDialog(Font,rule,FindRule,
                before.Game.Globals,comparison == null ? null : comparison.Globals,slot,language:Ui))
            {
                dialog.Commit = batch=>before==target && game==profile ? batch.ApplyRelated(before) : "目標槽已切換，請重新核對目前進度。";
                if (dialog.ShowDialog(owner) != DialogResult.OK || before != target || game != profile) return null;
                if (dialog.Applied!=null)
                {
                    lastBatch=dialog.Applied;
                    AfterChange(rule.Key);
                    return null;
                }
                return dialog.SelectedName;
            }
        }
        void GoToRecord(string selected)
        {
            if (String.IsNullOrEmpty(selected)) return;
            if (stories.HasRule(selected))
            {
                pages.SelectedTab = storyPage;
                stories.OpenRule(selected);
            }
            else if (npcs.HasRule(selected))
            {
                pages.SelectedTab = npcPage;
                npcs.OpenRule(selected);
            }
            else ShowRaw(selected);
        }

        void ShowRaw(string name)
        {
            if (target == null) return;
            ResetSearch();
            inspected = name;
            pages.SelectedIndex = 0;
            refreshing = true;
            search.Text = name;
            refreshing = false;
            Rebuild(name);
        }

        static TableLayoutPanel Columns(params int[] widths)
        {
            var layout = ReferenceUi.Table(widths.Length);
            foreach (int width in widths)
                layout.ColumnStyles.Add(width == 0 ? new ColumnStyle(SizeType.Percent,100) : new ColumnStyle(SizeType.Absolute,width));
            return layout;
        }
        Control BuildList()
        {
            var list = Columns(0);
            list.RowStyles.Add(new RowStyle(SizeType.Absolute,36));
            list.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            list.RowStyles.Add(new RowStyle(SizeType.Absolute,34));
            var bar = Columns(105,0,128,112,97,111);
            var tools = new Control[] { ReferenceUi.Caption("名稱或代碼"), search, scan, compare, clear, add };
            for (int i = 0; i < tools.Length; i++) bar.Controls.Add(tools[i],i,0);
            var area = Columns(148,0,260);
            area.Controls.Add(groups,0,0);
            area.Controls.Add(grid,1,0);
            var info = Columns(0);
            info.Margin = new Padding(5,3,3,3);
            info.BackColor = ReferenceUi.Paper;
            info.Padding = new Padding(8,3,8,5);
            foreach (int height in new[] { 31, 31, 27, 0, 36, 36 })
                info.RowStyles.Add(height == 0 ? new RowStyle(SizeType.Percent,100) : new RowStyle(SizeType.Absolute,height));
            title.BackColor = ReferenceUi.Plum;
            title.ForeColor = Color.White;
            title.Padding = new Padding(5,0,0,0);
            title.AutoEllipsis = true;
            code.BackColor = Color.White;
            detail.BackColor = ReferenceUi.Paper;
            detail.ForeColor = ReferenceUi.Muted;
            var heading = Columns(0,74);
            heading.Controls.Add(title,0,0);
            heading.Controls.Add(guided,1,0);
            info.Controls.Add(heading,0,0);
            info.Controls.Add(code,0,1);
            info.Controls.Add(values,0,2);
            info.Controls.Add(detail,0,3);
            var primary = Columns(0,82);
            primary.Controls.Add(edit,0,0);
            primary.Controls.Add(star,1,0);
            var more = Columns(0,68,68);
            more.Controls.Add(refs,0,0);
            more.Controls.Add(undo,1,0);
            more.Controls.Add(remove,2,0);
            info.Controls.Add(primary,0,4);
            info.Controls.Add(more,0,5);
            area.Controls.Add(info,2,0);
            summary.Name = "GlobalSummary";
            summary.ForeColor = ReferenceUi.Muted;
            summary.AutoEllipsis = true;
            list.Controls.Add(bar,0,0);
            list.Controls.Add(area,0,1);
            var footer = Columns(0,112,115,109,112,113);
            footer.Controls.Add(summary,0,0);
            footer.Controls.Add(progress,1,0);
            footer.Controls.Add(bring,2,0);
            footer.Controls.Add(revertBatch,3,0);
            footer.Controls.Add(discover,4,0);
            footer.Controls.Add(globalGuide,5,0);
            list.Controls.Add(footer,0,2);
            return list;
        }

        internal void SetContext(GameProfile game, SaveSession session, ResourceCatalog resources)
        {
            bool newSlot = session != target || profile != game;
            if (newSlot || resources != catalog)
            {
                if (InspectionInvalidated!=null) InspectionInvalidated();
                scanTicket++;
                pendingIndex = null;
            }
            if (profile != game || resources != catalog)
            {
                index = null;
            }
            profile = game;
            catalog = resources;
            target = session;
            if(guidePage!=null) guidePage.SetContext(game==null ? null : game.Id,session!=null,resources!=null);
            if (newSlot)
            {
                inspected = null;
                rules = StoryCatalog.Story(game == null ? null : game.Id).ToArray();
                comparisonSession = null;
                lastBatch = null;
                otherSlot = null;
                ResetSearch();
            }
            bool bg = game != null && (game.Id == "BGEE" || game.Id == "BG2EE");
            foreach (var page in new[] { legacyPage,storyPage,npcPage })
            {
                bool ice=game!=null && game.Id=="IWDEE" && session!=null && page!=legacyPage;
                if (game != null && !bg && !ice) pages.TabPages.Remove(page);
                else if (!pages.TabPages.Contains(page))
                {
                    if(page==legacyPage) pages.TabPages.Insert(1,page);
                    else pages.TabPages.Add(page);
                }
            }
            RefreshGuidedViews();
            RefreshLegacy();
            Rebuild(null);
        }
        void RefreshGuidedViews()
        {
            bool available = rules.Length != 0 && target != null;
            foreach (var view in new[] { stories,npcs })
                view.SetContext(available ? profile.Id : null,available ? target.Game : null,catalog,rules,
                    available && comparison != null ? comparison.Globals : null,otherSlot);
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing)
                foreach (var page in new[] { legacyPage,storyPage,npcPage })
                    if (!page.IsDisposed && page.Parent == null) page.Dispose();
            base.Dispose(disposing);
        }
        void RefreshLegacy()
        {
            legacy.TargetSession=target;
            legacy.SetContext(profile == null ? null : profile.Id, target == null ? null : target.Game,
                target == null ? null : target.Target);
        }
        SortedSet<string> Favorites { get { return preferences.FavoriteVariables(profile.Id); } }
        WorldEntry Current { get {
            int n = grid.CurrentCell == null ? -1 : grid.CurrentCell.RowIndex;
            return n < 0 || n >= visible.Count ? null : visible[n];
        } }
        void ResetSearch()
        {
            refreshing = true;
            search.Clear();
            filter = WorldEntry.All;
            refreshing = false;
        }
        void Rebuild(string select)
        {
            if (select == null && Current != null) select = Current.Name;
            rows.Clear();
            if (target != null)
            {
                bool bg = profile.Id == "BGEE" || profile.Id == "BG2EE";
                var local = target.Game.Globals;
                var other = comparison == null ? null : comparison.Globals;
                var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var item in local.Entries)
                {
                    names.Add(item.Name);
                    rows.Add(new WorldEntry(item.Name,item,other == null ? null : other.Find(item.Name),bg,catalog));
                }
                if (other != null)
                    foreach (var item in other.Entries)
                        if (local.Find(item.Name) == null)
                        {
                            names.Add(item.Name);
                            rows.Add(new WorldEntry(item.Name,null,item,bg,catalog));
                        }
                var suggested = new List<string>(Favorites);
                var graveyard=profile.Id=="BG2EE" ? npcs.FindRule(StoryCatalog.GraveyardDrizzt) : null;
                if (graveyard!=null) suggested.Add(graveyard.Key);
                if (inspected != null) suggested.Add(inspected);
                if (bg)
                {
                    suggested.AddRange(rules.Where(rule=>!rule.GuideOnly).Select(rule => rule.Key));
                    suggested.AddRange(WorldEntry.LegacyNames);
                    suggested.Add("SPRITE_IS_DEADDRIZZT");
                    if (profile.Id == "BG2EE") suggested.AddRange(ImportItem.Rules.Select(rule => rule.Variable));
                }
                if (index != null) suggested.AddRange(index.Names);
                foreach (string name in suggested)
                    if (names.Add(name)) rows.Add(new WorldEntry(name,null,null,bg,catalog));
                if (rules.Length > 0)
                {
                    var byKey = rules.ToDictionary(r=>r.Key,StringComparer.OrdinalIgnoreCase);
                    foreach (var row in rows)
                    {
                        if (graveyard!=null && String.Equals(row.Name,graveyard.Key,StringComparison.OrdinalIgnoreCase))
                        {
                            row.Caption=graveyard.Title+"・死亡計數";
                            row.Detail=graveyard.Description+"\r\n依據　"+graveyard.Sources;
                            continue;
                        }
                        StoryRule rule;
                        if (!byKey.TryGetValue(row.Name,out rule) || rule.GuideOnly)
                        {
                            if (profile.Id=="BG2EE") row.DescribeSecondGameCounter();
                            continue;
                        }
                        row.Caption = rule.Title;
                        row.Detail = rule.Description + "\r\n依據　" + rule.Sources;
                        row.Category = rule.Category;
                    }
                }
                // Comparison shows the first spelling of a duplicate key. Keep file order for ties.
                var ordered=rows.OrderBy(row=>row.Name,StringComparer.OrdinalIgnoreCase).ToArray();
                rows.Clear();
                rows.AddRange(ordered);
            }
            progress.Enabled = compare.Enabled = search.Enabled = target != null;
            add.Enabled = target != null && target.Game.Globals.InsertError == null;
            clear.Enabled = comparison != null;
            bring.Enabled = comparison != null && rows.Any(r=>r.Differs);
            if (lastBatch!=null && !lastBatch.CanUndo(target.Game.Globals)) lastBatch=null;
            revertBatch.Enabled = lastBatch!=null;
            UpdateBatchCaption();
            legacy.BatchStatus(lastBatch);
            grid.Columns[4].Visible = comparison != null;
            IndexStatus();
            Filter(select);
        }

        void UpdateBatchCaption()
        {
            revertBatch.AccessibleName=revertBatch.Text=Ui.Text(lastBatch==null ? "復原帶入" : lastBatch.UndoText);
            stories.BatchStatus(bring.Enabled,revertBatch.Enabled,revertBatch.Text);
            npcs.BatchStatus(bring.Enabled,revertBatch.Enabled,revertBatch.Text);
        }
        void IndexStatus()
        {
            scan.Enabled = target != null && catalog != null && !scanning;
            refs.Enabled = Current!=null && scan.Enabled;
            // The existing candidate browser is scoped to the two Baldur's Gate catalogs.
            bool candidates=profile!=null && (profile.Id=="BGEE" || profile.Id=="BG2EE");
            discover.Visible=candidates;
            discover.Enabled=candidates && scan.Enabled;
            stories.SourceStatus(scan.Enabled,scanning,index);
            npcs.SourceStatus(scan.Enabled,scanning,index);
            scan.AccessibleName=scan.Text=Ui.Text(scanning ? "查詢中…" : index == null ? "載入腳本索引" : "重掃腳本索引");
        }

        bool InGroup(WorldEntry row, string group)
        {
            if (group == WorldEntry.All) return true;
            if (group == WorldEntry.Starred) return Favorites.Contains(row.Name);
            if (group == WorldEntry.Pending) return row.Changed;
            if (group == WorldEntry.Differences) return comparison != null && row.Differs;
            return row.Category == group || (row.CrossGame && group == "跨代相關");
        }
        readonly List<int> groupCounts=new List<int>();
        void Filter(string select)
        {
            if (select == null && Current != null) select = Current.Name;
            refreshing = true;
            try
            {
                string query = search.Text.Trim();
                string captionQuery = StoryCatalog.Query(query);
                var results = rows.Where(row => row.Matches(query,captionQuery) ||
                    Ui.Caption(row.Caption).IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0).ToList();
                filters.Clear();
                groupCounts.Clear();
                groups.BeginUpdate();
                groups.Items.Clear();
                foreach (string category in WorldEntry.Categories)
                {
                    if (category == WorldEntry.Differences && comparison == null) continue;
                    int count = results.Count(row => InGroup(row,category) && Included(row,category,query));
                    filters.Add(category);
                    groupCounts.Add(count);
                    groups.Items.Add(Ui.Text(category) + "  " + count);
                }
                if (!filters.Contains(filter)) filter = WorldEntry.All;
                groups.SelectedIndex = filters.IndexOf(filter);
                groups.EndUpdate();
                grid.RowCount = 0;
                visible.Clear();
                visible.AddRange(results.Where(row => InGroup(row,filter) && Included(row,filter,query)));
                grid.RowCount = visible.Count;
                if (visible.Count > 0)
                {
                    int at = visible.FindIndex(row => String.Equals(row.Name,select,StringComparison.OrdinalIgnoreCase));
                    if (at < 0 && query.Length > 0)
                        at = visible.FindIndex(row => row.Local != null);
                    grid.CurrentCell = grid.Rows[Math.Max(at,0)].Cells[0];
                }
                UpdateSummary();
            }
            finally { refreshing = false; }
            ShowEntry();
        }
        void UpdateSummary()
        {
                summary.Text = target == null ? Ui.Text("請先選擇存檔。") : Ui.English ?
                    visible.Count+" records · "+rows.Count(r=>r.Changed)+" pending · "+
                    (comparison!=null ? "Read-only comparison: "+otherSlot : index!=null ? "Scripts indexed. Search to include absent variables." :
                    catalog==null ? "Load game data to check sources." : "Search to include known variables.") :
                    "顯示 " + visible.Count + " 筆　待儲存 " + rows.Count(r => r.Changed) + " 筆　" +
                    (comparison != null ? "唯讀對照快照　" + otherSlot :
                     index != null ? "已載入腳本索引。搜尋可查看尚未記錄的變數。" :
                     catalog == null ? "載入遊戲圖鑑後可查看腳本與對話引用。" : "搜尋可查看已知但尚未記錄的變數。");
        }
        static bool Included(WorldEntry row,string group,string query)
        {
            return row.Local != null || row.Compared != null || query.Length > 0 ||
                group == WorldEntry.Starred || group == "跨代相關";
        }
        void DisplayValue(object sender, DataGridViewCellValueEventArgs e)
        {
            if (profile == null || e.RowIndex < 0 || e.RowIndex >= visible.Count) return;
            var row = visible[e.RowIndex];
            switch (e.ColumnIndex)
            {
                case 0: e.Value = (Favorites.Contains(row.Name) ? "★ " : "") + Ui.Caption(row.Caption); break;
                case 1: e.Value = row.Name; break;
                case 2: e.Value = Ui.Text(row.OriginalText); break;
                case 3: e.Value = Ui.Text(row.ValueText); break;
                case 4: e.Value = Ui.Text(row.ComparisonText); break;
            }
        }
        void ShowEntry()
        {
            var row = Current;
            string reason = row == null ? null : row.Local != null ? row.Local.ReadOnlyReason :
                target.Game.Globals.InsertError ?? GlobalVariables.NameError(row.Name) ??
                (row.Compared == null ? null : row.Compared.ReadOnlyReason);
            bool writable = row != null && String.IsNullOrEmpty(reason);
            globalGuide.Enabled=row!=null && pages.TabPages.Contains(storyPage);
            guided.Enabled = row != null && pages.TabPages.Contains(storyPage) &&
                (rules.Any(r=>String.Equals(r.Key,row.Name,StringComparison.OrdinalIgnoreCase)) || npcs.HasRule(row.Name));
            title.Text = Ui.Caption(row == null ? "變數說明" : row.Caption);
            code.Text = row == null ? "" : row.Name;
            values.Text = row == null ? "" : Ui.Text(row.OriginalText) + "  →  " + Ui.Text(row.ValueText);
            detail.Text = row == null ? (target == null ? Ui.Text("請先選擇存檔。") :
                Ui.Message(target.Game.Globals.InsertError) ?? Ui.Text("這個分類沒有符合的紀錄。請更換分類或搜尋條件。")) :
                (comparison != null && !row.Comparable ? Ui.English ? "Comparison unavailable.\r\n" : "無法可靠比較此筆。\r\n" : "") +
                (reason == null ? "" : Ui.Message(reason) + "\r\n") +
                (row.Compared == null || row.Compared.ReadOnlyReason == null ? "" : (Ui.English ? "Source: " : "對照檔：") + Ui.Message(row.Compared.ReadOnlyReason) + "\r\n") +
                (row.Value == null && !row.Changed ? Ui.English ? "Absent from the current save. This differs from 0.\r\n" : "目前槽未記錄此值，與 0 分開顯示。\r\n" : "") + Ui.Detail(row.Detail);
            edit.Enabled = writable;
            edit.AccessibleName=edit.Text=Ui.Text(row != null && row.Value == null ? "指定數值…" : "修改數值…");
            remove.Enabled = writable && row.Value.HasValue;
            undo.Enabled = writable && row.Changed;
            star.Enabled = row != null && reason == null;
            star.AccessibleName=star.Text=Ui.Text(row != null && Favorites.Contains(row.Name) ? "取消收藏" : "收藏");
            refs.Enabled = row != null && !scanning && catalog != null;
        }
        void AfterChange(string name)
        {
            stories.RefreshDraft(name);
            npcs.RefreshDraft(name);
            Rebuild(name);
            if (pages.SelectedTab != legacyPage) RefreshLegacy();
            if (Changed != null) Changed(this,EventArgs.Empty);
        }

        void Delete()
        {
            var before = target;
            var row = Current;
            if (row == null || MessageBox.Show(this,Ui.English ? "Remove "+row.Name+" from the draft? Deletion differs from setting 0. You can undo before saving." : "要從這份草稿移除 " + row.Name +
                " 嗎？刪除與設為 0 不同，儲存前可復原原有紀錄。",Ui.Text("刪除變數"),MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2) != DialogResult.Yes || before != target) return;
            target.Game.Globals.Remove(row.Name);
            AfterChange(row.Name);
        }

        void Edit(WorldEntry row)
        {
            var before = target;
            if (before == null) return;
            using (var dialog = new VariableDialog(row,Font,Ui))
            {
                dialog.ApplyValue = delegate(string name,int value) {
                    if (before != target) throw new InvalidOperationException("目前存檔已切換，請取消後重新選擇。");
                    if (row == null && target.Game.Globals.Find(name) != null)
                        throw new InvalidOperationException("已有同名變數，請從清單修改或復原。");
                    target.Game.Globals.Set(name,value);
                };
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                if (row == null) ResetSearch();
                AfterChange(dialog.VariableName);
            }
        }

        void Compare()
        {
            var before = target;
            using (var picker = new ReadOnlySlotDialog(profile,preferences,target.Target,"比較存檔",Font))
            {
                if (picker.ShowDialog(this) != DialogResult.OK || target != before) return;
                try { SetComparison(picker.SelectedPath); }
                catch (Exception ex) { MessageBox.Show(this,Ui.Message(ex.Message),Ui.Text("無法比較存檔"),MessageBoxButtons.OK,MessageBoxIcon.Warning); }
            }
        }
        internal void SetComparison(string path)
        {
            if (path != null && (target == null || String.Equals(target.Target,Path.GetFullPath(path),StringComparison.OrdinalIgnoreCase)))
                throw new InvalidDataException("請選擇另一份進度。");
            if (path != null && profile.IsKnownOtherRoot(path))
                throw new InvalidDataException("請選擇同一款遊戲的存檔。一代轉二代請用「跨代繼承」。");
            var other = path == null ? null : new SaveSession(path);
            if (other!=comparisonSession)
            {
                discoveryVersion++;
                if (InspectionInvalidated!=null) InspectionInvalidated();
            }
            comparisonSession = other;
            otherSlot = other == null ? null : Path.GetFileName(other.Cloud ? other.Target : Path.GetDirectoryName(other.Target));
            inspected = null;
            RefreshGuidedViews();
            ResetSearch();
            if (other != null) filter = WorldEntry.Differences;
            Rebuild(null);
        }

        void BringDifferences()
        {
            var before = target;
            var source = comparisonSession;
            if (before == null || source == null) return;
            string category = pages.SelectedTab == storyPage ? "劇情與人物" :
                pages.SelectedTab == npcPage ? "NPC 死亡紀錄" : "全部差異";
            using (var dialog = new ComparisonDialog(Font,before,source,rows,rules,category,FocusedVariable(),Ui))
            {
                dialog.Commit = delegate(ComparisonBatch batch) {
                    if (before != target || source != comparisonSession) return "目前槽或對照槽已切換，請重新比較。";
                    return batch.Apply(before,source);
                };
                if (dialog.ShowDialog(this)!=DialogResult.OK || dialog.Applied==null || before!=target) return;
                lastBatch=dialog.Applied;
                AfterChange(null);
            }
        }
        void UndoBatch()
        {
            if (target==null || lastBatch==null || !lastBatch.Undo(target.Game.Globals)) return;
            lastBatch=null;
            if (pages.SelectedTab == legacyPage) RefreshLegacy();
            AfterChange(null);
        }
        string FocusedVariable()
        {
            if (pages.SelectedTab == npcPage) return npcs.SelectedKey;
            if (pages.SelectedTab == storyPage) return stories.SelectedKey;
            return Current == null ? null : Current.Name;
        }
        async Task<bool> ScanIndex(IWin32Window owner,Func<bool> active,Action<WorldReferences> preview=null)
        {
            var resources=catalog;
            if (pendingIndex==null)
            {
                scanTicket++;
                index=null;
                pendingIndex=Task.Run(()=>WorldReferences.Load(resources.Root,resources.Language));
                if (preview==null) Rebuild(null);
                else IndexStatus();
            }
            // The progress dialog may join a scan started on the main page.
            int ticket=scanTicket;
            var pending=pendingIndex;
            string error=null;
            WorldReferences result=null;
            try
            {
                result=await pending;
                if (!result.Readable) error=result.LocalizedWarning(Ui);
            }
            catch (Exception ex) { error=ex.Message; }
            if (IsDisposed || ticket!=scanTicket || resources!=catalog) return false;
            bool refresh=pendingIndex==pending;
            if (refresh) pendingIndex=null;
            // A discovery scan must not add rows or select a candidate in the editable list.
            // Another caller can still explicitly request the regular index during this scan.
            if (error==null && preview==null && index!=result)
            {
                index=result;
                refresh=true;
            }
            if (refresh)
            {
                if (preview==null) Rebuild(null);
                else IndexStatus();
            }
            if (!active()) return false;
            if (error==null)
            {
                if(preview!=null) preview(result);
                return true;
            }
            MessageBox.Show(owner,Ui.Message(error),Ui.Text("無法讀取腳本索引"),MessageBoxButtons.OK,MessageBoxIcon.Warning);
            return false;
        }
        async void Discover()
        {
            if (!discover.Enabled || !discover.Visible || InspectionInvalidated!=null) return;
            int version=++discoveryVersion;
            Func<bool> active=()=>!IsDisposed && Visible && discoveryVersion==version && InspectionInvalidated==null;
            var snapshot=index;
            if (snapshot==null && !await ScanIndex(this,active,result=>snapshot=result)) return;
            if (!active()) return;
            using(var dialog=new StoryDiscovery(Font,profile.Id,catalog,snapshot,target.Game.Globals,Ui))
                Inspect(dialog,this);
        }
        async void LoadIndex(bool showSources)
        {
            string selected = FocusedVariable();
            var page = pages.SelectedTab;
            var before = target;
            var source = comparisonSession;
            var resources = catalog;
            if (scanning || resources == null || (showSources && selected == null)) return;
            if ((index==null || !showSources) && !await ScanIndex(this,()=>Visible && InspectionInvalidated==null && target==before &&
                pages.SelectedTab==page && (!showSources || (source==comparisonSession && FocusedVariable()==selected)))) return;
            if (!Visible || target != before || pages.SelectedTab != page) return;
            if (!showSources)
            {
                if (index.Incomplete) MessageBox.Show(this,index.LocalizedWarning(Ui),Ui.Text("部分資源無法讀取"));
                return;
            }
            if (FocusedVariable() != selected || source!=comparisonSession) return;
            GoToRecord(ShowReferences(this,selected));
        }

        async void SearchDialogue()
        {
            var page=pages.SelectedTab;
            var before=target;
            var source=comparisonSession;
            var resources=catalog;
            if (scanning || resources==null || before==null) return;
            Func<bool> active=()=>!IsDisposed && Visible && InspectionInvalidated==null && target==before &&
                pages.SelectedTab==page && source==comparisonSession && catalog==resources;
            if(index==null && !await ScanIndex(this,active)) return;
            if(active()) GoToRecord(ShowReferences(this,null,true));
        }

        string ShowReferences(IWin32Window owner,string selected,bool searchDialogue=false)
        {
            var before=target;
            var source=comparisonSession;
            var currentIndex=index;
            if (before==null || currentIndex==null || (!searchDialogue && String.IsNullOrWhiteSpace(selected))) return null;
            var byName=ReferenceResult.Index(rows);
            Func<string,WorldEntry> lookup=key=>{
                WorldEntry entry;
                if (byName.TryGetValue(key,out entry)) return entry;
                // An indirect Dead() check need not have a GLOBAL row or a direct reference.
                return new WorldEntry(key,before.Game.Globals.Find(key),
                    source==null ? null : source.Game.Globals.Find(key),rules.Length!=0 && profile.Id!="IWDEE",catalog);
            };
            string slot=Path.GetFileName(before.Cloud ? before.Target : Path.GetDirectoryName(before.Target));
            var game=profile;
            Func<bool> current=()=>before==target && source==comparisonSession && currentIndex==index && game==profile;
            Func<Form,ReferenceSection,StoryRule,string> edit=(window,section,rule)=>{
                if (!current()) return null;
                using (var plan=new RelatedDialog(Font,rule,FindRule,before.Game.Globals,
                    source==null ? null : source.Game.Globals,slot,section:section,language:Ui))
                {
                    plan.Commit=batch=>current() && plan.DialogResult!=DialogResult.Cancel ?
                        batch.ApplyRelated(before) : "存檔或索引已切換，請重新查閱條件。";
                    if (Inspect(plan,window)!=DialogResult.OK || plan.Applied==null || !current()) return null;
                    lastBatch=plan.Applied;
                    AfterChange(plan.SelectedName);
                    return plan.SelectedName;
                }
            };
            if(searchDialogue)
            {
                using(var searchDialog=new DialogueSearchDialog(Font,currentIndex,catalog,slot,Ui))
                {
                    searchDialog.Open=route=>{
                        if(!current()) return null;
                        var branches=currentIndex.DialogueState(route.Source,route.State);
                        if(!branches.Contains(route)) return null;
                        using(var view=new DialogueDialog(Font,branches,null,lookup,slot,otherSlot,FindRule,edit,catalog,currentIndex,before.Game.Globals,route,Ui))
                            return Inspect(view,searchDialog)==DialogResult.OK && current() ? view.SelectedName : null;
                    };
                    return Inspect(searchDialog,owner)==DialogResult.OK && current() ? searchDialog.SelectedName : null;
                }
            }
            using (var dialog=new ReferenceDialog(Font,currentIndex,lookup(selected),slot,otherSlot,lookup,Inspect,FindRule,edit,catalog,before.Game.Globals,Ui,
                game.Id=="IWDEE" ? new IwdProgress(before,currentIndex,catalog) : null))
            {
                dialog.StillCurrent=current;
                return Inspect(dialog,owner)==DialogResult.OK && current() ? dialog.SelectedName : null;
            }
        }
    }
}
