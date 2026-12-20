using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using System.Xml.Linq;

// Run with the built editor, BGEE Prologue slot 27 GAM and BGEE installation path.
// The child process has a private application directory, preferences and backup root.
internal static class WorldBuildChecks
{
    static void Need(bool ok,string message) { if (!ok) throw new InvalidDataException(message); }

    static T Get<T>(Control parent,string name) where T : Control
    {
        return parent.Controls.Find(name,true).OfType<T>().Single();
    }

    static void WaitFor(Func<bool> ready,string what)
    {
        var clock = Stopwatch.StartNew();
        while (!ready())
        {
            if (clock.Elapsed.TotalSeconds > 40) throw new TimeoutException(what);
            Application.DoEvents();
            Thread.Sleep(20);
        }
    }

    static ComboBox SwitchUi(Form window,bool english)
    {
        Need(window.Controls.Find("UiLanguage",true).Length==1,"Missing independent UI language picker in "+window.Name);
        var picker=Get<ComboBox>(window,"UiLanguage");
        Need(picker.Enabled && picker.Visible && picker.Items.Count==2,"UI language switch inaccessible");
        picker.SelectedIndex=english ? 1 : 0;
        window.Update();
        Need(picker.Text==(english ? "English" : "繁體中文"),"Wrong UI selection");
        return picker;
    }

    static void VerifyShell(Form editor,string language,bool restored)
    {
        var type=editor.GetType();
        Func<string,object> field=name=>type.GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(editor);
        var session=field("session");
        var catalog=field("catalog");
        var games=Get<ComboBox>(editor,"Game");
        var slots=Get<ComboBox>(editor,"Slot");
        var actors=Get<ComboBox>(editor,"Actor");
        var game=games.SelectedItem;
        var slot=slots.SelectedItem;
        var actor=actors.SelectedItem;
        var tabs=Get<TabControl>(editor,"Pages");
        Need(editor.Controls.Find("UiLanguage",true).Length==1,"Missing shell UI language selector");
        Need(Get<ComboBox>(editor,"UiLanguage").SelectedIndex==(restored ? 1 : 0),"Incorrect persisted or fallback UI");
        editor.Size=editor.MinimumSize;
        foreach(bool english in new[]{true,false,true})
        {
            var picker=SwitchUi(editor,english);
            Need(slot!=null && actor!=null && session==field("session") && catalog!=null && catalog==field("catalog") &&
                games.SelectedItem==game && slots.SelectedItem==slot && actors.SelectedItem==actor &&
                (string)Get<ComboBox>(editor,"Language").SelectedItem==language && tabs.SelectedIndex==5 &&
                !Get<Button>(editor,"Save").Enabled,"Language changed game, resources, draft, actor or slot");
            Need(tabs.TabPages[5].Text==(english ? "World & variables" : "世界狀態與遊戲變數") &&
                Get<Button>(editor,"Save").Text==(english ? "Save" : "儲存存檔") &&
                Get<Button>(editor,"LoadCatalog").Text==(english ? "Load data" : "載入圖鑑") &&
                Get<Label>(editor,"GameTitle").Text==(english ? "Baldur's Gate" : "柏德之門 1"),"Stale shell");
            Need(!picker.RectangleToScreen(picker.ClientRectangle).IntersectsWith(games.RectangleToScreen(games.ClientRectangle)) &&
                editor.RectangleToScreen(editor.ClientRectangle).Contains(picker.RectangleToScreen(picker.ClientRectangle)),
                "Overlapping or clipped language selector");
        }
        Console.WriteLine("PASS UI fallback, live shell toggle, exact party, session, slot and catalog "+language);
    }

    static byte[] Draft(Form editor)
    {
        const BindingFlags access=BindingFlags.NonPublic|BindingFlags.Instance;
        var session=editor.GetType().GetField("session",access).GetValue(editor);
        var data=session.GetType().GetProperty("Game",access).GetValue(session,null);
        return (byte[])((byte[])data.GetType().GetProperty("Bytes").GetValue(data,null)).Clone();
    }

    static void VerifyDornLanguage(Form editor)
    {
        int stage=0;
        Exception problem=null;
        var world=Get<TabControl>(editor,"WorldPages");
        world.SelectedIndex=3;
        Get<TextBox>(editor,"NpcSearch").Text="DORN";
        using(var timer=new System.Windows.Forms.Timer {Interval=60})
        {
            timer.Tick+=delegate {
                var window=Application.OpenForms.Cast<Form>().LastOrDefault(f=>f.Visible && f.Modal);
                if(window==null) return;
                timer.Stop();
                try
                {
                    stage++;
                    window.Size=window.MinimumSize;
                    if(stage==2)
                    {
                        var scope=Get<ComboBox>(window,"ProfileScope");
                        var filter=scope.SelectedItem;
                        foreach(bool english in new[]{true,false,true})
                        {
                            SwitchUi(window,english);
                            Need(Get<TextBox>(window,"ProfileId").Text=="SPRITE_IS_DEADDORN" &&
                                Get<TextBox>(window,"ProfileKey").Text=="BD_DORN_JOIN" && scope.SelectedItem==filter &&
                                Get<Label>(window,"ProfileTitle").Text.Contains(english ? "Dorn" : "多恩") &&
                                Get<Button>(window,"ProfileAllFlows").Text==(english ? "All quests…" : "此人任務…"),
                                "Lost linked Dorn profile");
                        }
                        var grid=Get<DataGridView>(window,"ProfileRecords");
                        Need(grid.CurrentRow.Displayed,"Dorn selection is outside the visible rows after switching");
                        timer.Start();
                        Get<Button>(window,"ProfileAllFlows").PerformClick();
                        return;
                    }
                    var book=Get<ComboBox>(window,"FlowBook");
                    var jump=Get<Button>(window,"FlowOtherBook");
                    var banner=jump.Parent;
                    var heading=banner.Controls.OfType<TableLayoutPanel>().Single().Controls.OfType<Label>().Single();
                    Action checkHeader=delegate {
                        var visible=banner.RectangleToScreen(banner.ClientRectangle);
                        Need(visible.Contains(heading.RectangleToScreen(heading.ClientRectangle)) &&
                            visible.Contains(jump.RectangleToScreen(jump.ClientRectangle)) && jump.Visible &&
                            TextRenderer.MeasureText(jump.Text,jump.Font).Width<jump.Width,
                            "Clipped quest banner "+visible+" / "+heading.Bounds+" / "+jump.Bounds);
                    };
                    var key=Get<TextBox>(window,"FlowKey");
                    var list=Get<ListBox>(window,"FlowList");
                    var title=Get<Label>(window,"FlowStepTitle");
                    Need(Get<TextBox>(window,"FlowSearch").Text=="@DORN","Lost actor search");
                    if(stage==1)
                    {
                        book.SelectedIndex=1;
                        Get<Button>(window,"FlowNextHit").PerformClick();
                        Need(key.Text=="DORNPLOT" && title.Text.Contains("Dorn investigates"),"Wrong translated origin "+title.Text);
                        checkHeader();
                        Need(jump.Text=="Dragonspear" && heading.Text.Contains("Quest map"),"Missing English campaign label");
                        jump.PerformClick();
                        var route=list.SelectedItem;
                        SwitchUi(window,false);
                        checkHeader();
                        Need(key.Text=="BD_DORN_JOIN" && route==list.SelectedItem && jump.Text=="回原分支" &&
                            book.SelectedIndex==2,"Lost cross-book destination");
                        timer.Start();
                        Get<Button>(window,"FlowPeople").PerformClick();
                    }
                    else
                    {
                        Need(key.Text=="BD_DORN_JOIN" && jump.Text=="Return" && book.SelectedIndex==2 &&
                            title.Text.Contains("Dorn") && TextRenderer.MeasureText(jump.Text,jump.Font).Width<jump.Width,
                            "Lost return after profile");
                        checkHeader();
                        jump.PerformClick();
                        Need(book.SelectedIndex==1 && key.Text=="DORNPLOT" && title.Text.Contains("Dorn investigates") &&
                            Get<TextBox>(window,"FlowValues").Text.Contains("Reference") &&
                            Get<Button>(window,"FlowNode3").AccessibleName.Contains("Dorn investigates"),"Wrong return node");
                        window.Close();
                    }
                }
                catch(Exception e){problem=e;timer.Stop();window.Close();}
            };
            InspectModal(editor,"NpcProfile",profile=>{
                var query=Get<TextBox>(profile,"ProfileSearch");
                var record=Get<TextBox>(profile,"ProfileKey");
                var source=Get<TextBox>(profile,"ProfileDetail");
                query.Text="BD_DORN_JOIN";
                bool linked=record.Text=="BD_DORN_JOIN" && source.Text.Contains("Profile");
                query.Text="Dorn – recruitment";
                bool first=record.Text=="DORNPARTY";
                query.Text="Dorn – after captivity";
                Need(linked && first && record.Text=="BD_DORN_JOIN","English profile association="+linked+
                    ", recruitment="+first+", after captivity="+record.Text);
                SwitchUi(profile,false);
                Need(record.Text=="BD_DORN_JOIN" && source.Text.Contains("人物專題") &&
                    query.Text=="Dorn – after captivity","English filter was lost on switch");
                SwitchUi(profile,true);
                Get<TextBox>(profile,"ProfileSearch").Text="DORN";
                timer.Start();
                Get<Button>(profile,"ProfileAllFlows").PerformClick();
            });
        }
        if(problem!=null) throw problem;
        Need(stage==3 && Get<ComboBox>(editor,"UiLanguage").SelectedIndex==1,"UI changes did not reach owner");
        world.SelectedIndex=2;
        Console.WriteLine("PASS live Dorn book, profile, record, return and owner language");
    }

    static void VerifyLanguage(Form editor,string language)
    {
        var world=Get<TabControl>(editor,"WorldPages");
        world.SelectedIndex=3;
        InspectModal(editor,"NpcDialogues",search=>{
            Get<TextBox>(search,"DialogueQuery").Text="#2459";
            var find=Get<Button>(search,"FindDialogue");
            find.PerformClick();
            WaitFor(()=>find.Enabled,"No localized results");
            var hits=Get<DataGridView>(search,"DialogueHits");
            int row=Enumerable.Range(0,hits.RowCount).Single(i=>(string)hits[0,i].Value=="DRIZZT.DLG" &&
                (string)hits[1,i].Value=="6 / 9");
            Need(hits[3,row].Value.ToString().Contains(language=="zh_CN" ? "保持和平" :
                "return peace to these lands"),"Wrong installed language for #2459 "+language);
        });
        world.SelectedIndex=2;
        Get<TextBox>(editor,"StorySearch").Text="BD_TO_THE_BANK";
        var choices=Get<ComboBox>(editor,"StoryChoice");
        choices.SelectedItem=choices.Items.Cast<object>().Single(c=>c.ToString().StartsWith("2 "));
        var selection=choices.SelectedItem;
        Need(Get<Button>(editor,"StoryFlow").Text=="Quest map…" && choices.Text.Contains("Reported the deposit"),
            "Missing translated story view "+choices.Text);
        foreach(bool english in new[]{false,true})
        {
            SwitchUi(editor,english);
            Need(choices.SelectedItem==selection && choices.Text.Contains(english ? "Reported the deposit" : "已回報押金存入") &&
                Get<TextBox>(editor,"StoryKey").Text=="BD_TO_THE_BANK" && Get<Button>(editor,"StoryApply").Enabled &&
                !Get<Button>(editor,"Save").Enabled,"Switch changed pending story choice");
        }
        Get<Button>(editor,"StoryApply").PerformClick();
        Need(Get<Button>(editor,"Save").Enabled,"No Teera draft");
        var draft=Draft(editor);
        SwitchUi(editor,false);
        Need(Get<Button>(editor,"Save").Enabled && draft.SequenceEqual(Draft(editor)),"Switch dropped unsaved changes");
        SwitchUi(editor,true);
        VerifyDornLanguage(editor);
        var caption=Get<TextBox>(editor,"StorySearch").Parent.Controls.OfType<Label>().Single();
        Need(TextRenderer.MeasureText(caption.Text,caption.Font).Width<=caption.ClientSize.Width,
            "Search caption wraps at minimum width");
        Need(draft.SequenceEqual(Draft(editor)),"Dorn browsing changed Teera or other draft bytes");
        Need(Get<TextBox>(editor,"StoryKey").Text=="BD_TO_THE_BANK" && Get<Button>(editor,"StoryUndo").Enabled &&
            Get<Button>(editor,"Save").Enabled,"Lost Teera draft after Dorn");
        InspectModal(editor,"StoryFlow",flow=>{
            Get<TextBox>(flow,"FlowSearch").Text="All the Way to the Bank";
            Need(Get<Label>(flow,"FlowTitle").Text.Contains("All the Way to the Bank"),"English quest search failed");
            Get<TextBox>(flow,"FlowSearch").Text="回報遇竊後已補繳";
            var current=Get<Label>(flow,"FlowStepTitle");
            Need(current.Text.Contains("Repaid"),"Expected Teera reply 15 title");
            SwitchUi(flow,false);
            Need(current.Text.Contains("回報遇竊後已補繳") && Get<TextBox>(flow,"FlowValues").Text.Contains("草稿　2"),
                "Lost exact Teera node");
            InspectModal(flow,"FlowGuide",guide=>{
                var places=Get<ComboBox>(guide,"GuidePlaces");
                Need(places.Items.Count==1 && places.Text.Contains("回應 15") &&
                    Get<TextBox>(guide,"GuideGates").Text.ToUpperInvariant().Contains("BD_ZELMA_PICKPOCKETED"),
                    "Crossed Teera replies in "+language);
                var mode=Get<ComboBox>(guide,"GuideMode");
                mode.SelectedIndex=1;
                Need(places.Items.Count==2 && !Get<Button>(guide,"GuideJump").Enabled,"Missing Teera writers");
                foreach(int reply in new[]{14,15})
                {
                    places.SelectedItem=places.Items.Cast<object>().Single(p=>p.ToString().Contains("BDTEERA.DLG　狀態 7　回應 "+reply));
                    Need(Get<TextBox>(guide,"GuideGates").Text.ToUpperInvariant().Contains("BD_ZELMA_PICKPOCKETED")==
                        (reply==15),"Wrong theft condition in "+language);
                    int selected=places.SelectedIndex;
                    SwitchUi(guide,true);
                    var gates=Get<TextBox>(guide,"GuideGates");
                    Need(mode.SelectedIndex==1 && mode.Text.Contains("Possible writes") && places.SelectedIndex==selected &&
                        places.Text.Contains("BDTEERA.DLG") && places.Text.Contains("State 7") && places.Text.Contains("Reply "+reply) &&
                        gates.Text.ToUpperInvariant().Contains("BD_ZELMA_PICKPOCKETED")== (reply==15) &&
                        gates.Text.Contains("Player reply") && !Get<Button>(guide,"GuideJump").Enabled,
                        "Language changed writer, gates or navigation: "+places.Text+" / "+gates.Text);
                    if(reply==15) Need(gates.Text.Contains(language=="en_US" ? "covered the deposit" : "把押金补上了"),
                        "English UI changed the game dialogue: "+gates.Text);
                    SwitchUi(guide,false);
                    Need(places.SelectedIndex==selected && places.Text.Contains("回應 "+reply),"Writer lost on return");
                }
                mode.SelectedIndex=2;
                places.SelectedItem=places.Items.Cast<object>().Single(p=>p.ToString().Contains("BDTEERA.DLG　狀態 14　回應 32"));
                SwitchUi(guide,true);
                Need(mode.SelectedIndex==2 && places.Text.Contains("State 14") && places.Text.Contains("Reply 32") &&
                    !Get<Button>(guide,"GuideJump").Enabled,"Missing reader in "+language);
                var filter=Get<ComboBox>(guide,"GuideFilter");
                filter.SelectedIndex=1;
                SwitchUi(guide,false);
                SwitchUi(guide,true);
                Need(filter.SelectedIndex==1 && places.Text.Contains("Reply 15") && Get<Button>(guide,"GuideJump").Enabled &&
                    Get<TextBox>(guide,"GuideDetail").Text.Contains("Repaid after theft") && draft.SequenceEqual(Draft(editor)),
                    "Lost filtered step, draft or jump");
            });
            Need(current.Text.Contains("Repaid") && Get<TextBox>(flow,"FlowSearch").Text=="回報遇竊後已補繳",
                "Guide toggle lost owner step or query");
        });
        Get<Button>(editor,"StoryUndo").PerformClick();
        SwitchUi(editor,true);
        world.SelectedIndex=0;
        Need(!Get<Button>(editor,"Save").Enabled,"Language check dirtied slot");
        Console.WriteLine("PASS "+language+" matching Teera writes 14/15, read 32 and draft undo");
    }

