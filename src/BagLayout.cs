using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal static class BagLayout
    {
        internal static ComboBox Choices(string name)
        {
            return new ComboBox { AccessibleName=name, Dock=DockStyle.Fill, DropDownStyle=ComboBoxStyle.DropDownList };
        }
        internal static NumericUpDown Number(string name, int minimum, int maximum)
        {
            var input=new NumericUpDown { AccessibleName=name, Minimum=minimum, Maximum=maximum };
            ReferenceUi.StyleNumber(input);
            return input;
        }
        internal static Button ActionButton(string text, Action action, bool emphasis=false)
        {
            var b=ReferenceUi.Button(text,text,emphasis);
            b.Click+=delegate { action(); };
            return b;
        }
        internal static DataGridView Grid(string name,string[] headers,int[] widths)
        {
            var grid=new DataGridView { AccessibleName=name, Dock=DockStyle.Fill, ReadOnly=true,
                AllowUserToAddRows=false,AllowUserToDeleteRows=false,AllowUserToResizeRows=false,
                RowHeadersVisible=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=false,
                AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=Color.White,
                BorderStyle=BorderStyle.FixedSingle,GridColor=Color.FromArgb(224,218,215) };
            grid.DefaultCellStyle.SelectionBackColor=Color.FromArgb(93,61,93); grid.DefaultCellStyle.SelectionForeColor=Color.White;
            grid.AlternatingRowsDefaultCellStyle.BackColor=ReferenceUi.Paper; grid.RowTemplate.Height=28;
            for (int i=0;i<headers.Length;i++)
                grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText=headers[i],FillWeight=widths[i],
                    SortMode=DataGridViewColumnSortMode.NotSortable });
            return grid;
        }
        internal static int MaximumAdd(this Inventory inventory,ItemInfo item)
        {
            if(inventory==null || !Inventory.CanAdd(item))return 0;
            int limit=Math.Max(1,Math.Min(65535,item.StackLimit));
            int spaces=Math.Min(inventory.FreeSpaces,65535-inventory.Entries.Count);
            long count=(long)spaces*limit;
            if(limit>1)
                foreach(var e in inventory.Entries)
                    if(e.InSingleBackpackSlot && e.Expiration==0 && e.Flags==1 && e.Charge1>0 && e.Charge1<limit &&
                       e.Charge2==item.Charges2 && e.Charge3==item.Charges3 &&
                       String.Equals(e.Code,item.Code,StringComparison.OrdinalIgnoreCase))
                        count+=limit-e.Charge1;
            return (int)Math.Min(65535L,count);
        }
    }

    internal sealed class BagActorSelector
    {
        internal readonly ComboBox Control;
        ComboBox source;
        bool copying;
        internal BagActorSelector(string name)
        {
            Control=BagLayout.Choices(name); Control.Enabled=false;
            Control.SelectedIndexChanged+=delegate
            {
                if(!copying && source!=null && Control.SelectedIndex>=0 && Control.SelectedIndex<source.Items.Count)
                    source.SelectedIndex=Control.SelectedIndex;
            };
        }
        internal void Bind(ComboBox master) { source=master; Refresh(); }
        internal void Refresh()
        {
            if(source==null) return;
            copying=true; Control.BeginUpdate();
            try
            {
                if(!Control.Items.Cast<object>().SequenceEqual(source.Items.Cast<object>()))
                {
                    Control.Items.Clear();
                    Control.Items.AddRange(source.Items.Cast<object>().ToArray());
                }
                Control.SelectedIndex=source.SelectedIndex;
                Control.Enabled=source.SelectedIndex>=0;
            }
            finally { Control.EndUpdate(); copying=false; }
        }
    }
}
