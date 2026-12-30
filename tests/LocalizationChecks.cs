using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Windows.Forms;

namespace ThreeRealms
{
    // Run from a fresh build directory. Do not show EditorForm or start its automatic profile discovery.
    internal static class LocalizationChecks
    {
        const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        static T Field<T>(object owner,string name)
        {
            return (T)owner.GetType().GetField(name,Private).GetValue(owner);
        }
        static T Find<T>(Control owner,string name) where T:Control
        {
            return owner.Controls.Find(name,true).OfType<T>().Single();
        }
        static void Need(bool ok,string why)
        {
            if(!ok) throw new InvalidDataException(why);
        }
        static void CloudLabels(string folder,byte[] data)
        {
            string path=Path.Combine(folder,"save_力量.cloud");
            using(var zip=System.IO.Compression.ZipFile.Open(path,System.IO.Compression.ZipArchiveMode.Create))
            using(var stream=zip.CreateEntry("BALDUR.GAM").Open()) stream.Write(data,0,data.Length);
            var slot=Slot.ReadIfSupported(new FileInfo(path));
            using(var editor=new EditorForm())
            {
                typeof(EditorForm).GetField("game",Private).SetValue(editor,GameProfile.All[1]);
                var picker=Find<ComboBox>(editor,"UiLanguage");
                var languages=Find<ComboBox>(editor,"Language");
                var slots=Find<ComboBox>(editor,"Slot");
                picker.SelectedIndex=0;
                typeof(EditorForm).GetMethod("ShowSlots",Private).Invoke(editor,new object[]{new List<Slot>{slot},true,false});
                if(!languages.Items.Contains("zh_CN")) languages.Items.Add("zh_CN");
                languages.SelectedItem="zh_CN";
                foreach(int index in new[]{1,0,1})
                {
                    picker.SelectedIndex=index;
                    string expected=index==1 ? "save_力量 [Steam Cloud copy]" : "save_力量 〔Steam 雲端副本〕";
                    string label=slots.GetItemText(slots.SelectedItem);
                    var status=Find<Label>(editor,"Status");
                    Need(label.StartsWith(expected) && status.Text.Contains(expected),"Wrong cloud caption: "+label+" / "+status.Text);
                    Need((string)languages.SelectedItem=="zh_CN" &&
                        languages.GetItemText(languages.SelectedItem)==(index==1 ? "Simplified Chinese" : "簡體中文"),
                        "Catalog language changed or not relabeled");
                    using(var source=new ReadOnlySlotDialog(GameProfile.All[1],Field<Preferences>(editor,"prefs"),null,
                        "比較存檔",editor.Font))
                        Need(Find<ListBox>(source,"SourceSlots").GetItemText(slot).EndsWith(expected),"Source slot caption");
                }
            }
            Need(Slot.ReadGam(path).SequenceEqual(data),"Cloud GAM changed");
            Console.WriteLine("PASS bilingual Steam labels, literal file name and unchanged catalog language");
        }
        static void SaveChecks(EditorForm editor,ComboBox language,List<Slot> slots,string path)
        {
            var show=typeof(EditorForm).GetMethod("ShowSlots",Private);
            var location=Find<TextBox>(editor,"Source");
            var bytes=File.ReadAllBytes(path);
            File.WriteAllBytes(path,bytes.Take(12).ToArray());
            show.Invoke(editor,new object[]{slots,true,false});
            var status=Find<Label>(editor,"Status");
            Need(status.Text.Contains("不支援這個 GAM 格式"),"Expected a truncated GAM error: "+status.Text);
            language.SelectedIndex=1;
            Need(status.Text.Contains("Unsupported GAM format."),"Cached Chinese error: "+status.Text);
            language.SelectedIndex=0;
            File.WriteAllBytes(path,bytes);
            show.Invoke(editor,new object[]{new List<Slot>(),true,false});
            language.SelectedIndex=1;
            Need(location.Text=="Waiting for the first save","English empty slot: "+location.Text);
            show.Invoke(editor,new object[]{slots,true,false});
            var session=Field<SaveSession>(editor,"session");
            var data=File.ReadAllBytes(path);
            var gold=Find<NumericUpDown>(editor,"Gold");
            gold.Value+=1;
            Need(Find<Button>(editor,"Save").Enabled,"Expected draft");
            var draft=session.Game.Bytes;
            show.Invoke(editor,new object[]{slots,false,true});
            foreach(int next in new[]{0,1})
            {
                language.SelectedIndex=next;
                Need(status.Text.Contains(next==1 ? "Reload before saving" : "重新載入") &&
                    !Find<Button>(editor,"Save").Enabled && location.Text.Contains("力量") &&
                    draft.SequenceEqual(session.Game.Bytes) && data.SequenceEqual(File.ReadAllBytes(path)),
                    "Lost conflict, changed path or wrote to disk");
            }
            var ui=Field<Preferences>(editor,"prefs").Ui;
            Need(ui.Text("確認存檔來源")=="Confirm save source" && ui.Text("另存本機新槽")=="Save a new local copy" &&
                ui.Text("備份驗證失敗，請檢查可用空間。").Contains("Backup verification failed"),"Save prompts");
            // A rescan keeps a dirty slot. Exercise the reload step after the discard decision.
            typeof(EditorForm).GetMethod("LoadSlot",Private).Invoke(editor,new object[]{slots.Single()});
            Need(session!=Field<SaveSession>(editor,"session") && !Find<Button>(editor,"Save").Enabled &&
                data.SequenceEqual(Field<SaveSession>(editor,"session").Game.Bytes),"Reload failed");
            Console.WriteLine("PASS empty save, literal path, dirty conflict, protected save, reload and backup text");
        }
        static void CharacterChecks(EditorForm editor,ComboBox language)
        {
            var party=Find<ComboBox>(editor,"Actor");
            party.SelectedIndex=1;
            var sex=Find<ComboBox>(editor,"CharacterGender");
            Need(sex.Handle!=IntPtr.Zero,"Expected a live identity dropdown");
            var current=sex.SelectedItem;
            var actor=party.SelectedItem;
            var session=Field<SaveSession>(editor,"session");
            var bonus=Find<NumericUpDown>(editor,"bonusStrength");
            var stats=Find<NumericUpDown>(editor,"Strength");
            stats.Value=stats.Value==15 ? 16 : 15;
            var before=session.Game.Bytes;
            foreach(int i in new[]{0,1,0,1})
            {
                language.SelectedIndex=i;
                Need(party.SelectedIndex==1 && party.SelectedItem==actor && sex.SelectedItem==current &&
                    session.Game.Bytes.SequenceEqual(before) && Find<Button>(editor,"Save").Enabled,"Character draft lost");
                Need(sex.AccessibleName==(i==1 ? "Sex" : "性別") &&
                    (i==1 ? new[]{"Male","Female"} : new[]{"男性","女性"}).Contains(sex.Text) &&
                    bonus.AccessibleName==(i==1 ? "Strength bonus" : "力量額外加值") &&
                    Find<Label>(editor,"ClassLevels").Text.Contains(i==1 ? "read only" : "唯讀") &&
                    Find<Label>(editor,"ProficiencyNote").Text.Contains(i==1 ? "proficiencies" : "武器"),
                    "Character controls: "+i+" "+sex.AccessibleName+" "+sex.Text+" "+bonus.AccessibleName+" "+
                    Find<Label>(editor,"ClassLevels").Text+" "+Find<Label>(editor,"ProficiencyNote").Text+" "+sex.GetItemText(current));
            }
            var view=Field<BonusView>(editor,"bonuses");
            byte[] source=session.Game.Actors[1].Creature;
            byte[] old=new byte[source.Length+48];
            source.CopyTo(old,0);
            old[0x33]=0;
            BitConverter.GetBytes(source.Length).CopyTo(old,0x2C4);
            BitConverter.GetBytes(1).CopyTo(old,0x2C8);
            language.SelectedIndex=0;
            view.SetContext(new Actor(old,1,"Test","Test"));
            var message=Field<Label>(view,"message");
            Need(!bonus.Enabled && message.Text.Contains("舊格式效果"),"Expected legacy effect lock: "+message.Text);
            language.SelectedIndex=1;
            Need(!bonus.Enabled && message.Text.Contains("legacy effects"),"Legacy warning: "+message.Text);
            view.SetContext(session.Game.Actors[1]);
            Console.WriteLine("PASS second member, sex, level, proficiencies, bonuses, legacy lock and edited GAM");
        }
        static void ItemChecks(EditorForm editor,ComboBox language,string install)
        {
            var session=Field<SaveSession>(editor,"session");
            var before=session.Game.Bytes;
            var catalog=ResourceCatalog.Open(install,"en_US");
            var items=Field<ItemsView>(editor,"items");
            var pack=Field<InventoryView>(editor,"inventory");
            items.SetContext("BG2EE",install,catalog);
            pack.SetContext(session.Game,session.Game.Actors[1],catalog);
            var category=Field<ComboBox>(items,"category");
            var bagCategory=Field<ComboBox>(pack,"category");
            var item=catalog.Find("SW1H01");
            language.SelectedIndex=0;
            var stack=catalog.Items.First(i=>i.StackLimit>1 && Inventory.CanAdd(i) &&
                Field<Inventory>(pack,"inventory").MaximumAdd(i)>0);
            category.SelectedItem=bagCategory.SelectedItem=item.Category;
            var choices=Field<ComboBox>(pack,"choices");
            choices.SelectedIndex=1;
            var choice=choices.SelectedItem;
            var query=Field<TextBox>(items,"query");
            query.Text=item.Code;
            var grid=Field<DataGridView>(items,"grid");
            var rows=Field<List<ItemInfo>>(items,"visible");
            grid.CurrentCell=grid.Rows[rows.IndexOf(item)].Cells[0];
            bagCategory.SelectedItem=stack.Category;
            choices.SelectedItem=stack;
            typeof(ItemsView).GetMethod("CreateFromCatalog",Private).Invoke(items,null);
            language.SelectedIndex=1;
            string stackHint=Field<Label>(pack,"notice").Text;
            string report=Field<Label>(editor,"note").Text;
            Need(stackHint.Contains("Fill matching stacks") && report.Contains("Loaded "+item.Name),
                "Stack and template switch: "+stackHint+" / "+report);
            Need(Field<TextBox>(items,"description").Text.StartsWith(item.Name) &&
                rows[grid.CurrentRow.Index]==item,"Selected item or raw game name changed");
            bagCategory.SelectedItem=item.Category;
            choices.SelectedItem=choice;
            var design=ItemDesign.FromItem("BG2EE",item);
            typeof(ItemsView).GetMethod("BindDesign",Private).Invoke(items,new object[]{design,true});
            var edit=Field<ItemDesignEditor>(items,"editor");
            var name=Field<TextBox>(edit,"designName");
            var story=Field<TextBox>(edit,"designDescription");
            var preview=Field<TextBox>(edit,"descriptionPreview");
            var type=Field<ComboBox>(edit,"baseDamageType");
            Need(type.Handle!=IntPtr.Zero && category.Handle!=IntPtr.Zero && bagCategory.Handle!=IntPtr.Zero,
                "Expected live item dropdowns");
            var selected=type.SelectedItem;
            name.Text="力量";
            story.Text="儲存存檔 · Strength";
            byte[] bytes=(byte[])design.Data.Clone();
            string generated=preview.Text;
            foreach(int i in new[]{0,1,0,1})
            {
                language.SelectedIndex=i;
                query.Text=item.Code.Substring(0,4);
                query.Text=item.Code;
                Need(category.SelectedItem.Equals(item.Category) && bagCategory.SelectedItem.Equals(item.Category) &&
                    choices.SelectedItem==choice && Field<List<ItemInfo>>(items,"visible").Contains(item) &&
                    Field<List<ItemInfo>>(items,"visible").All(row=>row.Category==item.Category) &&
                    type.SelectedItem==selected && name.Text=="力量" && story.Text=="儲存存檔 · Strength" &&
                    generated==preview.Text && bytes.SequenceEqual(design.Data) && before.SequenceEqual(session.Game.Bytes),
                    "Item, category, type, story, description or bytes changed");
                Need(category.Text==(i==1 ? "Long sword" : "長劍") && bagCategory.Text==category.Text &&
                    Find<Button>(editor,"UndoRemoval").Text==(i==1 ? "Undo" : "復原刪除") &&
                    Find<Button>(editor,"SaveDesign").Text==(i==1 ? "Save item" : "儲存物品") &&
                    story.AccessibleName==(i==1 ? "Item story" : "自製物品敘述") &&
                    type.Text==(i==1 ? "Slashing" : "揮砍"),"Item labels: "+i+" "+story.AccessibleName+" "+bagCategory.Text+" "+category.Text+" / "+type.Text);
            }
            foreach(var action in new[]{"EditEffects","EditActive","EditStrike"})
            {
                string result=null;
                using(var timer=new Timer { Interval=100 })
                {
                    timer.Tick+=delegate {
                        var form=Application.OpenForms.Cast<Form>().FirstOrDefault(f=>f.Modal);
                        if(form==null) return;
                        timer.Stop();
                        if(action=="EditStrike")
                        {
                            Field<TextBox>(form,"spellSearch").Text="__no_spell_matches_this__";
                            if(!Field<Label>(form,"detail").Text.StartsWith("Found 0 spells."))
                            {
                                result=Field<Label>(form,"detail").Text;
                                form.DialogResult=DialogResult.Cancel;
                                return;
                            }
                        }
                        result=form.Text+" / "+String.Join(" / ",Labels(form).Where(v=>v.Length<25));
                        form.DialogResult=DialogResult.Cancel;
                    };
                    timer.Start();
                    typeof(ItemDesignEditor).GetMethod(action,Private).Invoke(edit,null);
                }
                string expected=action=="EditEffects" ? "Item effects" : action=="EditActive" ? "Active abilities" : "On-hit triggers";
                Need(result!=null && result.StartsWith(expected+" · 力量") && result.Contains("Confirm changes") &&
                    result.Contains("Cancel") && bytes.SequenceEqual(design.Data),"Dialog "+action+" "+result);
            }
            byte[] effect=new byte[48];
            effect[2]=1;
            effect[12]=2;
            effect[18]=100;
            effect[36]=3;
            effect[39]=128;
            using(var dialog=new ItemDesignEditor.ItemEffectFieldsDialog(editor.Font,effect,"BG2EE",true,catalog,
                language:new UiLanguage("en")))
            {
                var fields=dialog.Controls.OfType<TableLayoutPanel>().Single().Controls.OfType<ComboBox>().ToList();
                var effects=Field<ComboBox>(dialog,"opcode");
                Need(effects.Items.Count>0 && effects.Items.Cast<EffectValueChoice>()
                    .All(option=>!option.Label.Any(c=>c>='\u3400' && c<='\u9fff')),"Untranslated effect names");
                Field<TextBox>(dialog,"search").Text="Armor Class modifier";
                Need(effects.Items.Cast<EffectValueChoice>().Any(c=>c.Value==0 && c.Label=="Armor Class modifier"),
                    "English effect search failed");
                string options=String.Join("/",fields.Select(c=>c.GetItemText(c.SelectedItem)));
                Need(options.Contains("Self") && options.Contains("While equipped") && options.Contains("Spell + Breath"),
                    "Effect choices: "+options);
                var data=(byte[])dialog.GetType().GetMethod("ReadFields",Private).Invoke(dialog,new object[]{true});
                Need(data.SequenceEqual(effect),"English labels changed effect values or unknown flags");
                CheckPicker(dialog);
                CheckEffectEnglish(dialog);
                var mode=Field<ComboBox[]>(dialog,"parameterMenus")[1];
                mode.SelectedItem=mode.Items.Cast<EffectValueChoice>().Single(c=>c.Value==16);
                CheckEffectEnglish(dialog);
                Need(Field<Label[]>(dialog,"parameterCaptions")[0].Text=="Base AC","AC mode 16 must change the amount field");
                mode.Text="0x04";
                Need(ReadEffect(dialog)[8]==4,"Typed hex code lost");
                var amount=Field<NumericUpDown[]>(dialog,"parameterNumbers")[0];
                // Exercise strict validation before a preview refresh can normalize pending numeric input.
                dialog.GetType().GetField("ready",Private).SetValue(dialog,false);
                amount.Controls.OfType<TextBox>().Single().Text="999999999999";
                try { ReadEffect(dialog); throw new Exception("Invalid amount accepted"); }
                catch(TargetInvocationException error)
                {
                    Need(error.InnerException is InvalidDataException && error.InnerException.Message.Contains("must be between"),
                        "English bounds error "+error.InnerException.Message);
                }
                amount.Controls.OfType<TextBox>().Single().Text="0";
                dialog.GetType().GetField("ready",Private).SetValue(dialog,true);
                mode.Text="invalid";
                try { ReadEffect(dialog); throw new Exception("Invalid effect value accepted"); }
                catch(TargetInvocationException error)
                {
                    Need(error.InnerException is ArgumentException && error.InnerException.Message.Contains("integer"),
                        "Invalid English parameter error "+error.InnerException.Message);
                }
            }
            foreach(ushort code in new ushort[]{12,25,101,146,179,206,309,344,65535})
            {
                ItemBytes.PutU16(effect,0,code);
                ItemBytes.PutU32(effect,8,code==344 ? 4u : code==12 ? 70001u : 0u);
                using(var dialog=new ItemDesignEditor.ItemEffectFieldsDialog(editor.Font,effect,"BG2EE",true,catalog,
                    language:new UiLanguage("en")))
                {
                    Field<CheckBox>(dialog,"advanced").Checked=true;
                    CheckEffectEnglish(dialog);
                    Need(ReadEffect(dialog).SequenceEqual(effect),"English round trip #"+code);
                    if(code==206)
                    {
                        var resource=Field<TextBox>(dialog,"resource");
                        foreach(string id in new[]{"SPWI304","ZZXX1234"})
                        {
                            resource.Text=id;
                            CheckEffectEnglish(dialog);
                            Need(Field<TextBox>(dialog,"preview").Text.Contains(id),"Stale preview "+id);
                            Need(!Field<TextBox>(dialog,"preview").Text.Replace("\r\n","").Contains("\n"),"Unformatted preview lines "+id);
                        }
                    }
                }
            }
            Console.WriteLine("PASS English inventory, catalog filter, design, 3 modal cancellations, effect flags, raw story, generated text, ITM and GAM unchanged");
        }
        static void CheckPicker(Form dialog)
        {
            var opcode=Field<ComboBox>(dialog,"opcode");
            var search=Field<TextBox>(dialog,"search");
            search.Text="206";
            opcode.SelectedItem=opcode.Items.Cast<EffectValueChoice>().Single(c=>c.Value==206);
            Field<TextBox>(dialog,"resource").Text="SPWI304";
            string state=null;
            using(var timer=new Timer{Interval=50})
            {
                timer.Tick+=delegate {
                    var picker=Application.OpenForms.OfType<EffectReferencePicker>().FirstOrDefault();
                    if(picker==null) return;
                    timer.Stop();
                    var list=Field<ListView>(picker,"results");
                    state=picker.Text+" / "+list.Columns[0].Text+" / "+Field<Label>(picker,"status").Text;
                    picker.DialogResult=DialogResult.Cancel;
                };
                timer.Start();
                dialog.GetType().GetMethod("ChooseResource",Private).Invoke(dialog,null);
            }
            Need(state!=null && state.StartsWith("Select ") && state.Contains("Name or text") &&
                state.Contains("Matches"),"Resource picker "+state);
            search.Text="Armor Class modifier";
            opcode.SelectedItem=opcode.Items.Cast<EffectValueChoice>().Single(c=>c.Value==0);
        }
        static byte[] ReadEffect(Form dialog)
        {
            return (byte[])dialog.GetType().GetMethod("ReadFields",Private).Invoke(dialog,new object[]{true});
        }
        static void CheckEffectEnglish(Form dialog)
        {
            string id=dialog.Text;
            var menus=Field<ComboBox[]>(dialog,"parameterMenus");
            var captions=Field<Label[]>(dialog,"parameterCaptions");
            Action<string,string> check=(where,text)=>{
                Need(String.IsNullOrEmpty(text) || !text.Any(c=>c>='\u3400' && c<='\u9fff'),id+" / "+where+" / "+text);
            };
            string preview=Field<TextBox>(dialog,"preview").Text;
            Need(!String.IsNullOrWhiteSpace(preview),id+" empty preview");
            check("preview",preview);
            check("help",Field<Label>(dialog,"help").Text);
            check("reference",Field<TextBox>(dialog,"resource").AccessibleDescription);
            for(int i=0;i<3;i++)
            {
                check("field "+i,captions[i].Text);
                check("hint "+i,menus[i].AccessibleDescription);
                if(!Field<bool[]>(dialog,"parameterHasMenu")[i]) continue;
                foreach(EffectValueChoice choice in menus[i].Items)
                {
                    check("option "+i+" #"+choice.Value,choice.ToString());
                    check("option help "+i+" #"+choice.Value,choice.Help);
                }
            }
        }
        static void StoryChecks(SaveData save)
        {
            var ui=new UiLanguage("en");
            foreach(string game in new[]{"BGEE","BG2EE"})
            {
                var rules=StoryCatalog.Story(game).ToArray();
                var people=NpcPortrait.For(game);
                var history=NpcHistory.For(StoryCatalog.Npcs(game,save,null,null).ToArray(),rules,people,save.Globals,null);
                bool first=game=="BGEE";
                var flows=QuestFlow.For(game).ToArray();
                using(var map=new QuestFlowDialog(System.Drawing.SystemFonts.MessageBoxFont,game,flows,rules,null,
                    "Copy",null,save.Globals,null,false,null,new Dictionary<string,List<string>>(),null,null,ui))
                {
                    foreach(string query in first ? new[]{"The Rise of Sarevok"} :
                        new[]{"Finding Irenicus in Hell","Romance Eligibility and Harper Events"})
                    {
                        Field<TextBox>(map,"query").Text=query;
                        var list=Field<ListBox>(map,"list");
                        var flow=list.SelectedItem as QuestFlow;
                        Need(flow!=null && ui.Text(flow.Title).Contains(query),"English map search "+query);
                        for(int step=0;step<flow.Steps.Length;step++)
                        {
                            map.GetType().GetMethod("SelectStep",Private).Invoke(map,new object[]{step});
                            var node=flow.Steps[step];
                            string detail=Field<TextBox>(map,"detail").Text;
                            Need(Field<TextBox>(map,"keyText").Text==node.Key && detail.Contains(node.Source) &&
                                detail.Contains(ui.Text(node.Title)) && !detail.Any(c=>c>='\u3400' && c<='\u9fff'),
                                "Map detail "+query+" / "+node.Key+" / "+detail);
                        }
                    }
                }
                string id=first ? "MINSC" : "C6DRIZZ";
                string key=first ? "HELPMINSC" : "DRIZZTFIGHTBODHI";
                string name=first ? "Minsc" : "Drizzt (return journey)";
                string eventName=first ? "Rescuing Dynaheir" : "Joining the fight against Bodhi";
                var entry=history.Single(p=>p.Script==id);
                Need(ui.Text(entry.Name)==name && entry.MatchIndex(name,UiLanguage.StoryTitle)==0 &&
                    entry.Records[entry.MatchIndex(eventName,UiLanguage.StoryTitle)].Key==key,"NPC lookup "+id);
                using(var page=new StoryView(false,ui))
                {
                    page.SetContext(game,save,null,rules,null,null);
                    Field<TextBox>(page,"search").Text=eventName;
                    Need(page.SelectedKey==key,"English story search "+key);
                    Field<TextBox>(page,"search").Text=first ? "Ducal Palace and final confrontation" : "Jaheira · Romance eligibility";
                    Need(page.SelectedKey==(first ? "SAREVOKBEHAVIOR" : "JAHEIRAMATCH"),"English event lookup "+game);
                }
                foreach(string test in first ? new[]{"SAREVOK/Armored Figure","SSDOPPLE/Doppelganger"} :
                    new[]{"WILSON/Grizzly Bear","SOLAR/Fallen Solar","CHTAZ01/Tamoko"})
                {
                    string[] pair=test.Split('/');
                    Need(history.Single(p=>p.Script==pair[0]).MatchIndex(pair[1],UiLanguage.StoryTitle)==0,
                        "Missing English alias "+test);
                }
                if(!first) Need(history.Single(p=>p.Script=="SAREVOK").MatchIndex("Armored Figure",UiLanguage.StoryTitle)<0,
                    "BGEE alias leaked into BG2EE");
            }
            Console.WriteLine("PASS English story and linked NPC history search for both catalogs");
        }