    static void Verify(string root,string language=null,bool restored=false)
    {
        Need(root == AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\'),"Mismatched test folder");
        string slot = Path.Combine(root,"save","000000027-Test","BALDUR.GAM");
        var original = File.ReadAllBytes(slot);
        string settings = Path.Combine(root,"使用設定.xml");
        var assembly = Assembly.LoadFrom(Path.Combine(root,"Editor.exe"));
        var type = assembly.GetType("ThreeRealms.EditorForm",true);
        for (int pass = 0; pass < (language==null ? 7 : restored ? 1 : 2); pass++)
        using (var editor = (Form)Activator.CreateInstance(type,true))
        {
            editor.ShowInTaskbar = false;
            editor.StartPosition = FormStartPosition.Manual;
            editor.Location = new Point(-6000,-6000);
            editor.Show();
            var tabs = Get<TabControl>(editor,"Pages");
            tabs.SelectedIndex = 5;
            var scan = Get<Button>(editor,"ScanGlobals");
            WaitFor(() => scan.Enabled, "Catalog or slot not loaded");
            var current = type.GetField("session",BindingFlags.Instance | BindingFlags.NonPublic);
            Func<bool> isolated = () => {
                object session = current.GetValue(editor);
                return session != null && String.Equals(slot,(string)session.GetType().GetProperty("Target",
                    BindingFlags.Instance | BindingFlags.NonPublic).GetValue(session,null),StringComparison.OrdinalIgnoreCase);
            };
            Need(isolated(),"Refusing to edit a slot outside the sandbox");
            var search = Get<TextBox>(editor,"GlobalSearch");
            var save = Get<Button>(editor,"Save");
            if (pass == 0)
            {
                scan.PerformClick();
                WaitFor(() => scan.Enabled && scan.Text != "查詢中…","Reference index not ready");
                Need(scan.Text==(restored ? "Reindex" : "重掃腳本索引"),"Index failed to load, button " + scan.Text +
                    " visible=" + scan.Visible + " page=" + tabs.SelectedIndex + " title=" + tabs.SelectedTab.Text +
                    " summary=" + Get<Label>(editor,"GlobalSummary").Text);
                if(language!=null)
                {
                    VerifyShell(editor,language,restored);
                    VerifyLanguage(editor,language);
                }
                search.Text = "DREAM";
                Need(Get<TextBox>(editor,"GlobalName").Text == "DREAM","Exact search chose " +
                    Get<TextBox>(editor,"GlobalName").Text + " instead of DREAM");
                if(language!=null)
                {
                    var dream=Get<DataGridView>(editor,"GlobalList").CurrentRow;
                    Need((string)dream.Cells[1].Value=="DREAM" && (string)dream.Cells[2].Value=="-1" &&
                        (string)dream.Cells[3].Value=="-1" && !save.Enabled && isolated(),"Expected original DREAM");
                    if(restored)
                    {
                        editor.Close();
                        Console.WriteLine("PASS "+language+" restored DREAM=-1, #2459 and Teera reply 15 in fresh process");
                        return;
                    }
                }
                Get<Button>(editor,"StarGlobal").PerformClick();
                Need(!save.Enabled,"Favorite caused a pending save");
                using (var timer = new System.Windows.Forms.Timer { Interval = 100 })
                {
                    timer.Tick += delegate {
                        timer.Stop();
                        Form modal = Application.OpenForms.Cast<Form>().Single(f => f.Name == "VariableDialog");
                        Get<TextBox>(modal,"VariableValue").Text = "0";
                        Get<Button>(modal,"ApplyVariable").PerformClick();
                    };
                    timer.Start();
                    Get<Button>(editor,"EditGlobal").PerformClick();
                }
                Need(save.Enabled && isolated(),"Incorrect save target");
                if(language==null) VerifyStoryDiscovery(editor,root,slot,isolated);
                save.PerformClick();
                Need(!save.Enabled && isolated(),"Editor did not reload the isolated slot");
                string backup = Directory.GetFiles(Path.Combine(root,"備份"),"BALDUR.GAM",SearchOption.AllDirectories).Single();
                Need(File.ReadAllBytes(backup).SequenceEqual(original),"Original bytes missing from backup");
                var expected = (byte[])original.Clone();
                int start = BitConverter.ToInt32(original,0x38);
                int row = Enumerable.Range(0,BitConverter.ToInt32(original,0x3c))
                    .Select(i => start+i*84).Single(at => System.Text.Encoding.ASCII.GetString(original,at,32).TrimEnd('\0')=="DREAM");
                Array.Clear(expected,row+0x28,4);
                Need(File.ReadAllBytes(slot).SequenceEqual(expected),"Unexpected changes outside DREAM");
            }
            else
            {
                Get<ListBox>(editor,"GlobalGroups").SelectedIndex = 1;
                var grid = Get<DataGridView>(editor,"GlobalList");
                Need(grid.RowCount == 1 && (string)grid[1,0].Value=="DREAM" && (string)grid[2,0].Value=="0" &&
                    (string)grid[3,0].Value=="0" && !save.Enabled,"Second startup did not restore favorites and committed value");
                if(language!=null)
                {
                    var prefs=XElement.Load(settings);
                    var second=prefs.Elements("profile").Single(p=>(string)p.Attribute("id")=="BG2EE");
                    Need((string)second.Attribute("language")=="en_US" &&
                        second.Elements("favorite").Any(f=>(string)f.Attribute("name")=="CHAPTER"),
                        "Lost existing game language or favorite");
                    Need((string)prefs.Attribute("uiLanguage")=="en" &&
                        (string)prefs.Elements("profile").Single(p=>(string)p.Attribute("id")=="BGEE").Attribute("language")==language &&
                        Get<ComboBox>(editor,"UiLanguage").SelectedIndex==1,"UI not retained independently of TLK");
                    editor.Close();
                    Console.WriteLine("PASS "+language+" #2459, Teera reply 15, DREAM=-1 to 0 and reopened");
                    return;
                }
                var world = Get<TabControl>(editor,"WorldPages");
                Need(world.TabPages.Count==4,"Built editor is missing story and NPC pages");
                if (pass == 1)
                {
                    var prior = File.ReadAllBytes(slot);
                    var otherFiles = Directory.GetFiles(Path.GetDirectoryName(slot)).Where(path=>!String.Equals(path,slot,StringComparison.OrdinalIgnoreCase))
                        .ToDictionary(path=>Path.GetFileName(path),File.ReadAllBytes);
                    Func<string,bool> intact = file=>otherFiles.All(pair=>
                        File.ReadAllBytes(Path.Combine(Path.GetDirectoryName(file),pair.Key)).SequenceEqual(pair.Value));
                    world.SelectedIndex = 1;
                    VerifyInheritanceOverview(editor,slot,false);
                    world.SelectedIndex = 2;
                    VerifyNewAdventures(editor,world,slot,true);
                    VerifyQuestFlow(editor,world,slot,"DORN_AMBUSH","AR5600.BCS");
                    VerifyQuestFlow(editor,world,slot,"BD_ASHA_DUEL","BDEXDUEL.BCS");
                    VerifyPersonRoutes(editor,world,slot,"DORN","DORN_AMBUSH","BD_DORN_JOIN");
                    VerifyQuestFlow(editor,world,slot,"DRIZZTGNOLLS","GNOLLDR.BCS","DRIZZT.DLG");
                    var choices = Get<ComboBox>(editor,"StoryChoice");
                    choices.SelectedItem = choices.Items.Cast<object>().Single(c=>c.ToString().StartsWith("12 "));
                    Need(!save.Enabled,"Preview dirtied the slot");
                    Get<Button>(editor,"StoryApply").PerformClick();
                    world.SelectedIndex = 3;
                    VerifyNpcRelations(editor,world,slot,false);
                    VerifyNpcProfile(editor,world,slot,"DRIZZT","未記錄","12",true);
                    Get<ComboBox>(editor,"NpcChoice").SelectedIndex = 2;
                    Get<Button>(editor,"NpcApply").PerformClick();
                    world.SelectedIndex = 0;
                    Get<ListBox>(editor,"GlobalGroups").SelectedIndex = 2;
                    Need(isolated() && grid.RowCount==2 && save.Enabled,"Wrong pending batch");
                    VerifyProgress(editor,true);
                    Need(save.Enabled && isolated() && File.ReadAllBytes(slot).SequenceEqual(prior),"Inspection saved changes");
                    save.PerformClick();
                    Need(isolated() && !save.Enabled && Directory.GetFiles(Path.Combine(root,"備份"),"BALDUR.GAM",
                        SearchOption.AllDirectories).Any(path=>File.ReadAllBytes(path).SequenceEqual(prior) && intact(path)),"Bad second backup");
                    var after = File.ReadAllBytes(slot);
                    int oldStart = BitConverter.ToInt32(prior,0x38), count = BitConverter.ToInt32(prior,0x3c);
                    int newStart = BitConverter.ToInt32(after,0x38);
                    Need(intact(slot) && BitConverter.ToInt32(after,0x3c)==count+2 &&
                        prior.Skip(oldStart).Take(count*84).SequenceEqual(after.Skip(newStart).Take(count*84)),
                        "Quest save affected unrelated variables or slot files");
                    var added = Enumerable.Range(count,2).Select(i=>newStart+i*84).ToDictionary(
                        at=>System.Text.Encoding.ASCII.GetString(after,at,32).TrimEnd('\0'),at=>BitConverter.ToInt32(after,at+40));
                    Need(added["DRIZZTGNOLLS"]==12 && added["SPRITE_IS_DEADDRIZZT"]==1,"Wrong quest additions");
                    Console.WriteLine("PASS quest save, "+count+" unchanged GLOBAL records and "+otherFiles.Count+" companions including backup");
                }
                else if (pass==2)
                {
                    VerifyProgress(editor,false);
                    world.SelectedIndex = 2;
                    Get<TextBox>(editor,"StorySearch").Text = "DRIZZTGNOLLS";
                    Need((string)Get<DataGridView>(editor,"StoryList").CurrentRow.Cells[2].Value=="12","Story choice not persisted");
                    world.SelectedIndex = 3;
                    Get<TextBox>(editor,"NpcSearch").Text = "崔斯特";
                    Need((string)Get<DataGridView>(editor,"NpcList").CurrentRow.Cells[2].Value=="1" && !save.Enabled,"Death count not persisted");
                    VerifyNpcProfile(editor,world,slot,"DRIZZT","1","12",false);
                    VerifyComparison(editor,world,root,slot);
                    Need(!save.Enabled && isolated(),"Comparison changed the active slot");
                    VerifyBatch(editor,world,root,slot,isolated);
                }
                else if (pass==3)
                {
                    world.SelectedIndex=2;
                    Get<TextBox>(editor,"StorySearch").Text="DRIZZTGNOLLS";
                    Need((string)Get<DataGridView>(editor,"StoryList").CurrentRow.Cells[2].Value=="13" &&
                        !Get<Button>(editor,"StoryRevertBatch").Enabled,"Old undo survived restart or lost batch value");
                    world.SelectedIndex=3;
                    Get<TextBox>(editor,"NpcSearch").Text="DRIZZT";
                    Need((string)Get<DataGridView>(editor,"NpcList").CurrentRow.Cells[2].Value=="0" &&
                        !save.Enabled && isolated(),"Imported zero missing after restart");
                    VerifyRelated(editor,world,root,slot,isolated);
                }
                else
                {
                    world.SelectedIndex=2;
                    Get<TextBox>(editor,"StorySearch").Text="DRIZZTGNOLLS";
                    Need((string)Get<DataGridView>(editor,"StoryList").CurrentRow.Cells[2].Value==(pass==4 ? "12" : "0") &&
                        !Get<Button>(editor,"StoryRevertBatch").Enabled,"Related choice missing or old undo survived save");
                    world.SelectedIndex=3;
                    Get<TextBox>(editor,"NpcSearch").Text="DRIZZT";
                    Need((string)Get<DataGridView>(editor,"NpcList").CurrentRow.Cells[2].Value=="1" &&
                        !save.Enabled && isolated(),"Related death count did not persist");
                    if(pass==4) VerifyDialogue(editor,world,root,slot,isolated);
                    if(pass==5) VerifyFollow(editor,world,root,slot,isolated);
                    if(pass==6)
                    {
                        world.SelectedIndex=2;
                        Get<TextBox>(editor,"StorySearch").Text="CHAPTER";
                        Need(Get<TextBox>(editor,"StoryKey").Text=="CHAPTER" &&
                            (string)Get<DataGridView>(editor,"StoryList").CurrentRow.Cells[2].Value=="4" &&
                            !Get<Button>(editor,"StoryRevertBatch").Enabled && !save.Enabled,"Lost chapter after restart");
                    }
                }
            }
            editor.Close();
            Application.DoEvents();
            Need(XElement.Load(settings).Elements("profile").Single(p => (string)p.Attribute("id")=="BGEE")
                .Elements("favorite").Any(v => (string)v.Attribute("name")=="DREAM"),"Favorite missing from preferences");
        }
        Console.WriteLine("PASS built editor, discovery, index, edit, six backups, seven startups, favorite, guided story, NPC profile and count, progress review, script verdicts, comparison, selected import, related changes and Drizzt dialogue");
    }

    static void VerifyNpcProfile(Form editor,TabControl world,string slot,string npcId,string deathValue,
        string encounterValue,bool navigate)
    {
        const string deathPrefix="SPRITE_IS_DEAD";
        string key=deathPrefix+npcId;
        byte[] before=File.ReadAllBytes(slot);
        string sav=Path.ChangeExtension(slot,"SAV");
        byte[] areas=File.ReadAllBytes(sav);
        var save=Get<Button>(editor,"Save");
        bool hadDraft=save.Enabled;
        world.SelectedIndex=3;
        Get<TextBox>(editor,"NpcSearch").Text=npcId;
        var npcRows=Get<DataGridView>(editor,"NpcList");
        npcRows.CurrentCell=npcRows.Rows.Cast<DataGridViewRow>().Single(row=>
            (string)row.Cells[1].Value==npcId).Cells[0];
        Need(Get<TextBox>(editor,"NpcKey").Text==key,"Wrong NPC page selection for "+key);
        Need(editor.Controls.Find("NpcProfile",true).OfType<Button>().Count()==1,
            "Built NPC page has no NpcProfile button for "+key);
        InspectModal(editor,"NpcProfile",profile=>{
            Need(profile.Name=="NpcProfileDialog" && Get<TextBox>(profile,"ProfileId").Text==key,
                "Profile did not inherit NPC "+key);
            var records=Get<DataGridView>(profile,"ProfileRecords");
            var death=records.Rows.Cast<DataGridViewRow>().Single(row=>(string)row.Tag==key);
            Need(records.ReadOnly && records.CurrentRow==death &&
                Get<TextBox>(profile,"ProfileKey").Text==key,"Wrong initial death record for "+key);
            Need((string)death.Cells[1].Value==deathValue && (string)death.Cells[2].Value==deathValue &&
                (string)death.Cells[3].Value=="未選對照","Unexpected death values for "+key);
            if(deathValue=="1")
                Need(Get<TextBox>(profile,"ProfileValues").Text.Contains("記錄一次死亡"),"Missing death status for "+key);
            if(encounterValue!=null)
            {
                var encounter=records.Rows.Cast<DataGridViewRow>().Single(row=>(string)row.Tag=="DRIZZTGNOLLS");
                Need((string)encounter.Cells[1].Value==(hadDraft ? "未記錄" : encounterValue) &&
                    (string)encounter.Cells[2].Value==encounterValue,
                    "Profile did not distinguish saved and draft encounter counts");
                records.CurrentCell=encounter.Cells[0];
                Need(Get<TextBox>(profile,"ProfileKey").Text=="DRIZZTGNOLLS","Wrong encounter selection");
            }
            else
            {
                string other=deathPrefix+(npcId=="DRIZZT" ? "C6DRIZZ2" : "DRIZZT");
                Need(!records.Rows.Cast<DataGridViewRow>().Any(row=>(string)row.Tag==other),
                    "Profile merged separate BG2 death keys");
            }
            if(navigate)
            {
                records.CurrentCell=death.Cells[0];
                Get<Button>(profile,"ProfileOpen").PerformClick();
                Need(profile.DialogResult==DialogResult.OK,"Profile did not request the selected death record");
            }
        });
        Need(world.SelectedIndex==3 && Get<TextBox>(editor,"NpcKey").Text==key && save.Enabled==hadDraft &&
            File.ReadAllBytes(slot).SequenceEqual(before) && File.ReadAllBytes(sav).SequenceEqual(areas),
            "Profile changed the slot, draft or NPC destination for "+key);
        Console.WriteLine("PASS built NPC profile for "+key+" with death value "+(deathValue=="未記錄" ? "absent" : deathValue));
    }

    static void CheckSharedRecord(Form editor,string left,string right,string key,string source)
    {
        foreach(string actor in new[]{left,right})
        {
            InspectModal(editor,"NpcProfile",profile=>{
                Get<TextBox>(profile,"ProfileSearch").Text=actor;
                Need(Get<TextBox>(profile,"ProfileId").Text=="SPRITE_IS_DEAD"+actor,"Wrong profile "+actor);
                var grid=Get<DataGridView>(profile,"ProfileRecords");
                var row=grid.Rows.Cast<DataGridViewRow>().SingleOrDefault(r=>(string)r.Tag==key);
                Need(row!=null,"Missing profile record "+actor+" "+key);
                grid.CurrentCell=row.Cells[0];
                InspectModal(profile,"ProfileRelations",map=>{
                    var record=Get<ComboBox>(map,"RelationRecord");
                    var nodes=Get<ComboBox>(map,"RelationNode");
                    Need(record.Text.StartsWith(key+"　") && nodes.SelectedIndex==0,"Lost selected event "+actor+" "+key);
                    nodes.SelectedItem=nodes.Items.Cast<object>().Single(s=>s.ToString().Contains(source));
                    string selected=nodes.Text;
                    foreach(string focus in new[]{actor==left ? right : left,actor})
                    {
                        Get<Button>(map,"RelationPivot").PerformClick();
                        Need(Get<ComboBox>(map,"RelationCenter").Text.EndsWith("　"+focus) &&
                            record.Text.StartsWith(key+"　") && nodes.Text==selected && Get<Button>(map,"RelationFlow").Enabled,
                            "Pivot lost "+focus+" "+key+" "+source);
                    }
                    Get<Button>(map,"RelationClose").PerformClick();
                });
                Need(Get<TextBox>(profile,"ProfileKey").Text==key,"Cancel changed profile "+actor);
            });
        }
        Console.WriteLine("PASS both profiles and source after pivot "+key);
    }

    static void VerifyNpcRelations(Form editor,TabControl world,string slot,bool secondGame)
    {
        string npc=secondGame ? "KELDORN" : "KIVAN";
        string center=secondGame ? "凱東" : "齊馮";
        string other=secondGame ? "艾德溫" : "維康妮亞";
        string key=secondGame ? "EDWINKELDORNFIGHT" : "KIVANFIGHT";
        string source=secondGame ? "EDVSKEL.BCS" : "KIVAN.BCS";
        string folder=Path.GetDirectoryName(slot);
        var previousFiles=Directory.GetFiles(folder).ToDictionary(file=>file,File.ReadAllBytes);
        var save=Get<Button>(editor,"Save");
        bool hadDraft=save.Enabled;
        world.SelectedIndex=3;
        if(secondGame) CheckSharedRecord(editor,"MINSC","EDWIN","EDWINMINSCFIGHT","MINVSED.BCS");
        else
        {
            CheckSharedRecord(editor,"DORN","KRYLL","KRYLLDEAD","AR5500.BCS");
            CheckSharedRecord(editor,"RASAAD","RSGAMAZ","GAMAZ_DEFEATED","OH3100.BCS");
            CheckSharedRecord(editor,"SHARTEEL","ELDOTH","ELDOTHFIGHT","ELDOTH.BCS");
            CheckSharedRecord(editor,"DORN","SHARTEEL","DORN_SHARTEEL_FIGHT","DORNJ.DLG");
        }
        Get<TextBox>(editor,"NpcSearch").Text=npc;
        var list=Get<DataGridView>(editor,"NpcList");
        list.CurrentCell=list.Rows.Cast<DataGridViewRow>().Single(row=>(string)row.Cells[1].Value==npc).Cells[0];
        string personKey="SPRITE_IS_DEAD"+npc;
        Need(Get<TextBox>(editor,"NpcKey").Text==personKey,"Wrong person selected for relations: "+npc);
        Exception flowError=null;
        bool visitedFlow=false;
        using (var timer=new System.Windows.Forms.Timer {Interval=65})
        {
            timer.Tick+=delegate {
                timer.Stop();
                var flow=Application.OpenForms["QuestFlowDialog"];
                try
                {
                    Need(flow!=null && flow.Visible && Application.OpenForms["NpcProfileDialog"]==null &&
                        Application.OpenForms["NpcRelationDialog"]==null,"Source did not close both NPC windows and open a quest flow");
                    Need(Get<TextBox>(flow,"FlowKey").Text==key &&
                        Get<TextBox>(flow,"FlowDetail").Text.Contains(source),"Quest flow opened the wrong node for "+key);
                    visitedFlow=true;
                }
                catch(Exception error) { flowError=error; }
                finally { if(flow!=null) flow.Close(); }
            };
            InspectModal(editor,"NpcProfile",profile=>{
                Need(Get<TextBox>(profile,"ProfileId").Text==personKey,"Profile did not inherit "+npc);
                Need(profile.Controls.Find("ProfileRelations",true).OfType<Button>().Any(b=>b.Enabled),
                    "Built NPC profile has no relation button for "+npc);
                string previousKey=Get<TextBox>(profile,"ProfileKey").Text;
                InspectModal(profile,"ProfileRelations",relations=>{
                    Need(relations.Name=="NpcRelationDialog" && Get<Label>(relations,"RelationTitle").Text.Contains(center),
                        "Relation graph did not inherit "+npc);
                    var targets=Get<ComboBox>(relations,"RelationTarget");
                    targets.SelectedItem=targets.Items.Cast<object>().Single(item=>item.ToString().Contains(other));
                    var detail=Get<TextBox>(relations,"RelationDetail");
                    Need(detail.ReadOnly && new[]{key,"已存","草稿","對照"}.All(detail.Text.Contains),
                        "Relation details omit the selected flag or its three values for "+key);
                    var nodes=Get<ComboBox>(relations,"RelationNode");
                    if(secondGame)
                        Need(nodes.Items.Cast<object>().Any(item=>item.ToString().Contains("KELVSED.BCS")),
                            "The other script for the same result is missing");
                    nodes.SelectedItem=nodes.Items.Cast<object>().Single(item=>item.ToString().Contains(source));
                    if(secondGame)
                    {
                        timer.Start();
                        Get<Button>(relations,"RelationFlow").PerformClick();
                        Need(relations.DialogResult==DialogResult.OK,"Relation source did not request navigation");
                    }
                    else
                    {
                        Get<Button>(relations,"RelationClose").PerformClick();
                        Need(relations.DialogResult==DialogResult.Cancel,"Closing the relation graph did not cancel");
                    }
                });
                if(!secondGame)
                    Need(profile.Visible && Get<TextBox>(profile,"ProfileId").Text==personKey &&
                        Get<TextBox>(profile,"ProfileKey").Text==previousKey,"Cancel changed the original NPC profile");
            });
        }
        if(flowError!=null) throw flowError;
        Need(!secondGame || visitedFlow,"The selected relation source was never displayed");
        Need(world.SelectedIndex==3 && Get<TextBox>(editor,"NpcKey").Text==personKey && save.Enabled==hadDraft &&
            Directory.GetFiles(folder).Length==previousFiles.Count && previousFiles.All(pair=>
                File.Exists(pair.Key) && File.ReadAllBytes(pair.Key).SequenceEqual(pair.Value)),
            "Relation browsing changed the NPC selection, draft or slot files for "+npc);
        Console.WriteLine("PASS built NPC relation graph for "+key+(secondGame ? " and exact source "+source : " and cancel"));
    }

    static void LoadQuestIndex(Form editor,TabControl world)
    {
        world.SelectedIndex=0;
        var scan=Get<Button>(editor,"ScanGlobals");
        if(scan.Text.Contains("重掃")) return;
        scan.PerformClick();
        WaitFor(()=>scan.Enabled && scan.Text.Contains("重掃"),"No reference index for the quest branch");
    }

    static void CheckAlternatives(Form editor,bool first)
    {
        string key=first ? "BD_PC_HEARD_OF_BELBEN" : "KIDNAP";
        string label=first ? "問起平台許可" : "蓋倫的女兒被擄";
        string position=first ? "狀態 5　回應 15" : "狀態 4　回應 7";
        string[] expected=first ? new[]{"OR(2) 擇一","CheckStatGT(Player1,16,CON)","CheckStatGT(Player1,16,STR)"} :
            new[]{"Gender(Player1,MALE)","擇一〔!Class(Player1,PALADIN) 或 Kit(Player1,Blackguard)〕"};
        Get<TextBox>(editor,"StorySearch").Text=key;
        InspectModal(editor,"StoryFlow",flow=>{
            Get<Panel>(flow,"FlowChart").Controls.OfType<Button>().Single(b=>b.AccessibleName.Contains(label)).PerformClick();
            foreach(bool guide in new[]{false,true})
                InspectModal(flow,guide ? "FlowGuide" : "FlowDiagnosis",dialog=>{
                    var places=Get<ComboBox>(dialog,guide ? "GuidePlaces" : "DiagnosisLocations");
                    places.SelectedItem=places.Items.Cast<object>().Single(p=>p.ToString().Contains(position));
                    var text=Get<TextBox>(dialog,guide ? "GuideGates" : "DiagnosisDetail");
                    Need(text.ReadOnly && expected.All(text.Text.Contains),"Wrong OR in "+dialog.Name+" for "+key+" "+text.Text);
                });
        });
        Console.WriteLine("PASS built "+key+" "+position+" OR in diagnosis and guide");
    }

    static void CheckGuideOnly(Form editor,bool first)
    {
        string key=first ? "HELPARKION" : "JERMIENJOB";
        Get<TextBox>(editor,"StorySearch").Text=key;
        var choices=Get<ComboBox>(editor,"StoryChoice");
        Need(Get<TextBox>(editor,"StoryKey").Text==key && !choices.Enabled && choices.Items.Count==1 &&
            !Get<Button>(editor,"StoryRaw").Enabled &&
            !Get<Button>(editor,"StoryApply").Enabled && !Get<Button>(editor,"StoryUndo").Enabled &&
            Get<TextBox>(editor,"StoryInfo").Text.Contains("只供查閱"),"Missing read-only story guide "+key);
        InspectModal(editor,"StoryFlow",flow=>{
            var chart=Get<Panel>(flow,"FlowChart");
            chart.Controls.OfType<Button>().Single(b=>b.AccessibleName.Contains(key+(first ? " = 1" : " = 2"))).PerformClick();
            InspectModal(flow,"FlowGuide",guide=>{
                var places=Get<ComboBox>(guide,"GuidePlaces");
                var gates=Get<TextBox>(guide,"GuideGates");
                Need(gates.ReadOnly && Get<DataGridView>(guide,"GuideRows").ReadOnly,"Writable guide");
                if(first)
                {
                    Need(places.Items.Count==2,"Expected both Arkion handoffs");
                    places.SelectedItem=places.Items.Cast<object>().Single(p=>p.ToString().Contains("狀態 3　回應 3"));
                    Need(new[]{"#15015","250","MISC80","MISC79","OR(2)"}.All(gates.Text.Contains),"Missing first handoff");
                    places.SelectedItem=places.Items.Cast<object>().Single(p=>p.ToString().Contains("狀態 4　回應 4"));
                    Need(new[]{"#15016","400","NumItemsPartyGT"}.All(gates.Text.Contains) &&
                        !gates.Text.Contains("#15015") && !gates.Text.Contains("250"),"Stale or missing second handoff");
                }
                else
                {
                    Need(places.Items.Count==1 && places.Text.Contains("狀態 21　回應 56") &&
                        new[]{"#33772","拟形怪之血","#33773","是的","MISC6Y","設為 2"}.All(gates.Text.Contains),
                        "Missing Jermien handoff "+gates.Text);
                    var rows=Get<DataGridView>(guide,"GuideRows");
                    rows.CurrentCell=rows[0,0];
                    places.SelectedItem=places.Items.Cast<object>().Single(p=>p.ToString().Contains("狀態 21　回應 58"));
                    Need(gates.Text.Contains("#33775") && !gates.Text.Contains("MISC6Y") && !gates.Text.Contains("#33773"),
                        "The refusal kept the handoff requirement");
                }
            });
        });
        Need(Get<TextBox>(editor,"StoryKey").Text==key && !Get<Button>(editor,"Save").Enabled,"Guide changed draft");
        Console.WriteLine("PASS built read-only "+key+" dialogue, switched locations and cancelled");
    }

    static void VerifyNewAdventures(Form editor,TabControl world,string slot,bool first)
    {
        string main=first ? "HELPFIREBEAD" : "AERIETRANSFORM";
        string expansion=first ? "BD_TO_THE_BANK" : "SENDAICUTSCENE1";
        var before=File.ReadAllBytes(slot);
        var companion=File.ReadAllBytes(Path.ChangeExtension(slot,"SAV"));
        LoadQuestIndex(editor,world);
        world.SelectedIndex=2;
        CheckGuideOnly(editor,first);
        CheckAlternatives(editor,first);
        Get<TextBox>(editor,"StorySearch").Text=main;
        InspectModal(editor,"StoryFlow",flow=>{
            Need(flow.Controls.Find("FlowBook",true).OfType<ComboBox>().Count()==1,"Missing campaign selector");
            var book=Get<ComboBox>(flow,"FlowBook");
            var key=Get<TextBox>(flow,"FlowKey");
            Need(key.Text==main && book.SelectedIndex==0,"No selected main route "+main);
            if(first)
            {
                Get<Panel>(flow,"FlowChart").Controls.OfType<Button>().Single(b=>b.AccessibleName.Contains("帶卷軸回見")).PerformClick();
                InspectModal(flow,"FlowDiagnosis",diagnosis=>{
                    Need(Get<TextBox>(diagnosis,"DiagnosisDetail").Text.Contains("隊伍持有 SCRL75") &&
                        Get<DataGridView>(diagnosis,"DiagnosisRows").RowCount==0 &&
                        Get<TextBox>(diagnosis,"DiagnosisActions").Text.Contains("設為 2"),"Missing separate scroll gate and action");
                });
                InspectModal(flow,"FlowGuide",guide=>{
                    var gates=Get<TextBox>(guide,"GuideGates");
                    Need(gates.ReadOnly && gates.Text.Contains("隊伍持有 SCRL75") && gates.Text.Contains("後續動作") &&
                        !gates.Text.Contains("未解析到前置"),"Scroll gate did not reach guide");
                });
                Console.WriteLine("PASS built FIREB1 item-only diagnosis and guide, action separate");
            }
            book.SelectedIndex=1;
            Get<TextBox>(flow,"FlowSearch").Text=expansion;
            Need(key.Text=="" && !Get<Button>(flow,"OpenFlowRecord").Enabled,"Wrong chapter selected");
            book.SelectedIndex=2;
            Need(key.Text==expansion && Get<Button>(flow,"FlowNextHit").Enabled,"Missing expansion route "+expansion);
            var title=Get<Label>(flow,"FlowStepTitle");
            string old=title.Text;
            Get<Button>(flow,"FlowNextHit").PerformClick();
            Need(key.Text==expansion && title.Text!=old,"Did not move to next condition");
            if(first)
            {
                InspectModal(flow,"FlowPlan",plan=>{
                    var choices=Get<ComboBox>(plan,"PlanGoal");
                    var rows=Get<DataGridView>(plan,"PlanRows");
                    choices.SelectedItem=choices.Items.Cast<object>().Single(c=>c.ToString().Contains("回報帳目已更新"));
                    VerifyPlanRows(rows,"BD_TO_THE_BANK","1","BD_TEERA_DEPOSITED","1");
                    Need(Get<Label>(plan,"PlanSource").Text.Contains("回應 14"),"Missing reply identity");
                    choices.SelectedItem=choices.Items.Cast<object>().Single(c=>c.ToString().Contains("回報遇竊後已補繳"));
                    Need(rows.RowCount==0 && !Get<CheckBox>(plan,"PlanConfirm").Enabled,"Ambiguous reply enabled");
                });
                Console.WriteLine("PASS built Teera identified reply and read-only alternative");
            }
            Get<Button>(flow,"FlowPreviousHit").PerformClick();
            Need(title.Text==old,"Previous condition not restored");
            Get<Button>(flow,"OpenFlowRecord").PerformClick();
        });
        Need(world.SelectedIndex==2 && Get<TextBox>(editor,"StoryKey").Text==expansion &&
            !Get<Button>(editor,"Save").Enabled && File.ReadAllBytes(slot).SequenceEqual(before) &&
            File.ReadAllBytes(Path.ChangeExtension(slot,"SAV")).SequenceEqual(companion),"Changed slot or wrong destination");
        Console.WriteLine("PASS built adventure from "+main+" to "+expansion);
        string eventKey=first ? "BD_TO_THE_BANK" : "ASANAPLOT";
        string script=first ? "BDZELMA" : "AMMERC04";
        bool reached=false;
        Exception problem=null;
        using(var timer=new System.Windows.Forms.Timer {Interval=60})
        {
            timer.Tick+=delegate {
                var form=Application.OpenForms["NpcProfileDialog"];
                if(form==null || !form.Visible) return;
                timer.Stop();
                try
                {
                    Get<TextBox>(form,"ProfileSearch").Text=script;
                    Need(Get<TextBox>(form,"ProfileId").Text=="SPRITE_IS_DEAD"+script &&
                        Get<TextBox>(form,"ProfileKey").Text==eventKey && Get<Button>(form,"ProfileFlow").Enabled &&
                        Get<TextBox>(form,"ProfileDetail").Text.Contains("人物專題"),"Missing new profile "+script);
                    reached=true;
                }
                catch(Exception ex) {problem=ex;}
                finally {form.Close();}
            };
            InspectModal(editor,"StoryFlow",flow=>{
                Get<TextBox>(flow,"FlowSearch").Text=eventKey;
                Need(flow.Controls.Find("FlowPeople",true).OfType<Button>().Any(b=>b.Enabled),"Missing related people");
                timer.Start();
                Get<Button>(flow,"FlowPeople").PerformClick();
            });
        }
        if(problem!=null) throw problem;
        Need(reached && world.SelectedIndex==2 && Get<TextBox>(editor,"StoryKey").Text==expansion &&
            !Get<Button>(editor,"Save").Enabled && File.ReadAllBytes(slot).SequenceEqual(before) &&
            File.ReadAllBytes(Path.ChangeExtension(slot,"SAV")).SequenceEqual(companion),"Cancelled profile changed slot or selection");
        Console.WriteLine("PASS built "+eventKey+" to "+script+" and cancel");
    }

    static void VerifyPersonRoutes(Form editor,TabControl world,string slot,string script,string main,string expansion)
    {
        string folder=Path.GetDirectoryName(slot);
        var original=Directory.GetFiles(folder).ToDictionary(file=>file,File.ReadAllBytes);
        var save=Get<Button>(editor,"Save");
        bool hadDraft=save.Enabled;
        Need(!hadDraft && File.Exists(slot) && File.Exists(Path.ChangeExtension(slot,"SAV")),
            "Expected clean GAM and SAV before viewing "+script);
        world.SelectedIndex=3;
        Get<TextBox>(editor,"NpcSearch").Text=script;
        var npcKey=Get<TextBox>(editor,"NpcKey");
        string selectedNpc=npcKey.Text;
        Exception problem=null;
        bool reached=false;
        using(var timer=new System.Windows.Forms.Timer {Interval=60})
        {
            timer.Tick+=delegate {
                var chart=Application.OpenForms["QuestFlowDialog"];
                if(chart==null || !chart.Visible) return;
                timer.Stop();
                try
                {
                    var book=Get<ComboBox>(chart,"FlowBook");
                    var search=Get<TextBox>(chart,"FlowSearch");
                    var scope=Get<ComboBox>(chart,"FlowScope");
                    var list=Get<ListBox>(chart,"FlowList");
                    var title=Get<Label>(chart,"FlowStepTitle");
                    var key=Get<TextBox>(chart,"FlowKey");
                    Need(search.Text=="@"+script,"Missing person filter");
                    book.SelectedIndex=1;
                    string firstTitle=title.Text;
                    var nextHit=Get<Button>(chart,"FlowNextHit");
                    Need(nextHit.Enabled,"Missing next main-book hit for "+script);
                    nextHit.PerformClick();
                    var originalRoute=list.SelectedItem;
                    string originalTitle=title.Text, originalKey=key.Text, originalSearch=search.Text;
                    int originalScope=scope.SelectedIndex;
                    Need(originalRoute!=null && originalKey.Length>0 && originalTitle!=firstTitle,
                        "Could not select a non-first main-book hit for "+script);

                    var otherBook=chart.Controls.Find("FlowOtherBook",true).OfType<Button>().SingleOrDefault();
                    Need(otherBook!=null && otherBook.Visible && otherBook.Enabled,"Missing cross-book action for "+script);
                    otherBook.PerformClick();
                    Need(book.SelectedIndex==2 && search.Text==originalSearch && scope.SelectedIndex==originalScope &&
                        list.SelectedItem!=null && key.Text.Length>0,"Did not open an expansion hit for "+script);
                    var expansionRoutes=list.Items.Cast<object>().ToArray();
                    Need(otherBook.Visible && otherBook.Enabled && otherBook.Text=="回原分支","Missing return action for "+script);
                    otherBook.PerformClick();
                    Need(book.SelectedIndex==1 && Equals(list.SelectedItem,originalRoute) && title.Text==originalTitle &&
                        key.Text==originalKey && search.Text==originalSearch && scope.SelectedIndex==originalScope,
                        "Did not restore the original main-book hit for "+script);

                    for(int i=1;i<=2;i++)
                    {
                        book.SelectedIndex=i;
                        string wanted=i==1 ? main : expansion;
                        if(i==2)
                            Need(list.Items.Cast<object>().SequenceEqual(expansionRoutes),
                                "Cross-book action and manual selection disagreed for "+script);
                        bool found=false;
                        for(int j=0;j<list.Items.Count && !found;j++)
                        {
                            list.SelectedIndex=j;
                            found=Get<Panel>(chart,"FlowChart").Controls.OfType<Button>()
                                .Any(b=>b.AccessibleName.Contains(wanted+" = "));
                        }
                        Need(found,"No route for "+script+" to "+wanted);
                    }
                    reached=true;
                }
                catch(Exception ex){problem=ex;}
                finally {chart.Close();}
            };
            InspectModal(editor,"NpcProfile",profile=>{
                Get<TextBox>(profile,"ProfileSearch").Text=script;
                Need(Get<TextBox>(profile,"ProfileKey").Text=="SPRITE_IS_DEAD"+script,"Wrong death row "+script);
                timer.Start();
                Get<Button>(profile,"ProfileAllFlows").PerformClick();
            });
        }
        if(problem!=null) throw problem;
        Need(reached && world.SelectedIndex==3 && npcKey.Text==selectedNpc && save.Enabled==hadDraft &&
            Directory.GetFiles(folder).Length==original.Count && original.All(pair=>
                File.Exists(pair.Key) && File.ReadAllBytes(pair.Key).SequenceEqual(pair.Value)),
            "Profile browsing changed the NPC selection, draft state or slot files for "+script);
        Console.WriteLine("PASS built all routes for "+script+" across both books, return and cancel");
    }

    static void VerifyQuestFlow(Form editor,TabControl world,string slot,string key,params string[] sources)
    {
        var original=File.ReadAllBytes(slot);
        var sav=Path.ChangeExtension(slot,"SAV");
        var originalSav=File.ReadAllBytes(sav);
        var save=Get<Button>(editor,"Save");
        Need(!save.Enabled,"Expected a clean slot before opening the quest flow");
        bool diagnose=key=="DRIZZTGNOLLS" || key=="YOSHIMOSUMMONED";
        bool preview=key=="DRIZZTGNOLLS" || key=="BD_SOD_IMPORT_11";
        if(diagnose || preview) LoadQuestIndex(editor,world);
        world.SelectedIndex=2;
        string anchor=key=="DRIZZTGNOLLS" ? "HELPDRIZZT" : key;
        Get<TextBox>(editor,"StorySearch").Text=anchor;
        Need(Get<TextBox>(editor,"StoryKey").Text==anchor,"Wrong story selected for "+anchor);
        Need(editor.Controls.Find("StoryFlow",true).OfType<Button>().Count()==1,
            "Built story page has no StoryFlow button for "+key);
        Form opened=null;
        InspectModal(editor,"StoryFlow",flow=>{
            opened=flow;
            Need(flow.Name=="QuestFlowDialog","Opened the wrong window for "+key);
            Need(Get<TextBox>(flow,"FlowKey").Text==anchor,"Quest flow did not inherit the selected story key");
            if(anchor!=key)
            {
                Get<Panel>(flow,"FlowChart").Controls.OfType<Button>().Single(node=>
                    node.AccessibleName.Contains("DRIZZTGNOLLS = 12")).PerformClick();
                Need(Get<TextBox>(flow,"FlowKey").Text==key,"Clicked branch did not change the target");
            }
            Need(!String.IsNullOrWhiteSpace(Get<Label>(flow,"FlowStepTitle").Text),"Quest flow has no selected step");
            var detail=Get<TextBox>(flow,"FlowDetail").Text;
            Need(sources.Any(source=>detail.IndexOf(source,StringComparison.OrdinalIgnoreCase)>=0),
                "Quest flow has no matching game source for "+key);
            if(diagnose)
            {
                string title=Get<Label>(flow,"FlowStepTitle").Text;
                InspectModal(flow,"FlowDiagnosis",diagnosis=>VerifyDiagnosisDialog(diagnosis));
                Need(flow.Visible && Get<TextBox>(flow,"FlowKey").Text==key &&
                    Get<Label>(flow,"FlowStepTitle").Text==title && Get<TextBox>(flow,"FlowDetail").Text==detail,
                    "Closing branch diagnosis changed the selected quest node for "+key);
            }
            if(preview)
            {
                string title=Get<Label>(flow,"FlowStepTitle").Text;
                InspectModal(flow,"FlowPlan",plan=>{
                    Need(plan.Name=="BranchPlanDialog","Opened the wrong branch preview dialog");
                    var goals=Get<ComboBox>(plan,"PlanGoal");
                    var rows=Get<DataGridView>(plan,"PlanRows");
                    Need(rows.ReadOnly && rows.ColumnCount>=6,"Branch preview is editable or lacks reasons");
                    if(key=="DRIZZTGNOLLS")
                    {
                        goals.SelectedItem=goals.Items.Cast<object>().Single(goal=>goal.ToString().Contains("協助後致謝"));
                        VerifyPlanRows(rows,"HELPDRIZZT","1","DRIZZTGNOLLS","12");
                        goals.SelectedItem=goals.Items.Cast<object>().Single(goal=>goal.ToString().Contains("未協助便離場"));
                        VerifyPlanRows(rows,"HELPDRIZZT","0","DRIZZTGNOLLS","12");
                    }
                    else
                    {
                        goals.SelectedItem=goals.Items.Cast<object>().Single(goal=>
                            goal.ToString().Contains("龍刃") && goal.ToString().Contains("配置"));
                        VerifyPlanRows(rows,"BD_HAVE_SOD","1","BD_SOD_IMPORT_11","1");
                    }
                    Need(!save.Enabled,"Previewing a branch created a draft");
                });
                Need(flow.Visible && Get<TextBox>(flow,"FlowKey").Text==key &&
                    Get<Label>(flow,"FlowStepTitle").Text==title && Get<TextBox>(flow,"FlowDetail").Text==detail && !save.Enabled,
                    "Canceling branch preview changed the selected quest node or draft for "+key);
            }
            if(diagnose)
            {
                string title=Get<Label>(flow,"FlowStepTitle").Text;
                string backupRoot=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"備份");
                Func<string[]> snapshot=()=>Directory.Exists(backupRoot)
                    ? Directory.GetFiles(backupRoot,"*",SearchOption.AllDirectories).OrderBy(f=>f).ToArray() : new string[0];
                var files=snapshot();
                var bytes=files.ToDictionary(f=>f,File.ReadAllBytes);
                InspectModal(flow,"FlowGuide",guide=>VerifyQuestGuide(flow,guide,key,title));
                Need(snapshot().SequenceEqual(files) && files.All(f=>bytes[f].SequenceEqual(File.ReadAllBytes(f))),
                    "Guide affected backups");
                Need(flow.Visible && Get<TextBox>(flow,"FlowKey").Text==key &&
                    Get<Label>(flow,"FlowStepTitle").Text==title && Get<TextBox>(flow,"FlowDetail").Text==detail &&
                    !save.Enabled && File.ReadAllBytes(slot).SequenceEqual(original) &&
                    File.ReadAllBytes(sav).SequenceEqual(originalSav),
                    "Canceling the quest guide changed the node, draft or save files for "+key);
            }
            Get<Button>(flow,"OpenFlowRecord").PerformClick();
            Need(flow.DialogResult==DialogResult.OK,"Quest flow did not request the selected story record");
        });
        Need(opened!=null && !opened.Visible,"Quest flow did not return to the selected story record");
        Need(world.SelectedIndex==2 && Get<TextBox>(editor,"StoryKey").Text==key && !save.Enabled &&
            File.ReadAllBytes(slot).SequenceEqual(original) && File.ReadAllBytes(sav).SequenceEqual(originalSav),
            "Quest flow changed the selection, draft or slot for "+key);
        Console.WriteLine("PASS built quest flow and read-only return for "+key);
        if(diagnose) Console.WriteLine("PASS built quest branch diagnosis and unchanged return node for "+key);
        if(preview) Console.WriteLine("PASS built quest branch preview and read-only cancel for "+key);
        if(diagnose) Console.WriteLine("PASS built quest guide and read-only cancel for "+key);
    }

