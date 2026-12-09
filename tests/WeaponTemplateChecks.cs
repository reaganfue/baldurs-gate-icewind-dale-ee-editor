using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using ThreeRealms;

internal static class WeaponTemplateChecks
{
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }

    private static T Field<T>(ItemsView view, string name)
    {
        return (T)typeof(ItemsView).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(view);
    }

    private static ItemInfo RequiredItem(ResourceCatalog catalog, string code)
    {
        var item = catalog.Find(code);
        Require(item != null, catalog.Root + " missing fixture " + code);
        return item;
    }

    private static void CheckDraft(ItemsView view, ItemInfo source)
    {
        var draft = Field<ItemDesign>(view, "draft");
        Require(draft != null && draft.Template == source.Code && draft.Code != source.Code,
            "The selected item must open a new draft: " + source.Code);
        byte[] expected = source.CopyData();
        byte[] actual = draft.Data;
        uint flags = ItemBytes.U32(expected, 0x18);
        uint draftFlags = ItemBytes.U32(actual, 0x18);
        Require(draftFlags == flags || draftFlags == (flags | Inventory.MovableFlag),
            "Template changed unrelated item flags: " + source.Code);
        ItemBytes.PutU32(expected, 0x18, draftFlags);
        Require(actual.SequenceEqual(expected), "Template changed attack or equipment data: " + source.Code);
    }

    private static void CheckTemplates(string game, ResourceCatalog catalog)
    {
        var godbow = RequiredItem(catalog, "GODBOW");
        var normalBow = RequiredItem(catalog, "BOW05");
        var armor = RequiredItem(catalog, "CHAN01");
        var arrows = RequiredItem(catalog, "AROW01");
        var alternateBow = catalog.Find("BOW99") ?? normalBow;
        using (var view = new ItemsView())
        using (view.DesignPage)
        {
            view.SetContext(game, catalog.Root, catalog);
            var groups = Field<ComboBox>(view, "groups");
            var templates = Field<ComboBox>(view, "templates");
            var listed = new HashSet<ItemInfo>();
            foreach (string group in groups.Items.Cast<string>().ToArray())
            {
                groups.SelectedItem = group;
                listed.UnionWith(templates.Items.Cast<ItemInfo>());
            }
            Require(listed.SetEquals(catalog.Items), "Template picker omitted items in " + game);

            groups.SelectedItem = "武器";
            Require(templates.Items.Contains(godbow) && templates.Items.Contains(alternateBow),
                "Both bows must appear in the weapon template group");
            groups.SelectedItem = armor.Category;
            Require(templates.Items.Contains(armor), "Armor must appear in its template group");
            groups.SelectedItem = arrows.Category;
            Require(templates.Items.Contains(arrows), "Ammunition must retain its template group");

            groups.SelectedItem = "武器";
            templates.SelectedItem = alternateBow;
            Field<Button>(view, "createDesign").PerformClick();
            CheckDraft(view, alternateBow);
        }
        using (var view = new ItemsView())
        using (view.DesignPage)
        {
            view.SetContext(game, catalog.Root, catalog);
            Field<TextBox>(view, "query").Text = godbow.Code;
            var visible = Field<List<ItemInfo>>(view, "visible");
            int row = visible.IndexOf(godbow);
            Require(row >= 0, "The catalog search must find GODBOW");
            var grid = Field<DataGridView>(view, "grid");
            grid.CurrentCell = grid.Rows[row].Cells[0];
            var clone = Field<Button>(view, "clone");
            Require(clone.Enabled, "GODBOW must be selectable as a template from the catalog");
            clone.PerformClick();
            CheckDraft(view, godbow);
        }
    }

    [STAThread]
    static void Main(string[] args)
    {
        if(args.Length==0)throw new ArgumentException("Provide installed game folders to inspect.");
        foreach(string path in args)
        {
            var game=GameProfile.All.Single(g=>g.IsValidInstall(path));
            foreach(string language in new[]{"en_US","zh_CN"}.Intersect(ResourceCatalog.Languages(path)))
            {
                var catalog=ResourceCatalog.Open(path,language);
                CheckTemplates(game.Id,catalog);
                Console.WriteLine("{0} {1}: all {2} items listed; both template entry points preserve item data.",
                    game.Id,language,catalog.Items.Count);
            }
        }
    }
}
