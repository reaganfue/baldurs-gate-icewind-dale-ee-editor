using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal sealed class DiscoveryCandidate
    {
        internal readonly bool Person;
        internal readonly string Id, Title, Key;
        internal readonly string[] Files;
        internal readonly bool HasDialogue, HasScript, CreatureOnly;
        readonly string search;

        DiscoveryCandidate(string id,bool person,ResourceCatalog catalog,WorldReferences index)
        {
            Id=id.ToUpperInvariant();
            Person=person;
            Key=person ? StoryCatalog.Death+Id : Id;
            Title=person ? StoryCatalog.Traditional(String.Join("／",catalog.CreatureNames(Id))) : "";
            Files=person ? catalog.CreatureFiles[Id].Concat(index.Details(Key).Select(r=>r.Source))
                .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(s=>s,StringComparer.OrdinalIgnoreCase).ToArray()
                : index.Sources(Key);
            HasDialogue=Files.Any(f=>f.EndsWith(".DLG",StringComparison.OrdinalIgnoreCase));
            HasScript=Files.Any(f=>f.EndsWith(".BCS",StringComparison.OrdinalIgnoreCase));
            CreatureOnly=Person && Files.Length>0 && Files.All(f=>f.EndsWith(".CRE",StringComparison.OrdinalIgnoreCase));
            search=Key+"\n"+Title+"\n"+String.Join("\n",Files);
        }
        internal bool Matches(string text)
        {
            return search.IndexOf(text,StringComparison.OrdinalIgnoreCase)>=0;
        }
        public override string ToString()
        {
            return (Person ? "人物" : "劇情")+"  ·  "+Id+(Title=="" ? "" : "  "+Title);
        }
        internal static DiscoveryCandidate[] Collect(string game,ResourceCatalog catalog,WorldReferences index)
        {
            var comparer=StringComparer.OrdinalIgnoreCase;
            var story=index.Names.Where(n=>!n.StartsWith(StoryCatalog.Death,StringComparison.OrdinalIgnoreCase))
                .Except(StoryCatalog.Story(game).Select(r=>r.Key),comparer);
            var people=catalog.CreatureFiles.Select(g=>g.Key)
                .Concat(index.DeathKeys.Select(k=>k.Substring(StoryCatalog.Death.Length)))
                .Except(NpcPortrait.For(game).Select(p=>p.Script),comparer);
            return story.OrderBy(k=>k,comparer).Select(k=>new DiscoveryCandidate(k,false,catalog,index))
                .Concat(people.OrderBy(k=>k,comparer).Select(k=>new DiscoveryCandidate(k,true,catalog,index))).ToArray();
        }
    }

    // No StoryRule or editor callback: a resource match alone cannot authorize an edit.
    internal sealed class StoryDiscovery : Form
    {
        readonly DiscoveryCandidate[] all;
        readonly WorldReferences index;
        readonly ResourceCatalog catalog;
        readonly GlobalVariables globals;
        readonly TextBox query=new TextBox { Name="DiscoverySearch",AccessibleName="搜尋代號、名稱或來源",Dock=DockStyle.Fill };
        readonly ComboBox kind=new ComboBox { Name="DiscoveryKind",AccessibleName="線索類別",DropDownStyle=ComboBoxStyle.DropDownList,Dock=DockStyle.Fill };
        readonly ComboBox source=new ComboBox { Name="DiscoverySource",AccessibleName="來源證據",DropDownStyle=ComboBoxStyle.DropDownList,Dock=DockStyle.Fill };
        readonly CheckBox recorded=new CheckBox { Text="只看進度有紀錄",Name="DiscoveryRecorded",Dock=DockStyle.Fill };
        readonly ListBox list=new ListBox { Name="DiscoveryList",AccessibleName="候選線索",Dock=DockStyle.Fill,
            IntegralHeight=false,HorizontalScrollbar=true };
        readonly TextBox detail=new TextBox { Name="DiscoveryDetail",AccessibleName="待查線索與來源",Multiline=true,
            Dock=DockStyle.Fill,ReadOnly=true,BackColor=ReferenceUi.Paper,ScrollBars=ScrollBars.Vertical };
        readonly Label count=ReferenceUi.Caption("");
        readonly string totals;
        bool updating;

        readonly UiLanguage ui;
        internal StoryDiscovery(Font font,string game,ResourceCatalog catalog,WorldReferences index,GlobalVariables globals,UiLanguage language=null)
        {
            ui=language ?? new UiLanguage();
            Font=font;
            Name="StoryDiscovery";
            Text=ui.Text("發掘線索  ·  ")+game+ui.Text("  ·  唯讀");
            StartPosition=FormStartPosition.CenterParent;
            ShowInTaskbar=false;
            MinimumSize=new Size(850,510);
            ClientSize=new Size(1000,600);
            BackColor=Color.White;
            this.catalog=catalog;
            this.index=index;
            this.globals=globals;
            all=DiscoveryCandidate.Collect(game,catalog,index);
            int people=all.Count(x=>x.Person);
            totals=ui.Text("劇情 ")+(all.Length-people)+ui.Text("  ·  人物 ")+people;
            var layout=ReferenceUi.Table(2);
            layout.Padding=new Padding(12);
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,41));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,59));
            foreach(int h in new[]{38,38,0,62,36})
                layout.RowStyles.Add(h==0 ? new RowStyle(SizeType.Percent,100) : new RowStyle(SizeType.Absolute,h));
            var heading=ReferenceUi.Caption(ui.Text("  未收錄候選    ")+totals+ui.Text("    ｜    劇情可能是一般旗標，人物可能是怪物或共用代號。"));
            heading.BackColor=ReferenceUi.Plum;
            heading.ForeColor=Color.White;
            layout.Controls.Add(heading,0,0);
            layout.SetColumnSpan(heading,2);
            var bar=ReferenceUi.Table(5);
            bar.Padding=new Padding(0,3,0,0);
            foreach(int w in new[]{123,169,142,0,155})
                bar.ColumnStyles.Add(w==0 ? new ColumnStyle(SizeType.Percent,100) : new ColumnStyle(SizeType.Absolute,w));
            kind.Items.AddRange(new object[]{ui.Text("全部線索"),ui.Text("劇情變數"),ui.Text("人物代號")});
            kind.SelectedIndex=0;
            source.Items.AddRange(new object[]{ui.Text("全部來源"),ui.Text("有對話引用"),ui.Text("有腳本引用"),ui.Text("目前僅見生物檔")});
            source.SelectedIndex=0;
            bar.Controls.Add(kind,0,0);
            bar.Controls.Add(source,1,0);
            bar.Controls.Add(ReferenceUi.Caption(ui.Text("代號、名稱或來源")),2,0);
            bar.Controls.Add(query,3,0);
            bar.Controls.Add(recorded,4,0);
            layout.Controls.Add(bar,0,1);
            layout.SetColumnSpan(bar,2);
            layout.Controls.Add(list,0,2);
            layout.Controls.Add(detail,1,2);
            var scope=ReferenceUi.Caption((index.Incomplete ? ui.Text("腳本索引不完整。"):"")+
                (catalog.Warnings.Count>0 ? ui.Text("圖鑑有 ")+catalog.Warnings.Count+ui.Text(" 項讀取警告。"):"")+
                ui.Text("依本代劇情表、NPC 履歷排除已收錄項。只查已載入的 CRE、主封存及覆寫資料夾的 BCS／DLG 引用。")+
                ui.Text("獨立 DLC 腳本、使用者目錄及動態名稱可能遺漏。"));
            scope.Name="DiscoveryScope";
            scope.ForeColor=ReferenceUi.Muted;
            layout.Controls.Add(scope,0,3);
            layout.SetColumnSpan(scope,2);
            var footer=ReferenceUi.Table(2);
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,110));
            var close=ReferenceUi.Button(ui.Text("關閉"),"DiscoveryClose");
            CancelButton=close;
            close.DialogResult=DialogResult.Cancel;
            footer.Controls.Add(count,0,0);
            footer.Controls.Add(close,1,0);
            layout.Controls.Add(footer,0,4);
            layout.SetColumnSpan(footer,2);
            Controls.Add(layout);
            list.SelectedIndexChanged+=delegate { if(!updating) Describe(); };
            kind.SelectedIndexChanged+=delegate { Filter(); };
            source.SelectedIndexChanged+=delegate { Filter(); };
            query.TextChanged+=delegate { Filter(); };
            recorded.CheckedChanged+=delegate { Filter(); };
            ui.BindCaptions(this);
            list.FormattingEnabled=true;
            list.Format+=delegate(object sender,ListControlConvertEventArgs e) {
                var hit=e.ListItem as DiscoveryCandidate;
                if(hit!=null) e.Value=DescribeCandidate(hit);
            };
            Filter();
        }

        string DescribeCandidate(DiscoveryCandidate hit)
        {
            return ui.English ? (hit.Person ? "NPC" : "Story")+"  ·  "+hit.Id+
                (hit.Title=="" ? "" : "  "+hit.Title) : hit.ToString();
        }
        void Filter()
        {
            string term=StoryCatalog.Traditional(query.Text.Trim());
            int group=kind.SelectedIndex;
            int origin=source.SelectedIndex;
            var selected=list.SelectedItem;
            var matches=all.Where(x=>(group==0 || x.Person==(group==2)) && x.Matches(term) &&
                (origin==0 || (origin==1 && x.HasDialogue) || (origin==2 && x.HasScript) || (origin==3 && x.CreatureOnly)) &&
                (!recorded.Checked || globals.Find(x.Key)!=null)).ToArray();
            updating=true;
            list.BeginUpdate();
            try
            {
                list.Items.Clear();
                list.Items.AddRange(matches);
                if(matches.Length!=0) list.SelectedIndex=Math.Max(0,Array.IndexOf(matches,selected));
            }
            finally { list.EndUpdate(); updating=false; }
            count.Text=matches.Length==0 ? ui.Text("沒有符合的線索，請調整搜尋或取消篩選。") :
                ui.Text("符合 ")+matches.Length+ui.Text(" 筆    ｜    僅供查證，不加入正式目錄或修改進度。");
            Describe();
        }

        void Describe()
        {
            var hit=list.SelectedItem as DiscoveryCandidate;
            if(hit==null) { detail.Clear(); return; }
            var text=new StringBuilder();
            text.AppendLine(DescribeCandidate(hit));
            var evidence=new List<string>();
            if(hit.HasDialogue) evidence.Add(ui.Text("有對話引用（.DLG）"));
            if(hit.HasScript) evidence.Add(ui.Text("有腳本引用（.BCS）"));
            if(hit.CreatureOnly) evidence.Add(ui.Text("目前僅見生物檔（.CRE）"));
            text.AppendLine(ui.Text("本次掃描  ·  ")+String.Join(ui.Text("、"),evidence));
            if(index.Incomplete || catalog.Warnings.Count>0)
                text.AppendLine(ui.Text("部分資源未能讀取，可能遺漏其他來源。"));
            var row=globals.Find(hit.Key);
            text.AppendLine(ui.Text("進度  ·  ")+hit.Key+ui.Text("  ｜  ")+(row==null ? ui.Text("未記錄") :
                row.ReadOnlyReason!=null ? ui.Text("無法判讀：")+ui.Message(row.ReadOnlyReason) :
                ui.Text("已存 ")+(row.Original.HasValue ? row.Original.ToString() : ui.Text("未記錄"))+
                (row.Changed ? ui.Text("  →  草稿 ")+(row.Value.HasValue ? row.Value.ToString() : ui.Text("待刪除")) : "")));
            text.AppendLine(hit.Person ? ui.Text("死亡紀錄或生物代號無法證明此人已死，也可能對應多個個體。") :
                ui.Text("引用只表示遊戲可能讀寫此值，無法證明任務已觸發。"));
            text.AppendLine().AppendLine(ui.Text("來源  ·  ")+hit.Files.Length+ui.Text(" 個檔案"));
            var details=index.Details(hit.Key).ToLookup(r=>r.Source,StringComparer.OrdinalIgnoreCase);
            foreach(string file in hit.Files)
            {
                string name;
                if(file.EndsWith(".CRE",StringComparison.OrdinalIgnoreCase) &&
                    catalog.EffectCreatures.TryGetValue(file.Substring(0,file.Length-4),out name))
                    text.AppendLine(file+"  ·  "+(name.Length==0 ? ui.Text("無顯示名稱") : StoryCatalog.Traditional(name)));
                else text.AppendLine(file);
                foreach(var entry in details[file]) text.AppendLine("    "+ui.Text(entry.Kind)+"  "+ui.Evidence(entry.Expression));
            }
            detail.Text=text.ToString();
        }
    }
}