    static void VerifyQuestGuide(Form flow,Form guide,string key,string title)
    {
        Need(guide.Name=="QuestGuideDialog","Opened the wrong quest guide dialog");
        var rows=Get<DataGridView>(guide,"GuideRows");
        var detail=Get<TextBox>(guide,"GuideDetail");
        int nodeCount=Get<Panel>(flow,"FlowChart").Controls.OfType<Button>().Count();
        var guideRows=rows.Rows.Cast<DataGridViewRow>().ToArray();
        Need(rows.ReadOnly && detail.ReadOnly && nodeCount>1 &&
            guideRows.All(row=>row.Tag is int) &&
            guideRows.Select(row=>(int)row.Tag).OrderBy(index=>index).SequenceEqual(Enumerable.Range(0,nodeCount)),
            "Quest guide is editable or does not identify every task node");

        string[] titleParts=title.TrimStart().Split(new[]{'　'},2);
        Need(rows.CurrentRow!=null && (int)rows.CurrentRow.Tag==Int32.Parse(titleParts[0])-1,
            "Quest guide did not select the current task node");
        bool firstGame=key=="DRIZZTGNOLLS";
        VerifyGuideRow(rows.CurrentRow,detail.Text,titleParts[1],key,firstGame ? "DRIZZT.DLG" : "FATESP.DLG");
        var next=guideRows.Single(row=>(int)row.Tag==2);
        rows.CurrentCell=next.Cells.Cast<DataGridViewCell>().First(cell=>cell.Visible);
        VerifyGuideRow(next,detail.Text,firstGame ? "協助後致謝" : "開場腳本檢查在隊狀況",
            firstGame ? "HELPDRIZZT" : key,firstGame ? "DRIZZT.DLG" : "AR4000.BCS");

        Get<Button>(guide,"GuideClose").PerformClick();
        Need(guide.DialogResult==DialogResult.Cancel,"Quest guide close did not request cancellation");
    }

