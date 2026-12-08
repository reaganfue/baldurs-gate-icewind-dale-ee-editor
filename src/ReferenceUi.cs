using System.Drawing;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal static class ReferenceUi
    {
        internal static readonly Color Ink = Color.FromArgb(38, 34, 43);
        internal static readonly Color Muted = Color.FromArgb(89, 77, 88);
        internal static readonly Color Plum = Color.FromArgb(53, 36, 55);
        internal static readonly Color Paper = Color.FromArgb(250, 247, 241);
        internal static readonly Color Gold = Color.FromArgb(223, 187, 126);
        private static readonly Color Unavailable = Color.FromArgb(225, 218, 223);

        internal static TableLayoutPanel Table(int columns = 1)
        {
            return new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = columns, Margin = Padding.Empty };
        }
        internal static Label Caption(string text)
        {
            return new Label { Text = text, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
        }
        internal static Button Button(string text, string name, bool emphasis = false)
        {
            var button = new Button { Text = text, Name = name, AccessibleName = text };
            StyleButton(button, emphasis);
            return button;
        }
        internal static void StyleButton(Button button, bool emphasis = false)
        {
            button.Dock = DockStyle.Fill;
            button.Margin = new Padding(3, 0, 3, 4);
            if (!emphasis) return;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.UseVisualStyleBackColor = false;
            button.ForeColor = Color.White;
            button.BackColor = button.Enabled ? Plum : Unavailable;
            button.EnabledChanged += delegate { button.BackColor = button.Enabled ? Plum : Unavailable; };
        }
        internal static void StyleNumber(NumericUpDown field)
        {
            field.TextAlign = HorizontalAlignment.Right;
            field.ThousandsSeparator = true;
            field.Dock = DockStyle.Fill;
            field.Margin = new Padding(4, 6, 4, 0);
        }
    }
}
