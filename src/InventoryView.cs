using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace ThreeRealms
{
    public sealed class InventoryView : UserControl
    {
        const string CustomCategory="自製物品";
        readonly BagActorSelector members = new BagActorSelector("背包角色");
        readonly ComboBox category=BagLayout.Choices("加入物品類別"), choices=BagLayout.Choices("要加入背包的物品");
        readonly TextBox search=new TextBox {Dock=DockStyle.Fill,AccessibleName="搜尋加入物品的名稱或代碼"};
        readonly NumericUpDown quantity=BagLayout.Number("加入背包的數量",1,65535);
        readonly Label capacity=ReferenceUi.Caption(""), notice=ReferenceUi.Caption(""), reason=ReferenceUi.Caption("");
        readonly LinkLabel openDesign=new LinkLabel {Text="前往物品設計",Dock=DockStyle.Fill,TextAlign=ContentAlignment.TopLeft,
            LinkColor=ReferenceUi.Muted,Visible=false};
        readonly DataGridView grid=BagLayout.Grid("目前背包",new[]{"位置","物品","代碼","數量","使用次數"},new[]{20,39,18,9,14});
        readonly Button equipment, remove, undo, add;
        readonly Dictionary<Actor, PendingRemoval> removals = new Dictionary<Actor, PendingRemoval>();
        readonly ToolTip hints=new ToolTip();
        readonly ContextMenuStrip gridMenu=new ContextMenuStrip();
        readonly ToolStripMenuItem showEmpty=new ToolStripMenuItem("顯示空欄") {CheckOnClick=true};
        List<ItemInfo> addable=new List<ItemInfo>();
        ItemDesign[] designs=new ItemDesign[0];
        string designGame;
        ResourceCatalog catalog;
        SaveData saveData;
        Actor actor;
        Inventory inventory;
        bool binding;
        UiLanguage ui=new UiLanguage();
        string capacityError;
        internal void BindLanguage(UiLanguage language)
        {
            ui=language;
            ui.BindCaptions(this);
            ui.Format(category);
            choices.FormattingEnabled=true;
            choices.Format+=delegate(object sender,ListControlConvertEventArgs e) {
                var custom=e.ListItem as CustomChoice;
                if(ui.English && custom!=null && custom.status!=null)
                    e.Value="["+ui.Text(custom.status)+"] "+custom.Design;
            };
            grid.CellFormatting+=delegate(object sender,DataGridViewCellFormattingEventArgs e) {
                if(!ui.English || e.RowIndex<0 || !(e.Value is string)) return;
                if(e.ColumnIndex==0) e.Value=DisplayPosition((string)e.Value);
                else if(e.ColumnIndex==1 && grid.Rows[e.RowIndex].Tag==null) e.Value=ui.Text((string)e.Value);
            };
            ui.Observe(this,delegate {
                binding=true;
                try { UiLanguage.RefreshLabels(category); UiLanguage.RefreshLabels(choices); }
                finally {binding=false;}
                showEmpty.Text=ui.Text("顯示空欄");
                hints.SetToolTip(grid,ui.Text("以滑鼠右鍵切換是否顯示空欄。"));
                hints.SetToolTip(undo,ui.Text("復原這位隊員最近一次尚未儲存的物品刪除。"));
                capacity.Text=actor==null ? ui.Text("請先開啟存檔。") :
                    inventory==null ? ui.Text(capacityError) : ui.Text("  可用背包格 ")+inventory.FreeSpaces;
                grid.Invalidate();
                UpdateControls();
            });
        }

        string DisplayPosition(string position)
        {
            if(!ui.English) return position;
            return String.Join(", ",position.Split('、').Select(slot=>{
                foreach(string prefix in new[]{"武器 ","彈藥 ","快捷 ","背包 "})
                    if(slot.StartsWith(prefix,StringComparison.Ordinal))
                        return ui.Text(prefix)+slot.Substring(prefix.Length).Replace("（已選用）",ui.Text("（已選用）"));
                return ui.Text(slot);
            }));
        }
        public event EventHandler Changed;
        internal event Action<string> CustomDesignRequested;

        public InventoryView()
        {
            Dock=DockStyle.Fill; BackColor=Color.White;
            var body=ReferenceUi.Table(2);
            body.Padding=new Padding(16,12,16,12);
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,66)); body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,34));
            body.RowStyles.Add(new RowStyle(SizeType.Absolute,39)); body.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            body.RowStyles.Add(new RowStyle(SizeType.Absolute,32));
            var top=ReferenceUi.Table(6);
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,92)); top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,221));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100)); top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,128));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,128)); top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,110));
            top.Controls.Add(ReferenceUi.Caption("隊伍成員"),0,0); top.Controls.Add(members.Control,1,0);
            top.Controls.Add(capacity,2,0);
            equipment=BagLayout.ActionButton("裝備欄位…",ShowEquipment); remove=BagLayout.ActionButton("刪除物品…",RemoveSelected);
            undo=BagLayout.ActionButton("復原刪除",UndoRemoval);
            undo.Name="UndoRemoval";
            hints.SetToolTip(undo,"復原這位隊員最近一次尚未儲存的物品刪除。");
            top.Controls.Add(equipment,3,0); top.Controls.Add(remove,4,0); top.Controls.Add(undo,5,0);
            body.Controls.Add(top,0,0); body.SetColumnSpan(top,2);
            body.Controls.Add(grid,0,1); reason.ForeColor=ReferenceUi.Muted; reason.AutoEllipsis=true;
            body.Controls.Add(reason,0,2);

            var side=ReferenceUi.Table();
            var sideScroll=new Panel { Dock=DockStyle.Fill, Margin=new Padding(13,3,3,3), BackColor=ReferenceUi.Paper,
                AutoScroll=true, AutoScrollMinSize=new Size(0,360) };
            side.Dock=DockStyle.Top; side.Height=360; side.Padding=new Padding(14,8,14,8); side.BackColor=ReferenceUi.Paper;
            foreach (int h in new[]{37,25,34,25,34,25,37,42,59,26}) side.RowStyles.Add(new RowStyle(SizeType.Absolute,h));
            side.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            var heading=ReferenceUi.Caption("加入物品"); heading.Font=new Font("Microsoft JhengHei UI",12,FontStyle.Bold);
            side.Controls.Add(heading,0,0); side.Controls.Add(ReferenceUi.Caption("類別"),0,1); side.Controls.Add(category,0,2);
            side.Controls.Add(ReferenceUi.Caption("搜尋名稱或代碼"),0,3); side.Controls.Add(search,0,4);
            side.Controls.Add(ReferenceUi.Caption("物品"),0,5); side.Controls.Add(choices,0,6); choices.MaxDropDownItems=14;
            var insert=ReferenceUi.Table(3); insert.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,51));
            insert.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100)); insert.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,115));
            insert.Controls.Add(ReferenceUi.Caption("數量"),0,0); insert.Controls.Add(quantity,1,0);
            add=BagLayout.ActionButton("加入背包",AddSelected,true); insert.Controls.Add(add,2,0); side.Controls.Add(insert,0,7);
            notice.ForeColor=ReferenceUi.Muted; notice.TextAlign=ContentAlignment.TopLeft; notice.Padding=new Padding(0,5,0,0);
            side.Controls.Add(notice,0,8); side.Controls.Add(openDesign,0,9); sideScroll.Controls.Add(side);
            body.Controls.Add(sideScroll,1,1); body.SetRowSpan(sideScroll,2); Controls.Add(body);

            gridMenu.Items.Add(showEmpty); grid.ContextMenuStrip=gridMenu;
            hints.SetToolTip(grid,"以滑鼠右鍵切換是否顯示空欄。");
            showEmpty.CheckedChanged+=delegate { RefreshContents(); };
            grid.CurrentCellChanged+=delegate { if(!binding) UpdateControls(); };
            category.SelectedIndexChanged+=delegate
            {
                if(binding)return;
                if((category.SelectedItem as string)==CustomCategory && search.TextLength!=0)search.Clear();
                else FilterChoices();
            };
            search.TextChanged+=delegate { if(!binding) FilterChoices(); };
            choices.SelectedIndexChanged+=delegate { if(!binding) {quantity.Value=1; UpdateControls();} };
            openDesign.LinkClicked+=delegate {
                var selected=choices.SelectedItem as CustomChoice;
                if(selected!=null && CustomDesignRequested!=null)CustomDesignRequested(selected.Design.Code);
            };
            UpdateCategories(true);
            RefreshContents();
        }

        internal void BindActorSelector(ComboBox source) { members.Bind(source); }
        internal void SetCustomDesigns(string gameId,IEnumerable<ItemDesign> saved)
        {
            bool gameChanged=!String.Equals(designGame,gameId,StringComparison.OrdinalIgnoreCase);
            designGame=gameId;
            designs=saved.Where(d=>String.Equals(d.Game,gameId,StringComparison.OrdinalIgnoreCase))
                .OrderBy(d=>d.Name,StringComparer.CurrentCultureIgnoreCase).ThenBy(d=>d.Code,StringComparer.OrdinalIgnoreCase).ToArray();
            if(gameChanged) UpdateCategories(true);
            if(gameChanged || (category.SelectedItem as string)==CustomCategory)FilterChoices();
        }
        public void SetContext(SaveData save,Actor member,ResourceCatalog resources)
        {
            if(!ReferenceEquals(saveData,save)) removals.Clear();
            saveData=save;
            actor=member; members.Refresh();
            if (!ReferenceEquals(catalog,resources))
            {
                catalog=resources;
                addable=catalog==null ? new List<ItemInfo>() : catalog.Items.Where(Inventory.CanAdd)
                    .OrderBy(i=>i.Name,StringComparer.CurrentCultureIgnoreCase).ThenBy(i=>i.Code,StringComparer.OrdinalIgnoreCase).ToList();
                UpdateCategories(false);
                FilterChoices();
            }
            RefreshContents();
        }

        void UpdateCategories(bool reset)
        {
            string selected=reset ? "全部" : category.SelectedItem as string;
            binding=true;
            try
            {
                category.Items.Clear();
                category.Items.Add("全部");
                category.Items.Add(CustomCategory);
                category.Items.AddRange(addable.Select(i=>i.Category).Where(s=>!string.IsNullOrEmpty(s))
                    .Distinct().OrderBy(s=>s).Cast<object>().ToArray());
                category.SelectedItem=selected!=null && category.Items.Contains(selected) ? selected : "全部";
                if(reset) {search.Clear(); quantity.Value=1;}
            }
            finally {binding=false;}
        }

        sealed class CustomChoice
        {
            internal readonly ItemDesign Design;
            internal readonly ItemInfo Item;
            internal readonly string Notice;
            internal readonly string status;

            internal CustomChoice(ItemDesign design,ResourceCatalog catalog)
            {
                Design=design;
                var installed=catalog==null ? null : catalog.Find(design.Code);
                if(catalog==null)
                {
                    status="圖鑑未載入"; Notice="載入遊戲圖鑑後即可確認是否已套用。";
                }
                else if(installed==null)
                {
                    status="待套用"; Notice="請到「物品設計」按「套用到遊戲」。";
                }
                else if(!Inventory.CanAdd(installed) &&
                    (design.NeedsBackpackFlag || Inventory.CanAdd(design.Inspect())))
                {
                    status="需重新套用"; Notice="此物品沿用了舊範本的攜帶限制。請到「物品設計」重新套用。";
                }
                else if(!Inventory.CanAdd(installed))
                {
                    status="不可加入"; Notice="此物品無法放入一般背包。";
                }
                else if(!design.MatchesInstalled(installed))
                {
                    status="新版待套用"; Notice="遊戲目前使用舊版。請到「物品設計」套用最新版。";
                }
                else Item=installed;
            }

            public override string ToString() { return (status==null ? "" : "【"+status+"】")+Design; }
        }

        static string ChoiceCode(object choice)
        {
            var custom=choice as CustomChoice;
            var item=choice as ItemInfo;
            return custom!=null ? custom.Design.Code : item==null ? null : item.Code;
        }

        ItemInfo SelectedAddable()
        {
            var custom=choices.SelectedItem as CustomChoice;
            return custom!=null ? custom.Item : choices.SelectedItem as ItemInfo;
        }

        void FilterChoices()
        {
            string previous=ChoiceCode(choices.SelectedItem);
            string group=category.SelectedIndex<1 ? null : category.SelectedItem as string;
            string query=search.Text.Trim();
            binding=true; choices.BeginUpdate();
            try
            {
                choices.Items.Clear();
                Func<string,string,bool> matches=(name,code)=>query.Length==0 ||
                    name.IndexOf(query,StringComparison.CurrentCultureIgnoreCase)>=0 ||
                    code.IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0;
                object[] rows=group==CustomCategory
                    ? designs.Where(d=>matches(d.Name,d.Code)).Select(d=>new CustomChoice(d,catalog)).Cast<object>().ToArray()
                    : addable.Where(i=>(group==null || i.Category==group) && matches(i.Name,i.Code)).Cast<object>().ToArray();
                choices.Items.AddRange(rows);
                if(rows.Length>0)choices.SelectedItem=rows.FirstOrDefault(i=>String.Equals(previous,ChoiceCode(i),StringComparison.OrdinalIgnoreCase)) ?? rows[0];
                if(!String.Equals(previous,ChoiceCode(choices.SelectedItem),StringComparison.OrdinalIgnoreCase))quantity.Value=1;
            }
            finally { choices.EndUpdate(); binding=false; }
            UpdateControls();
        }
        void RefreshContents()
        {
            var previous=Selected();
            int slot=previous==null || previous.Slots.Count==0 ? -1 : previous.Slots[0];
            binding=true; inventory=null;
            try
            {
                grid.Rows.Clear();
                if(actor==null) {capacity.Text=ui.Text("請先開啟存檔。"); return;}
                inventory=new Inventory(actor.Creature);
                capacity.Text=ui.Text("  可用背包格 ")+inventory.FreeSpaces;
                foreach (var e in inventory.Entries)
                {
                    var item=Find(e); bool stack=item!=null && item.StackLimit>1;
                    string position=ItemPosition(e);
                    string uses=stack || (e.Charge1==0 && e.Charge2==0 && e.Charge3==0) ? "—" :
                        string.Join(" / ",new[]{e.Charge1,e.Charge2,e.Charge3});
                    int row=grid.Rows.Add(position,item==null ? e.Code : item.Name,e.Code,stack ? e.Charge1.ToString() : item==null ? "—" : "1",uses);
                    grid.Rows[row].Tag=e;
                    if(slot>=0 && e.Slots.Contains(slot)) grid.CurrentCell=grid.Rows[row].Cells[1];
                }
                if(showEmpty.Checked)
                    for(int i=0;i<inventory.Slots.Length;i++)
                        if(inventory.Slots[i]==65535) grid.Rows.Add(inventory.SlotName(i),"（空）","","","");
            }
            catch(InvalidDataException ex){inventory=null; capacity.Text=ui.Text(capacityError=ex.Message);}
            finally {binding=false;UpdateControls();}
        }
        string ItemPosition(InventoryEntry entry)
        {
            return entry.Slots.Count==0 ? "未指派" : string.Join("、",entry.Slots.Select(inventory.SlotName));
        }

        InventoryEntry Selected() { return grid.CurrentRow==null ? null : grid.CurrentRow.Tag as InventoryEntry; }
        ItemInfo Find(InventoryEntry e){ return catalog==null || e==null ? null : catalog.Find(e.Code); }
        void UpdateControls()
        {
            ItemInfo choice=SelectedAddable();
            var custom=choices.SelectedItem as CustomChoice;
            bool customCategory=(category.SelectedItem as string)==CustomCategory;
            category.Enabled=catalog!=null || !String.IsNullOrEmpty(designGame);
            search.Enabled=catalog!=null || customCategory;
            choices.Enabled=choices.Items.Count>0;
            openDesign.Visible=custom!=null && custom.Item==null && CustomDesignRequested!=null;
            int max=inventory.MaximumAdd(choice);
            add.Enabled=max>0; quantity.Maximum=Math.Max(1,max); quantity.Enabled=max>1;
            equipment.Enabled=inventory!=null;
            notice.Text=custom!=null && custom.Notice!=null ? ui.Text(custom.Notice) :
                customCategory && designs.Length==0 ? ui.Text("這款遊戲尚無已儲存的自製物品。") :
                catalog==null ? ui.Text("載入遊戲圖鑑後即可選擇物品。") :
                actor==null ? ui.Text("請先開啟存檔並選擇隊伍成員。") : choice==null ? ui.Text("沒有符合條件的物品。") :
                max==0 ? ui.Text("此角色的背包沒有足夠空間。") :
                choice.StackLimit>1 ? ui.Text("每格最多 ")+choice.StackLimit+ui.Text(" 件。優先補滿相同的堆疊，其餘放入空格。按「儲存存檔」寫入。") :
                ui.Text("每件物品占一格一般背包。加入後請按「儲存存檔」。");
            hints.SetToolTip(choices,choices.SelectedItem==null ? "" : choices.GetItemText(choices.SelectedItem));
            remove.Enabled=inventory!=null && Selected()!=null;
            undo.Enabled=UndoableRemoval()!=null;
            reason.Text=inventory==null ? ui.Text("開啟存檔後可編輯角色物品。") :
                undo.Enabled ? ui.Text("可復原最近一次刪除。按「儲存存檔」會寫入並建立備份。") :
                remove.Enabled ? ui.Text("按「刪除物品…」可移除此筆物品，包含已裝備的物品。") :
                ui.Text("請從左側選取物品。");
            hints.SetToolTip(reason,reason.Text);
        }
        void ShowEquipment()
        {
            if(inventory==null) return;
            using(var dialog=new Form {Text=members.Control.Text+ui.Text("的裝備欄位"),Font=Font,AutoScaleMode=AutoScaleMode.Font,
                ClientSize=new Size(590,385),MinimumSize=new Size(480,350),StartPosition=FormStartPosition.CenterParent,
                MinimizeBox=false,ShowInTaskbar=false})
            {
                var layout=ReferenceUi.Table();layout.Padding=new Padding(12);
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute,32));layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute,40));
                var note=ReferenceUi.Caption(ui.Text("以下為目前存檔的裝備、彈藥與快捷欄狀態。"));note.ForeColor=ReferenceUi.Muted;
                layout.Controls.Add(note,0,0);
                var wear=BagLayout.Grid(ui.Text("裝備欄位"),new[]{ui.Text("欄位"),ui.Text("已配戴物品"),ui.Text("代碼")},new[]{33,47,20});
                for(int s=0;s<inventory.Slots.Length;s++)
                {
                    if(Inventory.IsBackpack(s))continue;
                    var e=inventory.Slots[s]==65535 ? null : inventory.Entries[inventory.Slots[s]];
                    var info=Find(e);
                    wear.Rows.Add(DisplayPosition(inventory.SlotName(s)),e==null ? ui.Text("未配戴") : info==null ? e.Code : info.Name,e==null ? "" : e.Code);
                }
                wear.ClearSelection();layout.Controls.Add(wear,0,1);
                var close=new Button {Text=ui.Text("關閉"),DialogResult=DialogResult.OK,Anchor=AnchorStyles.Right,Width=110};
                layout.Controls.Add(close,0,2); dialog.AcceptButton=dialog.CancelButton=close; dialog.Controls.Add(layout);
                dialog.ShowDialog(this);
            }
        }
        void AddSelected()
        {
            var item=SelectedAddable();
            if(inventory!=null && item!=null) Apply(delegate {return inventory.Add(item,(int)quantity.Value);});
        }
        void RemoveSelected()
        {
            var e=Selected(); var item=Find(e);
            if(inventory==null || e==null) return;
            Actor target=actor;
            Inventory selection=inventory;
            string position=DisplayPosition(ItemPosition(e));
            string name=item!=null ? item.Name : String.IsNullOrWhiteSpace(e.Code) ? ui.Text("未命名物品") : e.Code;
            int available=Inventory.RemovalQuantity(e,item);
            using(var dialog=new Form { Text=ui.Text("刪除背包物品"),ClientSize=new Size(538,available>1 ? 180 : 144),
                Font=Font,BackColor=ReferenceUi.Paper,AutoScaleMode=AutoScaleMode.Dpi,FormBorderStyle=FormBorderStyle.FixedDialog,
                StartPosition=FormStartPosition.CenterParent,MinimizeBox=false,MaximizeBox=false,ShowInTaskbar=false })
            {
                var body=ReferenceUi.Table(2);body.Padding=new Padding(12);
                body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,104));body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
                body.RowStyles.Add(new RowStyle(SizeType.Percent,100));body.RowStyles.Add(new RowStyle(SizeType.Absolute,available>1 ? 36 : 0));
                body.RowStyles.Add(new RowStyle(SizeType.Absolute,36));body.RowStyles.Add(new RowStyle(SizeType.Absolute,38));
                var summary=ReferenceUi.Caption(members.Control.Text+"　"+position+Environment.NewLine+"「"+name+"」"+
                    (item==null ? "" : " ["+e.Code+"]"));
                body.Controls.Add(summary,0,0);body.SetColumnSpan(summary,2);
                var amount=BagLayout.Number(ui.Text("刪除數量"),1,available);
                if(available>1){ body.Controls.Add(ReferenceUi.Caption(ui.Text("刪除數量")),0,1);body.Controls.Add(amount,1,1); }
                var note=ReferenceUi.Caption((available>1 ? ui.Text("這筆堆疊共有 ")+available+ui.Text(" 件。") : "")+ui.Text("按「儲存存檔」時會備份並寫入。"));
                note.ForeColor=ReferenceUi.Muted;body.Controls.Add(note,0,2);body.SetColumnSpan(note,2);
                var buttons=new FlowLayoutPanel {Dock=DockStyle.Fill,FlowDirection=FlowDirection.RightToLeft};
                var confirm=new Button {Text=ui.Text("刪除"),DialogResult=DialogResult.OK,Width=100,Height=29};
                var cancel=new Button {Text=ui.Text("取消"),DialogResult=DialogResult.Cancel,Width=100,Height=29};
                buttons.Controls.Add(confirm);buttons.Controls.Add(cancel);body.Controls.Add(buttons,0,3);body.SetColumnSpan(buttons,2);
                dialog.CancelButton=cancel;dialog.Controls.Add(body);dialog.ActiveControl=cancel;
                if(dialog.ShowDialog(this)==DialogResult.OK)
                {
                    int count=available==1 ? 1 : (int)amount.Value;
                    Apply(delegate {
                        if(!ReferenceEquals(actor,target) || !selection.IsCurrent(target.Creature))
                            throw new InvalidOperationException(ui.Text("角色資料已更新，請重新選取物品。"));
                        return selection.Remove(e.Index,item,count);
                    }, previous => {
                        removals[target]=new PendingRemoval(previous,target.Creature,target.ClearedInventorySlots);
                        if(count==available) target.ClearedInventorySlots |= e.ScriptSlotMask;
                    });
                }
                if(available==1) amount.Dispose();
            }
        }

        sealed class PendingRemoval
        {
            internal readonly byte[] Before, After;
            internal readonly ulong PreviouslyClearedSlots;

            internal PendingRemoval(byte[] before, byte[] after, ulong previouslyClearedSlots)
            {
                Before=before;
                After=(byte[])after.Clone();
                PreviouslyClearedSlots=previouslyClearedSlots;
            }
        }

        PendingRemoval UndoableRemoval()
        {
            PendingRemoval change;
            return inventory!=null && actor!=null && removals.TryGetValue(actor,out change) &&
                Inventory.CanUndoRemoval(actor.Creature,change.After) ? change : null;
        }

        void UndoRemoval()
        {
            PendingRemoval change=UndoableRemoval();
            if(change==null) return;
            Actor target=actor;
            Apply(() => Inventory.UndoRemoval(target.Creature,change.Before,change.After), previous => {
                target.ClearedInventorySlots=change.PreviouslyClearedSlots;
                removals.Remove(target);
            });
        }

        void Apply(Func<byte[]> change, Action<byte[]> afterChange=null)
        {
            try
            {
                if(actor==null || inventory==null || !inventory.IsCurrent(actor.Creature))
                {
                    RefreshContents();throw new InvalidOperationException(ui.Text("角色資料已更新，請重新選取物品。"));
                }
                byte[] previous=actor.Creature;
                actor.Creature=change();
                if(afterChange!=null) afterChange(previous);
                RefreshContents();
                if(Changed!=null)Changed(this,EventArgs.Empty);
            }
            catch(Exception ex)
            {
                if(!(ex is InvalidDataException || ex is InvalidOperationException || ex is ArgumentException || ex is OverflowException))throw;
                MessageBox.Show(this,ui.Message(ex.Message),ui.Text("角色背包"),MessageBoxButtons.OK,MessageBoxIcon.Information);
            }
        }
        protected override void Dispose(bool disposing)
        {
            if(disposing){hints.Dispose();gridMenu.Dispose();}
            base.Dispose(disposing);
        }
    }
}
