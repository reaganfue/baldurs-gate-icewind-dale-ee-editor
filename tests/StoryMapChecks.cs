using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal static class StoryMapChecks
    {
        static void Need(bool ok,string message) { if(!ok) throw new InvalidDataException(message); }
        static T Get<T>(Control root,string name) where T:Control
        {
            var item=root.Controls.Find(name,true).OfType<T>().SingleOrDefault();
            Need(item!=null,"Missing "+name);
            return item;
        }
        static Button Btn(Control root,string name) { return Get<Button>(root,name); }
        static TextBox Box(Control root,string name) { return Get<TextBox>(root,name); }
        static void Inspect(Form owner,string button,string expected,Action<Form> check)
        {
            Exception failure=null;
            bool seen=false;
            var trigger=Btn(owner,button);
            Need(trigger.Visible && trigger.Enabled,"Unavailable "+button);
            using(var timer=new Timer {Interval=40})
            {
                timer.Tick+=delegate {
                    var form=Application.OpenForms.Cast<Form>().LastOrDefault(f=>f.Modal && f.Visible && f!=owner);
                    if(form==null) return;
                    timer.Stop();
                    seen=true;
                    try { Need(form.Name==expected,"Unexpected "+form.Name); check(form); }
                    catch(Exception error) {failure=error;}
                    finally {if(form.Visible) form.Close();}
                };
                timer.Start();
                trigger.PerformClick();
            }
            if(failure!=null) throw failure;
            Need(seen,"Did not open "+expected);
        }
        static void Picture(Form form,string root,string name)
        {
            Application.DoEvents();
            using(var image=new Bitmap(form.Width,form.Height))
            {
                form.DrawToBitmap(image,new Rectangle(Point.Empty,form.Size));
                image.Save(Path.Combine(root,name+".png"));
            }
        }
        static string Fixture(string root,string slot,byte[] bytes)
        {
            var path=Path.Combine(Directory.CreateDirectory(Path.Combine(root,slot)).FullName,"BALDUR.GAM");
            File.WriteAllBytes(path,bytes);
            return path;
        }
        const string Counter="DRIZZTGNOLLS", Help="HELPDRIZZT";
        static void CheckTripOptions(Form form,string script,string root)
        {
            var jump=Btn(form,"FlowOtherBook");
            var map=(QuestFlowDialog)form;
            var scope=Get<ComboBox>(form,"FlowScope");
            var book=Get<ComboBox>(form,"FlowBook");
            var status=Get<Label>(form,"FlowStatus");
            var query=Box(form,"FlowSearch");
            Need(jump.Visible && jump.Enabled && jump.BackColor!=jump.Parent.BackColor &&
                jump.BackColor.GetBrightness()>jump.ForeColor.GetBrightness() &&
                TextRenderer.MeasureText(jump.Text,form.Font).Width<jump.Width &&
                TextRenderer.MeasureText(status.Text,form.Font,new Size(status.Width,Int32.MaxValue),
                    TextFormatFlags.WordBreak).Height<=status.Height,"Unreadable jump or warning at minimum size");
            book.SelectedIndex=0;
            var start=map.Selection;
            jump.PerformClick();
            Need(book.SelectedIndex==2 && jump.Text=="回原分支","Cannot cross from all books");
            scope.SelectedIndex=2;
            Need(jump.Visible && jump.Enabled && jump.Text=="回原分支","Return hidden after changing scope");
            jump.PerformClick();
            Need(book.SelectedIndex==0 && scope.SelectedIndex==0 && map.Selection==start,"Return lost original filter");
            book.SelectedIndex=2;
            var expansion=map.Selection;
            Need(jump.Visible && jump.Text.Contains("本篇"),"No main campaign shortcut");
            jump.PerformClick();
            Need(book.SelectedIndex==1 && jump.Text=="回原分支","Reverse trip failed");
            jump.PerformClick();
            Need(book.SelectedIndex==2 && map.Selection==expansion,"Wrong expansion step on return");
            jump.PerformClick();
            query.Text=script;
            Need(!jump.Visible,"Old return shown after leaving exact NPC query");
            query.Text="@"+script;
            Need(jump.Visible && jump.Text!="回原分支","Old bookmark reused after A-B-A search");
            scope.SelectedIndex=2;
            Need(!jump.Visible,"No matching draft should not offer cross-book navigation");
            scope.SelectedIndex=0;
            book.SelectedIndex=1;
            Picture(form,root,"Main"+script);
            if(script=="DORN")
            {
                var chart=Get<Panel>(form,"FlowChart");
                for(int i=0;i<100 && map.Selection.Title!="多恩不服";i++) Btn(form,"FlowNextHit").PerformClick();
                Need(map.Selection.Title=="多恩不服","Missing duel");
                var prior=map.Selection;
                chart.AutoScrollPosition=new Point(0,52);
                form.Update();
                int offset=chart.AutoScrollPosition.Y;
                var node=chart.Controls.OfType<Button>().Single(b=>b.AccessibleName.Contains("多恩不服"));
                Need(offset<0 && chart.ClientRectangle.Contains(node.Bounds),"Fixture needs scrolled, visible selection");
                jump.PerformClick();
                jump.PerformClick();
                Need(map.Selection==prior && chart.AutoScrollPosition.Y==offset,
                    "Lost duel viewport "+offset+" -> "+chart.AutoScrollPosition.Y);
                Picture(form,root,"DornDuelReturn");
                Console.WriteLine("PASS visible duel and reading position "+offset);
            }
            Console.WriteLine("PASS cross-book options, scope, exact filter, return, reverse and minimum window "+script);
        }
        static void RoundTrip(Form form,string script,string root,bool shortcut)
        {
            var map=(QuestFlowDialog)form;
            var book=Get<ComboBox>(form,"FlowBook");
            var list=Get<ListBox>(form,"FlowList");
            var next=Btn(form,"FlowNextHit");
            var jump=shortcut ? Btn(form,"FlowOtherBook") : null;
            var origin=map.Selection;
            var route=list.SelectedItem;
            string hit=Get<Label>(form,"FlowHits").Text;
            Need(origin!=null && book.SelectedIndex==1 && next.Enabled,"Missing original route");
            int steps=0;
            var times=new double[7];
            for(int run=-1;run<times.Length;run++)
            {
                var clock=System.Diagnostics.Stopwatch.StartNew();
                if(shortcut) jump.PerformClick(); else book.SelectedIndex=2;
                form.Update();
                clock.Stop();
                Need(book.SelectedIndex==2 && ((QuestFlow)list.SelectedItem).Book==QuestBook.Expansion &&
                    Box(form,"FlowSearch").Text=="@"+script && map.Selection!=null,"No matching expansion for "+script);
                if(run==-1) Picture(form,root,(shortcut ? "Quick" : "Manual")+script);
                int actions=2;
                clock.Start();
                if(shortcut) jump.PerformClick();
                else
                {
                    book.SelectedIndex=1;
                    form.Update();
                    while(map.Selection!=origin && actions<100)
                    {
                        next.PerformClick();
                        form.Update();
                        actions++;
                    }
                }
                form.Update();
                clock.Stop();
                Need(map.Selection==origin && list.SelectedItem==route && book.SelectedIndex==1 &&
                    Get<Label>(form,"FlowHits").Text==hit && Box(form,"FlowSearch").Text=="@"+script,
                    "Return lost exact step for "+script);
                if(run>=0) times[run]=clock.Elapsed.TotalMilliseconds;
                steps=actions;
            }
            Console.WriteLine("TRIP {0} {1} {2} {3}x{4} actions={5} median={6:F2} ms [{7}]",script,
                shortcut ? "shortcut" : "manual",origin.Title,form.Width,form.Height,steps,times.OrderBy(x=>x).ElementAt(3),
                String.Join(",",times.Select(t=>t.ToString("F2"))));
        }
        static void BrowsePerson(Form host,string script,string key,string otherBook,string[] args)
        {
            Exception error=null;
            bool found=false;
            using(var timer=new Timer {Interval=50})
            {
                timer.Tick+=delegate {
                    var form=Application.OpenForms["QuestFlowDialog"];
                    if(form==null || !form.Visible) return;
                    timer.Stop();
                    try
                    {
                        var query=Box(form,"FlowSearch");
                        var book=Get<ComboBox>(form,"FlowBook");
                        var list=Get<ListBox>(form,"FlowList");
                        var field=Box(form,"FlowKey");
                        Need(query.Text=="@"+script && field.Text==key,"Person lost on handoff "+script);
                        int total=list.Items.Count;
                        if(otherBook!=null)
                        {
                            form.Size=form.MinimumSize;
                            book.SelectedIndex=1;
                            Btn(form,"FlowNextHit").PerformClick();
                            RoundTrip(form,script,args[2],false);
                            RoundTrip(form,script,args[2],true);
                            CheckTripOptions(form,script,args[2]);
                            book.SelectedIndex=2;
                            Need(list.Items.Count>0 && list.Items.Count<total &&
                                list.Items.Cast<QuestFlow>().Any(f=>f.Steps.Any(s=>s.Key==otherBook)),"Missing other book for "+script);
                            form.Size=form.MinimumSize;
                            Picture(form,args[2],"PersonRoutes"+script);
                            book.SelectedIndex=0;
                        }
                        query.Text="@"+script.ToLowerInvariant();
                        Need(list.Items.Count==total,"Case changed script lookup");
                        query.Text="@"+script.Substring(0,script.Length-1);
                        Need(list.Items.Count==0 && field.Text=="" && !Btn(form,"FlowPeople").Enabled,
                            "Partial script name selected another person");
                        query.Text="";
                        Need(list.Items.Count>total,"Unable to leave person search");
                        found=true;
                    }
                    catch(Exception ex){error=ex;}
                    finally {form.Close();}
                };
                Inspect(host,"NpcProfile","NpcProfileDialog",form=>{
                    Box(form,"ProfileSearch").Text=script;
                    var all=Btn(form,"ProfileAllFlows");
                    Need(all.Enabled && !Btn(form,"ProfileFlow").Enabled &&
                        Box(form,"ProfileKey").Text==StoryCatalog.Death+script,"Death row should offer this person's quests");
                    timer.Start();
                    all.PerformClick();
                });
            }
            if(error!=null) throw error;
            Need(found,"No quest list for "+script);
            Console.WriteLine("PASS all quests from death row, exact script, filters and clearing for "+script);
        }
        static void DornReturn(Form host,string root,string action,string changeTo=null,string query="@DORN")
        {
            bool fallback=changeTo==StoryCatalog.Death+"DORN";
            Exception error=null;
            int stage=0;
            QuestStep start=null;
            object route=null;
            using(var timer=new Timer {Interval=50})
            {
                timer.Tick+=delegate {
                    var form=Application.OpenForms.Cast<Form>().LastOrDefault(f=>f.Visible && f.Modal);
                    if(form==null) return;
                    timer.Stop();
                    try
                    {
                        stage++;
                        if(stage==2)
                        {
                            Need(Box(form,"ProfileId").Text==StoryCatalog.Death+"DORN" &&
                                Box(form,"ProfileKey").Text==(fallback ? "DORN_AMBUSH" : "BD_DORN_JOIN"),"Changed person or event");
                            if(changeTo!=null)
                            {
                                var records=Get<DataGridView>(form,"ProfileRecords");
                                records.CurrentCell=records.Rows.Cast<DataGridViewRow>().Single(r=>(string)r.Tag==changeTo).Cells[0];
                                Need(Box(form,"ProfileKey").Text==changeTo,"Did not change row");
                            }
                            Need(Btn(form,action).Enabled,"Missing profile entry "+action);
                            timer.Start();
                            Btn(form,action).PerformClick();
                            return;
                        }
                        form.Size=form.MinimumSize;
                        var map=(QuestFlowDialog)form;
                        var book=Get<ComboBox>(form,"FlowBook");
                        var list=Get<ListBox>(form,"FlowList");
                        var jump=Btn(form,"FlowOtherBook");
                        if(stage==1) Box(form,"FlowSearch").Text=query;
                        Need(Box(form,"FlowSearch").Text==query,"Lost actor query "+query+" via "+action);
                        if(stage==1)
                        {
                            book.SelectedIndex=1;
                            for(int i=0;i<100 && map.Selection.Title!="伏擊後多恩開始追查往事";i++)
                                Btn(form,"FlowNextHit").PerformClick();
                            start=map.Selection;
                            route=list.SelectedItem;
                            Need(start.Title=="伏擊後多恩開始追查往事","Wrong origin");
                            if(fallback) book.SelectedIndex=2;
                            jump.PerformClick();
                            if(fallback)
                                for(int i=0;i<100 && map.Selection.Key!="DORN_AMBUSH";i++) Btn(form,"FlowNextHit").PerformClick();
                            Need(map.Selection.Key==(fallback ? "DORN_AMBUSH" : "BD_DORN_JOIN") &&
                                jump.Text=="回原分支","Wrong destination");
                            timer.Start();
                            Btn(form,"FlowPeople").PerformClick();
                        }
                        else
                        {
                            if(changeTo!=null)
                                Need(map.Selection.Key=="DORN_AMBUSH" && jump.Text!="回原分支","Stale return for "+changeTo);
                            else
                            {
                                Need(map.Selection.Key=="BD_DORN_JOIN" && book.SelectedIndex==2 && jump.Visible &&
                                    jump.Enabled && jump.Text=="回原分支","Dorn lost return via "+action);
                                jump.PerformClick();
                                Need(map.Selection==start && list.SelectedItem==route && book.SelectedIndex==1 &&
                                    Box(form,"FlowSearch").Text==query,"Wrong return via "+action);
                                if(query=="@DORN") Picture(form,root,"DornReturn"+action);
                            }
                            form.Close();
                        }
                    }
                    catch(Exception ex){error=ex;timer.Stop();form.Close();}
                };
                Inspect(host,"NpcProfile","NpcProfileDialog",form=>{
                    Box(form,"ProfileSearch").Text="DORN";
                    timer.Start();
                    Btn(form,"ProfileAllFlows").PerformClick();
                });
            }
            if(error!=null) throw error;
            Need(stage==3,"Incomplete profile return");
            Console.WriteLine("PASS Dorn profile return "+action+" "+query+" changed event="+(changeTo ?? "none"));
        }

        static void SharedEvent(Form host,string from,string to,string shared,bool reverse)
        {
            Exception error=null;
            int stage=0;
            string title=null;
            using(var timer=new Timer {Interval=50})
            {
                timer.Tick+=delegate {
                    var form=Application.OpenForms.Cast<Form>().LastOrDefault(f=>f.Visible && f.Modal);
                    if(form==null) return;
                    timer.Stop();
                    try
                    {
                        stage++;
                        if(stage==1)
                        {
                            Get<ComboBox>(form,"FlowBook").SelectedIndex=reverse ? 2 : 1;
                            Btn(form,"FlowOtherBook").PerformClick();
                            for(int i=0;i<100 && Box(form,"FlowKey").Text!=shared;i++) Btn(form,"FlowNextHit").PerformClick();
                            Need(Box(form,"FlowKey").Text==shared && Btn(form,"FlowOtherBook").Text=="回原分支",
                                "Shared event not found "+shared);
                            title=Get<Label>(form,"FlowStepTitle").Text;
                        }
                        if(stage==1 || stage==3)
                        {
                            Need(Box(form,"FlowSearch").Text=="@"+from && Get<Label>(form,"FlowStepTitle").Text==title &&
                                Btn(form,"FlowOtherBook").Text=="回原分支","Same person lost return");
                            timer.Start();
                            Btn(form,"FlowPeople").PerformClick();
                        }
                        else if(stage==2 || stage==4)
                        {
                            if(stage==4) Box(form,"ProfileSearch").Text=to;
                            Need(Box(form,"ProfileId").Text==StoryCatalog.Death+(stage==2 ? from : to) &&
                                Box(form,"ProfileKey").Text==shared,"Changed shared event in profile");
                            timer.Start();
                            Btn(form,"ProfileFlow").PerformClick();
                        }
                        else
                        {
                            Need(Box(form,"FlowKey").Text==shared && Box(form,"FlowSearch").Text!="@"+from &&
                                Btn(form,"FlowOtherBook").Text!="回原分支","Previous actor's return survived "+from+" -> "+to);
                            form.Close();
                        }
                    }
                    catch(Exception ex){error=ex;timer.Stop();form.Close();}
                };
                Inspect(host,"NpcProfile","NpcProfileDialog",form=>{
                    Box(form,"ProfileSearch").Text=from;
                    timer.Start();
                    Btn(form,"ProfileAllFlows").PerformClick();
                });
            }
            if(error!=null) throw error;
            Need(stage==5,"Missing shared event handoff");
            Console.WriteLine("PASS shared event, same actor retained, different actor cleared "+from+" -> "+to+" "+shared);
        }

        static void SwitchPerson(Form host,string from,string to)
        {
            Exception error=null;
            string branch=null,key=null;
            string query="@"+to.ToLowerInvariant();
            int stage=0;
            using(var timer=new Timer {Interval=60})
            {
                timer.Tick+=delegate {
                    var form=Application.OpenForms.Cast<Form>().LastOrDefault(f=>f.Visible && f.Modal);
                    if(form==null) return;
                    timer.Stop();
                    try
                    {
                        stage++;
                        if(stage==1)
                        {
                            Need(Box(form,"FlowSearch").Text=="@"+from,"Lost original actor");
                            Box(form,"FlowSearch").Text=query;
                            Btn(form,"FlowNextHit").PerformClick();
                            branch=Get<Label>(form,"FlowStepTitle").Text;
                            key=Box(form,"FlowKey").Text;
                            Need(key!="" && Btn(form,"FlowPeople").Enabled,"Missing profile link "+to);
                            timer.Start();
                            Btn(form,"FlowPeople").PerformClick();
                        }
                        else if(stage==2)
                        {
                            Need(Box(form,"ProfileId").Text==StoryCatalog.Death+to && Box(form,"ProfileKey").Text==key,
                                "Selected the previous actor after changing the exact search to "+query);
                            timer.Start();
                            Btn(form,"ProfileFlow").PerformClick();
                        }
                        else
                        {
                            Need(Box(form,"FlowKey").Text==key && Get<Label>(form,"FlowStepTitle").Text==branch &&
                                Box(form,"FlowSearch").Text==query,"Changed filtered branch on return");
                            form.Close();
                        }
                    }
                    catch(Exception ex){error=ex;timer.Stop();form.Close();}
                };
                Inspect(host,"NpcProfile","NpcProfileDialog",form=>{
                    Box(form,"ProfileSearch").Text=from;
                    timer.Start();
                    Btn(form,"ProfileAllFlows").PerformClick();
                });
            }
            if(error!=null) throw error;
            Need(stage==3,"Missing filtered return to "+to);
            Console.WriteLine("PASS exact search change, matching profile and branch return "+from+" -> "+to);
        }
        static void Choose(Form form,string control,string contains)
        {
            var choices=Get<ComboBox>(form,control);
            var target=choices.Items.Cast<object>().SingleOrDefault(o=>o.ToString().Contains(contains));
            Need(target!=null,"No "+contains+" in "+control);
            choices.SelectedItem=target;
        }

        static void Relations(Form host,WorldStateView world,string[] args,string root)
        {
            const string vic="VICONIAKELDORNFIGHT",ed="EDWINKELDORNFIGHT",an="ANOMENKELDORNFIGHT";
            var data=SaveData.Parse(Slot.ReadGam(args[1]));
            data.Globals.Set(vic,1);
            data.Globals.Set(ed,0);
            data.Globals.Set(an,2);
            data.Globals.Set("AERIEROMANCEACTIVE",2);
            data.Globals.Set("HAERDALISROMANCEACTIVE",3);
            data.Globals.Set("VICONIAROMANCEACTIVE",2);
            data.Globals.Set("MAZZYWONFIGHT",1);
            data.Globals.Set("GORFWONFIGHT",1);
            data.Globals.Set("ANOMENFINALFIGHT",1);
            data.Globals.Set("ANOMENCOR",2);
            data.Globals.Set("ANOMENSAERK",0);
            var path=Fixture(root,"000000041-關係圖",data.Bytes);
            var original=File.ReadAllBytes(path);
            var session=new SaveSession(path);
            session.Game.Globals.Set(vic,2);
            session.Game.Globals.Set(ed,97);
            session.Game.Globals.Remove(an);
            var draft=(byte[])session.Game.Bytes.Clone();
            data.Globals.Set(vic,0);
            string other=Fixture(root,"000000042-比較關係",data.Bytes);
            var compared=File.ReadAllBytes(other);
            world.SetContext(GameProfile.All[1],session,null);
            world.SetComparison(other);
            Get<TabControl>(host,"WorldPages").SelectedIndex=3;
            Action<string,Action<Form>> browse=(script,check)=>{
                Inspect(host,"NpcProfile","NpcProfileDialog",profile=>{
                    Box(profile,"ProfileSearch").Text=script;
                    Need(Box(profile,"ProfileId").Text==StoryCatalog.Death+script,"Wrong profile "+script);
                    Inspect(profile,"ProfileRelations","NpcRelationDialog",check);
                    if(profile.DialogResult==DialogResult.None)
                        Need(Box(profile,"ProfileId").Text==StoryCatalog.Death+script,"Moved profile on cancel");
                });
            };
            browse("KELDORN",map=>{
                var targets=Get<ComboBox>(map,"RelationTarget");
                var detail=Box(map,"RelationDetail");
                var node=Get<ComboBox>(map,"RelationNode");
                Need(targets.Items.Count==3 && detail.ReadOnly,"Missing Keldorn links");
                Choose(map,"RelationTarget","維康妮亞");
                Need(detail.Text.Contains(vic) && detail.Text.Contains("已存　1") && detail.Text.Contains("草稿　2") &&
                    detail.Text.Contains("對照　0") && detail.Text.Contains("無法判定誰死亡") &&
                    detail.Text.Contains("SPRITE_IS_DEADKELDORN") && detail.Text.Contains("SPRITE_IS_DEADVICONIA"),
                    "Conflated conflict, comparison or death: "+detail.Text);
                Need(!Btn(map,"RelationFlow").Enabled,"Guessed one side of the settlement");
                Choose(map,"RelationNode","KELVSVIC.BCS");
                Need(Btn(map,"RelationFlow").Enabled,"No link to evidence");
                map.Size=map.MinimumSize;
                Picture(map,args[2],"RelationSmall");
                var graph=Get<Control>(map,"RelationMap");
                graph.GetType().GetMethod("OnMouseClick",System.Reflection.BindingFlags.NonPublic|
                    System.Reflection.BindingFlags.Instance).Invoke(graph,new object[]{
                        new MouseEventArgs(MouseButtons.Left,1,graph.Width*3/4,graph.Height/2+12,0)});
                Need(targets.Text.Contains("艾德溫"),"Graph card didn't change the target");
                Need(detail.Text.Contains(ed) && detail.Text.Contains("97  ·  未對照") &&
                    !node.Text.Contains("VIC") && !Btn(map,"RelationFlow").Enabled,"Unknown value or stale evidence");
                Choose(map,"RelationTarget","阿諾門");
                Need(detail.Text.Contains(an) && detail.Text.Contains("待刪除"),"Deleted value mapped to zero");
                Choose(map,"RelationKind","戀愛");
                Need(targets.Items.Count==0 && !Btn(map,"RelationFlow").Enabled && !detail.Text.Contains(an),
                    "Stale relation on empty filter");
                Btn(map,"RelationClose").PerformClick();
            });
            browse("AERIE",map=>{
                Choose(map,"RelationTarget","海爾達利");
                string note=Box(map,"RelationDetail").Text;
                Need(note.Contains("HAERDALISROMANCEACTIVE") && note.Contains("草稿　3"),"Companion romance");
                Need(!note.Contains("同時標記"),"NPC romance counted as player relationship");
                Choose(map,"RelationTarget","主角");
                Need(Box(map,"RelationDetail").Text.Contains("AERIEROMANCEACTIVE") &&
                    Box(map,"RelationDetail").Text.Contains("草稿　2"),"Player romance");
                Need(Box(map,"RelationDetail").Text.Contains("同時標記") &&
                    Box(map,"RelationDetail").Text.Contains("維康妮亞"),"No overlapping player flags");
                Btn(map,"RelationPivot").PerformClick();
                Need(Get<Label>(map,"RelationTitle").Text.Contains("主角") &&
                    Get<ComboBox>(map,"RelationTarget").Items.Count==8,"BG2 player hub");
                Picture(map,args[2],"RelationRomance");
            });
            browse("MAZZY",map=>{
                Choose(map,"RelationTarget","扁人王");
                Need(Box(map,"RelationDetail").Text.Contains("都標記為決鬥勝方"),"Two duel winners went unnoticed");
            });
            browse("ANOMEN",map=>{
                foreach(string person in new[]{"寇爾","塞爾克"})
                {
                    Choose(map,"RelationTarget",person);
                    string info=Box(map,"RelationDetail").Text;
                    Need(info.Contains("共用交戰紀錄") && info.Contains("ANOMENFINALFIGHT") &&
                        info.Contains(person=="寇爾" ? "草稿　2" : "草稿　0") &&
                        !Get<ComboBox>(map,"RelationRecord").Items.Cast<object>().Any(r=>r.ToString().Contains("ANOMENFINALFIGHT")),
                        "Shared family battle treated as one rival's flag: "+person);
                }
            });
            Action<string,string,bool> openSource=(actor,route,pivot)=>{
                string[] parts=route.Split(' ');
                bool reached=false;
                using(var timer=new Timer {Interval=45})
                {
                    timer.Tick+=delegate {
                        var flow=Application.OpenForms["QuestFlowDialog"] as QuestFlowDialog;
                        if(flow==null || !flow.Visible) return;
                        timer.Stop();
                        reached=flow.Selection!=null && flow.Selection.Key==parts[2] && flow.Selection.Source==parts[1];
                        flow.Close();
                    };
                    browse(actor,map=>{
                        Choose(map,"RelationTarget",parts[0]);
                        Choose(map,"RelationRecord",parts[2]);
                        Choose(map,"RelationNode",parts[1]);
                        if(pivot) Btn(map,"RelationPivot").PerformClick();
                        timer.Start();
                        Btn(map,"RelationFlow").PerformClick();
                    });
                }
                Need(reached,"Wrong conflict source "+route);
            };
            foreach(var route in new[]{"維康妮亞 VICVSKEL.BCS "+vic,"艾德溫 KELVSED.BCS "+ed,"阿諾門 KELVSAN.BCS "+an})
                openSource("KELDORN",route,false);
            openSource("MINSC","艾德溫 EDVSMIN.BCS EDWINMINSCFIGHT",true);
            openSource("EDWIN","明斯克 MINVSED.BCS EDWINMINSCFIGHT",true);
            // Move through an existing bookmark and choose a different source with the same key and value.
            Exception routeError=null;
            int phase=0;
            using(var timer=new Timer {Interval=55})
            {
                timer.Tick+=delegate {
                    var form=Application.OpenForms.Cast<Form>().LastOrDefault(f=>f.Visible && f.Modal);
                    if(form==null) return;
                    timer.Stop();
                    try
                    {
                        phase++;
                        if(phase==1)
                        {
                            Need(((QuestFlowDialog)form).Selection.Source=="VICVSKEL.BCS","Wrong first bookmark");
                            timer.Start();
                            Btn(form,"FlowPeople").PerformClick();
                        }
                        else if(phase==2)
                        {
                            Inspect(form,"ProfileRelations","NpcRelationDialog",map=>{
                                Choose(map,"RelationCenter","KELDORN");
                                Choose(map,"RelationTarget","維康妮亞");
                                Choose(map,"RelationNode","KELVSVIC.BCS");
                                Btn(map,"RelationFlow").PerformClick();
                            });
                            timer.Start();
                        }
                        else
                        {
                            var step=((QuestFlowDialog)form).Selection;
                            Need(step.Key==vic && step.Value==2 && step.Source=="KELVSVIC.BCS","Reused former bookmark");
                            form.Close();
                        }
                    }
                    catch(Exception ex) {routeError=ex; timer.Stop(); form.Close();}
                };
                browse("KELDORN",map=>{
                    Choose(map,"RelationTarget","維康妮亞");
                    Choose(map,"RelationNode","VICVSKEL.BCS");
                    timer.Start();
                    Btn(map,"RelationFlow").PerformClick();
                });
            }
            if(routeError!=null) throw routeError;
            Need(phase==3,"Lost second bookmark");
            browse("KELDORN",map=>{
                Choose(map,"RelationTarget","維康妮亞");
                Choose(map,"RelationNode","VICVSKEL.BCS");
                world.SetComparison(null);
                Btn(map,"RelationFlow").PerformClick();
                Need(map.DialogResult!=DialogResult.OK,"Stale navigation after comparison change");
            });
            Inspect(host,"NpcProfile","NpcProfileDialog",profile=>{
                Box(profile,"ProfileSearch").Text="KELDORN";
                bool opened=false;
                using(var timer=new Timer {Interval=40})
                {
                    timer.Tick+=delegate {
                        var stale=Application.OpenForms["NpcRelationDialog"];
                        if(stale!=null) { opened=true; stale.Close(); }
                    };
                    timer.Start();
                    world.SetComparison(other);
                    Btn(profile,"ProfileRelations").PerformClick();
                    Need(!opened,"Stale relationship graph opened after comparison change");
                }
            });
            Need(draft.SequenceEqual(session.Game.Bytes) && original.SequenceEqual(File.ReadAllBytes(path)) &&
                compared.SequenceEqual(File.ReadAllBytes(other)),"Relation map changed data");
            var duplicate=(byte[])original.Clone();
            int offset=SaveData.Parse(duplicate).Globals.Find(ed).Offset;
            Array.Clear(duplicate,offset,32);
            System.Text.Encoding.ASCII.GetBytes(vic).CopyTo(duplicate,offset);
            var next=new SaveSession(Fixture(root,"000000044-重名關係",duplicate));
            browse("KELDORN",map=>{
                Choose(map,"RelationTarget","維康妮亞");
                Choose(map,"RelationNode","VICVSKEL.BCS");
                world.SetContext(GameProfile.All[1],next,null);
                Btn(map,"RelationFlow").PerformClick();
                Need(map.DialogResult!=DialogResult.OK && draft.SequenceEqual(session.Game.Bytes) &&
                    duplicate.SequenceEqual(next.Game.Bytes),"Old selection survived a slot change");
            });
            browse("KELDORN",map=>{
                Choose(map,"RelationTarget","維康妮亞");
                Need(Box(map,"RelationDetail").Text.Contains("無法判讀") &&
                    !Btn(map,"RelationFlow").Enabled,"Duplicate treated as a matched relationship");
            });
            var bg1=SaveData.Parse(Slot.ReadGam(args[0]));
            bg1.Globals.Set("NEERA_ROMANCE",-1);
            bg1.Globals.Set("RASAAD_ROMANCE",4);
            if(bg1.Globals.Find("BD_RASAAD_ROMANCEACTIVE")!=null) bg1.Globals.Remove("BD_RASAAD_ROMANCEACTIVE");
            bg1.Globals.Set("BD_NEERA_ROMANCEACTIVE",2);
            bg1.Globals.Set("BD_VICONIA_ROMANCEACTIVE",2);
            var first=new SaveSession(Fixture(root,"000000043-一代關係",bg1.Bytes));
            world.SetContext(GameProfile.All[0],first,null);
            openSource("DORN","莎兒－蒂爾 DORNJ.DLG DORN_SHARTEEL_FIGHT",true);
            openSource("SHARTEEL","多恩 DORNJ.DLG DORN_SHARTEEL_FIGHT",true);
            openSource("KRYLL","多恩 AR5500.BCS KRYLLDEAD",true);
            openSource("RASAAD","加麥茲 OH3100.BCS GAMAZ_DEFEATED",true);
            openSource("ELDOTH","莎兒－蒂爾 SHARTEEL.BCS ELDOTHFIGHT",true);
            browse("RASAAD",map=>{
                var graph=Get<Control>(map,"RelationMap");
                Need(graph.AccessibleDescription!=null && graph.AccessibleDescription.Contains("本篇 4") &&
                    graph.AccessibleDescription.Contains("龍矛 未記錄") && Box(map,"RelationDetail").Text.Contains("已存　4"),
                    "Only the missing Siege record was shown");
                Picture(map,args[2],"RelationBase");
            });
            browse("NEERA",map=>{
                Choose(map,"RelationTarget","主角");
                Choose(map,"RelationRecord","NEERA_ROMANCE　");
                Need(Box(map,"RelationDetail").Text.Contains("已存　-1"),"BG1 stopped romance");
                Choose(map,"RelationRecord","BD_NEERA_ROMANCEACTIVE");
                Need(Box(map,"RelationDetail").Text.Contains("已存　2"),"Siege romance");
                Need(Box(map,"RelationDetail").Text.Contains("同時標記") &&
                    Box(map,"RelationDetail").Text.Contains("維康妮亞"),"Missing eighth Siege relationship");
            });
            browse("BDSCHAEL",map=>{
                Need(Get<ComboBox>(map,"RelationTarget").Items.Count==0 &&
                    !Btn(map,"RelationFlow").Enabled,"Matched city Corwin to companion");
                Choose(map,"RelationCenter","主角");
                Need(Get<ComboBox>(map,"RelationTarget").Items.Count==8,"BG1 player hub");
                var graph=Get<Control>(map,"RelationMap");
                var targets=Get<ComboBox>(map,"RelationTarget");
                Need(graph.TabStop && graph.Focus() && targets.SelectedIndex==0,"Graph unreachable by keyboard");
                graph.GetType().GetMethod("OnKeyDown",System.Reflection.BindingFlags.NonPublic|
                    System.Reflection.BindingFlags.Instance).Invoke(graph,new object[]{new KeyEventArgs(Keys.Down)});
                Need(targets.SelectedIndex==1 && Box(map,"RelationDetail").Text.Contains("BD_DORN_ROMANCEACTIVE"),
                    "Keyboard did not move to the second link");
                map.Size=map.MinimumSize;
                Picture(map,args[2],"RelationCoast");
            });
            Console.WriteLine("PASS relationship graph, player vs companion romance, comparison, three exact settlement sources and read-only return");
        }

        static void Profiles(Form host,WorldStateView world,string[] args,string root)
        {
            const string id="SPRITE_IS_DEADDRIZZT", mod="SPRITE_IS_DEADMODONLY";
            var data=SaveData.Parse(Slot.ReadGam(args[0]));
            data.Globals.Set(id,1);
            data.Globals.Set(Help,1);
            data.Globals.Set(Counter,0);
            var original=data.Bytes;
            var path=Fixture(root,"000000031-目前",original);
            var session=new SaveSession(path);
            session.Game.Globals.Set(Counter,12);
            session.Game.Globals.Remove(Help);
            var draft=session.Game.Bytes;
            data.Globals.Set(id,0);
            data.Globals.Set(Counter,77);
            data.Globals.Set(mod,2);
            var compared=data.Bytes;
            var other=Fixture(root,"000000032-對照",compared);
            world.SetContext(GameProfile.All[0],session,null);
            world.SetComparison(other);
            var pages=Get<TabControl>(host,"WorldPages");
            pages.SelectedIndex=3;
            Box(host,"NpcSearch").Text="崔斯特瑞姆";
            BrowsePerson(host,"DRIZZT","DRIZZTFIGHT",null,args);
            SwitchPerson(host,"BDPETSG","BDPETSG2");
            Inspect(host,"NpcProfile","NpcProfileDialog",dialog=>{
                var grid=Get<DataGridView>(dialog,"ProfileRecords");
                var search=Box(dialog,"ProfileSearch");
                var key=Box(dialog,"ProfileKey");
                var detail=Box(dialog,"ProfileDetail");
                var values=Box(dialog,"ProfileValues");
                var scope=Get<ComboBox>(dialog,"ProfileScope");
                Need(Box(dialog,"ProfileId").Text==id && key.Text==id && (string)grid[1,0].Value=="1" &&
                    (string)grid[3,0].Value=="0" && detail.Text.Contains("擊殺者") && !Btn(dialog,"ProfileSources").Enabled,
                    "No-catalog identity or stored death count");
                Need(grid.RowCount>=5 && !Btn(dialog,"ProfileFlow").Enabled,"Missing Drizzt records or false route");
                search.Text="FIREB1";
                Need(key.Text==StoryCatalog.Death+"FIREB1" && grid.Rows.Cast<DataGridViewRow>().Any(r=>(string)r.Tag=="HELPFIREBEAD"),
                    "Missing Candlekeep portrait without a catalog or death flag");
                search.Text="FIREBE";
                Need(key.Text==StoryCatalog.Death+"FIREBE" && !grid.Rows.Cast<DataGridViewRow>().Any(r=>(string)r.Tag=="HELPFIREBEAD"),
                    "Beregost and Candlekeep records merged");
                search.Text="DRIZZT";
                grid.CurrentCell=grid.Rows.Cast<DataGridViewRow>().Single(r=>(string)r.Tag==Help).Cells[0];
                Need(values.Text.Contains("待刪除"),"Deletion hidden");
                search.Text="豺狼人計數";
                Need(key.Text==Counter,"Event title search left the cursor on the death row");
                search.Text=Counter.ToLowerInvariant();
                Need(key.Text==Counter && values.Text.Contains("已存　0") && values.Text.Contains("草稿　12") &&
                    values.Text.Contains("77  ·  未對照") && Btn(dialog,"ProfileFlow").Enabled,"Missing record search or draft");
                Picture(dialog,args[2],"ProfileChange");
                search.Text="modonly";
                Need(key.Text==mod && grid.RowCount==1 && (string)grid[2,0].Value=="未記錄" &&
                    (string)grid[3,0].Value=="2" && !Btn(dialog,"ProfileFlow").Enabled &&
                    !Btn(dialog,"ProfileAllFlows").Enabled,"Unknown comparison record");
                scope.SelectedItem="有草稿變更";
                Need(grid.RowCount==0 && key.Text=="" && detail.Text=="" && Box(dialog,"ProfileId").Text=="" &&
                    !Btn(dialog,"ProfileOpen").Enabled && !Btn(dialog,"ProfileSources").Enabled,"Stale actions after empty filter");
                search.Text="崔斯特瑞姆";
                Need(key.Text==id,"Death alias or draft scope");
                scope.SelectedItem="與對照有差異";
                search.Text=Counter;
                Btn(dialog,"ProfileOpen").PerformClick();
            });
            Need(pages.SelectedIndex==2 && Box(host,"StoryKey").Text==Counter,"Profile failed to navigate by key");
            pages.SelectedIndex=3;
            foreach(bool windowClose in new[]{false,true})
            {
                Inspect(host,"NpcProfile","NpcProfileDialog",dialog=>{
                    Box(dialog,"ProfileSearch").Text=Counter;
                    if(windowClose) dialog.Close();
                    else Btn(dialog,"CloseProfile").PerformClick();
                    Need(dialog.DialogResult==DialogResult.Cancel,"Close was not a cancellation");
                    Btn(dialog,"ProfileOpen").PerformClick();
                    Need(dialog.DialogResult==DialogResult.Cancel && ((NpcProfileDialog)dialog).SelectedName==null,
                        "Late action after "+(windowClose ? "window" : "button")+" close: "+dialog.DialogResult);
                });
                Need(pages.SelectedIndex==3 && Box(host,"NpcKey").Text==id,"Cancellation navigated away");
            }
            Inspect(host,"NpcProfile","NpcProfileDialog",dialog=>{
                world.SetComparison(null);
                Need(dialog.DialogResult==DialogResult.Cancel,"Old profile after comparison cleared");
            });
            Need(draft.SequenceEqual(session.Game.Bytes) && original.SequenceEqual(File.ReadAllBytes(path)) &&
                compared.SequenceEqual(File.ReadAllBytes(other)),"Profile changed drafts or files");
            Box(host,"NpcSearch").Text="MISSING-CHARACTER";
            Inspect(host,"NpcProfile","NpcProfileDialog",dialog=>{
                Box(dialog,"ProfileSearch").Text=id;
                Need(Box(dialog,"ProfileKey").Text==id && Box(dialog,"ProfileValues").Text.Contains("未選對照"),
                    "Profile lost roster without initial selection");
                world.SetContext(GameProfile.All[0],new SaveSession(path),null);
                Need(dialog.DialogResult==DialogResult.Cancel,"Old profile after slot change");
            });
            data.Globals.Set("SECONDENTRY1",5);
            var dup=data.Bytes;
            Encoding.ASCII.GetBytes("drizztgnolls").CopyTo(dup,SaveData.Parse(dup).Globals.Find("SECONDENTRY1").Offset);
            var ambiguous=new SaveSession(Fixture(root,"000000033-重名人物",dup));
            world.SetContext(GameProfile.All[0],ambiguous,null);
            pages.SelectedIndex=3;
            Inspect(host,"NpcProfile","NpcProfileDialog",dialog=>{
                Box(dialog,"ProfileSearch").Text=Counter;
                Need(Box(dialog,"ProfileValues").Text.Contains("無法判讀"),"Chose arbitrary duplicate");
            });
            Console.WriteLine("PASS NPC search, current, draft, deletion, comparison, custom ID, duplicate, empty, invalidation and no writes");
        }
        static void FlowFilters(Form host,string[] args)
        {
            foreach(bool window in new[]{false,true})
            {
                Inspect(host,"StoryFlow","QuestFlowDialog",dialog=>{
                    Box(dialog,"FlowSearch").Text=Help;
                    if(window) dialog.Close();
                    else Btn(dialog,"CloseFlow").PerformClick();
                    Btn(dialog,"OpenFlowRecord").PerformClick();
                    Need(dialog.DialogResult==DialogResult.Cancel && ((QuestFlowDialog)dialog).SelectedName==null,
                        "Late quest click after cancellation "+window);
                });
                Need(Box(host,"StoryKey").Text==Counter,"Cancelled route changed selected record");
            }
            Inspect(host,"StoryFlow","QuestFlowDialog",dialog=>{
                var book=Get<ComboBox>(dialog,"FlowBook");
                var scope=Get<ComboBox>(dialog,"FlowScope");
                var list=Get<ListBox>(dialog,"FlowList");
                var total=Get<Label>(dialog,"FlowHits");
                var search=Box(dialog,"FlowSearch");
                var key=Box(dialog,"FlowKey");
                var current=Box(dialog,"FlowValues");
                var forward=Btn(dialog,"FlowNextHit");
                var back=Btn(dialog,"FlowPreviousHit");
                Need(book.Items.Count==3 && book.Items.Contains("龍矛圍城"),"First campaign selector");
                book.SelectedIndex=2;
                Need(list.Items.Count>=8 && list.Items.Cast<QuestFlow>().All(f=>f.Title.StartsWith("龍矛｜")),"Mixed campaigns");
                search.Text=Counter;
                Need(list.Items.Count==0 && key.Text=="" && !forward.Enabled && !back.Enabled,"Stale campaign hit");
                book.SelectedIndex=1;
                scope.SelectedItem="有草稿變更";
                Need(key.Text==Counter && current.Text.Contains("參照　12") && total.Text.Contains("1 / 2"),
                    "Counter search or draft selection");
                forward.PerformClick();
                Need(key.Text==Counter && current.Text.Contains("參照　13") && total.Text.Contains("2 / 2"),"Next matched step");
                forward.PerformClick();
                Need(current.Text.Contains("參照　12"),"Hit wrap");
                back.PerformClick();
                Need(current.Text.Contains("參照　13"),"Reverse hit wrap");
                scope.SelectedItem="數值相符";
                Need(key.Text==Counter && current.Text.Contains("參照　12") && !forward.Enabled,"Exact current value only");
                search.Text=Help;
                Need(list.Items.Count==0 && key.Text=="","Deleted value looked like zero or another row matched the scope");
                scope.SelectedItem="與對照有差異";
                Need(key.Text==Help && current.Text.Contains("待刪除") && list.Items.Count==1,"Filtered deletion not found");
                search.Text="崔斯特";
                scope.SelectedItem="有草稿變更";
                Picture(dialog,args[2],"FlowFilters");
                Need(Get<Panel>(dialog,"FlowChart").Controls.Count==6,"Filter removed context");
                search.Text="DRIZZTFIGHT";
                Need(list.Items.Count==0,"A different step supplied the draft match");
                scope.SelectedIndex=0;
                search.Text="法爾比";
                Need(list.Items.Count>=2,"Missing separate Firebead quests");
                var titles=new System.Collections.Generic.HashSet<string>();
                for(int i=0;i<12;i++)
                {
                    titles.Add(Get<Label>(dialog,"FlowTitle").Text);
                    forward.PerformClick();
                }
                Need(titles.Count>=2,"Navigation did not traverse multiple matching quests");
                search.Text="helpfirebead";
                Need(key.Text=="HELPFIREBEAD" && Box(dialog,"FlowDetail").Text.Contains("FIREB1.DLG"),"Candlekeep commission");
                Picture(dialog,args[2],"FlowCandlekeep");
                search.Text="FIREBEADDONE";
                Need(key.Text=="FIREBEADDONE" && Box(dialog,"FlowDetail").Text.Contains("FIREBE.DLG"),"Beregost commission");
                forward.PerformClick();
                Need(Box(dialog,"FlowDetail").Text.Contains("BOOK55"),"Lost Imoen's book");
                book.SelectedIndex=0;
                Need(Box(dialog,"FlowDetail").Text.Contains("BOOK55"),"Changing book switched the selected reward");
                search.Text="PIRATETREASURE";
                var branch=Get<Panel>(dialog,"FlowChart").Controls.OfType<Button>().Single(n=>n.AccessibleName.Contains("洞窟腳本"));
                branch.PerformClick();
                string note=Box(dialog,"FlowDetail").Text;
                Need(note.Contains("不在隊") && !note.Contains("且她在隊") && note.Contains("BOOK03"),
                    "Safana's cave shortcut disagrees with the rule shown below it");
            });
            Console.WriteLine("PASS book and step filters, selected hits in both directions, two Firebead locations and cancellation");
        }
        static void SpeakerProfiles()
        {
            var bank=NpcPortrait.For("BGEE");
            Need(bank.Any(p=>p.Script=="BDTEERA" && p.Keys.Contains("BD_TO_THE_BANK")) &&
                bank.Any(p=>p.Script=="BDSENNA" && p.Keys.Contains("BD_TEERA_DEPOSITED")),
                "Missing depositor and clerk");
            var second=NpcPortrait.For("BG2EE");
            Need(bank.Any(p=>p.Script=="SSDOPPLE" && p.Summary.Contains("變形怪") && p.Summary.Contains("共用")) &&
                second.Any(p=>p.Script=="SOLAR" && p.Summary.Contains("墮落熾天神侍") && p.Summary.Contains("共用")),
                "Missing shared death code warning offline");
            Need(second.Any(p=>p.Script=="UDSVIR05" && p.Keys.Contains("RESCUEDSVIRFCHILD")) &&
                second.Any(p=>p.Script=="LAVOK" && p.Keys.Contains("TALKEDLAVOK")) &&
                !second.Any(p=>p.Script=="BDTEERA"),"Lost the father, Lavok, or campaign isolation");
        }
        static void FollowPeople(Form host,bool first,string[] args)
        {
            string key=first ? "SDD705_PANIC" : "ASANAPLOT";
            string[] scripts=first ? new[]{"BDANJI","BDBARDYL","BDSPENSS"} :
                new[]{"AMASANA","AMMAYOR","AMMERC03","AMMERC04"};
            string branch=null;
            int stage=0;
            Exception error=null;
            using(var timer=new Timer {Interval=60})
            {
                timer.Tick+=delegate {
                    var form=Application.OpenForms.Cast<Form>().LastOrDefault(f=>f.Visible && f.Modal);
                    if(form==null) return;
                    timer.Stop();
                    try
                    {
                        stage++;
                        if(stage==2)
                        {
                            Need(form.Name=="QuestFlowDialog" && Box(form,"FlowKey").Text==key &&
                                Get<Label>(form,"FlowStepTitle").Text==branch,"Branch lost after returning from profile");
                            Need(Get<ComboBox>(form,"FlowBook").SelectedIndex==2 && Box(form,"FlowSearch").Text==key,
                                "Lost chapter or search when returning to the same branch");
                            timer.Start();
                            Btn(form,"FlowPeople").PerformClick();
                            return;
                        }
                        Need(form.Name=="NpcProfileDialog" && stage<=3,"Unexpected handoff "+form.Name);
                        var list=Get<ListBox>(form,"ProfilePeople");
                        var scope=Get<ComboBox>(form,"ProfileScope");
                        var search=Box(form,"ProfileSearch");
                        Need(list.Items.Cast<NpcHistory>().Select(p=>p.Script).OrderBy(s=>s).SequenceEqual(scripts),
                            "Wrong people for "+key);
                        if(stage==3) Need(Box(form,"ProfileId").Text==StoryCatalog.Death+scripts.Last(),
                            "Opening the same event lost the last selected person");
                        for(int i=0;i<list.Items.Count;i++)
                        {
                            list.SelectedIndex=i;
                            Need(Box(form,"ProfileKey").Text==key && Btn(form,"ProfileFlow").Enabled,
                                "Wrong record on person switch");
                        }
                        if(stage==3)
                        {
                            Btn(form,"CloseProfile").PerformClick();
                            Btn(form,"ProfileOpen").PerformClick();
                            Need(form.DialogResult==DialogResult.Cancel,"Late selection");
                            return;
                        }
                        form.Size=form.MinimumSize;
                        Picture(form,args[2],first ? "ProfilePanic" : "ProfileAsana");
                        search.Text="DRIZZT";
                        Need(list.Items.Count==0 && Box(form,"ProfileKey").Text=="" &&
                            !Btn(form,"ProfileFlow").Enabled,"Search escaped related people");
                        search.Text=scripts.Last();
                        Need(list.Items.Count==1 && Box(form,"ProfileKey").Text==key,"Lost selected event");
                        scope.SelectedItem="有任務流程";
                        search.Text="";
                        var mapped=QuestFlow.For(first ? "BGEE" : "BG2EE").SelectMany(f=>f.Steps).Select(s=>s.Key).Distinct().ToArray();
                        Need(list.Items.Count>scripts.Length && list.Items.Cast<NpcHistory>().All(p=>p.Records.Any(r=>mapped.Contains(r.Key))),
                            "Wrong mapped scope");
                        scope.SelectedIndex=0;
                        search.Text=key;
                        Need(Box(form,"ProfileKey").Text==key,"Event lookup did not select record");
                        list.SelectedItem=list.Items.Cast<NpcHistory>().Single(p=>p.Script==scripts.Last());
                        timer.Start();
                        Btn(form,"ProfileFlow").PerformClick();
                    }
                    catch(Exception ex){error=ex;timer.Stop();form.Close();}
                };
                Inspect(host,"StoryFlow","QuestFlowDialog",form=>{
                    var search=Box(form,"FlowSearch");
                    var people=Btn(form,"FlowPeople");
                    search.Text="__missing__";
                    Need(!people.Enabled,"Empty route kept a profile");
                    Get<ComboBox>(form,"FlowBook").SelectedIndex=2;
                    search.Text=key;
                    Btn(form,"FlowNextHit").PerformClick();
                    if(!first) Btn(form,"FlowNextHit").PerformClick();
                    Need(Box(form,"FlowKey").Text==key && people.Enabled &&
                        people.Text.Contains(scripts.Length.ToString()),"Wrong related count");
                    branch=Get<Label>(form,"FlowStepTitle").Text;
                    timer.Start();
                    people.PerformClick();
                });
            }
            if(error!=null) throw error;
            Need(stage==3,"Profile round trip incomplete "+key);
            Console.WriteLine("PASS "+key+" exact people, event, return to same branch, repeat and cancellation");
        }
        static void ChangeEvent(Form host)
        {
            Exception error=null;
            int stage=0;
            using(var timer=new Timer { Interval=50 })
            {
                timer.Tick+=delegate {
                    var form=Application.OpenForms.Cast<Form>().LastOrDefault(f=>f.Visible && f.Modal);
                    if(form==null) return;
                    timer.Stop();
                    try
                    {
                        stage++;
                        if(stage==1)
                        {
                            Need(Box(form,"ProfileKey").Text=="DRIZZTFIGHT","Lost upstream detail");
                            timer.Start();
                            Btn(form,"ProfileFlow").PerformClick();
                        }
                        else if(stage==2)
                        {
                            Need(Box(form,"FlowKey").Text=="DRIZZTFIGHT" && Box(form,"FlowSearch").Text==Counter &&
                                Get<ComboBox>(form,"FlowScope").Text=="數值相符","Off-filter step not restored");
                            timer.Start();
                            Btn(form,"FlowPeople").PerformClick();
                        }
                        else if(stage==3)
                        {
                            var grid=Get<DataGridView>(form,"ProfileRecords");
                            grid.CurrentCell=grid.Rows.Cast<DataGridViewRow>().Single(r=>(string)r.Tag==Counter).Cells[0];
                            timer.Start();
                            Btn(form,"ProfileFlow").PerformClick();
                        }
                        else
                        {
                            Need(Box(form,"FlowKey").Text==Counter && Box(form,"FlowSearch").Text=="" &&
                                Get<ComboBox>(form,"FlowScope").SelectedIndex==0,"Wrong branch or stale filters after changing event");
                            form.Close();
                        }
                    }
                    catch(Exception ex){error=ex; timer.Stop(); form.Close();}
                };
                Inspect(host,"StoryFlow","QuestFlowDialog",form=>{
                    Box(form,"FlowSearch").Text=Counter;
                    Get<ComboBox>(form,"FlowScope").SelectedItem="數值相符";
                    Btn(form,"FlowParent").PerformClick();
                    Need(Box(form,"FlowKey").Text=="DRIZZTFIGHT","Cannot inspect upstream");
                    timer.Start();
                    Btn(form,"FlowPeople").PerformClick();
                });
            }
            if(error!=null) throw error;
            Need(stage==4,"Incomplete event switch");
            Console.WriteLine("PASS upstream outside filter, changing event and clearing obsolete filters");
        }
        static void WalkFlows(Form host,bool first,string[] args)
        {
            var all=QuestFlow.For(first ? "BGEE" : "BG2EE");
            Inspect(host,"StoryFlow","QuestFlowDialog",dialog=>{
                var book=Get<ComboBox>(dialog,"FlowBook");
                var list=Get<ListBox>(dialog,"FlowList");
                var search=Box(dialog,"FlowSearch");
                var key=Box(dialog,"FlowKey");
                var chart=Get<Panel>(dialog,"FlowChart");
                Need(list.Items.Count==all.Length,"Unfiltered route count");
                dialog.Size=dialog.MinimumSize;
                var visited=new System.Collections.Generic.HashSet<QuestStep>();
                for(int b=1;b<=2;b++)
                {
                    book.SelectedIndex=b;
                    string prefix=first ? "龍矛｜" : "巴爾王座｜";
                    Func<QuestFlow,bool> belongs=item=>item.Title.StartsWith(prefix)==(b==2) ||
                        (!first && item.Title.StartsWith("觀察者堡壘｜"));
                    Need(list.Items.Count==all.Count(belongs),"Missing chapter routes including Watcher's Keep");
                    for(int f=0;f<list.Items.Count;f++)
                    {
                        list.SelectedIndex=f;
                        var item=(QuestFlow)list.SelectedItem;
                        Need(belongs(item) && chart.Controls.Count==item.Steps.Length,item.Title);
                        Need(!chart.HorizontalScroll.Visible,"Horizontal overflow "+item.Title);
                        for(int n=0;n<item.Steps.Length;n++)
                        {
                            Btn(dialog,"FlowNode"+(n+1)).PerformClick();
                            var step=item.Steps[n];
                            var scripts=StoryCatalog.Story(first ? "BGEE" : "BG2EE").Single(r=>r.Key==step.Key).Related
                                .Where(k=>k.StartsWith(StoryCatalog.Death))
                                .Concat(NpcPortrait.For(first ? "BGEE" : "BG2EE").Where(p=>p.Keys.Contains(step.Key))
                                    .Select(p=>StoryCatalog.Death+p.Script)).Distinct(StringComparer.OrdinalIgnoreCase).Count();
                            var related=Btn(dialog,"FlowPeople");
                            Need(related.Enabled==(scripts>0) && related.Text==(scripts==0 ? "尚無關聯" : "相關人物 "+scripts+"…"),
                                "Missing, duplicated or stale people for "+step.Key);
                            Need(key.Text==step.Key && Box(dialog,"FlowDetail").Text.Contains(step.Source) &&
                                Get<Label>(dialog,"FlowStepTitle").Text.Contains(step.Title) &&
                                Btn(dialog,"FlowParent").Enabled==(step.Parent!=0),"Lost node "+item.Title+" / "+n);
                            visited.Add(step);
                        }
                    }
                }
                Need(visited.Count==all.Sum(f=>f.Steps.Length),"Not all chapters inspected");
                search.Text=first ? "BD_TO_THE_BANK" : "SENDAICUTSCENE1";
                Need(key.Text==search.Text && list.Items.Count>0,"Missing expansion route");
                if(first)
                {
                    var results=chart.Controls.OfType<Button>().Where(c=>c.AccessibleName.Contains("BD_TO_THE_BANK = 2")).ToArray();
                    Need(results.Length==2,"Deposit reports were merged");
                    results[0].PerformClick();
                    string before=Get<Label>(dialog,"FlowStepTitle").Text;
                    Btn(dialog,"FlowShared").PerformClick();
                    Need(before!=Get<Label>(dialog,"FlowStepTitle").Text && key.Text==search.Text,"Same result navigation");
                }
                Picture(dialog,args[2],first ? "FlowBank" : "FlowSendai");
                book.SelectedIndex=1;
                Need(list.Items.Count==0 && key.Text=="","Expansion route still selected");
                search.Text=first ? "HELPFIREBEAD" : "AERIETRANSFORM";
                Need(key.Text==search.Text,"Missing main adventure");
                Console.WriteLine("PASS clicked "+visited.Count+" quest nodes across both books");
            });
        }
        static void First(Form host,WorldStateView world,string[] args,string root)
        {
            var data=SaveData.Parse(Slot.ReadGam(args[0]));
            data.Globals.Set(Counter,0);
            data.Globals.Set(Help,1);
            var original=data.Bytes;
            var path=Fixture(root,"000000021-戰後",original);
            var session=new SaveSession(path);
            session.Game.Globals.Set(Counter,12);
            session.Game.Globals.Remove(Help);
            var draft=session.Game.Bytes;
            data.Globals.Set(Counter,77);
            var compared=data.Bytes;
            var other=Fixture(root,"000000022-對照",compared);
            world.SetContext(GameProfile.All[0],session,null);
            world.SetComparison(other);
            var pages=Get<TabControl>(host,"WorldPages");
            pages.SelectedIndex=2;
            Box(host,"StorySearch").Text=Counter;
            FlowFilters(host,args);
            var routes=QuestFlow.For("BGEE").SelectMany(f=>f.Steps).ToArray();
            var missing=StoryCatalog.Story("BGEE").Select(r=>r.Key).Except(routes.Select(s=>s.Key)).ToArray();
            Need(missing.Length==0,"First game still missing "+missing.Length+" keys "+String.Join(" ",missing.Take(5)));
            FollowPeople(host,true,args);
            ChangeEvent(host);
            WalkFlows(host,true,args);
            Inspect(host,"StoryFlow","QuestFlowDialog",dialog=>{
                var key=Box(dialog,"FlowKey");
                var values=Box(dialog,"FlowValues");
                Need(key.Text==Counter && values.Text.Contains("已存　0") && values.Text.Contains("草稿　12") &&
                    values.Text.Contains("對照　77") && values.Text.Contains("未對照"),"Wrong selected record or slot labels");
                Need(Btn(dialog,"OpenFlowRecord").Enabled && Box(dialog,"FlowDetail").Text.Contains("DRIZZT"),
                    "Missing source for the selected branch");
                Need(!Btn(dialog,"FlowSources").Enabled,"No catalog should disable source lookup");
                Picture(dialog,args[2],"QuestFlow");
                var scope=Get<ComboBox>(dialog,"FlowScope");
                scope.SelectedItem="有草稿變更";
                Need(key.Text==Counter && Get<ListBox>(dialog,"FlowList").Items.Count>0,"Changed route filter lost draft");
                scope.SelectedIndex=0;
                var search=Box(dialog,"FlowSearch");
                search.Text="不可能找到的任務7777";
                Need(Get<ListBox>(dialog,"FlowList").Items.Count==0 && key.Text=="" && values.Text=="" &&
                    Box(dialog,"FlowDetail").Text=="" && !Btn(dialog,"OpenFlowRecord").Enabled &&
                    Get<Panel>(dialog,"FlowChart").Controls.Count==0,"Empty search retained an old branch");
                search.Text="崔斯特瑞姆";
                Need(Get<ListBox>(dialog,"FlowList").Items.Count>0,"Traditional alias failed");
                search.Text=Help.ToLowerInvariant();
                Need(key.Text==Help && values.Text.Contains("待刪除"),"Missing pending deletion");
                var nodes=Get<Panel>(dialog,"FlowChart").Controls.OfType<Button>().ToArray();
                Need(nodes.Length>1 && nodes.Select(n=>n.Left).Distinct().Count()>1,"Expected connected levels");
                nodes.First(n=>n.AccessibleName.Contains(Counter) && n.AccessibleName.Contains("12")).PerformClick();
                Need(key.Text==Counter && values.Text.Contains("草稿　12"),"Chart click lost the selected record");
                dialog.Size=dialog.MinimumSize;
                Picture(dialog,args[2],"QuestSmall");
                var canvas=Get<Panel>(dialog,"FlowChart");
                Need(!canvas.HorizontalScroll.Visible,"Diagram overflows at minimum size "+canvas.Size+" "+canvas.ClientSize+
                    " display="+canvas.DisplayRectangle+" last="+nodes.Last().Bounds);
                search.Text=Help;
                Btn(dialog,"FlowParent").PerformClick();
                Need(key.Text==Counter,"A child lost its parent");
                search.Text=Help.ToLowerInvariant();
                Btn(dialog,"OpenFlowRecord").PerformClick();
            });
            Need(Box(host,"StorySearch").Text==Help && pages.SelectedIndex==2,"Flow did not open the selected condition");
            Inspect(host,"StoryFlow","QuestFlowDialog",dialog=>{
                world.SetComparison(null);
                Need(dialog.DialogResult==DialogResult.Cancel,"Old comparison still active");
                Btn(dialog,"OpenFlowRecord").PerformClick();
            });
            Need(draft.SequenceEqual(session.Game.Bytes) && original.SequenceEqual(File.ReadAllBytes(path)) &&
                compared.SequenceEqual(File.ReadAllBytes(other)),"Browsing changed a draft or file");
            var clean=new SaveSession(path);
            world.SetContext(GameProfile.All[0],clean,null);
            pages.SelectedIndex=2;
            Box(host,"StorySearch").Text="CHAPTER";
            Inspect(host,"StoryFlow","QuestFlowDialog",dialog=>{
                Need(Box(dialog,"FlowKey").Text=="CHAPTER","Chapter did not open at the selected record");
                Get<ComboBox>(dialog,"FlowScope").SelectedItem="有草稿變更";
                Need(!Btn(dialog,"OpenFlowRecord").Enabled,"Empty draft filter offered unrelated choice");
            });
            Box(host,"StorySearch").Text="zzz-no-such-key";
            clean.Game.Globals.Set(Help,0);
            Inspect(host,"StoryFlow","QuestFlowDialog",dialog=>{
                var search=Box(dialog,"FlowSearch");
                var scope=Get<ComboBox>(dialog,"FlowScope");
                scope.SelectedItem="數值相符";
                search.Text=Help;
                Need(Box(dialog,"FlowKey").Text==Help && Box(dialog,"FlowValues").Text.Contains("參照　0") &&
                    !Btn(dialog,"FlowNextHit").Enabled,"Explicit zero did not match");
                search.Text="MAKEARMOR";
                Need(QuestFlow.For("BGEE").SelectMany(f=>f.Steps).Any(s=>s.Key==search.Text && s.Value==0) &&
                    clean.Game.Globals.Find(search.Text)==null && Box(dialog,"FlowKey").Text=="",
                    "Absent value matched as zero");
            });
            Inspect(host,"StoryFlow","QuestFlowDialog",dialog=>{
                var search=Box(dialog,"FlowSearch");
                search.Text=Counter;
                Need(Box(dialog,"FlowKey").Text==Counter && Box(dialog,"FlowValues").Text.Contains("未選對照"),
                    "Flow library requires a matching selected story or retains comparison");
                world.SetContext(GameProfile.All[0],session,null);
                Need(dialog.DialogResult==DialogResult.Cancel,"Changing slot did not invalidate diagram");
            });
            data.Globals.Set("SECONDENTRY1",5);
            var dup=data.Bytes;
            Encoding.ASCII.GetBytes("drizztgnolls").CopyTo(dup,SaveData.Parse(dup).Globals.Find("SECONDENTRY1").Offset);
            var ambiguous=new SaveSession(Fixture(root,"000000023-重名",dup));
            world.SetContext(GameProfile.All[0],ambiguous,null);
            pages.SelectedIndex=2;
            Box(host,"StorySearch").Text=Counter;
            Inspect(host,"StoryFlow","QuestFlowDialog",dialog=>{
                Need(Box(dialog,"FlowValues").Text.Contains("同名") && !Box(dialog,"FlowValues").Text.Contains("77"),
                    "Duplicate value was treated as evidence");
            });
            InstalledProfiles(host,world,session,args,true);
            pages.SelectedIndex=0;
            Application.DoEvents();
            var scan=Btn(host,"ScanGlobals");
            Need(scan.Visible && scan.Enabled && host.Enabled,"Unable to scan "+scan.Text+" / "+scan.Visible+" / "+host.Enabled);
            scan.PerformClick();
            var watch=System.Diagnostics.Stopwatch.StartNew();
            while(!scan.Enabled && watch.Elapsed.TotalSeconds<45)
            {
                Application.DoEvents();
                System.Threading.Thread.Sleep(15);
            }
            Need(scan.Enabled && scan.Text.Contains("重掃"),"Index not ready "+scan.Text+" / "+watch.Elapsed);
            pages.SelectedIndex=2;
            Box(host,"StorySearch").Text=Counter;
            bool reached=false;
            using(var timer=new Timer {Interval=40})
            {
                timer.Tick+=delegate {
                    var reference=Application.OpenForms["ReferenceDialog"];
                    if(reference==null) return;
                    timer.Stop();
                    reached=reference.Text.ToUpperInvariant().Contains(Counter);
                    reference.Close();
                };
                Inspect(host,"StoryFlow","QuestFlowDialog",dialog=>{
                    Need(Box(dialog,"FlowDetail").Text.Contains("本機有此引用"),"Source did not reflect loaded index");
                    timer.Start();
                    Btn(dialog,"FlowSources").PerformClick();
                });
            }
            Need(reached && draft.SequenceEqual(session.Game.Bytes),"Source jump changed the draft or lost its record");
            pages.SelectedIndex=3;
            FromProfile(host,"QuestFlowDialog","ProfileFlow",true);
            FromProfile(host,"ReferenceDialog","ProfileSources",false);
            Need(Box(host,"StoryKey").Text==Counter && draft.SequenceEqual(session.Game.Bytes) &&
                original.SequenceEqual(File.ReadAllBytes(path)),"Jump from profile changed draft or slot");
            Console.WriteLine("PASS installed NPC profile to quest chart and sources");
            Console.WriteLine("PASS BGEE flow anchor, branch search, labels, click, return, invalidation, ambiguous rows and unchanged files");
        }
        static void Second(Form host,WorldStateView world,string[] args,string root)
        {
            const string child="RESCUEDSVIRFCHILD";
            var data=SaveData.Parse(Slot.ReadGam(args[1]));
            data.Globals.Set(child,2);
            var session=new SaveSession(Fixture(root,"000000024-二代",data.Bytes));
            world.SetContext(GameProfile.All[1],session,null);
            Get<TabControl>(host,"WorldPages").SelectedIndex=2;
            Box(host,"StorySearch").Text=child;
            Inspect(host,"StoryFlow","QuestFlowDialog",dialog=>{
                Box(dialog,"FlowSearch").Text="觀察者堡壘";
                foreach(int b in new[]{0,1,2})
                {
                    Get<ComboBox>(dialog,"FlowBook").SelectedIndex=b;
                    Need(Get<ListBox>(dialog,"FlowList").Items.Cast<QuestFlow>()
                        .Count(f=>f.Title.StartsWith("觀察者堡壘｜"))==1,"Shared keep missing or duplicated in chapter "+b);
                }
            });
            FollowPeople(host,false,args);
            WalkFlows(host,false,args);
            Inspect(host,"StoryFlow","QuestFlowDialog",dialog=>{
                var nodes=Get<Panel>(dialog,"FlowChart").Controls.OfType<Button>()
                    .Where(b=>b.AccessibleName.Contains(child+" = 2")).ToArray();
                Need(nodes.Length>=2,"Lost alternatives with the same result");
                string details="";
                foreach(var node in nodes)
                {
                    node.PerformClick();
                    details+=Box(dialog,"FlowDetail").Text;
                    Need(Box(dialog,"FlowValues").Text.Contains("共用"),"Shared number claimed one result");
                }
                Need(details.Contains("死訊") && details.Contains("謝禮"),"Reward and death report not distinguishable");
                string last=Get<Label>(dialog,"FlowStepTitle").Text;
                Btn(dialog,"FlowShared").PerformClick();
                Need(Get<Label>(dialog,"FlowStepTitle").Text!=last && Box(dialog,"FlowKey").Text==child,
                    "Same-value navigation switched records or did not move");
                Picture(dialog,args[2],"QuestChild");
                Box(dialog,"FlowSearch").Text=Counter;
                Need(Get<ListBox>(dialog,"FlowList").Items.Count==0,"First campaign leaked into second");
            });
            Need(data.Bytes.SequenceEqual(session.Game.Bytes),"Viewing BG2 changed a value");
            InstalledProfiles(host,world,session,args,false);
            Console.WriteLine("PASS BG2 shared outcomes, no cross-game leakage");
        }
        static void InstalledProfiles(Form host,WorldStateView world,SaveSession session,string[] args,bool first)
        {
            string game=first ? "BGEE" : "BG2EE";
            var profiles=NpcPortrait.For(game);
            var flows=QuestFlow.For(game);
            var mapped=flows.SelectMany(f=>f.Steps).Select(s=>s.Key).Distinct().ToArray();
            Need(profiles.All(p=>p.Keys.All(k=>mapped.Contains(k))),"Unmapped biography in "+game);
            Need(profiles.Length>=(first ? 228 : 234),game+" story-linked profiles missing");
            var catalog=ResourceCatalog.Open(first ? args[3] : args[4],"zh_CN");
            var data=session.Game;
            var roster=StoryCatalog.Npcs(game,data,catalog,null).ToArray();
            var stories=StoryCatalog.Story(game).ToArray();
            var histories=NpcHistory.For(roster,stories,profiles,data.Globals,null);
            Need(!profiles.Any(p=>!catalog.CreatureScripts.Contains(p.Script,StringComparer.OrdinalIgnoreCase)),
                game+" missing installed profile code");
            var offline=StoryCatalog.Npcs(game,data,null,null).Select(r=>r.Key).ToArray();
            Need(profiles.All(p=>offline.Contains(StoryCatalog.Death+p.Script)),game+" offline roster missing portraits");
            Need(histories.Length==roster.Length && histories.Count(h=>h.Portrait!=null)==profiles.Length,
                game+" lost a roster member or profile");
            foreach(var h in histories)
            {
                var linked=stories.Where(s=>s.Related.Contains(h.Person.Key,StringComparer.OrdinalIgnoreCase)).Select(s=>s.Key);
                Need(!linked.Any() || h.Portrait!=null,h.Script+" has a story link but no profile");
                var curated=h.Portrait==null ? new string[0] : h.Portrait.Keys;
                var expected=new[]{h.Person.Key}.Concat(curated).Concat(linked).Distinct(StringComparer.OrdinalIgnoreCase);
                Need(h.Records.Select(r=>r.Key).SequenceEqual(expected),h.Script+" unknown or duplicate key or foreign record");
                Need(h.Records.Count(r=>r.Key.StartsWith(StoryCatalog.Death))==1,h.Script+" linked a different death record");
                if(h.Portrait!=null) Need(h.Portrait.Summary.Length>0 && h.Portrait.Title.Length>0 && curated.Length!=0 &&
                    curated.Distinct().Count()==curated.Length,h.Script+" bad portrait");
            }
            Console.WriteLine("PASS {0} {1} roster, {2} portraits, {3} curated links, {4} histories with {5} combined links",
                game,histories.Length,profiles.Length,profiles.Sum(p=>p.Keys.Length),histories.Count(h=>h.Records.Length>1),
                histories.Sum(h=>h.Records.Length-1));
            var draft=data.Bytes;
            world.SetContext(GameProfile.All[first ? 0 : 1],session,catalog);
            var pages=Get<TabControl>(host,"WorldPages");
            pages.SelectedIndex=2;
            Inspect(host,"StoryFlow","QuestFlowDialog",dialog=>{
                var search=Box(dialog,"FlowSearch");
                var list=Get<ListBox>(dialog,"FlowList");
                var total=Get<Label>(dialog,"FlowHits");
                int across=0;
                foreach(var p in profiles)
                {
                    var keys=p.Keys.Concat(stories.Where(r=>r.Related.Contains(StoryCatalog.Death+p.Script))
                        .Select(r=>r.Key)).Distinct().ToArray();
                    var expected=flows.Where(f=>f.Steps.Any(s=>keys.Contains(s.Key))).ToArray();
                    int hits=expected.Sum(f=>f.Steps.Count(s=>keys.Contains(s.Key)));
                    search.Text="@"+p.Script;
                    Need(hits>0 && list.Items.Cast<QuestFlow>().SequenceEqual(expected) &&
                        total.Text.EndsWith(" / "+hits) && keys.Contains(Box(dialog,"FlowKey").Text),
                        "Missing or unrelated route for "+p.Script);
                    var current=(QuestFlow)list.SelectedItem;
                    bool available=current.Book!=QuestBook.Both && expected.Any(f=>f.Book!=QuestBook.Both && f.Book!=current.Book);
                    var jump=Btn(dialog,"FlowOtherBook");
                    Need(jump.Visible==available,"Wrong cross-book availability for "+p.Script);
                    if(available)
                    {
                        var start=((QuestFlowDialog)dialog).Selection;
                        jump.PerformClick();
                        Need(((QuestFlow)list.SelectedItem).Book!=current.Book && keys.Contains(Box(dialog,"FlowKey").Text),
                            "Wrong cross-book actor for "+p.Script);
                        jump.PerformClick();
                        Need(list.SelectedItem==current && ((QuestFlowDialog)dialog).Selection==start,"Lost origin for "+p.Script);
                        across++;
                    }
                }
                Console.WriteLine("PASS {0} cross-book availability for {1} profiles, {2} return trips",game,profiles.Length,across);
                Console.WriteLine("PASS {0} exact route sets and hit counts for {1} profiles",game,profiles.Length);
            });
            pages.SelectedIndex=3;
            Box(host,"NpcSearch").Text=first ? "DRIZZT" : "C6DRIZZ2";
            if(first) SharedEvent(host,"KHALID","JAHEIRA","BD_SDD223",false);
            else SharedEvent(host,"VICONIA","KELDORN","VICONIAKELDORNFIGHT",true);
            if(first)
            {
                DornReturn(host,args[2],"ProfileFlow");
                DornReturn(host,args[2],"ProfileAllFlows");
                DornReturn(host,args[2],"ProfileAllFlows","DORN_AMBUSH");
                DornReturn(host,args[2],"ProfileAllFlows",query:"@ DORN");
                DornReturn(host,args[2],"ProfileAllFlows",StoryCatalog.Death+"DORN");
                BrowsePerson(host,"DORN","DORN_AMBUSH","BD_DORN_JOIN",args);
            }
            else
            {
                BrowsePerson(host,"NEERA","OHN_PLOT","OHN_NEERASUMMONED",args);
                BrowsePerson(host,"VICONIA","VICONIAMOVE","VICONIASUMMONED",args);
                SwitchPerson(host,"HURGISF","HURGISR");
            }
            Inspect(host,"NpcProfile","NpcProfileDialog",dialog=>{
                var search=Box(dialog,"ProfileSearch");
                var scope=Get<ComboBox>(dialog,"ProfileScope");
                var rosterBox=Get<ListBox>(dialog,"ProfilePeople");
                string id=first ? "SPRITE_IS_DEADDRIZZT" : "SPRITE_IS_DEADC6DRIZZ2";
                Need(Box(dialog,"ProfileId").Text==id && Btn(dialog,"ProfileSources").Enabled,"Missing profile or sources "+id);
                scope.SelectedItem="人物專題";
                Need(rosterBox.Items.Count==profiles.Length && Box(dialog,"ProfileId").Text==id,"Portrait selection shifted");
                if(first)
                {
                    search.Text=Counter;
                    Need(Box(dialog,"ProfileKey").Text==Counter,"No route to Drizzt");
                    dialog.Size=dialog.MinimumSize;
                    Picture(dialog,args[2],"ProfileSmall");
                }
                else
                {
                    Need(Box(dialog,"ProfileDetail").Text.Contains("共用"),"Shared graveyard code was not explained");
                    var rows=Get<DataGridView>(dialog,"ProfileRecords");
                    rows.CurrentCell=rows.Rows.Cast<DataGridViewRow>().Single(r=>(string)r.Tag=="BG1DRIZZTITEM").Cells[0];
                    var origin=Box(dialog,"ProfileDetail").Text;
                    Need(rows.CurrentRow.Cells[0].Value.ToString().Contains("延伸"),"Equipment needs a visible context label");
                    Need(origin.Contains("劇情頁相關紀錄") && !origin.Contains("人物專題"),"Misattributed equipment to graveyard");
                    search.Text="崔斯特瑞姆";
                    foreach(string script in new[]{"DRIZZT","C6DRIZZ","C6DRIZZ2"})
                        Need(rosterBox.Items.Cast<NpcHistory>().Any(h=>h.Script==script),"Missing Drizzt script "+script);
                    search.Text="C6DRIZZ";
                    Need(Box(dialog,"ProfileId").Text=="SPRITE_IS_DEADC6DRIZZ","Prefix took over original script");
                    Picture(dialog,args[2],"ProfileReunion");
                    scope.SelectedIndex=0;
                    search.Text="AMMERC04";
                    Need(Box(dialog,"ProfileId").Text==StoryCatalog.Death+"AMMERC04","Wrong mercenary");
                    search.Text="AMMERC03";
                    Btn(dialog,"ProfileOpen").PerformClick();
                }
            });
            if(!first) Need(Box(host,"NpcKey").Text=="SPRITE_IS_DEADAMMERC03","Similar names merged");
            Need(draft.SequenceEqual(session.Game.Bytes),"Roster changed active slot");
        }
        static void FromProfile(Form host,string target,string action,bool flow)
        {
            bool reached=false;
            using(var timer=new Timer {Interval=40})
            {
                timer.Tick+=delegate {
                    var next=Application.OpenForms[target];
                    if(next==null) return;
                    timer.Stop();
                    reached=flow ? Box(next,"FlowKey").Text==Counter : next.Text.ToUpperInvariant().Contains(Counter);
                    next.Close();
                };
                Inspect(host,"NpcProfile","NpcProfileDialog",dialog=>{
                    Box(dialog,"ProfileSearch").Text=Counter;
                    Need(Btn(dialog,action).Enabled,"Disabled "+action);
                    timer.Start();
                    Btn(dialog,action).PerformClick();
                });
            }
            Need(reached,"Incorrect profile target "+target);
        }
        static void VerifyRoutes(string game,string install)
        {
            var index=WorldReferences.Load(install,"zh_CN");
            var rules=StoryCatalog.Story(game).ToDictionary(r=>r.Key);
            var flows=QuestFlow.For(game);
            var unsupported=new System.Collections.Generic.List<string>();
            Need(flows.Length>0 && flows.Select(f=>f.Title).Distinct().Count()==flows.Length,"Missing or duplicate quest");
            foreach(var flow in flows)
            {
                Need(flow.Steps.Length>=2 && flow.Summary.Length>0,flow.Title);
                for(int i=0;i<flow.Steps.Length;i++)
                {
                    var step=flow.Steps[i];
                    string id=flow.Title+" / "+step.Title+" / "+step.Key;
                    Need(step.Parent>=0 && step.Parent<=i && step.Kind.Length!=0 && step.Note.Length!=0,id+" malformed");
                    int p=i;
                    while(p>0 && p!=step.Parent) p=flow.Steps[p-1].Parent;
                    Need(p==step.Parent,id+" branch crosses an unrelated subtree");
                    Need(rules.ContainsKey(step.Key),id+" unknown key");
                    var rule=rules[step.Key];
                    Need(step.Value==null || rule.Choices.Any(c=>c.Value==step.Value),id+" unmapped value");
                    Need(rule.Sources.Split('、').Contains(step.Source) &&
                        index.Sources(step.Key).Contains(step.Source,StringComparer.OrdinalIgnoreCase),
                        id+" missing source "+step.Source);
                    if(step.Value.HasValue)
                    {
                        var refs=index.Details(step.Key).Where(r=>String.Equals(r.Source,step.Source,StringComparison.OrdinalIgnoreCase)).ToArray();
                        bool explicitValue=refs.Any(r=>r.Kind=="寫入" && r.Value==step.Value || r.Evaluate(step.Value)==true);
                        bool increment=step.Key==Counter && step.Value==13 && refs.Any(r=>r.Evaluate(12)==true) &&
                            refs.Any(r=>r.Kind=="增減" && r.Value==1);
                        if(!explicitValue && !increment) unsupported.Add(id+"="+step.Value+" in "+step.Source);
                    }
                }
            }
            var steps=flows.SelectMany(f=>f.Steps).ToArray();
            var relations=NpcRelation.For(game);
            var actors=NpcPortrait.For(game).Select(p=>p.Script).Concat(new[]{NpcRelation.Player}).ToArray();
            Need(relations.Length==(game=="BGEE" ? 18 : 17) &&
                relations.Select(l=>String.Join("/",new[]{l.Left,l.Right}.OrderBy(z=>z))).Distinct().Count()==relations.Length,
                "Missing or duplicated relationship");
            foreach(var link in relations)
            {
                Need(actors.Contains(link.Left) && actors.Contains(link.Right) && link.Left!=link.Right &&
                    link.Other(link.Right)==link.Left && link.Other(link.Left)==link.Right,"Broken pair "+link.Right);
                foreach(string key in link.Keys)
                    Need(steps.Any(s=>s.Key==key) && rules.ContainsKey(key),"No evidence for "+key);
            }
            var relationKeys=relations.SelectMany(l=>l.Keys).Distinct().ToArray();
            Need(rules.Keys.Where(k=>k.EndsWith("ROMANCEACTIVE")).All(relationKeys.Contains),"Missing romance");
            Console.WriteLine("PASS "+game+" relations "+relations.Length+", flags "+relationKeys.Length+
                ", nodes "+steps.Count(s=>relationKeys.Contains(s.Key)));
            int missing=0, fallback=0, located=0, multiple=0, partial=0, derived=0;
            foreach(var step in steps)
            {
                var places=BranchEvidence.Locate(index,step.Key,step.Source,step.Value);
                if(places.Length==0) { missing++; continue; }
                if(places.Length>1) multiple++;
                if(places.All(p=>p.Conditions.Length==0)) partial++;
                if(places.Any(p=>p.Exact)) located++;
                else if(places.All(p=>p.Derived)) derived++;
                else fallback++;
                foreach(var place in places)
                {
                    Need(place.Conditions.All(c=>c.Instruction.Source.Equals(step.Source,StringComparison.OrdinalIgnoreCase)) &&
                        place.Actions.All(a=>a.Instruction.Source.Equals(step.Source,StringComparison.OrdinalIgnoreCase)),
                        "Branch crossed the selected source "+step.Source);
                    Func<string,bool> key=k=>String.Equals(k,step.Key,StringComparison.OrdinalIgnoreCase);
                    bool exact=place.Exact && step.Value.HasValue;
                    Need(place.Conditions.Any(c=>(key(c.Name) || key(c.Instruction.RightKey)) &&
                            (!exact || c.Instruction.Evaluate(step.Value)==true)) ||
                        place.Actions.Any(a=>key(a.Name) && (!exact ||
                            (a.Instruction.Kind=="寫入" && a.Instruction.Value==step.Value))),
                        "Unrelated candidate "+step.Source+" "+step.Key+" "+step.Value+" "+place.Label);
                }
            }
            Need(missing==0 && fallback==0 && derived==(game=="BGEE" ? 1 : 0),"Missing branch evidence in "+game);
            Console.WriteLine("PASS diagnosis {0}: {1} nodes, {2} matching, {3} derived, {4} no position, {5} multiple, {6} nodes without parsed checks",
                game,steps.Length,located,derived,missing,multiple,partial);
            if(game=="BG2EE")
            {
                foreach(var step in steps.Where(s=>s.Key.StartsWith("BD_SOD_IMPORT_") &&
                    s.Source!="BDSODIMP.BCS" && s.Value==1))
                {
                    var local=index.Details(step.Key).Where(r=>String.Equals(r.Source,step.Source,StringComparison.OrdinalIgnoreCase));
                    Need(local.Any(r=>r.Evaluate(1)==true) && local.Any(r=>r.Kind=="寫入" && r.Value==2),
                        "Destination must check 1 and set 2 for "+step.Key);
                }
                foreach(var step in steps.Where(s=>s.Key.EndsWith("SUMMONED") && s.Value>0))
                {
                    var local=index.Details(step.Key).Where(r=>String.Equals(r.Source,step.Source,StringComparison.OrdinalIgnoreCase));
                    Need(step.Source=="AR4500.BCS" ? local.Any(r=>r.Evaluate(1)==true) :
                        local.Any(r=>r.Kind=="寫入" && r.Value==step.Value),"Summon stage provenance "+step.Key+" "+step.Source);
                }
            }
            var speakers=NpcPortrait.For(game).Where(p=>p.Dialogue!=null).ToArray();
            Need(speakers.Length>=(game=="BGEE" ? 41 : 69),"Missing dialogue profiles");
            foreach(var speaker in speakers)
                foreach(string key in speaker.Keys)
                    Need(steps.Any(s=>s.Key==key && s.Source==speaker.Dialogue) &&
                        index.Sources(key).Contains(speaker.Dialogue,StringComparer.OrdinalIgnoreCase),
                        "Unverified dialogue "+speaker.Script+" "+key);
            Console.WriteLine("PASS {0} {1} dialogue profiles, {2} references",game,speakers.Length,speakers.Sum(p=>p.Keys.Length));
            Need(unsupported.Count==0,"Inspect value evidence: "+String.Join(" / ",unsupported));
            Console.WriteLine("PASS {0} base {1}, expansion {2}, shared {3}, {4} values supported, {5} conditions without a map",game,
                flows.Count(f=>f.Book==QuestBook.Main),flows.Count(f=>f.Book==QuestBook.Expansion),flows.Count(f=>f.Book==QuestBook.Both),
                steps.Count(s=>s.Value.HasValue),rules.Keys.Except(steps.Select(s=>s.Key)).Count());
            Console.WriteLine("PASS {0} {1} flows, {2} steps, {3} distinct story keys, {4} sources",game,
                flows.Length,steps.Length,steps.Select(s=>s.Key).Distinct().Count(),steps.Select(s=>s.Source).Distinct().Count());
        }
        [STAThread]
        static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Control.CheckForIllegalCrossThreadCalls=true;
            string root=Path.Combine(args[2],"Map-"+Guid.NewGuid().ToString("N"));
            try
            {
                using(var host=new Form {ShowInTaskbar=false,StartPosition=FormStartPosition.Manual,
                    Location=new Point(-5000,-5000),ClientSize=new Size(920,445),Font=new Font("Microsoft JhengHei UI",10)})
                {
                    var world=new WorldStateView(new Preferences()) {Dock=DockStyle.Fill};
                    host.Controls.Add(world);
                    Exception failure=null;
                    Application.ThreadException+=delegate(object sender,System.Threading.ThreadExceptionEventArgs e) {
                        failure=e.Exception;
                        Application.ExitThread();
                    };
                    host.Shown+=delegate {
                        try
                        {
                            SpeakerProfiles();
                            Relations(host,world,args,root);
                            Profiles(host,world,args,root);
                            First(host,world,args,root);
                            Second(host,world,args,root);
                        }
                        catch(Exception ex) {failure=ex;}
                        finally {host.Close();}
                    };
                    Application.Run(host);
                    if(failure!=null) throw failure;
                    var ice=QuestFlow.For("IWDEE");
                    Need(ice.Any(f=>f.Book==QuestBook.Trials) &&
                        !ice.Intersect(QuestFlow.For("BGEE").Concat(QuestFlow.For("BG2EE"))).Any() &&
                        QuestFlow.For("unknown").Length==0,"Unsupported or mixed campaign");
                    VerifyRoutes("BGEE",args[3]);
                    VerifyRoutes("BG2EE",args[4]);
                }
                return 0;
            }
            catch(Exception ex) {Console.Error.WriteLine(ex);return 1;}
            finally {if(Directory.Exists(root)) Directory.Delete(root,true);}
        }
    }
}
