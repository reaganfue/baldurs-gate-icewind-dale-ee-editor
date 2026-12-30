using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace ThreeRealms
{
    public sealed partial class ItemsView : UserControl
    {
        internal event Action<ItemInfo,int> AddRequested;
        internal event Action<string> CustomDialogRequested;
        internal event EventHandler DesignPageRequested;
        public event EventHandler ItemResourcesChanged;
        public string SelectedLanguage { get { return catalog==null ? null : catalog.Language; } }
        public string CustomDialogPath { get { return catalog==null ? null : catalog.CustomDialogPath; } }
        public Control DesignPage { get { return designPage; } }

        string game,install,lastNonemptyInstall,recipient="";
        ResourceCatalog catalog;
        Actor recipientActor;
        Inventory bag;
        bool updating;
        UiLanguage ui=new UiLanguage();
        internal void BindLanguage(UiLanguage language)
        {
            ui=language;
            ui.BindCaptions(this);
            editor.BindLanguage(ui);
            ui.Format(category);
            ui.Format(groups);
            ui.Observe(this,delegate {
                updating=true;
                try
                {
                    UiLanguage.RefreshLabels(category);
                    UiLanguage.RefreshLabels(groups);
                    if(saved.Items.OfType<DesignReadError>().Any())
                    {
                        saved.FormattingEnabled=false;
                        saved.FormattingEnabled=true;
                    }
                }
                finally {updating=false;}
                exportCommand.Text=ui.Text("匯出 WeiDU 模組…");
                tips.SetToolTip(saved,ui.Text("已儲存的設計。選取後可用滑鼠右鍵匯出 WeiDU 模組。"));
                tips.SetToolTip(saveDesign,ui.Text("儲存設計。滑鼠右鍵可匯出為 WeiDU 模組。"));
                tips.SetToolTip(applyDesign,ui.Text("套用到上方指定的遊戲與語系。勾選「沿用遊戲名稱與說明」可套用數值，並使用遊戲現有的文字。"));
                RenderCatalogStatus();
                grid.Invalidate();
                SelectCatalogItem();
                UpdateDesignButtons();
            });
        }

        void RenderCatalogStatus()
        {
            if(catalog!=null)
            {
                int addable=ordered.Count(Inventory.CanAdd);
                status.Text=ui.Text("可加入 ")+addable+ui.Text("　｜　僅查閱 ")+(ordered.Count-addable);
                string hint=CustomDialogPath ?? (ui.Text("遊戲文字　")+catalog.Language);
                if(catalog.Warnings.Count>0)hint+=ui.English ? "\r\nWarnings (click to view) "+catalog.Warnings.Count : "\r\n資源讀取提醒 "+catalog.Warnings.Count+" 筆（點此檢視）";
                tips.SetToolTip(status,hint);status.Cursor=catalog.Warnings.Count>0 ? Cursors.Hand : Cursors.Default;
            }
            else {status.Text=ui.Text("尚未載入圖鑑");status.Cursor=Cursors.Default;tips.SetToolTip(status,null);}
        }
        readonly TextBox query=new TextBox {Dock=DockStyle.Fill,AccessibleName="搜尋名稱或物品代碼"};
        readonly ComboBox category=Choice("圖鑑物品類別");
        readonly TextBox description=new TextBox {Dock=DockStyle.Fill, Multiline=true,ReadOnly=true,BackColor=Color.White,
            ScrollBars=ScrollBars.Vertical,AccessibleName="物品說明"};
        readonly Label status=ReferenceUi.Caption(""),target=ReferenceUi.Caption("");
        readonly NumericUpDown quantity=new NumericUpDown {Minimum=1,Maximum=65535,Value=1,AccessibleName="加入數量"};
        readonly DataGridView grid;
        readonly Button add,clone,textSource;
        List<ItemInfo> ordered=new List<ItemInfo>(),visible=new List<ItemInfo>();
        readonly ToolTip tips=new ToolTip();

        static ComboBox Choice(string label)
        { return new ComboBox {Dock=DockStyle.Fill,DropDownStyle=ComboBoxStyle.DropDownList,AccessibleName=label}; }
        static Button Command(string text,string name,Action action,bool prominent=false)
        {
            var button=ReferenceUi.Button(text,name,prominent);
            button.Click+=delegate { action(); };
            return button;
        }
        static void Columns(TableLayoutPanel panel, params int[] widths)
        {
            foreach(int width in widths) panel.ColumnStyles.Add(new ColumnStyle(width<=0 ? SizeType.Percent : SizeType.Absolute,
                width<=0 ? -width : width));
        }
        static void Rows(TableLayoutPanel panel, params int[] heights)
        {
            foreach(int height in heights) panel.RowStyles.Add(new RowStyle(height<=0 ? SizeType.Percent : SizeType.Absolute,
                height<=0 ? -height : height));
        }
        public ItemsView()
        {
            BackColor=Color.White;
            Dock=DockStyle.Fill;
            var box=ReferenceUi.Table(2);
            box.Padding=new Padding(16,12,16,9);Columns(box,-61,-39);Rows(box,39,-100,42);
            var filters=ReferenceUi.Table(4);Columns(filters,86,-100,80,150);
            filters.Controls.Add(ReferenceUi.Caption("搜尋物品"),0,0);filters.Controls.Add(query,1,0);
            filters.Controls.Add(ReferenceUi.Caption("類別"),2,0);filters.Controls.Add(category,3,0);
            box.Controls.Add(filters,0,0);
            var source=ReferenceUi.Table(2);Columns(source,-100,132);
            status.Padding=new Padding(7,0,0,0);status.AutoEllipsis=true;
            source.Controls.Add(status,0,0);
            textSource=Command("指定文字檔…","PickCatalogTlk",PickTextTable);
            source.Controls.Add(textSource,1,0);box.Controls.Add(source,1,0);

            grid=BagLayout.Grid("物品圖鑑清單",new[]{"名稱","代碼","類別","疊數"},new[]{45,20,23,12});
            grid.VirtualMode=true;
            grid.CellValueNeeded+=delegate(object sender,DataGridViewCellValueEventArgs e)
            {
                if(e.RowIndex<0 || e.RowIndex>=visible.Count)return;
                var item=visible[e.RowIndex];
                switch(e.ColumnIndex)
                {
                    case 0:e.Value=item.Name;break;
                    case 1:e.Value=item.Code;break;
                    case 2:e.Value=ui.Text(item.Category);break;
                    case 3:e.Value=item.StackLimit>1 ? item.StackLimit.ToString() : "—";break;
                }
            };
            box.Controls.Add(grid,0,1);box.Controls.Add(description,1,1);
            var bottom=ReferenceUi.Table(5);bottom.Padding=new Padding(0,7,0,0);Columns(bottom,-100,54,98,132,132);
            target.AutoEllipsis=true;bottom.Controls.Add(target,0,0);bottom.Controls.Add(ReferenceUi.Caption("數量"),1,0);
            ReferenceUi.StyleNumber(quantity);bottom.Controls.Add(quantity,2,0);
            add=Command("加入角色背包","CatalogAdd",delegate {WithErrors(AddCatalogItem);},true);
            clone=Command("以此物品為範本","CatalogTemplate",delegate {WithErrors(CreateFromCatalog);});
            bottom.Controls.Add(add,3,0);bottom.Controls.Add(clone,4,0);box.Controls.Add(bottom,0,2);box.SetColumnSpan(bottom,2);
            Controls.Add(box);
            BuildDesignPage();
            query.TextChanged+=delegate {if(!updating)FilterCatalog();};
            category.SelectedIndexChanged+=delegate {if(!updating)FilterCatalog();};
            grid.CurrentCellChanged+=delegate {if(!updating)SelectCatalogItem();};
            status.Click+=delegate
            {
                if(catalog!=null && catalog.Warnings.Count>0)MessageBox.Show(this,String.Join(Environment.NewLine,catalog.Warnings.Take(30).Select(ui.ResourceWarning)),ui.Text("資源讀取提醒"));
            };
            SetContext(null,null,null);
            Disposed+=delegate { tips.Dispose(); };
        }

        public void SetContext(string gameId,string gameInstall,ResourceCatalog current)
        {
            bool otherGame=!String.Equals(game,gameId,StringComparison.OrdinalIgnoreCase);
            bool changed=otherGame || (!String.IsNullOrEmpty(lastNonemptyInstall) && !String.IsNullOrEmpty(gameInstall) &&
                 !String.Equals(lastNonemptyInstall,gameInstall,StringComparison.OrdinalIgnoreCase));
            if(otherGame) lastNonemptyInstall=null;
            if(!String.IsNullOrEmpty(gameInstall))lastNonemptyInstall=gameInstall;
            bool keepPending=false;
            if(!changed && draft!=null && current!=null)
            {
                try { editor.Commit(); }
                catch(InvalidDataException) { dirtyDesign=true;keepPending=true; }
            }
            string oldCategory=changed ? null : category.SelectedItem as string;
            updating=true;
            try
            {
                game=gameId;install=gameInstall;catalog=current;
                ordered=current==null ? new List<ItemInfo>() : current.Items.OrderByDescending(Inventory.CanAdd)
                    .ThenBy(i=>i.Name,StringComparer.CurrentCultureIgnoreCase).ThenBy(i=>i.Code,StringComparer.OrdinalIgnoreCase).ToList();
                category.Items.Clear();category.Items.Add("全部類別");
                category.Items.AddRange(ordered.Select(i=>i.Category).Distinct().OrderBy(k=>k,StringComparer.CurrentCultureIgnoreCase).ToArray());
                category.SelectedIndex=oldCategory!=null && category.Items.Contains(oldCategory) ? category.Items.IndexOf(oldCategory) : 0;
                if(changed)query.Clear();
                RenderCatalogStatus();
                textSource.Enabled=!String.IsNullOrEmpty(install);
                UpdateDesignContext(changed,keepPending);
            }
            finally {updating=false;}
            FilterCatalog();
            UpdateDesignButtons();
        }
        void PickTextTable()
        {
            if(String.IsNullOrEmpty(install))return;
            if(CustomDialogPath==null) { BrowseTextTable(); return; }
            var menu=new ContextMenuStrip();
            menu.Items.Add(ui.Text("選擇其他文字檔…"),null,delegate {BrowseTextTable();});
            menu.Items.Add(ui.Text("使用遊戲原本的文字檔"),null,delegate {if(CustomDialogRequested!=null)CustomDialogRequested(null);});
            menu.Closed+=delegate {BeginInvoke(new Action(menu.Dispose));};
            menu.Show(textSource,new Point(0,textSource.Height));
        }
        void BrowseTextTable()
        {
            using(var dialog=new OpenFileDialog {Title=ui.Text("選擇圖鑑用的 dialog.tlk"),Filter=ui.English ? "Game text (*.tlk)|*.tlk" : "遊戲文字表 (*.tlk)|*.tlk",FileName="dialog.tlk",
                InitialDirectory=CustomDialogPath!=null ? Path.GetDirectoryName(CustomDialogPath) : install})
                if(dialog.ShowDialog(FindForm())==DialogResult.OK && CustomDialogRequested!=null)CustomDialogRequested(dialog.FileName);
        }
        ItemInfo SelectedItem()
        {
            var cell=grid.CurrentCell;
            return cell==null || cell.RowIndex<0 || cell.RowIndex>=visible.Count ? null : visible[cell.RowIndex];
        }
        void FilterCatalog()
        {
            string term=query.Text.Trim(),cat=category.SelectedIndex>0 ? category.SelectedItem as string : null;
            var selected=SelectedItem();
            updating=true;
            try
            {
                visible=ordered.Where(i=>(cat==null || i.Category==cat) &&
                    (term.Length==0 || i.Name.IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0 || i.Code.IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0)).ToList();
                grid.RowCount=visible.Count;
                if(visible.Count>0)
                {
                    int pos=selected==null ? 0 : visible.IndexOf(selected);
                    grid.CurrentCell=grid.Rows[Math.Max(0,pos)].Cells[0];
                }
                grid.Invalidate();
            }
            finally {updating=false;}
            SelectCatalogItem();
        }
        internal void SetRecipient(string actorName,Actor actor=null)
        {
            recipient=actorName ?? "";recipientActor=actor;UpdateBag();
        }
        void UpdateBag()
        {
            bag=null;
            if(recipientActor!=null)
            {
                try {bag=new Inventory(recipientActor.Creature);}
                catch(InvalidDataException) { }
            }
            SelectCatalogItem();UpdateDesignButtons();
        }
        void SelectCatalogItem()
        {
            var item=SelectedItem();
            int maximum=bag==null ? 0 : bag.MaximumAdd(item);
            quantity.Maximum=Math.Max(1,maximum);
            quantity.Enabled=maximum>1;
            add.Enabled=maximum>0;
            clone.Enabled=item!=null && catalog!=null;
            target.Text=bag==null ? ui.Text("開啟存檔後可將物品加入角色背包。") : ui.Text("加入「")+recipient+ui.Text("」　｜　可用格 ")+bag.FreeSpaces;
            if(item==null){description.Clear();return;}
            var text=new StringBuilder().Append(item.Name).Append("  [").Append(item.Code).AppendLine("]")
                .Append(ui.Text(item.Category)).Append(ui.Text("　｜　價格 ")).Append(item.Price).Append(ui.Text("　｜　重量 ")).Append(item.Weight).AppendLine()
                .AppendLine(String.Join("　｜　",ItemDescriptionNumbers.InventoryFlags(item.Flags).Select(ui.Text)));
            foreach(var ability in item.Abilities)
            {
                if(ability.UseLocation==1 && (ability.AttackType==1 || ability.AttackType==2 || ability.AttackType==4))
                {
                    string type=ability.AttackType==4 ? ui.Text("發射器") : ability.AttackType==1 ? ui.Text("近戰") : ui.Text("遠程");
                    text.Append(type).Append("　");
                    string ammunition=ItemDescriptionNumbers.DescribeAttackAmmunition(ability,ui);
                    if(ammunition!=null)text.Append(ammunition).Append("　");
                    if(ability.AttackType==4)text.Append(ui.Text("傷害依彈藥而定"));
                    else text.Append(ui.Text("傷害 ")).Append(ability.DiceCount).Append("D").Append(ability.DiceSize)
                        .Append(ability.DamageBonus>=0 ? "+" : "").Append(ability.DamageBonus);
                    text.Append(ui.Text("　命中 ")).Append(ability.ToHitBonus).Append(ui.Text("　射程 ")).Append(ability.Range).AppendLine();
                }
                else if(ability.Charges!=0)text.Append(ui.Text("使用次數 ")).Append(ability.Charges).AppendLine();
            }
            if(!Inventory.CanAdd(item))text.AppendLine(ui.Text("原始物品無法直接加入背包，可在此建立設計。"));
            if(item.IsLoose)text.AppendLine(ui.Text("來源為遊戲覆寫資源。"));
            text.AppendLine().Append((item.Description ?? "").Replace("\r\n","\n").Replace('\r','\n').Replace("\n",Environment.NewLine));
            description.Text=text.ToString();
        }
        void AddCatalogItem()
        {
            ItemInfo item=SelectedItem();
            if(item==null || !add.Enabled || AddRequested==null)return;
            AddRequested(item,(int)quantity.Value); UpdateBag();
        }
        void WithErrors(Action operation)
        {
            try { operation(); }
            catch(Exception ex){MessageBox.Show(FindForm(),ui.Message(ex.Message),ui.Text("物品編輯"),MessageBoxButtons.OK,MessageBoxIcon.Information);}
        }
    }
}
