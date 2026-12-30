using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ThreeRealms
{
    public sealed partial class ItemsView
    {
        Control designPage;
        readonly ComboBox groups=Choice("自製物品類別"), templates=Choice("同類別的物品範本");
        readonly ListBox saved=new ListBox {Dock=DockStyle.Fill,IntegralHeight=false,HorizontalScrollbar=true,AccessibleName="自製物品清單"};
        readonly NumericUpDown designQuantity=new NumericUpDown {Dock=DockStyle.Fill,Minimum=1,Maximum=1,Value=1,
            AccessibleName="加入存檔的數量",TextAlign=HorizontalAlignment.Right};
        readonly Label guide=ReferenceUi.Caption("");
        readonly ItemDesignEditor editor=new ItemDesignEditor();
        Button createDesign,restoreDesign,deleteDesign,saveDesign,applyDesign,addDesign;
        ToolStripMenuItem exportCommand;
        ItemDesign draft;
        bool changingDesign,dirtyDesign,deploying;
        internal event Action<string,string> StatusMessage;
        internal event Action<string,IEnumerable<ItemDesign>> SavedDesignsChanged;

        void BuildDesignPage()
        {
            var body=ReferenceUi.Table(2);body.BackColor=Color.White;
            body.Padding=new Padding(16,12,16,9);Columns(body,-26,-74);Rows(body,44,-100,44);
            var picker=ReferenceUi.Table(5);Columns(picker,84,147,91,-100,121);
            picker.Controls.Add(ReferenceUi.Caption("類別"),0,0);picker.Controls.Add(groups,1,0);
            picker.Controls.Add(ReferenceUi.Caption("物品範本"),2,0);picker.Controls.Add(templates,3,0);
            templates.MaxDropDownItems=17;
            createDesign=Command("新建物品","DesignNew",delegate{WithErrors(delegate {BeginDesign(templates.SelectedItem as ItemInfo);});},true);
            picker.Controls.Add(createDesign,4,0); body.Controls.Add(picker,0,0);body.SetColumnSpan(picker,2);

            var left=ReferenceUi.Table(1);left.Padding=new Padding(0,0,10,0);Rows(left,31,-100,40,40);
            left.Controls.Add(ReferenceUi.Caption("自製物品"),0,0);left.Controls.Add(saved,0,1);
            restoreDesign=Command("從備份取回單件…","RestoreDesign",delegate{WithErrors(RecoverDesign);});
            deleteDesign=Command("刪除自製物品…","DeleteDesign",delegate{WithErrors(ArchiveDesign);});
            left.Controls.Add(restoreDesign,0,2);left.Controls.Add(deleteDesign,0,3);
            body.Controls.Add(left,0,1);
            editor.Margin=new Padding(3,0,0,0);editor.Dock=DockStyle.Fill;body.Controls.Add(editor,1,1);
            var footer=ReferenceUi.Table(4);footer.Padding=new Padding(0,5,0,0);Columns(footer,-100,132,132,211);Rows(footer,-100);
            guide.AutoEllipsis=true;footer.Controls.Add(guide,0,0);
            saveDesign=Command(ui.Text("儲存物品"),"SaveDesign",delegate{WithErrors(delegate {SaveActive();Report("已儲存「"+draft.Name+"」。","Saved "+draft.Name+".");});});
            applyDesign=Command("套用到遊戲","ApplyDesign",delegate{WithErrors(InstallDesign);});
            addDesign=Command("加入存檔","DesignAdd",delegate{WithErrors(AddDesignToActor);},true);
            var addControls=ReferenceUi.Table(3);Columns(addControls,44,52,-100);Rows(addControls,-100);
            addControls.Controls.Add(ReferenceUi.Caption("數量"),0,0);
            addControls.Controls.Add(designQuantity,1,0);
            addControls.Controls.Add(addDesign,2,0);
            tips.SetToolTip(applyDesign,"套用到上方指定的遊戲與語系。勾選「沿用遊戲名稱與說明」可套用數值，並使用遊戲現有的文字。");
            footer.Controls.Add(saveDesign,1,0);footer.Controls.Add(applyDesign,2,0);footer.Controls.Add(addControls,3,0);
            body.Controls.Add(footer,0,2);body.SetColumnSpan(footer,2);
            designPage=body;
            var extra=new ContextMenuStrip();
            exportCommand=new ToolStripMenuItem("匯出 WeiDU 模組…",null,delegate {WithErrors(ExportDesign);});
            extra.Items.Add(exportCommand);saved.ContextMenuStrip=extra;saveDesign.ContextMenuStrip=extra;
            tips.SetToolTip(saved,"已儲存的設計。選取後可用滑鼠右鍵匯出 WeiDU 模組。");
            tips.SetToolTip(saveDesign,"儲存設計。滑鼠右鍵可匯出為 WeiDU 模組。");
            groups.SelectedIndexChanged+=delegate {if(!changingDesign && !updating) FillTemplates(null);};
            templates.SelectedIndexChanged+=delegate {if(!changingDesign && !updating)UpdateDesignButtons();};
            saved.FormattingEnabled=true;
            saved.Format+=delegate(object sender,ListControlConvertEventArgs e) {
                var error=e.ListItem as DesignReadError;
                if(error!=null) e.Value=error.Display(ui.English);
            };
            saved.SelectedIndexChanged+=delegate {if(!changingDesign && !updating)WithErrors(ChooseSavedDesign);};
            saved.MouseDown+=delegate(object sender,MouseEventArgs e) {
                if(e.Button!=MouseButtons.Right)return;
                int i=saved.IndexFromPoint(e.Location);
                if(i>=0)saved.SelectedIndex=i;
            };
            editor.Changed+=delegate {if(!changingDesign && !updating && draft!=null){dirtyDesign=true;UpdateDesignButtons();}};
            designPage.Disposed+=delegate {extra.Dispose();};
        }
        static string DesignGroup(ItemInfo item)
        {
            return item.IsDesignWeapon ? "武器" : item.Category;
        }
        void Report(string original,string english)
        {
            if(StatusMessage!=null)StatusMessage(original,english);
            string message=ui.English ? english : original;
            guide.Text=message;tips.SetToolTip(guide,message);
        }
        void UpdateDesignContext(bool changed,bool keepPending)
        {
            string oldGroup=changed ? null : groups.SelectedItem as string;
            var oldTemplate=changed ? null : templates.SelectedItem as ItemInfo;
            changingDesign=true;
            try
            {
                if(changed){draft=null;dirtyDesign=false;}
                groups.Items.Clear();
                groups.Items.AddRange(ordered.Select(DesignGroup).Distinct().OrderBy(s=>s=="武器"?0:1).ThenBy(s=>s,StringComparer.CurrentCultureIgnoreCase).ToArray());
                if(groups.Items.Count>0)groups.SelectedIndex=oldGroup!=null && groups.Items.Contains(oldGroup) ? groups.Items.IndexOf(oldGroup) : 0;
                FillTemplates(oldTemplate==null ? null : oldTemplate.Code);
                if(changed || catalog!=null || saved.Items.Count==0)ReloadSaved(draft==null?null:draft.Code);
                // Catalog reload emits a temporary null between the two asynchronous steps.
                // Retain the existing controls and their pending edits during that interval.
                if(keepPending)editor.RefreshSource(catalog);
                else if(changed || catalog!=null || draft==null)editor.SetDesign(draft,catalog);
            }
            finally {changingDesign=false;}
        }
        void FillTemplates(string choose)
        {
            bool prior=changingDesign;
            changingDesign=true;templates.BeginUpdate();
            try
            {
                templates.Items.Clear();string group=groups.SelectedItem as string;if(group==null)return;
                var list=ordered.Where(i=>DesignGroup(i)==group).OrderByDescending(i=>i.HasDisplayName)
                    .ThenBy(i=>i.Name,StringComparer.CurrentCultureIgnoreCase).ThenBy(i=>i.Code,StringComparer.OrdinalIgnoreCase).ToArray();
                templates.Items.AddRange(list);
                var selected=list.FirstOrDefault(i=>String.Equals(i.Code,choose,StringComparison.OrdinalIgnoreCase));
                if(list.Length>0)templates.SelectedItem=selected ?? list[0];
            }
            finally {templates.EndUpdate();changingDesign=prior;UpdateDesignButtons();}
        }
        sealed class DesignReadError
        {
            readonly string fileName,message;
            internal DesignReadError(string path,string message)
            {
                fileName=Path.GetFileName(path);
                this.message=message;
            }
            internal string Display(bool english)
            {
                return fileName+"　"+(english ? UiLanguage.EnglishMessage(message) : message);
            }
        }
        void ReloadSaved(string select)
        {
            bool prior=changingDesign;
            changingDesign=true;saved.BeginUpdate();
            try
            {
                saved.Items.Clear();
                if(String.IsNullOrWhiteSpace(game))return;
                string folder=ItemWorkshop.DesignsRoot(game);if(!Directory.Exists(folder))return;
                foreach(string file in Directory.EnumerateFiles(folder,"Z7*.xml").OrderBy(f=>f,StringComparer.OrdinalIgnoreCase))
                {
                    try
                    {
                        var item=ItemWorkshop.Load(file,game);saved.Items.Add(item);
                        if(String.Equals(item.Code,select,StringComparison.OrdinalIgnoreCase))saved.SelectedItem=item;
                    }
                    catch(Exception ex) {saved.Items.Add(new DesignReadError(file,ex.Message));}
                }
            }
            finally
            {
                saved.EndUpdate();changingDesign=prior;
                if(SavedDesignsChanged!=null)SavedDesignsChanged(game,saved.Items.OfType<ItemDesign>().ToArray());
            }
        }
        internal bool HasUnsavedDesign
        {
            get
            {
                if(draft!=null)
                {
                    try { editor.Commit(); }
                    catch(InvalidDataException) { dirtyDesign=true; }
                }
                return dirtyDesign;
            }
        }
        internal bool ConfirmLeaveDesign()
        {
            if(deploying)return false;
            return !HasUnsavedDesign || MessageBox.Show(FindForm(),ui.Text("目前的物品設計尚未儲存。要放棄這次變更嗎？"),
                ui.Text("未儲存的物品設計"),MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes;
        }
        void ChooseSavedDesign()
        {
            var selected=saved.SelectedItem as ItemDesign;
            if(selected==null)
            {
                var error=saved.SelectedItem as DesignReadError;
                if(error!=null)Report("無法讀取設計："+error.Display(false),"Cannot read design: "+error.Display(true));
                return;
            }
            if(draft!=null && selected.Code==draft.Code)return;
            if(!ConfirmLeaveDesign())
            {
                changingDesign=true;
                try {saved.SelectedItem=draft==null ? null : saved.Items.OfType<ItemDesign>().FirstOrDefault(d=>d.Code==draft.Code);}
                finally {changingDesign=false;}
                return;
            }
            BindDesign(selected.Copy(),false);
        }
        internal void OpenSavedDesign(string code)
        {
            var selected=saved.Items.OfType<ItemDesign>().FirstOrDefault(item=>String.Equals(item.Code,code,StringComparison.OrdinalIgnoreCase));
            if(selected==null)return;
            if(saved.SelectedItem!=selected)saved.SelectedItem=selected;
            if(draft!=null && String.Equals(draft.Code,code,StringComparison.OrdinalIgnoreCase) && DesignPageRequested!=null)
                DesignPageRequested(this,EventArgs.Empty);
        }
        void BindDesign(ItemDesign next,bool unsaved)
        {
            changingDesign=true;
            try {draft=next;dirtyDesign=unsaved;designQuantity.Value=1;editor.SetDesign(draft,catalog);}
            finally {changingDesign=false;}
            UpdateDesignButtons();
        }
        void BeginDesign(ItemInfo item)
        {
            if(item==null || catalog==null || !ConfirmLeaveDesign())return;
            changingDesign=true;
            try { saved.ClearSelected();groups.SelectedItem=DesignGroup(item);FillTemplates(item.Code); }
            finally {changingDesign=false;}
            ItemDesign next;
            do {next=ItemDesign.FromItem(game,item);}
            while(catalog.Find(next.Code)!=null || File.Exists(Path.Combine(ItemWorkshop.DesignsRoot(game),next.Code+".xml")));
            next.ImportTemplateStory(item.Description);
            BindDesign(next,true);
            if(DesignPageRequested!=null)DesignPageRequested(this,EventArgs.Empty);
            Report("已帶入「"+item.Name+"」。功能說明會隨效果更新。","Loaded "+item.Name+". Details update with effects.");
        }
        void CreateFromCatalog() { BeginDesign(SelectedItem()); }
        void UpdateDesignButtons()
        {
            if(createDesign==null)return;
            bool ready=!deploying;
            bool editing=draft!=null && ready;
            bool stored=editing && draft.OriginalDigest!=null;
            groups.Enabled=ready && groups.Items.Count>0;
            templates.Enabled=ready && templates.Items.Count>0;
            createDesign.Enabled=ready && templates.SelectedItem is ItemInfo && catalog!=null;
            restoreDesign.Enabled=ready && !String.IsNullOrEmpty(game);
            deleteDesign.Enabled=stored;
            saveDesign.Enabled=editing;
            applyDesign.Enabled=editing && catalog!=null;
            var installed=stored && catalog!=null ? catalog.Find(draft.Code) : null;
            int maximum=bag.MaximumAdd(installed);
            designQuantity.Maximum=Math.Max(1,maximum);
            designQuantity.Enabled=maximum>1;
            addDesign.Enabled=maximum>0;
            exportCommand.Enabled=editing;
            string hint=dirtyDesign ? ui.Text("物品設計有尚未儲存的修改。") : ui.Text("先儲存到自製清單。套用後，原本持有此物品的存檔也會讀取新定義。");
            if(editing && draft.NeedsBackpackFlag)
                hint=ui.Text("此設計沿用範本的不可移動旗標。按「套用到遊戲」後即可加入背包。");
            else if(editing && draft.UseGameText)
                hint=ui.Text("套用時沿用遊戲名稱與說明。自訂文字保留在設計中。");
            if(maximum>0)hint=ui.Text("加入對象「")+recipient+"」　｜　"+hint;
            guide.Text=hint;tips.SetToolTip(guide,hint);
        }
        void SaveActive()
        {
            if(draft==null)throw new InvalidOperationException(ui.Text("請先選取或新建一件物品。"));
            editor.Commit();
            if(draft.EnableBackpackPickup())
            {
                dirtyDesign=true;
                editor.RefreshSource(catalog);
            }
            if(editor.ApplyDescription(draft))dirtyDesign=true;
            string root=ItemWorkshop.DesignsRoot(game);
            if(dirtyDesign || draft.OriginalDigest==null)ItemWorkshop.Save(root,draft);
            else
            {
                string path=Path.Combine(root,draft.Code+".xml");
                if(!File.Exists(path) || ItemWorkshop.Digest(File.ReadAllBytes(path))!=draft.OriginalDigest)
                    throw new IOException(ui.Text("設計已由其他來源變更，請重新載入再試。"));
            }
            dirtyDesign=false;ReloadSaved(draft.Code);UpdateDesignButtons();
        }
        void ArchiveDesign()
        {
            if(draft==null || draft.OriginalDigest==null)return;
            string name=draft.Name;
            string warning=(ui.English ? "Move " : "將「")+name+ui.Text("」移入設計備份？已套用的遊戲物品仍可使用。")+
                (dirtyDesign ? (ui.English ? "\r\nUnsaved edits will also be discarded." : "\r\n尚未儲存的設計變更將一併放棄。") : "");
            if(MessageBox.Show(FindForm(),warning,ui.Text("刪除自製物品"),MessageBoxButtons.YesNo,MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
            string root=ItemWorkshop.DesignsRoot(game),source=Path.Combine(root,draft.Code+".xml");
            string backup=Path.Combine(root,"已移除",DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N").Substring(0,8));
            using(var guard=File.Open(source,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete))
            {
                if(ItemWorkshop.Digest(File.ReadAllBytes(source))!=draft.OriginalDigest)throw new IOException(ui.Text("設計已由其他來源變更，請重新載入。"));
                Directory.CreateDirectory(backup);File.Move(source,Path.Combine(backup,draft.Code+".xml"));
            }
            ReloadSaved(null);BindDesign(null,false);Report("已將「"+name+"」移入設計備份。","Moved "+name+" to the design backup.");
        }
        sealed class BackupEntry
        {
            public ItemDesign Design; public string Path;
            public override string ToString() {return Design.ToString();}
        }
        IEnumerable<BackupEntry> BackupChoices(string root)
        {
            var files=new List<string>();string removed=Path.Combine(root,"已移除"),history=Path.Combine(root,"歷次備份");
            if(Directory.Exists(removed))
                foreach(string folder in Directory.EnumerateDirectories(removed))
                    if((File.GetAttributes(folder)&FileAttributes.ReparsePoint)==0) files.AddRange(Directory.GetFiles(folder,"Z7*.xml"));
            if(Directory.Exists(history))files.AddRange(Directory.GetFiles(history,"Z7*.bak"));
            var known=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach(string file in files.OrderByDescending(File.GetLastWriteTimeUtc))
            {
                ItemDesign item;
                try {item=ItemWorkshop.ReadBackup(file,game);}
                catch(InvalidDataException) {continue;}
                catch(System.Xml.XmlException) {continue;}
                catch(FormatException) {continue;}
                if(!File.Exists(Path.Combine(root,item.Code+".xml")) && known.Add(item.Code))yield return new BackupEntry {Design=item,Path=file};
            }
        }
        void RecoverDesign()
        {
            string root=ItemWorkshop.DesignsRoot(game);
            ItemDesign restored=null;
            using(var dialog=new Form {Text=ui.Text("從備份取回單件"),Font=Font,BackColor=ReferenceUi.Paper,ClientSize=new Size(580,300),
                StartPosition=FormStartPosition.CenterParent,ShowInTaskbar=false,MinimizeBox=false,MaximizeBox=false})
            {
                var layout=ReferenceUi.Table(1);layout.Padding=new Padding(12);Rows(layout,38,-100,54,38);
                layout.Controls.Add(ReferenceUi.Caption(ui.Text("選擇要取回的設計。清單顯示各件設計最近一次備份的版本。")),0,0);
                var list=new ListBox {Dock=DockStyle.Fill,IntegralHeight=false,HorizontalScrollbar=true,AccessibleName=ui.Text("可取回的物品")};
                var source=ReferenceUi.Caption("");
                list.SelectedIndexChanged+=delegate {var row=list.SelectedItem as BackupEntry;if(row!=null)source.Text=ui.Text("範本 ")+row.Design.Template+Environment.NewLine+Path.GetFileName(row.Path);};
                list.Items.AddRange(BackupChoices(root).ToArray());if(list.Items.Count>0)list.SelectedIndex=0;
                else source.Text=ui.Text("目前沒有遺失的設計。可選擇其他位置的設計備份。");
                layout.Controls.Add(list,0,1);layout.Controls.Add(source,0,2);
                var footer=new FlowLayoutPanel {Dock=DockStyle.Fill,FlowDirection=FlowDirection.RightToLeft,WrapContents=false};
                var cancel=new Button {Text=ui.Text("取消"),DialogResult=DialogResult.Cancel,AutoSize=true};
                var accept=new Button {Text=ui.Text("取回到專案"),DialogResult=DialogResult.OK,Enabled=list.Items.Count>0,AutoSize=true};
                var file=new Button {Text=ui.Text("選擇備份檔…"),AutoSize=true};
                file.Click+=delegate {
                    using(var pick=new OpenFileDialog {Title=ui.Text("選擇本作的設計備份"),Filter=ui.English ? "Designs and backups|*.xml;*.bak" : "設計與備份|*.xml;*.bak",InitialDirectory=root})
                        if(pick.ShowDialog(dialog)==DialogResult.OK)
                            try {restored=ItemWorkshop.ReadBackup(pick.FileName,game);dialog.DialogResult=DialogResult.OK;}
                            catch(Exception ex){MessageBox.Show(dialog,ui.Message(ex.Message),ui.Text("無法讀取設計"));}
                };
                footer.Controls.Add(accept);footer.Controls.Add(cancel);footer.Controls.Add(file);layout.Controls.Add(footer,0,3);
                dialog.Controls.Add(layout);dialog.AcceptButton=accept;dialog.CancelButton=cancel;
                if(dialog.ShowDialog(FindForm())!=DialogResult.OK)return;
                if(restored==null)restored=((BackupEntry)list.SelectedItem).Design;
            }
            if(!ConfirmLeaveDesign())return;
            if(File.Exists(Path.Combine(root,restored.Code+".xml")))throw new IOException(ui.Text("目前已有相同代碼的設計。"));
            restored.OriginalDigest=null;ItemWorkshop.Save(root,restored);
            ReloadSaved(restored.Code);BindDesign(restored,false);Report("已取回「"+restored.Name+"」。","Restored "+restored.Name+".");
        }
        void ExportDesign()
        {
            if(draft==null)return;
            using(var folder=new FolderBrowserDialog {Description=ui.Text("選取模組匯出位置（建立新的子資料夾）")})
                if(folder.ShowDialog(FindForm())==DialogResult.OK)
                {
                    ExportDraft(folder.SelectedPath);Report("已匯出到 "+folder.SelectedPath,"Exported to "+folder.SelectedPath);
                }
        }
        void ExportDraft(string folder)
        {
            editor.Commit();
            var exported=draft.Copy();
            exported.EnableBackpackPickup();
            editor.ApplyDescription(exported);
            ItemWorkshop.Export(folder,exported);
        }
        void InstallDesign()
        {
            if(deploying || draft==null || catalog==null)return;
            SaveActive();string id=draft.Code;
            bool keepGameText=draft.UseGameText;
            string root=install,language=catalog.Language;
            string exe=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"tools","WeiDU","weidu.exe");
            string backup=null;
            bool? updated=null;
            deploying=true;designPage.UseWaitCursor=true;UpdateDesignButtons();
            try
            {
                if(ItemWorkshop.NeedsSodMerge(catalog,draft))
                    updated=ConfirmSodMergeAndApply(root,language,draft.Copy(),exe,out backup);
                else updated=ItemWorkshop.Apply(root,language,draft,exe);
            }
            finally
            {
                deploying=false;designPage.UseWaitCursor=false;UpdateDesignButtons();
                if((updated==true || backup!=null) && ItemResourcesChanged!=null)ItemResourcesChanged(this,EventArgs.Empty);
            }
            if(!updated.HasValue)return;
            string message=updated.Value
                ? "已套用 "+id+"。"+(keepGameText ? "已沿用遊戲名稱與說明。" : "重新載入遊戲後即可使用。")
                : id+" 已是最新版本。";
            string english=updated.Value ? "Applied "+id+". "+(keepGameText ? "Kept game text." : "Reload the game to use it.") :
                id+" is up to date.";
            Report(backup==null ? message : "已整合《龍矛圍城》。"+message+" 整合前備份在 "+backup,
                backup==null ? english : "Siege of Dragonspear merged. "+english+" Backup before merge: "+backup);
        }
        bool? ConfirmSodMergeAndApply(string root,string language,ItemDesign design,string exe,out string backup)
        {
            bool running=false,updated=false;
            string mergeBackup=null;
            Exception error=null;
            using(var dialog=new Form {Name="SodMergeDialog",Text=ui.Text("整合《龍矛圍城》並套用物品"),Font=Font,
                BackColor=ReferenceUi.Paper,ClientSize=new Size(650,248),FormBorderStyle=FormBorderStyle.FixedDialog,
                StartPosition=FormStartPosition.CenterParent,ShowInTaskbar=false,MinimizeBox=false,MaximizeBox=false})
            {
                var layout=ReferenceUi.Table(1);layout.Padding=new Padding(12);Rows(layout,24,32,-100,24,12,36);
                layout.Controls.Add(ReferenceUi.Caption(ui.Text("遊戲資料夾　｜　語系 ")+language),0,0);
                layout.Controls.Add(new TextBox {Text=root,ReadOnly=true,Dock=DockStyle.Fill,AccessibleName=ui.Text("遊戲資料夾")},0,1);
                var explanation=ReferenceUi.Caption(
                    ui.English ? "Close the game. The editor backs up the full installation alongside the game folder, installs DLC Merger and applies the item.\r\nShared resources affect all saves after restarting. No save files are written.\r\n"+ui.Text("請預留約一份遊戲資料夾加上兩倍 DLC 封包大小的額外空間。") :
                "請先關閉遊戲。修改器會在遊戲資料夾旁備份整份安裝，自動安裝 DLC Merger，再套用物品。\r\n"+
                    "整合會影響共用資源，重新開啟遊戲後適用於所有進度。此操作不改寫存檔。\r\n"+
                    "請預留約一份遊戲資料夾加上兩倍 DLC 封包大小的額外空間。");
                layout.Controls.Add(explanation,0,2);
                var status=ReferenceUi.Caption("");
                var progress=new ProgressBar {Dock=DockStyle.Fill,Visible=false,Style=ProgressBarStyle.Marquee};
                layout.Controls.Add(status,0,3);
                layout.Controls.Add(progress,0,4);
                var buttons=ReferenceUi.Table(3);Columns(buttons,-100,132,96);
                var accept=ReferenceUi.Button(ui.Text("整合並套用"),"MergeAndApply",true);
                var cancel=ReferenceUi.Button(ui.Text("取消"),"CancelMerge");
                cancel.DialogResult=DialogResult.Cancel;
                buttons.Controls.Add(accept,1,0);buttons.Controls.Add(cancel,2,0);
                layout.Controls.Add(buttons,0,5);dialog.Controls.Add(layout);
                dialog.CancelButton=cancel;dialog.ActiveControl=cancel;
                dialog.FormClosing+=delegate(object sender,FormClosingEventArgs e) {if(running)e.Cancel=true;};
                accept.Click+=async delegate {
                    if(running)return;
                    running=true;accept.Enabled=false;cancel.Enabled=false;dialog.CancelButton=null;
                    status.Text=ui.Text("正在備份並整合《龍矛圍城》…");progress.Visible=true;
                    try
                    {
                        mergeBackup=await Task.Run(()=>ItemWorkshop.MergeSod(root,language,exe));
                        status.Text=ui.Text("整合完成，正在套用物品…");
                        updated=await Task.Run(()=>ItemWorkshop.Apply(root,language,design,exe));
                    }
                    catch(Exception ex)
                    {
                        error=mergeBackup==null ? ex : new IOException(
                            (ui.English ? "Siege of Dragonspear merged, but item installation failed.\r\nBackup " : "《龍矛圍城》已整合，但物品套用失敗。\r\n整合前備份：")+mergeBackup+"\r\n\r\n"+ui.Message(ex.Message),ex);
                    }
                    finally
                    {
                        running=false;
                        dialog.DialogResult=error==null ? DialogResult.OK : DialogResult.Abort;
                    }
                };
                DialogResult result=dialog.ShowDialog(FindForm());
                backup=mergeBackup;
                if(error!=null)ExceptionDispatchInfo.Capture(error).Throw();
                return result==DialogResult.OK ? (bool?)updated : null;
            }
        }
        void AddDesignToActor()
        {
            if(draft==null || catalog==null || bag==null || AddRequested==null)return;
            editor.Commit();var item=catalog.Find(draft.Code);
            if(item==null || !Inventory.CanAdd(item))throw new IOException(ui.Text("請先套用可加入背包的自製物品。"));
            if(!draft.MatchesInstalled(item))
                throw new IOException(ui.Text("這項設計與遊戲內版本不同。請先套用最新設計，再加入存檔。"));
            int maximum=bag.MaximumAdd(item), count=(int)designQuantity.Value;
            if(count>maximum)throw new IOException(ui.Text("目前隊員的背包空間不足。"));
            AddRequested(item,count);
            UpdateBag();
            Report("已將「"+item.Name+"」× "+count+" 加入「"+recipient+"」。請按「儲存存檔」寫入目前槽位。",
                "Added "+item.Name+" × "+count+" to "+recipient+". Click Save to write to this slot.");
        }
    }
}
