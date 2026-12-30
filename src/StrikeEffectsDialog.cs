using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal sealed partial class ItemDesignEditor
    {
        private static string SpellStrikeName(StrikeSpell spell, ResourceCatalog game, Func<string, string> display)
        {
            string name = game == null ? null : game.Spells.Where(s => String.Equals(s.Code,spell.Resource,StringComparison.OrdinalIgnoreCase)).Select(SpellPicker.DisplayTitle).FirstOrDefault();
            return String.IsNullOrWhiteSpace(name) ? spell.Resource : name;
        }

        private static string StrikeEffectLabel(byte[] effect, ResourceCatalog game, Func<string, string> display)
        {
            StrikeSpell spell = StrikeSpell.Read(effect);
            if (spell != null)
            {
                string name = SpellStrikeName(spell, game, display);
                return "瞬發「" + name + "」 " + spell.Chance
                    + "%（" + StrikeSpell.TargetLabel(spell.Target) + "，" + (spell.Level == 0 ? "依攻擊者等級" : "等級 " + spell.Level) + "）";
            }
            WeaponStrikeEffect status = WeaponStrikeEffects.ReadEffect(effect);
            return status == null || !status.CanEdit ? null : status.Label + " " + status.Chance + "%"
                + (status.Duration == 0 ? "" : "（" + status.Duration + " 秒）");
        }

        private sealed class StrikeEffectsDialog : Form
        {
            private readonly ComboBox mode = Choices("觸發攻擊方式");
            private readonly ComboBox kind = Choices("打擊觸發效果");
            private readonly ComboBox spell = Choices("命中施放的法術");
            private readonly Label searchLabel = Caption("搜尋法術");
            private readonly TextBox spellSearch = new TextBox { Dock = DockStyle.Fill, AccessibleName = "以法術名稱或代碼搜尋" };
            private readonly CheckBox includeUndocumented = new CheckBox { Text = "含未命名／無說明資源",
                Dock = DockStyle.Fill, AutoSize = true };
            private readonly TextBox spellDescription = new TextBox { ReadOnly = true, Multiline = true, TabStop = true,
                ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, BackColor = Color.White,
                AccessibleName = "所選法術說明" };
            private readonly StrikeSpellChoice[] spellChoices;
            private readonly Label capacityLabel = Caption("");
            private readonly Label durationLabel = Caption("持續秒數");
            private readonly Label detail = Caption("");
            private readonly ListBox list = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false,
                HorizontalScrollbar = true, AccessibleName = "現有的打擊觸發效果" };
            private readonly EditNumber chance = Number(1, WeaponStrikeEffects.MaximumChance, "觸發機率百分比");
            private readonly EditNumber duration = Number(1, WeaponStrikeEffects.MaximumDuration, "持續秒數");
            private readonly EditNumber level = Number(0, StrikeSpell.MaxCasterLevel, "施法等級，0 依攻擊者等級");
            private readonly Button add, update, remove;
            private readonly int capacity;
            private readonly ResourceCatalog game;
            private readonly Func<string, string> display;
            private object configuredKind;
            private bool refreshing;

            internal byte[][] Primary { get; private set; }
            internal byte[][] Ranged { get; private set; }
            internal bool Changed { get; private set; }
            private bool IsRanged { get { return mode.SelectedIndex == 1; } }
            private byte[][] Effects { get { return IsRanged ? Ranged : Primary; } }
            private StrikeEntry Selection { get { return list.SelectedItem as StrikeEntry; } }
            private bool IsSpell { get { return kind.SelectedIndex == 0; } }

            readonly UiLanguage ui;
            internal StrikeEffectsDialog(Font font, string itemName, string attack, byte[][] primary, byte[][] ranged,
                int capacity, ResourceCatalog game, Func<string, string> display,UiLanguage language)
            {
                Primary = primary;
                Ranged = ranged;
                this.capacity = capacity;
                this.game = game;
                ui=language;
                this.display = display;
                Text = ui.Text("打擊觸發 · ") + itemName;
                Font = font;
                BackColor = Color.White;
                StartPosition = FormStartPosition.CenterParent;
                ClientSize = new Size(752, 560);
                MinimumSize = new Size(708, 530);
                MinimizeBox = false;
                MaximizeBox = false;
                ShowInTaskbar = false;

                var body = Table(4);
                body.Padding = new Padding(13, 10, 13, 10);
                body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 119));
                body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
                body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 122));
                body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 115));
                foreach (int height in new[] { 36, 28, 0, 35, 35, 35, 47, 105, 38, 39 })
                    body.RowStyles.Add(new RowStyle(height == 0 ? SizeType.Percent : SizeType.Absolute, height == 0 ? 100 : height));
                body.Controls.Add(Caption("攻擊方式"), 0, 0);
                body.Controls.Add(mode, 1, 0);
                body.SetColumnSpan(mode, 3);
                body.Controls.Add(capacityLabel, 0, 1);
                body.SetColumnSpan(capacityLabel, 4);
                body.Controls.Add(list, 0, 2);
                body.SetColumnSpan(list, 4);
                body.Controls.Add(Caption("效果"), 0, 3);
                body.Controls.Add(kind, 1, 3);
                body.Controls.Add(Caption("觸發機率（%）"), 2, 3);
                body.Controls.Add(chance, 3, 3);
                body.Controls.Add(Caption("法術"), 0, 4);
                body.Controls.Add(spell, 1, 4);
                body.Controls.Add(Caption("等級（0 自動）"), 2, 4);
                body.Controls.Add(level, 3, 4);
                body.Controls.Add(searchLabel, 0, 5);
                body.Controls.Add(spellSearch, 1, 5);
                var options = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
                var durationFields = Table(2);
                durationFields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 122));
                durationFields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
                durationFields.Controls.Add(durationLabel, 0, 0);
                durationFields.Controls.Add(duration, 1, 0);
                options.Controls.Add(durationFields);
                options.Controls.Add(includeUndocumented);
                body.Controls.Add(options, 2, 5);
                body.SetColumnSpan(options, 2);
                detail.ForeColor = Muted;
                body.Controls.Add(detail, 0, 6);
                body.SetColumnSpan(detail, 4);
                body.Controls.Add(spellDescription, 0, 7);
                body.SetColumnSpan(spellDescription, 4);
                add = ActionButton(ui, "新增效果", AddEffect);
                update = ActionButton(ui, "更新所選", UpdateEffect);
                remove = ActionButton(ui, "移除所選", RemoveEffect);
                body.Controls.Add(add, 1, 8);
                body.Controls.Add(update, 2, 8);
                body.Controls.Add(remove, 3, 8);
                var cancel = new Button { Text = "取消", DialogResult = DialogResult.Cancel, Dock = DockStyle.Fill };
                var confirm = ActionButton(ui, "確認變更", delegate { DialogResult = DialogResult.OK; }, true);
                body.Controls.Add(cancel, 2, 9);
                body.Controls.Add(confirm, 3, 9);
                CancelButton = cancel;
                Controls.Add(body);
                ui.BindCaptions(this);

                spell.MaxDropDownItems = 18;
                spell.DropDownWidth = 560;
                spell.AutoCompleteSource = AutoCompleteSource.ListItems;
                spell.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
                spellChoices = game == null ? new StrikeSpellChoice[0]
                    : game.Spells.Where(s => ItemMagic.CanUse(s, false)).Select(s => new StrikeSpellChoice(s))
                        .OrderBy(choice => !choice.Documented)
                        .ThenBy(choice => choice.Name, StringComparer.CurrentCultureIgnoreCase)
                        .ThenBy(choice => choice.Id, StringComparer.Ordinal).ToArray();
                FilterSpells();
                spellSearch.TextChanged += delegate { FilterSpells(); };
                includeUndocumented.CheckedChanged += delegate { FilterSpells(); };
                kind.Items.Add(ui.Text("瞬發法術"));
                kind.Items.AddRange(WeaponStrikeEffects.Templates.Cast<object>().ToArray());
                mode.Items.AddRange(ranged == null ? new[] { attack } : new[] { ui.Text("佩戴後近戰命中"), ui.Text("佩戴後遠程命中") });
                mode.Enabled = ranged != null;
                mode.SelectedIndexChanged += delegate { FillList(-1); };
                list.SelectedIndexChanged += delegate { if (!refreshing) FillSelection(); };
                kind.SelectedIndexChanged += delegate { if (!kind.DroppedDown) ApplyEffectKind(); };
                kind.SelectionChangeCommitted += delegate { ApplyEffectKind(); };
                spell.SelectedIndexChanged += delegate { if (!refreshing && !spell.DroppedDown) UpdateInputs(); };
                spell.DropDownClosed += delegate { if (!refreshing) UpdateInputs(); };
                level.ValueChanged += delegate { if (!refreshing) UpdateInputs(); };
                kind.SelectedIndex = 0;
                mode.SelectedIndex = 0;
                new SkillHoverTip(this, list, DescribeHover, kind, spell);
            }

            private void FilterSpells()
            {
                var previous = spell.SelectedItem as StrikeSpellChoice;
                string query = spellSearch.Text.Trim();
                var matches = spellChoices.Where(choice => choice.Matches(query)
                    && (includeUndocumented.Checked || choice.Documented || choice.Id.Equals(query, StringComparison.OrdinalIgnoreCase))).ToArray();
                spell.BeginUpdate();
                try
                {
                    spell.Items.Clear();
                    spell.Items.AddRange(matches);
                    if (previous != null && matches.Contains(previous)) spell.SelectedItem = previous;
                    else if (matches.Length == 1) spell.SelectedIndex = 0;
                }
                finally { spell.EndUpdate(); }
                if (!refreshing && kind.SelectedIndex >= 0) UpdateInputs();
            }

            private void FillList(int select)
            {
                refreshing = true;
                list.BeginUpdate();
                try
                {
                    list.Items.Clear();
                    for (int index = 0; index < Effects.Length; index++)
                    {
                        byte[] effect = Effects[index];
                        if (ItemBytes.U16(effect, 0) == 12) continue;
                        string label = StrikeEffectLabel(effect, game, display);
                        WeaponStrikeEffect original = label == null ? WeaponStrikeEffects.ReadEffect(effect) : null;
                        string originalNote = Ranged == null ? "（可至「檢視與編輯效果」修改）" : "（原有特效）";
                        list.Items.Add(new StrikeEntry(index, label ?? original.Label + "・" + original.Target + originalNote, label != null));
                    }
                    list.SelectedItem = list.Items.Cast<StrikeEntry>().FirstOrDefault(entry => entry.Index == select);
                }
                finally { list.EndUpdate(); refreshing = false; }
                capacityLabel.Text = ui.Text("目前顯示 ") + list.Items.Count + ui.Text(" 筆打擊觸發　｜　效果容量 ") + Effects.Length + "／" + capacity;
                FillSelection();
            }

            private void FillSelection()
            {
                StrikeEntry selected = Selection;
                if (selected == null || !selected.Editable) { UpdateInputs(); return; }
                byte[] effect = Effects[selected.Index];
                refreshing = true;
                try
                {
                    StrikeSpell parsed = StrikeSpell.Read(effect);
                    if (parsed != null)
                    {
                        kind.SelectedIndex = 0;
                        chance.Value = parsed.Chance;
                        level.Value = parsed.Level;
                        if (!spell.Items.Cast<StrikeSpellChoice>().Any(choice => choice.Id == parsed.Resource))
                        {
                            if (spellChoices.Any(choice => choice.Id == parsed.Resource && !choice.Documented))
                                includeUndocumented.Checked = true;
                            spellSearch.Clear();
                        }
                        spell.SelectedItem = spell.Items.Cast<StrikeSpellChoice>().FirstOrDefault(choice => choice.Id == parsed.Resource);
                    }
                    else
                    {
                        WeaponStrikeEffect status = WeaponStrikeEffects.ReadEffect(effect);
                        kind.SelectedItem = status.Template;
                        chance.Value = status.Chance;
                        duration.Value = Math.Max(1, status.Duration);
                    }
                    configuredKind = kind.SelectedItem;
                }
                finally { refreshing = false; }
                UpdateInputs();
            }

            private void ApplyEffectKind()
            {
                // A native drop-down previews its hovered index before the user commits a choice.
                if (refreshing || ReferenceEquals(configuredKind, kind.SelectedItem)) return;
                configuredKind = kind.SelectedItem;
                WeaponStrikeTemplate template = kind.SelectedItem as WeaponStrikeTemplate;
                chance.Value = template == null ? 25 : template.DefaultChance;
                duration.Value = template == null ? 1 : Math.Max(1, template.Duration);
                UpdateInputs();
            }

            private void UpdateInputs()
            {
                WeaponStrikeTemplate template = kind.SelectedItem as WeaponStrikeTemplate;
                StrikeSpellChoice chosen = spell.SelectedItem as StrikeSpellChoice;
                spell.Enabled = searchLabel.Visible = spellSearch.Visible = includeUndocumented.Visible = spellDescription.Visible = IsSpell;
                ((TableLayoutPanel)detail.Parent).RowStyles[7].Height = IsSpell ? 105 : 0;
                bool point = chosen != null && chosen.Target == StrikeCastTarget.HitPoint;
                level.Enabled = IsSpell && !point;
                if (IsSpell && point && level.Value != 0) level.Value = 0;
                duration.Parent.Visible = template != null && template.Duration > 0;
                bool valid = IsSpell ? chosen != null : template != null;
                add.Enabled = valid && Effects.Length < capacity;
                remove.Enabled = Selection != null && Selection.Editable;
                update.Enabled = valid && remove.Enabled;
                kind.AccessibleDescription = DescribeHover(kind.SelectedItem);
                spell.AccessibleDescription = DescribeHover(chosen);
                list.AccessibleDescription = DescribeHover(Selection);
                detail.Text = IsSpell ? (chosen == null ? ui.Text("找到 ") + spell.Items.Count + ui.Text(" 個法術。可搜尋中文名、英文名或完整資源代碼。")
                    : chosen.Help + (level.Value > 0 ? ui.Text(" 指定等級可能略過魔法抗性。") : ""))
                    : template != null ? template.Help : ui.Text("觸發後作用於命中目標。");
                spellDescription.Text = chosen == null ? ui.Text("選擇法術後，這裡會顯示遊戲說明或資源資訊。") : chosen.Description;
            }

            private string DescribeHover(object entry)
            {
                var template = entry as WeaponStrikeTemplate;
                if (template != null)
                    return template.Label + Environment.NewLine + template.Help + Environment.NewLine
                        + StatusTriggerText("命中目標", template.DefaultChance, template.Duration, "預設");

                var choice = entry as StrikeSpellChoice;
                if (choice != null)
                    return choice.ToString() + Environment.NewLine + choice.Help + Environment.NewLine + Environment.NewLine + choice.Description;

                var selected = entry as StrikeEntry;
                if (selected == null)
                    return entry == null ? null : "瞬發法術" + Environment.NewLine
                        + "依所選法術對命中目標、命中位置或攻擊者自身施放。";

                byte[] effect = Effects[selected.Index];
                StrikeSpell assignedSpell = StrikeSpell.Read(effect);
                if (assignedSpell != null)
                    return DescribeSpellHover(assignedSpell.Resource, selected.ToString(),
                        assignedSpell.Level == 0 ? "命中時以攻擊者的等級施放。" : "命中時以指定等級施放，可能略過魔法抗性。");

                WeaponStrikeEffect status = WeaponStrikeEffects.ReadEffect(effect);
                if (status == null) return null;
                string description = status.Template == null ? "沿用物品範本原有的效果設定。" : status.Template.Help;
                return status.Label + Environment.NewLine + description + Environment.NewLine
                    + StatusTriggerText(status.Target, status.Chance, status.Duration, "");
            }

            private string DescribeSpellHover(string id, string heading, string trigger)
            {
                StrikeSpellChoice choice = spellChoices.FirstOrDefault(candidate => candidate.Id == id);
                return heading + Environment.NewLine + trigger + Environment.NewLine + Environment.NewLine
                    + (choice == null ? "目前遊戲資料找不到可編輯的法術資源。" : choice.Description);
            }

            private static string StatusTriggerText(string target, int probability, int seconds, string prefix)
            {
                return "目標「" + target + "」，" + prefix + "機率 " + probability + "%"
                    + (seconds > 0 ? "，" + prefix + "持續 " + seconds + " 秒。" : "。");
            }

            private byte[] CreateEffect()
            {
                chance.Commit();
                if (IsSpell)
                {
                    level.Commit();
                    StrikeSpellChoice choice = (StrikeSpellChoice)spell.SelectedItem;
                    return StrikeSpell.Create(choice.Id, (int)level.Value, (int)chance.Value, choice.Target);
                }
                var template = (WeaponStrikeTemplate)kind.SelectedItem;
                duration.Commit();
                return template.CreateEffect((int)chance.Value, template.Duration == 0 ? 0 : (int)duration.Value);
            }

            private void AddEffect() { ChangeEffect(Effects.Length, CreateEffect()); }
            private void UpdateEffect()
            {
                int index = Selection.Index;
                byte[] updated = CreateEffect();
                var template = kind.SelectedItem as WeaponStrikeTemplate;
                WeaponStrikeEffect existing = WeaponStrikeEffects.ReadEffect(Effects[index]);
                if (template != null && existing != null && template == existing.Template)
                {
                    updated = (byte[])Effects[index].Clone();
                    template.WriteChanceAndDuration(updated, (int)chance.Value, template.Duration == 0 ? 0 : (int)duration.Value);
                }
                ChangeEffect(index, updated);
            }
            private void RemoveEffect() { ChangeEffect(Selection.Index, null); }

            private void ChangeEffect(int index, byte[] effect)
            {
                var next = new List<byte[]>(Effects);
                if (effect == null) next.RemoveAt(index);
                else if (index == next.Count) next.Add(effect);
                else next[index] = effect;
                if (IsRanged) Ranged = next.ToArray();
                else Primary = next.ToArray();
                Changed = true;
                FillList(effect == null ? -1 : index);
            }

        }

        private sealed class StrikeEntry
        {
            internal readonly int Index;
            internal readonly bool Editable;
            private readonly string label;
            internal StrikeEntry(int index, string label, bool editable) { Index = index; this.label = label; Editable = editable; }
            public override string ToString() { return label; }
        }

        private sealed class StrikeSpellChoice
        {
            internal readonly string Id, Name, Help, Description;
            internal readonly StrikeCastTarget Target;
            internal readonly bool Documented;
            internal StrikeSpellChoice(SpellInfo spell)
            {
                Id = spell.Code.ToUpperInvariant();
                Name = SpellPicker.DisplayTitle(spell);
                Documented = SpellPicker.HasTitle(spell) && SpellPicker.HasDescription(spell);
                Target = StrikeSpell.TargetFor(spell.Target);
                Help = ItemMagic.TargetName(spell.Target, false);
                Description = SpellPicker.DescriptionText(spell);
            }
            internal bool Matches(string query)
            {
                return Name.IndexOf(query,StringComparison.CurrentCultureIgnoreCase) >= 0 || Id.IndexOf(query,StringComparison.OrdinalIgnoreCase) >= 0;
            }
            public override string ToString() { return Name + " [" + Id + "]"; }
        }
    }
}
