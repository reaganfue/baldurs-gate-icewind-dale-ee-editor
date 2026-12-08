using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal sealed class SkillHoverTip : IDisposable
    {
        private const int HoverDelayMs = 450;
        private readonly Form owner;
        private readonly ListBox equipped;
        private readonly ComboBox[] templates;
        private readonly Func<object, string> describe;
        private readonly Timer timer = new Timer { Interval = 65 };
        private readonly HoverWindow tip;
        private object hovered;
        private int enteredAt;

        internal SkillHoverTip(Form owner, ListBox equipped, ComboBox templates, Func<object, string> describe)
            : this(owner, equipped, describe, templates)
        {
        }

        internal SkillHoverTip(Form owner, ListBox equipped, Func<object, string> describe, params ComboBox[] templates)
        {
            this.owner = owner;
            this.equipped = equipped;
            this.templates = templates;
            this.describe = describe;
            tip = new HoverWindow(owner.Font);
            timer.Tick += OnTick;
            owner.Shown += OnShown;
            owner.Deactivate += OnSelectionChanged;
            owner.VisibleChanged += OnSelectionChanged;
            foreach (ComboBox combo in templates)
            {
                combo.DropDown += OnSelectionChanged;
                combo.DropDownClosed += OnSelectionChanged;
            }
            owner.Disposed += OnOwnerDisposed;
        }

        private void OnShown(object sender, EventArgs args)
        {
            timer.Start();
        }

        internal void Reset()
        {
            hovered = null;
            tip.HideTip();
        }

        private void OnSelectionChanged(object sender, EventArgs args)
        {
            Reset();
        }

        private void OnTick(object sender, EventArgs args)
        {
            if (!owner.Visible || Form.ActiveForm != owner)
            {
                Reset();
                return;
            }

            Point pointer = Cursor.Position;
            Rectangle anchor;
            object entry = FindEntry(pointer, out anchor);
            if (!ReferenceEquals(entry, hovered))
            {
                Reset();
                hovered = entry;
                enteredAt = Environment.TickCount;
                return;
            }
            if (entry != null && !tip.IsShowing && unchecked(Environment.TickCount - enteredAt) >= HoverDelayMs)
            {
                string description = describe(entry);
                tip.ShowText(owner, description ?? "這項技能沒有可用的遊戲說明。", anchor, pointer);
            }
        }

        private object FindEntry(Point pointer, out Rectangle anchor)
        {
            foreach (ComboBox combo in templates)
            {
                if (!combo.IsHandleCreated || !combo.DroppedDown) continue;
                int index;
                return TryGetDropDownItem(combo, pointer, out anchor, out index) ? combo.Items[index] : null;
            }

            foreach (ComboBox combo in templates)
            {
                if (!combo.Enabled || !combo.Visible) continue;
                anchor = combo.RectangleToScreen(combo.ClientRectangle);
                if (anchor.Contains(pointer)) return combo.SelectedItem;
            }
            anchor = Rectangle.Empty;

            var point = equipped.PointToClient(pointer);
            if (equipped.ClientRectangle.Contains(point))
            {
                int index = equipped.IndexFromPoint(point);
                if (index >= 0 && index < equipped.Items.Count && equipped.GetItemRectangle(index).Contains(point))
                {
                    anchor = equipped.RectangleToScreen(equipped.GetItemRectangle(index));
                    return equipped.Items[index];
                }
            }
            return null;
        }

        private static bool TryGetDropDownItem(ComboBox combo, Point cursor, out Rectangle anchor, out int index)
        {
            anchor = Rectangle.Empty;
            index = -1;
            var info = new ComboBoxInfo { Size = Marshal.SizeOf(typeof(ComboBoxInfo)) };
            NativeRect client, popup;
            if (!GetComboBoxInfo(combo.Handle, ref info) || info.List == IntPtr.Zero || !GetWindowRect(info.List, out popup)
                || !GetClientRect(info.List, out client) || !ScreenToClient(info.List, ref cursor)
                || !client.Bounds.Contains(cursor) || combo.ItemHeight <= 0)
                return false;

            // DropDownList uses fixed-height rows and a native list window.
            int top = SendMessage(combo.Handle, 0x015b, IntPtr.Zero, IntPtr.Zero).ToInt32(); // CB_GETTOPINDEX
            index = top + cursor.Y / combo.ItemHeight;
            anchor = popup.Bounds;
            return top >= 0 && index < combo.Items.Count;
        }

        private void OnOwnerDisposed(object sender, EventArgs args) { Dispose(); }

        public void Dispose()
        {
            owner.Shown -= OnShown;
            owner.Deactivate -= OnSelectionChanged;
            owner.VisibleChanged -= OnSelectionChanged;
            owner.Disposed -= OnOwnerDisposed;
            foreach (ComboBox combo in templates)
            {
                combo.DropDown -= OnSelectionChanged;
                combo.DropDownClosed -= OnSelectionChanged;
            }
            timer.Dispose();
            tip.Dispose();
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRect
        {
            public int Left, Top, Right, Bottom;
            internal Rectangle Bounds { get { return Rectangle.FromLTRB(Left, Top, Right, Bottom); } }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct ComboBoxInfo
        {
            public int Size;
            public NativeRect ItemRect, ButtonRect;
            public uint ButtonState;
            public IntPtr Combo, Edit, List;
        }

        [DllImport("user32.dll")]
        private static extern bool GetComboBoxInfo(IntPtr window, ref ComboBoxInfo info);
        [DllImport("user32.dll")]
        private static extern bool GetClientRect(IntPtr window, out NativeRect rect);
        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr window, out NativeRect rect);
        [DllImport("user32.dll")]
        private static extern bool ScreenToClient(IntPtr window, ref Point point);
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr first, IntPtr second);
        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr window);
        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr window, IntPtr insertAfter, int x, int y, int width, int height, uint flags);
        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr window, int command);

        private sealed class HoverWindow : Form
        {
            private const TextFormatFlags TextFlags = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;
            private string description = "";
            internal bool IsShowing { get { return IsHandleCreated && IsWindowVisible(Handle); } }

            internal HoverWindow(Font font)
            {
                Font = font;
                AccessibleName = "技能說明";
                BackColor = SystemColors.Info;
                ForeColor = SystemColors.InfoText;
                Padding = new Padding(10, 7, 10, 7);
                FormBorderStyle = FormBorderStyle.FixedSingle;
                ControlBox = MinimizeBox = MaximizeBox = ShowInTaskbar = false;
                StartPosition = FormStartPosition.Manual;
                DoubleBuffered = true;
            }

            protected override bool ShowWithoutActivation { get { return true; } }
            protected override CreateParams CreateParams
            {
                get
                {
                    CreateParams result = base.CreateParams;
                    result.ExStyle |= 0x08000080; // WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW
                    return result;
                }
            }

            protected override void WndProc(ref Message message)
            {
                if (message.Msg == 0x0084) message.Result = new IntPtr(-1); // WM_NCHITTEST → HTTRANSPARENT.
                else base.WndProc(ref message);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                var area = new Rectangle(Padding.Left, Padding.Top,
                    ClientSize.Width - Padding.Horizontal, ClientSize.Height - Padding.Vertical);
                TextRenderer.DrawText(e.Graphics, description, Font, area, ForeColor, TextFlags);
            }

            internal void HideTip()
            {
                if (IsShowing) ShowWindow(Handle, 0); // SW_HIDE.
            }

            internal void ShowText(Form owner, string value, Rectangle anchor, Point pointer)
            {
                Rectangle bounds = Screen.GetWorkingArea(pointer);
                int contentWidth = Math.Min(455, bounds.Width - Padding.Horizontal - 18);
                var size = TextRenderer.MeasureText(value, Font, new Size(contentWidth, 0), TextFlags);
                description = AccessibleDescription = value;
                ClientSize = new Size(Math.Min(contentWidth, size.Width + 3) + Padding.Horizontal,
                    Math.Min(bounds.Height - 34, size.Height + Padding.Vertical + 4));

                const int gap = 9;
                int x = anchor.Right + gap;
                int y = pointer.Y + 12;
                if (x + Width > bounds.Right)
                    x = anchor.Left - Width - gap;
                if (x < bounds.Left)
                {
                    x = pointer.X + 14;
                    y = anchor.Bottom + gap;
                    if (y + Height > bounds.Bottom)
                        y = anchor.Top - Height - gap;
                    if (y < bounds.Top)
                        y = pointer.Y >= bounds.Top + Height + gap ? pointer.Y - Height - gap : pointer.Y + 18;
                }
                x = Math.Max(bounds.Left, Math.Min(x, bounds.Right - Width));
                y = Math.Max(bounds.Top, Math.Min(y, bounds.Bottom - Height));
                if (Owner == null) Owner = owner;
                // Keeping the native combo popup open requires a strictly nonactivating show.
                SetWindowPos(Handle, new IntPtr(-1), x, y, Width, Height, 0x0050); // HWND_TOPMOST, SWP_SHOWWINDOW | SWP_NOACTIVATE.
                Invalidate();
            }
        }
    }
}
