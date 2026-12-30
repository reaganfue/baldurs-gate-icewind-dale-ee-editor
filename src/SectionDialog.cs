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
        readonly TabControl pages=new TabControl {Name="SectionPages",Dock=DockStyle.Fill};
        readonly TabPage responses=new TabPage("腳本動作");
        readonly DataGridView actions=BagLayout.Grid("腳本動作",
            new[]{"回應","變數代碼","可能執行的動作","已存","草稿","同代對照"},new[]{7,24,35,11,11,12});
        readonly Label note=ReferenceUi.Caption(""), hint=ReferenceUi.Caption("");
        readonly Button adjust=ReferenceUi.Button("調整本段條件…","EditSection",true);
        readonly DataGridView list=BagLayout.Grid("同段條件",
            new[]{"變數代碼","判斷內容","已存","草稿","同代對照"},new[]{24,37,13,13,13});
        readonly TextBox detail=new TextBox { Name="SectionDetail",Dock=DockStyle.Fill,Multiline=true,
            ReadOnly=true,ScrollBars=ScrollBars.Vertical,BorderStyle=BorderStyle.None,BackColor=ReferenceUi.Paper };
        readonly Button open=ReferenceUi.Button("前往選定紀錄","OpenSectionVariable",true),
            right=ReferenceUi.Button("前往右側變數","OpenSectionRight");
        readonly Func<string,WorldEntry> lookup;
        readonly Func<string,StoryRule> findRule;
        readonly WorldReference focus;
        readonly ReferenceSection[] sections;
        bool binding;
        internal string SelectedName { get; private set; }

        readonly UiLanguage ui;
        internal SectionDialog(Font font,ReferenceSection[] sections,WorldReference focus,
            Func<string,WorldEntry> lookup,string slot,string comparison,
            Func<string,StoryRule> findRule,Func<Form,ReferenceSection,StoryRule,string> edit,UiLanguage language=null)
        {
            ui=language ?? new UiLanguage();
            this.lookup=lookup;
            this.findRule=findRule;
            this.sections=sections;
            this.focus=focus;
            Name="SectionDialog";
            Text=ui.Text("同段條件　｜　")+focus.Source;
            Font=font;
            StartPosition=FormStartPosition.CenterParent;
            MinimizeBox=false;
            ClientSize=new Size(964,552);
            MinimumSize=new Size(760,470);
            BackColor=Color.White;
            ForeColor=ReferenceUi.Ink;
            var body=ReferenceUi.Table();
            body.Padding=new Padding(12);
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            foreach(int h in new[]{34,39,0,86,46,36})
                body.RowStyles.Add(h==0 ? new RowStyle(SizeType.Percent,100) : new RowStyle(SizeType.Absolute,h));
            var title=ReferenceUi.Caption("  "+focus.Source+ui.Text("　　　目前槽　")+slot+
                (comparison==null ? "" : ui.Text("　　　同代對照　")+comparison));
            title.AutoEllipsis=true;
            title.BackColor=ReferenceUi.Plum;
            title.ForeColor=Color.White;
            body.Controls.Add(title,0,0);
            var choose=ReferenceUi.Table(2);
            choose.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,155));
            choose.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            choose.Controls.Add(ReferenceUi.Caption(ui.Text("引用位置（共 ")+sections.Length+ui.Text(" 段）")),0,0);
            picker.Name="SectionPicker";
            foreach (var section in sections)
            {
                var others=section.Conditions.Where(c=>c.Instruction!=focus).Select(c=>c.Name)
                    .Distinct(StringComparer.OrdinalIgnoreCase).Take(3);
                picker.Items.Add(ui.Evidence(section.Label)+"　·　"+section.Conditions.Length+ui.Text(" 條判斷　")+String.Join(ui.Text("、"),others));
            }
            choose.Controls.Add(picker,1,0);
            body.Controls.Add(choose,0,1);
            list.Name="SectionList";
            list.Columns[4].Visible=comparison!=null;
            list.DefaultCellStyle.WrapMode=DataGridViewTriState.True;
            list.RowTemplate.MinimumHeight=31;
            list.AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.DisplayedCellsExceptHeaders;
            actions.Name="SectionActions";
            actions.Columns[5].Visible=comparison!=null;
            actions.DefaultCellStyle.WrapMode=DataGridViewTriState.True;
            actions.RowTemplate.MinimumHeight=31;
            actions.AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.DisplayedCellsExceptHeaders;
            var triggers=new TabPage(ui.Text("條件判斷"));
            triggers.Controls.Add(list);
            responses.Controls.Add(actions);
            pages.TabPages.Add(triggers);
            body.Controls.Add(pages,0,2);
            body.Controls.Add(detail,0,3);
            note.ForeColor=ReferenceUi.Muted;
            body.Controls.Add(note,0,4);
            var footer=ReferenceUi.Table(5);
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            foreach(int w in new[]{147,147,152,110}) footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,w));
            hint.AutoEllipsis=true;
            footer.Controls.Add(hint,0,0);
            footer.Controls.Add(open,1,0);
            footer.Controls.Add(right,2,0);
            var back=ReferenceUi.Button(ui.Text("返回引用"),"BackToReferences");
            back.DialogResult=DialogResult.Cancel;
            CancelButton=back;
            footer.Controls.Add(adjust,3,0);
            footer.Controls.Add(back,4,0);
            body.Controls.Add(footer,0,5);
            Controls.Add(body);
            ui.BindCaptions(this);
            ui.BindCaptions(responses); // Attached only when the selected block has actions.
            picker.SelectedIndexChanged+=delegate { Populate(); };
            list.CurrentCellChanged+=delegate { if(!binding) Describe(); };
            actions.CurrentCellChanged+=delegate { if(!binding) Describe(); };
            pages.SelectedIndexChanged+=delegate { if(!binding) Describe(); };
            adjust.Click+=delegate {
                var rule=EditableRule();
                if (rule==null || ViewingActions) return;
                string selected=edit(this,ActiveSection,rule);
                if (selected==null || DialogResult==DialogResult.Cancel) return;
                SelectedName=selected;
                DialogResult=DialogResult.OK;
            };
            open.Click+=delegate { Navigate(false); };
            right.Click+=delegate { Navigate(true); };
            picker.SelectedIndex=0;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && responses.Parent==null) responses.Dispose();
            base.Dispose(disposing);
        }
        internal static string[] Keys(ReferenceSection section)
        {
            return section.Conditions.SelectMany(c=>c.Instruction.IsPair ?
                new[]{c.Instruction.LeftKey,c.Instruction.RightKey} : new[]{c.Name})
                .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        }
        ReferenceSection ActiveSection { get { return sections[picker.SelectedIndex]; } }
        bool ViewingActions { get { return pages.SelectedTab==responses; } }
        StoryRule EditableRule()
        {
            return EditableRule(ActiveSection,Current,findRule);
        }
        internal static StoryRule EditableRule(ReferenceSection section,SectionCondition current,Func<string,StoryRule> findRule)
        {
            var first=current==null ? null : findRule(current.Name);
            if(first!=null && first.EditableChoices.Length>0) return first;
            return Keys(section).Select(findRule).FirstOrDefault(r=>r!=null && r.EditableChoices.Length>0);
        }
        SectionCondition Current { get { return list.CurrentRow==null ? null : list.CurrentRow.Tag as SectionCondition; } }
        void Populate()
        {
            binding=true;
            try
            {
                list.Rows.Clear();
                int selected=0;
                foreach(var condition in ActiveSection.Conditions)
                {
                    var rule=condition.Instruction;
                    var entry=lookup(condition.Name);
                    var result=new ReferenceResult(rule,entry,lookup);
                    var row=list.Rows[list.Rows.Add(entry.Name,ui.Evidence(rule.Expression),ui.Evidence(result.SavedText),ui.Evidence(result.DraftText),ui.Evidence(result.OtherText))];
                    row.Tag=condition;
                    if (rule==focus) selected=row.Index;
                    if (result.Changed) row.Cells[3].Style.BackColor=ReferenceUi.Gold;
                    if (result.Differs) row.Cells[4].Style.BackColor=Color.FromArgb(219,237,249);
                }
                if (list.RowCount>0) list.CurrentCell=list[0,selected];
                actions.Rows.Clear();
                int response=0;
                foreach(var action in ActiveSection.Actions)
                {
                    var entry=lookup(action.Name);
                    var row=actions.Rows[actions.Rows.Add(action.Response,entry.Name,ui.Evidence(action.Instruction.Expression),
                        ui.Text(entry.OriginalText),ui.Text(entry.ValueText),ui.Text(entry.ComparisonText))];
                    row.Tag=action;
                    if (entry.Changed) row.Cells[4].Style.BackColor=ReferenceUi.Gold;
                    if (entry.Differs) row.Cells[5].Style.BackColor=Color.FromArgb(219,237,249);
                    if (action.Instruction==focus) response=row.Index;
                }
                if(actions.RowCount>0)
                {
                    responses.Text=ui.Text("腳本動作（")+actions.RowCount+ui.Text("）");
                    if(!pages.TabPages.Contains(responses)) pages.TabPages.Add(responses);
                    actions.CurrentCell=actions[0,response];
                }
                else if(pages.TabPages.Contains(responses)) pages.TabPages.Remove(responses);
            }
            finally { binding=false; }
            Describe();
        }
        string Values(string key)
        {
            return Values(lookup(key),list.Columns[4].Visible,ui);
        }
        internal static string Values(WorldEntry row,bool compare,UiLanguage ui)
        {
            return row.Name+"　"+ui.Caption(row.Caption)+ui.Text("　　已存 ")+ui.Text(row.OriginalText)+ui.Text("　→　草稿 ")+ui.Text(row.ValueText)+
                (compare ? ui.Text("　　對照 ")+ui.Text(row.ComparisonText) : "")+
                (row.Local!=null && row.Local.ReadOnlyReason!=null ? ui.Text("\r\n目前槽　")+ui.Message(row.Local.ReadOnlyReason) : "")+
                (row.Compared!=null && row.Compared.ReadOnlyReason!=null ? ui.Text("\r\n同代對照　")+ui.Message(row.Compared.ReadOnlyReason) : "");
        }
        void Describe()
        {
            adjust.Visible=right.Visible=!ViewingActions;
            if(ViewingActions)
            {
                var action=actions.CurrentRow==null ? null : actions.CurrentRow.Tag as SectionAction;
                detail.Text=action==null ? "" : Values(action.Name)+ui.Text("\r\n回應 ")+action.Response+"　"+ui.Evidence(action.Instruction.Expression);
                open.Enabled=action!=null;
                open.Text=open.AccessibleName=ui.Text("前往動作變數");
                note.Text=ui.Text("只列出這條腳本規則中可辨識的全域變數寫入。不同回應可能擇一執行，同一回應可多次改動同一變數。\r\n已存及草稿是目前的值。查閱動作不會執行腳本，也不會套用其結果。");
                hint.Text=ui.Text("腳本動作僅供查閱。");
                return;
            }
            adjust.Enabled=EditableRule()!=null;
            hint.Text=adjust.Enabled ? ui.Text("可逐列調整有中文選項的條件。") : ui.Text("本段沒有中文選項，可前往變數查閱。");
            note.Text=ui.Text("只列出同一條件段內可辨識的變數判斷。各列獨立核對，可能另有「或」、持有物品或人物狀態等條件。\r\n")+
                ui.Text("「—」表示無法直接求值。即使每列都符合，也無法保證觸發事件。");
            var row=Current;
            bool pair=row!=null && row.Instruction.IsPair;
            open.Enabled=row!=null;
            open.Text=open.AccessibleName=pair ? ui.Text("前往左側變數") : ui.Text("前往選定紀錄");
            right.Enabled=pair;
            detail.Text=row==null ? "" : pair ? ui.Text("左　")+Values(row.Instruction.LeftKey)+ui.Text("\r\n右　")+Values(row.Instruction.RightKey) :
                Values(row.Name);
        }
        void Navigate(bool toRight)
        {
            if(ViewingActions)
            {
                if(actions.CurrentRow==null || toRight) return;
                SelectedName=lookup(((SectionAction)actions.CurrentRow.Tag).Name).Name;
                DialogResult=DialogResult.OK;
                return;
            }
            var row=Current;
            if (row==null || toRight && !row.Instruction.IsPair) return;
            SelectedName=lookup(toRight ? row.Instruction.RightKey : row.Name).Name;
            DialogResult=DialogResult.OK;
        }
    }
}
