using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal sealed partial class EditorForm
    {
        private readonly TabControl characterTabs = new TabControl {
            Name = "CharacterTabs", AccessibleName = "角色資料分頁", Dock = DockStyle.Fill
        };
        private readonly Dictionary<CharacterIdentityField, ComboBox> identityFields = new Dictionary<CharacterIdentityField, ComboBox>();
        private readonly Dictionary<CharacterIdentityField, Label> identityLabels = new Dictionary<CharacterIdentityField, Label>();
        private readonly Dictionary<CharacterIdentityField, string> identityHelp = new Dictionary<CharacterIdentityField, string>();
        private readonly Dictionary<int, NumericUpDown> proficiencies = new Dictionary<int, NumericUpDown>();
        private readonly Dictionary<int, Label> proficiencyLabels = new Dictionary<int, Label>();
        private readonly Dictionary<int, NumericUpDown> oldProficiencies = new Dictionary<int, NumericUpDown>();
        private readonly Dictionary<int, NumericUpDown> rogueSkills = new Dictionary<int, NumericUpDown>();
        private readonly List<TableLayoutPanel> proficiencyTables = new List<TableLayoutPanel>();
        private readonly List<Label> oldProficiencyHeaders = new List<Label>();
        private readonly Label proficiencyNote = CharacterNote("ProficiencyNote");

        private enum CharacterSkillField { Proficiency, OldProficiency, RogueSkill }

        private static Label CharacterNote(string name)
        {
            return new Label { Name = name, Dock = DockStyle.Fill, ForeColor = ReferenceUi.Muted,
                TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
        }

        private void AddCharacterPage(string title, Control content)
        {
            var page = new TabPage(title) { BackColor = Color.White, UseVisualStyleBackColor = false };
            content.Dock = DockStyle.Fill;
            page.Controls.Add(content);
            characterTabs.TabPages.Add(page);
        }

        private static Panel CharacterScroll(Control content, int height)
        {
            var scroll = new Panel { AutoScroll = true, AutoScrollMinSize = new Size(0, height), BackColor = Color.White };
            content.Dock = DockStyle.Top;
            content.Height = height;
            scroll.Controls.Add(content);
            return scroll;
        }

        private static TableLayoutPanel CharacterColumns()
        {
            var table = ReferenceUi.Table(2);
            table.Padding = new Padding(8, 9, 8, 5);
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            return table;
        }

        private Control BuildCharacterIdentity()
        {
            var columns = CharacterColumns();
            columns.RowStyles.Add(new RowStyle(SizeType.Absolute, 186));
            columns.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            var identity = StatTable("角色身分");
            var classInfo = StatTable("職業資料");
            AddIdentity(identity, 1, CharacterIdentityField.Gender, "性別",
                "影響使用性別條件的對話、腳本與部分規則。");
            AddIdentity(identity, 2, CharacterIdentityField.Race, "種族",
                "種族用於角色規則、裝備限制或對話判定。");
            AddIdentity(identity, 3, CharacterIdentityField.Alignment, "陣營",
                "角色在善惡與守序、混亂之間的立場。會用於部分職業、裝備、對話和法術的判定。");
            AddIdentity(classInfo, 1, CharacterIdentityField.Class, "職業",
                "角色的基礎職業。直接改職業時，請一併檢查等級、現有法術、能力與裝備。");
            AddIdentity(classInfo, 2, CharacterIdentityField.Kit, "職業專精",
                "目前職業的專精方向，例如戰士的劍聖或狂戰士。改完後請一併檢查現有職業能力。");
            AddIdentity(classInfo, 3, CharacterIdentityField.RacialEnemy, "宿敵種族",
                "遊俠以宿敵種族判定對特定敵人的戰鬥加成。");
            columns.Controls.Add(identity, 0, 0);
            columns.Controls.Add(classInfo, 1, 0);
            var note = CharacterNote("CharacterIdentityNote");
            note.Margin = new Padding(16, 0, 16, 0);
            note.Text = "職業與專精會直接寫入存檔身分。等級、已學法術及職業能力需個別核對。";
            columns.Controls.Add(note, 0, 1);
            columns.SetColumnSpan(note, 2);
            return CharacterScroll(columns, 250);
        }

        private void AddIdentity(TableLayoutPanel table, int row, CharacterIdentityField field, string title, string help)
        {
            var label = ReferenceUi.Caption(title);
            var chooser = Picker("Character" + field);
            prefs.Ui.Format(chooser);
            chooser.Margin = new Padding(4, 6, 4, 0);
            chooser.AccessibleName = title;
            identityFields.Add(field, chooser);
            identityLabels.Add(field, label);
            identityHelp.Add(field, help);
            chooser.SelectionChangeCommitted += delegate {
                var choice = chooser.SelectedItem as CharacterIdentityChoice;
                Actor actor = CurrentActor;
                if (binding || choice == null || actor == null) return;
                try
                {
                    if (new CharacterIdentity(actor, catalog).Set(field, choice.Value))
                    {
                        MarkDirty();
                        ShowActor();
                    }
                }
                catch (Exception ex)
                {
                    ShowActor();
                    SetNote(ex.GetBaseException().Message);
                }
            };
            table.Controls.Add(label, 0, row);
            table.Controls.Add(chooser, 1, row);
            CharacterHelp(label, help);
            CharacterHelp(chooser, help);
        }

        private Control BuildProficiencies()
        {
            var columns = CharacterColumns();
            columns.RowStyles.Add(new RowStyle(SizeType.Absolute, 35));
            columns.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            proficiencyNote.Margin = new Padding(16, 0, 16, 0);
            columns.Controls.Add(proficiencyNote, 0, 0);
            columns.SetColumnSpan(proficiencyNote, 2);
            var all = CharacterSkills.WeaponProficiencies;
            int split = (all.Length + 1) / 2;
            columns.Controls.Add(SkillTable("武器", all.Take(split), true), 0, 1);
            columns.Controls.Add(SkillTable("武器與戰鬥風格", all.Skip(split), true), 1, 1);
            return CharacterScroll(columns, 35 + 52 + split * 31 + 14);
        }

        private Control BuildRogueSkills()
        {
            var columns = CharacterColumns();
            columns.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            var skills = CharacterSkills.RogueSkills;
            columns.Controls.Add(SkillTable("盜賊技能", skills.Where(skill => skill.Code != 0x66), false), 0, 0);
            columns.Controls.Add(SkillTable("知識與鑑定", skills.Where(skill => skill.Code == 0x66), false), 1, 0);
            return CharacterScroll(columns, 52 + skills.Length * 31 + 14);
        }

        private TableLayoutPanel SkillTable(string title, IEnumerable<CharacterSkill> skills, bool weapons)
        {
            var table = ReferenceUi.Table(weapons ? 3 : 2);
            table.Padding = new Padding(13, 3, 13, 0);
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 77));
            if (weapons)
            {
                table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 0));
                proficiencyTables.Add(table);
            }
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            var heading = ReferenceUi.Caption(title);
            heading.Font = new Font(Font.FontFamily, 12f, FontStyle.Bold);
            table.Controls.Add(heading, 0, 0);
            table.Controls.Add(ReferenceUi.Caption(weapons ? "點數" : "基礎值"), 1, 0);
            if (weapons)
            {
                var oldHeader = ReferenceUi.Caption("舊職");
                CharacterHelp(oldHeader, "雙重職業轉職前的武器專擅點數。是否恢復使用由遊戲判定。");
                table.Controls.Add(oldHeader, 2, 0);
                oldProficiencyHeaders.Add(oldHeader);
            }
            int row = 1;
            foreach (var skill in skills)
            {
                table.RowStyles.Add(new RowStyle(SizeType.Absolute, 31));
                var label = ReferenceUi.Caption(skill.Label);
                if (weapons) proficiencyLabels.Add(skill.Code, label);
                CharacterHelp(label, skill.Help);
                table.Controls.Add(label, 0, row);
                NumericUpDown field = SkillNumber(skill, weapons ? CharacterSkillField.Proficiency : CharacterSkillField.RogueSkill);
                table.Controls.Add(field, 1, row);
                if (weapons)
                    table.Controls.Add(SkillNumber(skill, CharacterSkillField.OldProficiency), 2, row);
                row++;
            }
            table.RowCount = row + 1;
            table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            return table;
        }

        private NumericUpDown SkillNumber(CharacterSkill skill, CharacterSkillField kind)
        {
            var field = CreateNumber(kind.ToString() + skill.Code, 0, skill.Maximum);
            TrackPendingNumber(field);
            field.AccessibleName = skill.Label + (kind == CharacterSkillField.OldProficiency ? "（舊職）" : "");
            ReferenceUi.StyleNumber(field);
            field.Margin = new Padding(4, 3, 4, 2);
            CharacterHelp(field, skill.Help);
            var fields = kind == CharacterSkillField.RogueSkill ? rogueSkills
                : kind == CharacterSkillField.OldProficiency ? oldProficiencies : proficiencies;
            fields.Add(skill.Code, field);
            field.ValueChanged += delegate { if (!binding) WriteCharacterSkill(kind, skill, field); };
            return field;
        }

        private static string NumberHelp(string key)
        {
            switch (key)
            {
                case "Strength": return "力量影響近戰命中與傷害、負重，部分武器也會要求最低力量。";
                case "ExStrength": return "力量為 18 時適用的百分比欄位。100 代表 18/00，0 代表沒有超凡力量。";
                case "Dexterity": return "敏捷影響防禦等級、遠程命中，以及部分盜賊技能。";
                case "Constitution": return "體質影響每次升級可獲得的生命值，部分種族的豁免也會受影響。";
                case "Intelligence": return "智力會影響法師學習法術的機會，以及鑑定物品所用的鄉野傳奇。";
                case "Wisdom": return "智慧會影響神術職業的額外法術欄位，以及鑑定物品所用的鄉野傳奇。";
                case "Charisma": return "魅力會影響部分對話反應與商店價格。";
                case "CurrentHP": return "角色目前剩餘的生命值。遊戲會依傷勢、治療與效果更新。";
                case "MaxHP": return "角色存檔中的生命值上限。裝備和效果可能再調整。";
                case "Experience": return "角色已累積的經驗值。達到所需經驗後可在遊戲中升級。";
                case "Gold": return "隊伍共用的金幣。切換角色仍顯示同一筆數值。";
                case "Reputation": return "隊伍共用的名譽，通常介於 1～20。可能影響部分商店價格、角色反應與同伴去留。";
                default: throw new ArgumentOutOfRangeException("key", key, "缺少欄位說明");
            }
        }

        private readonly Dictionary<Control,string> characterHelp=new Dictionary<Control,string>();
        private void CharacterHelp(Control control, string help)
        {
            characterHelp[control]=help;
            RenderHelp(control,help);
        }
        private void RenderHelp(Control control,string help)
        {
            if(prefs.Ui.English)
                help=String.Join(Environment.NewLine,help.Split(new[]{Environment.NewLine},StringSplitOptions.None).Select(prefs.Ui.Text));
            if(control==proficiencyNote) proficiencyNote.Text=help;
            control.AccessibleDescription = help;
            tips.SetToolTip(control, help);
            if (control is NumericUpDown)
                foreach (Control child in control.Controls) tips.SetToolTip(child, help);
        }

        private void RenderCharacter()
        {
            foreach(var entry in characterHelp) RenderHelp(entry.Key,entry.Value);
            foreach(var field in identityFields.Values) UiLanguage.RefreshLabels(field);
            foreach(var skill in CharacterSkills.WeaponProficiencies)
                oldProficiencies[skill.Code].AccessibleName=prefs.Ui.Text(skill.Label)+prefs.Ui.Text("（舊職）");
            var actor=CurrentActor;
            levelInfo.Text=actor==null ? "" : String.Join(" / ",actor.Creature.Skip(0x234).Take(3).Where(n=>n>0))+
                (prefs.Ui.English ? " (read only)" : "　（唯讀）");
        }

        private void BindCharacterDetails(Actor actor)
        {
            var identity = actor == null ? null : new CharacterIdentity(actor, catalog);
            foreach (var entry in identityFields)
            {
                var field = entry.Key;
                var chooser = entry.Value;
                chooser.BeginUpdate();
                try
                {
                    chooser.Items.Clear();
                    if (identity != null)
                    {
                        var choices = identity.Choices(field);
                        chooser.Items.AddRange(choices);
                        uint selected = identity.Get(field);
                        chooser.SelectedItem = choices.FirstOrDefault(choice => choice.Value == selected);
                    }
                    chooser.Enabled = chooser.Items.Count > 1;
                    var current = chooser.SelectedItem as CharacterIdentityChoice;
                    string help = identityHelp[field];
                    if (current != null && !String.IsNullOrWhiteSpace(current.Help))
                        help += Environment.NewLine + current.Help;
                    CharacterHelp(chooser, help);
                    CharacterHelp(identityLabels[field], help);
                }
                finally { chooser.EndUpdate(); }
            }

            byte[] creature = actor == null ? null : actor.Creature;
            string issue = creature == null ? null : CharacterSkills.ProficiencyIssue(creature);
            bool canRead = creature != null && issue == null;
            bool hasOld = false;
            foreach (var skill in CharacterSkills.WeaponProficiencies)
            {
                var field = proficiencies[skill.Code];
                var old = oldProficiencies[skill.Code];
                string fieldIssue = canRead ? CharacterSkills.ProficiencyIssue(creature, skill.Code) : issue;
                bool canEdit = canRead && fieldIssue == null;
                bool hasOldSlot = canRead && CharacterSkills.HasOldProficiency(creature, skill.Code);
                SetSkillValue(field, skill, canRead ? CharacterSkills.GetProficiency(creature, skill.Code) : 0, canEdit);
                SetSkillValue(old, skill, hasOldSlot ? CharacterSkills.GetProficiency(creature, skill.Code, true) : 0, hasOldSlot && canEdit);
                CharacterHelp(field, fieldIssue ?? skill.Help);
                CharacterHelp(proficiencyLabels[skill.Code], fieldIssue ?? skill.Help);
                old.Visible = hasOldSlot;
                hasOld |= hasOldSlot;
            }
            foreach (var table in proficiencyTables) table.ColumnStyles[2].Width = hasOld ? 77 : 0;
            foreach (var header in oldProficiencyHeaders) header.Visible = hasOld;
            string pointHelp = hasOld ? "雙重職業可分別調整現職與舊職的武器專擅。"
                : "改動的是存檔中的投入點數。實際加成與可用武器由遊戲規則計算。";
            proficiencyNote.Text = issue ?? pointHelp;
            CharacterHelp(proficiencyNote, proficiencyNote.Text);
            foreach (var skill in CharacterSkills.RogueSkills)
                SetSkillValue(rogueSkills[skill.Code], skill, creature == null ? 0 : CharacterSkills.GetRogueSkill(creature, skill.Code), creature != null);
        }

        private static void SetSkillValue(NumericUpDown field, CharacterSkill skill, int value, bool enabled)
        {
            field.Maximum = Math.Max(skill.Maximum, value);
            field.Value = value;
            field.Enabled = enabled;
        }

        private void WriteCharacterSkill(CharacterSkillField kind, CharacterSkill skill, NumericUpDown field)
        {
            Actor actor = CurrentActor;
            if (actor == null || !field.Enabled) return;
            try
            {
                int value = (int)field.Value;
                byte[] creature = kind == CharacterSkillField.RogueSkill
                    ? CharacterSkills.SetRogueSkill(actor.Creature, skill.Code, value)
                    : CharacterSkills.SetProficiency(actor.Creature, skill.Code, value, kind == CharacterSkillField.OldProficiency);
                if (ReferenceEquals(creature, actor.Creature)) return;
                actor.Creature = creature;
                MarkDirty();
                inventory.SetContext(session.Game, actor, catalog);
                bonuses.SetContext(actor);
            }
            catch (Exception ex)
            {
                ShowActor();
                SetNote(ex.GetBaseException().Message);
            }
        }
    }
}
