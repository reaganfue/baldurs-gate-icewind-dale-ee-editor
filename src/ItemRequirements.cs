using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal static class ItemRequirements
    {
        // ITM V1, BG:EE / BG2:EE / IWD:EE. Each set bit excludes its group.
        // Multiclass combinations have their own bits. Several single classes share bits.
        internal sealed class Group
        {
            internal readonly string Label;
            internal readonly uint Mask;
            internal Group(string label, int bit) { Label = label; Mask = 1u << bit; }
            public override string ToString() { return Label; }
        }
        internal static readonly Group[] Classes = {
            new Group("戰士",11), new Group("牧師",7), new Group("法師、術士",18), new Group("盜賊",22),
            new Group("吟遊詩人",6), new Group("聖武士",20), new Group("遊俠",21), new Group("武僧",29),
            new Group("德魯伊、薩滿",30)
        };
        internal static readonly Group[] Multiclasses = {
            new Group("戰士／法師",13), new Group("戰士／盜賊",17), new Group("戰士／牧師",14),
            new Group("戰士／德魯伊",12), new Group("戰士／法師／盜賊",16), new Group("戰士／法師／牧師",15),
            new Group("牧師／法師",8), new Group("牧師／盜賊",9), new Group("牧師／遊俠",10), new Group("法師／盜賊",19)
        };
        internal static readonly Group[] Alignments = {
            new Group("守序",4), new Group("中立（秩序軸）",5), new Group("混亂",0),
            new Group("善良",2), new Group("中立（善惡軸）",3), new Group("邪惡",1)
        };
        private sealed class Proficiency
        {
            internal readonly byte Code;
            internal readonly string Label;
            internal Proficiency(byte code, string label) { Code = code; Label = label; }
            public override string ToString() { return Label + "  [" + Code + "]"; }
        }
        private static readonly Proficiency[] WeaponTypes = {
            new Proficiency(0,"無"), new Proficiency(89,"手半劍"), new Proficiency(90,"長劍"),
            new Proficiency(91,"短劍"), new Proficiency(92,"斧"), new Proficiency(93,"雙手劍"),
            new Proficiency(94,"武士刀"), new Proficiency(95,"彎刀／脇差／忍者刀"), new Proficiency(96,"匕首"),
            new Proficiency(97,"戰錘"), new Proficiency(98,"矛"), new Proficiency(99,"戟"),
            new Proficiency(100,"連枷／晨星錘"), new Proficiency(101,"釘頭錘"), new Proficiency(102,"長棍"),
            new Proficiency(103,"弩"), new Proficiency(104,"長弓"), new Proficiency(105,"短弓"),
            new Proficiency(106,"飛鏢"), new Proficiency(107,"投石索"), new Proficiency(115,"棍棒"),
            new Proficiency(111,"雙手武器風格"), new Proficiency(112,"劍盾風格"),
            new Proficiency(113,"單手武器風格"), new Proficiency(114,"雙武器風格")
        };
        private static readonly uint Managed = Classes.Concat(Multiclasses).Concat(Alignments)
            .Aggregate(0u, (bits, group) => bits | group.Mask);

        private sealed class MinimumStat
        {
            internal readonly string Label;
            internal readonly int Offset, Maximum;

            internal MinimumStat(string label, int offset, bool word = false)
            {
                Label = label;
                Offset = offset;
                Maximum = word ? UInt16.MaxValue : Byte.MaxValue;
            }

            internal int Read(byte[] data)
            {
                return Maximum == Byte.MaxValue ? data[Offset] : ItemBytes.U16(data, Offset);
            }

            internal void Write(byte[] data, int value)
            {
                if (value < 0 || value > Maximum)
                    throw new InvalidDataException("最低" + Label + "超出可儲存的範圍。");
                if (Maximum == Byte.MaxValue) data[Offset] = (byte)value;
                else ItemBytes.PutU16(data, Offset, value);
            }
        }

        private static readonly MinimumStat ExceptionalStrength = new MinimumStat("卓越力量", 0x28);
        // The five byte fields alternate with kit exclusions or weapon proficiency.
        private static readonly MinimumStat[] Minimums =
        {
            new MinimumStat("等級", 0x24, word: true), new MinimumStat("力量", 0x26, word: true),
            ExceptionalStrength, new MinimumStat("敏捷", 0x2c), new MinimumStat("體質", 0x30),
            new MinimumStat("智力", 0x2a), new MinimumStat("智慧", 0x2e), new MinimumStat("魅力", 0x32, word: true)
        };

        internal static byte[] Apply(byte[] source, uint excluded, byte proficiency, int[] minimums = null)
        {
            ValidateHeader(source);
            if (proficiency != source[0x31] && !WeaponTypes.Any(p => p.Code == proficiency))
                throw new InvalidDataException("未知的武器專擅代碼只能保留原值。");
            if (minimums != null && minimums.Length != Minimums.Length)
                throw new InvalidDataException("使用條件欄位數量不符。");
            var bytes = (byte[])source.Clone();
            uint stored = ItemBytes.U32(source, 0x1e);
            ItemBytes.PutU32(bytes, 0x1e, (stored & ~Managed) | (excluded & Managed));
            bytes[0x31] = proficiency;
            if (minimums != null)
                for (int i = 0; i < minimums.Length; i++) Minimums[i].Write(bytes, minimums[i]);
            return bytes;
        }

        internal static void ValidateHeader(byte[] data)
        {
            if (data == null || data.Length < 114 || System.Text.Encoding.ASCII.GetString(data,0,8) != "ITM V1  ")
                throw new InvalidDataException("物品不是支援的 ITM V1 格式。");
        }

        internal static string DescribeProficiency(byte[] data, UiLanguage language=null)
        {
            var ui=language ?? new UiLanguage();
            int code = data[0x31];
            var proficiency = WeaponTypes.FirstOrDefault(p => p.Code == code);
            return proficiency == null ? ui.Text("代碼 ") + code.ToString(CultureInfo.InvariantCulture) : ui.Text(proficiency.Label);
        }

        internal static string DescribeMinimums(byte[] data, UiLanguage language=null)
        {
            var ui=language ?? new UiLanguage();
            var values = new List<string>();
            foreach (var stat in Minimums)
            {
                int value = stat.Read(data);
                if (value != 0)
                    values.Add(ui.Text(stat.Label) + " " + value.ToString(CultureInfo.InvariantCulture) +
                        (stat == ExceptionalStrength ? "%" : ""));
            }
            return values.Count == 0 ? ui.Text("無") : String.Join(ui.English ? ", " : "、", values);
        }

        internal static string Summary(byte[] data, UiLanguage language=null)
        {
            var ui=language ?? new UiLanguage();
            uint flags=BitConverter.ToUInt32(data,0x1E);
            Func<IEnumerable<Group>,string> names=groups=>{
                var all=groups.ToArray();
                var allow=all.Where(g=>(flags & g.Mask)==0).Select(g=>ui.Text(g.Label)).ToArray();
                return allow.Length==all.Length ? ui.Text("全部") : allow.Length==0 ? ui.Text("無") : String.Join(ui.English ? ", " : "、",allow);
            };
            return ui.Text("使用條件 ") + DescribeMinimums(data,ui) + ui.Text("　｜　專擅 ") + DescribeProficiency(data,ui)
                + ui.Text("　｜　職業 ") + names(Classes.Concat(Multiclasses)) + ui.Text("　｜　陣營 ") + names(Alignments);
        }
        internal static bool Edit(IWin32Window owner, ItemDesign design, string gameId,UiLanguage language=null)
        {
            var ui=language ?? new UiLanguage();
            if (design == null || design.Game != gameId || (gameId != "BGEE" && gameId != "BG2EE" && gameId != "IWDEE"))
                throw new InvalidDataException(ui.Text("請選擇目前遊戲的物品設計。"));
            design.Inspect();
            uint original=BitConverter.ToUInt32(design.Data,0x1E);
            var ctrl=owner as Control;
            using (var dialog=new Form {Text=ui.Text("使用條件與專擅 · ")+design.Name, Font=ctrl==null?Control.DefaultFont:ctrl.Font,
                BackColor=Color.White, ClientSize=new Size(640,480), MinimumSize=new Size(540,440),
                StartPosition=FormStartPosition.CenterParent, MaximizeBox=false, MinimizeBox=false, ShowInTaskbar=false})
            using (var hints = new ToolTip())
            {
                var body=new TableLayoutPanel {Dock=DockStyle.Fill,ColumnCount=2,RowCount=7,Padding=new Padding(14)};
                for (int k=0;k<2;k++) body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
                foreach(int h in new[]{30,128,30,26,0,36,38}) body.RowStyles.Add(new RowStyle(h==0?SizeType.Percent:SizeType.Absolute,h==0?100:h));
                Func<string,Label> label=t=>new Label {Text=t,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft};
                var minimumHeading = label(ui.Text("最低使用條件（0 表示無門檻）"));
                body.Controls.Add(minimumHeading, 0, 0);
                body.SetColumnSpan(minimumHeading, 2);
                var fields = new TableLayoutPanel { Dock=DockStyle.Fill, ColumnCount=4, RowCount=4, Margin=Padding.Empty };
                foreach (int width in new[] {28, 22, 28, 22}) fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, width));
                for (int row = 0; row < 4; row++) fields.RowStyles.Add(new RowStyle(SizeType.Percent, 25));
                var minimumInputs = new NumericUpDown[Minimums.Length];
                for (int i = 0; i < Minimums.Length; i++)
                {
                    var stat = Minimums[i];
                    int value = stat.Read(design.Data);
                    string title = ui.Text("最低") + ui.Text(stat.Label);
                    minimumInputs[i] = new NumericUpDown { Dock=DockStyle.Fill, AccessibleName=title,
                        Maximum=stat == ExceptionalStrength ? Math.Max(100, value) : stat.Maximum,
                        Value=value, TextAlign=HorizontalAlignment.Right };
                    int column = (i % 2) * 2;
                    fields.Controls.Add(label(title), column, i / 2);
                    fields.Controls.Add(minimumInputs[i], column + 1, i / 2);
                    if (stat == ExceptionalStrength)
                        hints.SetToolTip(minimumInputs[i], ui.Text("依卓越力量百分位檢查，100 表示 18/00。"));
                }
                body.Controls.Add(fields, 0, 1);
                body.SetColumnSpan(fields, 2);
                var note=label(ui.Text("勾選允許使用的職業與陣營。陣營的倫理與道德兩項都須符合。"));
                body.Controls.Add(note,0,2);body.SetColumnSpan(note,2);
                var sets=new[]{Classes.Concat(Multiclasses).ToArray(),Alignments};
                var lists=new CheckedListBox[2];
                for(int k=0;k<2;k++)
                {
                    string title=k==0?ui.Text("允許的職業"):ui.Text("允許的陣營");
                    body.Controls.Add(label(title),k,3);
                    lists[k]=new CheckedListBox{AccessibleName=title,CheckOnClick=true,Dock=DockStyle.Fill};
                    lists[k].FormattingEnabled=true;
                    lists[k].Format+=delegate(object sender,ListControlConvertEventArgs e){ e.Value=ui.Text(((Group)e.ListItem).Label); };
                    foreach (Group g in sets[k]) lists[k].Items.Add(g,(original & g.Mask)==0);
                    body.Controls.Add(lists[k],k,4);
                }
                var proficiencies = new ComboBox {Name="proficiency",AccessibleName=ui.Text("武器專擅"),Dock=DockStyle.Fill,DropDownStyle=ComboBoxStyle.DropDownList};
                proficiencies.FormattingEnabled=true;
                proficiencies.Format+=delegate(object sender,ListControlConvertEventArgs e){var p=(Proficiency)e.ListItem;e.Value=ui.Text(p.Label)+"  ["+p.Code+"]";};
                proficiencies.Items.AddRange(WeaponTypes);
                var current=WeaponTypes.FirstOrDefault(x=>x.Code==design.Data[0x31]);
                if(current==null){current=new Proficiency(design.Data[0x31],ui.Text("原有專擅代碼"));proficiencies.Items.Add(current);}
                proficiencies.SelectedItem=current;
                body.Controls.Add(label(ui.Text("武器專擅")),0,5);body.Controls.Add(proficiencies,1,5);
                var cancel=new Button{Text=ui.Text("取消"),Dock=DockStyle.Fill,DialogResult=DialogResult.Cancel};
                var ok=new Button{Text=ui.Text("確認變更"),Dock=DockStyle.Fill,DialogResult=DialogResult.OK,BackColor=Color.FromArgb(53,36,55),
                    FlatStyle=FlatStyle.Flat,ForeColor=Color.White};
                body.Controls.Add(cancel,0,6);body.Controls.Add(ok,1,6);
                dialog.Controls.Add(body);dialog.AcceptButton=ok;dialog.CancelButton=cancel;
                if(dialog.ShowDialog(owner)!=DialogResult.OK) return false;
                uint excluded=0;
                foreach (var list in lists)
                    for(int i=0;i<list.Items.Count;i++)
                        if(!list.GetItemChecked(i)) excluded|=((Group)list.Items[i]).Mask;
                byte[] updated=Apply(design.Data,excluded,((Proficiency)proficiencies.SelectedItem).Code,
                    minimumInputs.Select(input => (int)input.Value).ToArray());
                if(updated.SequenceEqual(design.Data)) return false;
                design.Data=updated;
                return true;
            }
        }
    }
}
