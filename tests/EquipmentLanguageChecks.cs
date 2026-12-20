using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using ThreeRealms;

internal static class EquipmentLanguageChecks
{
    const BindingFlags Members = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const int AbilityOffset = 114;
    const string ItemName = "測試長劍";

    static EquipmentEffectOption AcBonus()
    {
        return EquipmentEffectOptions.Equipped().First(option => option.Opcode == 0);
    }

    static void Need(bool condition, string detail)
    {
        if (!condition) throw new InvalidDataException(detail);
    }

    static T Field<T>(Form dialog, string name)
    {
        return (T)dialog.GetType().GetField(name, Members).GetValue(dialog);
    }

    static IEnumerable<Control> Controls(Control root)
    {
        return root.Controls.Cast<Control>().SelectMany(child => new[] { child }.Concat(Controls(child)));
    }

    static bool HasHan(string text)
    {
        return text.Any(character => character >= '\u4e00' && character <= '\u9fff');
    }

    static byte[] Item()
    {
        var data = new byte[AbilityOffset + 56];
        Encoding.ASCII.GetBytes("ITM V1  ").CopyTo(data, 0);
        ItemBytes.PutU32(data, 0x18, 0x15);
        ItemBytes.PutU32(data, 0x64, AbilityOffset);
        ItemBytes.PutU16(data, 0x68, 1);
        ItemBytes.PutU32(data, 0x6a, (uint)data.Length);
        data[AbilityOffset] = 1;
        data[AbilityOffset + 2] = 1;
        ItemBytes.PutU16(data, AbilityOffset + 0x22, 7);
        ItemBytes.PutU16(data, AbilityOffset + 0x24, 37);
        var raw = new byte[EquipmentEffects.RecordSize];
        ItemBytes.PutU16(raw, 0, 65535);
        ItemBytes.PutU32(raw, 4, 21);
        ItemBytes.PutU32(raw, 8, 42);
        Encoding.ASCII.GetBytes("TESTREF").CopyTo(raw, 0x14);
        var poison = new byte[EquipmentEffects.RecordSize];
        ItemBytes.PutU16(poison, 0, 25);
        ItemBytes.PutU32(poison, 4, 3);
        ItemBytes.PutU32(poison, 8, 2);
        data = EquipmentEffects.Write(data, new[] { AcBonus().Create(-5), raw, poison });
        return EquipmentEffects.Write(data, new[] { EquipmentEffectOptions.ForWeaponHit()[0].Create(11) }, AbilityOffset);
    }

    static void CheckUsage(Form parent, byte[] original, bool english)
    {
        Exception failure = null;
        using (var timer = new Timer { Interval = 50 })
        {
            timer.Tick += delegate
            {
                Form modal = Application.OpenForms.Cast<Form>().FirstOrDefault(form => form != parent);
                if (modal == null) return;
                timer.Stop();
                try
                {
                    var controls = Controls(modal).ToArray();
                    var modes = controls.OfType<ComboBox>().Single();
                    var charges = controls.OfType<NumericUpDown>().Single();
                    Need(charges.Value == 7 && modes.SelectedIndex == 4, "Usage values changed on open");
                    Need(modes.GetItemText(modes.Items[3]) == (english ? "Classic recharge (3)" : "原版充能模式（代碼 3）"),
                        "Original recharge mode caption: " + modes.GetItemText(modes.Items[3]));
                    Need(modes.GetItemText(modes.SelectedItem) == (english ? "Keep value (37)" : "沿用原值（37）"),
                        "Unknown depletion code caption: " + modes.GetItemText(modes.SelectedItem));
                    Need(controls.Any(control => control.Text == (english ? "Max uses (0 for unlimited)" : "使用上限（0 為無限）")),
                        "Usage cap caption missing");
                }
                catch (Exception error) { failure = error; }
                finally { modal.DialogResult = DialogResult.Cancel; modal.Close(); }
            };
            timer.Start();
            parent.GetType().GetMethod("EditUsage", Members).Invoke(parent, null);
        }
        if (failure != null) throw failure;
        Need(((byte[])parent.GetType().GetProperty("Data", Members).GetValue(parent, null)).SequenceEqual(original),
            "Viewing and cancelling usage changed the item");
    }

