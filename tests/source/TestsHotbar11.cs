// Isolated tests: never replace live entries or execute user files/programs.
using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using System.Collections.Generic;

static class TestsHotbar11
{
    static string folder;
    static int checks;
    static void Check(bool yes, string name)
    {
        if (!yes)
            throw new Exception("Hotbar11: " + name);
        checks++;
        File.AppendAllText(Path.Combine(folder, "checks.txt"), "PASS: " + name + "\n");
    }

    static T Find<T>(Control parent, string name)
        where T : Control
    {
        return (T)parent.Controls.Find(name, true).Single();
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

    public static void Run()
    {
        string oldData = Store.Data;
        folder = Path.Combine(Store.Root, "tests", "results", "hotbar11-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
        Directory.CreateDirectory(folder);
        Store.Data = folder;
        Directory.CreateDirectory(Path.Combine(folder, "icons"));
        checks = 0;
        try
        {
            string a = Path.Combine(folder, "fixture-a.txt"), b = Path.Combine(folder, "fixture-b.txt");
            File.WriteAllText(a, "unchanged-original");
            File.WriteAllText(b, "second-original");
            var serializer = new JavaScriptSerializer();
            Store.Update(v => v.tasks.Add(new TaskItem { id = "preserved", text = "不会混入真实任务", mode = "pomodoro", remaining = 58.5, sessions = 1, stage = "break" }));
            Store.Put(0, a);
            Store.Put(1, b);
            var v = Store.Load();
            string tasks = serializer.Serialize(v.tasks), first = v.slots[0].entryId;
            Check(v.slots.Length == 12 && v.extraSlots.Length == 24 && v.hotbarPage == 0, "old row is preserved, two empty rows are added");
            Check(IconLibrary11.Items().Count >= 150, "at least 150 local game icons");
            foreach (var item in IconLibrary11.Items())
                Check(IconLibrary11.Resolve("stardew:" + item.id) != null, "catalog asset exists " + item.id);
            Hotbar11.SetIcon(first, "stardew:object-74");
            v = Store.Load();
            Check(v.slots[0].path == a && v.slots[0].customIcon == "stardew:object-74", "custom icon changes picture only");
            string iconFile = Hotbar11.RenderIcon(v.slots[0]);
            Check(File.Exists(Path.Combine(folder, "icons", iconFile)), "rendered cache exists");
            Hotbar11.Page(1);
            Check(Store.Load().hotbarPage == 1 && Store.Load().slots[0].entryId == first, "switching preserves first row");
            Store.Put(12, b);
            Store.Put(23, a);
            v = Store.Load();
            Check(Hotbar11.VisibleIndex(v, 0) == 12 && Hotbar11.At(v, 23).path == a, "second-row indices");
            FeatureMain.Run(new[] { "--swap", "1", "12" });
            v = Store.Load();
            Check(Hotbar11.At(v, 12).path == a && Hotbar11.At(v, 23).path == b, "native-style swap applies to visible row, not row one");
            Check(v.slots[0].entryId == first && v.slots[0].customIcon == "stardew:object-74", "swapping second row does not touch first");
            Hotbar11.MoveToRow(0, 2);
            v = Store.Load();
            Check(v.slots[0] == null && Hotbar11.At(v, 24).entryId == first, "cross-row move preserves identity and icon");
            Hotbar11.SetIcon(first, "stardew:object-72");
            Check(Hotbar11.At(Store.Load(), 24).customIcon == "stardew:object-72", "open picker applies to entry after it moves");
            Hotbar11.Page(2);
            v = Store.Load();
            Check(Hotbar11.VisibleIndex(v, 11) == 35 && Hotbar11.At(v, 24).path == a, "third row survives JSON reload");
            string moved = Path.Combine(folder, "renamed-a.txt");
            File.Move(a, moved);
            Check(SlotTracking9.Resolve(24) == moved, "file identity repair works on third row");
            Check(Hotbar11.At(Store.Load(), 24).customIcon == "stardew:object-72", "path repair keeps custom icon");
            Hotbar11.SetIcon(first, null);
            Check(Hotbar11.At(Store.Load(), 24).customIcon == null, "restore original icon");
            string image = Path.Combine(folder, "custom-source.png");
            using (var bitmap = new Bitmap(64, 32))
            {
                using (var g = Graphics.FromImage(bitmap))
                    g.Clear(Color.ForestGreen);
                bitmap.Save(image);
            }

            string custom = IconLibrary11.Import(image);
            File.Delete(image);
            Check(IconLibrary11.Resolve(custom) != null, "import copied into project, source can move");
            Hotbar11.SetIcon(first, custom);
            Check(Hotbar11.At(Store.Load(), 24).customIcon == custom, "custom PNG assignment persists");
            string ico = Path.Combine(folder, "test.ico");
            using (var stream = File.Create(ico))
                SystemIcons.Information.Save(stream);
            Check(IconLibrary11.Resolve(IconLibrary11.Import(ico)) != null, "ICO import is decoded as an icon");
            Check(IconLibrary11.Resolve("custom:../../outside") == null && IconLibrary11.Resolve("stardew:../bad") == null, "reject unsafe icon paths");
            Check(tasks == serializer.Serialize(Store.Load().tasks), "all row/icon operations preserve task state");
            Check(File.ReadAllText(moved) == "unchanged-original" && File.ReadAllText(b) == "second-original", "file contents untouched and never launched");
            // Exercise the real themed selector, then apply a catalog item with its real button.
            using (var f = new IconPicker11(24))
            {
                f.Show();
                Application.DoEvents();
                Capture(f, "icon-picker");
                var search = Find<WoodText>(f, "IconSearch");
                search.Text = "五彩碎片";
                Application.DoEvents();
                var grid = Find<IconGrid11>(f, "IconGrid");
                Check(grid.Items.Any(x => x.id == "object-74") && grid.Items.Count < IconLibrary11.Items().Count, "search filters expanded catalog");
                grid.Selected = grid.Items.FindIndex(x => x.id == "object-74");
                f.Controls.OfType<PixelButton>().Single(x => x.Text == "应用").PerformClick();
                Check(Hotbar11.At(Store.Load(), 24).customIcon == "stardew:object-74", "real apply button saves chosen picture");
            }

            using (var f = new SlotMenu(24))
            {
                f.Show();
                Application.DoEvents();
                f.Close();
            }

            // A full destination row is never overwritten by a cross-row move.
            for (int i = 12; i < 24; i++)
                Store.Put(i, b);
            bool rejected = false;
            try
            {
                Hotbar11.MoveToRow(24, 1);
            }
            catch (InvalidOperationException)
            {
                rejected = true;
            }

            Check(rejected && Hotbar11.At(Store.Load(), 24).entryId == first, "full destination leaves source intact");
            Store.Update(s => Hotbar11.Set(s, 24, null));
            Check(File.Exists(moved), "removing an entry does not delete its file");
            File.WriteAllText(Path.Combine(folder, "PASS.json"), serializer.Serialize(new { checks = checks, catalog = IconLibrary11.Items().Count, rows = 3, capacity = 36, icons = "passed", pagePersistence = "passed", trackingOnThirdRow = "passed", realUserDataTouched = false, programsLaunched = false }));
            File.WriteAllText(Path.Combine(Store.Root, "docs", "latest-hotbar11-tests.txt"), folder);
        }
        finally
        {
            Store.Data = oldData;
        }
    }
}