        static IEnumerable<string> Labels(Control root)
        {
            if(root is Label || root is ButtonBase || root is TabPage || root is GroupBox || root is Form)
                yield return root.Text;
            var grid=root as DataGridView;
            if(grid!=null)
                foreach(DataGridViewColumn column in grid.Columns) yield return column.HeaderText;
            foreach(Control child in root.Controls)
            {
                if(child is WorldStateView) continue;
                foreach(string label in Labels(child)) yield return label;
            }
        }
        static void CheckCaptions(EditorForm editor,ComboBox language)
        {
            // Render the selected game title before capturing the source controls.
            language.SelectedIndex=1;
            language.SelectedIndex=0;
            var original=Labels(editor).ToArray();
            language.SelectedIndex=1;
            var labels=Labels(editor).ToArray();
            Need(original.Length==labels.Length,"Control count changed when switching language");
            var fields=Enumerable.Range(0,original.Length).Where(i=>!String.IsNullOrWhiteSpace(original[i])).ToArray();
            var gaps=fields.Where(i=>String.IsNullOrWhiteSpace(labels[i]) ||
                labels[i].Any(c=>c>='\u3400' && c<='\u9fff')).Select(i=>original[i]).ToArray();
            Console.WriteLine("Editor captions {0}/{1}",fields.Length-gaps.Length,fields.Length);
            Need(fields.Length>0 && gaps.Length==0,"Untranslated captions: "+String.Join(" / ",gaps));
        }

