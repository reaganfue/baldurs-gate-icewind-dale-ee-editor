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
            }
            Console.WriteLine("PASS English inventory, catalog filter, design, 3 modal cancellations, effect flags, raw story, generated text, ITM and GAM unchanged");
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
            var directory=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"EditorLocale-"+Guid.NewGuid().ToString("N")));
            try
            {
                var path=Path.Combine(directory.CreateSubdirectory("000000001-力量").FullName,"BALDUR.GAM");
                byte[] original=File.ReadAllBytes(args[0]);
                File.WriteAllBytes(path,original);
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
