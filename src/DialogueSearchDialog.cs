using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ThreeRealms
{
    // Entries refer to indexed transitions. Identical lines may lead to different conditions or speakers.
    internal sealed class DialogueSearchDialog : Form
    {
        readonly ComboBox mode=BagLayout.Choices("搜尋範圍");
        readonly TextBox query=new TextBox {Name="DialogueQuery",AccessibleName="對話搜尋內容",Dock=DockStyle.Fill};
        readonly Button find=ReferenceUi.Button("搜尋","FindDialogue",true);
        readonly Button open=ReferenceUi.Button("查看分支…","OpenDialogueHit",true);
        readonly Label status=ReferenceUi.Caption("");
        readonly DataGridView hits=BagLayout.Grid("對話搜尋結果",
            new[]{"對話檔","狀態 / 回應","角色台詞","玩家答覆","變數代碼"},new[]{14,13,28,25,20});
        readonly TextBox preview=new TextBox {Name="DialogueExcerpt",AccessibleName="選定台詞與答覆",
            Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,Dock=DockStyle.Fill,BackColor=ReferenceUi.Paper,
            BorderStyle=BorderStyle.None};
        readonly ResourceCatalog catalog;
        readonly WorldReferences index;
        DialogueRoute[] matches=new DialogueRoute[0];
        CancellationTokenSource pending;
        internal Func<DialogueRoute,string> Open;
        internal string SelectedName { get; private set; }

        readonly UiLanguage ui;
        internal DialogueSearchDialog(Font font,WorldReferences index,ResourceCatalog catalog,string slot,UiLanguage language=null)
        {
            ui=language ?? new UiLanguage();
            this.index=index;
            this.catalog=catalog;
            Name="DialogueSearchDialog";
            Text=ui.Text("搜尋對話");
            Font=font;
            StartPosition=FormStartPosition.CenterParent;
            MinimizeBox=false;
            ClientSize=new Size(1000,580);
            MinimumSize=new Size(775,465);
            BackColor=Color.White;
            ForeColor=ReferenceUi.Ink;
            var body=ReferenceUi.Table();
            body.Padding=new Padding(12);
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            foreach(int h in new[]{34,39,31,0,90,42,38})
                body.RowStyles.Add(h==0 ? new RowStyle(SizeType.Percent,100) : new RowStyle(SizeType.Absolute,h));
            var title=ReferenceUi.Caption(ui.Text("  本機對話　·　")+catalog.Language+ui.Text("　　　目前槽　")+slot);
            title.BackColor=ReferenceUi.Plum;
            title.ForeColor=Color.White;
            title.AutoEllipsis=true;
            body.Controls.Add(title,0,0);
            var bar=ReferenceUi.Table(3);
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,156));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,105));
            mode.Name="DialogueMode";
            mode.Items.AddRange(new[]{ui.Text("全部欄位"),ui.Text("角色台詞"),ui.Text("玩家答覆"),ui.Text("對話檔"),ui.Text("變數代碼")});
            mode.SelectedIndex=0;
            bar.Controls.Add(mode,0,0);
            bar.Controls.Add(query,1,0);
            bar.Controls.Add(find,2,0);
            body.Controls.Add(bar,0,1);
            body.Controls.Add(ReferenceUi.Caption(ui.Text("輸入一句話、文字編號（如 #2459）、對話檔名或變數代碼。每個回應分開列出。")),0,2);
            hits.Name="DialogueHits";
            hits.VirtualMode=true;
            hits.RowTemplate.Height=33;
            hits.CellValueNeeded+=Display;
            hits.CurrentCellChanged+=delegate { Describe(); };
            hits.CellDoubleClick+=delegate(object sender,DataGridViewCellEventArgs e) {
                if(e.RowIndex>=0 && open.Enabled) open.PerformClick();
            };
            body.Controls.Add(hits,0,3);
            body.Controls.Add(preview,0,4);
            var note=ReferenceUi.Caption(ui.Text("沒有全域變數的對話也能搜尋。找到台詞無法證明曾經選過這句或事件一定會發生。\r\n")+
                index.LocalizedFailures(ui)+ui.Text("只查安裝內主封存及覆寫資料夾中已讀取的對話。未涵蓋獨立 DLC 封包及使用者資料夾。"));
            note.ForeColor=ReferenceUi.Muted;
            note.AutoEllipsis=true;
            body.Controls.Add(note,0,5);
            var footer=ReferenceUi.Table(3);
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,147));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,99));
            status.Name="DialogueStatus";
            status.AutoEllipsis=true;
            footer.Controls.Add(status,0,0);
            footer.Controls.Add(open,1,0);
            var close=ReferenceUi.Button(ui.Text("關閉"),"CloseDialogueSearch");
            close.DialogResult=DialogResult.Cancel;
            footer.Controls.Add(close,2,0);
            body.Controls.Add(footer,0,6);
            Controls.Add(body);
            ui.BindCaptions(this);
            AcceptButton=find;
            CancelButton=close;
            query.TextChanged+=delegate { ResetSearch(); };
            mode.SelectedIndexChanged+=delegate { ResetSearch(); };
            find.Click+=delegate { Search(); };
            open.Click+=delegate {
                var current=Current;
                if(current==null || Open==null || DialogResult==DialogResult.Cancel) return;
                var selected=Open(current);
                if(selected==null || DialogResult==DialogResult.Cancel) return;
                SelectedName=selected;
                DialogResult=DialogResult.OK;
            };
            Shown+=delegate { query.Focus(); };
            ResetSearch();
        }

        protected override void Dispose(bool disposing)
        {
            if(disposing) CancelSearch();
            base.Dispose(disposing);
        }
        void CancelSearch()
        {
            if(pending!=null) pending.Cancel();
            pending=null;
        }
        void ResetSearch()
        {
            CancelSearch();
            hits.RowCount=0;
            matches=new DialogueRoute[0];
            preview.Clear();
            open.Enabled=false;
            find.Enabled=query.Text.Trim().Length!=0;
            status.Text=find.Enabled ? ui.Text("按 Enter 或「搜尋」開始查找。") : ui.Text("請輸入搜尋內容。");
        }
        async void Search()
        {
            ResetSearch();
            if(!find.Enabled) return;
            find.Enabled=false;
            status.Text=ui.Text("正在搜尋本機對話…");
            string text=query.Text.Trim();
            int field=mode.SelectedIndex;
            using(var request=new CancellationTokenSource())
            {
                pending=request;
                try
                {
                    var result=await Task.Run(()=>Lookup(text,field,request.Token),request.Token);
                    if(pending!=request || DialogResult==DialogResult.Cancel) return;
                    matches=result;
                    hits.RowCount=result.Length;
                    if(result.Length>0) hits.CurrentCell=hits[0,0];
                    Describe();
                    status.Text=result.Length==0 ? ui.Text("沒有符合的對話。請檢查圖鑑語系、改用較短的字句或換個搜尋範圍。") :
                        ui.Text("找到 ")+result.Length+ui.Text(" 筆　雙擊一列查看對話與條件。");
                }
                catch(OperationCanceledException) { if(!request.IsCancellationRequested) throw; }
                catch(Exception error)
                {
                    if(pending==request) status.Text=ui.Text("無法完成搜尋。")+ui.Message(error.Message);
                }
                finally
                {
                    if(pending==request)
                    {
                        pending=null;
                        find.Enabled=true;
                    }
                }
            }
        }
        DialogueRoute[] Lookup(string text,int field,CancellationToken token)
        {
            int number=-1;
            bool byId=text.StartsWith("#",StringComparison.Ordinal) &&
                Int32.TryParse(text.Substring(1),NumberStyles.None,CultureInfo.InvariantCulture,out number);
            var found=new List<DialogueRoute>();
            var strings=new Dictionary<int,bool>();
            Func<string,bool> contains=s=>s.IndexOf(text,StringComparison.OrdinalIgnoreCase)>=0;
            var matchesWords=WordMatcher(text);
            Func<int,bool> speech=id=>{
                if(id<0) return false;
                if(byId) return id==number;
                bool match;
                if(!strings.TryGetValue(id,out match))
                {
                    match=matchesWords(catalog.GetSearchableText(id));
                    strings.Add(id,match);
                }
                return match;
            };
            foreach(var route in index.AllDialogueRoutes())
            {
                token.ThrowIfCancellationRequested();
                if(((field==0 || field==1) && speech(route.ActorText)) ||
                    ((field==0 || field==2) && route.HasReply && speech(route.ReplyText)) ||
                    ((field==3 || field==0 && !byId) && contains(route.Source)) ||
                    ((field==4 || field==0 && !byId) && Keys(route).Any(contains)))
                    found.Add(route);
            }
            return found.ToArray();
        }
        internal static Func<string,bool> WordMatcher(string query)
        {
            string traditional=query.Any(c=>c>=0x3400 && c<=0x9fff) ? StoryCatalog.Query(query) : null;
            return words=>words.IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0 ||
                (traditional!=null && StoryCatalog.Traditional(words).IndexOf(traditional,StringComparison.OrdinalIgnoreCase)>=0);
        }
        static IEnumerable<string> Keys(DialogueRoute route)
        {
            foreach(var c in route.StateConditions.Concat(route.ReplyConditions))
            {
                yield return c.Name;
                if(c.Instruction.IsPair) yield return c.Instruction.RightKey;
            }
            foreach(var a in route.Actions) yield return a.Name;
        }
        string Speech(int id)
        {
            string value=catalog.GetSearchableText(id);
            return "#"+id+"　"+(String.IsNullOrWhiteSpace(value) ? ui.Text("此語系找不到文字") : value);
        }
        string Answer(DialogueRoute route)
        {
            return route.Transition<0 ? ui.Text("沒有回應") : route.HasReply ? Speech(route.ReplyText) : ui.Text("無答覆文字");
        }
        void Display(object sender,DataGridViewCellValueEventArgs e)
        {
            if(e.RowIndex<0 || e.RowIndex>=matches.Length) return;
            var item=matches[e.RowIndex];
            switch(e.ColumnIndex)
            {
                case 0: e.Value=item.Source; break;
                case 1: e.Value=item.State+" / "+(item.Transition<0 ? "—" : item.Transition.ToString()); break;
                case 2: e.Value=Speech(item.ActorText); break;
                case 3: e.Value=Answer(item); break;
                case 4: e.Value=String.Join(ui.Text("、"),Keys(item).Distinct(StringComparer.OrdinalIgnoreCase)).ToUpperInvariant(); break;
            }
        }
        DialogueRoute Current
        {
            get
            {
                int i=hits.CurrentCell==null ? -1 : hits.CurrentCell.RowIndex;
                return i>=0 && i<matches.Length ? matches[i] : null;
            }
        }
        void Describe()
        {
            var item=Current;
            open.Enabled=item!=null;
            preview.Text=item==null ? "" : ui.Text("角色台詞　")+Speech(item.ActorText)+ui.Text("\r\n玩家答覆　")+Answer(item);
        }
    }
}
