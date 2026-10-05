// Scale and input checks use only fixture state/windows, never real tasks or global hooks.
using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Reflection;
using System.Web.Script.Serialization;

static class ModuleScalingTests
{
    static string folder;
    static int checks;
    static void Check(bool value, string label)
    {
        if (!value)
            throw new Exception("Module scaling: " + label);
        checks++;
        File.AppendAllText(Path.Combine(folder, "checks.txt"), "PASS: " + label + "\n");
    }

    static IEnumerable<Control> Tree(Control c)
    {
        yield return c;
        foreach (Control child in c.Controls)
            foreach (var n in Tree(child))
                yield return n;
    }

    static T Find<T>(Control c, string name)
        where T : Control
    {
        return (T)c.Controls.Find(name, true).Single();
    }

    static void Capture(Control c, string name)
    {
        Application.DoEvents();
        using (var b = new Bitmap(c.Width, c.Height))
        {
            c.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size));
            b.Save(Path.Combine(folder, name + ".png"));
        }
    }

    static void Click(Control c, int x, int y)
    {
        var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        foreach (string n in new[]
        {
            "OnMouseDown",
            "OnMouseUp"
        }

        )
            c.GetType().GetMethod(n, flags).Invoke(c, new object[] { new MouseEventArgs(MouseButtons.Left, 1, x, y, 0) });
        Application.DoEvents();
    }

    public static void Run()
    {
        string old = Store.Data;
        folder = Path.Combine(Store.Root, "tests/results", "module-scale-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
        Directory.CreateDirectory(folder);
        Directory.CreateDirectory(Path.Combine(folder, "icons"));
        Store.Data = folder;
        checks = 0;
        var errors = new List<Exception>();
        System.Threading.ThreadExceptionEventHandler handler = (s, e) => errors.Add(e.Exception);
        Application.ThreadException += handler;
        try
        {
            Store.Update(v => v.tasks.Add(new TaskItem { id = "keep", text = "保留记录", mode = "pomodoro", remaining = 57.25, sessions = 2 }));
            string data = File.ReadAllText(Path.Combine(folder, "desktop.json"));
            ModuleSettings.Initialize();
            var defaults = ModuleSettings.Read();
            Check(defaults["Calendar"] == 1.5 && defaults.Where(v => v.Key != "Calendar").All(v => v.Value == 1), "calendar default 150%, remaining module defaults 100%");
            ModuleSettings.Set("Clock", 1.25, false);
            ModuleSettings.Set("Hotbar", .75, false);
            Check(ModuleSettings.Read()["Clock"] == 1.25 && ModuleSettings.Read()["Hotbar"] == .75 && ModuleSettings.Read()["Calendar"] == 1.5, "module scales save independently");
            bool rejected = false;
            try
            {
                ModuleSettings.Set("Clock", 0, false);
            }
            catch (ArgumentException)
            {
                rejected = true;
            }

            Check(rejected, "invalid/zero scale rejected");
            Check(data == File.ReadAllText(Path.Combine(folder, "desktop.json")), "module settings never change tasks or timer progress");
            Editor();
            Dialogs();
            DynamicControls();
            Check(errors.Count == 0, "no UI thread error: " + String.Join(";", errors.Select(e => e.Message)));
            File.WriteAllText(Path.Combine(folder, "PASS.json"), new JavaScriptSerializer().Serialize(new { checks, independentModules = true, calendar150 = true, proportionalGeometry = true, scaledInput = true, roundtripNoDrift = true, dialogSettings = true, realDataTouched = false }));
            File.WriteAllText(Path.Combine(Store.Root, "docs/latest-module-scaling-tests.txt"), folder);
        }
        finally
        {
            Application.ThreadException -= handler;
            Store.Data = old;
        }
    }

    static void Editor()
    {
        using (var editor = new TaskEditor(null, DateTime.Today.AddDays(1)))
        {
            editor.Show();
            Application.DoEvents();
            Find<WoodChoice>(editor, "TimingMode").SelectedIndex = 2;
            var input = Find<WoodText>(editor, "TaskText").Input;
            input.Text = "缩放后保留中文输入";
            var scroll = Find<WoodScroll15>(editor, "EditorScroll");
            scroll.ScrollTo(0);
            var nodes = Tree(editor).ToArray();
            var before = nodes.ToDictionary(c => c, c => c.Bounds);
            var fonts = nodes.ToDictionary(c => c, c => c.Font.Size);
            foreach (double scale in new[]
            {
                .75,
                1.25,
                1.5,
                2.0,
                1.0,
                .5,
                1.0
            }

            )
            {
                editor.SetModuleScale(scale);
                Application.DoEvents();
                foreach (Control c in nodes)
                {
                    if (c == editor)
                        continue;
                    var b = before[c];
                    var a = c.Bounds;
                    Check(Math.Abs(a.Left - b.Left * scale) <= 1.1 && Math.Abs(a.Top - b.Top * scale) <= 1.1, "position scales: " + c.Name + " at " + scale);
                    Check(Math.Abs(a.Width - b.Width * scale) <= 1.1, "width scales: " + c.Name + " at " + scale);
                    if (c is TextBox || c is Label)
                        Check(Math.Abs(c.Font.Size - fonts[c] * scale) < .05, "text font scales: " + c.Name);
                }

                Check(Math.Abs(((Control)editor).Width - before[editor].Width * scale) <= 1, "dialog width and height share one factor");
                Check(input.Text == "缩放后保留中文输入", "resizing does not lose draft input");
                if (scale == 1.5)
                    Capture(editor, "editor-150");
            }

            Check(nodes.Where(c => c != editor).All(c => Math.Abs(c.Left - before[c].Left) <= 1 && Math.Abs(c.Top - before[c].Top) <= 1), "multiple scale changes restore original text/control positions");
            editor.SetModuleScale(1.5);
            var number = Find<WoodNumber>(editor, "FocusMinutes");
            int old = number.Value;
            Click(number, (int)Math.Round((number.Width - 20) * 1.5), (int)Math.Round(number.Height / 2.0 * 1.5));
            Check(number.Value == old + 1, "scaled plus button uses the same logical hit coordinates");
            var toggle = Find<WoodToggle14>(editor, "AutoComplete");
            bool checkedBefore = toggle.Checked;
            Click(toggle, 18, 20);
            Check(toggle.Checked != checkedBefore, "scaled checkbox receives clicks correctly");
            var date = Find<WoodDate>(editor, "PlannedDate");
            date.OpenCalendar();
            Application.DoEvents();
            var popup = date.CalendarPopup;
            var child = ((ToolStripControlHost)popup.Items[0]).Control;
            Check(popup.Visible && UiUnits.Factor(child) == 1.5 && popup.Width == child.Width, "date dropdown follows owner scale and remains modeless");
            popup.Close();
            Application.DoEvents();
            Find<WoodChoice>(editor, "RepeatFrequency").SelectedIndex = 2;
            Application.DoEvents();
            scroll.ScrollTo(scroll.Maximum);
            Check(scroll.Offset > 0 && !scroll.HorizontalScroll.Visible && !scroll.VerticalScroll.Visible, "themed scrolling still works after dynamic panel layout");
            Capture(editor, "editor-150-scrolled");
            editor.Controls.OfType<PixelButton>().Single(b => b.Text == "保存").PerformClick();
            Check(editor.Value != null && editor.Value.text == "缩放后保留中文输入", "scaled editor saves through its real button");
        }
    }

    static void Dialogs()
    {
        foreach (Func<ParchmentForm> make in new Func<ParchmentForm>[]
        {
            () => new ThemedConfirm("删除任务", "确认框内容也应按比例缩放。", "删除"),
            () => new IconPicker11(icon =>
            {
            }, null),
            () => new WeatherDialog()
        }

        )
            using (var f = make())
            {
                f.Show();
                Application.DoEvents();
                var original = ((Control)f).ClientSize;
                f.SetModuleScale(.75);
                Application.DoEvents();
                Check(Math.Abs(((Control)f).Width - original.Width * .75) <= 1, "independent popup width " + f.GetType().Name);
                Check(Math.Abs(((Control)f).Height - original.Height * .75) <= 1, "independent popup height " + f.GetType().Name);
                Capture(f, f.GetType().Name + "-75");
                f.SetModuleScale(1);
                f.Close();
            }

        var settings = new DialogModuleState
        {
            scale = 1.25,
            locked = true,
            positioned = true,
            x = 60,
            y = 60
        };
        DialogModules.Save("ThemedConfirm", settings);
        using (var f = new ThemedConfirm("确认", "再次打开沿用比例与锁定。", "确定"))
        {
            f.Show();
            Application.DoEvents();
            Check(f.ModuleScale == 1.25 && f.ModuleLocked, "popup scale and lock survive reopen");
            Check(((Control)f).Width == 750 && ((Control)f).Height == 363, "saved popup scales its full canvas");
            f.Close();
        }

        DialogModules.Save("ThemedConfirm", new DialogModuleState());
    }

    static void DynamicControls()
    {
        using (var parent = new ParchmentForm
        {
            ClientSize = new Size(600, 420)
        }

        )
        {
            parent.Show();
            parent.SetModuleScale(1.5);
            var row = new UnitPanel
            {
                Bounds = new Rectangle(20, 90, 200, 100)
            };
            row.Controls.Add(new UnitLabel { Text = "新加入的文字", Bounds = new Rectangle(10, 10, 180, 30), Font = PixelFont.Make(18) });
            parent.Controls.Add(row);
            Application.DoEvents();
            Check(((Control)row).Bounds == new Rectangle(30, 135, 300, 150), "dynamically added controls inherit scale");
            Check(Math.Abs(row.Controls[0].Font.Size - 27) < .01, "dynamic label font inherits scale");
            parent.Close();
        }
    }
}