    static void VerifyGuideRow(DataGridViewRow row,string detail,string title,string key,string source)
    {
        var cells=row.Cells.Cast<DataGridViewCell>().Select(cell=>Convert.ToString(cell.Value)).ToArray();
        Need(new[]{title,key,source}.All(value=>cells.Any(cell=>cell.IndexOf(value,StringComparison.OrdinalIgnoreCase)>=0)),
            "Quest guide row lost its title, variable or source for "+title);
        Need(new[]{"已存","草稿","對照",key,source}.All(value=>detail.IndexOf(value,StringComparison.OrdinalIgnoreCase)>=0),
            "Quest guide details have the wrong task node or omit save values for "+title);
    }

    static void VerifyPlanRows(DataGridView rows,string first,string firstValue,string second,string secondValue)
    {
        Need(rows.RowCount==2,"Branch preview included unrelated changes or omitted a prerequisite");
        var prerequisites=rows.Rows.Cast<DataGridViewRow>().ToDictionary(row=>(string)row.Tag);
        Need(prerequisites.ContainsKey(first) && prerequisites.ContainsKey(second),"Wrong variables in branch preview");
        Need(Convert.ToString(prerequisites[first].Cells[4].Value)==firstValue &&
            Convert.ToString(prerequisites[second].Cells[4].Value)==secondValue,"Wrong values in branch preview");
        Need(prerequisites.All(pair=>Convert.ToString(pair.Value.Cells[1].Value)==pair.Key &&
            !String.IsNullOrWhiteSpace(Convert.ToString(pair.Value.Cells[5].Value))),
            "Branch preview lost a variable code or its reason");
    }

