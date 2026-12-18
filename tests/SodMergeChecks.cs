using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace ThreeRealms
{
    // Compile beside an isolated copy of tools in a fresh temporary folder.
    // Arguments: private game copy and, optionally, an existing design (read only).
    internal static class SodMergeChecks
    {
        static void Check(bool ok,string label)
        {
            if(!ok)throw new InvalidDataException(label);
        }

        static void CheckBackupFailure(string temp)
        {
            string sample=Path.Combine(temp,"locked-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(sample);
            string key=Path.Combine(sample,"chitin.key"),backup=sample+".backup";
            File.WriteAllText(key,"original");
            using(File.Open(key,FileMode.Open,FileAccess.ReadWrite,FileShare.None))
            {
                try
                {
                    typeof(ItemWorkshop).GetMethod("BackupGame",BindingFlags.NonPublic|BindingFlags.Static)
                        .Invoke(null,new object[]{sample,backup,0L});
                    throw new Exception("unreadable source accepted");
                }
                catch(TargetInvocationException ex)
                {
                    Check(ex.InnerException is IOException && ex.InnerException.Message.Contains(backup+".partial"),
                        "incomplete backup not clearly identified");
                }
            }
            Check(File.ReadAllText(key)=="original" && !Directory.Exists(backup),"published an incomplete backup");
            Console.WriteLine("PASS: incomplete backup identified; source unchanged");
        }

        static void CheckGuards(string root,ResourceCatalog catalog)
        {
            // The display-only translation must never decide whether the game needs new strings.
            var overlay=new ResourceCatalog(root,catalog.Language,Path.Combine(root,"lang","en_US","dialog.tlk"));
            var native=ItemDesign.FromItem("BGEE",catalog.Find("SW1H01"));
            var translated=ItemDesign.FromItem("BGEE",overlay.Find("SW1H01"));
            Check(native.Name!=translated.Name,"expected a different display language");
            var failures=new System.Collections.Generic.List<string>();
            string lua=Path.Combine(root,"engine.lua");
            byte[] original=File.ReadAllBytes(lua);
            try
            {
                File.WriteAllText(lua,"engine_name = 'SodTestProfile'\r\nengine_mode = 0\r\n");
                try {ItemWorkshop.MergeSod(root,catalog.Language,Path.Combine(root,"missing.exe"));failures.Add("different profile");}
                catch(InvalidDataException) {failures.Add("different profile");}
                catch(IOException) {}
            }
            finally {File.WriteAllBytes(lua,original);}
            if(ItemWorkshop.NeedsSodMerge(overlay,native) || !ItemWorkshop.NeedsSodMerge(overlay,translated))
                failures.Add("display-only TLK changed merge decision");
            translated.UseGameText=true;
            Check(!ItemWorkshop.NeedsSodMerge(overlay,translated),"reuse of game text required a merge");
            foreach(string relative in new[]{"dlc/sod-dlc.disabled","ThreeRealms-SoD.pending","weidu.log",
                "dlc/other-DLC.zip","override/STATES.BAM","override/ui.menu"})
            {
                string path=Path.Combine(root,relative);
                Check(!File.Exists(path),"test requires clean game: "+path);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                const string marker="~OTHER/OTHER.TP2~ #0 #1";
                File.WriteAllText(path,marker);
                try
                {
                    // Source conflicts must be reported even before executable validation.
                    try {ItemWorkshop.MergeSod(root,catalog.Language,Path.Combine(root,"missing.exe"));failures.Add(relative);}
                    catch(InvalidDataException) {failures.Add(relative);}
                    catch(IOException) {}
                    Check(File.ReadAllText(path)==marker,"changed conflicting resource");
                }
                finally { File.Delete(path); }
            }
            Check(failures.Count==0,"preflight: "+String.Join(", ",failures));
            Console.WriteLine("PASS: display language, existing override, other mod, duplicate archive, interrupted install");
        }

        static void Apply(ItemsView view,string choice)
        {
            bool prompted=false;
            using(var timer=new Timer {Interval=100})
            {
                timer.Tick+=delegate {
                    var dialog=Application.OpenForms["SodMergeDialog"];
                    if(dialog==null)return;
                    timer.Stop();
                    prompted=true;
                    ((Button)dialog.Controls.Find(choice,true).Single()).PerformClick();
                };
                timer.Start();
                typeof(ItemsView).GetMethod("InstallDesign",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(view,null);
            }
            Check(prompted==(choice!=null),"unexpected merge prompt");
        }

        [STAThread]
        public static int Main(string[] args)
        {
            try {return Run(args);}
            catch(Exception ex)
            {
                Console.Error.WriteLine("FAIL: "+ex.GetBaseException().Message);
                Console.Error.WriteLine(ex.GetBaseException().StackTrace);
                return 1;
            }
        }

        static int Run(string[] args)
        {
            string temp=AppDomain.CurrentDomain.BaseDirectory;
            string root=Path.GetFullPath(args[0]);
            Check(temp.StartsWith(Path.GetTempPath(),StringComparison.OrdinalIgnoreCase) &&
                root.StartsWith(temp,StringComparison.OrdinalIgnoreCase) && Directory.GetParent(root).FullName==
                temp.TrimEnd(Path.DirectorySeparatorChar),"only use a fresh private copy under the test executable");
            CheckBackupFailure(temp);
            const string language="zh_CN";
            string pack=Path.Combine(root,"dlc","sod-dlc.zip"), log=Path.Combine(root,"weidu.log");
            string table=Path.Combine(root,"lang",language,"dialog.tlk");
            string key=Path.Combine(root,"chitin.key");
            byte[] oldKey=File.ReadAllBytes(key),oldTable=File.ReadAllBytes(table);
            Check(File.Exists(pack) && !File.Exists(log),"expected an unmerged game");
            var before=ResourceCatalog.Open(root,language);
            CheckGuards(root,before);
            var design=args.Length>1 ? ItemWorkshop.Load(args[1],"BGEE") : ItemDesign.FromItem("BGEE",before.Find("GODBOW"));
            if(args.Length==1)design.Name="龍矛測試短弓";
            design.OriginalDigest=null;
            string draft=ItemWorkshop.Save(ItemWorkshop.DesignsRoot("BGEE"),design);
            string target=Path.Combine(root,"override",design.Code+".itm");
            Check(!File.Exists(target) && !design.UseGameText,"expected an uninstalled custom design");
            using(var view=new ItemsView())
            using(view.DesignPage)
            {
                view.SetContext("BGEE",root,before);
                view.OpenSavedDesign(design.Code);
                Apply(view,"CancelMerge");
                Check(!File.Exists(log) && !File.Exists(target) && File.Exists(pack) &&
                    File.ReadAllBytes(key).SequenceEqual(oldKey) && File.ReadAllBytes(table).SequenceEqual(oldTable),"cancel changed game");
                Console.WriteLine("PASS: cancel retains design and original resources");
                Apply(view,"MergeAndApply");
                string backup=Directory.GetDirectories(temp,Path.GetFileName(root)+".pre-SoD-*").Single();
                Check(File.ReadAllBytes(Path.Combine(backup,"chitin.key")).SequenceEqual(oldKey) &&
                    File.ReadAllBytes(Path.Combine(backup,"lang",language,"dialog.tlk")).SequenceEqual(oldTable) &&
                    File.Exists(Path.Combine(backup,"dlc","sod-dlc.zip")) &&
                    !File.Exists(Path.Combine(root,"ThreeRealms-SoD.pending")),"missing original resources or pending merge");
                var after=ResourceCatalog.Open(root,language);
                var saved=ItemWorkshop.Load(draft,"BGEE");
                Check(saved.MatchesInstalled(after.Find(saved.Code)),"custom item text did not survive reload");
                foreach(string code in new[]{design.Template,"SW1H01","BDBOW01"})
                {
                    var source=before.Find(code);
                    var actual=after.Find(code);
                    Check(source!=null && actual!=null && source.CopyData().SequenceEqual(actual.CopyData()) &&
                        source.Name==actual.Name && source.Description==actual.Description,"changed control: "+code);
                }
                Check(!File.Exists(pack) && File.Exists(Path.ChangeExtension(pack,"disabled")),"archive not retained");
                string[] entries=File.ReadAllLines(log).Where(l=>l.StartsWith("~")).ToArray();
                Check(entries.Length==2 && entries[0].ToUpperInvariant().Contains("DLCMERGER.TP2") &&
                    entries[1].ToUpperInvariant().Contains(design.Code),"unexpected component order");
                byte[] installed=File.ReadAllBytes(table), history=File.ReadAllBytes(log);
                view.SetContext("BGEE",root,after);
                Apply(view,null);
                Check(history.SequenceEqual(File.ReadAllBytes(log)) && installed.SequenceEqual(File.ReadAllBytes(table)),
                    "repeat application changed game");
                Console.WriteLine("PASS: merge, custom text, original and DLC controls, no duplicate installation");
            }
            return 0;
        }
    }
}