        [STAThread]
        static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            const string pathHint = @"X:\Test\000000012-Edited\BALDUR.GAM";
            string notice = UiLanguage.EnglishMessage("這份雲端草稿已另存，請先核對本機槽：" + pathHint);
            Need(notice.Contains("already saved") && notice.EndsWith(pathHint), "Cloud retry needs a translated destination");
            const string busy = "其他修改器正在建立槽位，請稍後再試。";
            const string full = "沒有可用的本機存檔槽位編號。";
            var english = new UiLanguage("en");
            var chinese = new UiLanguage("zh-Hant");
            string wait = english.Message(busy), limit = english.Message(full);
            Need(wait.Contains("Another editor") && wait.Contains("try again") &&
                limit.Contains("slot number") && !limit.Contains("try again") &&
                chinese.Message(busy)==busy && chinese.Message(full)==full,
                "Cloud copy must distinguish a busy editor from exhausted slot numbers: " + wait + " / " + limit);
            Console.WriteLine("PASS local slot contention and slot limit in both languages");
            const string backupPath = @"X:\Test\game";
            string pending = UiLanguage.EnglishMessage("上次整合《龍矛圍城》尚未完成核對。請先保留現況，依使用說明檢查備份，勿重複安裝。\r\n"+backupPath);
            string partial = UiLanguage.EnglishMessage("備份未完成，尚未整合遊戲。請勿使用這份暫存備份還原：\r\n"+backupPath+".partial\r\nlocked");
            string failed = UiLanguage.EnglishMessage("I/O error\r\n整合未通過核對，已停止套用。請保留現況與完整備份：\r\n"+backupPath);
            Need(pending.Contains("Do not reinstall") && pending.EndsWith(backupPath) &&
                partial.Contains("Do not restore") && partial.EndsWith(backupPath+".partial\r\nlocked") &&
                failed.Contains("Keep") && failed.StartsWith("I/O error") && failed.EndsWith(backupPath),
                "Missing English merge recovery instructions or lost paths");
            var directory=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"EditorLocale-"+Guid.NewGuid().ToString("N")));
            try
            {
                var path=Path.Combine(directory.CreateSubdirectory("000000001-力量").FullName,"BALDUR.GAM");
                byte[] original=File.ReadAllBytes(args[0]);
                File.WriteAllBytes(path,original);
                CloudLabels(directory.FullName,original);
                var slots=GameProfile.DiscoverSlots(new[]{path});
                Need(slots.Count==1,"Isolated fixture not found");
                using(var editor=new EditorForm())
                {
                    typeof(EditorForm).GetField("game",Private).SetValue(editor,GameProfile.All[1]);
                    var language=Find<ComboBox>(editor,"UiLanguage");
                    CheckCaptions(editor,language);
                    language.SelectedIndex=0;
                    SaveChecks(editor,language,slots,path);
                    CharacterChecks(editor,language);
                    ItemChecks(editor,language,args[1]);
                    StoryChecks(Field<SaveSession>(editor,"session").Game);
                }
                Need(original.SequenceEqual(File.ReadAllBytes(path)) && original.SequenceEqual(File.ReadAllBytes(args[0])),
                    "GAM changed on disk");
                return 0;
            }
            catch(Exception e) {Console.Error.WriteLine(e);return 1;}
            finally {directory.Delete(true);}
        }
    }
}