    static DataGridView VerifyDiagnosisDialog(Form diagnosis)
    {
        Need(diagnosis.Name=="BranchDiagnosis","Opened the wrong branch diagnosis dialog");
        var rows=Get<DataGridView>(diagnosis,"DiagnosisRows");
        var detail=Get<TextBox>(diagnosis,"DiagnosisDetail");
        Need(rows.ReadOnly && rows.ColumnCount>=5 && detail.Multiline && detail.ReadOnly &&
            !String.IsNullOrWhiteSpace(Get<Label>(diagnosis,"DiagnosisSummary").Text),
            "Branch diagnosis is editable or has missing condition evidence");
        Get<ComboBox>(diagnosis,"DiagnosisLocations");
        return rows;
    }

    static void VerifyScriptDiagnosis(Form editor,string slot)
    {
        byte[] original=File.ReadAllBytes(slot);
        string sav=Path.ChangeExtension(slot,"SAV");
        byte[] areas=File.ReadAllBytes(sav);
        var world=Get<TabControl>(editor,"WorldPages");
        world.SelectedIndex=0;
        var scan=Get<Button>(editor,"ScanGlobals");
        scan.PerformClick();
        WaitFor(()=>scan.Enabled && scan.Text.Contains("重掃"),"No BG2 index for script branch diagnosis");
        var global=Get<TextBox>(editor,"GlobalSearch");
        global.Text="BD_HAVE_SOD";
        InspectModal(editor,"GlobalSources",references=>{
            var source=Get<TextBox>(references,"ReferenceSearch");
            source.Text="AR0808.BCS";
            Get<ComboBox>(references,"ReferenceKind").SelectedItem="判斷";
            var list=Get<DataGridView>(references,"ReferenceList");
            Need(list.RowCount==1 && list.CurrentRow!=null,"Expected the shared AR0808 prerequisite reference");
            var selected=list.CurrentRow;
            InspectModal(references,"DiagnoseReference",diagnosis=>{
                var rows=VerifyDiagnosisDialog(diagnosis);
                var locations=Get<ComboBox>(diagnosis,"DiagnosisLocations");
                Need(locations.Items.Count==2,"The shared reference must resolve to two independent script sections");
                const string sword="BD_SOD_IMPORT_01", hammer="BD_SOD_IMPORT_02";
                var checkedKeys=new System.Collections.Generic.HashSet<string>();
                for(int i=0;i<locations.Items.Count;i++)
                {
                    locations.SelectedIndex=i;
                    var conditions=rows.Rows.Cast<DataGridViewRow>().ToArray();
                    var common=conditions.Single(row=>(string)row.Tag=="BD_HAVE_SOD");
                    string shared=Convert.ToString(common.Cells[3].Value);
                    Need(shared.Contains("符合") && !shared.Contains("不符合"),"Shared stored prerequisite should match in each section");
                    var item=conditions.Single(row=>(string)row.Tag==sword || (string)row.Tag==hammer);
                    string key=(string)item.Tag;
                    string check=Convert.ToString(item.Cells[3].Value);
                    Need(checkedKeys.Add(key),"Switching the script location retained the same item prerequisite");
                    Need(key==sword ? check.Contains("符合") && !check.Contains("不符合") : check.Contains("無法判定"),
                        "Expected the sword to match and the missing hammer marker to remain unknown: "+key+" "+check);
                }
            });
            Need(references.Visible && list.CurrentRow==selected && source.Text=="AR0808.BCS",
                "Closing branch diagnosis changed the selected script reference");
        });
        Need(world.SelectedIndex==0 && global.Text=="BD_HAVE_SOD" && !Get<Button>(editor,"Save").Enabled &&
            File.ReadAllBytes(slot).SequenceEqual(original) && File.ReadAllBytes(sav).SequenceEqual(areas),
            "Script branch diagnosis changed the selected variable, draft or slot files");
        Console.WriteLine("PASS built BG2 script branch diagnosis, independent sword and hammer sections and read-only return");
    }

    static void VerifyFollow(Form editor,TabControl world,string root,string slot,Func<bool> isolated)
    {
        var before=File.ReadAllBytes(slot);
        var original=Directory.GetFiles(Path.GetDirectoryName(slot)).ToDictionary(p=>Path.GetFileName(p),File.ReadAllBytes);
        var wanted=before.ToArray();
        int start=BitConverter.ToInt32(before,0x38);
        int offset=Enumerable.Range(0,BitConverter.ToInt32(before,0x3c)).Select(n=>start+n*84)
            .Single(at=>System.Text.Encoding.ASCII.GetString(before,at,32).TrimEnd('\0')=="CHAPTER")+0x28;
        Need(BitConverter.ToInt32(before,offset)==0,"The chapter fixture is no longer a prologue");
        BitConverter.GetBytes(4).CopyTo(wanted,offset);
        var save=Get<Button>(editor,"Save");
        world.SelectedIndex=0;
        var scan=Get<Button>(editor,"ScanGlobals");
        scan.PerformClick();
        WaitFor(()=>scan.Enabled && scan.Text!="查詢中…","No dialogue lookup index");
        world.SelectedIndex=3;
        Need(editor.Controls.Find("NpcDialogues",true).Length==1,"No dialogue text lookup on the NPC page");
        InspectModal(editor,"NpcDialogues",search=>{
            Get<TextBox>(search,"DialogueQuery").Text="#2459";
            var find=Get<Button>(search,"FindDialogue");
            find.PerformClick();
            WaitFor(()=>find.Enabled,"No search results");
            var hits=Get<DataGridView>(search,"DialogueHits");
            int selected=Enumerable.Range(0,hits.RowCount).Single(i=>(string)hits[0,i].Value=="DRIZZT.DLG" &&
                (string)hits[1,i].Value=="6 / 9");
            Need(hits[3,selected].Value.ToString().Contains("保持和平"),"Wrong installed answer for #2459");
            Get<TextBox>(search,"DialogueQuery").Text="保持和平";
            Need(!Get<Button>(search,"OpenDialogueHit").Enabled && hits.RowCount==0,"Stale ID search still selectable");
            find.PerformClick();
            WaitFor(()=>find.Enabled,"No answer text results");
            selected=Enumerable.Range(0,hits.RowCount).Single(i=>(string)hits[0,i].Value=="DRIZZT.DLG" &&
                (string)hits[1,i].Value=="6 / 9" && hits[3,i].Value.ToString().Contains("#2459"));
            hits.CurrentCell=hits[0,selected];
            InspectModal(search,"OpenDialogueHit",dialog=>{
                Get<Button>(dialog,"FollowDialogue").PerformClick();
                Need(Get<ComboBox>(dialog,"DialoguePicker").Text.Contains("回應 12"),"Wrong response after text lookup");
                InspectModal(dialog,"EditDialogue",plan=>{
                    var rows=Get<DataGridView>(plan,"RelatedList");
                    Need(rows.RowCount==1 && String.Equals((string)rows[1,0].Value,"CHAPTER",StringComparison.OrdinalIgnoreCase),
                        "Earlier conditions leaked into the adjustment");
                    var choice=Get<ComboBox>(plan,"RelatedChoice");
                    choice.SelectedItem=choice.Items.Cast<object>().Single(c=>c.ToString().StartsWith("4 "));
                    Get<Button>(plan,"PreviewRelated").PerformClick();
                    Need(!save.Enabled && Get<Label>(plan,"SectionForecast").Text.Contains("符合 1"),"Wrong chapter preview");
                    Get<Button>(plan,"ApplyRelated").PerformClick();
                    Need(plan.DialogResult==DialogResult.OK,"Chapter change blocked");
                });
            });
        });
        Need(isolated() && save.Enabled && File.ReadAllBytes(slot).SequenceEqual(before),"Search wrote before save");
        save.PerformClick();
        var copies=Directory.GetFiles(Path.Combine(root,"備份","BGEE"),"BALDUR.GAM",SearchOption.AllDirectories);
        Need(isolated() && !save.Enabled && copies.Length==6 && File.ReadAllBytes(slot).SequenceEqual(wanted) &&
            copies.Any(copy=>original.All(file=>File.ReadAllBytes(Path.Combine(Path.GetDirectoryName(copy),file.Key))
                .SequenceEqual(file.Value))) &&
            original.Where(file=>!String.Equals(file.Key,"BALDUR.GAM",StringComparison.OrdinalIgnoreCase)).All(file=>
                File.ReadAllBytes(Path.Combine(Path.GetDirectoryName(slot),file.Key)).SequenceEqual(file.Value)),
            "Following dialogue changed other data or lost the backup");
        Console.WriteLine("PASS NPC reply ID and text lookup, Drizzt 6/9 to 7/12, chapter-only save and "+original.Count+" backup files");
    }

    static void VerifyDialogue(Form editor,TabControl world,string root,string slot,Func<bool> isolated)
    {
        const string key="DRIZZTGNOLLS";
        var before=File.ReadAllBytes(slot);
        var areas=File.ReadAllBytes(Path.ChangeExtension(slot,"SAV"));
        var companions=Directory.GetFiles(Path.GetDirectoryName(slot)).Where(path=>!String.Equals(path,slot,StringComparison.OrdinalIgnoreCase))
            .ToDictionary(path=>Path.GetFileName(path),File.ReadAllBytes);
        Func<string,bool> intact=file=>companions.All(pair=>
            File.ReadAllBytes(Path.Combine(Path.GetDirectoryName(file),pair.Key)).SequenceEqual(pair.Value));
        var wanted=before.ToArray();
        int start=BitConverter.ToInt32(before,0x38);
        int offset=Enumerable.Range(0,BitConverter.ToInt32(before,0x3c)).Select(n=>start+n*84)
            .Single(at=>System.Text.Encoding.ASCII.GetString(before,at,32).TrimEnd('\0')==key);
        Array.Clear(wanted,offset+0x28,4);
        var save=Get<Button>(editor,"Save");
        world.SelectedIndex=0;
        var scan=Get<Button>(editor,"ScanGlobals");
        scan.PerformClick();
        WaitFor(()=>scan.Enabled && scan.Text!="查詢中…","No BG1 dialogue index");
        world.SelectedIndex=2;
        Get<TextBox>(editor,"StorySearch").Text=key;
        InspectModal(editor,"StorySources",source=>{
            Get<TextBox>(source,"ReferenceSearch").Text="DRIZZT.DLG";
            Get<ComboBox>(source,"ReferenceKind").SelectedItem="增減";
            Need(Get<DataGridView>(source,"ReferenceList").RowCount==1,"Missing the single Drizzt increment");
            Need(Get<ComboBox>(source,"ReferenceResult").Items.Contains("可查對話分支"),"Built editor lacks dialogue routes");
            InspectModal(source,"ShowDialogue",dialog=>{
                var choices=Get<ComboBox>(dialog,"DialoguePicker");
                Need(choices.Items.Count==4,"The shared action did not resolve four transitions");
                choices.SelectedIndex=1;
                var reply=Get<TextBox>(dialog,"DialogueReply");
                Need(reply.Text.Contains("2459") && choices.Text.Contains("回應 9"),"Wrong first reply");
                InspectModal(dialog,"EditDialogue",plan=>{
                    var rows=Get<DataGridView>(plan,"RelatedList");
                    Need(rows.RowCount==2 && rows.Rows.Cast<DataGridViewRow>().Any(r=>(string)r.Cells[1].Value=="HELPDRIZZT"),
                        "Wrong Drizzt branch conditions");
                    // The dialogue spells the key DrizztGnolls while the GAM stores it in capitals.
                    rows.CurrentCell=rows.Rows.Cast<DataGridViewRow>().Single(r=>
                        String.Equals((string)r.Cells[1].Value,key,StringComparison.OrdinalIgnoreCase)).Cells[0];
                    Console.WriteLine("Branch counter in condition editor: "+rows.CurrentRow.Cells[1].Value);
                    var values=Get<ComboBox>(plan,"RelatedChoice");
                    Need(values.Items.Cast<object>().Any(c=>c.ToString().StartsWith("0 ")),
                        "Counter zero missing. Choices "+String.Join(", ",values.Items.Cast<object>())+" "+Get<TextBox>(plan,"RelatedDetail").Text);
                    values.SelectedItem=values.Items.Cast<object>().Single(c=>c.ToString().StartsWith("0 "));
                    Get<Button>(plan,"PreviewRelated").PerformClick();
                    Need(rows.RowCount==1 && !save.Enabled,"Preview changed values or selected another condition");
                    Get<Button>(plan,"ApplyRelated").PerformClick();
                    Need(plan.DialogResult==DialogResult.OK,"Branch adjustment failed");
                });
            });
        });
        Need(isolated() && save.Enabled && File.ReadAllBytes(slot).SequenceEqual(before),"Branch was not draft-only");
        save.PerformClick();
        var copies=Directory.GetFiles(Path.Combine(root,"備份","BGEE"),"BALDUR.GAM",SearchOption.AllDirectories);
        Need(!save.Enabled && isolated() && File.ReadAllBytes(slot).SequenceEqual(wanted) &&
            File.ReadAllBytes(Path.ChangeExtension(slot,"SAV")).SequenceEqual(areas) && intact(slot) && copies.Length==5 &&
            copies.Any(f=>File.ReadAllBytes(f).SequenceEqual(before) && intact(f)),
            "Drizzt branch changed an unrelated value or lost its backup");
        Console.WriteLine("PASS branch backup and unchanged companions: "+String.Join(", ",companions.Keys));
    }

