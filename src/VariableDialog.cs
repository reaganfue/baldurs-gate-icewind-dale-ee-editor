using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal sealed class VariableDialog : Form
    {
        internal Action<string,int> ApplyValue;
        internal string VariableName { get; private set; }

        internal VariableDialog(WorldEntry entry, Font font,UiLanguage language=null)
        {
            var ui=language ?? new UiLanguage();
            bool adding = entry == null;
            Text = adding ? "新增全域變數" : "調整全域變數";
            Name = "VariableDialog";
            Font = font;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(475,245);
            Padding = new Padding(14);
            var body = ReferenceUi.Table(2);
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,95));
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            foreach (int h in new[] { 35, 35, 42, 67, 38 }) body.RowStyles.Add(new RowStyle(SizeType.Absolute,h));
            var name = new TextBox { Name = "VariableName", Dock = DockStyle.Fill, AccessibleName = "變數代碼",
                Text = adding ? "" : entry.Name, ReadOnly = !adding, TabStop = adding };
            var value = new TextBox { Name = "VariableValue", Dock = DockStyle.Fill, AccessibleName = "新值",
                Text = adding || !entry.Value.HasValue ? "" : WorldEntry.Format(entry.Value) };
            var warning = ReferenceUi.Caption("");
            warning.ForeColor = Color.Firebrick;
            var instructions = ReferenceUi.Caption(adding ?
                "請輸入 1 至 32 個可列印的 ASCII 字元。新名稱轉為大寫，數值須為整數。" :
                ui.English ? "Draft: "+ui.Text(WorldEntry.Format(entry.Value))+". Only this variable changes. Check related story conditions." :
                "草稿現值 " + WorldEntry.Format(entry.Value) + "。只改這筆全域變數，請核對相關劇情條件。");
            var buttons = ReferenceUi.Table(2);
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,55));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,45));
            var apply = ReferenceUi.Button("更新草稿","ApplyVariable",true);
            var cancel = ReferenceUi.Button("取消","CancelVariable");
            cancel.DialogResult = DialogResult.Cancel;
            apply.Click += delegate {
                int number;
                if (!Int32.TryParse(value.Text,NumberStyles.Integer,CultureInfo.InvariantCulture,out number))
                {
                    warning.Text = ui.Text("請輸入 −2147483648 至 2147483647 之間的整數。");
                    value.Focus();
                    return;
                }
                if (adding && System.Linq.Enumerable.Any(name.Text,c => c < 32 || c > 126))
                {
                    warning.Text = ui.Text("名稱只接受可列印的 ASCII 字元。");
                    return;
                }
                VariableName = adding || entry.Local == null ? name.Text.ToUpperInvariant() : name.Text;
                try { ApplyValue(VariableName,number); }
                catch (InvalidOperationException ex) { warning.Text = ui.Message(ex.Message); return; }
                DialogResult = DialogResult.OK;
            };
            buttons.Controls.Add(apply,0,0);
            buttons.Controls.Add(cancel,1,0);
            body.Controls.Add(ReferenceUi.Caption("變數代碼"),0,0);
            body.Controls.Add(name,1,0);
            body.Controls.Add(ReferenceUi.Caption("新值"),0,1);
            body.Controls.Add(value,1,1);
            body.Controls.Add(instructions,0,2);
            body.SetColumnSpan(instructions,2);
            body.Controls.Add(warning,0,3);
            body.SetColumnSpan(warning,2);
            body.Controls.Add(buttons,1,4);
            Controls.Add(body);
            ui.BindCaptions(this);
            AcceptButton = apply;
            CancelButton = cancel;
            ActiveControl = adding ? name : value;
        }
    }
}
