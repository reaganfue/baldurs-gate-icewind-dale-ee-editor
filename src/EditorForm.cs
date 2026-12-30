using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal sealed partial class EditorForm : Form
    {
        private readonly Preferences prefs = new Preferences();
        private readonly ComboBox games = Picker("Game"), slots = Picker("Slot"), actors = Picker("Actor");
        private readonly TextBox installPath = PathBox("Install", "遊戲資料夾"), sourcePath = PathBox("Source", "存檔資料夾");
        private readonly Label state = ValueLabel("State"), note = ValueLabel("Status");
        private readonly Button write = ReferenceUi.Button("儲存存檔", "Save", true), refresh = ReferenceUi.Button("重新載入", "Reload");
        private readonly LinkLabel backupButton = new LinkLabel { Name="Backups", Text="開啟備份", LinkColor=ReferenceUi.Muted,
            Dock=DockStyle.Fill, TextAlign=ContentAlignment.MiddleRight, Visible=false };
        private readonly ComboBox languages = Picker("Language");
        private readonly Label actorTitle = ValueLabel("ActorTitle");
        private readonly Label gameTitle = new Label();
        private readonly Dictionary<string, string> customText = new Dictionary<string, string>();
        private readonly TabControl tabs = new TabControl { Dock = DockStyle.Fill, Name = "Pages" };
        private readonly InventoryView inventory = new InventoryView();
        private readonly ItemsView items = new ItemsView();
        private readonly BonusView bonuses = new BonusView();
        private readonly WorldStateView world;
        private readonly Label levelInfo = ValueLabel("ClassLevels");
        private readonly Dictionary<string, NumericUpDown> numbers = new Dictionary<string, NumericUpDown>();
        private readonly Timer monitor = new Timer { Interval = 3000 };
        private readonly ToolTip tips = new ToolTip();
        private readonly string backupRoot = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"備份");
        private GameProfile game;
        private string install = "", openPath = "", slotSignature = "", loadedCatalogPath = "";
        private List<string> roots = new List<string>();
        private SaveSession session;
        private ResourceCatalog catalog;
        private int scanTicket, catalogTicket, ticks;
        private bool binding, actorChanges, conflict, scanning, loadingCatalog, closing;
        private bool dirty { get { return actorChanges || (session != null && session.Game.Globals.HasChanges); } }
        private static readonly StringComparer Paths = StringComparer.OrdinalIgnoreCase;

        internal EditorForm()
        {
            Text = "柏德之門與冰風之谷：加強版　存檔與物品編輯器";
            Name = "EditorForm";
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Microsoft JhengHei UI",10f);
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96,96);
            ClientSize = new Size(1140,760);
            MinimumSize = new Size(950,680);
            BackColor = ReferenceUi.Paper;
            ForeColor = ReferenceUi.Ink;
            KeyPreview = true;
            world = new WorldStateView(prefs);
            world.SlotChanged+=delegate(SaveSession changed) {
                if(session!=changed) return;
                conflict=true;
                EnableState();
                SetNote("偵測到存檔變動。已保留編輯內容，請先重新載入。",
                    "Save changed. Your draft was preserved. Reload before saving.");
            };
            world.Changed += delegate {
                EnableState();
                if (!conflict) SetNote(session != null && session.Game.Globals.HasChanges
                    ? "已更新變數草稿。按上方「儲存存檔」後，回遊戲重新讀取。"
                    : "變數已回復原值。" + (actorChanges ? "其他分頁仍有修改。" : ""));
            };
            MakeLayout();
            bonuses.BindLanguage(prefs.Ui);
            inventory.BindLanguage(prefs.Ui);
            items.BindLanguage(prefs.Ui);
            inventory.BindActorSelector(actors); bonuses.BindActorSelector(actors);
            games.FormattingEnabled=true;
            games.Format+=delegate(object sender,ListControlConvertEventArgs e) {
                var g=e.ListItem as GameProfile;
                if(g!=null) e.Value=prefs.Ui.English ? prefs.Ui.Game(g)+" EE" : g.Title;
            };
            slots.FormattingEnabled = true;
            slots.Format += delegate(object sender, ListControlConvertEventArgs e) {
                var slot=e.ListItem as Slot;
                if(slot!=null) e.Value=UiLanguage.SlotLabel(slot,prefs.Ui.English)+"  ｜  "+slot.PartySize+(prefs.Ui.English ? " in party" : " 人隊伍")+"  ｜  "+slot.SavedAt.ToString("yyyy-MM-dd HH:mm:ss");
            };
            prefs.Ui.BindCaptions(this);
            prefs.Ui.Observe(this,RenderLanguage);
            inventory.Changed += delegate { if (!binding && session != null) { MarkDirty(); bonuses.SetContext(CurrentActor); items.SetRecipient(actors.Text,CurrentActor); } };
            items.SavedDesignsChanged += inventory.SetCustomDesigns;
            inventory.CustomDesignRequested += items.OpenSavedDesign;
            bonuses.Changed += delegate { if (!binding && session != null) { MarkDirty(); inventory.SetContext(session.Game,CurrentActor,catalog); } };
            items.ItemResourcesChanged += delegate {
                if (game==null || closing) return;
                LoadCatalog();
            };
            items.StatusMessage += SetNote;
            items.CustomDialogRequested += delegate(string path) {
                if(game==null || closing)return;
                LoadCatalog(path ?? "",true);
            };
            languages.SelectionChangeCommitted += delegate {
                if(game==null || languages.SelectedItem==null) return;
                LoadCatalog("",true,(string)languages.SelectedItem);
            };
            items.AddRequested += delegate(ItemInfo item,int count) {
                Actor target=CurrentActor;
                if(target==null || catalog==null || !ReferenceEquals(item,catalog.Find(item.Code))) throw new IOException("目前遊戲或隊員已變更，請重新選取物品。");
                target.Creature=new Inventory(target.Creature).Add(item,count);
                inventory.SetContext(session.Game,target,catalog);items.SetRecipient(actors.Text,target);MarkDirty();
                SetNote("已加入「"+actors.Text+"」的背包："+item.Name+" × "+count+"。按儲存後寫入。",
                    "Added "+item.Name+" × "+count+" to "+actors.Text+". Click Save to write changes.");
            };
            games.SelectedIndexChanged += delegate { if (!binding) SelectGame(); };
            slots.SelectedIndexChanged += delegate { if (!binding) SelectSlot(); };
            actors.SelectedIndexChanged += delegate { if (!binding) ShowActor(); };
            refresh.Click += delegate { Reload(); };
            write.Click += delegate { SaveChanges(); };
            backupButton.Click += delegate {
                if (Directory.Exists(backupRoot)) Process.Start("explorer.exe", "\"" + backupRoot + "\"");
                else SetNote("第一次儲存修改時會在修改器旁建立備份。");
            };
            monitor.Tick += delegate { Scan(++ticks % 8 == 0, false); };
            KeyDown += delegate(object sender,KeyEventArgs e) {
                if (e.Control && e.KeyCode == Keys.S) { e.SuppressKeyPress = true; SaveChanges(); }
                if (e.KeyCode == Keys.F5) { e.SuppressKeyPress = true; Reload(); }
            };
            FormClosing += delegate(object sender,FormClosingEventArgs e) {
                if (!CanLeave() || !items.ConfirmLeaveDesign()) { e.Cancel = true; return; }
                closing = true; monitor.Stop();
                try { prefs.Save(); } catch (Exception ex) { MessageBox.Show(this,prefs.Ui.Message(ex.Message),prefs.Ui.Text("無法儲存路徑設定")); }
            };
            FormClosed += delegate { monitor.Dispose(); tips.Dispose(); };
            Shown += delegate { Start(); };
        }
        private static ComboBox Picker(string name)
        { return new ComboBox { Name=name, DropDownStyle=ComboBoxStyle.DropDownList,Dock=DockStyle.Fill, IntegralHeight=false,DropDownHeight=300 }; }
        private static Label ValueLabel(string name)
        { return new Label { Name=name, Dock=DockStyle.Fill, TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true }; }
        private static NumericUpDown CreateNumber(string name, decimal min, decimal max)
        {
            return new NumericUpDown { Name=name, Minimum=min, Maximum=max, ThousandsSeparator=true, Dock=DockStyle.Fill };
        }
        private NumericUpDown Number(string key, decimal min, decimal max)
        {
            var field=CreateNumber(key,min,max);
            numbers.Add(key,field);
            field.ValueChanged += delegate { if (!binding && session!=null) UpdateNumber(key,field); };
            TrackPendingNumber(field);
            return field;
        }
        private void TrackPendingNumber(NumericUpDown field)
        {
            var editor=field.Controls.OfType<TextBox>().FirstOrDefault();
            if(editor!=null) editor.TextChanged += delegate { if(!binding && session!=null && editor.Focused) MarkDirty(); };
        }
        private void Start()
        {
            GameProfile preferred=GameProfile.All.FirstOrDefault(g=>g.Id==prefs.LastGame) ?? GameProfile.All[0];
            if (!File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"使用設定.xml")))
            {
                foreach (GameProfile candidate in GameProfile.All)
                {
                    string location=candidate.FindInstalls().FirstOrDefault() ?? "";
                    if (GameProfile.DiscoverSlots(candidate.FindSaveRoots(location)).Count>0) { preferred=candidate; break; }
                }
            }
            binding=true;
            foreach(var profile in GameProfile.All) games.Items.Add(profile);
            games.SelectedItem=preferred;
            binding=false; SelectGame(); monitor.Start();
        }
        private void SelectGame()
        {
            GameProfile next=games.SelectedItem as GameProfile;
            if(next==null || next==game) return;
            if(!CanLeave() || !items.ConfirmLeaveDesign()) { binding=true; games.SelectedItem=game; binding=false; return; }
            game=next; prefs.LastGame=game.Id; ResetProfile();
        }
        private void ResetProfile()
        {
            gameTitle.Text=prefs.Ui.Game(game);
            languages.Items.Clear();installPath.Clear();sourcePath.Clear();
            scanTicket++;catalogTicket++;scanning=false;loadingCatalog=false;ticks=0;catalog=null;install="";loadedCatalogPath="";
            roots.Clear(); slotSignature=""; ClearSession();
            binding=true;slots.Items.Clear();binding=false;
            items.SetContext(game.Id,"",null);SetNote("正在尋找這款遊戲的存檔…");
            Scan(true,true);
        }
        private sealed class ScanResult
        {
            internal string Install;
            internal List<string> Roots;
            internal List<Slot> Slots;
            internal bool ChangedOnDisk;
        }
        private async void Scan(bool detect,bool force)
        {
            if(closing || game==null || (scanning && !force) || ModalEditorOpen()) return;
            int ticket=++scanTicket;
            scanning=true;
            var profile=game;
            var observed=session;
            string selectedInstall=Preferences.Get(prefs.Installs,profile.Id);
            string extra=Preferences.Get(prefs.Folders,profile.Id);
            var oldRoots=new List<string>(roots);string oldInstall=install;
            try
            {
                var result=await Task.Run(delegate {
                    var s=new ScanResult {Install=oldInstall,Roots=oldRoots};
                    if(detect)
                    {
                        s.Install=!String.IsNullOrEmpty(selectedInstall) && profile.IsValidInstall(selectedInstall) ? Path.GetFullPath(selectedInstall) :
                            (profile.FindInstalls().FirstOrDefault() ?? "");
                        s.Roots=profile.FindSaveRoots(s.Install);
                        if(!String.IsNullOrEmpty(extra) && !profile.IsKnownOtherRoot(extra)) s.Roots.Insert(0,extra);
                        s.Roots=s.Roots.Distinct(Paths).ToList();
                    }
                    s.Slots=GameProfile.DiscoverSlots(s.Roots);
                    if(detect && observed!=null) s.ChangedOnDisk=observed.ContentChanged();
                    return s;
                });
                if(ticket!=scanTicket || closing || ModalEditorOpen()) return;
                if(install.Length>0 && !Paths.Equals(install,result.Install))
                {
                    if(items.HasUnsavedDesign)
                    {
                        roots=result.Roots;
                        if(catalog!=null || loadingCatalog) {
                            ++catalogTicket; loadingCatalog=false; catalog=null; languages.Items.Clear();
                            items.SetContext(game.Id,install,null); ShowActor();
                        }
                        ShowSlots(result.Slots,force,ReferenceEquals(observed,session) && result.ChangedOnDisk);
                        SetNote("遊戲安裝位置已變更。已保留物品草稿，儲存設計後可選擇新的遊戲資料夾。");
                        return;
                    }
                    customText.Remove(game.Id);
                }
                install=result.Install; roots=result.Roots;
                installPath.Text=install;
                tips.SetToolTip(installPath, install.Length==0 ? prefs.Ui.Text("尚未找到遊戲安裝。已找到的存檔仍可編輯角色數值。") : install);
                if(!Paths.Equals(install,loadedCatalogPath) || (detect && !loadingCatalog && catalog==null && install.Length>0)) LoadCatalog();
                ShowSlots(result.Slots,force,ReferenceEquals(observed,session) && result.ChangedOnDisk);
            }
            catch(Exception e) { if(ticket==scanTicket && !closing) SetNote("尋找存檔時遇到問題：" + e.Message,"Save search failed. "+UiLanguage.EnglishMessage(e.Message)); }
            finally { if(ticket==scanTicket) scanning=false; }
        }
        private bool ModalEditorOpen()
        {
            return Application.OpenForms.Cast<Form>().Any(f=>f!=this && f.Modal && f.Visible);
        }
        private async void LoadCatalog(string requestedText=null,bool changeText=false,string requestedLanguage=null)
        {
            int ticket=++catalogTicket;string path=install;loadedCatalogPath=path;
            string language=requestedLanguage ?? Preferences.Get(prefs.Languages,game.Id);
            string externalText=changeText ? requestedText : Preferences.Get(customText,game.Id);
            if(catalog==null || !Paths.Equals(catalog.Root,path)) {
                catalog=null;languages.Items.Clear();items.SetContext(game.Id,path,null);ShowActor();
            } else languages.SelectedItem=catalog.Language;
            loadingCatalog=path.Length>0;
            if(!loadingCatalog) return;
            try
            {
                var loaded=await Task.Run(()=>new ResourceCatalog(path,ResourceCatalog.Languages(path).Contains(language,StringComparer.OrdinalIgnoreCase) ? language : null,externalText));
                if(ticket!=catalogTicket || closing) return;
                catalog=loaded;
                if(String.IsNullOrEmpty(externalText))customText.Remove(game.Id);else customText[game.Id]=externalText;
                if(requestedLanguage!=null)prefs.Languages[game.Id]=loaded.Language;
                languages.Items.Clear();
                languages.Items.AddRange(ResourceCatalog.Languages(path));
                languages.SelectedItem=loaded.Language;
                items.SetContext(game.Id,path,catalog);BindActors(actors.SelectedIndex);
            }
            catch(Exception e) {
                if(ticket!=catalogTicket || closing)return;
                if(!changeText && catalog==null && !String.IsNullOrEmpty(externalText)) {
                    customText.Remove(game.Id); LoadCatalog("",true);
                }
                SetNote("物品資料讀取失敗：" + e.Message,"Could not load items. "+UiLanguage.EnglishMessage(e.Message));
            }
            finally { if(ticket==catalogTicket)loadingCatalog=false; }
        }
        private void ShowSlots(List<Slot> found,bool force,bool changedOnDisk)
        {
            string signature=String.Join("\n",found.Select(s=>s.GamPath+"|"+s.Length+"|"+s.Modified.Ticks+"|"+s.SavedAt.Ticks+"|"+s.PartySize));
            string wanted=String.IsNullOrEmpty(openPath) ? Preferences.Get(prefs.Selected,game.Id) : openPath;
            if(force || signature!=slotSignature || slots.Items.Count!=found.Count)
            {
                slotSignature=signature;
                var old=slots.SelectedItem as Slot;
                if(dirty && old!=null && found.All(s=>!Paths.Equals(s.GamPath,openPath))) found.Insert(0,old);
                binding=true;slots.BeginUpdate();
                try
                {
                    slots.Items.Clear();foreach(Slot slot in found) slots.Items.Add(slot);
                    slots.SelectedItem=found.FirstOrDefault(s=>Paths.Equals(s.GamPath,wanted)) ?? found.FirstOrDefault();
                }
                finally {slots.EndUpdate();binding=false;}
            }
            var selected=slots.SelectedItem as Slot;
            if(selected==null)
            {
                string location=roots.FirstOrDefault(Directory.Exists);
                if(!force && session==null && openPath.Length==0 && (awaitingSave ? location==null : Paths.Equals(sourcePath.Text,location)))return;
                ClearSession(); awaitingSave=location==null;
                if(awaitingSave) DisplayEmptySource();
                else sourcePath.Text=location;
                sourcePath.AccessibleDescription=sourcePath.Text; tips.SetToolTip(sourcePath,sourcePath.Text);
                SetNote("持續追蹤本機存檔。也可以按「選擇資料夾…」指定其他位置。"); return;
            }
            if(!Paths.Equals(selected.GamPath,openPath)) LoadSlot(selected);
            else if(session!=null && (changedOnDisk || session.ExternallyChanged()))
            {
                if(dirty) {conflict=true;EnableState();SetNote("此槽已被外部更新，已保留畫面上的修改。重新載入後才能儲存。");}
                else LoadSlot(selected);
            }
            else if(session==null) LoadSlot(selected);
        }
        private void SelectSlot()
        {
            var next=slots.SelectedItem as Slot;
            if(next==null || Paths.Equals(next.GamPath,openPath)) return;
            if(!CanLeave()) {binding=true;slots.SelectedItem=slots.Items.Cast<Slot>().FirstOrDefault(s=>Paths.Equals(s.GamPath,openPath));binding=false;return;}
            LoadSlot(next);
        }
        private void LoadSlot(Slot slot)
        {
            ClearSession(); openPath=slot.GamPath;DisplaySaveLocation(openPath);
            try
            {
                session=new SaveSession(openPath);prefs.Selected[game.Id]=openPath;
                BindActors(0);
                SetNote("已找到 "+slots.Items.Count+" 個存檔槽，已載入「"+slot.Label+"」。"+(session.Cloud ? "儲存時將另建本機槽位。" : ""),
                    slots.Items.Count+(slots.Items.Count==1 ? " slot. Loaded " : " slots. Loaded ")+UiLanguage.SlotLabel(slot,true)+"."+(session.Cloud ? " Saving creates a local copy." : ""));
            }
            catch(Exception e){ SetNote("無法讀取這個槽位：" + e.Message,"Cannot open this save. "+UiLanguage.EnglishMessage(e.Message)); }
            EnableState();
        }
        private void ClearSession()
        {
            session=null;openPath="";actorChanges=false;conflict=false;
            BindActors(-1); awaitingSave=false; sourcePath.Text="";EnableState();
        }
        private void BindActors(int index)
        {
            binding=true;actors.Items.Clear();
            if(session!=null)
            {
                foreach(var a in session.Game.Actors)
                {
                    string name=a.Name;
                    if(String.IsNullOrWhiteSpace(a.CustomName) && catalog!=null && a.NameRef>=0)
                    {
                        string localized=catalog.GetText(a.NameRef);
                        if(!String.IsNullOrWhiteSpace(localized)) name=localized;
                    }
                    actors.Items.Add(String.IsNullOrWhiteSpace(name) ? "隊員 " + (actors.Items.Count+1) : name);
                }
            }
            if(actors.Items.Count>0) actors.SelectedIndex=Math.Max(0,Math.Min(index,actors.Items.Count-1));
            binding=false;ShowActor();
        }
        private Actor CurrentActor {get {return session!=null && actors.SelectedIndex>=0 ? session.Game.Actors[actors.SelectedIndex] : null;}}
        private void ShowActor()
        {
            binding=true;
            try
            {
                Actor a=CurrentActor;
                foreach(var entry in numbers)
                {
                    decimal v=0;
                    bool partyField = entry.Key == "Gold" || entry.Key == "Reputation";
                    if(partyField && session!=null) v=entry.Key == "Gold" ? session.Game.Gold : session.Game.ReputationTenths / 10m;
                    else if(!partyField && a!=null) v=Convert.ToDecimal(typeof(Actor).GetProperty(entry.Key).GetValue(a,null));
                    var n=entry.Value;
                    // Show modded or exceptional original values without coercing them on load.
                    decimal standard=entry.Key=="Experience" || entry.Key=="Gold" ? (decimal)uint.MaxValue :
                        entry.Key=="CurrentHP" || entry.Key=="MaxHP" ? short.MaxValue : entry.Key=="ExStrength" ? 100 : entry.Key=="Reputation" ? 20 : 25;
                    if(entry.Key=="MaxHP") n.Minimum=Math.Min(1,v);
                    n.Maximum=Math.Max(standard,v);n.Value=v;n.Enabled=partyField ? session!=null : a!=null;
                }
                BindCharacterDetails(a);
                inventory.SetContext(session==null ? null : session.Game,a,catalog);
                bonuses.SetContext(a);
                world.SetContext(game, session, catalog);
                actorTitle.Text=a==null ? "" : actors.Text;
                items.SetRecipient(actorTitle.Text,a);
                RenderCharacter();
            }
            finally {binding=false;}
        }
        private void UpdateNumber(string key,NumericUpDown n)
        {
            try
            {
                if(key=="Gold") session.Game.Gold=(uint)n.Value;
                else if(key=="Reputation") session.Game.ReputationTenths=(uint)(Decimal.Round(n.Value,1)*10m);
                else
                {
                    var prop=typeof(Actor).GetProperty(key);Actor a=CurrentActor;
                    if(a==null) return;
                    prop.SetValue(a,Convert.ChangeType(n.Value,prop.PropertyType),null);
                }
                MarkDirty();
                if(key!="Gold" && key!="Reputation") bonuses.SetContext(CurrentActor);
            }
            catch(Exception ex){SetNote(ex.GetBaseException().Message);ShowActor();}
        }
        private void MarkDirty() { actorChanges=true;EnableState(); }
        private void EnableState()
        {
            write.Enabled=dirty && !conflict && session!=null;
            write.AccessibleName=write.Text=prefs.Ui.Text(session!=null && session.Cloud ? "另存本機新槽…" : "儲存存檔");
            state.Text=prefs.Ui.Text(conflict ? "外部存檔已更新" : dirty ? "尚未儲存" : session!=null ? "無待儲存修改" : "自動追蹤中");
            state.ForeColor=conflict ? Color.Firebrick : dirty ? ReferenceUi.Plum : ReferenceUi.Muted;
            backupButton.Visible=Directory.Exists(backupRoot);
        }
        private bool CanLeave()
        {
            return !dirty || MessageBox.Show(this,prefs.Ui.Text("目前的存檔有尚未儲存的修改。要放棄這些修改嗎？"),prefs.Ui.Text("尚未儲存"),
                MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes;
        }
        private bool awaitingSave;
        private void DisplayEmptySource()
        {
            sourcePath.Text=prefs.Ui.Text("等待遊戲建立第一個存檔");
            sourcePath.AccessibleDescription=sourcePath.Text;
            tips.SetToolTip(sourcePath,sourcePath.Text);
        }
        private string noteSource="",noteEnglish;
        private void SetNote(string message) {SetNote(message,null);}
        private void SetNote(string message,string english)
        {
            noteSource=message; noteEnglish=english;
            note.Text=prefs.Ui.English && english!=null ? english : prefs.Ui.Message(message);
            note.AccessibleDescription=note.Text;
            tips.SetToolTip(note,note.Text);
        }
        private void RenderLanguage()
        {
            bool wasBinding=binding;
            binding=true;
            try
            {
                UiLanguage.RefreshLabels(games);
                UiLanguage.RefreshLabels(slots);
                UiLanguage.RefreshLabels(languages);
                RenderCharacter();
                if(game!=null) gameTitle.Text=prefs.Ui.Game(game);
                if(awaitingSave) DisplayEmptySource();
                tips.SetToolTip(installPath,install.Length==0 ? prefs.Ui.Text("尚未找到遊戲安裝。已找到的存檔仍可編輯角色數值。") : install);
                SetNote(noteSource,noteEnglish);
                EnableState();
            }
            finally {binding=wasBinding;}
        }
        private void Reload()
        {
            if(!CanLeave())return;
            var selected=slots.SelectedItem as Slot;
            if(selected!=null)LoadSlot(selected);
            if(install.Length>0)LoadCatalog();
            Scan(true,true);
        }
        private void AutoFind()
        {
            if(game==null || !CanLeave())return;
            prefs.Folders.Remove(game.Id);prefs.Selected.Remove(game.Id);ResetProfile();
        }
        private bool ConfirmSaveSource(string chosen)
        {
            if(roots.Any(r=>Paths.Equals(chosen,r) || chosen.StartsWith(r.TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase))) return true;
            return MessageBox.Show(this,prefs.Ui.English ? "Games share this format. Does this save belong to "+prefs.Ui.Game(game)+"?\n\n"+chosen :
                "存檔格式由多款遊戲共用。確認這個位置屬於「"+game.Title+"」？\n\n"+chosen,prefs.Ui.Text("確認存檔來源"),
                MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes;
        }
        private void Browse(bool forGame)
        {
            if(game==null) return;
            using(var dialog=new FolderBrowserDialog {Description=forGame ? prefs.Ui.Text("選擇含 chitin.key 的遊戲安裝資料夾") : prefs.Ui.Text("選擇這款遊戲的存檔資料夾、單一槽位或 Steam remote"),ShowNewFolderButton=false})
            {
                string start=forGame ? install : roots.FirstOrDefault(Directory.Exists);
                if(!String.IsNullOrEmpty(start))dialog.SelectedPath=start;
                if(dialog.ShowDialog(this)!=DialogResult.OK)return;
                string chosen=dialog.SelectedPath;
                if(forGame && !game.IsValidInstall(chosen)) {MessageBox.Show(this,prefs.Ui.Text("這個資料夾與選定的遊戲版本不符，請核對遊戲及路徑。"),prefs.Ui.Text("遊戲資料夾"));return;}
                if(!forGame && game.IsKnownOtherRoot(chosen)) { MessageBox.Show(this,prefs.Ui.Text("這個路徑屬於其他遊戲，請先切換上方的遊戲。"),prefs.Ui.Text("存檔資料夾"));return;}
                if(forGame && Paths.Equals(install,chosen))return;
                if(!forGame && !ConfirmSaveSource(chosen))return;
                if(!CanLeave() || (forGame && !items.ConfirmLeaveDesign()))return;
                if(forGame){prefs.Installs[game.Id]=chosen;customText.Remove(game.Id);}
                else
                {
                    prefs.Folders[game.Id]=chosen;
                    var selected=GameProfile.DiscoverSlots(new[]{chosen}).FirstOrDefault();
                    if(selected!=null) prefs.Selected[game.Id]=selected.GamPath;
                }
                ResetProfile();
            }
        }
        private void SaveChanges()
        {
            foreach(var field in numbers.Values.Concat(proficiencies.Values).Concat(oldProficiencies.Values).Concat(rogueSkills.Values))
                if(field.ContainsFocus) { var pendingValue=field.Value; }
            if(!write.Enabled || session==null) return;
            string dest="";
            try
            {
                if(session.Cloud)
                {
                    dest=game.DefaultLocalSaveRoot(install,openPath);
                    if(MessageBox.Show(this,prefs.Ui.English ? "Keep the original Steam Cloud slot and save a complete local copy here?\n\n"+dest :
                        "將保留原始 Steam 雲端槽，並在下列資料夾另存完整的新槽位。\n\n"+dest+"\n\n確定另存？",
                        prefs.Ui.Text("另存本機新槽"),MessageBoxButtons.OKCancel,MessageBoxIcon.Information,MessageBoxDefaultButton.Button2)!=DialogResult.OK)return;
                }
                string target;string backup=session.Commit(game,backupRoot,dest,out target);
                actorChanges=false;conflict=false;
                if(backup==null){EnableState();SetNote("數值與原檔相同，沒有需要寫入的變更。");return;}
                prefs.Selected[game.Id]=target;openPath=target;
                if(dest.Length>0 && !roots.Contains(dest,Paths))roots.Insert(0,dest);
                DisplaySaveLocation(target);
                int selectedActor=actors.SelectedIndex;
                try { session=new SaveSession(target); }
                catch(Exception ex)
                {
                    if(!(ex is IOException || ex is UnauthorizedAccessException || ex is InvalidDataException)) throw;
                    session=null;BindActors(-1);EnableState();Scan(true,true);
                    SetNote("已儲存，正在等候重新讀取。原始備份：" + backup + "　" + ex.Message,
                        "Saved. Waiting to reload. Backup: "+backup+"  "+UiLanguage.EnglishMessage(ex.Message));return;
                }
                BindActors(selectedActor);EnableState();Scan(true,true);
                SetNote("已儲存。原始備份：" + backup,"Saved. Backup: "+backup);
            }
            catch(Exception e)
            {
                if(session!=null && session.ContentChanged())conflict=true;
                EnableState();SetNote(e.Message);MessageBox.Show(this,prefs.Ui.Message(e.Message),prefs.Ui.Text("儲存時遇到問題"),MessageBoxButtons.OK,MessageBoxIcon.Warning);
            }
        }
    }
}
