using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal sealed class EffectValueChoice
    {
        internal readonly long Value;
        internal readonly string Label, Help;
        private readonly bool showValue;

        internal EffectValueChoice(long value, string label, string help = null, bool showValue = false)
        {
            Value = value;
            Label = label;
            Help = help;
            this.showValue = showValue;
        }

        public override string ToString()
        {
            return showValue ? Label + "  [#" + Value.ToString(CultureInfo.InvariantCulture) + "]" : Label;
        }

        internal EffectValueChoice Localize(UiLanguage ui)
        {
            if (!ui.English) return this;
            return new EffectValueChoice(Value, ui.EffectOption(this), ui.Text(Help), showValue);
        }
    }

    internal sealed partial class ItemDesignEditor
    {
        // Keep unused bytes, including stock padding after the first NUL in a resource name.
        internal sealed class ItemEffectFieldsDialog : Form
        {
            private static readonly EffectValueChoice[] Targets = ChoicesFromNames(
                "無", "自身", "投射物命中目標", "隊伍", "所有人", "隊伍以外所有人",
                "施放者的群組", "目標的群組", "自身以外所有人", "原始施放者");
            private static readonly EffectValueChoice[] TimingModes = ChoicesFromNames(
                "立即限時（秒）", "立即永久", "穿戴期間", "延遲後限時（秒）", "延遲後永久（秒）",
                "延遲後在穿戴期間生效（秒）", "到時後限時（刻度）", "到時後永久（刻度）",
                "到時後在穿戴期間生效（刻度）", "立即永久（死亡後保留）", "立即限時（刻度）");
            private static readonly string[] DispelNames =
            {
                "自然效果（不可驅散、忽略魔抗）", "可驅散且受魔抗影響",
                "不可驅散、忽略魔抗", "可驅散並忽略魔抗"
            };
            private static readonly int[] SaveBits = { 1, 2, 4, 8, 16, 1024, 2048 };
            private static readonly string[] SaveNames =
            {
                "法術", "吐息", "麻痺／毒素／死亡", "魔杖", "石化／變形", "略過主要目標", "略過次要目標"
            };
            private const string GenericParameterHelp = "欄位用途依所選的效果而異。";

            private sealed class EffectDraft
            {
                internal long[] Values;
                internal string Resource;
                internal Dictionary<uint, long> CreatureSelections;
            }

            private readonly byte[] original;
            private readonly string gameId;
            private readonly ResourceCatalog resources;
            private readonly Dictionary<ushort, EffectDraft> drafts = new Dictionary<ushort, EffectDraft>();
            private readonly TableLayoutPanel grid = Table(4);
            private readonly List<Action<byte[], bool>> writeFields = new List<Action<byte[], bool>>();
            private readonly TextBox resource = new TextBox { Dock = DockStyle.Fill, MaxLength = 8, AccessibleName = "引用資源" };
            private readonly TextBox search = new TextBox { Dock = DockStyle.Fill, AccessibleName = "搜尋效果代碼或名稱" };
            private readonly TextBox preview = new TextBox { Dock = DockStyle.Fill, BackColor = Color.White,
                Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, AccessibleName = "效果功能說明" };
            private readonly ComboBox opcode = Choices("效果類型");
            private readonly CheckBox advanced = new CheckBox { Text = "顯示進階欄位", Dock = DockStyle.Fill };
            private readonly Button chooseResource = new Button { Text = "選擇…", Dock = DockStyle.Right, Width = 72 };
            private readonly Label resourceCaption;
            private readonly EditNumber[] parameterNumbers = new EditNumber[3];
            private readonly ComboBox[] parameterMenus = new ComboBox[3];
            private readonly Label[] parameterCaptions = new Label[3];
            private readonly Panel[] parameterPanels = new Panel[3];
            private readonly Button[] parameterPickers = new Button[3];
            private readonly bool[] parameterHasMenu = new bool[3];
            private readonly EffectParameterInfo[] parameterInfo = new EffectParameterInfo[3];
            private readonly Label help = Caption("");
            private readonly IReadOnlyList<EffectOpcodeInfo> catalog;
            private readonly string initialResource;
            private readonly bool adding;
            private bool ready, changing;
            private ushort currentOpcode;
            private uint currentMode, currentSpecial;
            private ushort? directSearchMatch;
            private Dictionary<uint, long> creatureSelections = new Dictionary<uint, long>();
            internal byte[] Data { get; private set; }

            readonly UiLanguage ui;
            internal ItemEffectFieldsDialog(Font font, byte[] effect, string gameId, bool equipped,
                ResourceCatalog resources, bool adding = false,UiLanguage language=null)
            {
                ui=language ?? new UiLanguage();
                original = effect;
                this.gameId = gameId;
                this.resources = resources;
                this.adding = adding;
                currentOpcode = (ushort)ItemBytes.U16(effect, 0);
                catalog = EffectOpcodeCatalog.Choices(gameId);
                Text = adding ? "新增效果" : "編輯效果";
                Font = font;
                StartPosition = FormStartPosition.CenterParent;
                ClientSize = new Size(818, 468);
                MinimumSize = new Size(756, 475);
                BackColor = Color.White;
                ShowInTaskbar = MaximizeBox = MinimizeBox = false;
                grid.Padding = new Padding(12, 8, 12, 8);
                grid.RowCount = 14;
                for (int i = 0; i < 2; i++)
                {
                    grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 128));
                    grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
                }
                for (int i = 0; i < 7; i++) grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
                for (int i = 7; i <= 10; i++) grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 0));
                grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
                grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
                grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));

                grid.Controls.Add(Caption("搜尋效果"), 0, 0);
                grid.Controls.Add(search, 1, 0);
                grid.SetColumnSpan(search, 3);
                SetHelp(search, "輸入名稱、英文關鍵字或代碼，再選擇效果類型。");

                PutField(0, "效果類型", opcode, "選擇效果類型後，下方會顯示對應的選項與數值。");
                opcode.DropDownWidth = 438;
                FillOpcodes(currentOpcode);
                opcode.SelectedIndexChanged += delegate
                {
                    if (ready && !changing && OpcodeValue != currentOpcode) ChangeOpcode();
                };
                search.TextChanged += delegate { FillOpcodes(OpcodeValue); };
                search.PreviewKeyDown += delegate(object sender, PreviewKeyDownEventArgs e)
                {
                    if (e.KeyCode == Keys.Enter && !String.IsNullOrWhiteSpace(search.Text)) e.IsInputKey = true;
                };
                search.KeyDown += delegate(object sender, KeyEventArgs e)
                {
                    if (e.KeyCode != Keys.Down && e.KeyCode != Keys.Enter) return;
                    if (e.KeyCode == Keys.Enter && String.IsNullOrWhiteSpace(search.Text)) return;
                    e.SuppressKeyPress = true;
                    opcode.Focus();
                    if (e.KeyCode == Keys.Enter && directSearchMatch.HasValue)
                        opcode.SelectedItem = opcode.Items.Cast<EffectValueChoice>().First(choice => choice.Value == directSearchMatch.Value);
                    else opcode.DroppedDown = true;
                };
                writeFields.Add(delegate(byte[] result, bool strict) { ItemBytes.PutU16(result, 0, OpcodeValue); });

                AddChoices(1, "效果目標", 2, 1, Targets,
                    equipped ? "整件物品的穿戴特效會送到裝備者。此欄顯示及保留記錄內的目標值。"
                        : "決定施加本效果的對象。武器命中常用「投射物命中目標」，也可指定自身。");
                AddParameter(0, 2);
                AddParameter(1, 3);
                AddChoices(4, "時效模式", 0x0C, 1, TimingModes,
                    "決定何時生效與何時終止。進階刻度模式每秒有 15 刻度。");
                AddNumber(5, "持續／延遲時間", 0x0E, 4, "依時效模式使用秒數或遊戲刻度。");
                AddNumber(6, "機率下界", 0x13, 1, "遊戲擲出 0 至 99，包含兩個界限。下界 0、上界 24 表示 25%。");
                AddNumber(7, "機率上界", 0x12, 1, "原版常用上界 100，涵蓋遊戲的最高擲值 99。");
                AddNumber(10, "骰數／最高等級", 0x1C, 4, "傷害等效果用作骰數，其他效果可能用作目標等級上限。");
                AddNumber(11, "骰面／最低等級", 0x20, 4, "傷害等效果用作骰面，其他效果可能用作目標等級下限。");
                AddChoices(12, "豁免類型旗標", 0x24, 4, SavingChoices(ItemBytes.U32(effect, 0x24)),
                    "選擇可豁免的類型組合。選單保留原有的其他旗標。");
                AddNumber(13, "豁免修正", 0x28, 4, "加到目標的豁免擲骰，可填負值。", true);
                AddNumber(14, "效果威力", 3, 1, "引擎以威力等級判斷部分免疫與反制。");
                AddChoices(15, "驅散／抗性旗標", 0x0D, 1, DispelNames.Select((name, i) =>
                    new EffectValueChoice((effect[0x0D] & ~3) | i, name)),
                    "決定效果能否驅散、是否受魔法抗性影響；選單保留原有的高位元。");
                AddParameter(2, 9);
                initialResource = Encoding.ASCII.GetString(effect, 0x14, 8).Split('\0')[0];
                resource.Text = initialResource;
                var resourceInput = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
                resourceInput.Controls.Add(resource);
                resourceInput.Controls.Add(chooseResource);
                resourceCaption = PutField(8, "引用資源", resourceInput, "");
                SetHelp(resource, "");
                resource.TextChanged += delegate { RefreshPreview(); };
                chooseResource.Click += delegate { ChooseResource(); };
                advanced.CheckedChanged += delegate
                {
                    Height += advanced.Checked ? 136 : -136;
                    SetAdvancedLayout();
                };
                grid.Controls.Add(advanced, 0, 6);
                grid.SetColumnSpan(advanced, 4);

                grid.Controls.Add(Caption("效果預覽"), 0, 11);
                grid.Controls.Add(preview, 1, 11);
                grid.SetColumnSpan(preview, 3);
                help.ForeColor = Muted;
                help.AccessibleName = "目前欄位提示";
                grid.Controls.Add(help, 0, 12);
                grid.SetColumnSpan(help, 4);
                var footer = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false };
                var accept = new Button { Text = adding ? "加入效果" : "確定", Width = 93, Height = 29 };
                var cancel = new Button { Text = "取消", Width = 93, Height = 29, DialogResult = DialogResult.Cancel };
                accept.Click += delegate { AcceptChanges(); };
                footer.Controls.Add(accept);
                footer.Controls.Add(cancel);
                grid.Controls.Add(footer, 0, 13);
                grid.SetColumnSpan(footer, 4);
                Controls.Add(grid);
                ui.BindCaptions(this);
                AcceptButton = accept;
                CancelButton = cancel;
                ActiveControl = adding ? (Control)search : opcode;

                ready = true;
                LoadDraft(adding ? NewDraft(currentOpcode) : CaptureDraft());
                SetAdvancedLayout();
                ShowHelp(adding ? (Control)search : opcode);
                RefreshPreview();
            }

            private bool UsesCreatureAmountRow
            {
                get { return currentOpcode == 179 || currentOpcode == 344; }
            }

            private ushort OpcodeValue
            {
                get
                {
                    var selected = opcode.SelectedItem as EffectValueChoice;
                    return selected == null ? (ushort)ItemBytes.U16(original, 0) : (ushort)selected.Value;
                }
            }

            private static EffectValueChoice[] ChoicesFromNames(params string[] values)
            {
                return values.Select((name, index) => new EffectValueChoice(index, name)).ToArray();
            }

            private IEnumerable<EffectValueChoice> SavingChoices(uint original)
            {
                int mask = SaveBits.Aggregate(0, (combined, bit) => combined | bit);
                uint additional = original & ~(uint)mask;
                for (int option = 0; option < (1 << SaveBits.Length); option++)
                {
                    int flags = 0;
                    var names = new List<string>();
                    for (int i = 0; i < SaveBits.Length; i++)
                    {
                        if ((option & (1 << i)) == 0) continue;
                        flags |= SaveBits[i];
                        names.Add(ui.Text(SaveNames[i]));
                    }
                    string label = names.Count == 0 ? ui.Text("無") : String.Join(ui.English ? " + " : "＋", names);
                    if (additional != 0) label += ui.Text("，保留其他旗標");
                    yield return new EffectValueChoice(additional | (uint)flags, label);
                }
            }

            private void FillOpcodes(ushort previous)
            {
                string query = search.Text.Trim().TrimStart('#');
                ushort exactCode;
                bool searchByCode = UInt16.TryParse(query, NumberStyles.None, CultureInfo.InvariantCulture, out exactCode);
                var options = catalog.Where(info => info.IsSelectable &&
                    (query.Length == 0 || info.Code.ToString(CultureInfo.InvariantCulture).Contains(query) ||
                     (info.Name ?? "").IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                     (ui.Text(info.Name) ?? "").IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                     (info.ReferenceName ?? "").IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                     info.Code == 179 && (query == "指定生物傷害" || query == "對指定生物傷害") ||
                     (query == "指定生物" || query == "對指定生物") && EffectCreaturePresentation.Applies((ushort)info.Code)))
                    .OrderBy(info => !searchByCode || info.Code != exactCode)
                    .ThenBy(info => info.Name, StringComparer.CurrentCulture)
                    .Select(info => new EffectValueChoice(info.Code, ui.Text(info.Name), ui.Text(info.Description),
                        query.Length != 0 && Char.IsDigit(query[0]))).ToList();
                directSearchMatch = searchByCode && options.Any(choice => choice.Value == exactCode) ? (ushort?)exactCode
                    : options.Count == 1 ? (ushort?)options[0].Value : null;
                if (!options.Any(choice => choice.Value == previous))
                {
                    var current = EffectOpcodeCatalog.Find(gameId, previous);
                    options.Add(new EffectValueChoice(previous,
                        current == null ? ui.Text("原有效果（無已知對照）") : ui.Text(current.Name),
                        current == null ? null : ui.Text(current.Description), true));
                }
                changing = true;
                try { FillChoices(opcode, options, previous); }
                finally { changing = false; }
            }

            private void FillChoices(ComboBox input, IEnumerable<EffectValueChoice> choices, long value)
            {
                var rows = choices.ToList();
                var selected = rows.FirstOrDefault(choice => choice.Value == value);
                if (selected == null)
                {
                    selected = new EffectValueChoice(value, ui.Text("原有值（") + value.ToString(CultureInfo.InvariantCulture) + (ui.English ? ")" : "）"),
                        input.AccessibleDescription);
                    rows.Insert(0, selected);
                }
                input.BeginUpdate();
                try
                {
                    input.Items.Clear();
                    input.Items.AddRange(rows.ToArray());
                    input.SelectedItem = selected;
                }
                finally { input.EndUpdate(); }
            }

            private Label PutField(int index, string label, Control input, string explanation)
            {
                int column = (index % 2) * 2;
                int row = index / 2 + 1 + (index >= 10 ? 1 : 0);
                var caption = Caption(label);
                caption.AutoEllipsis = true;
                grid.Controls.Add(caption, column, row);
                grid.Controls.Add(input, column + 1, row);
                SetHelp(input, explanation);
                return caption;
            }

            private void SetHelp(Control input, string explanation)
            {
                input.AccessibleDescription = ui.Text(explanation);
                input.Enter += delegate { ShowHelp(input); };
            }

            private void ShowHelp(Control input)
            {
                var menu = input as ComboBox;
                var choice = menu == null ? null : menu.SelectedItem as EffectValueChoice;
                help.Text = choice != null && !String.IsNullOrEmpty(choice.Help) ? choice.Help : input.AccessibleDescription;
            }

            private void AddChoices(int index, string label, int offset, int width,
                IEnumerable<EffectValueChoice> values, string explanation)
            {
                var input = Choices(label);
                input.DropDownWidth = 462;
                input.FormattingEnabled=true;
                input.Format+=delegate(object sender,ListControlConvertEventArgs e) {
                    e.Value=ui.Text(e.ListItem.ToString());
                };
                FillChoices(input, values, ReadOriginal(offset, width, false));
                PutField(index, label, input, explanation);
                input.SelectedIndexChanged += delegate { ShowHelp(input); RefreshPreview(); };
                writeFields.Add(delegate(byte[] result, bool strict)
                {
                    var selected = input.SelectedItem as EffectValueChoice;
                    if (selected != null) Write(result, offset, width, selected.Value);
                });
            }

            private void AddNumber(int index, string label, int offset, int width, string explanation, bool signed = false)
            {
                long maximum = width == 1 ? Byte.MaxValue : width == 2 ? UInt16.MaxValue : (long)UInt32.MaxValue;
                var input = Number(signed ? Int32.MinValue : 0, maximum, label);
                input.IsEnglish = ui.English;
                input.ThousandsSeparator = false;
                input.Value = ReadOriginal(offset, width, signed);
                PutField(index, label, input, explanation);
                input.TextChanged += delegate { RefreshPreview(); };
                input.ValueChanged += delegate { RefreshPreview(); };
                writeFields.Add(delegate(byte[] result, bool strict)
                {
                    Write(result, offset, width, NumberValue(input, strict));
                });
            }

            private void AddParameter(int parameter, int cell)
            {
                int offset = new[] { 4, 8, 0x2c }[parameter];
                string label = new[] { "參數一", "參數二", "特殊欄位" }[parameter];
                var panel = parameterPanels[parameter] = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
                var number = parameterNumbers[parameter] = Number(Int32.MinValue, UInt32.MaxValue, label);
                number.IsEnglish = ui.English;
                number.Value = ReadOriginal(offset, 4, parameter < 2);
                number.ThousandsSeparator = false;
                var menu = parameterMenus[parameter] = Choices(label + "選單");
                menu.DropDownStyle = ComboBoxStyle.DropDown;
                menu.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
                menu.AutoCompleteSource = AutoCompleteSource.ListItems;
                menu.DropDownWidth = 462;
                menu.Visible = false;
                var pick = parameterPickers[parameter] = new Button { Text = "選擇…", Dock = DockStyle.Right,
                    Width = 72, AccessibleName = "從遊戲文字選擇", Visible = false };
                pick.Click += delegate { ChooseParameter(parameter); };
                panel.Controls.Add(number);
                panel.Controls.Add(menu);
                panel.Controls.Add(pick);
                parameterCaptions[parameter] = PutField(cell, label, panel, GenericParameterHelp);
                SetHelp(number, GenericParameterHelp);
                SetHelp(menu, GenericParameterHelp);
                number.TextChanged += delegate { ParameterChanged(parameter); };
                number.ValueChanged += delegate { ParameterChanged(parameter); };
                menu.TextChanged += delegate { ParameterChanged(parameter); };
                menu.SelectedIndexChanged += delegate { if (!changing) ShowHelp(menu); ParameterChanged(parameter); };
                writeFields.Add(delegate(byte[] result, bool strict)
                {
                    Write(result, offset, 4, ParameterValue(parameter, strict));
                });
            }

            private void ChangeOpcode()
            {
                drafts[currentOpcode] = CaptureDraft();
                currentOpcode = OpcodeValue;
                EffectDraft draft;
                if (!drafts.TryGetValue(currentOpcode, out draft)) draft = NewDraft(currentOpcode);
                LoadDraft(draft);
                ShowHelp(opcode);
                RefreshPreview();
            }

            private EffectDraft CaptureDraft()
            {
                return new EffectDraft { Resource = resource.Text,
                    Values = Enumerable.Range(0, parameterNumbers.Length).Select(i => ParameterValue(i, false)).ToArray(),
                    CreatureSelections = creatureSelections };
            }

            private EffectDraft NewDraft(ushort code)
            {
                var values = new long[parameterNumbers.Length];
                values[1] = SuggestedValue(ParameterInfo(code, 1, 0, 0));
                values[0] = SuggestedValue(ParameterInfo(code, 0, unchecked((uint)values[1]), 0));
                values[2] = SuggestedValue(ParameterInfo(code, 2, unchecked((uint)values[1]), 0));
                return new EffectDraft { Values = values, Resource = "",
                    CreatureSelections = new Dictionary<uint, long>() };
            }

            private static long SuggestedValue(EffectParameterInfo field)
            {
                if (field == null) return 0;
                return field.SuggestedValue ?? 0;
            }

            private EffectParameterInfo ParameterInfo(ushort code, int index, uint mode, uint? special = null)
            {
                return EffectEditorFields.Find(gameId, resources, code, index + 1, mode,
                    special ?? currentSpecial);
            }

            private void LoadDraft(EffectDraft draft)
            {
                changing = true;
                grid.SuspendLayout();
                try
                {
                    creatureSelections = draft.CreatureSelections;
                    currentMode = unchecked((uint)draft.Values[1]);
                    currentSpecial = unchecked((uint)draft.Values[2]);
                    PlaceParameter(1, UsesCreatureAmountRow ? 5 : 2);
                    PlaceParameter(2, UsesCreatureAmountRow ? 2 : 5);
                    for (int i = 0; i < draft.Values.Length; i++) ConfigureParameter(i, draft.Values[i]);
                    resource.Text = draft.Resource;
                    ConfigureResource();
                }
                finally
                {
                    grid.ResumeLayout();
                    changing = false;
                }
            }

            private void PlaceParameter(int index, int row)
            {
                // Move the controls without changing which ITM field each control reads and writes.
                grid.SetRow(parameterCaptions[index], row);
                grid.SetRow(parameterPanels[index], row);
            }

            private void ParameterChanged(int index)
            {
                if (!ready || changing) return;
                uint mode = unchecked((uint)ParameterValue(1, false));
                if (index == 2)
                {
                    uint special = unchecked((uint)ParameterValue(2, false));
                    if (currentOpcode == 328 && special != currentSpecial)
                    {
                        currentSpecial = special;
                        changing = true;
                        try { ConfigureParameter(1, ParameterValue(1, false)); }
                        finally { changing = false; }
                    }
                    currentSpecial = special;
                }
                if (index == 1 && mode != currentMode)
                {
                    changing = true;
                    try
                    {
                        long value = ParameterValue(0, false);
                        if (EffectParameterCatalog.CreatureUsesSelector(currentOpcode) ||
                            EffectCreatureConditions.Applies(currentOpcode))
                        {
                            creatureSelections[currentMode] = value;
                            long previousValue;
                            if (creatureSelections.TryGetValue(mode, out previousValue)) value = previousValue;
                            else
                            {
                                var next = ParameterInfo(currentOpcode, 0, mode);
                                if (next == null || !next.IsUnused) value = SuggestedValue(next);
                            }
                        }
                        currentMode = mode;
                        ConfigureParameter(0, value);
                        ConfigureParameter(2, ParameterValue(2, false));
                        ConfigureResource();
                    }
                    finally { changing = false; }
                }
                RefreshPreview();
            }

            private void ConfigureParameter(int index, long value)
            {
                var menu = parameterMenus[index];
                var number = parameterNumbers[index];
                var field = parameterInfo[index] = ParameterInfo(currentOpcode, index, currentMode);
                var options = field != null ? field.Choices :
                    index < 2 ? EffectSemantics.ParameterChoices(gameId, currentOpcode, index + 1) : null;
                var known = options == null ? null :
                    options.FirstOrDefault(option => unchecked((uint)option.Value) == unchecked((uint)value));
                if (known != null) value = known.Value;
                else if (field != null && field.DisplayUnsigned) value = unchecked((uint)value);
                else if (field != null && field.Maximum <= Int32.MaxValue) value = unchecked((int)value);
                bool useMenu = options != null && options.Length != 0;
                string name = field != null ? field.Label : index == 2 ? "特殊欄位" :
                    EffectSemantics.ParameterLabel(currentOpcode, index + 1);
                string description = field != null ? field.Help : index == 2 ? GenericParameterHelp :
                    EffectSemantics.ParameterHelp(currentOpcode, index + 1);
                name = ui.EffectFieldName(name);
                parameterCaptions[index].Text = UsesCreatureAmountRow && index != 1
                    ? index == 0 ? ui.Text("參數一（生物）") : currentOpcode == 179 ? ui.Text("參數二（傷害）") : ui.Text("參數二（附魔）")
                    : name;
                menu.AccessibleName = number.AccessibleName = name;
                menu.AccessibleDescription = number.AccessibleDescription = ui.EffectHint(description);
                number.Minimum = Int32.MinValue;
                number.Maximum = UInt32.MaxValue;
                number.Minimum = Math.Min(value, field == null ? (index == 2 ? 0 : Int32.MinValue) : field.Minimum);
                number.Maximum = Math.Max(value, field == null ? (long)UInt32.MaxValue : field.Maximum);
                number.Value = value;
                if (useMenu) FillChoices(menu, options.Select(choice => choice.Localize(ui)), value);
                parameterHasMenu[index] = useMenu;
                menu.Visible = useMenu;
                number.Visible = !useMenu;
                var picker = parameterPickers[index];
                bool parameterPicker = useMenu && HasParameterPicker(index);
                picker.AccessibleName = parameterPicker ? (ui.English ? "Search " : "搜尋") + name : ui.Text("從遊戲文字選擇");
                picker.Visible = parameterPicker || resources != null && field != null && field.IsStringReference && !useMenu;
                SetParameterVisibility(index);
            }

            private void SetParameterVisibility(int index)
            {
                var field = parameterInfo[index];
                bool show = advanced.Checked || (field != null ? !field.IsUnused : index < 2);
                parameterPanels[index].Visible = parameterCaptions[index].Visible = show;
            }

            private void SetAdvancedLayout()
            {
                bool show = advanced.Checked;
                grid.SuspendLayout();
                try
                {
                    for (int row = 7; row <= 10; row++) grid.RowStyles[row].Height = show ? 34 : 0;
                    foreach (Control control in grid.Controls)
                        if (grid.GetRow(control) >= 7 && grid.GetRow(control) <= 10) control.Visible = show;
                    for (int i = 0; i < parameterNumbers.Length; i++) SetParameterVisibility(i);
                    ConfigureResource();
                }
                finally { grid.ResumeLayout(); }
                RefreshPreview();
            }

            private void ConfigureResource()
            {
                string kind = EffectEditorReferences.Kind(currentOpcode);
                string resourceType = ui.Text(EffectEditorReferences.KindLabel(kind));
                bool namedPicker = EffectEditorReferences.HasPicker(kind);
                bool scriptName = currentOpcode == 319 && currentMode == 11;
                bool protectedResource = kind == "SOURCE";
                bool pairKey = currentOpcode == 144 || currentOpcode == 279;
                bool variable = currentOpcode == 309;
                resourceCaption.Text = resource.AccessibleName = currentOpcode == 206 ? ui.Text("免疫法術") :
                    protectedResource ? ui.Text("效果來源") : scriptName ? ui.Text("角色腳本名稱") :
                    pairKey ? ui.Text("配對代碼") : variable ? ui.Text("局部變數名稱") :
                    ui.English ? resourceType + " ID" : ui.Text("引用") + resourceType;
                resource.AccessibleDescription = scriptName ? ui.Text("輸入最多八個 ASCII 字元。留空比對玩家建立的角色。") :
                    pairKey ? ui.Text("可留空。停用與恢復按鈕時，可使用同一配對代碼。") :
                    namedPicker ? ui.Text("可按名稱或原始代碼搜尋目前遊戲的") + resourceType + ui.Text("，也可直接輸入代碼。") :
                    ui.Text("最多八個 ASCII 字元。");
                chooseResource.AccessibleName = ui.English ? "Choose " + resourceType + " from game" : "從遊戲" + resourceType + "選擇";
                chooseResource.Visible = resources != null && namedPicker;
                var info = EffectOpcodeCatalog.Find(gameId, currentOpcode);
                bool show = advanced.Checked || kind != null || variable || pairKey || scriptName || protectedResource ||
                    resource.Text.Length != 0 || info == null;
                resourceCaption.Visible = resource.Parent.Visible = show;
                var lowerField = parameterInfo[UsesCreatureAmountRow ? 1 : 2];
                grid.RowStyles[5].Height = show || (lowerField != null && !lowerField.IsUnused) ? 34 : 0;
            }

            private void ChooseResource()
            {
                if (resources == null) return;
                string resourceType = EffectEditorReferences.Kind(currentOpcode);
                var entries = EffectEditorReferences.Choices(gameId, resources, resourceType, currentOpcode == 206, ui).ToArray();
                string kind = ui.Text(EffectEditorReferences.KindLabel(resourceType));
                string prompt = ui.English ? "Search by name or ID" : "搜尋" + kind + "名稱或代碼";
                using (var picker = new EffectReferencePicker(Font, (ui.English ? "Select " : "選擇") + kind, resource.Text,
                    prompt, query => SearchResources(entries, query), ui))
                {
                    if (picker.ShowDialog(this) == DialogResult.OK) resource.Text = picker.SelectedCode;
                }
            }

            private static IEnumerable<KeyValuePair<string,string>> SearchResources(
                IEnumerable<KeyValuePair<string,string>> entries, string query)
            {
                return entries.Where(row => query.Length == 0
                    || row.Key.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                    || row.Value.IndexOf(query, StringComparison.CurrentCultureIgnoreCase) >= 0)
                    .OrderBy(row => !String.Equals(row.Key, query, StringComparison.OrdinalIgnoreCase))
                    .ThenBy(row => row.Value, StringComparer.CurrentCultureIgnoreCase);
            }

            private bool HasParameterPicker(int index)
            {
                return index == 0 && EffectParameterCatalog.CreatureTable(currentOpcode, currentMode) != 0 ||
                    index < 2 && EffectCreatureConditions.Applies(currentOpcode) ||
                    EffectEditorFields.IdentifierTable(currentOpcode, index + 1, currentMode, currentSpecial) != null;
            }

            private void ChooseParameter(int index)
            {
                if (!HasParameterPicker(index) || !parameterHasMenu[index])
                {
                    ChooseString(index);
                    return;
                }

                var menu = parameterMenus[index];
                var entries = menu.Items.Cast<EffectValueChoice>().ToArray();
                var byCode = entries.ToDictionary(entry => entry.Value.ToString(CultureInfo.InvariantCulture));
                string title = (ui.English ? "Select " : "選擇") + parameterCaptions[index].Text;
                using (var picker = new EffectReferencePicker(Font, title, "",
                    ui.Text("輸入繁中名稱、原始名稱或代碼"), query => {
                        var matches = SearchParameterChoices(entries, query);
                        if (!ui.English || query.Length == 0) return matches;
                        var aliases = SearchParameterChoices(parameterInfo[index].Choices, query)
                            .Select(row => byCode[row.Key]);
                        return matches.Concat(SearchParameterChoices(aliases, "")).Distinct();
                    }, ui))
                {
                    if (picker.ShowDialog(this) == DialogResult.OK) menu.SelectedItem = byCode[picker.SelectedCode];
                }
            }

            internal static IEnumerable<KeyValuePair<string, string>> SearchParameterChoices(
                IEnumerable<EffectValueChoice> entries, string query)
            {
                long code;
                bool number = TryParameterCode(query, out code);
                return entries.Where(entry => number ? entry.Value == code : query.Length == 0 ||
                    entry.Label.IndexOf(query, StringComparison.CurrentCultureIgnoreCase) >= 0 ||
                    (entry.Help ?? "").IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                    .OrderByDescending(entry => ExactPickerName(entry, query))
                    .Select(entry => new KeyValuePair<string, string>(entry.Value.ToString(CultureInfo.InvariantCulture),
                        String.IsNullOrEmpty(entry.Help) ? entry.Label : entry.Label + "　｜　" + entry.Help));
            }

            private static bool ExactPickerName(EffectValueChoice entry, string query)
            {
                if (String.Equals(entry.Label, query, StringComparison.CurrentCultureIgnoreCase)) return true;
                if (String.IsNullOrEmpty(entry.Help)) return false;
                return entry.Help.Split(new[] { ' ', '　', '／', '·' }, StringSplitOptions.RemoveEmptyEntries)
                    .Any(part => String.Equals(part, query, StringComparison.OrdinalIgnoreCase));
            }

            private void ChooseString(int index)
            {
                if (resources == null) return;
                long value = ParameterValue(index, false);
                string query = value == 0 || value > Int32.MaxValue ? "" : value.ToString(CultureInfo.InvariantCulture);
                using (var picker = new EffectReferencePicker(Font, ui.Text("選擇遊戲文字"), query,
                    ui.Text("輸入文字編號或至少兩個字搜尋"), text => resources.FindEffectTexts(text, 151)
                        .Select(row => new KeyValuePair<string,string>(row.Key.ToString(CultureInfo.InvariantCulture), row.Value)), ui))
                {
                    if (picker.ShowDialog(this) == DialogResult.OK)
                        parameterNumbers[index].Value = Int32.Parse(picker.SelectedCode, CultureInfo.InvariantCulture);
                }
            }

            private long ParameterValue(int index, bool strict)
            {
                if (!parameterHasMenu[index]) return NumberValue(parameterNumbers[index], strict);
                var menu = parameterMenus[index];
                var selected = menu.SelectedItem as EffectValueChoice;
                if (selected != null && menu.Text == selected.ToString()) return selected.Value;
                var match = menu.Items.Cast<EffectValueChoice>().FirstOrDefault(choice =>
                    String.Equals(choice.ToString(), menu.Text, StringComparison.CurrentCultureIgnoreCase));
                if (match != null) return match.Value;
                long number;
                if (TryParameterCode(menu.Text, out number)) return number;
                if (strict) throw new ArgumentException(ui.English ?
                    "Choose a value for " + parameterCaptions[index].Text + " or enter a valid integer."
                    : "請從「" + parameterCaptions[index].Text + "」選擇項目，或輸入有效的整數。");
                return selected != null ? selected.Value : (long)parameterNumbers[index].Value;
            }

            private static bool TryParameterCode(string text, out long value)
            {
                text = text.Trim().TrimStart('#');
                if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                    return Int64.TryParse(text.Substring(2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out value) &&
                        value >= 0 && value <= UInt32.MaxValue;
                return Int64.TryParse(text, NumberStyles.Integer, CultureInfo.CurrentCulture, out value) &&
                    value >= Int32.MinValue && value <= UInt32.MaxValue;
            }

            private static long NumberValue(EditNumber input, bool strict)
            {
                if (strict)
                {
                    input.Commit();
                    return (long)input.Value;
                }
                long value;
                if (Int64.TryParse(input.Text, NumberStyles.Integer, CultureInfo.CurrentCulture, out value) &&
                    value >= input.Minimum && value <= input.Maximum) return value;
                return (long)input.Value;
            }

            private long ReadOriginal(int offset, int width, bool signed)
            {
                if (width == 1) return original[offset];
                if (width == 2) return ItemBytes.U16(original, offset);
                return signed ? (long)BitConverter.ToInt32(original, offset) : ItemBytes.U32(original, offset);
            }

            private static void Write(byte[] result, int offset, int width, long value)
            {
                if (width == 1) result[offset] = (byte)value;
                else if (width == 2) ItemBytes.PutU16(result, offset, (int)value);
                else ItemBytes.PutU32(result, offset, unchecked((uint)value));
            }

            private byte[] ReadFields(bool strict)
            {
                byte[] result = (byte[])original.Clone();
                foreach (var write in writeFields) write(result, strict);
                if (resource.Text != initialResource)
                {
                    string id = resource.Text.Trim();
                    if (id.Length > 8 || id.Any(c => c < 0x21 || c > 0x7E || c == '/' || c == '\\'))
                    {
                        if (strict) throw new ArgumentException("請填入最多八個可列印的 ASCII 資源代碼字元。");
                    }
                    else
                    {
                        Array.Clear(result, 0x14, 8);
                        Encoding.ASCII.GetBytes(id, 0, id.Length, result, 0x14);
                    }
                }
                return result;
            }

            private void RefreshPreview()
            {
                if (!ready || changing) return;
                var info = EffectOpcodeCatalog.Find(gameId, OpcodeValue);
                Text = (adding ? ui.Text("新增效果") : ui.Text("編輯效果")) + (info == null ? "" : " · " + ui.Text(info.Name));
                byte[] effect = ReadFields(false);
                if (ui.English)
                {
                    preview.Text = ui.EffectPreview(gameId, resources, effect, advanced.Checked)
                        .Replace("\r\n", "\n").Replace("\n", Environment.NewLine);
                    return;
                }
                bool spellImmunity = OpcodeValue == 206;
                string observed = EffectSemantics.Describe(gameId, effect, spellImmunity || info == null, resources);
                if (advanced.Checked) observed += "  [#" + OpcodeValue.ToString(CultureInfo.InvariantCulture) + "]";
                else if (info != null && observed == info.Name) observed = null;
                string reference = spellImmunity ? SpellImmunityReference.Details(gameId, resources, EffectSemantics.Resource(effect)) :
                    EffectEditorReferences.Details(gameId, resources, OpcodeValue, effect, false);
                string guide = EffectParameterGuide.Format(OpcodeValue) ?? EffectParameterGuide.UnknownFields;
                string current = observed == null ? null : "目前設定　" + observed;
                string selection = EffectCreaturePresentation.Selection(resources, OpcodeValue, effect);
                string settings = !spellImmunity && selection == null && info != null
                    ? EffectEditorFields.Settings(gameId, resources, effect, true) : null;
                string configured = String.Join("\n", new[] { current, selection,
                    String.IsNullOrEmpty(settings) ? null : "目前欄位　" + settings }.Where(line => !String.IsNullOrWhiteSpace(line)));
                var sections = new[] { configured, reference, guide };
                string text = String.Join("\n\n", sections.Where(line => !String.IsNullOrWhiteSpace(line)));
                preview.Text = text.Replace("\r\n", "\n").Replace("\n", Environment.NewLine);
            }

            private void AcceptChanges()
            {
                try
                {
                    byte[] result = ReadFields(true);
                    if ((adding || OpcodeValue != ItemBytes.U16(original, 0) || resource.Text != initialResource) &&
                        (EffectParameterCatalog.ResourceKind(OpcodeValue) != null || OpcodeValue == 309 ||
                        OpcodeValue == 318 || OpcodeValue == 324)
                        && String.IsNullOrWhiteSpace(EffectSemantics.Resource(result)))
                        throw new ArgumentException("這項效果需要引用資源。請依功能說明填入資源代碼或變數名稱。");
                    uint mode = ItemBytes.U32(result, 8);
                    if (OpcodeValue == 25 && mode >= 4 &&
                        (adding || ItemBytes.U16(original, 0) != 25 || ItemBytes.U32(original, 8) != mode))
                        throw new ArgumentException("請選擇清單中的毒素作用方式。這個代碼需要使用物品內嵌效果以外的格式。");
                    if ((original[0x12] != result[0x12] || original[0x13] != result[0x13])
                        && (result[0x13] > result[0x12] || result[0x13] > 99 || result[0x12] > 100))
                        throw new ArgumentException("機率下界須介於 0 至 99，上界須介於下界至 100。");
                    if (!result.SequenceEqual(original)) WeaponDamage.UpdateMarkerAfterFieldEdit(original, result);
                    Data = result;
                    DialogResult = DialogResult.OK;
                }
                catch (ArgumentException ex) { ShowFieldError(ex.Message); }
                catch (System.IO.InvalidDataException ex) { ShowFieldError(ex.Message); }
            }

            private void ShowFieldError(string message)
            {
                MessageBox.Show(this, ui.Message(message), ui.Text("請檢查效果參數"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

    }
}
