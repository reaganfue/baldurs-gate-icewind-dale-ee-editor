using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace ThreeRealms
{
    // Use a scratch build directory and an isolated BG2EE GAM. No game or profile writes.
    internal static class EnglishToolsChecks
    {
        static readonly List<string> gaps=new List<string>();
        static void Check(string text,string where)
        {
            if(text!=null && text.Any(c=>c>='\u3400' && c<='\u9fff'))
                gaps.Add(where+" "+text);
        }
        static void Inspect(Control node)
        {
            Check(node.AccessibleName,node.Name+" accessibility");
            Check(node.AccessibleDescription,node.Name+" help");
            var grid=node as DataGridView;
            if(grid!=null)
            {
                foreach(DataGridViewColumn col in grid.Columns) Check(col.HeaderText,grid.Name);
                foreach(DataGridViewRow row in grid.Rows)
                    foreach(DataGridViewCell cell in row.Cells)
                    {
                        Check(Convert.ToString(cell.FormattedValue),grid.Name);
                        Check(cell.ToolTipText,grid.Name+" tooltip");
                    }
                return;
            }
            var choice=node as ComboBox;
            if(choice!=null && choice.Name!="UiLanguage")
                foreach(var item in choice.Items) Check(choice.GetItemText(item),choice.Name);
            if(!(node is TextBox) || ((TextBox)node).ReadOnly)
                Check(node.Text,node.Name);
            foreach(Control child in node.Controls) Inspect(child);
        }
        static void Need(bool ok,string reason)
        {
            if(!ok) throw new InvalidDataException(reason);
        }
        static T Find<T>(Control root,string name) where T:Control
        {
            return root.Controls.Find(name,true).OfType<T>().Single();
        }
        static void Dialogs(UiLanguage ui,SaveData save,string game,Control owner)
        {
            var rules=StoryCatalog.Story("BG2EE").ToArray();
            var byKey=rules.ToDictionary(x=>x.Key,StringComparer.OrdinalIgnoreCase);
            Func<string,StoryRule> find=k=>byKey.ContainsKey(k) ? byKey[k] : null;
            Func<string,WorldEntry> entry=k=>new WorldEntry(k,save.Globals.Find(k),null,true,null);
            var check=new WorldReference("TEST.BCS","判斷","判斷本值 = 1",1,GlobalComparison.Equal);
            var condition=new SectionCondition("AERIEROMANCEACTIVE",check);
            var block=new ReferenceSection("腳本條件",3,new[]{condition});
            block.AttachActions(new List<SectionAction>{new SectionAction("TEST",new WorldReference(
                "TEST.BCS","寫入","將本值設為 2",2),1)});
            using(var section=new SectionDialog(owner.Font,new[]{block},check,entry,"source","other",find,null,ui))
            {
                Inspect(section);
                Need(Find<ComboBox>(section,"SectionPicker").Text.Contains("Script check 3"),"Wrong section");
                Find<TabControl>(section,"SectionPages").SelectedIndex=1;
                Inspect(section);
            }
            using(var review=new ProgressDialog(owner.Font,"target","other",rules.Select(r=>entry(r.Key)),
                rules,find,null,false,ui))
            {
                var group=Find<ComboBox>(review,"ReviewGroup");
                group.SelectedIndex=6;
                Need(Find<DataGridView>(review,"ReviewList").RowCount==StoryCatalog.BranchGroups(rules).Count(),
                    "English all-branches filter must use underlying category");
                Inspect(review);
            }
            using(var related=new RelatedDialog(owner.Font,find(condition.Name),find,save.Globals,null,"slot",language:ui))
            {
                var choice=Find<ComboBox>(related,"RelatedChoice");
                Need(choice.Items.Count>1,"Expected editable choices");
                choice.SelectedIndex=1;
                Inspect(related);
            }
            using(var items=new ImportItemsDialog(null,"source","unavailable",save,"slot",owner.Font,ui))
            {
                Inspect(items);
                Need(Find<DataGridView>(items,"ImportItemsList").RowCount==ImportItem.Rules.Length,"Lost item");
            }
            using(var drizzt=new DrizztDialog(null,"source","unavailable",save,"slot",owner.Font,false,ui))
                Inspect(drizzt);
            foreach(string id in new[]{"BGEE","BG2EE","IWDEE"})
            {
                var all=StoryCatalog.Story(id).ToArray();
                var roster=StoryCatalog.Npcs(id,save,null,null).ToArray();
                foreach(var rule in all.Concat(roster))
                {
                    Check(ui.Caption(rule.Title),id+" title");
                    Check(ui.Sources(rule.Sources),id+" source");
                    Check(ui.Text(rule.Category),id+" category");
                    Check(ui.Detail(rule.Description),id+" details");
                }
                var histories=NpcHistory.For(roster,all,NpcPortrait.For(id),save.Globals,null);
                foreach(var pair in NpcRelation.For(id))
                {
                    using(var map=new NpcRelationDialog(owner.Font,id,pair.Left,histories,all,
                        save.Globals,null,"slot",null,()=>true,pair.Keys[0],ui,pair.Right))
                    {
                        Inspect(map);
                        var detail=Find<TextBox>(map,"RelationDetail");
                        Need(detail.Text.Contains(pair.Keys[0]),"Lost selected relationship "+pair.Keys[0]);
                        var picker=map.Controls.Find("UiLanguage",true).OfType<ComboBox>().FirstOrDefault();
                        if(picker==null) {gaps.Add("Missing language picker "+id); continue;}
                        picker.SelectedIndex=0;
                        Need(detail.Text.Contains(pair.Note),"Chinese relationship lost "+pair.Keys[0]);
                        picker.SelectedIndex=1;
                        Need(detail.Text.Contains(pair.Keys[0]),"Switch changed relationship "+pair.Keys[0]);
                        Inspect(map);
                    }
                }
            }
            if(game==null) return;
            var data=ResourceCatalog.Open(game,"en_US");
            var index=WorldReferences.Load(game,"en_US");
            Need(index.Readable,"No script index");
            var route=new DialogueRoute("TEST.DLG",3,2,4,5,true,9,"",0,new[]{condition},new SectionCondition[0],block.Actions);
            using(var dialogue=new DialogueDialog(owner.Font,new[]{route},check,entry,"slot",null,find,null,data,index,save.Globals,null,ui))
            {
                Inspect(dialogue);
                Need(Find<TextBox>(dialogue,"DialogueActor").Text.EndsWith(data.GetText(4)),"Game text changed");
            }
            using(var search=new DialogueSearchDialog(owner.Font,index,data,"slot",ui)) Inspect(search);
            using(var discovery=new StoryDiscovery(owner.Font,"BG2EE",data,index,save.Globals,ui)) Inspect(discovery);
            foreach(var name in index.Names)
                foreach(var reference in index.Details(name))
                    Check(ui.Evidence(reference.Expression),"script "+reference.Source);
        }

        static void BrokenDesign(UiLanguage ui,ComboBox language)
        {
            string folder=ItemWorkshop.DesignsRoot("BG2EE");
            Directory.CreateDirectory(folder);
            string code="Z7"+Guid.NewGuid().ToString("N").Substring(0,6).ToUpperInvariant();
            string path=Path.Combine(folder,code+".xml");
            using(var stream=new FileStream(path,FileMode.CreateNew,FileAccess.Write))
            using(var writer=new StreamWriter(stream)) writer.Write("<design game='BGEE'/>");
            try
            {
                using(var items=new ItemsView())
                {
                    items.BindLanguage(ui);
                    items.SetContext("BG2EE",null,null);
                    var list=(ListBox)typeof(ItemsView).GetField("saved",System.Reflection.BindingFlags.NonPublic |
                        System.Reflection.BindingFlags.Instance).GetValue(items);
                    Func<string> row=()=>list.Items.Cast<object>().Select(list.GetItemText).Single(t=>t.StartsWith(code));
                    string original=row();
                    Need(original.Contains("物品設計與遊戲或檔名不符"),"Wrong design fixture");
                    language.SelectedIndex=1;
                    Check(row(),"Saved design error after switch");
                    string zh=null,en=null;
                    items.StatusMessage+=(a,b)=>{zh=a;en=b;};
                    list.SelectedIndex=list.Items.Cast<object>().ToList().FindIndex(t=>list.GetItemText(t).StartsWith(code));
                    if(zh==null || !zh.Contains(original) || en==null || !en.Contains(row()))
                        gaps.Add("Design error message lost: "+zh+" / "+en);
                    Check(en,"Selected design error");
                    language.SelectedIndex=0;
                    Need(row()==original,"Design diagnostic changed after round trip");
                }
            }
            finally {File.Delete(path);}
        }

        [STAThread]
        static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            var prefs=new Preferences();
            var ui=prefs.Ui;
            var original=File.ReadAllBytes(args[0]);
            var save=SaveData.Parse((byte[])original.Clone());
            using(var language=ui.Picker())
            using(var world=new WorldStateView(prefs))
            {
                BrokenDesign(ui,language);
                Check(new UiLanguage("en").Message("最低力量超出可儲存的範圍。"),"Item minimum");
                var legacy=world.Controls.Find("DrizztChoice",true).Single();
                Control page=legacy;
                while(!(page is InheritanceView)) page=page.Parent;
                var view=(InheritanceView)page;
                view.SetContext("BG2EE",save,"BG2-test");
                var choice=(ComboBox)legacy;
                choice.SelectedIndex=2;
                var button=Find<Button>(view,"ViewImportItems");
                string chinese=button.Text;
                language.SelectedIndex=1;
                Inspect(view);
                Dialogs(ui,save,args.Length>1 ? args[1] : null,view);
                Check(ui.Message("找不到隨附的 WeiDU 251.00，或執行檔未通過完整性檢查。"),"WeiDU warning");
                Check(ui.Message("WeiDU 語系是 en_US。請在圖鑑切換至相同語系再套用。"),"WeiDU language");
                Check(ui.Message("遊戲已有 WeiDU 模組。《龍矛圍城》必須先整合，請先核對模組順序與備份。"),"DLC warning");
                Check(ui.Message("這條效果的格式不支援編輯數值。\r\nParameter name: effect"),"Effect exception");
                const string path=@"D:\資料\力量\game";
                Need(ui.Message("遊戲內含連結資料夾，無法確保備份完整："+path).EndsWith(path),"Changed path");
                string nested=ui.Message("備份未完成，尚未整合遊戲。請勿使用這份暫存備份還原：\r\n"+
                    path+".partial\r\n遊戲內容與備份不一致，請等更新完成再重試。");
                Need(nested.Contains("\r\n"+path+".partial\r\n"),"Backup path changed");
                Check(nested.Replace(path,""),"Nested backup error");
                Check(ui.Text("對話分支"),"Dialogue");
                Check(ui.Text("檢查進度"),"Progress");
                Check(ui.Text("調整本段條件…"),"Script section");
                Check(ui.Text("選擇要核對的分支"),"Preview");
                Check(ui.Text("待查線索與來源"),"Discovery");
                Check(ui.Text("相關紀錄"),"Related");
                Check(ui.Text("跨代繼承總覽"),"Overview");
                Check(ui.Evidence("可再查上一段（僅列直接接入的對話）"),"Previous dialogue");
                Check(ui.Evidence("設定實際時間計時器，時間參數 21"),"Timer");
                Check(ui.Evidence("檢查計時器的到期時點，對結果取否定"),"Negated timer");
                Check(ui.Message("來源已變更或無法核對，請重新選擇。"),"Source warning");
                Need(!String.IsNullOrWhiteSpace(button.Text) && choice.SelectedIndex==2,"Choice lost");
                language.SelectedIndex=0;
                Need(button.Text==chinese && chinese=="查看物品條件…" && choice.SelectedIndex==2,
                    "Switch back lost original UI or selection");
                Need(save.Bytes.SequenceEqual(original) && File.ReadAllBytes(args[0]).SequenceEqual(original),
                    "Language selection changed save data");
            }
            foreach(string gap in gaps.Distinct()) Console.WriteLine("FAIL "+gap);
            if(gaps.Count!=0) return 1;
            Console.WriteLine("PASS English tools, Traditional Chinese round trip and unchanged selection and save");
            return 0;
        }
    }
}
