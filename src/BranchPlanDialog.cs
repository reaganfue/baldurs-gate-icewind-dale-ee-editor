using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal sealed class BranchPlanDialog : Form
    {
        readonly ComboBox goals=BagLayout.Choices("選擇要核對的分支");
        readonly DataGridView rows=BagLayout.Grid("分支前置差異",
            new[]{"項目","變數","已存","目前草稿","所需值","調整理由"},new[]{20,21,9,11,9,30});
        readonly Label status=ReferenceUi.Caption(""),source=ReferenceUi.Caption("");
        readonly TextBox detail=new TextBox {Name="PlanDetail",ReadOnly=true,Multiline=true,Dock=DockStyle.Fill,
            ScrollBars=ScrollBars.Vertical,BackColor=ReferenceUi.Paper,ForeColor=ReferenceUi.Ink};
        readonly CheckBox confirm=new CheckBox {Name="PlanConfirm",Dock=DockStyle.Fill};
        readonly Button apply=ReferenceUi.Button("套用至草稿","PlanApply",true);
        readonly SaveSession target;
        readonly Func<bool> current;
        bool cancelled;
        internal ComparisonBatch Applied { get; private set; }
        internal string SelectedName { get; private set; }
        BranchPlan Goal { get { return goals.SelectedItem as BranchPlan; } }

        readonly UiLanguage ui;
        internal BranchPlanDialog(Font font,QuestFlow flow,QuestStep step,WorldReferences index,SaveSession target,
            string slot,Func<string,StoryRule> lookup,Func<bool> current,UiLanguage language=null)
        {
            ui=language ?? new UiLanguage();
            this.target=target;
            this.current=current;
            Name="BranchPlanDialog";
            Text=ui.Text("劇情分支與連動修改預覽");
            Font=font;
            BackColor=Color.White;
            ForeColor=ReferenceUi.Ink;
            MinimumSize=new Size(872,505);
            ClientSize=new Size(1000,555);
            StartPosition=FormStartPosition.CenterParent;
            var body=ReferenceUi.Table();
            body.Padding=new Padding(12);
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            foreach(int h in new[]{36,39,33,0,96,54,40})
                body.RowStyles.Add(h==0 ? new RowStyle(SizeType.Percent,100) : new RowStyle(SizeType.Absolute,h));
            Controls.Add(body);
            var title=ReferenceUi.Caption("  "+ui.Text(flow.Title)+ui.Text("　｜　目前進度　")+slot);
            title.BackColor=ReferenceUi.Plum;
            title.ForeColor=Color.White;
            title.AutoEllipsis=true;
            body.Controls.Add(title,0,0);
            var pick=ReferenceUi.Table(2);
            pick.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,135));
            pick.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            pick.Controls.Add(ReferenceUi.Caption(ui.Text("選擇分支或前置")),0,0);
            goals.Name="PlanGoal";
            goals.DropDownWidth=Math.Max(620,goals.Width);
            pick.Controls.Add(goals,1,0);
            body.Controls.Add(pick,0,1);
            source.Name="PlanSource";
            body.Controls.Add(source,0,2);
            rows.Name="PlanRows";
            rows.AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.AllCells;
            rows.DefaultCellStyle.WrapMode=DataGridViewTriState.True;
            rows.RowTemplate.MinimumHeight=38;
            rows.ColumnHeadersHeight=30;
            body.Controls.Add(rows,0,3);
            body.Controls.Add(detail,0,4);
            status.Name="PlanStatus";
            body.Controls.Add(status,0,5);
            var footer=ReferenceUi.Table(3);
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,148));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,105));
            footer.Controls.Add(confirm,0,0);
            footer.Controls.Add(apply,1,0);
            var close=ReferenceUi.Button(ui.Text("取消"),"PlanClose");
            close.DialogResult=DialogResult.Cancel;
            close.Click+=delegate { if(Applied==null) cancelled=true; };
            FormClosing+=delegate {
                if(Applied==null) cancelled=true;
                else DialogResult=DialogResult.OK;
            };
            CancelButton=close;
            footer.Controls.Add(close,2,0);
            body.Controls.Add(footer,0,6);
            confirm.CheckedChanged+=delegate { apply.Enabled=confirm.Enabled && confirm.Checked; };
            apply.Click+=delegate {
                if(Applied!=null) return;
                if(cancelled || !Visible || !current())
                {
                    DialogResult=DialogResult.Cancel;
                    return;
                }
                if(Goal==null || !confirm.Enabled || !confirm.Checked) return;
                ComparisonBatch batch;
                string error=Goal.Apply(target,out batch);
                if(error!=null)
                {
                    confirm.Checked=false;
                    confirm.Enabled=false;
                    status.ForeColor=Color.Firebrick;
                    status.Text=ui.PlanMessage(error);
                    return;
                }
                Applied=batch;
                SelectedName=Goal.Key;
                apply.Enabled=confirm.Enabled=goals.Enabled=close.Enabled=false;
                DialogResult=DialogResult.OK;
            };
            var plans=BranchPlan.For(flow,index,target.Game.Globals,lookup);
            ui.BindCaptions(this);
            goals.FormattingEnabled=true;
            goals.Format+=delegate(object sender,ListControlConvertEventArgs e) {
                var plan=e.ListItem as BranchPlan;
                if(plan!=null && ui.English) e.Value=ui.PlanTitle(plan);
            };
            goals.Items.Add(ui.Text("請明確選擇一個分支"));
            foreach(var plan in plans) goals.Items.Add(plan);
            goals.SelectedIndexChanged+=delegate { RefreshPlan(); };
            var initial=plans.Where(p=>p.Step==step).ToArray();
            goals.SelectedIndex=initial.Length==1 ? Array.IndexOf(plans,initial[0])+1 : 0;
        }

        void RefreshPlan()
        {
            confirm.Checked=confirm.Enabled=apply.Enabled=false;
            confirm.Text=ui.Text("尚未確認任何修改");
            rows.Rows.Clear();
            status.ForeColor=Color.Firebrick;
            var plan=Goal;
            if(plan==null)
            {
                source.Text=ui.Text("從上方選單選擇本次要核對的前置條件。");
                detail.Text=ui.Text("同一個數字可能對應多條路線。請選定目標，再核對每一筆變更。");
                status.Text=ui.Text("尚未選擇，草稿不變。");
                return;
            }
            source.Text=ui.PlanEvidence(plan);
            foreach(var c in plan.Fields)
            {
                string action=c.Blocked!=null ? ui.Text("不可調整") : c.Before==c.After ? ui.Text("維持原值") : ui.Text(c.ActionText);
                int i=rows.Rows.Add(ui.Text(c.Rule.Title),c.Name,ui.Text(c.Entry.OriginalText),ui.Text(c.Entry.ValueText),
                    ui.Text(WorldEntry.Format(c.After)),action+ui.Text("　·　此段要求 ")+ui.Describe(c.Rule,c.After));
                rows.Rows[i].Tag=c.Name;
                if(c.Before!=c.After) rows.Rows[i].Cells[4].Style.BackColor=ReferenceUi.Gold;
            }
            detail.Text=ui.Text(plan.Note)+ui.Text("\r\n只更新本槽列出的全域變數，不會執行後續動作。儲存前可復原最近一批。");
            if(!plan.Available)
            {
                status.Text=ui.PlanMessage(plan.Blocked);
                return;
            }
            var changes=plan.Changes;
            status.ForeColor=ReferenceUi.Ink;
            if(changes.Length==0) {status.Text=ui.Text("所有列出的條件已符合，無需調整。");return;}
            var proposed=changes.ToDictionary(c=>c.Name,c=>c.After.Value,StringComparer.OrdinalIgnoreCase);
            var warnings=changes.Select(c=>StoryCatalog.Overlap(c.Name,c.After,target.Game.Globals,proposed))
                .Where(w=>w!=null).Distinct().ToArray();
            if(warnings.Length>0) detail.Text+=ui.Text("\r\n請核對　")+String.Join(ui.Text("。"),warnings.Select(ui.Text));
            status.Text=ui.Text("調整 ")+changes.Length+ui.Text(" 欄　新增 ")+changes.Count(c=>!c.Pending && !c.Before.HasValue)+
                ui.Text(" 欄　取代草稿 ")+changes.Count(c=>c.Pending)+ui.Text(" 欄　維持 ")+(plan.Fields.Length-changes.Length)+ui.Text(" 欄")+
                ui.Text("\r\n按「儲存存檔」才寫入。請重新讀取該槽，在遊戲中核對觸發條件。");
            confirm.Text=ui.Text("我已核對本分支的 ")+changes.Length+ui.Text(" 欄變更");
            confirm.Enabled=true;
        }
    }
}