    static void VerifyProgress(Form editor,bool pending)
    {
        Exception error=null;
        using(var timer=new System.Windows.Forms.Timer {Interval=75})
        {
            timer.Tick+=delegate {
                timer.Stop();
                var dialog=Application.OpenForms.Cast<Form>().Single(f=>f.Modal);
                try
                {
                    Get<ComboBox>(dialog,"ReviewGroup").SelectedItem="待儲存";
                    var list=Get<DataGridView>(dialog,"ReviewList");
                    var detail=Get<DataGridView>(dialog,"ReviewFields");
                    Need(list.RowCount==(pending ? 2 : 0),"Incorrect pending count across restart");
                    var keys=new[]{"DRIZZTGNOLLS","SPRITE_IS_DEADDRIZZT"};
                    for(int i=0;i<list.RowCount;i++)
                    {
                        list.CurrentCell=list[0,i];
                        Need(detail.RowCount==1 && (string)detail[1,0].Value==keys[i] &&
                            (string)detail[2,0].Value=="未記錄" && (string)detail[3,0].Value==(i==0 ? "12" : "1"),
                            "Built progress review showed the wrong saved or draft value");
                    }
                    Need(pending || detail.RowCount==0,"Stale progress details after restart");
                }
                catch(Exception ex) { error=ex; }
                finally { dialog.Close(); }
            };
            timer.Start();
            Get<Button>(editor,"CheckProgress").PerformClick();
            Need(!timer.Enabled,"Missing progress review in the built editor");
        }
        if(error!=null) throw error;
    }

    static void VerifyRelated(Form editor,TabControl tabs,string root,string slot,Func<bool> isolated)
    {
        var save=Get<Button>(editor,"Save");
        var before=File.ReadAllBytes(slot);
        var wanted=(byte[])before.Clone();
        int start=BitConverter.ToInt32(before,0x38);
        int count=BitConverter.ToInt32(before,0x3c);
        Exception error=null;
        using(var timer=new System.Windows.Forms.Timer {Interval=75})
        {
            timer.Tick+=delegate {
                timer.Stop();
                var modal=Application.OpenForms.Cast<Form>().Single(f=>f.Modal);
                try
                {
                    var grid=Get<DataGridView>(modal,"RelatedList");
                    foreach(var key in new[]{"DRIZZTGNOLLS","SPRITE_IS_DEADDRIZZT"})
                    {
                        var row=grid.Rows.Cast<DataGridViewRow>().Single(r=>(string)r.Cells[1].Value==key);
                        grid.CurrentCell=row.Cells[0];
                        int value=key=="DRIZZTGNOLLS" ? 12 : 1;
                        int offset=Enumerable.Range(0,count).Select(n=>start+n*84)
                            .Single(at=>System.Text.Encoding.ASCII.GetString(before,at,32).TrimEnd('\0')==key);
                        BitConverter.GetBytes(value).CopyTo(wanted,offset+0x28);
                        var choice=Get<ComboBox>(modal,"RelatedChoice");
                        choice.SelectedItem=choice.Items.Cast<object>().Single(c=>c.ToString().StartsWith(value+" "));
                    }
                    Get<Button>(modal,"PreviewRelated").PerformClick();
                    Need(!save.Enabled && grid.RowCount==2,"Premature or incomplete related adjustment");
                    Get<Button>(modal,"ApplyRelated").PerformClick();
                    Need(modal.DialogResult==DialogResult.OK,"Built related apply failed");
                }
                catch(Exception ex) { error=ex; modal.Close(); }
            };
            timer.Start();
            Get<Button>(editor,"NpcRelated").PerformClick();
            Need(!timer.Enabled,"Missing related entry point");
        }
        if(error!=null) throw error;
        Need(tabs.SelectedIndex==3 && isolated() && save.Enabled && Get<Button>(editor,"NpcRevertBatch").Enabled &&
            File.ReadAllBytes(slot).SequenceEqual(before),"Wrong page, undo unavailable or premature save");
        save.PerformClick();
        Need(isolated() && !save.Enabled && File.ReadAllBytes(slot).SequenceEqual(wanted) &&
            Directory.GetFiles(Path.Combine(root,"備份"),"BALDUR.GAM",SearchOption.AllDirectories)
                .Any(file=>File.ReadAllBytes(file).SequenceEqual(before)),"Related backup or committed bytes were wrong");
    }

    static void VerifyScriptChanges(Form editor,TabControl tabs)
    {
        Exception error=null;
        using(var reviewTimer=new System.Windows.Forms.Timer {Interval=80})
        using(var referencesTimer=new System.Windows.Forms.Timer {Interval=80})
        {
            referencesTimer.Tick+=delegate {
                referencesTimer.Stop();
                var window=Application.OpenForms.Cast<Form>().Single(f=>f.Name=="ReferenceDialog");
                try
                {
                    Get<ComboBox>(window,"ReferenceResult").SelectedItem="草稿改變判斷";
                    Get<TextBox>(window,"ReferenceSearch").Text="DRIZZT.DLG";
                    var list=Get<DataGridView>(window,"ReferenceList");
                    var trigger=list.Rows.Cast<DataGridViewRow>().Single(r=>(string)r.Cells[3].Value=="12");
                    Need((string)trigger.Cells[4].Value=="符合" && (string)trigger.Cells[5].Value=="不符合" &&
                        (string)trigger.Cells[6].Value=="不符合","Built editor confused the saved 12 with either 13");
                    list.CurrentCell=trigger.Cells[0];
                    Need(window.Controls.Find("ShowSection",true).Length==1,"No same-section inspection in the built editor");
                    InspectModal(window,"ShowSection",section=>{
                        var check=Get<DataGridView>(section,"SectionList").CurrentRow;
                        Need((string)check.Cells[0].Value=="DRIZZTGNOLLS" && (string)check.Cells[2].Value=="符合" &&
                            (string)check.Cells[3].Value=="不符合" && (string)check.Cells[4].Value=="不符合",
                            "Section did not preserve the selected dialogue check");
                    });
                    Get<TextBox>(window,"SourceSearch").Text="HELPDRIZZT";
                    Get<Button>(window,"OpenSourceVariable").PerformClick();
                    Need(window.DialogResult==DialogResult.OK,"Cannot navigate from DRIZZT.DLG");
                }
                catch(Exception ex) { error=ex; window.Close(); }
            };
            reviewTimer.Tick+=delegate {
                reviewTimer.Stop();
                var review=Application.OpenForms.Cast<Form>().Single(f=>f.Name=="ProgressDialog");
                try
                {
                    var read=Get<Button>(review,"ReviewSources");
                    if (read.Text=="載入腳本索引") read.PerformClick();
                    WaitFor(()=>read.Text=="查看引用…","Built editor did not finish loading references");
                    Get<ComboBox>(review,"ReviewGroup").SelectedItem="判斷改變";
                    Get<TextBox>(review,"ReviewSearch").Text="DRIZZTGNOLLS";
                    Need(Get<Label>(review,"ReviewImpact").Text.Contains("不再符合 1"),"No change for 12 to 13");
                    referencesTimer.Start();
                    read.PerformClick();
                    Need(!referencesTimer.Enabled,"Reference action was unavailable");
                }
                catch(Exception ex) { error=ex; }
                finally { if (review.DialogResult==DialogResult.None) review.Close(); }
            };
            reviewTimer.Start();
            Get<Button>(editor,"CheckProgress").PerformClick();
            Need(!reviewTimer.Enabled,"Built review action was unavailable");
        }
        if(error!=null) throw error;
        Need(tabs.SelectedIndex==2 && Get<TextBox>(editor,"StoryKey").Text=="HELPDRIZZT",
            "Built editor did not reach the related story");
    }

    static void VerifyBatch(Form editor,TabControl tabs,string root,string slot,Func<bool> isolated)
    {
        var before=File.ReadAllBytes(slot);
        var wanted=(byte[])before.Clone();
        int start=BitConverter.ToInt32(before,0x38), count=BitConverter.ToInt32(before,0x3c);
        string[] keys={"DRIZZTGNOLLS","SPRITE_IS_DEADDRIZZT"};
        for (int i=0;i<keys.Length;i++)
        {
            int offset=Enumerable.Range(0,count).Select(n=>start+n*84)
                .Single(at=>System.Text.Encoding.ASCII.GetString(before,at,32).TrimEnd('\0')==keys[i]);
            BitConverter.GetBytes(i==0?13:0).CopyTo(wanted,offset+0x28);
        }
        var source=Path.Combine(Directory.CreateDirectory(Path.Combine(root,"Reference")).FullName,"BALDUR.GAM");
        File.WriteAllBytes(source,wanted);
        var page=Get<UserControl>(editor,"WorldState");
        page.GetType().GetMethod("SetComparison",BindingFlags.Instance|BindingFlags.NonPublic)
            .Invoke(page,new object[]{source});
        var save=Get<Button>(editor,"Save");
        tabs.SelectedIndex=0;
        Exception error=null;
        using(var timer=new System.Windows.Forms.Timer {Interval=80})
        {
            timer.Tick+=delegate {
                timer.Stop();
                var modal=Application.OpenForms.Cast<Form>().Single(f=>f.Modal);
                try
                {
                    var grid=Get<DataGridView>(modal,"ComparisonList");
                    Need(grid.RowCount==2,"Unexpected extra difference");
                    foreach(string key in keys)
                    {
                        var row=grid.Rows.Cast<DataGridViewRow>().Single(r=>(string)r.Cells[2].Value==key);
                        grid.CurrentCell=row.Cells[0];
                        typeof(DataGridView).GetMethod("OnCellClick",BindingFlags.NonPublic|BindingFlags.Instance)
                            .Invoke(grid,new object[]{new DataGridViewCellEventArgs(0,row.Index)});
                    }
                    Get<Button>(modal,"PreviewDifferences").PerformClick();
                    Need(!save.Enabled && grid.RowCount==2,"Premature or incomplete batch");
                    Get<Button>(modal,"ApplyDifferences").PerformClick();
                    Need(modal.DialogResult==DialogResult.OK,"Failed to stage differences");
                }
                catch(Exception ex) { error=ex; modal.Close(); }
            };
            timer.Start();
            Get<Button>(editor,"BringGlobals").PerformClick();
            Need(!timer.Enabled,"Built comparison not available");
        }
        if(error!=null) throw error;
        Need(isolated() && save.Enabled && File.ReadAllBytes(slot).SequenceEqual(before),"Write before Save");
        VerifyScriptChanges(editor,tabs);
        Need(isolated() && save.Enabled && File.ReadAllBytes(slot).SequenceEqual(before) &&
            File.ReadAllBytes(source).SequenceEqual(wanted),"Looking up references modified a file or cleared the draft");
        save.PerformClick();
        Need(isolated() && !save.Enabled && File.ReadAllBytes(slot).SequenceEqual(wanted) &&
            File.ReadAllBytes(source).SequenceEqual(wanted) && Directory.GetFiles(Path.Combine(root,"備份"),"BALDUR.GAM",
                SearchOption.AllDirectories).Any(file=>File.ReadAllBytes(file).SequenceEqual(before)),
            "Saved batch, source or backup differs from expected bytes");
    }

    static void VerifyComparison(Form editor,TabControl tabs,string root,string slot)
    {
        var before = File.ReadAllBytes(slot);
        var backup = Directory.GetFiles(Path.Combine(root,"備份"),"BALDUR.GAM",SearchOption.AllDirectories).First();
        var original = File.ReadAllBytes(backup);
        var page = Get<UserControl>(editor,"WorldState");
        page.GetType().GetMethod("SetComparison",BindingFlags.Instance|BindingFlags.NonPublic)
            .Invoke(page,new object[] { backup });
        var npc = Get<DataGridView>(editor,"NpcList");
        Need(npc.RowCount==1 && (string)npc[2,0].Value=="1" && (string)npc[3,0].Value=="未記錄",
            "Backup comparison lost the NPC difference");
        tabs.SelectedIndex = 2;
        var story = Get<DataGridView>(editor,"StoryList");
        Need(story.RowCount==1 && (string)story[2,0].Value=="12" && (string)story[3,0].Value=="未記錄",
            "Story comparison lost the encounter count");
        tabs.SelectedIndex = 1;
        Exception error = null;
        using (var timer = new System.Windows.Forms.Timer { Interval = 80 })
        {
            timer.Tick += delegate {
                timer.Stop();
                var modal = Application.OpenForms.Cast<Form>().Single(f=>f.Modal);
                try
                {
                    var list = Get<DataGridView>(modal,"DrizztDetailsList");
                    Need(modal.Name=="DrizztDetails" && list.ReadOnly && list.RowCount==13 &&
                        list.Rows.Cast<DataGridViewRow>().Any(r=>(string)r.Cells[1].Value=="SPRITE_IS_DEADC6DRIZZ2" &&
                            (string)r.Cells[3].Value=="未選二代目標") &&
                        list.Rows.Cast<DataGridViewRow>().Any(r=>(string)r.Cells[1].Value=="DRIZZTGNOLLS" &&
                            ((string)r.Cells[2].Value).StartsWith("12")),"Built Drizzt view did not show the active encounter");
                }
                catch (Exception ex) { error=ex; }
                finally { modal.Close(); }
            };
            timer.Start();
            Get<Button>(editor,"ViewDrizztDetails").PerformClick();
            Need(!timer.Enabled,"Built Drizzt details not accessible");
        }
        if (error!=null) throw error;
        tabs.SelectedIndex = 2;
        Get<Button>(editor,"StoryClearCompare").PerformClick();
        Need(!npc.Columns[3].Visible && !story.Columns[3].Visible && File.ReadAllBytes(slot).SequenceEqual(before) &&
            File.ReadAllBytes(backup).SequenceEqual(original),"Built comparison changed a file or retained a stale source");
    }

