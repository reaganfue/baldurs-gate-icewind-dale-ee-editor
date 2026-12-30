using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal sealed partial class ItemDesignEditor
    {
        private static string SpellCode(ItemActiveAbility ability)
        {
            foreach (byte[] record in ability.Effects)
                if (ItemBytes.U16(record,0)==146 || ItemBytes.U16(record,0)==148)
                    return System.Text.Encoding.ASCII.GetString(record,0x14,8).Split('\0')[0];
            return "";
        }
        private static string ActiveSkillName(ResourceCatalog catalog, byte[] data, ItemActiveAbility ability)
        {
            string code=SpellCode(ability);
            SpellInfo spell=catalog==null ? null : catalog.Spells.FirstOrDefault(x=>String.Equals(x.Code,code,StringComparison.OrdinalIgnoreCase));
            return spell != null ? SpellPicker.DisplayTitle(spell) : code.Length>0 ? code : ability.Icon;
        }
        private static string ActiveSkillUses(ItemActiveAbility ability)
        {
            return ability.Charges==0 ? "不限次數" : "最多 " + ability.Charges + " 次" + (ability.Depletion==1 ? "，耗盡時裝備消失" : "");
        }
        private sealed class ItemSkillTemplate
        {
            internal int AbilityIndex;
            internal string SpellId, Description, Label;
            internal SpellInfo Spell;
            internal ItemInfo Item;
            public override string ToString() { return Label; }
            internal byte[] CopyItemData(byte[] host)
            {
                if (Item!=null) return Item.CopyData();
                byte[] blank=new byte[114];
                Buffer.BlockCopy(host,0,blank,0,8);
                Buffer.BlockCopy(host,0x3a,blank,0x3a,8);
                var donor=new ItemDesign {Name=Label, Data=blank};
                ItemMagic.AddActive(donor,Spell,0,ItemMagic.Depletion.Keep);
                return donor.Data;
            }
        }
        private static ItemSkillTemplate[] Donors(ResourceCatalog source)
        {
            if (source==null) return new ItemSkillTemplate[0];
            var options = new List<ItemSkillTemplate>();
            foreach (var spell in source.Spells.Where(s=>ItemMagic.CanUse(s,true)))
                options.Add(new ItemSkillTemplate {Spell=spell, AbilityIndex=0, SpellId=spell.Code, Description=SpellPicker.DescriptionText(spell),
                    Label="法術 · " + SpellPicker.DisplayTitle(spell) + " [" + spell.Code + "]"});
            foreach (var item in source.Items.Where(x=>x.Abilities.Any(a=>a.UseLocation==3 && a.AttackType==3 && a.EffectCount>0)))
                foreach (var ability in ItemActiveAbilities.Read(item.CopyData()).Where(a=>a.IsDonor))
                    options.Add(new ItemSkillTemplate {Item=item,AbilityIndex=ability.Index,SpellId=SpellCode(ability), Description=item.Description,
                        Label=item.Name + " [" + item.Code + "] · 技能 " + (ability.Index+1)});
            return options.OrderBy(x=>x.Label,StringComparer.CurrentCultureIgnoreCase).ToArray();
        }
        private sealed class DesignActiveDialog : Form
        {
            private readonly ResourceCatalog resources;
            private readonly ItemSkillTemplate[] catalog;
            private readonly ListBox current = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false,
                HorizontalScrollbar = true, AccessibleName = "現有主動技能" };
            private readonly ComboBox donors = Choices("技能範本");
            private readonly TextBox search = new TextBox { Dock = DockStyle.Fill, AccessibleName = "搜尋技能或範本" };
            private readonly EditNumber charges = Number(0, ItemActiveAbilities.MaxCharges, "使用次數上限（0 為無限）");
            private readonly ComboBox depletion = Choices("耗盡時處理");
            private readonly Label capacity = Caption("");
            private readonly Button add, replace, remove, update;

            internal byte[] Data { get; private set; }
            private ItemActiveAbility SelectedSkill
            {
                get
                {
                    var choice = current.SelectedItem as ActiveSkillChoice;
                    return choice == null ? null : choice.Skill;
                }
            }

            readonly UiLanguage ui;
            internal DesignActiveDialog(Font font, ItemDesign design, ResourceCatalog source,UiLanguage language)
            {
                ui=language;
                Data = design.Data;
                resources = source;
                catalog = Donors(source);
                Text = ui.Text("裝備主動技能 · ") + design.Name;
                Font = font;
                BackColor = Color.White;
                StartPosition = FormStartPosition.CenterParent;
                ClientSize = new Size(740, 438);
                MinimumSize = new Size(660, 400);
                MinimizeBox = MaximizeBox = ShowInTaskbar = false;
                var body = Table(4);
                body.Padding = new Padding(13, 10, 13, 10);
                body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 146));
                body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
                body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 106));
                body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 106));
                body.RowCount = 8;
                body.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
                body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
                for (int row = 2; row < 7; row++) body.RowStyles.Add(new RowStyle(SizeType.Absolute, 35));
                body.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));

                capacity.ForeColor = Muted;
                body.Controls.Add(capacity, 0, 0);
                body.SetColumnSpan(capacity, 4);
                body.Controls.Add(current, 0, 1);
                body.SetColumnSpan(current, 4);
                body.Controls.Add(Caption("次數（0 無限）"), 0, 2);
                body.Controls.Add(charges, 1, 2);
                body.Controls.Add(Caption("耗盡時"), 0, 3);
                body.Controls.Add(depletion, 1, 3);
                update = ActionButton(ui, "更新使用設定", delegate { UpdateSkill(); });
                remove = ActionButton(ui, "移除技能", RemoveSkill);
                body.Controls.Add(update, 2, 2);
                body.SetColumnSpan(update, 2);
                body.Controls.Add(remove, 2, 3);
                body.SetColumnSpan(remove, 2);

                body.Controls.Add(Caption("搜尋技能或範本"), 0, 4);
                body.Controls.Add(search, 1, 4);
                body.SetColumnSpan(search, 3);
                body.Controls.Add(Caption("技能範本"), 0, 5);
                donors.MaxDropDownItems = 14;
                body.Controls.Add(donors, 1, 5);
                add = ActionButton(ui, "新增技能", AddSkill);
                replace = ActionButton(ui, "取代所選", ReplaceSkill);
                body.Controls.Add(add, 2, 5);
                body.Controls.Add(replace, 3, 5);
                var note = Caption("新增或取代技能預設不限次數。穿戴後可在遊戲的「使用物品」選擇技能。");
                note.ForeColor = Muted;
                note.AutoEllipsis = true;
                body.Controls.Add(note, 0, 6);
                body.SetColumnSpan(note, 4);
                var cancel = new Button { Text = "取消", DialogResult = DialogResult.Cancel, Dock = DockStyle.Fill };
                var confirm = ActionButton(ui, "確認變更", ConfirmChanges, true);
                body.Controls.Add(cancel, 2, 7);
                body.Controls.Add(confirm, 3, 7);
                CancelButton = cancel;
                Controls.Add(body);
                ui.BindCaptions(this);

                current.SelectedIndexChanged += delegate { ShowSelectedSkill(); };
                donors.SelectedIndexChanged += delegate { UpdateButtons(); };
                search.TextChanged += delegate { FilterDonors(); };
                ReloadSkills(-1);
                FilterDonors();
                new SkillHoverTip(this, current, donors, delegate(object entry)
                {
                    string description = GetSkillDescription(entry);
                    return description;
                });
            }

            private string GetSkillDescription(object entry)
            {
                var donor = entry as ItemSkillTemplate;
                if (donor != null)
                    return donor.Description;
                var existing = entry as ActiveSkillChoice;
                if (existing == null) return null;
                return ActiveSkillName(resources, Data, existing.Skill) + Environment.NewLine + ActiveSkillUses(existing.Skill);
            }
            private void FilterDonors()
            {
                ItemSkillTemplate selected = donors.SelectedItem as ItemSkillTemplate;
                string query = search.Text.Trim();
                donors.BeginUpdate();
                try
                {
                    donors.Items.Clear();
                    donors.Items.AddRange(catalog.Where(template =>
                        template.ToString().IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                        || template.SpellId.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0).ToArray());
                    donors.SelectedItem = selected;
                    if (donors.SelectedIndex < 0 && donors.Items.Count > 0) donors.SelectedIndex = 0;
                }
                finally { donors.EndUpdate(); }
                donors.Enabled = donors.Items.Count != 0;
                UpdateButtons();
            }

            private void ReloadSkills(int preferred)
            {
                ItemActiveAbility[] skills = ItemActiveAbilities.Read(Data);
                current.BeginUpdate();
                try
                {
                    current.Items.Clear();
                    foreach (ItemActiveAbility skill in skills)
                        current.Items.Add(new ActiveSkillChoice(skill, ActiveSkillName(resources, Data, skill)));
                    if (current.Items.Count != 0)
                    {
                        int selected = Array.FindIndex(skills, skill => skill.Index == preferred);
                        current.SelectedIndex = selected >= 0 ? selected : current.Items.Count - 1;
                    }
                }
                finally { current.EndUpdate(); }
                ShowSelectedSkill();
            }

            private void ShowSelectedSkill()
            {
                ItemActiveAbility skill = SelectedSkill;
                charges.Maximum = skill == null ? ItemActiveAbilities.MaxCharges : Math.Max(ItemActiveAbilities.MaxCharges, (int)skill.Charges);
                charges.Value = skill == null ? 0 : skill.Charges;
                depletion.Items.Clear();
                depletion.Items.Add(new DepletionChoice(0, ui.Text("保留裝備")));
                depletion.Items.Add(new DepletionChoice(1, ui.Text("裝備消失")));
                depletion.Items.Add(new DepletionChoice(-1, ui.Text("休息後充能")));
                int selected = skill == null ? 0 : skill.Depletion;
                bool recharge = skill != null && (ItemBytes.U32(Data,skill.Offset+0x26) & 0x800) != 0;
                if (selected == 0 && recharge) selected = -1;
                if (selected != 0 && selected != 1 && selected != -1)
                    depletion.Items.Add(new DepletionChoice(selected, ui.Text("沿用原設定（") + selected + "）"));
                depletion.SelectedItem = depletion.Items.Cast<DepletionChoice>().First(x => x.Value == selected);
                UpdateButtons();
            }

            private void UpdateButtons()
            {
                ItemActiveAbility skill = SelectedSkill;
                bool canAdd = ItemActiveAbilities.CanAdd(Data);
                bool hasDonor = donors.SelectedItem is ItemSkillTemplate;
                bool editable = skill != null && ItemActiveAbilities.CanEdit(Data, skill.Index);
                add.Enabled = canAdd && hasDonor;
                replace.Enabled = editable && hasDonor;
                charges.Enabled = depletion.Enabled = update.Enabled = editable;
                remove.Enabled = skill != null && ItemActiveAbilities.CanRemove(Data, skill.Index);
                capacity.Text = ui.Text("現有主動技能 ") + current.Items.Count + ui.Text(" 項　｜　")
                    + (canAdd ? ui.Text("尚有可用能力欄")
                        : ui.Text("裝備的前三個能力欄可各自記錄使用次數，攻擊方式也會佔欄"));
                if (skill != null && !remove.Enabled && editable) capacity.Text = ui.Text("可取代所選技能，或從最後一欄開始移除。");
            }

            private void AddSkill()
            {
                var donor = donors.SelectedItem as ItemSkillTemplate;
                if (donor == null) return;
                try
                {
                    var used = new HashSet<int>(ItemActiveAbilities.Read(Data).Select(skill => skill.Index));
                    byte[] changed = ItemActiveAbilities.Add(Data, donor.CopyItemData(Data), donor.AbilityIndex);
                    int added = ItemActiveAbilities.Read(changed).Single(skill => !used.Contains(skill.Index)).Index;
                    Data = changed;
                    ReloadSkills(added);
                }
                catch (Exception ex) { ReportError(ex); }
            }

            private void ReplaceSkill()
            {
                var donor = donors.SelectedItem as ItemSkillTemplate;
                ItemActiveAbility selected = SelectedSkill;
                if (donor == null || selected == null) return;
                try
                {
                    Data = ItemActiveAbilities.Replace(Data, selected.Index, donor.CopyItemData(Data), donor.AbilityIndex);
                    ReloadSkills(selected.Index);
                }
                catch (Exception ex) { ReportError(ex); }
            }

            private void ConfirmChanges()
            {
                if (!update.Enabled || UpdateSkill()) DialogResult = DialogResult.OK;
            }

            private bool UpdateSkill()
            {
                ItemActiveAbility skill = SelectedSkill;
                var option = depletion.SelectedItem as DepletionChoice;
                if (skill == null || option == null) return false;
                try
                {
                    charges.Commit();
                    int maximum = (int)charges.Value;
                    int behavior = maximum == 0 ? (skill.Charges == 0 ? skill.Depletion : 0) : Math.Max(0,option.Value);
                    uint previous = ItemBytes.U32(Data,skill.Offset + 0x26);
                    int selectedMode = skill.Depletion == 0 && (previous & 0x800u) != 0 ? -1 : skill.Depletion;
                    if (maximum == skill.Charges && option.Value == selectedMode) return true;
                    uint flags = maximum == skill.Charges && maximum == 0 ? previous :
                        maximum > 0 && option.Value == -1 ? previous | 0x800u : previous & ~0x800u;
                    if (maximum == skill.Charges && behavior == skill.Depletion && previous == flags) return true;
                    Data = ItemActiveAbilities.SetActivation(Data, skill.Index, maximum, behavior);
                    if (previous != flags)
                    {
                        var edited = (byte[])Data.Clone();
                        ItemBytes.PutU32(edited,skill.Offset+0x26,flags);
                        Data=edited;
                    }
                    ReloadSkills(skill.Index);
                    return true;
                }
                catch (Exception ex) { ReportError(ex); return false; }
            }

            private void RemoveSkill()
            {
                ItemActiveAbility skill = SelectedSkill;
                if (skill == null) return;
                try
                {
                    Data = ItemActiveAbilities.Remove(Data, skill.Index);
                    ReloadSkills(-1);
                }
                catch (Exception ex) { ReportError(ex); }
            }

            private void ReportError(Exception ex)
            {
                MessageBox.Show(this, ui.Message(ex.Message), ui.Text("無法修改主動技能"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private sealed class ActiveSkillChoice
        {
            internal readonly ItemActiveAbility Skill;
            private readonly string label;
            internal ActiveSkillChoice(ItemActiveAbility skill, string name)
            {
                Skill = skill;
                label = "第 " + (skill.Index + 1) + " 欄　" + name + "　｜　" + ActiveSkillUses(skill);
            }
            public override string ToString() { return label; }
        }

        private sealed class DepletionChoice
        {
            internal readonly int Value;
            private readonly string label;
            internal DepletionChoice(int value, string text) { Value = value; label = text; }
            public override string ToString() { return label; }
        }
    }
}
