using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace ThreeRealms
{
    // Each occurrence is a separate trigger block. Its individual checks are not an event verdict.
    internal sealed class SectionDialog : Form
    {
        readonly ComboBox picker=BagLayout.Choices("條件段落");
        readonly DataGridView list=BagLayout.Grid("同段條件",
            new[]{"變數代碼","判斷內容","已存","草稿","同代對照"},new[]{24,37,13,13,13});
        readonly TextBox detail=new TextBox { Name="SectionDetail",Dock=DockStyle.Fill,Multiline=true,
            ReadOnly=true,ScrollBars=ScrollBars.Vertical,BorderStyle=BorderStyle.None,BackColor=ReferenceUi.Paper };
        readonly Button open=ReferenceUi.Button("前往選定紀錄","OpenSectionVariable",true),
            right=ReferenceUi.Button("前往右側變數","OpenSectionRight");
        readonly Func<string,WorldEntry> lookup;
        readonly WorldReference focus;
        readonly ReferenceSection[] sections;
        bool binding;
        internal string SelectedName { get; private set; }

        internal SectionDialog(Font font,ReferenceSection[] sections,WorldReference focus,
            Func<string,WorldEntry> lookup,string slot,string comparison)
        {
            this.lookup=lookup;
            this.sections=sections;
            this.focus=focus;
            Name="SectionDialog";
            Text="同段條件　｜　"+focus.Source;
            Font=font;
            StartPosition=FormStartPosition.CenterParent;
            MinimizeBox=false;
            ClientSize=new Size(952,498);
            MinimumSize=new Size(750,425);
            BackColor=Color.White;
            ForeColor=ReferenceUi.Ink;
            var body=ReferenceUi.Table();
            body.Padding=new Padding(12);
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            foreach(int h in new[]{34,39,0,86,46,36})
                body.RowStyles.Add(h==0 ? new RowStyle(SizeType.Percent,100) : new RowStyle(SizeType.Absolute,h));
            var title=ReferenceUi.Caption("  "+focus.Source+"　　　目前槽　"+slot+
                (comparison==null ? "" : "　　　同代對照　"+comparison));
            title.AutoEllipsis=true;
            title.BackColor=ReferenceUi.Plum;
            title.ForeColor=Color.White;
            body.Controls.Add(title,0,0);
            var choose=ReferenceUi.Table(2);
            choose.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,155));
            choose.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            choose.Controls.Add(ReferenceUi.Caption("引用位置（共 "+sections.Length+" 段）"),0,0);
            picker.Name="SectionPicker";
            foreach (var section in sections)
            {
                var others=section.Conditions.Where(c=>c.Instruction!=focus).Select(c=>c.Name)
                    .Distinct(StringComparer.OrdinalIgnoreCase).Take(3);
                picker.Items.Add(section.Label+"　·　"+section.Conditions.Length+" 條判斷　"+String.Join("、",others));
            }
            choose.Controls.Add(picker,1,0);
            body.Controls.Add(choose,0,1);
            list.Name="SectionList";
            list.Columns[4].Visible=comparison!=null;
            list.DefaultCellStyle.WrapMode=DataGridViewTriState.True;
            list.RowTemplate.MinimumHeight=31;
            list.AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.DisplayedCellsExceptHeaders;
            body.Controls.Add(list,0,2);
            body.Controls.Add(detail,0,3);
            var note=ReferenceUi.Caption("只列出同一條件段內可辨識的變數判斷。各列獨立核對，可能另有「或」、持有物品或人物狀態等條件。\r\n"+
                "「—」表示無法直接求值。即使每列都符合，也無法保證觸發事件。");
            note.ForeColor=ReferenceUi.Muted;
            body.Controls.Add(note,0,4);
            var footer=ReferenceUi.Table(4);
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            foreach(int w in new[]{151,151,110}) footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,w));
            footer.Controls.Add(ReferenceUi.Caption("查閱和前往不會更改草稿。"),0,0);
            footer.Controls.Add(open,1,0);
            footer.Controls.Add(right,2,0);
            var back=ReferenceUi.Button("返回引用","BackToReferences");
            back.DialogResult=DialogResult.Cancel;
            CancelButton=back;
            footer.Controls.Add(back,3,0);
            body.Controls.Add(footer,0,5);
            Controls.Add(body);
            picker.SelectedIndexChanged+=delegate { Populate(); };
            list.CurrentCellChanged+=delegate { if(!binding) Describe(); };
            open.Click+=delegate { Navigate(false); };
            right.Click+=delegate { Navigate(true); };
            picker.SelectedIndex=0;
        }

        SectionCondition Current { get { return list.CurrentRow==null ? null : list.CurrentRow.Tag as SectionCondition; } }
        void Populate()
        {
            binding=true;
            try
            {
                list.Rows.Clear();
                int selected=0;
                foreach(var condition in sections[picker.SelectedIndex].Conditions)
                {
                    var rule=condition.Instruction;
                    var entry=lookup(condition.Name);
                    var result=new ReferenceResult(rule,entry,lookup);
                    var row=list.Rows[list.Rows.Add(entry.Name,rule.Expression,result.SavedText,result.DraftText,result.OtherText)];
                    row.Tag=condition;
                    if (rule==focus) selected=row.Index;
                    if (result.Changed) row.Cells[3].Style.BackColor=ReferenceUi.Gold;
                    if (result.Differs) row.Cells[4].Style.BackColor=Color.FromArgb(219,237,249);
                }
                if (list.RowCount>0) list.CurrentCell=list[0,selected];
            }
            finally { binding=false; }
            Describe();
        }
        string Values(string key)
        {
            var row=lookup(key);
            return row.Name+"　"+row.Caption+"　　已存 "+row.OriginalText+"　→　草稿 "+row.ValueText+
                (list.Columns[4].Visible ? "　　對照 "+row.ComparisonText : "")+
                (row.Local!=null && row.Local.ReadOnlyReason!=null ? "\r\n目前槽　"+row.Local.ReadOnlyReason : "")+
                (row.Compared!=null && row.Compared.ReadOnlyReason!=null ? "\r\n同代對照　"+row.Compared.ReadOnlyReason : "");
        }
        void Describe()
        {
            var row=Current;
            bool pair=row!=null && row.Instruction.IsPair;
            open.Enabled=row!=null;
            open.Text=open.AccessibleName=pair ? "前往左側變數" : "前往選定紀錄";
            right.Enabled=pair;
            detail.Text=row==null ? "" : pair ? "左　"+Values(row.Instruction.LeftKey)+"\r\n右　"+Values(row.Instruction.RightKey) :
                Values(row.Name);
        }
        void Navigate(bool toRight)
        {
            var row=Current;
            if (row==null || toRight && !row.Instruction.IsPair) return;
            SelectedName=lookup(toRight ? row.Instruction.RightKey : row.Name).Name;
            DialogResult=DialogResult.OK;
        }
    }
}