    static void InspectModal(Control host,string button,Action<Form> inspect)
    {
        Exception failure=null;
        using(var timer=new System.Windows.Forms.Timer {Interval=65})
        {
            timer.Tick+=delegate {
                timer.Stop();
                var modal=Application.OpenForms.Cast<Form>().LastOrDefault(f=>f!=host && f.Visible && f.Modal);
                try { Need(modal!=null,"No modal for "+button); inspect(modal); }
                catch(Exception error) { failure=new InvalidDataException("Inspecting "+button,error); }
                finally { if(modal!=null && modal.Visible) modal.Close(); }
            };
            timer.Start();
            Get<Button>(host,button).PerformClick();
            Need(!timer.Enabled,"Inactive "+button);
        }
        if(failure!=null) throw failure;
    }

    static void VerifyStoryDiscovery(Form editor,string root,string slot,Func<bool> isolated)
    {
        string slotFolder=Path.GetDirectoryName(slot);
        string backupFolder=Path.Combine(root,"備份");
        Func<string[]> backupFiles=()=>Directory.Exists(backupFolder)
            ? Directory.GetFiles(backupFolder,"*",SearchOption.AllDirectories) : new string[0];
        var before=Directory.GetFiles(slotFolder).ToDictionary(path=>path,File.ReadAllBytes);
        var backups=backupFiles().ToDictionary(path=>path,File.ReadAllBytes);
        var world=Get<TabControl>(editor,"WorldPages");
        var search=Get<TextBox>(editor,"GlobalSearch");
        var grid=Get<DataGridView>(editor,"GlobalList");
        var save=Get<Button>(editor,"Save");
        string query=search.Text;
        string selected=Get<TextBox>(editor,"GlobalName").Text;
        Need(world.SelectedIndex==0 && selected.Length>0 && grid.CurrentRow!=null,
            "Discovery fixture has no selected variable");
        var values=grid.CurrentRow.Cells.Cast<DataGridViewCell>().Select(cell=>cell.Value).ToArray();
        bool hadDraft=save.Enabled;

        Need(editor.Controls.Find("DiscoverStories",true).OfType<Button>().Any(),
            "Built variable page is missing story discovery");
        InspectModal(editor,"DiscoverStories",dialog=>{
            Need(dialog.Name=="StoryDiscovery","The variable page opened the wrong discovery dialog");
            var kind=Get<ComboBox>(dialog,"DiscoveryKind");
            var filter=Get<TextBox>(dialog,"DiscoverySearch");
            var list=Get<ListBox>(dialog,"DiscoveryList");
            var detail=Get<TextBox>(dialog,"DiscoveryDetail");
            Need(kind.SelectedIndex==0 && list.Items.Count>0 && detail.ReadOnly && detail.Multiline,
                "Discovery did not open with all candidates and read-only details");
            var source=Get<ComboBox>(dialog,"DiscoverySource");
            int beforeFilter=list.Items.Count;
            foreach(string label in new[]{"有對話引用","有腳本引用","目前僅見生物檔"})
            {
                source.SelectedItem=label;
                Need(list.Items.Count>0 && list.Items.Count<beforeFilter && detail.Text.Contains(label),
                    "Built source filter failed for "+label);
            }
            source.SelectedItem="全部來源";
            Need(list.Items.Count==beforeFilter,"Clearing sources lost candidates");

            Action<int,string> verifySource=(category,extension)=>{
                filter.Clear();
                kind.SelectedIndex=category;
                int total=list.Items.Count;
                filter.Text=extension;
                Need(list.Items.Count>0 && list.Items.Count<=total,
                    "No discovery matches for "+extension+" in its category");
                bool sourceShown=false;
                for(int i=0;i<list.Items.Count && !sourceShown;i++)
                {
                    list.SelectedIndex=i;
                    sourceShown=detail.Text.IndexOf(extension,StringComparison.OrdinalIgnoreCase)>=0;
                }
                Need(sourceShown,"Discovery matches did not show their "+extension+" source");
                string previous=detail.Text;
                filter.Text="__world_build_discovery_no_match__";
                Need(list.Items.Count==0 && list.SelectedIndex==-1 && detail.Text!=previous &&
                    detail.Text.IndexOf(extension,StringComparison.OrdinalIgnoreCase)<0,
                    "A no-match search retained discovery results or stale details");
                filter.Clear();
                Need(list.Items.Count==total,"Clearing discovery search lost category results");
            };
            verifySource(1,".BCS");
            verifySource(1,".DLG");
            verifySource(2,".CRE");
            filter.Text=".CRE";
            kind.SelectedIndex=1;
            Need(list.Items.Count==0,"Story candidates include creature files");
        });

        Need(world.SelectedIndex==0 && search.Text==query && Get<TextBox>(editor,"GlobalName").Text==selected &&
            grid.CurrentRow!=null && grid.CurrentRow.Cells.Cast<DataGridViewCell>().Select(cell=>cell.Value).SequenceEqual(values) &&
            save.Enabled==hadDraft && isolated(),"Closing discovery changed the active slot, selection or draft");
        Need(Directory.GetFiles(slotFolder).Length==before.Count && before.All(file=>
            File.Exists(file.Key) && File.ReadAllBytes(file.Key).SequenceEqual(file.Value)) &&
            backupFiles().Length==backups.Count && backups.All(file=>
                File.Exists(file.Key) && File.ReadAllBytes(file.Key).SequenceEqual(file.Value)),
            "Discovery changed the slot files or backups");
        Console.WriteLine("PASS built story discovery, category and source search, empty results and read-only return");
    }

    static void VerifyInheritanceOverview(Form editor,string slot,bool secondGame)
    {
        var files=Directory.GetFiles(Path.GetDirectoryName(slot));
        var before=files.ToDictionary(path=>path,File.ReadAllBytes);
        var save=Get<Button>(editor,"Save");
        var undo=Get<Button>(editor,"InheritanceRevertBatch");
        bool hadDraft=save.Enabled, couldUndo=undo.Enabled;
        string[] expected={"NEERA_ROMANCE","DORN_ROMANCE_2","RASAAD_ROMANCE","BD_HAVE_SOD","SPRITE_IS_DEADDRIZZT",
            "CHAN06","SW1H15","SW1H16","MISC47","BDSW1H06","BDHAMM02","BDROBE05","BDBELT02","BDAMUL02",
            "BDHELM09","BDHELM11","BDDART01","BDBRD03","BDSHLD01","BDSW2H01"};
        InspectModal(editor,"ViewInheritanceOverview",overview=>{
            Need(overview.Name=="InheritanceOverview","Wrong inheritance overview dialog");
            var rows=Get<DataGridView>(overview,"OverviewRows");
            var search=Get<TextBox>(overview,"OverviewSearch");
            Need(rows.ReadOnly && rows.ColumnCount==6 && rows.RowCount==expected.Length &&
                rows.Rows.Cast<DataGridViewRow>().Select(row=>(string)row.Tag).OrderBy(key=>key)
                    .SequenceEqual(expected.OrderBy(key=>key)),"Missing or duplicate inheritance rows, or overview is editable");
            if(secondGame)
            {
                Need(rows.Rows.Cast<DataGridViewRow>().All(row=>{
                    string source=Convert.ToString(row.Cells[1].Value);
                    return !source.Any(Char.IsDigit) && !source.Contains("持有") && !source.Contains("未記錄");
                }),"Unselected BG1 source displayed evidence or values");
            }
            search.Text="sw1h15";
            Need(rows.RowCount==1 && (string)rows.Rows[0].Tag=="SW1H15" &&
                Convert.ToString(rows[0,0].Value).Contains("冰亡"),"Item-code filter missed Ice Death");
            search.Text="BD_SOD_IMPORT_11";
            Need(rows.RowCount==1 && (string)rows.Rows[0].Tag=="BDSW2H01" &&
                Convert.ToString(rows[0,0].Value).Contains("龍刃"),"Variable filter missed the Dragon Blade");
        });
        InspectModal(editor,"ViewInheritanceOverview",overview=>{
            Need(String.IsNullOrEmpty(Get<TextBox>(overview,"OverviewSearch").Text) &&
                Get<DataGridView>(overview,"OverviewRows").RowCount==expected.Length,"Reopened overview kept the old filter");
        });
        Need(save.Enabled==hadDraft && undo.Enabled==couldUndo &&
            Directory.GetFiles(Path.GetDirectoryName(slot)).OrderBy(path=>path).SequenceEqual(files.OrderBy(path=>path)) &&
            before.All(pair=>File.ReadAllBytes(pair.Key).SequenceEqual(pair.Value)),
            "Opening, searching or closing the overview changed the draft, undo state or slot files");
        Console.WriteLine("PASS built inheritance overview, search and read-only return for "+(secondGame ? "BG2EE" : "BGEE"));
    }

