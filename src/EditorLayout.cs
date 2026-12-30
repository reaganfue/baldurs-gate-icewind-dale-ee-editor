using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal sealed partial class EditorForm
    {
        private static TextBox PathBox(string name, string title)
        {
            return new TextBox { Name=name, AccessibleName=title, ReadOnly=true, TabStop=false, Dock=DockStyle.Fill };
        }

        private static Button ActionButton(string title, string name, Action action)
        {
            var button=ReferenceUi.Button(title,name);
            button.Click+=delegate { action(); };
            return button;
        }

        private void MakeLayout()
        {
            var body=ReferenceUi.Table();
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            body.RowStyles.Add(new RowStyle(SizeType.Absolute,68));
            body.RowStyles.Add(new RowStyle(SizeType.Absolute,80));
            body.RowStyles.Add(new RowStyle(SizeType.Absolute,51));
            body.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            body.RowStyles.Add(new RowStyle(SizeType.Absolute,42));
            body.Controls.Add(BuildHeader(),0,0);
            body.Controls.Add(BuildPaths(),0,1);
            body.Controls.Add(BuildSaveBar(),0,2);

            tabs.Margin=new Padding(17,0,17,0);
            tabs.Padding=new Point(18,7);
            tabs.AccessibleName="編輯器分頁";
            AddPage("角色與隊伍",BuildCharacter());
            AddPage("角色背包",inventory);
            AddPage("物品圖鑑",items);
            var design=AddPage("物品設計",items.DesignPage);
            AddPage("屬性加成",bonuses);
            var records=AddPage("世界狀態與遊戲變數",world);
            var guide=AddPage("遊戲攻略",world.CreateGuide(()=>tabs.SelectedTab=records));
            tabs.SelectedTab=guide;
            items.DesignPageRequested+=delegate { tabs.SelectedTab=design; };
            body.Controls.Add(tabs,0,3);
            var footer=ReferenceUi.Table(2);
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            footer.Padding=new Padding(17,0,17,0);
            note.AccessibleName="操作狀態";
            footer.Controls.Add(note,0,0);
            backupButton.AutoSize=true;
            footer.Controls.Add(backupButton,1,0);
            body.Controls.Add(footer,0,4);
            Controls.Add(body);
        }

        private TabPage AddPage(string title, Control content)
        {
            var page=new TabPage(title) { BackColor=Color.White, UseVisualStyleBackColor=false };
            content.Dock=DockStyle.Fill;
            page.Controls.Add(content);
            tabs.TabPages.Add(page);
            return page;
        }

        private Control BuildHeader()
        {
            var header=new Panel { Dock=DockStyle.Fill, Margin=Padding.Empty, BackColor=ReferenceUi.Plum };
            gameTitle.AutoSize=true;
            gameTitle.Name="GameTitle";
            gameTitle.Font=new Font(Font.FontFamily,21f,FontStyle.Bold);
            gameTitle.ForeColor=Color.White;
            gameTitle.Location=new Point(17,12);
            var subtitle=new Label { AutoSize=true, ForeColor=ReferenceUi.Gold, Location=new Point(170,28), Text="加強版 · 存檔與物品編輯器" };
            gameTitle.SizeChanged+=delegate { subtitle.Left=Math.Max(gameTitle.Right+10,header.Padding.Left+170); };
            header.Controls.Add(gameTitle);
            header.Controls.Add(subtitle);
            var switcher=ReferenceUi.Table(2);
            switcher.RowCount=2;
            switcher.Width=340;
            switcher.Dock=DockStyle.Right;
            switcher.Padding=new Padding(0,3,17,0);
            switcher.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,92));
            switcher.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            switcher.RowStyles.Add(new RowStyle(SizeType.Absolute,32));
            switcher.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            var label=ReferenceUi.Caption("切換遊戲");
            label.ForeColor=ReferenceUi.Gold;
            switcher.Controls.Add(label,0,0);
            games.AccessibleName="切換遊戲";
            switcher.Controls.Add(games,1,0);
            var uiLabel=ReferenceUi.Caption("介面語言");
            uiLabel.ForeColor=ReferenceUi.Gold;
            switcher.Controls.Add(uiLabel,0,1);
            switcher.Controls.Add(prefs.Ui.Picker(),1,1);
            header.Controls.Add(switcher);
            return header;
        }

        private Control BuildPaths()
        {
            var paths=ReferenceUi.Table(5);
            paths.Padding=new Padding(17,6,17,0);
            paths.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,94));
            paths.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            paths.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,108));
            paths.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,174));
            paths.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,101));
            paths.RowStyles.Add(new RowStyle(SizeType.Percent,50));
            paths.RowStyles.Add(new RowStyle(SizeType.Percent,50));
            paths.Controls.Add(ReferenceUi.Caption("遊戲資料夾"),0,0);
            paths.Controls.Add(installPath,1,0);
            paths.Controls.Add(ActionButton("選擇遊戲…","BrowseInstall",()=>Browse(true)),2,0);
            languages.AccessibleName="圖鑑語言";
            languages.FormattingEnabled=true;
            languages.DropDownWidth=250;
            languages.Format+=delegate(object sender,ListControlConvertEventArgs e) {
                string code=e.ListItem as string;
                switch(code) {
                    case "zh_TW": case "zh_Hant": e.Value=prefs.Ui.English ? "Traditional Chinese" : "繁體中文"; break;
                    case "zh_CN": case "zh_Hans": e.Value=prefs.Ui.English ? "Simplified Chinese" : "簡體中文"; break;
                    case "en_US": e.Value="English"; break;
                    default:
                        try
                    {
                        if(code==null) break;
                        var culture=CultureInfo.GetCultureInfo(code.Replace('_','-'));
                        e.Value=prefs.Ui.English ? culture.EnglishName : culture.NativeName;
                    }
                        catch(CultureNotFoundException) { e.Value=code; }
                        break;
                }
            };
            paths.Controls.Add(languages,3,0);
            paths.Controls.Add(ActionButton("載入圖鑑","LoadCatalog",delegate {
                if(game==null)return;
                if(install.Length==0) { Browse(true); return; }
                LoadCatalog("",true);
            }),4,0);
            paths.Controls.Add(ReferenceUi.Caption("存檔資料夾"),0,1);
            paths.Controls.Add(sourcePath,1,1);
            paths.Controls.Add(ActionButton("自動尋找","AutoFind",AutoFind),2,1);
            paths.Controls.Add(ActionButton("選擇資料夾…","BrowseSave",()=>Browse(false)),3,1);
            var open=ActionButton("開啟 GAM…","OpenGam",OpenSpecific);
            prefs.Ui.Observe(open,delegate {
                tips.SetToolTip(open,prefs.Ui.Text("直接開啟存檔槽的 BALDUR.GAM 或本機 Steam 雲端副本。"));
                tips.SetToolTip(languages,prefs.Ui.Text("圖鑑語言"));
            });
            paths.Controls.Add(open,4,1);
            return paths;
        }

        private Control BuildSaveBar()
        {
            var bar=ReferenceUi.Table(5);
            bar.Padding=new Padding(17,4,17,8);
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,94));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,118));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,91));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,122));
            bar.Controls.Add(ReferenceUi.Caption("存檔槽"),0,0);
            slots.AccessibleName="存檔槽";
            bar.Controls.Add(slots,1,0);
            state.TextAlign=ContentAlignment.MiddleCenter;
            bar.Controls.Add(state,2,0);
            bar.Controls.Add(refresh,3,0);
            bar.Controls.Add(write,4,0);
            return bar;
        }

        private Control BuildCharacter()
        {
            var body=ReferenceUi.Table(2);
            body.Padding=new Padding(17,14,17,14);
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,49));
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,51));
            body.RowStyles.Add(new RowStyle(SizeType.Absolute,44));
            body.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            var pick=ReferenceUi.Table(2);
            pick.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,91));
            pick.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            pick.Controls.Add(ReferenceUi.Caption("隊伍成員"),0,0);
            actors.AccessibleName="隊伍成員";
            pick.Controls.Add(actors,1,0);
            body.Controls.Add(pick,0,0);
            actorTitle.Padding=new Padding(17,0,0,0);
            actorTitle.Font=new Font(Font.FontFamily,14f,FontStyle.Bold);
            body.Controls.Add(actorTitle,1,0);

            characterTabs.Padding=new Point(13,5);
            AddCharacterPage("基本數值",BuildCharacterNumbers());
            AddCharacterPage("身分與職業",BuildCharacterIdentity());
            AddCharacterPage("武器專擅",BuildProficiencies());
            AddCharacterPage("職業技能",BuildRogueSkills());
            body.Controls.Add(characterTabs,0,1);
            body.SetColumnSpan(characterTabs,2);
            return body;
        }

        private Control BuildCharacterNumbers()
        {
            var body=CharacterColumns();
            var stats=StatTable("基本屬性");
            AddNumber(stats,1,"力量","Strength",0,25);
            AddNumber(stats,2,"超凡力量","ExStrength",0,100);
            AddNumber(stats,3,"敏捷","Dexterity",0,25);
            AddNumber(stats,4,"體質","Constitution",0,25);
            AddNumber(stats,5,"智力","Intelligence",0,25);
            AddNumber(stats,6,"智慧","Wisdom",0,25);
            AddNumber(stats,7,"魅力","Charisma",0,25);
            body.Controls.Add(stats,0,0);
            var growth=StatTable("生命、經驗與隊伍");
            AddNumber(growth,1,"目前生命值","CurrentHP",short.MinValue,short.MaxValue);
            AddNumber(growth,2,"最大生命值","MaxHP",0,short.MaxValue);
            AddNumber(growth,3,"角色經驗","Experience",0,uint.MaxValue);
            var levelCaption = ReferenceUi.Caption("存檔職業等級");
            growth.Controls.Add(levelCaption,0,4);
            growth.Controls.Add(levelInfo,1,4);
            const string levelHelp = "目前存檔的職業等級。轉職或多職角色可能有數個等級，向上升級由遊戲處理。";
            CharacterHelp(levelCaption, levelHelp);
            CharacterHelp(levelInfo, levelHelp);
            AddNumber(growth,5,"隊伍金幣","Gold",0,uint.MaxValue);
            AddNumber(growth,6,"名譽（隊伍）","Reputation",0,20);
            numbers["Reputation"].DecimalPlaces = 1;
            body.Controls.Add(growth,1,0);
            return CharacterScroll(body, 370);
        }

        private static TableLayoutPanel StatTable(string title)
        {
            var table=ReferenceUi.Table(2);
            table.RowCount=9;
            table.Padding=new Padding(13,7,13,7);
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,152));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute,41));
            for(int row=1;row<=7;row++)table.RowStyles.Add(new RowStyle(SizeType.Absolute,39));
            table.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            var heading=ReferenceUi.Caption(title);
            heading.Font=new Font("Microsoft JhengHei UI",12f,FontStyle.Bold);
            table.Controls.Add(heading,0,0);
            table.SetColumnSpan(heading,2);
            return table;
        }

        private void AddNumber(TableLayoutPanel table,int row,string title,string key,decimal minimum,decimal maximum)
        {
            var field=Number(key,minimum,maximum);
            field.AccessibleName=title;
            ReferenceUi.StyleNumber(field);
            var label=ReferenceUi.Caption(title);
            table.Controls.Add(label,0,row);
            table.Controls.Add(field,1,row);
            string help = NumberHelp(key);
            CharacterHelp(label, help);
            CharacterHelp(field, help);
        }

        private void DisplaySaveLocation(string file)
        {
            awaitingSave=false;
            var dir=Directory.GetParent(file);
            if(dir!=null && dir.Parent!=null && GameProfile.Collections.Contains(dir.Parent.Name,StringComparer.OrdinalIgnoreCase))
                dir=dir.Parent;
            sourcePath.Text=dir==null ? file : dir.FullName;
            sourcePath.AccessibleDescription=file;
            tips.SetToolTip(sourcePath,file);
        }

        private void OpenSpecific()
        {
            if(game==null)return;
            using(var dialog=new OpenFileDialog {
                Title=prefs.Ui.Text("開啟存檔"), Filter=(prefs.Ui.English ? "Game saves (BALDUR.GAM, *.cloud)" : "遊戲存檔 (BALDUR.GAM、*.cloud)")+"|BALDUR.GAM;*.cloud",
                InitialDirectory=Directory.Exists(sourcePath.Text) ? sourcePath.Text : "" })
            {
                if(dialog.ShowDialog(this)!=DialogResult.OK)return;
                string file=dialog.FileName;
                if(game.IsKnownOtherRoot(file)) { MessageBox.Show(this,prefs.Ui.Text("請先切換至這個存檔所屬的遊戲。"),prefs.Ui.Text("開啟存檔")); return; }
                var selected=GameProfile.DiscoverSlots(new[]{file}).FirstOrDefault();
                if(selected==null) { MessageBox.Show(this,prefs.Ui.Text("無法辨識這個檔案中的加強版存檔。"),prefs.Ui.Text("開啟存檔")); return; }
                if(!ConfirmSaveSource(file) || !CanLeave())return;
                DisplaySaveLocation(file);
                prefs.Folders[game.Id]=Directory.Exists(sourcePath.Text) && GameProfile.DiscoverSlots(new[]{sourcePath.Text}).Any(s=>Paths.Equals(s.GamPath,file)) ? sourcePath.Text : file;
                prefs.Selected[game.Id]=file;
                ResetProfile();
            }
        }
    }
}
