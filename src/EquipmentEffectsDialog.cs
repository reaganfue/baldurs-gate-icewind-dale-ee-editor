using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal sealed partial class ItemDesignEditor
    {
        private static readonly string[] DepletionModes =
            { "保留裝備", "裝備消失", "取代為用盡的物品", "原版充能模式（代碼 3）" };

        private static string DepletionLabel(int value, UiLanguage ui)
        {
            if (value < DepletionModes.Length) return ui.Text(DepletionModes[value]);
            return ui.English ? ui.Text("沿用原值（") + value + ")" : "沿用原值（" + value + "）";
        }

        private static byte[] EditAbilityUsage(Control owner, byte[] data, int offset, string title, UiLanguage ui)
        {
            using (var form = new Form { Text = title, Font = owner.Font, BackColor = Color.White,
                FormBorderStyle = FormBorderStyle.FixedDialog, ShowInTaskbar = false, MinimizeBox = false,
                MaximizeBox = false, StartPosition = FormStartPosition.CenterParent, ClientSize = new Size(410,145) })
            {
                var body = Table(2);
                body.Padding = new Padding(13,10,13,10);
                body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
                body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
                foreach (int height in new[] {39,40,40}) body.RowStyles.Add(new RowStyle(SizeType.Absolute,height));
                var charges = Number(0,UInt16.MaxValue,"使用上限");
                charges.IsEnglish = ui.English;
                int oldCharges = ItemBytes.U16(data,offset+0x22);
                charges.Value = oldCharges;
                var modes = Choices("耗盡時");
                ui.Format(modes);
                modes.Items.AddRange(DepletionModes);
                int oldMode = ItemBytes.U16(data,offset+0x24);
                if (oldMode >= DepletionModes.Length) modes.Items.Add(DepletionLabel(oldMode, ui));
                modes.SelectedIndex = Math.Min(oldMode,DepletionModes.Length);
                body.Controls.Add(Caption("使用上限（0 為無限）"),0,0);
                body.Controls.Add(charges,1,0);
                body.Controls.Add(Caption("耗盡時"),0,1);
                body.Controls.Add(modes,1,1);
                var cancel = new Button {Text="取消",Dock=DockStyle.Fill,DialogResult=DialogResult.Cancel};
                body.Controls.Add(cancel,0,2);
                var ok = ActionButton(ui, "確認變更", delegate {
                    try { charges.Commit(); form.DialogResult=DialogResult.OK; }
                    catch (InvalidDataException ex) { MessageBox.Show(form,ui.Message(ex.Message),form.Text); }
                },true);
                body.Controls.Add(ok,1,2);
                form.AcceptButton=ok;
                form.CancelButton=cancel;
                form.Controls.Add(body);

                ui.BindCaptions(form);
                if (form.ShowDialog(owner) != DialogResult.OK) return data;
                int selectedMode = modes.SelectedIndex == DepletionModes.Length ? oldMode : modes.SelectedIndex;
                if ((int)charges.Value == oldCharges && selectedMode == oldMode) return data;
                var updated = (byte[])data.Clone();
                ItemBytes.PutU16(updated,offset+0x22,(int)charges.Value);
                ItemBytes.PutU16(updated,offset+0x24,selectedMode);
                return updated;
            }
        }

        private sealed class EffectScope
        {
            internal readonly int Offset;
            internal readonly string Label;
            internal readonly EquipmentEffectOption[] Options;
            internal EffectScope(int offset, string label, EquipmentEffectOption[] options)
            {
                Offset = offset;
                Label = label;
                Options = options;
            }
            public override string ToString() { return Label; }
        }

        private sealed class EquipmentEffectDialog : Form
        {
            private sealed class EffectRow
            {
                internal byte[] Record;
                internal string Label;
                public override string ToString() { return Label; }
            }

            private readonly ComboBox trigger = Choices("效果生效時機");
            private readonly ComboBox options = Choices("新增附魔種類");
            private readonly ListBox effects = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false,
                HorizontalScrollbar = true, AccessibleName = "現有效果" };
            private readonly Label summary = Caption("");
            private readonly Label selectionHint = Caption("");
            private readonly EditNumber addAmount = Number(Int16.MinValue, Int16.MaxValue, "新效果數值");
            private readonly EditNumber currentAmount = Number(Int16.MinValue, Int16.MaxValue, "所選效果數值");
            private readonly Button add, addAdvanced, update, remove, fields, replace, usage;
            private readonly string gameId;
            private readonly ResourceCatalog resources;
            private byte[][] records = new byte[0][];
            private int capacity;
            private bool refreshing;

            internal byte[] Data { get; private set; }
            private EffectScope Scope { get { return trigger.SelectedItem as EffectScope; } }

            readonly UiLanguage ui;
            internal EquipmentEffectDialog(Font font, byte[] data, List<EffectScope> scopes, string itemName,
                string gameId, ResourceCatalog resources)
                : this(font,data,scopes,itemName,gameId,resources,new UiLanguage()) {}

            internal EquipmentEffectDialog(Font font, byte[] data, List<EffectScope> scopes, string itemName,
                string gameId, ResourceCatalog resources,UiLanguage language)
            {
                ui=language;
                Data = data;
                this.gameId = gameId;
                this.resources = resources;
                Text = ui.Text("物品效果 · ") + itemName;
                Font = font;
                BackColor = Color.White;
                StartPosition = FormStartPosition.CenterParent;
                ClientSize = new Size(825, 510);
                MinimumSize = new Size(740, 456);
                MinimizeBox = false;
                MaximizeBox = false;
                ShowInTaskbar = false;

                var body = Table(5);
                body.Padding = new Padding(13, 10, 13, 10);
                body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 121));
                body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
                body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 86));
                body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 104));
                body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 104));
                body.RowCount = 7;
                body.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
                body.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
                body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
                body.RowStyles.Add(new RowStyle(SizeType.Absolute, 35));
                body.RowStyles.Add(new RowStyle(SizeType.Absolute, 35));
                body.RowStyles.Add(new RowStyle(SizeType.Absolute, 35));
                body.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));

                body.Controls.Add(Caption("生效時機"), 0, 0);
                body.Controls.Add(trigger, 1, 0);
                body.SetColumnSpan(trigger, 4);
                summary.ForeColor = Muted;
                summary.AccessibleName = "物品旗標與效果摘要";
                body.Controls.Add(summary, 0, 1);
                body.SetColumnSpan(summary, 5);
                body.Controls.Add(effects, 0, 2);
                body.SetColumnSpan(effects, 5);
                body.Controls.Add(Caption("所選效果"), 0, 3);
                body.Controls.Add(selectionHint, 1, 3);
                selectionHint.AutoEllipsis = true;
                body.Controls.Add(currentAmount, 2, 3);
                update = ActionButton(ui, "更新數值", UpdateEffect);
                fields = ActionButton(ui, "編輯效果…", EditFields);
                remove = ActionButton(ui, "移除效果", RemoveEffect);
                body.Controls.Add(update, 3, 3);
                body.Controls.Add(fields, 4, 3);
                body.Controls.Add(Caption("快速加入"), 0, 4);
                body.Controls.Add(options, 1, 4);
                options.MaxDropDownItems = 18;
                body.Controls.Add(addAmount, 2, 4);
                add = ActionButton(ui, "加入效果", AddEffect);
                body.Controls.Add(add, 3, 4);
                replace = ActionButton(ui, "取代所選", ReplaceEffect);
                body.Controls.Add(replace, 4, 4);
                body.Controls.Add(remove, 4, 5);

                var note = Caption("雙擊效果即可編輯");
                note.ForeColor = Muted;
                body.Controls.Add(note, 0, 5);
                body.SetColumnSpan(note, 2);
                addAdvanced = ActionButton(ui, "新增效果…", AddAdvanced);
                body.Controls.Add(addAdvanced, 2, 5);
                body.SetColumnSpan(addAdvanced, 2);
                var cancel = new Button { Text = "取消", DialogResult = DialogResult.Cancel, Dock = DockStyle.Fill };
                var confirm = new Button { Text = "確認變更", DialogResult = DialogResult.OK, Dock = DockStyle.Fill,
                    BackColor = Plum, ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
                usage = ActionButton(ui, "能力使用設定…", EditUsage);
                body.Controls.Add(usage, 0, 6);
                body.Controls.Add(cancel, 3, 6);
                body.Controls.Add(confirm, 4, 6);
                CancelButton = cancel;
                Controls.Add(body);
                ui.BindCaptions(this);
                addAmount.IsEnglish = currentAmount.IsEnglish = ui.English;
                options.FormattingEnabled = true;
                options.Format += delegate(object sender, ListControlConvertEventArgs entry)
                {
                    var option = entry.ListItem as EquipmentEffectOption;
                    if (option != null) entry.Value = ui.Text(option.Label);
                };

                trigger.SelectedIndexChanged += delegate { ReadScope(0); };
                options.SelectedIndexChanged += delegate
                {
                    if (refreshing) return;
                    var type = options.SelectedItem as EquipmentEffectOption;
                    SetAmount(addAmount, type, type == null ? 0 : type.SuggestedAmount);
                    add.Enabled = type != null && records.Length < capacity;
                    replace.Enabled = type != null && effects.SelectedIndex >= 0;
                };
                effects.SelectedIndexChanged += delegate { if (!refreshing) ShowSelection(); };
                effects.DoubleClick += delegate { EditFields(); };
                trigger.Items.AddRange(scopes.Cast<object>().ToArray());
                trigger.SelectedIndex = 0;
                new SkillHoverTip(this, effects, options, DescribeHover);
            }

            private string DescribeHover(object entry)
            {
                var option = entry as EquipmentEffectOption;
                if (option != null) return ui.Text(option.Label) + Environment.NewLine + ui.EquipmentHelp(option);
                var row = entry as EffectRow;
                if (row == null) return null;
                option = EquipmentEffectOptions.Read(row.Record);
                if (option != null) return row.Label + Environment.NewLine + ui.EquipmentHelp(option);
                var metadata = EffectOpcodeCatalog.Find(gameId, ItemBytes.U16(row.Record, 0));
                if (metadata == null || String.IsNullOrEmpty(metadata.Description))
                    return row.Label + Environment.NewLine + ui.Text("按「編輯效果…」可查看參數填法。");
                return ui.English ? ui.EffectPreview(gameId, resources, row.Record, false)
                    : row.Label + Environment.NewLine + metadata.Description;
            }

            private void ReadScope(int selection, bool rebuildOptions = true)
            {
                EffectScope scope = Scope;
                if (scope == null) return;
                usage.Visible = scope.Offset >= 0;
                records = EquipmentEffects.Read(Data, scope.Offset);
                capacity = EquipmentEffects.GetRangeCapacity(Data, scope.Offset);
                if (scope.Offset >= 0) capacity = Math.Min(capacity, EquipmentEffects.MaxAbilityEffects);
                refreshing = true;
                try
                {
                    effects.BeginUpdate();
                    try
                    {
                        effects.Items.Clear();
                        foreach (byte[] record in records) effects.Items.Add(new EffectRow { Record = record, Label = RowLabel(record) });
                        effects.SelectedIndex = Math.Min(selection, records.Length - 1);
                    }
                    finally { effects.EndUpdate(); }
                    if (rebuildOptions)
                    {
                        options.Items.Clear();
                        options.Items.AddRange(scope.Options);
                        if (options.Items.Count != 0) options.SelectedIndex = 0;
                        var option = options.SelectedItem as EquipmentEffectOption;
                        SetAmount(addAmount, option, option == null ? 0 : option.SuggestedAmount);
                    }
                }
                finally { refreshing = false; }
                options.Enabled = options.Items.Count != 0;
                add.Enabled = options.Enabled && records.Length < capacity;
                addAdvanced.Enabled = records.Length < capacity;
                summary.Text = ui.Text("現有 ") + records.Length.ToString("N0") + ui.Text(" 筆")
                    + ui.Text("　｜　常用效果 ") + options.Items.Count + ui.Text(" 種　｜　")
                    + (scope.Offset < 0 ? ui.Text("格式容量 ") : ui.Text("新增上限 ")) + capacity.ToString("N0") + ui.Text(" 筆")
                    + Environment.NewLine + String.Join(ui.English ? " · " : "　｜　",
                        ItemDescriptionNumbers.InventoryFlags(ItemBytes.U32(Data, 0x18)).Select(ui.Text));
                ShowSelection();
            }

            private string RowLabel(byte[] record)
            {
                if (ui.English)
                {
                    var option = EquipmentEffectOptions.Read(record);
                    if (option != null)
                        return ui.Text(option.Label) + ": " + option.FormatAmount(option.ReadAmount(record));
                    return ui.EffectSummary(gameId, resources, record);
                }
                ushort code = (ushort)ItemBytes.U16(record, 0);
                string label = EffectSemantics.Describe(gameId, record, code == 206, resources);
                if (code == 206) return label;
                var info = EffectOpcodeCatalog.Find(gameId, code);
                string settings = info != null && label == info.Name
                    ? EffectEditorFields.Settings(gameId, resources, record, true) : null;
                string reference = EffectEditorReferences.Details(gameId, resources, code, record, true);
                return String.Join("　｜　", new[] { label, settings, reference }.Where(text => !String.IsNullOrWhiteSpace(text)));
            }

            private void EditUsage()
            {
                if (Scope == null || Scope.Offset < 0) return;
                Data = EditAbilityUsage(this, Data, Scope.Offset, ui.Text("能力使用設定 · ") + Scope.Label,ui);
            }

            private void ShowSelection()
            {
                int selected = effects.SelectedIndex;
                bool editable = selected >= 0;
                EquipmentEffectOption option = editable ? EquipmentEffectOptions.Read(records[selected]) : null;
                SetAmount(currentAmount, option, option == null ? 0 : option.ReadAmount(records[selected]));
                selectionHint.Text = selected < 0 ? "" : effects.SelectedItem.ToString();
                currentAmount.Visible = option != null;
                update.Enabled = option != null;
                fields.Enabled = remove.Enabled = editable;
                replace.Enabled = editable && options.SelectedItem != null;
            }

            private static void SetAmount(EditNumber control, EquipmentEffectOption option, int value)
            {
                control.Minimum = Int32.MinValue;
                control.Maximum = Int32.MaxValue;
                control.Minimum = option == null ? 0 : option.Minimum;
                control.Maximum = option == null ? 0 : option.Maximum;
                control.Value = Math.Max(control.Minimum, Math.Min(control.Maximum, value));
                control.Enabled = option != null;
            }

            private void AddEffect()
            {
                var option = options.SelectedItem as EquipmentEffectOption;
                if (option == null || records.Length >= capacity) return;
                try
                {
                    addAmount.Commit();
                    Write(records.Concat(new[] { option.Create((int)addAmount.Value) }), records.Length);
                }
                catch (Exception ex) { ReportError(ex); }
            }

            private void AddAdvanced()
            {
                if (Scope == null || records.Length >= capacity) return;
                bool equipped = Scope.Offset < 0;
                var effect = new byte[EquipmentEffects.RecordSize];
                effect[2]=(byte)(equipped ? 1 : 2);
                effect[0x0c]=(byte)(equipped ? 2 : 1);
                effect[0x12]=100;
                try
                {
                    using (var dialog=new ItemEffectFieldsDialog(Font,effect,gameId,equipped,resources,adding:true,language:ui))
                        if(dialog.ShowDialog(this)==DialogResult.OK)
                            Write(records.Concat(new[]{dialog.Data}),records.Length);
                }
                catch(Exception ex) { ReportError(ex); }
            }

            private void UpdateEffect()
            {
                int selected = effects.SelectedIndex;
                if (selected < 0) return;
                var option = EquipmentEffectOptions.Read(records[selected]);
                if (option == null) return;
                try
                {
                    currentAmount.Commit();
                    byte[] updated = option.WriteAmount(records[selected], (int)currentAmount.Value);
                    Write(records.Select((record, index) => index == selected ? updated : record), selected);
                }
                catch (Exception ex) { ReportError(ex); }
            }

            private void ReplaceEffect()
            {
                int selected = effects.SelectedIndex;
                var option = options.SelectedItem as EquipmentEffectOption;
                if (selected < 0 || option == null) return;
                try
                {
                    addAmount.Commit();
                    byte[] updated = option.Create((int)addAmount.Value);
                    Write(records.Select((record, index) => index == selected ? updated : record), selected);
                }
                catch (Exception ex) { ReportError(ex); }
            }

            private void EditFields()
            {
                int selected = effects.SelectedIndex;
                if (selected < 0) return;
                try
                {
                    using (var dialog = new ItemEffectFieldsDialog(Font, records[selected],gameId,Scope.Offset < 0,resources,language:ui))
                    {
                        if (dialog.ShowDialog(this) == DialogResult.OK)
                            Write(records.Select((record, index) => index == selected ? dialog.Data : record), selected);
                    }
                }
                catch (Exception ex) { ReportError(ex); }
            }

            private void RemoveEffect()
            {
                int selected = effects.SelectedIndex;
                if (selected < 0) return;
                try { Write(records.Where((record, index) => index != selected), selected); }
                catch (Exception ex) { ReportError(ex); }
            }

            private void Write(IEnumerable<byte[]> updated, int selection)
            {
                Data = EquipmentEffects.Write(Data, updated, Scope.Offset);
                ReadScope(selection, false);
            }

            private void ReportError(Exception ex)
            {
                MessageBox.Show(this, ui.Message(ex.Message), ui.Text("無法修改效果"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