    static void VerifyFlags(string root)
    {
        string settings=Path.Combine(root,"bg2.xml");
        if(!File.Exists(settings)) return;
        File.Copy(settings,Path.Combine(root,"使用設定.xml"),true);
        string slot=Path.Combine(root,"second","000000008-Test","BALDUR.GAM");
        string sav=Path.ChangeExtension(slot,"SAV");
        byte[] baseline=File.ReadAllBytes(slot), areas=File.ReadAllBytes(sav);
        string[] keys={"BG1DRIZZTITEM","BD_HAVE_SOD","BD_SOD_IMPORT_11"};
        string[] encounter={"SPRITE_IS_DEADC6DRIZZ2","DRIZZTFIGHTBODHI"};
        byte[] afterFlags=null, afterSection=null;
        var type=Assembly.LoadFrom(Path.Combine(root,"Editor.exe")).GetType("ThreeRealms.EditorForm",true);
        for(int pass=0; pass<4; pass++)
        using(var editor=(Form)Activator.CreateInstance(type,true))
        {
            editor.ShowInTaskbar=false;
            editor.StartPosition=FormStartPosition.Manual;
            editor.Location=new Point(-6000,-6000);
            editor.Show();
            Get<TabControl>(editor,"Pages").SelectedIndex=5;
            WaitFor(()=>Get<Button>(editor,"ScanGlobals").Enabled,"No BG2 catalog");
            Func<bool> isolated=()=>{
                var session=type.GetField("session",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(editor);
                return session!=null && String.Equals(slot,(string)session.GetType().GetProperty("Target",
                    BindingFlags.Instance|BindingFlags.NonPublic).GetValue(session,null),StringComparison.OrdinalIgnoreCase);
            };
            Need(isolated(),"Refusing to write outside isolated BG2 slot");
            Get<TabControl>(editor,"WorldPages").SelectedIndex=1;
            var save=Get<Button>(editor,"Save");
            Need(!save.Enabled,"Unexpected existing draft");
            if(pass==0) VerifyInheritanceOverview(editor,slot,true);
            if(pass==1)
            {
                var world=Get<TabControl>(editor,"WorldPages");
                var actors=Get<ComboBox>(editor,"Actor");
                Need(actors.Items.Count>1,"Expected second actor in BG2 fixture");
                actors.SelectedIndex=1;
                var selectedActor=actors.SelectedItem;
                var originalBytes=Draft(editor);
                SwitchUi(editor,true);
                Need(actors.SelectedIndex==1 && actors.SelectedItem==selectedActor && originalBytes.SequenceEqual(Draft(editor)) &&
                    Get<Label>(editor,"GameTitle").Text=="Baldur's Gate II","Second actor lost");
                SwitchUi(editor,false);
                Need(actors.SelectedIndex==1 && actors.SelectedItem==selectedActor && originalBytes.SequenceEqual(Draft(editor)),
                    "Second actor changed on return");
                Console.WriteLine("PASS BG2 second actor identity and bytes on UI round trip");
                VerifyNpcRelations(editor,world,slot,true);
                VerifyNewAdventures(editor,world,slot,false);
                VerifyPersonRoutes(editor,world,slot,"NEERA","NEERAROMANCEACTIVE","OHN_NEERASUMMONED");
                VerifyPersonRoutes(editor,world,slot,"VICONIA","VICONIAVAMPIRE","VICONIASUMMONED");
                VerifyQuestFlow(editor,world,slot,"YOSHIMOSUMMONED","FATESP.DLG");
                VerifyQuestFlow(editor,world,slot,"BD_SOD_IMPORT_11","BDSODIMP.BCS");
                VerifyQuestFlow(editor,world,slot,"ODRENRITUALDONE","AR3020.BCS");
                VerifyQuestFlow(editor,world,slot,keys[0],"AR0602.BCS","C6DRIZZ1.DLG");
                world.SelectedIndex=1;
            }
            if (pass>=2)
            {
                if(pass==2)
                {
                    var world=Get<TabControl>(editor,"WorldPages");
                    VerifyNpcProfile(editor,world,slot,"DRIZZT","未記錄",null,false);
                    VerifyNpcProfile(editor,world,slot,"C6DRIZZ2","1",null,false);
                    world.SelectedIndex=1;
                }
                InspectModal(editor,"ViewDrizztDetails",window=>{
                    var list=Get<DataGridView>(window,"DrizztDetailsList");
                    var evidence=Get<TextBox>(window,"DrizztEvidence");
                    Need(evidence.ReadOnly && evidence.Text.Contains("C6DRIZZ1.DLG") && evidence.Text.Contains("低於 12") &&
                        evidence.Text.Contains("復仇"),"Missing Drizzt special encounter in built editor");
                    foreach (var key in encounter)
                        Need(list.Rows.Cast<DataGridViewRow>().Single(r=>(string)r.Cells[1].Value==key)
                            .Cells[3].Value.ToString().StartsWith("1"),"Missing reopened "+key);
                    Need((string)list.Rows.Cast<DataGridViewRow>().Single(r=>(string)r.Cells[1].Value==
                        "SPRITE_IS_DEADDRIZZT").Cells[3].Value=="未記錄","Changed the other death count");
                });
                Need(isolated() && !save.Enabled && File.ReadAllBytes(sav).SequenceEqual(areas),
                    "Reopened player slot or unexpected side effects");
                if(pass==2)
                {
                    byte[] original=File.ReadAllBytes(slot);
                    Get<TabControl>(editor,"WorldPages").SelectedIndex=0;
                    var scan=Get<Button>(editor,"ScanGlobals");
                    scan.PerformClick();
                    WaitFor(()=>scan.Enabled && scan.Text.Contains("重掃"),"No BG2 script index for the section editor");
                    Get<TextBox>(editor,"GlobalSearch").Text="BD_HAVE_SOD";
                    VerifyStoryDiscovery(editor,root,slot,isolated);
                    InspectModal(editor,"GlobalSources",window=>{
                        Get<TextBox>(window,"ReferenceSearch").Text="AR0808.BCS";
                        Get<ComboBox>(window,"ReferenceKind").SelectedItem="判斷";
                        Need(Get<DataGridView>(window,"ReferenceList").RowCount==1,"Expected one common prerequisite");
                        InspectModal(window,"ShowSection",section=>{
                            Need(section.Controls.Find("EditSection",true).Length==1,"No supported section editing in this build");
                            var pages=Get<TabControl>(section,"SectionPages");
                            pages.SelectedIndex=1;
                            var actions=Get<DataGridView>(section,"SectionActions");
                            Need((string)actions[1,0].Value=="BD_SOD_IMPORT_01" &&
                                actions[2,0].Value.ToString().Contains("設為 2"),"Unexpected sword action");
                            pages.SelectedIndex=0;
                            InspectModal(section,"EditSection",plan=>{
                                var rows=Get<DataGridView>(plan,"RelatedList");
                                Need(rows.RowCount==2,"Other rules offered for an isolated section");
                                rows.CurrentCell=rows.Rows.Cast<DataGridViewRow>().Single(r=>
                                    (string)r.Cells[1].Value=="BD_SOD_IMPORT_01").Cells[0];
                                var choices=Get<ComboBox>(plan,"RelatedChoice");
                                choices.SelectedItem=choices.Items.Cast<object>().Single(c=>c.ToString().StartsWith("1 "));
                                Get<Button>(plan,"PreviewRelated").PerformClick();
                                Need(rows.RowCount==1 && !save.Enabled && isolated() &&
                                    Get<Label>(plan,"SectionForecast").Text.Contains("符合 2"),"Built preview changed slot or lost condition");
                                Get<Button>(plan,"ApplyRelated").PerformClick();
                            });
                        });
                    });
                    Need(save.Enabled && isolated() && original.SequenceEqual(File.ReadAllBytes(slot)) &&
                        Get<TextBox>(editor,"StoryKey").Text=="BD_SOD_IMPORT_01","Section lost navigation or wrote too soon");
                    save.PerformClick();
                    Need(!save.Enabled && isolated(),"Section did not reload the same slot");
                    var backups=Directory.GetFiles(Path.Combine(root,"備份","BG2EE"),"BALDUR.GAM",SearchOption.AllDirectories);
                    Need(backups.Length==3 && backups.Any(file=>File.ReadAllBytes(file).SequenceEqual(original) &&
                        File.ReadAllBytes(Path.ChangeExtension(file,"SAV")).SequenceEqual(areas)),"Missing full section backup");
                    afterSection=File.ReadAllBytes(slot);
                    int previous=BitConverter.ToInt32(original,0x38), n=BitConverter.ToInt32(original,0x3c);
                    int next=BitConverter.ToInt32(afterSection,0x38), added=next+n*84;
                    Need(BitConverter.ToInt32(afterSection,0x3c)==n+1 &&
                        afterSection.Skip(next).Take(n*84).SequenceEqual(original.Skip(previous).Take(n*84)) &&
                        System.Text.Encoding.ASCII.GetString(afterSection,added,32).TrimEnd('\0')=="BD_SOD_IMPORT_01" &&
                        BitConverter.ToInt32(afterSection,added+0x28)==1 && areas.SequenceEqual(File.ReadAllBytes(sav)),
                        "A script action was applied, or a sibling record or area changed");
                }
                else
                {
                    Need(afterSection.SequenceEqual(File.ReadAllBytes(slot)),"Section bytes changed on reopen");
                    InspectModal(editor,"ViewImportItems",items=>{
                        var list=Get<DataGridView>(items,"ImportItemsList");
                        var sword=list.Rows.Cast<DataGridViewRow>().Single(r=>(string)r.Cells[3].Value=="BD_SOD_IMPORT_01");
                        var hammer=list.Rows.Cast<DataGridViewRow>().Single(r=>(string)r.Cells[3].Value=="BD_SOD_IMPORT_02");
                        Need((string)sword.Cells[5].Value=="1" && (string)hammer.Cells[5].Value=="未記錄",
                            "Reopened sword/hammer markers were not independent");
                    });
                    VerifyScriptDiagnosis(editor,slot);
                }
                editor.Close();
                Application.DoEvents();
                continue;
            }
            InspectModal(editor,"ViewImportItems",window=>{
                var grid=Get<DataGridView>(window,"ImportItemsList");
                Need(grid.RowCount==15,"Missing item comparisons");
                var shared=grid.Rows.Cast<DataGridViewRow>().Where(row=>(string)row.Cells[3].Value==keys[0]).ToArray();
                Need(shared.Length==3 && shared.All(row=>(string)row.Cells[5].Value==(pass==0 ? "未記錄" : "1")),
                    "Shared Drizzt flag disagreed between item rows");
                grid.CurrentCell=grid[0,14];
                Need(window.Controls.Find("AdjustImportFlags",true).Length==1,"No BG2 item flag editor in built application");
                InspectModal(window,"AdjustImportFlags",plan=>{
                    var rows=Get<DataGridView>(plan,"RelatedList");
                    Need(rows.RowCount==14 && (string)rows.CurrentRow.Cells[1].Value==keys[2],"Wrong initial flag or group");
                    foreach(string key in keys)
                    {
                        var row=rows.Rows.Cast<DataGridViewRow>().Single(r=>(string)r.Cells[1].Value==key);
                        Need((string)row.Cells[2].Value==(pass==0 ? "未記錄" : "1"),"Wrong saved value for "+key);
                        if(pass!=0) continue;
                        rows.CurrentCell=row.Cells[0];
                        var choice=Get<ComboBox>(plan,"RelatedChoice");
                        choice.SelectedItem=choice.Items.Cast<object>().Single(c=>c.ToString().StartsWith("1 "));
                    }
                    if(pass!=0) return;
                    Get<Button>(plan,"PreviewRelated").PerformClick();
                    Need(rows.RowCount==3 && !save.Enabled && isolated(),"Incorrect BG2 preview");
                    Get<Button>(plan,"ApplyRelated").PerformClick();
                    Need(plan.DialogResult==DialogResult.OK,"Cannot apply BG2 flags");
                });
            });
            if(pass==0)
            {
                Need(save.Enabled && isolated() && Get<Button>(editor,"InheritanceRevertBatch").Enabled &&
                    File.ReadAllBytes(slot).SequenceEqual(baseline),"Premature flag write or no undo");
                save.PerformClick();
                Need(!save.Enabled && isolated(),"BG2 save did not reload");
                var copy=Directory.GetFiles(Path.Combine(root,"備份","BG2EE"),"BALDUR.GAM",SearchOption.AllDirectories).Single();
                Need(File.ReadAllBytes(copy).SequenceEqual(baseline) && File.ReadAllBytes(Path.ChangeExtension(copy,"SAV")).SequenceEqual(areas),
                    "BG2 backup is incomplete");
            }
            byte[] actual=File.ReadAllBytes(slot);
            int start=BitConverter.ToInt32(actual,0x38), count=BitConverter.ToInt32(actual,0x3c);
            int oldStart=BitConverter.ToInt32(baseline,0x38), oldCount=BitConverter.ToInt32(baseline,0x3c);
            Need(count==oldCount+keys.Length && actual.Skip(start).Take(oldCount*84).SequenceEqual(baseline.Skip(oldStart).Take(oldCount*84)) &&
                File.ReadAllBytes(sav).SequenceEqual(areas),"Unselected BG2 globals or areas changed");
            foreach(string key in keys)
            {
                int offset=Enumerable.Range(oldCount,keys.Length).Select(i=>start+i*84).Single(at=>
                    System.Text.Encoding.ASCII.GetString(actual,at,32).TrimEnd('\0')==key);
                Need(BitConverter.ToInt32(actual,offset+0x28)==1,"Incorrect stored flag "+key);
            }
            if(pass==0) afterFlags=actual;
            else
            {
                Need(actual.SequenceEqual(afterFlags),"Item flag slot changed on reopen");
                InspectModal(editor,"ViewDrizztDetails",window=>{
                    var list=Get<DataGridView>(window,"DrizztDetailsList");
                    list.CurrentCell=list.Rows.Cast<DataGridViewRow>().Single(r=>(string)r.Cells[1].Value==encounter[0]).Cells[0];
                    InspectModal(window,"EditDrizztRecords",plan=>{
                        var rows=Get<DataGridView>(plan,"RelatedList");
                        Need(rows.RowCount==6 && (string)rows.CurrentRow.Cells[1].Value==encounter[0],
                            "Wrong current-game group in delivery");
                        foreach(string key in encounter)
                        {
                            rows.CurrentCell=rows.Rows.Cast<DataGridViewRow>().Single(r=>(string)r.Cells[1].Value==key).Cells[0];
                            var choice=Get<ComboBox>(plan,"RelatedChoice");
                            choice.SelectedItem=choice.Items.Cast<object>().Single(c=>c.ToString().StartsWith("1 "));
                        }
                        Get<Button>(plan,"PreviewRelated").PerformClick();
                        Need(rows.RowCount==2 && !save.Enabled && isolated(),"Premature Drizzt change");
                        Get<Button>(plan,"ApplyRelated").PerformClick();
                    });
                });
                Need(save.Enabled && isolated() && File.ReadAllBytes(slot).SequenceEqual(afterFlags) &&
                    Get<Button>(editor,"InheritanceRevertBatch").Enabled,"Missing current-game draft");
                save.PerformClick();
                Need(!save.Enabled && isolated(),"Did not reload the second BG2 backup");
                var copies=Directory.GetFiles(Path.Combine(root,"備份","BG2EE"),"BALDUR.GAM",SearchOption.AllDirectories);
                Need(copies.Length==2 && copies.Any(file=>File.ReadAllBytes(file).SequenceEqual(afterFlags) &&
                    File.ReadAllBytes(Path.ChangeExtension(file,"SAV")).SequenceEqual(areas)),
                    "Missing full backup of the flag-only save");
                byte[] updated=File.ReadAllBytes(slot);
                int nextStart=BitConverter.ToInt32(updated,0x38);
                Need(BitConverter.ToInt32(updated,0x3c)==count+2 &&
                    updated.Skip(nextStart).Take(count*84).SequenceEqual(actual.Skip(start).Take(count*84)) &&
                    File.ReadAllBytes(sav).SequenceEqual(areas),"Earlier globals or area changed");
                foreach(string key in encounter)
                {
                    int offset=Enumerable.Range(count,2).Select(i=>nextStart+i*84).Single(at=>
                        System.Text.Encoding.ASCII.GetString(updated,at,32).TrimEnd('\0')==key);
                    Need(BitConverter.ToInt32(updated,offset+0x28)==1,"Incorrect current-game record "+key);
                }
            }
            editor.Close();
            Application.DoEvents();
        }
        Console.WriteLine("PASS built BG2 item flag preview, three writes, complete backup, unchanged SAV and restart");
        Console.WriteLine("PASS same-section judgments, BG2 Drizzt and Bodhi writes, second backup and independent death on reopen");
        Console.WriteLine("PASS built section edit, read-only response, third backup and sword-only marker on fourth open");
    }
    [STAThread]
    public static int Main(string[] args)
    {
        if (args.Length == 1 && (args[0] == "--isolated" || args[0]=="--language" || args[0]=="--restored"))
        {
            string sandbox = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
            Need(sandbox.StartsWith(Path.Combine(Path.GetTempPath(),"ThreeRealms-Build-"), StringComparison.OrdinalIgnoreCase),
                "Tests may only run under a dedicated temporary folder");
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Control.CheckForIllegalCrossThreadCalls = true;
            int result = 1;
            using (var run = new System.Windows.Forms.Timer { Interval = 20 })
            {
                run.Tick += delegate {
                    run.Stop();
                    try
                    {
                        if(args[0]=="--isolated") { Verify(sandbox); VerifyFlags(sandbox); }
                        else Verify(sandbox,(string)XElement.Load(Path.Combine(sandbox,"使用設定.xml")).Elements("profile")
                            .Single(p=>(string)p.Attribute("id")=="BGEE").Attribute("language"),args[0]=="--restored");
                        result = 0;
                    }
                    catch (Exception error) { Console.Error.WriteLine(error); }
                    finally { Application.ExitThread(); }
                };
                run.Start();
                Application.Run();
            }
            return result;
        }
        string root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"ThreeRealms-Build-"+Guid.NewGuid().ToString("N"))).FullName;
        try
        {
            string language=args.Length==4 ? args[3] : null;
            Need(language==null || language=="zh_CN" || language=="en_US","Unknown test language");
            string file = Path.Combine(Directory.CreateDirectory(Path.Combine(root,"save","000000027-Test")).FullName,"BALDUR.GAM");
            foreach (var source in Directory.GetFiles(Path.GetDirectoryName(Path.GetFullPath(args[1]))))
                File.Copy(source,Path.Combine(Path.GetDirectoryName(file),Path.GetFileName(source)));
            new XElement("settings",new XAttribute("game","BGEE"),language=="en_US" ? new XAttribute("uiLanguage","unknown") : null,
                new XElement("profile",new XAttribute("id","BGEE"),
                new XAttribute("folder",Path.Combine(root,"save")),new XAttribute("slot",file),new XAttribute("language",language ?? "zh_CN"),
                new XAttribute("install",args[2])),language==null ? null :
                new XElement("profile",new XAttribute("id","BG2EE"),new XAttribute("language","en_US"),
                    new XElement("favorite",new XAttribute("name","CHAPTER")))).Save(Path.Combine(root,"使用設定.xml"));
            if(args.Length==5)
            {
                var folder=Directory.CreateDirectory(Path.Combine(root,"second","000000008-Test")).FullName;
                var gam=Path.Combine(folder,"BALDUR.GAM");
                File.Copy(args[3],gam);
                File.Copy(Path.ChangeExtension(args[3],"SAV"),Path.ChangeExtension(gam,"SAV"));
                new XElement("settings",new XAttribute("game","BG2EE"),new XElement("profile",new XAttribute("id","BG2EE"),
                    new XAttribute("folder",Path.Combine(root,"second")),new XAttribute("slot",gam),new XAttribute("language","zh_CN"),
                    new XAttribute("install",args[4]))).Save(Path.Combine(root,"bg2.xml"));
            }
            File.Copy(args[0],Path.Combine(root,"Editor.exe"));
            string harness = Path.Combine(root,"WorldBuildChecks.exe");
            File.Copy(Assembly.GetExecutingAssembly().Location,harness);
            if(language==null) return RunChild(root,harness,"--isolated");
            var folderPath=Path.GetDirectoryName(file);
            var baseline=Directory.GetFiles(folderPath).ToDictionary(Path.GetFileName,File.ReadAllBytes);
            Need(baseline.Count==5 && baseline.ContainsKey("BALDUR.SAV"),"Need complete slot 27 fixture");
            if(RunChild(root,harness,"--language")!=0) return 1;
            var backup=Path.GetDirectoryName(Directory.GetFiles(Path.Combine(root,"備份"),"BALDUR.GAM",
                SearchOption.AllDirectories).Single());
            Need(Directory.GetFiles(backup).Length==baseline.Count && Directory.GetFiles(folderPath).Length==baseline.Count,
                "Slot or backup changed file count");
            foreach(var pair in baseline)
            {
                var saved=Path.Combine(backup,pair.Key);
                var target=Path.Combine(folderPath,pair.Key);
                Need(File.ReadAllBytes(saved).SequenceEqual(pair.Value),"Incomplete backup "+pair.Key);
                if(pair.Key!="BALDUR.GAM") Need(File.ReadAllBytes(target).SequenceEqual(pair.Value),"Changed "+pair.Key);
                File.Copy(saved,target,true);
            }
            if(RunChild(root,harness,"--restored")!=0) return 1;
            Need(Directory.GetFiles(folderPath).Length==baseline.Count && baseline.All(pair=>
                File.ReadAllBytes(Path.Combine(folderPath,pair.Key)).SequenceEqual(pair.Value)),"Restore mismatch");
            Console.WriteLine("PASS "+language+" five files byte-identical after backup restore and restart");
            return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e); return 1; }
        finally { Directory.Delete(root,true); }
    }

    static int RunChild(string root,string harness,string action)
    {
        using (var child = Process.Start(new ProcessStartInfo(harness,action) { UseShellExecute = false,
            WorkingDirectory = root, WindowStyle = ProcessWindowStyle.Hidden, CreateNoWindow = true,
            RedirectStandardError = true, RedirectStandardOutput = true }))
        {
            if (!child.WaitForExit(90000))
            {
                child.Kill();
                child.WaitForExit();
                throw new TimeoutException("Sandbox editor smoke test timed out");
            }
            Console.Write(child.StandardOutput.ReadToEnd());
            Console.Error.Write(child.StandardError.ReadToEnd());
            return child.ExitCode;
        }
    }
}
