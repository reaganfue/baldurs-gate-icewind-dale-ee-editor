using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace ThreeRealms
{
    // Both templates are read-only. Conflicting, unknown, and modified fields belong to the isolated copies.
    internal static class ProgressChecks
    {
        static void Need(bool ok,string message) { if (!ok) throw new InvalidDataException(message); }
        static T Find<T>(Control host,string name) where T:Control
        {
            var control=host.Controls.Find(name,true).OfType<T>().SingleOrDefault();
            Need(control!=null,"Missing "+name);
            return control;
        }
        static Button Button(Control host,string name) { return Find<Button>(host,name); }
        static DataGridView List(Control host) { return Find<DataGridView>(host,"ReviewList"); }
        static DataGridView Detail(Control host) { return Find<DataGridView>(host,"ReviewFields"); }
        static void Filter(Control host,string group,string query="")
        {
            var category=Find<ComboBox>(host,"ReviewGroup");
            category.SelectedItem=group;
            Find<TextBox>(host,"ReviewSearch").Text=query;
            Need((string)category.SelectedItem==group,"Missing filter "+group);
        }
        static DataGridViewRow Select(DataGridView grid,string key)
        {
            var row=grid.Rows.Cast<DataGridViewRow>().Single(r=>(string)r.Cells[1].Value==key);
            grid.CurrentCell=row.Cells[0];
            return row;
        }
        static void Open(Control parent,string button,string window,Action<Form> check)
        {
            bool seen=false;
            Exception failure=null;
            using(var timer=new Timer{Interval=65})
            {
                timer.Tick+=delegate {
                    timer.Stop();
                    var modal=Application.OpenForms.Cast<Form>().LastOrDefault(f=>f.Modal && f.Visible);
                    try
                    {
                        Need(modal!=null && modal.Name==window,"Missing "+window);
                        seen=true;
                        check(modal);
                    }
                    catch(Exception ex) {failure=ex;}
                    finally {if(modal!=null && modal.Visible) modal.Close();}
                };
                timer.Start();
                Button(parent,button).PerformClick();
            }
            if(failure!=null) throw failure;
            Need(seen,"Disabled "+button);
        }
        static string Save(string root,string label,byte[] data)
        {
            string path=Path.Combine(Directory.CreateDirectory(Path.Combine(root,label)).FullName,"BALDUR.GAM");
            File.WriteAllBytes(path,data);
            return path;
        }
        static void Picture(Form dialog,string[] args,string file)
        {
            if(args.Length<3) return;
            Application.DoEvents();
            var body=dialog.Controls[0];
            using(var image=new Bitmap(body.Width,body.Height))
            {
                body.DrawToBitmap(image,new Rectangle(Point.Empty,body.Size));
                image.Save(Path.Combine(args[2],file+".png"));
            }
        }
        static void Run(string[] args,string root)
        {
            const string saved="BD_BRIDGEFORT_SAVED", surrender="BD_BRIDGEFORT_SURRENDERED";
            const string death="SPRITE_IS_DEADDRIZZT";
            var data=SaveData.Parse(Slot.ReadGam(args[0]));
            data.Globals.Set(saved,1);
            data.Globals.Set(surrender,1);
            data.Globals.Set("DRIZZTGNOLLS",5);
            data.Globals.Set("BD_CORWIN_ROMANCEACTIVE",2);
            data.Globals.Set("BD_GLINT_ROMANCEACTIVE",0);
            data.Globals.Set("WORKINGFORBODHI",1);
            data.Globals.Set("WORKINGFORARAN",1);
            data.Globals.Set("MOD_TEST",7);
            var path=Save(root,"000000001-橋頭堡",data.Bytes);
            var first=new SaveSession(path);
            var v=first.Game.Globals;
            using(var host=new Form {ShowInTaskbar=false,StartPosition=FormStartPosition.Manual,
                Location=new Point(-5000,-5000),Font=new Font("Microsoft JhengHei UI",10),ClientSize=new Size(896,440)})
            {
                var world=new WorldStateView(new Preferences()){Dock=DockStyle.Fill};
                host.Controls.Add(world);
                host.Show();
                var tabs=Find<TabControl>(host,"WorldPages");
                Need(!Button(host,"CheckProgress").Enabled,"No slot should disable progress review");
                world.SetContext(GameProfile.All[0],first,null);
                int events=0;
                world.Changed+=delegate {events++;};
                Open(host,"CheckProgress","ProgressDialog",review=>{
                    Need(List(review).ReadOnly && Detail(review).ReadOnly && !Detail(review).Columns[4].Visible,
                        "Editable audit or unexpected other slot");
                    Filter(review,"分支重疊");
                    Need(List(review).RowCount==1 && (string)List(review)[4,0].Value=="原有重疊",
                        "Missed prior overlap or mixed campaigns");
                    Need(Detail(review).RowCount==2 && (string)Select(Detail(review),saved).Cells[2].Value=="1",
                        "Missing underlying victory conditions");
                    Filter(review,"全部分支");
                    Need(List(review).RowCount==4,"Missing first-game branch groups");
                    Filter(review,"全部分支","斯瑞克斯");
                    Need(List(review).RowCount==2,"A wager and an answer need separate checks");
                    Filter(review,"未對照","崔斯特瑞姆");
                    Need(List(review).RowCount==1 && (string)Detail(review)[1,0].Value=="DRIZZTGNOLLS" &&
                        (string)Detail(review)[3,0].Value=="5","Missing unlisted counter");
                    Filter(review,"待儲存");
                    Need(List(review).RowCount==0 && Detail(review).RowCount==0 &&
                        !Button(review,"ReviewOpen").Enabled,"Ghost selection after empty filter");
                });
                Need(events==0 && !v.HasChanges && first.Game.Bytes.SequenceEqual(data.Bytes),"Review changed the slot");
                var thrix=new[]{"BD_THRIX_RIDDLE_WON","BD_THRIX_RIDDLE_LOST","BD_THRIX_SACRIFICE_COMPANION",
                    "BD_THRIX_SACRIFICE_SELF","BD_THRIX_WON"};
                foreach(var key in thrix) v.Set(key,1);
                world.SetContext(GameProfile.All[0],first,null);
                Open(host,"CheckProgress","ProgressDialog",review=>{
                    Filter(review,"分支重疊","斯瑞克斯");
                    Need(List(review).RowCount==2 && Detail(review).RowCount==2,"Missing wager or answer conflict");
                    Picture(review,args,"ThrixOverlap");
                    Filter(review,"分支重疊",thrix[4]);
                    Need(List(review).RowCount==0,"Companion response was mistaken for a correct answer");
                    Filter(review,"分支重疊",thrix[2]);
                    Need(List(review).RowCount==1 && (string)Select(Detail(review),thrix[3]).Cells[3].Value=="1",
                        "Player and companion wagers must share a check");
                });
                Need(thrix.All(key=>v.Find(key).Value==1) && events==0,"Overlap checks silently changed the answers");
                foreach(var key in thrix) v.Revert(key);
                v.Remove(surrender);
                v.Set("BD_GLINT_ROMANCEACTIVE",2);
                v.Set(death,0);
                v.Set("MOD_TEST",-9);
                var other=SaveData.Parse(data.Bytes);
                other.Globals.Set(death,1);
                other.Globals.Set("BD_GLINT_ROMANCEACTIVE",1);
                var source=Save(root,"000000002-唯讀對照",other.Bytes);
                world.SetComparison(source);
                var before=first.Game.Bytes;
                tabs.SelectedIndex=3;
                Open(host,"NpcProgress","ProgressDialog",review=>{
                    Picture(review,args,"Progress");
                    Filter(review,"待儲存");
                    Need(List(review).RowCount==4,"Draft coverage");
                    Filter(review,"待儲存","崔斯特");
                    Need(List(review).RowCount==1 && Detail(review).Columns[4].Visible &&
                        (string)Detail(review)[2,0].Value=="未記錄" && (string)Detail(review)[3,0].Value=="0" &&
                        (string)Detail(review)[4,0].Value=="1","Missing, zero and comparison collapsed");
                    Filter(review,"已解除");
                    Need(List(review).RowCount==1 &&
                        (string)Select(Detail(review),surrender).Cells[3].Value=="待刪除","Deletion did not resolve the check");
                    Filter(review,"分支重疊","BD_GLINT_ROMANCEACTIVE");
                    Need(List(review).RowCount==1 && (string)List(review)[4,0].Value=="新增重疊" &&
                        Detail(review).RowCount==7,"Wrong new branch or lookup by a member code");
                    Need((string)Detail(review).CurrentRow.Cells[1].Value=="BD_GLINT_ROMANCEACTIVE",
                        "Typing a branch key targeted a different character");
                    var glint=Select(Detail(review),"BD_GLINT_ROMANCEACTIVE");
                    Need((string)glint.Cells[2].Value=="0" && (string)glint.Cells[3].Value=="2" &&
                        (string)glint.Cells[4].Value=="1","Comparison contaminated local decision");
                    Picture(review,args,"ProgressBranch");
                    Open(review,"ReviewRelated","RelatedDialog",dialog=>dialog.Close());
                    Need(events==0 && (string)Detail(review).CurrentRow.Cells[1].Value=="BD_GLINT_ROMANCEACTIVE" &&
                        first.Game.Bytes.SequenceEqual(before),"Cancelling the related editor lost the selection or changed the draft");
                    Open(review,"ReviewRelated","RelatedDialog",dialog=>{
                        Select(Find<DataGridView>(dialog,"RelatedList"),"BD_GLINT_ROMANCEACTIVE");
                        var choice=Find<ComboBox>(dialog,"RelatedChoice");
                        choice.SelectedItem=choice.Items.OfType<StoryChoice>().Single(c=>c.Value==0);
                        Button(dialog,"PreviewRelated").PerformClick();
                        Button(dialog,"ApplyRelated").PerformClick();
                        Need(dialog.DialogResult==DialogResult.OK,"Review could not reach related editor");
                    });
                    Need(List(review).RowCount==0 && Detail(review).RowCount==0 && events==1 &&
                        v.Find("BD_GLINT_ROMANCEACTIVE").Value==0,"Stale overlap after related edit");
                    Filter(review,"待儲存","MOD_TEST");
                    Button(review,"ReviewOpen").PerformClick();
                });
                Need(tabs.SelectedIndex==0 && Find<TextBox>(host,"GlobalName").Text=="MOD_TEST","Incorrect raw jump");
                Button(host,"RevertBatch").PerformClick();
                Need(events==2 && first.Game.Bytes.SequenceEqual(before),"Review edit could not be undone");
                tabs.SelectedIndex=2;
                Open(host,"StoryProgress","ProgressDialog",review=>{
                    Filter(review,"分支重疊");
                    Need(List(review).RowCount==1,"Lost overlap after undo");
                    Filter(review,"待儲存",death);
                    Button(review,"ReviewOpen").PerformClick();
                });
                Need(tabs.SelectedIndex==3 && Find<TextBox>(host,"NpcKey").Text==death,"Incorrect death record jump");
                Need(first.Game.Bytes.SequenceEqual(before) && File.ReadAllBytes(path).SequenceEqual(data.Bytes) &&
                    File.ReadAllBytes(source).SequenceEqual(other.Bytes),"Changed a file during inspection");
                var replacement=new SaveSession(source);
                Open(host,"NpcProgress","ProgressDialog",review=>{
                    Filter(review,"分支重疊","BD_GLINT_ROMANCEACTIVE");
                    Open(review,"ReviewRelated","RelatedDialog",dialog=>{
                        world.SetContext(GameProfile.All[0],replacement,null);
                        dialog.Close();
                    });
                    Need(review.DialogResult==DialogResult.Cancel,"Old review remained active after the slot changed");
                });
                Need(events==2 && first.Game.Bytes.SequenceEqual(before) && !replacement.Game.Globals.HasChanges &&
                    File.ReadAllBytes(source).SequenceEqual(other.Bytes),"A change leaked across slots");
                var two=SaveData.Parse(Slot.ReadGam(args[1]));
                two.Globals.Set("MAZZYWONFIGHT",1);
                two.Globals.Set("GORFWONFIGHT",1);
                two.Globals.Set("WORKINGFORBODHI",1);
                two.Globals.Set("WORKINGFORARAN",1);
                two.Globals.Set("AMBIGUOUS_A",1);
                two.Globals.Set("AMBIGUOUS_B",0);
                two.Globals.Set("MISSING_NAME",0);
                var raw=two.Bytes;
                var index=SaveData.Parse(raw).Globals;
                raw[index.Find("WORKINGFORARAN").Offset+0x20]=6;
                raw[index.Find("MISSING_NAME").Offset]=0;
                System.Text.Encoding.ASCII.GetBytes("ambiguous_a").CopyTo(raw,index.Find("AMBIGUOUS_B").Offset);
                var second=new SaveSession(Save(root,"000000003-二代",raw));
                world.SetContext(GameProfile.All[1],second,null);
                tabs.SelectedIndex=0;
                Open(host,"CheckProgress","ProgressDialog",review=>{
                    Filter(review,"全部分支");
                    Need(List(review).RowCount==4 && !Detail(review).Columns[4].Visible,"Leaked first game or old source");
                    Filter(review,"無法判讀");
                    Select(List(review),"（缺少代碼）");
                    Need(!Button(review,"ReviewOpen").Enabled,"Cannot jump to an unnamed field");
                    Filter(review,"無法判讀","AMBIGUOUS");
                    Need(List(review).RowCount==1 && !Button(review,"ReviewRelated").Enabled,
                        "Invalid duplicate should have one read-only result");
                    Filter(review,"無法判讀","WORKINGFORARAN");
                    Need(List(review).RowCount>0,"Missing invalid flag");
                    Filter(review,"分支重疊");
                    Need(List(review).RowCount==1,"Counted a malformed value as a faction overlap");
                    Select(Detail(review),"GORFWONFIGHT");
                    Button(review,"ReviewOpen").PerformClick();
                });
                Need(tabs.SelectedIndex==2 && Find<TextBox>(host,"StoryKey").Text=="GORFWONFIGHT" &&
                    second.Game.Bytes.SequenceEqual(raw),"Story jump or read-only guarantee failed");
                CheckIncompleteBranches(world,host,tabs,root,args[1]);
                var current=SaveData.Parse(raw);
                current.Globals.Set("NEERAROMANCEACTIVE",2);
                current.Globals.Set("DORNROMANCEACTIVE",2);
                var romance=new SaveSession(Save(root,"000000004-同伴",current.Bytes));
                romance.Game.Globals.Set("AERIEROMANCEACTIVE",2);
                romance.Game.Globals.Set("AMOD_X_FLAG",1);
                romance.Game.Globals.Set("MOD_X",2);
                world.SetContext(GameProfile.All[1],romance,null);
                tabs.SelectedIndex=0;
                Open(host,"CheckProgress","ProgressDialog",review=>{
                    Filter(review,"分支重疊","aerieromanceactive");
                    Need(List(review).RowCount==1 && (string)List(review)[4,0].Value=="仍有重疊" &&
                        Detail(review).RowCount==8,"Existing romance overlap changed membership");
                    Filter(review,"本次摘要","aerieromanceactive");
                    Need(Detail(review).RowCount==8,"Expected the group before the draft field");
                    Open(review,"ReviewRelated","RelatedDialog",dialog=>{
                        Select(Find<DataGridView>(dialog,"RelatedList"),"AERIEROMANCEACTIVE");
                        var choice=Find<ComboBox>(dialog,"RelatedChoice");
                        choice.SelectedItem=choice.Items.OfType<StoryChoice>().Single(c=>c.Value==0);
                        Button(dialog,"PreviewRelated").PerformClick();
                        Button(dialog,"ApplyRelated").PerformClick();
                        Need(dialog.DialogResult==DialogResult.OK,"Related change failed");
                    });
                    Need(Detail(review).RowCount==8 && (string)Detail(review).CurrentRow.Cells[1].Value=="AERIEROMANCEACTIVE" &&
                        (string)Detail(review).CurrentRow.Cells[3].Value=="0","Lost the overlapping group after adjustment");
                });
                world.SetContext(GameProfile.All[2],romance,null);
                Open(host,"CheckProgress","ProgressDialog",review=>{
                    Filter(review,"全部分支");
                    Need(List(review).RowCount==0 && !Button(review,"ReviewRelated").Enabled,"Leaked BG rules to IWD");
                    Filter(review,"待儲存");
                    Need(List(review).RowCount==3,"Lost raw changes without guided rows");
                    Filter(review,"待儲存","mod_x");
                    Need(List(review).RowCount==2 && (string)Detail(review)[1,0].Value=="MOD_X",
                        "Partial code selected before the exact draft code");
                });
                Console.WriteLine("PASS progress checks, missing/zero, unknown, same-game comparison, branch edits, navigation and undo");
            }
        }
        static void CheckIncompleteBranches(WorldStateView world,Form host,TabControl tabs,string root,string template)
        {
            var data=SaveData.Parse(Slot.ReadGam(template));
            data.Globals.Set("AERIEROMANCEACTIVE",2);
            data.Globals.Set("DORNROMANCEACTIVE",2);
            data.Globals.Set("VICONIAROMANCEACTIVE",2);
            var bytes=data.Bytes;
            var saved=SaveData.Parse(bytes).Globals;
            bytes[saved.Find("VICONIAROMANCEACTIVE").Offset+0x20]=6;
            var session=new SaveSession(Save(root,"000000005-部分資料",bytes));
            var draft=session.Game.Globals;
            draft.Set("DORNROMANCEACTIVE",0);
            world.SetContext(GameProfile.All[1],session,null);
            tabs.SelectedIndex=0;
            Open(host,"CheckProgress","ProgressDialog",review=>{
                Filter(review,"已解除");
                Need(List(review).RowCount==0,"One readable and one unreadable flag can still overlap");
                Filter(review,"全部分支","VICONIAROMANCEACTIVE");
                Need((string)List(review)[4,0].Value=="無法判定","Uncertain overlap reported as resolved");
            });
            draft.Set("AERIEROMANCEACTIVE",0);
            world.SetContext(GameProfile.All[1],session,null);
            Open(host,"CheckProgress","ProgressDialog",review=>{
                Filter(review,"已解除","VICONIAROMANCEACTIVE");
                Need(List(review).RowCount==1,"One unreadable flag alone cannot sustain an overlap");
                Filter(review,"無法判讀","VICONIAROMANCEACTIVE");
                Need(List(review).RowCount==1,"Setting other flags must preserve the unreadable warning");
            });
            Need(File.ReadAllBytes(session.Target).SequenceEqual(bytes),"Inspecting a partial group wrote to disk");
        }
        [STAThread]
        static int Main(string[] args)
        {
            string temp=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"Progress-"+Guid.NewGuid().ToString("N"))).FullName;
            try {Application.EnableVisualStyles(); Run(args,temp); return 0;}
            catch(Exception ex) {Console.Error.WriteLine(ex);return 1;}
            finally {Directory.Delete(temp,true);}
        }
    }
}
