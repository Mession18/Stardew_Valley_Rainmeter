// Catalog, consolidated categories and search tests. Only isolated fixture data is written.
using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using System.Reflection;
using System.Collections.Generic;

static class TestsCatalog12
{
    static string folder;
    static int checks;
    static void Check(bool ok, string text)
    {
        if (!ok)
            throw new Exception("Catalog12: " + text);
        checks++;
        File.AppendAllText(Path.Combine(folder, "checks.txt"), "PASS: " + text + "\n");
    }

    static T Find<T>(Control c, string name)
        where T : Control
    {
        return (T)c.Controls.Find(name, true).Single();
    }

    static void Capture(Form f, string name)
    {
        Application.DoEvents();
        using (var b = new Bitmap(f.Width, f.Height))
        {
            f.DrawToBitmap(b, new Rectangle(0, 0, b.Width, b.Height));
            b.Save(Path.Combine(folder, name + ".png"));
        }
    }

    static bool Tagged(CatalogIcon11 item, string tag)
    {
        return (item.tags ?? new string[0]).Contains(tag);
    }

    static ContextMenuStrip OpenCategory(WoodChoice choice)
    {
        choice.FindForm().Activate();
        choice.Focus();
        Application.DoEvents();
        typeof(WoodChoice).GetMethod("OnMouseUp", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(choice, new object[] { new MouseEventArgs(MouseButtons.Left, 1, 20, 20, 0) });
        Application.DoEvents();
        var menu = (ContextMenuStrip)typeof(WoodChoice).GetField("popup", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(choice);
        Check(menu != null && !menu.IsDisposed && menu.Visible, "actual category menu opens");
        return menu;
    }

    static object Ordered(object value)
    {
        var map = value as IDictionary<string, object>;
        if (map != null)
        {
            var result = new SortedDictionary<string, object>(StringComparer.Ordinal);
            foreach (var pair in map)
                result[pair.Key] = Ordered(pair.Value);
            return result;
        }

        var array = value as System.Collections.IList;
        if (array != null)
            return array.Cast<object>().Select(Ordered).ToArray();
        return value;
    }

    static string Canonical(string text)
    {
        var serializer = new JavaScriptSerializer();
        return serializer.Serialize(Ordered(serializer.DeserializeObject(text)));
    }

    public static void Run()
    {
        string old = Store.Data;
        checks = 0;
        folder = Path.Combine(Store.Root, "tests", "results", "catalog13-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
        Directory.CreateDirectory(folder);
        Directory.CreateDirectory(Path.Combine(folder, "icons"));
        Store.Data = folder;
        try
        {
            var items = IconLibrary11.Items();
            Check(items.Count >= 1100, "more than 1100 records");
            Check(items.Select(x => x.id).Distinct().Count() == items.Count, "unique stable IDs");
            foreach (var item in items)
                Check(IconLibrary11.Resolve("stardew:" + item.id) != null, "resource exists: " + item.id);
            Check(items.Count(x => x.category == "设备与摆件") == 182, "all 182 large craftable definitions");
            Check(items.Count(x => x.category == "工具") == 37, "all 37 tool definitions and upgrade levels");
            Check(items.Count(x => x.category == "武器") == 67, "all 67 weapon definitions");
            Check(items.Count(x => Tagged(x, "花色变体")) == 26, "all crop-configured flower colors");
            Check(items.Count(x => Tagged(x, "传说鱼一代")) == 5 && items.Count(x => Tagged(x, "传说鱼二代")) == 5, "both legendary generations retained");
            Check(items.Where(x => Tagged(x, "传说鱼一代") || Tagged(x, "传说鱼二代")).All(x => x.category == "鱼类"), "all legendary fish belong to fish");
            Check(items.Where(x => Tagged(x, "花色变体") || Tagged(x, "花卉与花色")).All(x => x.category == "花卉"), "all flower colours belong to flowers");
            Check(items.Single(x => x.id == "weapon-65").keywords.Contains("彩虹猫剑"), "Meowmere alias retained");
            Check(items.Count(x => Tagged(x, "姜岛与齐先生")) >= 40, "island/Qi search tags retained");
            var json = new JavaScriptSerializer();
            string file = Path.Combine(folder, "fixture.txt");
            File.WriteAllText(file, "not executed");
            Store.Update(v => v.tasks.Add(new TaskItem { id = "fixture", text = "真实任务不受影响", mode = "pomodoro", remaining = 57.25, sessions = 2 }));
            Store.Put(0, file);
            string before = json.Serialize(Store.Load().tasks), id = Store.Load().slots[0].entryId;
            foreach (int delta in new[]
            {
                1,
                1,
                1,
                -1,
                -1,
                -1,
                7,
                -7,
                0,
                3,
                -3
            }

            )
            {
                int prior = Store.Load().hotbarPage;
                FeatureMain.Run(new[] { "--hotbar-step", delta.ToString() });
                Check(Store.Load().hotbarPage == ((prior + delta) % 3 + 3) % 3, "cyclic row step " + delta);
            }

            Check(Store.Load().hotbarPage == 0, "row cycle returns to start");
            ContextMenuStrip owned = null;
            string[] categories;
            var searchCounts = new Dictionary<string, int>();
            using (var f = new IconPicker11(0))
            {
                f.Show();
                Application.DoEvents();
                var q = Find<WoodText>(f, "IconSearch");
                var cat = Find<WoodChoice>(f, "IconCategory");
                var grid = Find<IconGrid11>(f, "IconGrid");
                categories = (string[])cat.Items.Clone();
                var expected = new[]
                {
                    "全部图标"
                }.Concat(items.Select(x => x.category).Distinct()).Concat(new[] { "自定义" }).ToArray();
                Check(categories.SequenceEqual(expected) && categories.Length == 18, "all-icons, 16 unchanged game categories and custom library");
                Check(!categories.Intersect(new[] { "花卉与花色", "花卉变体", "花色变体", "姜岛与齐先生", "传说鱼一代", "传说鱼二代" }).Any(), "topic filters absent from category dropdown");
                int partition = 0;
                for (int n = 0; n < categories.Length; n++)
                {
                    var popup = OpenCategory(cat);
                    if (owned != null)
                        Check(Object.ReferenceEquals(owned, popup), "category menu reused safely");
                    owned = popup;
                    popup.Items[n].PerformClick();
                    if (popup.Visible)
                        popup.Close(ToolStripDropDownCloseReason.ItemClicked);
                    Application.DoEvents();
                    Check(!popup.IsDisposed, "closing category does not destroy its menu");
                    int count = n == 0 ? items.Count : items.Count(x => x.category == categories[n]);
                    Check(grid.Items.Count == count, "main category contains exactly its own icons: " + categories[n]);
                    if (n > 0)
                    {
                        partition += count;
                        Check(grid.Items.All(x => x.category == categories[n]), "no region/tag cross-category leakage");
                    }

                    if (categories[n] == "鱼类")
                        Capture(f, "picker-fish");
                    if (categories[n] == "花卉")
                        Capture(f, "picker-flowers");
                }

                Check(partition == items.Count, "main categories partition every icon without dropping or duplicating entries");
                cat.SelectedIndex = 0;
                foreach (string tag in new[]
                {
                    "传说鱼一代",
                    "传说鱼二代",
                    "花色变体",
                    "姜岛",
                    "齐先生"
                }

                )
                {
                    q.Text = tag;
                    Application.DoEvents();
                    int count = tag == "姜岛" || tag == "齐先生" ? items.Count(x => Tagged(x, "姜岛与齐先生")) : items.Count(x => Tagged(x, tag));
                    Check(grid.Items.Count >= count && grid.Items.Count > 0, "removed topic remains searchable: " + tag);
                    searchCounts[tag] = grid.Items.Count;
                }

                cat.SelectedIndex = Array.IndexOf(cat.Items, "鱼类");
                q.Text = "传说鱼 二代";
                Application.DoEvents();
                Check(grid.Items.Count == 5 && grid.Items.All(x => Tagged(x, "传说鱼二代") && x.category == "鱼类"), "fish category plus generation search");
                Capture(f, "search-fish-generation2");
                cat.SelectedIndex = Array.IndexOf(cat.Items, "花卉");
                q.Text = "郁金香 黄";
                Application.DoEvents();
                Check(grid.Items.Count > 0 && grid.Items.All(x => x.category == "花卉" && x.name.Contains("郁金香") && x.name.Contains("黄")), "multi-word flower colour search");
                searchCounts[q.Text] = grid.Items.Count;
                Capture(f, "search-yellow-tulip");
                q.Text = "  蓝爵\t浅蓝  ";
                Application.DoEvents();
                Check(grid.Items.Count > 0 && grid.Items.All(x => x.name.Contains("浅蓝")), "Unicode whitespace-separated search terms");
                q.Text = "彩虹猫剑";
                Application.DoEvents();
                Check(grid.Items.Count == 0, "selected flower category is respected during weapon search");
                cat.SelectedIndex = Array.IndexOf(cat.Items, "设备与摆件");
                q.Text = "姜岛";
                Application.DoEvents();
                Check(grid.Items.Count > 0 && grid.Items.All(x => x.category == "设备与摆件"), "regional search stays within equipment category");
                Capture(f, "search-island-equipment");
                cat.SelectedIndex = 0;
                q.Text = "qI";
                Application.DoEvents();
                Check(grid.Items.Count > 0, "English Qi search remains case insensitive");
                q.Text = "彩虹猫剑";
                Application.DoEvents();
                Check(grid.Items.Count == 1 && grid.Items[0].id == "weapon-65", "Meowmere alias search in actual picker");
                Capture(f, "picker-meowmere");
                grid.Selected = 0;
                f.Controls.OfType<PixelButton>().Single(x => x.Text == "应用").PerformClick();
            }

            Check(owned != null && owned.IsDisposed, "closing picker releases owned category menu");
            Check(Store.Load().slots[0].customIcon == "stardew:weapon-65" && Store.Load().slots[0].entryId == id && Store.Load().slots[0].path == file, "apply preserves target and identity");
            Check(Canonical(json.Serialize(Store.Load().tasks)) == Canonical(before) && File.ReadAllText(file) == "not executed", "tasks and source file preserved");
            File.WriteAllText(Path.Combine(folder, "PASS.json"), json.Serialize(new { checks, catalog = items.Count, categories, searchCounts, allTools = true, allWeapons = true, allLargeCraftables = true, flowerVariants = 26, legendaryFamily = 5, wheelCommand = true, realDataTouched = false }));
            File.WriteAllText(Path.Combine(Store.Root, "docs", "latest-catalog12-tests.txt"), folder);
            File.WriteAllText(Path.Combine(Store.Root, "docs", "latest-categories13-tests.txt"), folder);
        }
        finally
        {
            Store.Data = old;
        }
    }
}
