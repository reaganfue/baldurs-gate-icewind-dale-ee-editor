using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal sealed class BranchDiagnosis : Form
    {
        readonly ComboBox places = BagLayout.Choices("查閱位置"), filter = BagLayout.Choices("依目前草稿篩選");
        readonly Label summary = ReferenceUi.Caption(""), heading = ReferenceUi.Caption("");
        readonly DataGridView rows = BagLayout.Grid("前置條件",
            new[]{"變數與項目","本段條件","已存","目前草稿","同代對照"},new[]{26,24,16,17,17});
        readonly TextBox detail = Notes("DiagnosisDetail"), actions = Notes("DiagnosisActions");
        readonly Func<string,WorldEntry> lookup;
        readonly Func<string,StoryRule> findRule;
        readonly string source, warning;
        bool binding;
        BranchEvidence Current { get { return places.SelectedItem as BranchEvidence; } }

        internal BranchDiagnosis(Font font, WorldReferences index, string key, string source, int? value,
            WorldReference focus, string title, string slot, string comparison, Func<string,WorldEntry> lookup,
            Func<string,StoryRule> findRule)
        {
            Name="BranchDiagnosis";
            Text="卡關分析　｜　"+source+"　·　"+key;
            Font=font;
            ForeColor=ReferenceUi.Ink;
            BackColor=Color.White;
            StartPosition=FormStartPosition.CenterParent;
            MinimumSize=new Size(852,558);
            ClientSize=new Size(1016,664);
            Padding=new Padding(12);
            this.lookup=lookup;
            this.findRule=findRule;
            this.source=source;
            warning=index.Incomplete ? "　本機索引不完整，可能另有位置。" : "";
            var body=ReferenceUi.Table();
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            foreach(int h in new[]{36,28,37,40,0,95,65,38})
                body.RowStyles.Add(h==0 ? new RowStyle(SizeType.Percent,100) : new RowStyle(SizeType.Absolute,h));
            heading.Text="  "+source+"　｜　"+key+"　"+title;
            heading.AutoEllipsis=true;
            heading.BackColor=ReferenceUi.Plum;
            heading.ForeColor=Color.White;
            body.Controls.Add(heading,0,0);
            var slots=ReferenceUi.Caption("目前進度　"+slot+(comparison==null ? "" : "　　同代對照　"+comparison));
            slots.AutoEllipsis=true;
            body.Controls.Add(slots,0,1);
            var line=ReferenceUi.Table(3);
            line.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,136));
            line.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            line.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,160));
            places.Name="DiagnosisLocations";
            filter.Name="DiagnosisFilter";
            filter.Items.AddRange(new[]{"全部條件","不符合","無法判定","符合","草稿判斷改變"});
            filter.SelectedIndex=0;
            var options=BranchEvidence.Locate(index,key,source,value,focus);
            foreach(var place in options) places.Items.Add(place);
            line.Controls.Add(ReferenceUi.Caption("候選位置（"+options.Length+"）"),0,0);
            line.Controls.Add(places,1,0);
            line.Controls.Add(filter,2,0);
            body.Controls.Add(line,0,2);
            summary.Name="DiagnosisSummary";
            summary.BackColor=ReferenceUi.Paper;
            body.Controls.Add(summary,0,3);
            rows.Name="DiagnosisRows";
            rows.Columns[4].Visible=comparison!=null;
            rows.DefaultCellStyle.WrapMode=DataGridViewTriState.True;
            rows.AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.AllCells;
            rows.ColumnHeadersHeight=29;
            body.Controls.Add(rows,0,4);
            body.Controls.Add(detail,0,5);
            body.Controls.Add(actions,0,6);
            var footer=ReferenceUi.Table(2);
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,110));
            footer.Controls.Add(ReferenceUi.Caption("唯讀　逐段核對。符合列出的條件仍需在遊戲內觸發，不能證明事件已發生。"),0,0);
            var close=ReferenceUi.Button("返回","CloseDiagnosis",true);
            close.DialogResult=DialogResult.Cancel;
            CancelButton=close;
            footer.Controls.Add(close,1,0);
            body.Controls.Add(footer,0,7);
            Controls.Add(body);
            places.Enabled=filter.Enabled=options.Length!=0;
            places.SelectedIndexChanged+=delegate { Populate(); };
            filter.SelectedIndexChanged+=delegate { Populate(); };
            rows.CurrentCellChanged+=delegate { if(!binding) Describe(); };
            if(options.Length>0) places.SelectedIndex=0;
            else
            {
                summary.Text="  無法判定　沒有可定位的條件段落。";
                detail.Text=source+"　"+key+"　請返回查看引用，確認目前安裝版本是否有此判斷或動作。"+warning;
                actions.Text="沒有可核對的同段動作。";
            }
        }

        static TextBox Notes(string name)
        {
            return new TextBox { Name=name, Dock=DockStyle.Fill, ReadOnly=true, Multiline=true,
                ScrollBars=ScrollBars.Vertical, BackColor=ReferenceUi.Paper, ForeColor=ReferenceUi.Ink };
        }

        static string Cell(bool? match,string text)
        {
            return (match.HasValue ? (match.Value ? "符合" : "不符合") : "無法判定")+"\r\n"+text;
        }

        bool Includes(ReferenceResult check)
        {
            switch(filter.SelectedIndex)
            {
                case 1: return check.Draft==false;
                case 2: return !check.Draft.HasValue;
                case 3: return check.Draft==true;
                case 4: return check.Changed;
                default: return true;
            }
        }

        void Populate()
        {
            var place=Current;
            if(place==null) return;
            int yes=0,no=0,unknown=0,firstMismatch=-1,firstUnknown=-1;
            binding=true;
            try
            {
                rows.Rows.Clear();
                for(int i=0;i<place.Conditions.Length;i++)
                {
                    var gate=place.Conditions[i];
                    var how=gate.Instruction;
                    var field=lookup(gate.Name);
                    var check=new ReferenceResult(how,field,lookup);
                    if(check.Draft==true) yes++;
                    else if(check.Draft==false) no++;
                    else unknown++;
                    if(!Includes(check)) continue;
                    var rule=findRule(gate.Name);
                    string label=rule==null ? field.Caption : rule.Title;
                    var right=how.IsPair ? lookup(how.RightKey) : null;
                    var left=how.IsPair ? lookup(how.LeftKey) : field;
                    string prefix=place.Dialogue ? place.Origin(i)+"　" : "";
                    var row=rows.Rows[rows.Rows.Add(gate.Name+(label==gate.Name ? "" : "\r\n"+label),
                        prefix+how.Expression,
                        Cell(check.Saved,left.OriginalText+(right==null ? "" : " ／ "+right.OriginalText)),
                        Cell(check.Draft,left.ValueText+(right==null ? "" : " ／ "+right.ValueText)),
                        Cell(check.Other,left.ComparisonText+(right==null ? "" : " ／ "+right.ComparisonText)))];
                    row.Tag=gate.Name;
                    row.Cells[1].Tag=check;
                    if(check.Draft==false && firstMismatch<0) firstMismatch=row.Index;
                    if(!check.Draft.HasValue && firstUnknown<0) firstUnknown=row.Index;
                    row.Cells[3].Style.BackColor=check.Draft==true ? Color.Honeydew :
                        check.Draft==false ? Color.MistyRose : Color.LemonChiffon;
                }
                if(rows.RowCount>0) rows.CurrentCell=rows[0,firstMismatch>=0 ? firstMismatch : Math.Max(0,firstUnknown)];
            }
            finally {binding=false;}
            string result=place.Conditions.Length==0 ? "無可判讀的變數前置，整段無法判定" :
                place.Derived ? "由同一回應的前值與增量推算" :
                !place.Exact ? "參照值未命中，僅列同變數候選" :
                !place.Simple ? "只核對單項，整段仍待確認" :
                no!=0 ? "尚有未滿足條件" : unknown!=0 ? "資料不足" : "此段整數判斷皆符合";
            summary.Text="  草稿　符合 "+yes+"　不符合 "+no+"　無法判定 "+unknown+"　｜　"+result;
            actions.Text="後續動作（不列入前置條件）　"+
                (place.Actions.Length==0 ? "沒有解析到同段變數動作。" :
                String.Join("\r\n",place.Actions.Select(a=>(place.Dialogue ? "" : "回應組 "+a.Response+"　")+
                    a.Name+"　"+a.Instruction.Expression)));
            Describe();
        }

        void Describe()
        {
            var place=Current;
            if(place==null) return;
            string message;
            var row=rows.CurrentRow;
            if(row==null) message=place.Conditions.Length==0 ? "未解析到可查的變數條件，不能據此推定無前置。" :
                "此位置沒有符合篩選的項目。請切換至「全部條件」。";
            else
            {
                string key=(string)row.Tag;
                var check=(ReferenceResult)row.Cells[1].Tag;
                var instruction=check.Instruction;
                var rule=findRule(key);
                message=key+"　"+instruction.Expression+"。";
                if(!check.Draft.HasValue)
                    message+=instruction.CanEvaluate || instruction.IsPair ?
                        "目前缺少可判讀的數值，未記錄或待刪除不等於 0。" : "這項判斷需另查遊戲狀態，不能只靠存檔值判定。";
                else if(check.Draft.Value) message+="目前草稿符合這一條。";
                else message+=place.Simple && place.Exact ? "目前草稿不符合，這一段仍缺此條件。" : "目前草稿不符合這一條。";
                if(instruction.IsPair) message+="　數值依左、右變數順序顯示。";
                else if(rule!=null) message+="　草稿　"+rule.Describe(lookup(key).Value);
                var field=lookup(key);
                if(field.Local!=null && field.Local.ReadOnlyReason!=null) message+="　"+field.Local.ReadOnlyReason;
                if(check.Changed) message+="　草稿已改變原判斷。";
            }
            string scope=place.Simple ? "" : "　可能另有擇一、物品、場景或對話條件，不能把單項當作必經條件。";
            detail.Text=source+"　"+place.Label+"　"+(places.Items.Count>1 ? "有多個候選，請分開核對。" : "")+
                warning+"\r\n"+message+"\r\n"+place.Hint+scope;
        }
    }
}
