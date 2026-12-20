using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace ThreeRealms
{
    // Arguments: IWDEE installation and disposable GAM fixture. Never commit a session.
    internal static class IwdWorldChecks
    {
        static void Need(bool ok,string message)
        {
            if(!ok) throw new InvalidDataException(message);
        }

        static T Get<T>(Control parent,string name) where T:Control
        {
            return parent.Controls.Find(name,true).OfType<T>().Single();
        }

        static void English(string text)
        {
            Need(text.Length!=0 && !Regex.IsMatch(text,@"[\u3400-\u9fff]"),"Unexpected translation: "+text);
        }

        [STAThread]
        static int Main(string[] args)
        {
            try
            {
                var before=File.ReadAllBytes(args[1]);
                var slot=new SaveSession(args[1]);
                var game=GameProfile.All.Single(g=>g.Id=="IWDEE");
                var catalog=ResourceCatalog.Open(args[0],"en_US");
                var index=WorldReferences.Load(args[0],"en_US");
                var settings=new Preferences();
                using(var host=new Form {ClientSize=new Size(1130,700),ShowInTaskbar=false})
                using(var world=new WorldStateView(settings) {Dock=DockStyle.Fill})
                {
                    host.Controls.Add(world);
                    host.Show();
                    world.SetContext(game,slot,catalog);
                    var pages=Get<TabControl>(world,"WorldPages");
                    Need(pages.TabCount==3,"Missing IWDEE stories and NPCs or BG legacy page present");
                    Need(!Get<Button>(world,"DiscoverStories").Enabled,"BG candidate discovery enabled for IWDEE");
                    var flows=QuestFlow.For(game.Id);
                    var rules=StoryCatalog.Story(game.Id).ToArray();
                    var roster=StoryCatalog.Npcs(game.Id,slot.Game,catalog,null).ToArray();
                    var bios=NpcPortrait.For(game.Id);
                    var people=NpcHistory.PeopleByEvent(roster,bios);
                    var local=slot.Game.Globals;
                    Need(roster.Length==bios.Length && roster.All(p=>p.GuideOnly),"Unexpected editable or missing people");
                    foreach(string prefix in new[]{"Story","Npc"})
                    {
                        pages.SelectedIndex=prefix=="Story" ? 1 : 2;
                        var list=Get<DataGridView>(world,prefix+"List");
                        Need(list.RowCount==(prefix=="Story" ? rules.Length : bios.Length),"Roster "+prefix);
                        foreach(string suffix in new[]{"Apply","Raw","Choice","Undo","Bring"})
                            Need(!Get<Control>(world,prefix+suffix).Enabled,"Writable "+prefix+suffix);
                    }
                    foreach(var ui in new[]{new UiLanguage(),new UiLanguage("en")})
                    {
                        foreach(string script in new[]{"LARREL","HJOLLDER","HOBART"})
                        {
                            var bio=bios.Single(p=>p.Script==script);
                            using(var profile=new NpcProfileDialog(host.Font,game.Id,roster,rules,StoryCatalog.Death+script,
                                "fixture",null,local,null,true,null,ui))
                            {
                                profile.Show(host);
                                Need(Get<Button>(profile,"ProfileRelations").Enabled,"Sourced IWDEE relationship map disabled for "+script);
                                foreach(string q in new[]{script,bio.EnglishAlias,bio.Title})
                                {
                                    Get<TextBox>(profile,"ProfileSearch").Text=q;
                                    Need(Get<TextBox>(profile,"ProfileSummary").Text==ui.Text(bio.Summary),"Missing bio "+q);
                                }
                                Need(Get<Button>(profile,"ProfileAllFlows").Enabled && bio.Keys.All(k=>people[k].Contains(script)),"NPC links "+script);
                            }
                        }
                        using(var map=new QuestFlowDialog(host.Font,game.Id,flows,rules,"Caravan_Quest","fixture",null,local,null,
                            true,index,people,null,null,ui))
                        {
                            map.Show(host);
                            var books=Get<ComboBox>(map,"FlowBook");
                            Need(books.Items.Count==4 && !Get<Button>(map,"FlowPlan").Enabled,"Campaign selector or write preview");
                            int n=0;
                            foreach(var book in new[]{QuestBook.Main,QuestBook.Expansion,QuestBook.Trials})
                            {
                                books.SelectedIndex=++n;
                                var list=Get<ListBox>(map,"FlowList").Items.Cast<QuestFlow>();
                                Need(list.SequenceEqual(flows.Where(f=>f.Book==book)) && list.Any(),"Mixed "+book);
                                if(ui.English) English(Get<TextBox>(map,"FlowDetail").Text);
                            }
                        }
                    }
                    RoundTrip(world,settings.Ui);
                    RelationRoundTrip(world,settings.Ui,"Know_Luremaster","HOBART","GBARD","Trials of the Luremaster",
                        "聽北門幽魂出題","Hear the ghost's challenge at the north gate","四座塔","DHOBART.DLG",2);
                    RelationRoundTrip(world,settings.Ui,"DAMIEN_QUEST","DAMIEN","GASPAR","Icewind Dale",
                        "把找回的魚交給達米恩","Give Damien his fish back","加斯帕","DDAMIEN.DLG",2);
                    RelationRoundTrip(world,settings.Ui,"Know_Emmerich","DIGBY","EMMERICH","Heart of Winter",
                        "問迪格比為何抱怨埃瑪奇","Ask why Digby complains about Emmerich","在森林設陷阱","DDIGBY.DLG",1);
                    RelationRoundTrip(world,settings.Ui,"CDPelts","ORRICK","CONLAN","Icewind Dale",
                        "委託製作雪猿皮甲","Commission the yeti hide armor","10 張雪猿皮","DORRICK.DLG",1);
                    RelationRoundTrip(world,settings.Ui,"AR9711_visited","ADRAN","SHELHAI","Trials of the Luremaster",
                        "抵達王座廳的最終試煉場地","Arrival in the throne room of the final trial","最後一批幽靈","AR9711.BCS",1);
                    var histories=NpcHistory.For(roster,rules,bios,local,null);
                    using(var shared=new NpcRelationDialog(host.Font,game.Id,"LARREL",histories,rules,local,null,
                        "fixture",null,()=>true,"HearstoneGiven",new UiLanguage()))
                    {
                        shared.Show(host);
                        var record=Get<ComboBox>(shared,"RelationRecord");
                        Need(record.Text.StartsWith("HearstoneGiven"),"Shared relationship replaced the selected record");
                        Get<ComboBox>(shared,"UiLanguage").SelectedIndex=1;
                        Get<Button>(shared,"RelationPivot").PerformClick();
                        Need(record.Text.StartsWith("HearstoneGiven"),"Shared record lost on language change or pivot");
                        Need(Get<ComboBox>(shared,"RelationNode").Text.Contains("quest node"),"Related nodes mislabeled as evidence");
                    }
                    using(var empty=new NpcRelationDialog(host.Font,game.Id,"HARALD",histories,rules,local,null,
                        "fixture",null,()=>true,null,new UiLanguage("en")))
                    {
                        Need(Get<ComboBox>(empty,"RelationTarget").Items.Count==0 &&
                            !Get<Button>(empty,"RelationBiography").Enabled && !Get<Button>(empty,"RelationFlow").Enabled &&
                            Get<TextBox>(empty,"RelationDetail").Text.Contains("No sourced relationships"),"Empty relation view was actionable");
                    }
                    var larrel=histories.Single(p=>p.Script=="LARREL");
                    var arundel=histories.Single(p=>p.Script=="KUARUND");
                    var referral=rules.Single(r=>r.Key=="Severed_Hand_Reveal");
                    string extension=larrel.Association(referral,s=>s);
                    Need(larrel.Records.Contains(referral) && extension.Contains("劇情頁相關紀錄") &&
                        !extension.Contains("DLARREL.DLG") && arundel.Association(referral,s=>s).Contains("DARUNDEL.DLG"),
                        "The relationship took ownership of the original dialogue");
                    Need(!local.HasChanges,"Navigation changed the fixture");
                    var hobart=bios.Single(p=>p.Script=="HOBART");
                    foreach(string other in new[]{"HOGGLE","RAKSHASA"})
                        Need(catalog.CreatureNames(other).Contains("Hobart Stubbletoes") &&
                            hobart.Summary.Contains(other) && new UiLanguage("en").Text(hobart.Summary).Contains(other) &&
                            !people["Hobart_Told"].Contains(other),"Shared name obscures a distinct ID "+other);
                    CheckAction(host,slot,flows,rules,index,catalog,"HJOLLDER_QUEST",10,"Looked_Mirror");
                    CheckAction(host,slot,flows,rules,index,catalog,"Caravan_Quest",2,"Caravan_Quest");
                    CheckAction(host,slot,flows,rules,index,catalog,"MASTER_QUEST",2,"Know_Luremaster");
                    CheckAction(host,slot,flows,rules,index,catalog,"AR9717_visited",1,"MASTER_QUEST");
                    CheckAction(host,slot,flows,rules,index,catalog,"AR9801_visited",1,"MASTER_QUEST");
                    CheckGuide(host,slot,flows,rules,index,catalog);
                    var english=new UiLanguage("en");
                    var bad=(byte[])before.Clone();
                    int offset=BitConverter.ToInt32(bad,0x38);
                    var rule=rules.First(r=>r.Key=="BEORN_QUEST");
                    foreach(int i in new[]{0,1})
                    {
                        int row=offset+i*GlobalVariables.RowSize;
                        Array.Clear(bad,row,32);
                        System.Text.Encoding.ASCII.GetBytes(rule.Key).CopyTo(bad,row);
                        bad[row+0x20]=2;
                        English(english.Compare(rule,SaveData.Parse(bad).Globals,null));
                    }
                    local.Revert("BEORN_QUEST");
                    world.SetContext(GameProfile.All.Single(g=>g.Id=="BGEE"),slot,null);
                    Need(pages.TabCount==4 && !Get<StoryView>(world,"StoryView").HasRule("MASTER_QUEST"),"IWDEE leaked to BG");
                    world.SetContext(game,null,null);
                    Need(pages.TabCount==1 && !local.HasChanges,"Stale tabs or unexpected draft");
                }
                Need(before.SequenceEqual(File.ReadAllBytes(args[1])),"GAM changed");
                Console.WriteLine("PASS IWDEE world, three campaigns, bilingual NPCs, maps, diagnosis, guides and unchanged fixture");
                return 0;
            }
            catch(Exception ex) {Console.Error.WriteLine(ex);return 1;}
        }

        static void RoundTrip(WorldStateView world,UiLanguage ui)
        {
            Exception failure=null;
            int stage=0;
            QuestStep selected=null;
            var deadline=DateTime.UtcNow.AddSeconds(25);
            using(var timer=new Timer {Interval=50})
            {
                timer.Tick+=delegate {
                    var form=Application.OpenForms.Cast<Form>().LastOrDefault(f=>f.Visible && f.Modal);
                    try
                    {
                        Need(DateTime.UtcNow<deadline,"Timed out at modal "+stage);
                        if(form==null) return;
                        if(stage==0)
                        {
                            Get<TextBox>(form,"ProfileSearch").Text="Hobart Stubbletoes";
                            Need(Get<TextBox>(form,"ProfileId").Text=="SPRITE_IS_DEADHOBART","Wrong identity");
                            stage++;
                            Get<Button>(form,"ProfileAllFlows").PerformClick();
                        }
                        else if(stage==1)
                        {
                            var map=(QuestFlowDialog)form;
                            Need(Get<TextBox>(map,"FlowSearch").Text=="@HOBART","Lost actor");
                            Get<ComboBox>(map,"FlowBook").SelectedIndex=3;
                            Get<Button>(map,"FlowNextHit").PerformClick();
                            selected=map.Selection;
                            Need(selected!=null && selected.Parent>0,"No nested step");
                            Get<ComboBox>(map,"UiLanguage").SelectedIndex=1;
                            Need(ui.English && map.Selection==selected,"Language lost the selection");
                            English(Get<TextBox>(map,"FlowDetail").Text);
                            stage++;
                            Get<Button>(map,"FlowPeople").PerformClick();
                        }
                        else if(stage==2)
                        {
                            Need(Get<TextBox>(form,"ProfileKey").Text==selected.Key,"Profile lost the event");
                            stage++;
                            Get<Button>(form,"ProfileAllFlows").PerformClick();
                        }
                        else
                        {
                            Need(((QuestFlowDialog)form).Selection==selected && Get<ComboBox>(form,"FlowBook").SelectedIndex==3,
                                "Lost the exact Trials step");
                            timer.Stop();
                            stage++;
                            Get<Button>(form,"CloseFlow").PerformClick();
                        }
                    }
                    catch(Exception ex)
                    {
                        failure=ex;
                        timer.Stop();
                        if(form!=null) form.DialogResult=DialogResult.Cancel;
                    }
                };
                timer.Start();
                Get<Button>(world,"NpcProfile").PerformClick();
            }
            if(failure!=null) throw failure;
            Need(stage==4,"Profile or map did not open");
            Console.WriteLine("PASS @HOBART -> Trials -> "+selected.Key+" -> profile -> same step across languages");
        }

        static void Choose(Form form,string name,string text)
        {
            var list=Get<ComboBox>(form,name);
            var choice=list.Items.Cast<object>().Single(p=>p.ToString().Contains(text));
            list.SelectedItem=choice;
        }

        static void RelationRoundTrip(WorldStateView world,UiLanguage ui,string key,string first,string other,string book,
            string chinese,string picked,string hint,string expectedSource,int value)
        {
            Exception failure=null;
            int stage=0;
            var deadline=DateTime.UtcNow.AddSeconds(25);
            using(var timer=new Timer {Interval=50})
            {
                timer.Tick+=delegate {
                    var form=Application.OpenForms.Cast<Form>().LastOrDefault(f=>f.Visible && f.Modal);
                    try
                    {
                        Need(DateTime.UtcNow<deadline,"Timed out at relation modal "+stage);
                        if(form==null) return;
                        switch(stage++)
                        {
                            case 0:
                                Get<ComboBox>(form,"UiLanguage").SelectedIndex=0;
                                Get<TextBox>(form,"ProfileSearch").Text=first;
                                var records=Get<DataGridView>(form,"ProfileRecords");
                                var record=records.Rows.Cast<DataGridViewRow>().SingleOrDefault(r=>(string)r.Tag==key);
                                Need(record!=null,"Missing profile record "+first+" / "+key);
                                records.CurrentCell=record.Cells[0];
                                Get<Button>(form,"ProfileRelations").PerformClick();
                                break;
                            case 1:
                                Need(form is NpcRelationDialog && Get<ComboBox>(form,"RelationTarget").Text.Contains(other) &&
                                    Get<ComboBox>(form,"RelationRecord").Text.Contains(key),"Profile did not select the relevant pairing");
                                Choose(form,"RelationNode",chinese);
                                var source=Get<ComboBox>(form,"RelationNode");
                                int node=source.SelectedIndex;
                                Need(Get<Label>(form,"RelationHint").Text.Contains(hint),"Missing actionable Chinese hint "+key);
                                Get<ComboBox>(form,"UiLanguage").SelectedIndex=1;
                                Need(ui.English && source.SelectedIndex==node && source.Text.Contains(book) &&
                                    Get<ComboBox>(form,"RelationCenter").Text.Contains(first) &&
                                    Get<ComboBox>(form,"RelationRecord").Text.Contains(key),"Language switch reset a relationship selection");
                                English(Get<TextBox>(form,"RelationDetail").Text);
                                English(Get<Label>(form,"RelationHint").Text);
                                Get<Button>(form,"RelationPivot").PerformClick();
                                Need(Get<ComboBox>(form,"RelationCenter").Text.Contains(other) && source.SelectedIndex==node &&
                                    Get<ComboBox>(form,"RelationTarget").Text.Contains(first),"Pivot dropped the relationship or source");
                                Get<Button>(form,"RelationPivot").PerformClick();
                                Get<Button>(form,"RelationBiography").PerformClick();
                                break;
                            case 2:
                                Need(Get<TextBox>(form,"ProfileId").Text==StoryCatalog.Death+other &&
                                    Get<TextBox>(form,"ProfileKey").Text==key,"Other profile lost the related record");
                                Get<Button>(form,"ProfileRelations").PerformClick();
                                break;
                            case 3:
                                Need(Get<ComboBox>(form,"RelationTarget").Text.Contains(first) &&
                                    Get<ComboBox>(form,"RelationNode").Text.Contains(picked),
                                    "Reverse profile lost the person or exact source");
                                Choose(form,"RelationNode",first=="HOBART" ? expectedSource : picked);
                                Get<Button>(form,"RelationFlow").PerformClick();
                                break;
                            case 4:
                                var flow=(QuestFlowDialog)form;
                                Need(flow.Selection!=null && flow.Selection.Key==key && flow.Selection.Source==expectedSource &&
                                    flow.Selection.Value==value,"Relation opened the wrong event branch "+key);
                                if(key=="Know_Emmerich") Need(flow.Selection.Reply==3,"Digby's reply was lost");
                                if(key=="CDPelts") Need(flow.Selection.Reply==6,"Another commission was selected");
                                Get<Button>(form,"FlowPeople").PerformClick();
                                break;
                            default:
                                Need(Get<TextBox>(form,"ProfileId").Text==StoryCatalog.Death+other &&
                                    Get<TextBox>(form,"ProfileKey").Text==key,"Event did not return to the selected person and record");
                                timer.Stop();
                                Get<Button>(form,"CloseProfile").PerformClick();
                                break;
                        }
                    }
                    catch(Exception error)
                    {
                        failure=error;
                        timer.Stop();
                        foreach(var modal in Application.OpenForms.Cast<Form>().Where(f=>f.Visible && f.Modal).Reverse().ToArray()) modal.Close();
                    }
                };
                timer.Start();
                Get<Button>(world,"NpcProfile").PerformClick();
            }
            if(failure!=null) throw failure;
            Need(stage==6,"Incomplete relationship navigation at "+stage);
            Console.WriteLine("PASS "+first+" -> "+other+" -> "+expectedSource+" -> "+other+", including language and graph pivot");
        }

        static void CheckAction(Form host,SaveSession slot,QuestFlow[] flows,StoryRule[] rules,WorldReferences index,
            ResourceCatalog catalog,string key,int value,string later)
        {
            var local=slot.Game.Globals;
            Need(local.Find(key)==null && local.Find(later)==null,"Use a neutral fixture");
            local.Set(key,value);
            var flow=flows.First(f=>f.Steps.Any(s=>s.Key==key && s.Value==value));
            var step=flow.Steps.First(s=>s.Key==key && s.Value==value);
            var next=flow.Steps.First(s=>s.Parent==Array.IndexOf(flow.Steps,step)+1 && s.Key==later);
            foreach(var ui in new[]{new UiLanguage(),new UiLanguage("en")})
            using(var guide=new QuestGuideDialog(host.Font,flows,flow,step,index,"fixture",null,local,null,
                k=>new WorldEntry(k,local.Find(k),null,false,catalog),k=>rules.First(r=>r.Key==k),catalog,ui,()=>true))
            {
                guide.Show(host);
                var detail=Get<TextBox>(guide,"GuideDetail").Text;
                if(ui.English) English(detail);
                int action=detail.IndexOf(ui.Text(step.Note),StringComparison.Ordinal);
                Need(action>=0 && action<detail.IndexOf(ui.Text(next.Note),StringComparison.Ordinal),
                    "Skipped present action "+key+"="+value);
            }
            local.Revert(key);
        }

        static void CheckGuide(Form host,SaveSession slot,QuestFlow[] flows,StoryRule[] rules,WorldReferences index,ResourceCatalog catalog)
        {
            var local=slot.Game.Globals;
            Func<string,WorldEntry> lookup=k=>new WorldEntry(k,local.Find(k),null,false,catalog);
            Func<string,StoryRule> find=k=>rules.FirstOrDefault(r=>String.Equals(r.Key,k,StringComparison.OrdinalIgnoreCase));
            var flow=flows.Single(f=>f.Steps.Any(s=>s.Key=="BEORN_QUEST"));
            var step=flow.Steps.Single(s=>s.Key=="BEORN_QUEST" && s.Value==5);
            Need(local.Find(step.Key)==null,"Use a fixture without BEORN_QUEST");
            using(var refs=new ReferenceDialog(host.Font,index,lookup(step.Key),"fixture",null,lookup,
                (window,owner)=>DialogResult.Cancel,find,null,catalog,local,new UiLanguage("en")))
            {
                refs.Show(host);
                English(refs.Text);
                English(Get<TextBox>(refs,"ReferenceLimits").Text);
                var list=Get<DataGridView>(refs,"ReferenceList");
                foreach(DataGridViewColumn column in list.Columns) English(column.HeaderText);
                var filter=Get<ComboBox>(refs,"ReferenceResult");
                filter.SelectedIndex=filter.Items.IndexOf("可查對話分支");
                Need(list.RowCount>0 && list.Rows.Cast<DataGridViewRow>().All(r=>((string)r.Cells[1].Value).EndsWith(".DLG")),
                    "Localized dialogue filter");
                filter.SelectedIndex=0;
                Get<TextBox>(refs,"ReferenceSearch").Text="Set value to 3";
                Need(list.RowCount==4,"Expected all four writers of stage 3");
            }
            foreach(int? value in new int?[]{null,3,4,5})
            {
                if(value.HasValue) local.Set(step.Key,value.Value);
                using(var report=new BranchDiagnosis(host.Font,index,step.Key,step.Source,step.Value,null,"Defend the village",
                    "fixture",null,lookup,find,new UiLanguage("en")))
                {
                    report.Show(host);
                    var grid=Get<DataGridView>(report,"DiagnosisRows");
                    var summary=Get<Label>(report,"DiagnosisSummary").Text;
                    English(summary);
                    English(Get<TextBox>(report,"DiagnosisDetail").Text);
                    English(Get<TextBox>(report,"DiagnosisActions").Text);
                    var row=grid.Rows.Cast<DataGridViewRow>().Single(r=>(string)r.Tag==step.Key);
                    Need(((string)row.Cells[3].Value).StartsWith(value==null ? "Unknown" : value==4 ? "Met" : "Not met") &&
                        ((string)row.Cells[2].Value).StartsWith("Unknown"),"Saved and draft conditions conflated");
                    Need(grid.Rows.Cast<DataGridViewRow>().Any(r=>(string)r.Tag=="8004_HULKS_DEAD" &&
                        ((string)r.Cells[3].Value).StartsWith("Unknown")),"Missing condition assumed true");
                }
                foreach(var ui in new[]{new UiLanguage(),new UiLanguage("en")})
                using(var guide=new QuestGuideDialog(host.Font,flows,flow,step,index,"fixture",null,local,null,lookup,find,catalog,ui,()=>true))
                {
                    guide.Show(host);
                    string detail=Get<TextBox>(guide,"GuideDetail").Text;
                    if(ui.English) English(detail);
                    Need(detail.Contains(ui.Text(step.Note)),"Selected guidance");
                    if(value==null) Need(detail.Contains(ui.English ? "do not count as 0" : "不當作 0"),"Absent treated as zero");
                    if(value==3) Need(detail.Contains("AR8001.BCS") && detail.Contains("AR8005.BCS") &&
                        detail.Contains("AR8011.BCS") && detail.Contains("LDGUELL2.BCS"),"Missing alternatives");
                    if(value==4 || value==5)
                    {
                        var next=flow.Steps.Single(s=>s.Value==value+1);
                        Need(detail.StartsWith(ui.English ? "Next check" : "下一步核對") && detail.Contains(ui.Text(next.Note)),
                            "Lead with a concrete next action for the current draft "+value);
                    }
                }
            }
            foreach(var ui in new[]{new UiLanguage(),new UiLanguage("en")})
            using(var unavailable=new BranchDiagnosis(host.Font,index,"CDPelts","DORRICK.DLG",1,null,"Pelts",
                "fixture",null,lookup,find,ui,null,9999))
            {
                Need(Get<Label>(unavailable,"DiagnosisSummary").Text.Contains(ui.English ? "Unknown" : "無法判定") &&
                    Get<ComboBox>(unavailable,"DiagnosisLocations").Items.Count==0,
                    "A missing pelt reply must not select another commission");
            }
            using(var missing=new BranchDiagnosis(host.Font,index,step.Key,"UNKNOWN.BCS",5,null,"Unknown source",
                "fixture",null,lookup,find,new UiLanguage("en")))
                Need(Get<Label>(missing,"DiagnosisSummary").Text.Contains("Unknown"),"Missing source treated as complete");
        }
    }
}
