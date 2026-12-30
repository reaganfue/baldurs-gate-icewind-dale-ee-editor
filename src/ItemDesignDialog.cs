using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal sealed partial class ItemDesignEditor : UserControl
    {
        private static readonly DamageChoice[] BaseDamageChoices =
        {
            new DamageChoice(1, "穿刺"), new DamageChoice(2, "鈍擊"), new DamageChoice(3, "揮砍"),
            new DamageChoice(4, "投射"), new DamageChoice(5, "徒手（非致命）"),
            new DamageChoice(6, "穿刺／鈍擊"), new DamageChoice(7, "穿刺／揮砍"), new DamageChoice(8, "鈍擊／揮砍"), new DamageChoice(9, "鈍擊投射")
        };
        private static readonly DamageChoice[] ExtraDamageChoices =
        {
            new DamageChoice(8, "火焰"), new DamageChoice(2, "冰冷"), new DamageChoice(4, "電擊"),
            new DamageChoice(1, "酸蝕"), new DamageChoice(32, "毒素"), new DamageChoice(64, "魔法"),
            new DamageChoice(0, "鈍擊"), new DamageChoice(16, "穿刺"), new DamageChoice(256, "揮砍"),
            new DamageChoice(128, "投射"), new DamageChoice(512, "魔法火焰"), new DamageChoice(1024, "魔法冰冷"),
            new DamageChoice(2048, "非致命")
        };
        private readonly ComboBox weapons = Choices("武器攻擊方式");
        private readonly ComboBox baseDamageType = Choices("傷害類型");
        private readonly ComboBox extraDamageType = Choices("附魔傷害類型");
        private readonly Label designTitle = Caption("選擇物品範本後，按「新建物品」。");
        private readonly TextBox designName = new TextBox { Dock = DockStyle.Fill, AccessibleName = "自製物品名稱", MaxLength = 1024 };
        private readonly CheckBox useGameText = new CheckBox { Dock = DockStyle.Fill, Text = "沿用遊戲名稱與說明",
            AccessibleName = "沿用遊戲名稱與說明" };
        private readonly TextBox designDescription = new TextBox { Dock = DockStyle.Fill, AccessibleName = "自製物品敘述",
            Multiline = true, AcceptsReturn = true, MaxLength = 100000,
            ScrollBars = ScrollBars.Vertical, BackColor = Color.White };
        private readonly TextBox descriptionPreview = new TextBox { Dock = DockStyle.Fill, AccessibleName = "功能說明（自動）",
            Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, BackColor = Paper };
        private readonly EditNumber price = Number(0, UInt32.MaxValue, "價格");
        private readonly EditNumber weight = Number(0, UInt32.MaxValue, "重量");
        private readonly EditNumber stack = Number(0, UInt16.MaxValue, "最大堆疊量");
        private readonly EditNumber enchantment = Number(0, UInt32.MaxValue, "附魔等級");
        private readonly EditNumber range = Number(0, UInt16.MaxValue, "射程");
        private readonly EditNumber speed = Number(SByte.MinValue, SByte.MaxValue, "武器速度");
        private readonly EditNumber toHit = Number(Int16.MinValue, Int16.MaxValue, "命中加值");
        private readonly EditNumber diceCount = Number(0, Byte.MaxValue, "傷害骰數");
        private readonly EditNumber diceSize = Number(0, Byte.MaxValue, "傷害骰面數");
        private readonly EditNumber damageBonus = Number(Int16.MinValue, Int16.MaxValue, "固定傷害加值");
        private readonly EditNumber extraDamageAmount = Number(0, WeaponDamage.MaxExtraAmount, "附魔特效傷害");

        private readonly TableLayoutPanel designFields = Table(4);
        private readonly Label[] summaries = new Label[4];
        private readonly Label ammunitionUsage = Caption("");
        private readonly Label attackProjectile = Caption("");
        private readonly ToolTip hints = new ToolTip();
        private static readonly Color Plum = Color.FromArgb(53,36,55), Muted = Color.FromArgb(89,77,88),
            Ink = Color.FromArgb(43,36,44), Paper = Color.FromArgb(250,247,240);
        private ItemDesign design;
        private ResourceCatalog catalog;
        private IList<ItemAbility> attacks = new List<ItemAbility>();
        private string generatedDescription = "";
        private bool filling;
        private UiLanguage ui=new UiLanguage();
        private readonly Dictionary<Control,string> fieldHelp=new Dictionary<Control,string>();

        internal void BindLanguage(UiLanguage language)
        {
            ui=language;
            ui.BindCaptions(this);
            var menus=new[]{weapons,baseDamageType,extraDamageType};
            foreach(var menu in menus)
            {
                menu.FormattingEnabled=true;
                menu.Format+=delegate(object sender,ListControlConvertEventArgs e) {
                    string value=e.ListItem.ToString();
                    int split=sender==weapons ? value.IndexOf(". ",StringComparison.Ordinal) : -1;
                    e.Value=split<0 ? ui.Text(value) : value.Substring(0,split+2)+ui.Text(value.Substring(split+2));
                };
            }
            ui.Observe(this,delegate {
                filling=true;
                try {foreach(var menu in menus) UiLanguage.RefreshLabels(menu);}
                finally {filling=false;}
                foreach(var field in fieldHelp)
                {
                    var number=field.Key as EditNumber;
                    if(number!=null) number.IsEnglish=ui.English;
                    field.Key.AccessibleDescription=ui.Text(field.Value);
                    hints.SetToolTip(field.Key,ui.Text(field.Value));
                }
                RenderTitle();
                RenderProjectile(Attack);
                RefreshSummary();
            });
        }

        private void RenderTitle()
        {
            designTitle.Text=design==null ? ui.Text("選擇物品範本後，按「新建物品」。") :
                design.Code+ui.Text("　｜　範本 ")+design.Template;
        }

        private void RenderProjectile(ItemAbility attack)
        {
            attackProjectile.Text=attack==null ? "" : ItemDescriptionNumbers.DescribeAttackProjectile(design.Data,attack,ui);
            hints.SetToolTip(attackProjectile,attackProjectile.Text);
        }
        internal event EventHandler Changed;
        private const int AmmunitionRow = 8, FirstActionRow = 9, FirstAttackRow = 13,
            AttackProjectileRow = FirstAttackRow + 1, LastAttackRow = FirstAttackRow + 5;

        internal ItemDesignEditor()
        {
            Font = new Font("Microsoft JhengHei UI",10F);
            Dock = DockStyle.Fill;
            BackColor = Color.White;
            AutoScroll = true;
            designFields.Dock = DockStyle.Top;
            designFields.AutoSize = true;
            designFields.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            designFields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 111));
            designFields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            designFields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 111));
            designFields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            foreach (int rowHeight in new[] { 32, 34, 32, 88, 121, 31, 33, 33, 38, 38, 38, 38, 38, 35, 33, 33, 33, 33, 35 })
                designFields.RowStyles.Add(new RowStyle(SizeType.Absolute, rowHeight));
            designTitle.Font = new Font(Font.FontFamily, 12F, FontStyle.Bold);
            designFields.Controls.Add(designTitle, 0, 0);
            designFields.SetColumnSpan(designTitle, 4);
            DesignRow(1, 0, "名稱", designName, 3);
            designFields.Controls.Add(useGameText, 1, 2);
            designFields.SetColumnSpan(useGameText, 3);
            useGameText.AccessibleDescription = "套用時沿用目前物品的名稱與說明，首次套用則沿用範本。自訂文字會保留在設計中。";
            hints.SetToolTip(useGameText, useGameText.AccessibleDescription);
            DesignRow(3, 0, "自訂故事", designDescription, 3);
            DesignRow(4, 0, "功能說明\n（自動）", descriptionPreview, 3);
            Label commonLabel = Caption("物品數值");
            commonLabel.ForeColor = Plum;
            designFields.Controls.Add(commonLabel, 0, 5);
            designFields.SetColumnSpan(commonLabel, 3);
            designFields.Controls.Add(ActionButton(ui, "數值說明…", ShowDesignFieldHelp), 3, 5);
            DesignRow(6, 0, "價格（金幣）", price);
            DesignRow(6, 2, "重量", weight);
            DesignRow(7, 0, "最大堆疊量", stack);
            DesignRow(7, 2, "附魔等級", enchantment);
            ammunitionUsage.ForeColor = Muted;
            ammunitionUsage.AutoEllipsis = true;
            designFields.Controls.Add(ammunitionUsage,0,AmmunitionRow);
            designFields.SetColumnSpan(ammunitionUsage,3);
            designFields.Controls.Add(DesignAction("彈藥使用設定…",EditAmmunitionUsage),3,AmmunitionRow);
            ActionRow(FirstActionRow, "檢視與編輯效果…", EditEffects);
            ActionRow(FirstActionRow + 1, "使用條件與專擅…", delegate
            {
                if (ItemRequirements.Edit(this, design, design.Game,ui)) EffectsChanged();
            });
            ActionRow(FirstActionRow + 2, "編輯主動技能…", EditActive);
            ActionRow(FirstActionRow + 3, "編輯打擊觸發…", EditStrike);
            DesignRow(FirstAttackRow, 0, "攻擊方式", weapons);
            DesignRow(FirstAttackRow, 2, "傷害類型", baseDamageType);
            attackProjectile.AutoEllipsis = true;
            attackProjectile.ForeColor = Muted;
            attackProjectile.AccessibleName = "彈藥與投射物";
            DesignRow(AttackProjectileRow, 0, "彈藥與投射物", attackProjectile, 3);
            DesignRow(FirstAttackRow + 2, 0, "射程", range);
            DesignRow(FirstAttackRow + 2, 2, "武器速度", speed);
            DesignRow(FirstAttackRow + 3, 0, "命中加值", toHit);
            DesignRow(FirstAttackRow + 3, 2, "固定傷害加值", damageBonus);
            DesignRow(FirstAttackRow + 4, 0, "傷害骰數", diceCount);
            DesignRow(FirstAttackRow + 4, 2, "傷害骰面數", diceSize);
            DesignRow(LastAttackRow, 0, "附魔傷害類型", extraDamageType);
            DesignRow(LastAttackRow, 2, "附魔特效傷害", extraDamageAmount);
            baseDamageType.Items.AddRange(BaseDamageChoices);
            extraDamageType.Items.AddRange(ExtraDamageChoices);
            Controls.Add(designFields);
            designName.TextChanged += delegate { if (!filling && design != null) { design.Name = designName.Text; Signal(); } };
            useGameText.CheckedChanged += delegate
            {
                if (filling || design == null) return;
                design.UseGameText = useGameText.Checked;
                Signal();
            };
            designDescription.TextChanged += delegate
            {
                if (!filling && design != null && ApplyDescription(design)) Signal();
            };
            foreach (var field in new[] {price,weight,enchantment,stack}) field.ValueChanged += delegate { WriteCommon(); };
            foreach (var field in new[] {range,speed,toHit,damageBonus,diceCount,diceSize}) field.ValueChanged += delegate { WriteAttack(); };
            weapons.SelectedIndexChanged += delegate { if (!filling) RefreshAttack(); };
            baseDamageType.SelectionChangeCommitted += delegate { WriteDamage(); };
            extraDamageType.SelectionChangeCommitted += delegate { WriteDamage(); };
            extraDamageAmount.ValueChanged += delegate { WriteDamage(); };
            SetDesign(null,null);
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing) hints.Dispose();
            base.Dispose(disposing);
        }
        private void Signal() { if (Changed != null) Changed(this, EventArgs.Empty); }
        private void EffectsChanged(bool refreshAttack = false)
        {
            if (refreshAttack) RefreshAttack();
            else RefreshSummary();
            DescriptionChanged();
        }
        private void ActionRow(int row, string text, Action action)
        {
            Label label = Caption("");
            label.AutoEllipsis = true;
            label.ForeColor = Muted;
            summaries[row - FirstActionRow] = label;
            designFields.Controls.Add(label,0,row);
            designFields.SetColumnSpan(label,3);
            designFields.Controls.Add(DesignAction(text,action),3,row);
        }
        private Button DesignAction(string text, Action action)
        {
            return ActionButton(ui, text,delegate
            {
                if (design == null) return;
                try { Commit(); action(); }
                catch (Exception ex) { MessageBox.Show(this,ui.Message(ex.Message),ui.Text(text),MessageBoxButtons.OK,MessageBoxIcon.Information); }
            });
        }
        private void VisibleRow(int row, bool show, int height)
        {
            foreach (Control control in designFields.Controls)
                if (designFields.GetRow(control) == row) control.Visible = show;
            designFields.RowStyles[row].Height = show ? height : 0;
        }
        private ItemAbility Attack { get { return weapons.SelectedIndex < 0 ? null : attacks[weapons.SelectedIndex]; } }
        private ItemAbility AmmunitionAttack
        {
            get
            {
                if (design == null || !ItemInfo.IsAmmunitionType(ItemBytes.U16(design.Data,0x1c))) return null;
                var selected = Attack;
                return selected != null && selected.AttackType == 2 ? selected : null;
            }
        }
        private static bool IsWeapon(ItemAbility a) { return a.UseLocation == 1 && (a.AttackType == 1 || a.AttackType == 2 || a.AttackType == 4); }
        private static string AttackLabel(ItemAbility a) { return a.AttackType == 1 ? "近戰" : a.AttackType == 2 ? "遠程" : "發射器"; }
        internal void RefreshSource(ResourceCatalog source)
        {
            catalog = source;
            RefreshSummary();
            RefreshDescriptionPreview();
        }
        private static string NormalizeDescription(string value)
        {
            return (value ?? "").Replace("\r\n","\n").Replace('\r','\n');
        }
        private void RefreshDescriptionPreview()
        {
            generatedDescription = design == null ? "" : ItemDescriptionEffects.Format(design, catalog);
            string text = generatedDescription.Replace("\n", Environment.NewLine);
            if (descriptionPreview.Text != text) descriptionPreview.Text = text;
        }
        private void DescriptionChanged()
        {
            RefreshDescriptionPreview();
            ApplyDescription(design);
            Signal();
        }
        internal bool ApplyDescription(ItemDesign target)
        {
            string story = NormalizeDescription(designDescription.Text);
            string generated = ReferenceEquals(target,design) ? generatedDescription : ItemDescriptionEffects.Format(target,catalog);
            string description = generated.Length == 0 ? story
                : story.Length == 0 ? generated : story + "\n\n" + generated;
            if (ItemDesign.SameDescription(target.Description, description)) return false;
            target.Story = story;
            target.Description = description;
            return true;
        }
        internal void SetDesign(ItemDesign draft, ResourceCatalog source)
        {
            bool sameDesign = draft != null && ReferenceEquals(draft,design);
            int selectedAttack = sameDesign ? weapons.SelectedIndex : 0;
            Point scroll = AutoScrollPosition;
            design = draft; catalog = source;
            if (draft != null && draft.TemplateNotes == null)
            {
                // Preserve legacy story text unless its own formatting identifies a separate mechanics section.
                string original = draft.Story ?? draft.Description;
                string story, notes;
                ItemStoryText.Split(original, out story, out notes, draft.Inspect().IsDesignWeapon);
                if (!ItemDesign.SameDescription(story, original))
                {
                    draft.Story = story;
                    draft.TemplateNotes = notes;
                }
            }
            filling = true;
            try
            {
                RenderTitle();
                designName.Text = draft == null ? "" : draft.Name;
                designDescription.Text = draft == null ? "" :
                    NormalizeDescription(draft.Story ?? draft.Description).Replace("\n",Environment.NewLine);
                bool edit = draft != null;
                useGameText.Enabled = edit;
                useGameText.Checked = edit && draft.UseGameText;
                designName.Enabled = designDescription.Enabled = price.Enabled = weight.Enabled = enchantment.Enabled = edit;
                descriptionPreview.Enabled = edit;
                price.Value = edit ? ItemBytes.U32(draft.Data,0x34) : 0;
                weight.Value = edit ? ItemBytes.U32(draft.Data,0x4C) : 0;
                enchantment.Value = edit ? ItemBytes.U32(draft.Data,0x60) : 0;
                int stackSize = edit ? ItemBytes.U16(draft.Data,0x38) : 0;
                stack.Minimum = stackSize > 1 ? 2 : 0;
                stack.Value = stackSize;
                stack.Enabled = stackSize > 1;
                SetAttacks(selectedAttack);
            }
            finally { filling = false; }
            RefreshAttack();
            RefreshDescriptionPreview();
            AutoScrollPosition = sameDesign ? new Point(-scroll.X,-scroll.Y) : Point.Empty;
        }
        private void SetAttacks(int selected)
        {
            attacks = design == null ? new List<ItemAbility>() : design.Inspect().Abilities.Where(IsWeapon).ToList();
            weapons.Items.Clear();
            for (int i = 0; i < attacks.Count; i++) weapons.Items.Add((i+1) + ". " + AttackLabel(attacks[i]));
            if (attacks.Count > 0) weapons.SelectedIndex = Math.Max(0, Math.Min(selected, attacks.Count-1));
        }
        private void RefreshAttack()
        {
            filling = true;
            try
            {
                var a = Attack;
                bool weapon = a != null;
                bool ranged = weapon && (a.AttackType == 2 || a.AttackType == 4);
                for (int row = FirstAttackRow; row <= LastAttackRow; row++)
                    VisibleRow(row, row == AttackProjectileRow ? ranged : weapon, row == FirstAttackRow || row == LastAttackRow ? 35 : 33);
                RenderProjectile(ranged ? a : null);
                if (weapon)
                {
                    int at = a.Offset;
                    range.Value = ItemBytes.U16(design.Data,at+14);
                    speed.Value = (sbyte)design.Data[at+0x12];
                    toHit.Value = BitConverter.ToInt16(design.Data,at+0x14);
                    damageBonus.Value = BitConverter.ToInt16(design.Data,at+0x1A);
                    diceCount.Value = design.Data[at+0x18];
                    diceSize.Value = design.Data[at+0x16];
                    var damage = WeaponDamage.Read(design.Data, at);
                    SelectDamageChoice(baseDamageType,BaseDamageChoices,damage.BaseType);
                    SelectDamageChoice(extraDamageType,ExtraDamageChoices,damage.ExtraAmount == 0 ? (ushort)8 : damage.ExtraType);
                    extraDamageAmount.Value = damage.ExtraAmount;
                }
            }
            finally { filling = false; }
            RefreshSummary();
        }

        private void RefreshSummary()
        {
            bool selected = design != null;
            var ammo = AmmunitionAttack;
            VisibleRow(AmmunitionRow,ammo != null,38);
            if (ammo != null)
            {
                int charges = ItemBytes.U16(design.Data,ammo.Offset+0x22);
                ammunitionUsage.Text = ui.Text("使用上限 ") + (charges == 0 ? ui.Text("0（無限）") : charges.ToString("N0")) +
                    ui.Text("　｜　耗盡時 ") + DepletionLabel(ItemBytes.U16(design.Data,ammo.Offset+0x24), ui);
            }
            for (int row = FirstActionRow; row < FirstAttackRow; row++)
                VisibleRow(row, selected && (row != FirstAttackRow - 1 || Attack != null),38);
            if (!selected) return;
            var counts = EquipmentEffects.Count(design.Data);
            summaries[0].Text = ui.Text(design.Inspect().Category) + ui.Text("　｜　穿戴 ") + counts.Equipped + ui.Text(" 筆　｜　命中 ") + counts.WeaponHit + ui.Text(" 筆");
            summaries[1].Text = ItemRequirements.Summary(design.Data,ui);
            hints.SetToolTip(summaries[1],summaries[1].Text);
            int skills = ItemActiveAbilities.Read(design.Data).Length;
            summaries[2].Text = ui.Text("主動技能　") + (skills == 0 ? ui.Text("尚未設定") : skills + ui.Text(" 項"));
            summaries[3].Text = ui.Text("打擊觸發　") + (Attack == null ? "" : ui.Text(AttackLabel(Attack)) + "　｜　" +
                EquipmentEffects.Read(design.Data,Attack.Offset).Count(e => StrikeEffectLabel(e,catalog,null) != null) + ui.Text(" 項"));
        }
        private void WriteCommon()
        {
            if (filling || design == null) return;
            ItemBytes.PutU32(design.Data,0x34,(uint)price.Value);
            ItemBytes.PutU32(design.Data,0x4C,(uint)weight.Value);
            ItemBytes.PutU32(design.Data,0x60,(uint)enchantment.Value);
            if (stack.Enabled) ItemBytes.PutU16(design.Data,0x38,(int)stack.Value);
            DescriptionChanged();
        }
        private void WriteAttack()
        {
            if (filling || Attack == null) return;
            int at = Attack.Offset;
            ItemBytes.PutU16(design.Data,at+0x0E,(int)range.Value);
            design.Data[at+0x12] = unchecked((byte)(sbyte)speed.Value);
            ItemBytes.PutU16(design.Data,at+0x14,(int)toHit.Value);
            design.Data[at+0x16] = (byte)diceSize.Value;
            design.Data[at+0x18] = (byte)diceCount.Value;
            ItemBytes.PutU16(design.Data,at+0x1A,(int)damageBonus.Value);
            DescriptionChanged();
        }
        private void WriteDamage()
        {
            if (filling || Attack == null || baseDamageType.SelectedItem == null || extraDamageType.SelectedItem == null) return;
            try
            {
                var result = WeaponDamage.Write(design.Data,Attack.Offset,((DamageChoice)baseDamageType.SelectedItem).Type,
                    ((DamageChoice)extraDamageType.SelectedItem).Type,(int)extraDamageAmount.Value);
                if (ReferenceEquals(result,design.Data)) return;
                design.Data = result;
                EffectsChanged();
            }
            catch (Exception ex)
            {
                RefreshAttack();
                MessageBox.Show(this,ui.Message(ex.Message),ui.Text("無法修改武器傷害"),MessageBoxButtons.OK,MessageBoxIcon.Information);
            }
        }
        internal void Commit()
        {
            if (design == null) return;
            foreach (var n in new[] {price,weight,stack,enchantment,range,speed,toHit,diceSize,diceCount,damageBonus,extraDamageAmount})
                if (n.Enabled && n.Visible) n.Commit();
        }
        private void EditAmmunitionUsage()
        {
            var ammo = AmmunitionAttack;
            if (ammo == null) return;
            byte[] result = EditAbilityUsage(this,design.Data,ammo.Offset,ui.Text("彈藥使用設定 · ") + design.Name,ui);
            if (ReferenceEquals(result,design.Data)) return;
            design.Data = result;
            EffectsChanged(refreshAttack: true);
        }
        private void EditEffects()
        {
            var scopes = new List<EffectScope> { new EffectScope(-1,ui.Text("穿戴效果"),EquipmentEffectOptions.Equipped()) };
            int i = 0;
            foreach (var a in design.Inspect().Abilities)
                scopes.Add(new EffectScope(a.Offset,(IsWeapon(a) ? ui.Text("命中效果 · ") + ui.Text(AttackLabel(a)) : ui.Text("使用能力")) + " " + (++i),EquipmentEffectOptions.ForWeaponHit()));
            using (var dialog = new EquipmentEffectDialog(Font,design.Data,scopes,design.Name,design.Game,catalog,ui))
                if (dialog.ShowDialog(this) == DialogResult.OK && !dialog.Data.SequenceEqual(design.Data))
                { design.Data = dialog.Data; EffectsChanged(refreshAttack: true); }
        }
        private void EditStrike()
        {
            var a=Attack;
            if (a==null) return;
            var records=EquipmentEffects.Read(design.Data,a.Offset);
            int capacity=Math.Min(EquipmentEffects.MaxAbilityEffects,EquipmentEffects.GetRangeCapacity(design.Data,a.Offset));
            using (var dialog = new StrikeEffectsDialog(Font,design.Name,ui.Text(AttackLabel(a)),records,null,capacity,catalog,s=>s,ui))
                if (dialog.ShowDialog(this)==DialogResult.OK && dialog.Changed)
                { design.Data=EquipmentEffects.Write(design.Data,dialog.Primary,a.Offset); EffectsChanged(refreshAttack: true); }
        }
        private void EditActive()
        {
            using (var dialog = new DesignActiveDialog(Font,design,catalog,ui))
            {
                if (dialog.ShowDialog(this)!=DialogResult.OK || dialog.Data.SequenceEqual(design.Data)) return;
                design.Data=dialog.Data;
                filling=true;
                try { SetAttacks(weapons.SelectedIndex); } finally { filling=false; }
                EffectsChanged(refreshAttack: true);
            }
        }
        private sealed class DamageChoice
        {
            internal readonly ushort Type; private readonly string label;
            internal DamageChoice(ushort type,string name) { Type=type; label=name; }
            public override string ToString() { return label; }
        }
        private static void SelectDamageChoice(ComboBox input, DamageChoice[] choices, ushort type)
        {
            if (input.Items.Count > choices.Length) input.Items.RemoveAt(choices.Length);
            DamageChoice match = choices.FirstOrDefault(choice => choice.Type == type);
            if (match == null)
            {
                match = new DamageChoice(type, "沿用目前類型（" + type + "）");
                input.Items.Add(match);
            }
            input.SelectedItem = match;
        }

        private void DesignRow(int row, int column, string label, Control input, int span = 1)
        {
            Label caption = Caption(label);
            string help = DesignFieldHelp(label);
            if (!String.IsNullOrEmpty(help))
            {
                fieldHelp[caption]=fieldHelp[input]=help;
                hints.SetToolTip(caption, help);
                hints.SetToolTip(input, help);
                caption.AccessibleDescription = help;
                input.AccessibleDescription = help;
            }
            designFields.Controls.Add(caption, column, row);
            designFields.Controls.Add(input, column + 1, row);
            if (span != 1) designFields.SetColumnSpan(input, span);
        }

        private static string DesignFieldHelp(string label)
        {
            switch (label)
            {
                case "自訂故事":
                    return "可自行撰寫故事。儲存、匯出或套用時，故事與功能說明會合成物品敘述。";
                case "功能說明\n（自動）":
                    return "確認修改配戴或命中效果後，這裡會顯示從物品資料產生的說明。";
                case "價格（金幣）":
                    return "物品的基礎價值，單位是金幣。商店實際買賣價格仍會受遊戲規則與商人影響。";
                case "重量":
                    return "一件物品的基礎負重。數字越大，攜帶時占用的總負重越多。";
                case "最大堆疊量":
                    return "同一個背包格可合併的最大件數。只適用於原本可堆疊的範本，至少要是 2。";
                case "附魔等級":
                    return "武器的魔法等級，用於判定能否傷害有特殊附魔門檻的敵人。命中與傷害有各自的欄位。";
                case "攻擊方式":
                    return "選擇要編輯的攻擊能力。每個方式都有獨立的射程、速度、命中與傷害資料。";
                case "傷害類型":
                    return "此攻擊的基礎傷害類型，例如穿刺、鈍擊或揮砍。遊戲依類型使用相應的護甲與抗性規則。";
                case "附魔傷害類型":
                    return "命中時額外附加的傷害類型，例如火焰、冰冷或魔法。";
                case "附魔特效傷害":
                    return "設定命中時額外造成的固定傷害。武器僅有一筆固定傷害時，直接修改該筆；舊自製武器優先顯示本欄新增的傷害。填 0 移除顯示中的效果。多筆傷害或擲骰效果可到「檢視與編輯效果」分別修改。";
                case "射程":
                    return "這個攻擊方式可指定目標的最大距離。近戰武器通常使用很短的射程。";
                case "武器速度":
                    return "影響回合內出手的快慢。速度因子越小，通常越早出手。每回合攻擊次數由遊戲另外計算。";
                case "命中加值":
                    return "套用到此攻擊方式的 THAC0 命中修正。正數提高命中機會，負數降低命中機會。";
                case "固定傷害加值":
                    return "每次此攻擊命中後，加到傷害骰結果上的固定值。可填負數。";
                case "傷害骰數":
                    return "每次命中要擲幾顆傷害骰。與「傷害骰面數」一起構成 XdY。";
                case "傷害骰面數":
                    return "每顆傷害骰的面數。基本傷害是「骰數 d 面數 + 固定傷害加值」，例如 1d6 + 2。";
                default:
                    return null;
            }
        }

        private void ShowDesignFieldHelp()
        {
            string[] fields = { "價格（金幣）", "重量", "最大堆疊量", "附魔等級", "攻擊方式", "傷害類型", "射程", "武器速度",
                "命中加值", "固定傷害加值", "傷害骰數", "傷害骰面數", "附魔傷害類型", "附魔特效傷害" };
            string text = String.Join(Environment.NewLine + Environment.NewLine,
                fields.Select(field => ui.Text(field) + Environment.NewLine + ui.Text(DesignFieldHelp(field))));
            using (var dialog = new Form { Text = ui.Text("物品數值說明"), Font = Font, BackColor = Paper,
                StartPosition = FormStartPosition.CenterParent, ClientSize = new Size(570, 510), MinimumSize = new Size(430, 390),
                ShowIcon = false, ShowInTaskbar = false, MinimizeBox = false, MaximizeBox = false })
            {
                var body = Table();
                body.Padding = new Padding(12);
                body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
                body.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
                body.Controls.Add(new TextBox { Text = text, Multiline = true, ReadOnly = true, Dock = DockStyle.Fill,
                    ScrollBars = ScrollBars.Vertical, BackColor = Color.White, ForeColor = Ink, AccessibleName = ui.Text("物品數值說明內容") }, 0, 0);
                var close = new Button { Text = ui.Text("關閉"), DialogResult = DialogResult.OK, Anchor = AnchorStyles.Right,
                    Width = 88, Height = 29 };
                body.Controls.Add(close, 0, 1);
                dialog.AcceptButton = dialog.CancelButton = close;
                dialog.Controls.Add(body);
                dialog.ActiveControl = close;
                dialog.ShowDialog(this);
            }
        }

        private static TableLayoutPanel Table(int columns = 1)
        {
            return new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = columns, Margin = Padding.Empty };
        }

        private static Label Caption(string text) { return new Label { Text = text, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }; }
        private static ComboBox Choices(string label) { return new ComboBox { Dock = DockStyle.Fill, AccessibleName = label, DropDownStyle = ComboBoxStyle.DropDownList }; }
        private static EditNumber Number(decimal min, decimal max, string label)
        {
            return new EditNumber { Minimum = min, Maximum = max, ThousandsSeparator = true,
                Dock = DockStyle.Fill, AccessibleName = label, TextAlign = HorizontalAlignment.Right, Margin = new Padding(4, 6, 4, 0) };
        }

        private static Button ActionButton(UiLanguage ui, string text, Action action, bool emphasis = false)
        {
            var button = new Button { Text = text, Dock = DockStyle.Fill, Margin = new Padding(3, 0, 3, 4) };
            if (emphasis)
            {
                button.FlatStyle = FlatStyle.Flat;
                button.FlatAppearance.BorderSize = 0;
                button.BackColor = Plum;
                button.ForeColor = Color.White;
                button.EnabledChanged += delegate { button.BackColor = button.Enabled ? Plum : Color.FromArgb(225, 218, 223); };
            }
            button.Click += delegate
            {
                try { action(); }
                catch (InvalidDataException ex) { MessageBox.Show(button,ui.Message(ex.Message),button.Text,MessageBoxButtons.OK,MessageBoxIcon.Information); }
                catch (ArgumentException ex) { MessageBox.Show(button,ui.Message(ex.Message),button.Text,MessageBoxButtons.OK,MessageBoxIcon.Information); }
            };
            return button;
        }

        private sealed class EditNumber : NumericUpDown
        {
            internal bool IsEnglish;
            internal void Commit()
            {
                if (!UserEdit) return;
                decimal value;
                if (!Decimal.TryParse(Text,System.Globalization.NumberStyles.Number,System.Globalization.CultureInfo.CurrentCulture,out value)
                    || value != Math.Truncate(value) || value < Minimum || value > Maximum)
                    throw new System.IO.InvalidDataException(AccessibleName + (IsEnglish ? " must be between " + Minimum + " and " + Maximum + "." : " 須介於 " + Minimum + " 到 " + Maximum + "。"));
                Value = value;
                ValidateEditText();
            }
        }
    }
}
