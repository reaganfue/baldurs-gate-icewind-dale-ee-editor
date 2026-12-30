using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ThreeRealms
{
    // Both actions read an independent source. Never rebind the editor's active save.
    internal sealed class ReadOnlySlotDialog : Form
    {
        readonly GameProfile game;
        readonly string install, extra, exclude;
        readonly ListBox list = new ListBox { Name = "SourceSlots", Dock = DockStyle.Fill, IntegralHeight = false,
            FormattingEnabled = true, HorizontalScrollbar = true, AccessibleName = "來源存檔" };
        readonly Label status = ReferenceUi.Caption("正在尋找本機及 Steam 雲端副本…");
        readonly TextBox location = new TextBox { ReadOnly = true, Dock = DockStyle.Fill, AccessibleName = "來源路徑" };
        readonly Button use = ReferenceUi.Button("選用這個存檔","UseSourceSlot",true);
        internal string SelectedPath { get; private set; }

        readonly UiLanguage ui;
        internal ReadOnlySlotDialog(GameProfile profile, Preferences prefs, string excludedPath, string purpose, Font font)
        {
            game = profile;
            ui=prefs==null ? new UiLanguage() : prefs.Ui;
            install = prefs == null ? "" : Preferences.Get(prefs.Installs,game.Id);
            extra = prefs == null ? "" : Preferences.Get(prefs.Folders,game.Id);
            exclude = excludedPath;
            Name = "ReadOnlySlotDialog";
            Text = ui.Text(purpose) + "　｜　" + (ui.English ? ui.Game(game) : game.Title);
            Font = font;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(750,440);
            MinimumSize = new Size(570,300);
            Padding = new Padding(12);
            var body = ReferenceUi.Table();
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            body.RowStyles.Add(new RowStyle(SizeType.Absolute,34));
            body.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            body.RowStyles.Add(new RowStyle(SizeType.Absolute,39));
            body.RowStyles.Add(new RowStyle(SizeType.Absolute,40));
            body.Controls.Add(status,0,0);
            body.Controls.Add(list,0,1);
            body.Controls.Add(location,0,2);
            var buttons = ReferenceUi.Table(3);
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,160));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,100));
            var browse = ReferenceUi.Button("另選 BALDUR.GAM 或 .cloud…","BrowseSourceFile");
            var cancel = ReferenceUi.Button("取消","CancelSourceSlot");
            buttons.Controls.Add(browse,0,0);
            buttons.Controls.Add(use,1,0);
            buttons.Controls.Add(cancel,2,0);
            body.Controls.Add(buttons,0,3);
            Controls.Add(body);
            ui.BindCaptions(this);
            CancelButton = cancel;
            AcceptButton = use;
            cancel.DialogResult = DialogResult.Cancel;
            use.Enabled = false;
            list.Format += delegate(object sender,ListControlConvertEventArgs e) {
                var slot = (Slot)e.ListItem;
                e.Value = slot.SavedAt.ToString("yyyy-MM-dd HH:mm") + "　" + slot.PartySize + (ui.English ? " in party  " : " 人　") + UiLanguage.SlotLabel(slot,ui.English);
            };
            list.SelectedIndexChanged += delegate {
                var slot = list.SelectedItem as Slot;
                location.Text = slot == null ? "" : slot.GamPath;
                use.Enabled = slot != null;
            };
            list.DoubleClick += delegate { if (use.Enabled) use.PerformClick(); };
            use.Click += delegate { Choose(((Slot)list.SelectedItem).GamPath); };
            browse.Click += delegate {
                using (var picker = new OpenFileDialog { Title = Text, RestoreDirectory = true, Filter = (ui.English ? "Game saves" : "遊戲存檔")+"|BALDUR.GAM;*.cloud" })
                    if (picker.ShowDialog(this) == DialogResult.OK) Choose(picker.FileName);
            };
            Shown += delegate { Discover(); };
        }
        async void Discover()
        {
            try
            {
                var found = await Task.Run(delegate {
                    var roots = game.FindSaveRoots(install);
                    if (!String.IsNullOrEmpty(extra) && !game.IsKnownOtherRoot(extra)) roots.Add(extra);
                    return GameProfile.DiscoverSlots(roots)
                        .Where(s => !String.Equals(s.GamPath,exclude,StringComparison.OrdinalIgnoreCase)).ToArray();
                });
                if (IsDisposed || Disposing) return;
                list.Items.AddRange(found);
                status.Text = found.Length == 0 ? ui.English ? "No other saves found. Browse for a file below." : "找不到其他進度，可按下方按鈕另選檔案。" :
                    ui.English ? found.Length+" sources. The selected save is read only. Your draft stays open." :
                    "共 " + found.Length + " 個來源。只讀取選定的存檔，保留目前編輯中的進度。";
            }
            catch (Exception e)
            {
                if (!IsDisposed) status.Text = (ui.English ? "Search failed. Browse for a save. " : "自動尋找失敗，仍可另選檔案。") + ui.Message(e.Message);
            }
        }
        void Choose(string path)
        {
            if (String.Equals(exclude,path,StringComparison.OrdinalIgnoreCase) || game.IsKnownOtherRoot(path))
            {
                MessageBox.Show(this,ui.English ? "Select another "+ui.Game(game)+" save." : "請另選「" + game.Title + "」的存檔。",Text);
                return;
            }
            // A moved GAM does not necessarily reveal its game. Inheritance has its own source confirmation.
            if (exclude != null && !GameProfile.All.Any(p => p != game && p.IsKnownOtherRoot(path)) &&
                MessageBox.Show(this,ui.English ? "Games share this format. Does this save belong to "+ui.Game(game)+"?\r\n\r\n"+path :
                    "多款遊戲共用存檔格式，請核對此檔案屬於「" + game.Title + "」。\r\n\r\n" + path,
                    ui.Text("確認對照來源"),MessageBoxButtons.OKCancel,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2) != DialogResult.OK)
                return;
            SelectedPath = path;
            DialogResult = DialogResult.OK;
        }
    }
}
