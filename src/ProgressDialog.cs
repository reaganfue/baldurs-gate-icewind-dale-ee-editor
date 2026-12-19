using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal sealed class ProgressDialog : Form
    {
        readonly DataGridView list=BagLayout.Grid("進度檢查結果",
            new[]{"類別","檢查項目","已存","目前草稿","狀態"},new[]{14,40,16,16,14});
        readonly DataGridView detail=BagLayout.Grid("涉及的變數",
            new[]{"條件","變數代碼","已存","目前草稿","同代對照","草稿說明"},new[]{22,29,10,11,11,23});
        readonly ComboBox group=BagLayout.Choices("檢查分類");
        readonly TextBox search=new TextBox {Name="ReviewSearch",AccessibleName="搜尋條件或代碼",Dock=DockStyle.Fill};
        readonly Label counts=ReferenceUi.Caption(""), note=ReferenceUi.Caption(""), shown=ReferenceUi.Caption("");
        readonly Label impact=ReferenceUi.Caption("");
        readonly Button sources=ReferenceUi.Button("載入腳本索引","ReviewSources");
        readonly bool canScan;
        WorldReferences index;
        Dictionary<string,WorldEntry> byName;
        bool loading;
        readonly Button open=ReferenceUi.Button("前往選定紀錄","ReviewOpen",true),
            related=ReferenceUi.Button("相關紀錄…","ReviewRelated");
        readonly IEnumerable<WorldEntry> entries;
        readonly StoryRule[] rules;
        readonly Func<string,StoryRule> lookup;
        ProgressReview[] results;
        bool binding;
        internal string SelectedName { get; private set; }
        internal Func<StoryRule,string> EditRelated;
        internal Func<Task<WorldReferences>> LoadSources;
        internal Func<string,string> BrowseSources;

        internal ProgressDialog(Font font,string slot,string comparison,IEnumerable<WorldEntry> rows,
            StoryRule[] story,Func<string,StoryRule> find,WorldReferences references,bool available)
        {
            canScan=available;
            index=references;
            entries=rows;
            rules=story;
            lookup=find;
            Name="ProgressDialog";
            Text="檢查進度";
            StartPosition=FormStartPosition.CenterParent;
            Font=font;
            MinimizeBox=false;
            BackColor=Color.White;
            ForeColor=ReferenceUi.Ink;
            ClientSize=new Size(992,668);
            MinimumSize=new Size(760,534);
            var body=ReferenceUi.Table();
            body.Padding=new Padding(12);
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            foreach(int height in new[]{34,34,36,-43,42,-57,36,40})
                body.RowStyles.Add(height<0 ? new RowStyle(SizeType.Percent,-height) : new RowStyle(SizeType.Absolute,height));
            var title=ReferenceUi.Caption("  目前進度　"+slot+(comparison==null ? "" : "　　　唯讀對照　"+comparison));
            title.AutoEllipsis=true;
            title.BackColor=ReferenceUi.Plum;
            title.ForeColor=Color.White;
            body.Controls.Add(title,0,0);
            counts.AutoEllipsis=true;
            body.Controls.Add(counts,0,1);
            var filters=ReferenceUi.Table(4);
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,146));
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,110));
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,109));
            group.Name="ReviewGroup";
            group.Items.AddRange(new[]{"本次摘要","待儲存","分支重疊","已解除","未對照","無法判讀","全部分支"});
            group.SelectedIndex=0;
            filters.Controls.Add(group,0,0);
            filters.Controls.Add(ReferenceUi.Caption("名稱或代碼"),1,0);
            filters.Controls.Add(search,2,0);
            shown.TextAlign=ContentAlignment.MiddleCenter;
            filters.Controls.Add(shown,3,0);
            body.Controls.Add(filters,0,2);
            list.Name="ReviewList";
            detail.Name="ReviewFields";
            detail.Columns[4].Visible=comparison!=null;
            detail.DefaultCellStyle.WrapMode=DataGridViewTriState.True;
            detail.RowTemplate.MinimumHeight=30;
            detail.AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.DisplayedCellsExceptHeaders;
            body.Controls.Add(list,0,3);
            note.BackColor=ReferenceUi.Paper;
            note.Padding=new Padding(6,0,6,0);
            note.AutoEllipsis=true;
            body.Controls.Add(note,0,4);
            body.Controls.Add(detail,0,5);
            var status=ReferenceUi.Table(2);
            status.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            status.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,145));
            impact.Name="ReviewImpact";
            impact.AutoEllipsis=true;
            impact.ForeColor=ReferenceUi.Plum;
            status.Controls.Add(impact,0,0);
            status.Controls.Add(sources,1,0);
            sources.Click+=ShowSources;
            body.Controls.Add(status,0,6);
            var buttons=ReferenceUi.Table(4);
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,134));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,142));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,94));
            var close=ReferenceUi.Button("關閉","ReviewClose");
            close.DialogResult=DialogResult.Cancel;
            CancelButton=close;
            buttons.Controls.Add(ReferenceUi.Caption("檢查只供核對，分支重疊不代表進度有誤。"),0,0);
            buttons.Controls.Add(related,1,0);
            buttons.Controls.Add(open,2,0);
            buttons.Controls.Add(close,3,0);
            body.Controls.Add(buttons,0,7);
            Controls.Add(body);
            list.CurrentCellChanged+=delegate { if(!binding) ShowFields(null); };
            detail.CurrentCellChanged+=delegate { if(!binding) ShowActions(); };
            detail.CellDoubleClick+=delegate(object sender,DataGridViewCellEventArgs e) {
                if (e.RowIndex>=0 && open.Enabled) open.PerformClick();
            };
            open.Click+=delegate { if(Current!=null) Navigate(Current.Name); };
            related.Click+=delegate {
                var field=Current;
                if (field==null || EditRelated==null) return;
                string selected=EditRelated(lookup(field.Name));
                if (DialogResult!=DialogResult.None) return;
                if (selected!=null) Navigate(selected);
                else Inspect(field.Name);
            };
            search.TextChanged+=delegate { Filter(null); };
            group.SelectedIndexChanged+=delegate { Filter(null); };
            Inspect(null);
        }
        void Navigate(string key)
        {
            SelectedName=key;
            DialogResult=DialogResult.OK;
        }
        WorldEntry Current { get { return detail.CurrentRow==null ? null : detail.CurrentRow.Tag as WorldEntry; } }
        void Inspect(string keep)
        {
            if (index!=null) byName=ReferenceResult.Index(entries);
            if (index!=null && !group.Items.Contains("判斷改變")) group.Items.Add("判斷改變");
            results=ProgressReview.Inspect(entries,rules).OrderByDescending(i=>i.Overlap)
                .ThenByDescending(i=>i.Resolved).ThenByDescending(i=>i.Changed).ToArray();
            counts.Text="待儲存 "+results.Count(r=>r.Changed)+" 筆　　分支重疊 "+results.Count(r=>r.Overlap)+
                " 組　　已解除 "+results.Count(r=>r.Resolved)+" 組　　未對照 "+results.Count(r=>r.Unknown)+
                " 筆　　無法判讀 "+results.Count(r=>r.Unreadable)+" 筆";
            Filter(keep);
        }
        void Filter(string keep)
        {
            string query=search.Text.Trim(), caption=StoryCatalog.Query(query);
            var previous=keep==null || list.CurrentRow==null ? null : list.CurrentRow.Tag as ProgressReview;
            binding=true;
            try
            {
                list.Rows.Clear();
                int selected=-1;
                foreach (var item in results)
                {
                    if (group.Text=="判斷改變" && (!item.Changed || !Conditions(item.Fields[0]).Any(r=>r.Changed))) continue;
                    if (!item.Includes(group.Text) || (item.Title.IndexOf(caption,StringComparison.OrdinalIgnoreCase)<0 &&
                        !item.Fields.Any(f=>f.Matches(query,caption)))) continue;
                    var row=list.Rows[list.Rows.Add(item.Category,item.Title,item.Saved,item.Draft,item.State)];
                    row.Tag=item;
                    if (item.Overlap || item.Unreadable) row.Cells[4].Style.BackColor=ReferenceUi.Gold;
                    if (previous!=null && item.Group==previous.Group && item.Fields.Any(f=>f.Name==keep))
                        selected=row.Index;
                    else if (selected<0 && query.Length>0 &&
                        item.Fields.Any(f=>String.Equals(f.Name,query,StringComparison.OrdinalIgnoreCase)))
                        selected=row.Index;
                }
                if (list.RowCount>0) list.CurrentCell=list[0,Math.Max(0,selected)];
                shown.Text="顯示 "+list.RowCount+" 項";
            }
            finally { binding=false; }
            ShowFields(keep);
        }
        void ShowFields(string keep)
        {
            var item=list.CurrentRow==null ? null : list.CurrentRow.Tag as ProgressReview;
            binding=true;
            try
            {
                detail.Rows.Clear();
                note.Text="這個分類和搜尋條件下沒有符合的紀錄。";
                if (item!=null)
                {
                    var first=item.Fields[0];
                    note.Text=item.Group!=null ? "同組有兩項以上等於 "+item.Group.Value+
                        " 時列為重疊。只計算目前進度可判讀的欄位。" :
                        item.Unreadable ? first.Local.ReadOnlyReason : item.Unknown ?
                        "此值沒有對應的中文階段，請核對遊戲版本與模組。原數字會保留。" : first.Detail;
                    string query=search.Text.Trim(), caption=StoryCatalog.Query(query);
                    var match=item.Fields.FirstOrDefault(f=>f.Name==keep) ??
                        item.Fields.FirstOrDefault(f=>String.Equals(f.Name,query,StringComparison.OrdinalIgnoreCase)) ??
                        item.Fields.FirstOrDefault(f=>query.Length>0 && f.Matches(query,caption)) ??
                        item.Fields.FirstOrDefault(f=>f.Changed) ?? first;
                    int selected=0;
                    foreach (var field in item.Fields)
                    {
                        var rule=lookup(field.Name);
                        string description=ProgressReview.Invalid(field) ? field.Local.ReadOnlyReason :
                            !field.Value.HasValue ? field.ValueText : rule==null ? "原始數值" : rule.Describe(field.Value);
                        var row=detail.Rows[detail.Rows.Add(field.Caption,field.Name,field.OriginalText,field.ValueText,
                            field.ComparisonText,description)];
                        row.Tag=field;
                        if (field.Changed) row.Cells[3].Style.BackColor=ReferenceUi.Gold;
                        if (field==match) selected=row.Index;
                    }
                    detail.CurrentCell=detail[0,selected];
                }
            }
            finally { binding=false; }
            ShowActions();
        }
        void ShowActions()
        {
            var field=Current;
            open.Enabled=field!=null && !String.IsNullOrWhiteSpace(field.Name);
            var rule=field==null ? null : lookup(field.Name);
            related.Enabled=rule!=null && !ProgressReview.Invalid(field) && StoryCatalog.RelatedKeys(rule).Any();
            sources.Enabled=!loading && (index==null ? canScan : open.Enabled);
            sources.AccessibleName=sources.Text=loading ? "查詢中…" : index==null ? "載入腳本索引" : "查看引用…";
            impact.Text=loading ? "正在讀取遊戲腳本與對話…" :
                index==null ? (canScan ? "尚未載入腳本索引。載入後可篩選「判斷改變」。" : "請先載入遊戲圖鑑，才能檢查腳本條件。") :
                (index.Incomplete ? "部分資源無法讀取。　" : "")+(field==null ? "" : DescribeImpact(field));
        }
        IEnumerable<ReferenceResult> Conditions(WorldEntry field)
        {
            return index.Details(field.Name).Where(r=>r.CanEvaluate || r.IsPair).Select(r=>new ReferenceResult(r,field,FindOperand));
        }
        WorldEntry FindOperand(string key)
        {
            WorldEntry entry;
            return byName.TryGetValue(key,out entry) ? entry : new WorldEntry(key,null,null,false,null);
        }
        string DescribeImpact(WorldEntry field)
        {
            var conditions=Conditions(field).ToArray();
            if (conditions.Length==0) return "未找到可直接核對的整數判斷。";
            if (ProgressReview.Invalid(field)) return "目前值無法判讀，無法核對條件變化。";
            if (!field.Original.HasValue || !field.Value.HasValue)
                return "已存 "+field.OriginalText+" → 草稿 "+field.ValueText+"，無法比較前後判斷。";
            int yes=conditions.Count(r=>r.Changed && r.Draft==true);
            int no=conditions.Count(r=>r.Changed && r.Draft==false);
            int unknown=conditions.Count(r=>!r.Saved.HasValue || !r.Draft.HasValue);
            string change=yes+no!=0 ? "變為符合 "+yes+" 條　　不再符合 "+no+" 條" :
                unknown==0 ? "結果未變" : unknown==conditions.Length ? "" : "可比較的結果未變";
            return "單條數值判斷 "+conditions.Length+" 條　　"+change+
                (unknown==0 ? "" : "　無法比較 "+unknown+" 條");
        }
        internal async Task LoadIndex()
        {
            if (loading || index!=null || LoadSources==null) return;
            loading=true;
            ShowActions();
            var loaded=await LoadSources();
            if (IsDisposed || !Visible || DialogResult!=DialogResult.None) return;
            loading=false;
            index=loaded;
            Inspect(Current==null ? null : Current.Name);
        }
        async void ShowSources(object sender,EventArgs e)
        {
            if (index==null)
            {
                await LoadIndex();
                return;
            }
            if (Current==null || BrowseSources==null) return;
            string selected=BrowseSources(Current.Name);
            if (selected!=null && DialogResult==DialogResult.None) Navigate(selected);
        }
    }
}