    static void CheckDialog(byte[] data, bool english)
    {
        var ui = new UiLanguage(english ? "en" : "zh-Hant");
        var outer = typeof(ItemDesignEditor);
        var scopeType = outer.GetNestedType("EffectScope", BindingFlags.NonPublic);
        var scopes = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(scopeType));
        scopes.Add(Activator.CreateInstance(scopeType, Members, null,
            new object[] { -1, ui.Text("穿戴效果"), EquipmentEffectOptions.Equipped() }, null));
        scopes.Add(Activator.CreateInstance(scopeType, Members, null,
            new object[] { AbilityOffset, ui.Text("命中效果 · ") + ui.Text("近戰") + " 1", EquipmentEffectOptions.ForWeaponHit() }, null));
        var dialogType = outer.GetNestedType("EquipmentEffectDialog", BindingFlags.NonPublic);
        using (var dialog = (Form)Activator.CreateInstance(dialogType, Members, null,
            new object[] { SystemFonts.MessageBoxFont, data, scopes, ItemName, "BGEE", null, ui }, null))
        {
            var options = Field<ComboBox>(dialog, "options");
            var effects = Field<ListBox>(dialog, "effects");
            var trigger = Field<ComboBox>(dialog, "trigger");
            var summary = Field<Label>(dialog, "summary").Text;
            var description = english ? "Armor Class (AC) bonus" : "防禦等級（AC）加值";
            options.SelectedItem = AcBonus();
            Need(options.GetItemText(options.SelectedItem) == description,
                "Quick-add label in " + ui.Code + ": " + options.GetItemText(options.SelectedItem));
            Need(options.Items.Cast<EquipmentEffectOption>().All(option =>
                english ? !HasHan(options.GetItemText(option)) : options.GetItemText(option) == option.Label),
                "Equipment preset names are incomplete");
            Need(trigger.GetItemText(trigger.SelectedItem) == (english ? "Equipped effects" : "穿戴效果"),
                "Equipped scope caption");
            Need(dialog.Text.EndsWith(ItemName, StringComparison.Ordinal), "Game item name was altered");
            Need(effects.Items[0].ToString().Contains(description) && effects.Items[0].ToString().Contains("-5"),
                "Preset row lost purpose or amount: " + effects.Items[0]);
            string raw = effects.Items[1].ToString();
            Need(english ? raw.Contains("Unknown effect") && raw.Contains("#65535")
                && raw.Contains("21") && raw.Contains("42") && raw.Contains("TESTREF")
                : raw == "未辨識的特殊效果", "Unknown row altered: " + raw);
            Need(summary.Contains(english ? "Cursed" : "詛咒") && summary.Contains("3"), "Flag or count missing: " + summary);
            var hover = dialogType.GetMethod("DescribeHover", Members);
            Need(hover != null, "Missing hover description entry");
            string presetHelp = (string)hover.Invoke(dialog, new[] { options.SelectedItem });
            Need(presetHelp.Contains(description) && presetHelp.Contains("-20") && presetHelp.Contains("20")
                && presetHelp.Contains(english ? "While equipped" : "穿戴時"), "Missing equipped preset help: " + presetHelp);
            string rawHelp = (string)hover.Invoke(dialog, new[] { effects.Items[1] });
            Need(rawHelp.Contains(english ? "Click Edit effect" : "編輯效果")
                && (!english || rawHelp.Contains("TESTREF")), "Missing fallback help");
            string poisonHelp = (string)hover.Invoke(dialog, new[] { effects.Items[2] });
            Need(poisonHelp.Contains(english ? "3 damage per second" : "以指定間隔造成毒傷")
                && poisonHelp.Contains("EFF") && (!english || !HasHan(poisonHelp)),
                "Poison tooltip lost the effect and its constraints: " + poisonHelp);
            trigger.SelectedIndex = 1;
            Need(trigger.GetItemText(trigger.SelectedItem) == (english ? "Hit effects · Melee 1" : "命中效果 · 近戰 1"),
                "On-hit scope caption: " + trigger.GetItemText(trigger.SelectedItem));
            Need(options.Items.Cast<EquipmentEffectOption>().All(option =>
                english ? !HasHan(options.GetItemText(option)) : options.GetItemText(option) == option.Label),
                "On-hit preset names are incomplete");
            Need(effects.Items[0].ToString().Contains(english ? "Fire damage" : "火焰傷害")
                && effects.Items[0].ToString().Contains("+11"), "On-hit label or amount missing: " + effects.Items[0]);
            CheckUsage(dialog, data, english);
        }
    }

    static void CheckAmmunition(byte[] original)
    {
        byte[] data = (byte[])original.Clone();
        ItemBytes.PutU16(data, 0x1c, 5); // Arrows
        data[AbilityOffset] = 2; // Ranged
        var draft = new ItemDesign { Game = "BGEE", Code = "TESTARW", Template = "AROW01",
            Name = "測試箭矢", Story = "原始遊戲文字", Data = data };
        var ui = new UiLanguage();
        using (var editor = new ItemDesignEditor())
        using (var picker = ui.Picker())
        {
            editor.BindLanguage(ui);
            editor.SetDesign(draft, null);
            var label = (Label)typeof(ItemDesignEditor).GetField("ammunitionUsage", Members).GetValue(editor);
            var preview = (TextBox)typeof(ItemDesignEditor).GetField("descriptionPreview", Members).GetValue(editor);
            string chinese = label.Text, gameText = preview.Text, description = draft.Description;
            var before = (byte[])draft.Data.Clone();
            Need(chinese.Contains("7") && chinese.Contains("沿用原值（37）"), "Missing Chinese ammunition usage: " + chinese);
            picker.SelectedIndex = 1;
            Need(label.Text.Contains("7") && label.Text.Contains("Keep value (37)") && !HasHan(label.Text),
                "Missing English ammunition usage: " + label.Text);
            picker.SelectedIndex = 0;
            Need(label.Text == chinese && preview.Text == gameText && draft.Description == description &&
                draft.Data.SequenceEqual(before), "Switching language changed ammunition data or game text");
        }
    }

    [STAThread]
    static int Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        try
        {
            Application.EnableVisualStyles();
            byte[] data = Item();
            byte[] original = (byte[])data.Clone();
            CheckDialog(data, true);
            CheckDialog(data, false);
            CheckAmmunition(data);
            Need(data.SequenceEqual(original), "The supplied draft was modified");
            Console.WriteLine("Equipment language checks passed without game files or saves.");
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error.GetBaseException().Message);
            return 1;
        }
    }
}
