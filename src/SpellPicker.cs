using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal sealed class SpellPicker : Form
    {
        readonly bool active;
        readonly List<SpellInfo> all;
        readonly TextBox search = new TextBox { Dock = DockStyle.Fill, AccessibleName="搜尋法術名稱或代碼" };
        readonly CheckBox unnamed = new CheckBox { Text = "包含未命名法術", AutoSize = true };
        readonly ListView list = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true,
            HideSelection = false, MultiSelect = false };
        readonly TextBox text = new TextBox { Dock = DockStyle.Fill, ReadOnly = true, Multiline = true,
            ScrollBars = ScrollBars.Vertical, BackColor = SystemColors.Window };
        readonly NumericUpDown number = new NumericUpDown { Width = 74 };
        readonly ComboBox depletion = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 125 };
        readonly Label found = new Label { AutoSize = true, Anchor = AnchorStyles.Left };
        readonly Button ok = new Button { Text = "加入法術", AutoSize = true, DialogResult = DialogResult.OK };
        internal SpellInfo Spell { get { return list.SelectedItems.Count == 0 ? null : list.SelectedItems[0].Tag as SpellInfo; } }
        internal int Chance { get { return (int)number.Value; } }
        internal int Charges { get { return (int)number.Value; } }
        internal ItemMagic.Depletion ChargeMode { get { return (ItemMagic.Depletion)Math.Max(0,depletion.SelectedIndex); } }

        internal SpellPicker(ResourceCatalog catalog, bool active)
        {
            this.active = active;
            Text = active ? "新增物品主動施法" : "新增武器命中施法";
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            BackColor = Color.White;
            MaximizeBox = MinimizeBox = false;
            Font = new Font("Microsoft JhengHei UI",10);
            Size = new Size(820,590); MinimumSize = new Size(640,480);
            all = catalog.Spells.Where(s => ItemMagic.CanUse(s,active)).OrderBy(DisplayTitle,StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(s => s.Code,StringComparer.OrdinalIgnoreCase).ToList();
            var panel = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(10), ColumnCount = 1, RowCount = 4 };
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            panel.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            Controls.Add(panel);
            var filter = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 3, RowCount = 1 };
            filter.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            filter.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            filter.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            filter.Controls.Add(LabelFor("搜尋名稱或代碼"),0,0); filter.Controls.Add(search,1,0); filter.Controls.Add(unnamed,2,0);
            panel.Controls.Add(filter,0,0);
            var split = new TableLayoutPanel { Dock=DockStyle.Fill,ColumnCount=2,RowCount=1 };
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,58)); split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,42));
            split.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            list.Columns.Add("法術",165); list.Columns.Add("代碼",89); list.Columns.Add("施法目標",95);
            split.Controls.Add(list,0,0); split.Controls.Add(text,1,0); panel.Controls.Add(split,0,1);
            var options = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
            panel.Controls.Add(options,0,2);
            number.Minimum = active ? 0 : 1; number.Maximum = active ? 32767 : 100; number.Value = active ? 0 : 100;
            options.Controls.Add(LabelFor(active ? "使用次數（0 為無限）" : "命中時觸發機率（%）"));
            options.Controls.Add(number);
            if (active)
            {
                depletion.Items.AddRange(new object[] {"耗盡後保留","休息後充能","耗盡後消失"});
                depletion.SelectedIndex=0; depletion.Enabled=false;
                options.Controls.Add(depletion);
                number.ValueChanged+=delegate { depletion.Enabled=number.Value>0; };
            }
            var bottom = new TableLayoutPanel { Dock=DockStyle.Fill, AutoSize=true, ColumnCount=3, RowCount=1 };
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize)); bottom.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            bottom.Controls.Add(found,0,0); bottom.Controls.Add(ok,1,0);
            var cancel = new Button { Text="取消", AutoSize=true, DialogResult=DialogResult.Cancel };
            bottom.Controls.Add(cancel,2,0); panel.Controls.Add(bottom,0,3); AcceptButton=ok; CancelButton=cancel;
            search.TextChanged+=delegate { Filter(); }; unnamed.CheckedChanged+=delegate { Filter(); };
            list.SelectedIndexChanged+=delegate { Details(); };
            list.DoubleClick+=delegate { if (Spell != null) { DialogResult=DialogResult.OK; Close(); } };
            Filter();
            Shown+=delegate { search.Focus(); };
        }
        static Label LabelFor(string value)
        {
            return new Label { Text=value, AutoSize=true, Margin=new Padding(3,7,5,4), Anchor=AnchorStyles.Left };
        }
        internal static bool HasTitle(SpellInfo s)
        {
            return s != null && s.HasDisplayName && HasText(s.Name);
        }
        internal static bool HasText(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return false;
            string text = value.Trim();
            return !text.Equals("<NO TEXT>",StringComparison.OrdinalIgnoreCase)
                && !text.Equals("NO TEXT",StringComparison.OrdinalIgnoreCase);
        }
        internal static string DisplayTitle(SpellInfo s) { return HasTitle(s) ? s.Name : s.Code; }
        internal static bool Matches(SpellInfo s, bool allowUnnamed, string query)
        {
            return (allowUnnamed || HasTitle(s)) && (query.Length == 0 ||
                DisplayTitle(s).IndexOf(query,StringComparison.CurrentCultureIgnoreCase) >= 0 ||
                s.Code.IndexOf(query,StringComparison.OrdinalIgnoreCase) >= 0);
        }
        void Filter()
        {
            string q=search.Text.Trim(); list.BeginUpdate();
            try
            {
                list.Items.Clear();
                foreach (SpellInfo s in all)
                {
                    if (!Matches(s,unnamed.Checked,q)) continue;
                    list.Items.Add(new ListViewItem(new[]{DisplayTitle(s),s.Code,
                        ItemMagic.TargetName(s.Target,active)}){Tag=s});
                }
                if(list.Items.Count==1) list.Items[0].Selected=true;
            }
            finally { list.EndUpdate(); }
            found.Text="符合條件的法術："+list.Items.Count;
            Details();
        }
        void Details()
        {
            SpellInfo s=Spell; ok.Enabled=s!=null;
            if (s==null) {text.Text="";return;}
            text.Text=(HasTitle(s) ? s.Name+"　" : "")+s.Code+Environment.NewLine+
                ItemMagic.TargetName(s.Target,active)+"　法術等級 "+s.Level+Environment.NewLine+Environment.NewLine+
                DescriptionText(s);
        }
        internal static bool HasDescription(SpellInfo spell) { return spell != null && HasText(spell.Description); }
        internal static string DescriptionText(SpellInfo spell)
        {
            return HasDescription(spell) ? spell.Description.Replace("\r\n","\n").Replace('\r','\n').Replace("\n",Environment.NewLine)
                : "遊戲資源未提供敘述。";
        }
    }
}
