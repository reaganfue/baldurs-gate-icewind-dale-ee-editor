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

        internal EffectValueChoice(long value, string label, string help = null)
        {
            Value = value;
            Label = label;
            Help = help;
        }

        public override string ToString()
        {
            return Value.ToString(CultureInfo.InvariantCulture) + " · " + Label;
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
            private static readonly HashSet<ushort> RequiredResources = new HashSet<ushort>
            {
                111, 122, 146, 148, 171, 177, 206, 248, 249, 272, 309
            };
            private static readonly string GenericParameterHelp = "用途依效果代碼而異。請參照此效果的功能說明。";

            private readonly byte[] original;
            private readonly string gameId;
            private readonly TableLayoutPanel grid = Table(4);
            private readonly List<Action<byte[], bool>> writeFields = new List<Action<byte[], bool>>();
            private readonly TextBox resource = new TextBox { Dock = DockStyle.Fill, MaxLength = 8, AccessibleName = "引用資源" };
            private readonly TextBox search = new TextBox { Dock = DockStyle.Fill, AccessibleName = "搜尋效果代碼或名稱" };
            private readonly TextBox preview = new TextBox { Dock = DockStyle.Fill, BackColor = Color.White,
                Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, AccessibleName = "效果功能說明" };
            private readonly ComboBox opcode = Choices("效果代碼");
            private readonly EditNumber[] parameterNumbers = new EditNumber[2];
            private readonly ComboBox[] parameterMenus = new ComboBox[2];
            private readonly Label[] parameterCaptions = new Label[2];
            private readonly bool[] parameterHasMenu = new bool[2];
            private readonly Label help = Caption("");
            private readonly IReadOnlyList<EffectOpcodeInfo> catalog;
            private readonly string initialResource;
            private bool ready, changing;
            internal byte[] Data { get; private set; }

            internal ItemEffectFieldsDialog(Font font, byte[] effect, string gameId = null, bool equipped = false)
            {
                original = effect;
                this.gameId = gameId;
                catalog = EffectOpcodeCatalog.Choices(gameId);
                Text = "效果參數";
                Font = font;
                StartPosition = FormStartPosition.CenterParent;
                ClientSize = new Size(768, 526);
                MinimumSize = new Size(720, 548);
                BackColor = Color.White;
                ShowInTaskbar = MaximizeBox = MinimizeBox = false;
                grid.Padding = new Padding(12, 8, 12, 8);
                grid.RowCount = 12;
                for (int i = 0; i < 2; i++)
                {
                    grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 138));
                    grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
                }
                for (int i = 0; i < 9; i++) grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 33));
                grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
                grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
                grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));

                grid.Controls.Add(Caption("搜尋效果"), 0, 0);
                grid.Controls.Add(search, 1, 0);
                grid.SetColumnSpan(search, 3);
                SetHelp(search, "輸入名稱、英文關鍵字或代碼，再從「效果代碼」下拉選擇。");

                PutField(0, "效果代碼", opcode, "選擇效果代碼可預覽用途及欄位意義。");
                opcode.DropDownWidth = 438;
                FillOpcodes((ushort)ItemBytes.U16(effect, 0));
                opcode.SelectedIndexChanged += delegate
                {
                    if (!ready || changing) return;
                    RefreshParameters();
                    RefreshPreview();
                };
                search.TextChanged += delegate { FillOpcodes(OpcodeValue); };
                writeFields.Add(delegate(byte[] result, bool strict) { ItemBytes.PutU16(result, 0, OpcodeValue); });

                AddChoices(1, "效果目標", 2, 1, Targets,
                    equipped ? "整件物品的穿戴特效會送到裝備者。此欄顯示及保留記錄內的目標值。"
                        : "決定施加本效果的對象。武器命中常用「投射物命中目標」，也可指定自身。");
                AddParameter(0);
                AddParameter(1);
                AddChoices(4, "時效模式", 0x0C, 1, TimingModes,
                    "決定何時生效與何時終止。進階刻度模式每秒有 15 刻度。");
                AddNumber(5, "持續／延遲時間", 0x0E, 4, "依時效模式使用秒數或遊戲刻度。");
                AddNumber(6, "機率下界", 0x13, 1, "遊戲擲出 0 至 99，包含兩個界限。下界 0、上界 24 表示 25%。");
                AddNumber(7, "機率上界", 0x12, 1, "原版常用上界 100，涵蓋遊戲的最高擲值 99。");
                AddNumber(8, "骰數／最高等級", 0x1C, 4, "傷害等效果用作骰數，其他效果可能用作目標等級上限。");
                AddNumber(9, "骰面／最低等級", 0x20, 4, "傷害等效果用作骰面，其他效果可能用作目標等級下限。");
                AddChoices(10, "豁免類型旗標", 0x24, 4, SavingChoices(ItemBytes.U32(effect, 0x24)),
                    "選擇可豁免的類型組合。選單保留原有的其他旗標。");
                AddNumber(11, "豁免修正", 0x28, 4, "加到目標的豁免擲骰，可填負值。", true);
                AddNumber(12, "效果威力", 3, 1, "引擎以威力等級判斷部分免疫與反制。");
                AddChoices(13, "驅散／抗性旗標", 0x0D, 1, DispelNames.Select((name, i) =>
                    new EffectValueChoice((effect[0x0D] & ~3) | i, name)),
                    "決定效果能否驅散、是否受魔法抗性影響；選單保留原有的高位元。");
                AddNumber(14, "特殊欄位", 0x2C, 4, "用途依效果及遊戲版本而異。");
                initialResource = Encoding.ASCII.GetString(effect, 0x14, 8).Split('\0')[0];
                resource.Text = initialResource;
                PutField(15, "引用資源", resource, "用途依效果而定，例如法術代碼或區域變數名稱。最長八個 ASCII 字元。");
                resource.TextChanged += delegate { RefreshPreview(); };

                grid.Controls.Add(Caption("效果功能"), 0, 9);
                grid.Controls.Add(preview, 1, 9);
                grid.SetColumnSpan(preview, 3);
                help.ForeColor = Muted;
                grid.Controls.Add(help, 0, 10);
                grid.SetColumnSpan(help, 4);
                var footer = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false };
                var accept = new Button { Text = "確定", Width = 93, Height = 29 };
                var cancel = new Button { Text = "取消", Width = 93, Height = 29, DialogResult = DialogResult.Cancel };
                accept.Click += delegate { AcceptChanges(); };
                footer.Controls.Add(accept);
                footer.Controls.Add(cancel);
                grid.Controls.Add(footer, 0, 11);
                grid.SetColumnSpan(footer, 4);
                Controls.Add(grid);
                AcceptButton = accept;
                CancelButton = cancel;
                ActiveControl = opcode;

                ready = true;
                RefreshParameters();
                RefreshPreview();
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

            private static IEnumerable<EffectValueChoice> SavingChoices(uint original)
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
                        names.Add(SaveNames[i]);
                    }
                    string label = names.Count == 0 ? "無" : String.Join("＋", names);
                    if (additional != 0) label += "，保留其他旗標";
                    yield return new EffectValueChoice(additional | (uint)flags, label);
                }
            }

            private void FillOpcodes(ushort previous)
            {
                string query = search.Text.Trim().TrimStart('#');
                var options = catalog.Where(info => info.IsSelectable &&
                    (query.Length == 0 || info.Code.ToString(CultureInfo.InvariantCulture).Contains(query) ||
                     (info.Name ?? "").IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                     (info.ReferenceName ?? "").IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0))
                    .Select(info => new EffectValueChoice(info.Code, info.Name, info.Description)).ToList();
                if (!options.Any(choice => choice.Value == previous))
                {
                    var current = EffectOpcodeCatalog.Find(gameId, previous);
                    options.Insert(0, new EffectValueChoice(previous,
                        current == null ? "原有效果（無已知對照）" : current.Name, current == null ? null : current.Description));
                }
                changing = true;
                try { FillChoices(opcode, options, previous); }
                finally { changing = false; }
            }

            private static void FillChoices(ComboBox input, IEnumerable<EffectValueChoice> choices, long value)
            {
                var rows = choices.ToList();
                var selected = rows.FirstOrDefault(choice => choice.Value == value);
                if (selected == null)
                {
                    selected = new EffectValueChoice(value, "原有數值");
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
                int row = index / 2 + 1;
                var caption = Caption(label);
                caption.AutoEllipsis = true;
                grid.Controls.Add(caption, column, row);
                grid.Controls.Add(input, column + 1, row);
                SetHelp(input, explanation);
                return caption;
            }

            private void SetHelp(Control input, string explanation)
            {
                input.AccessibleDescription = explanation;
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

            private void AddParameter(int parameter)
            {
                int offset = parameter == 0 ? 4 : 8;
                string label = parameter == 0 ? "參數一" : "參數二";
                var panel = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
                var number = parameterNumbers[parameter] = Number(Int32.MinValue, UInt32.MaxValue, label);
                number.Value = ReadOriginal(offset, 4, true);
                number.ThousandsSeparator = false;
                var menu = parameterMenus[parameter] = Choices(label + "選單");
                menu.DropDownStyle = ComboBoxStyle.DropDown;
                menu.DropDownWidth = 462;
                menu.Visible = false;
                panel.Controls.Add(number);
                panel.Controls.Add(menu);
                parameterCaptions[parameter] = PutField(2 + parameter, label, panel, GenericParameterHelp);
                SetHelp(number, GenericParameterHelp);
                SetHelp(menu, GenericParameterHelp);
                number.TextChanged += delegate { RefreshPreview(); };
                number.ValueChanged += delegate { RefreshPreview(); };
                menu.TextChanged += delegate { RefreshPreview(); };
                menu.SelectedIndexChanged += delegate { if (!changing) { ShowHelp(menu); RefreshPreview(); } };
                writeFields.Add(delegate(byte[] result, bool strict)
                {
                    Write(result, offset, 4, ParameterValue(parameter, strict));
                });
            }

            private void RefreshParameters()
            {
                changing = true;
                try
                {
                    for (int i = 0; i < 2; i++)
                    {
                        var menu = parameterMenus[i];
                        var number = parameterNumbers[i];
                        long value = ParameterValue(i, false);
                        var options = EffectSemantics.ParameterChoices(gameId, OpcodeValue, i + 1) ?? new EffectValueChoice[0];
                        var known = options.FirstOrDefault(option => unchecked((uint)option.Value) == unchecked((uint)value));
                        if (known != null) value = known.Value;
                        bool useMenu = options.Length != 0;
                        string name = EffectSemantics.ParameterLabel(OpcodeValue, i + 1);
                        string description = EffectSemantics.ParameterHelp(OpcodeValue, i + 1);
                        parameterCaptions[i].Text = String.IsNullOrEmpty(name) ? (i == 0 ? "參數一" : "參數二") : name;
                        menu.AccessibleDescription = number.AccessibleDescription = String.IsNullOrEmpty(description) ? GenericParameterHelp : description;
                        if (useMenu)
                        {
                            FillChoices(menu, options, value);
                            menu.BringToFront();
                        }
                        else
                        {
                            number.Value = value;
                            number.BringToFront();
                        }
                        menu.Visible = useMenu;
                        number.Visible = !useMenu;
                        parameterHasMenu[i] = useMenu;
                    }
                }
                finally { changing = false; }
            }

            private long ParameterValue(int index, bool strict)
            {
                if (!parameterHasMenu[index]) return NumberValue(parameterNumbers[index], strict);
                var menu = parameterMenus[index];
                var selected = menu.SelectedItem as EffectValueChoice;
                if (selected != null && menu.Text == selected.ToString()) return selected.Value;
                long number;
                if (Int64.TryParse(menu.Text, NumberStyles.Integer, CultureInfo.CurrentCulture, out number) &&
                    number >= Int32.MinValue && number <= UInt32.MaxValue) return number;
                if (strict) throw new ArgumentException("請從「" + parameterCaptions[index].Text + "」選擇項目，或輸入有效的整數。");
                return selected != null ? selected.Value : (long)parameterNumbers[index].Value;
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
                Text = "效果參數 · #" + OpcodeValue.ToString(CultureInfo.InvariantCulture) + (info == null ? "" : " " + info.Name);
                string observed = EffectSemantics.Describe(gameId, ReadFields(false));
                string description = info == null ? "此編號沒有已核對的說明。原始值會保留。" : info.Description;
                string text = String.IsNullOrWhiteSpace(description) ? observed : observed + "\n\n" + description;
                preview.Text = text.Replace("\r\n", "\n").Replace("\n", Environment.NewLine);
            }

            private void AcceptChanges()
            {
                try
                {
                    byte[] result = ReadFields(true);
                    if ((OpcodeValue != ItemBytes.U16(original, 0) || resource.Text != initialResource) &&
                        RequiredResources.Contains(OpcodeValue) && String.IsNullOrWhiteSpace(EffectSemantics.Resource(result)))
                        throw new ArgumentException("這項效果需要引用資源。請依功能說明填入資源代碼或變數名稱。");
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
                MessageBox.Show(this, message, "請檢查效果參數", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
    }
}
