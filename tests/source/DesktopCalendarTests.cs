// Integration of the desktop views with isolated task data; no user input is injected.
using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Reflection;
using System.Web.Script.Serialization;

static class DesktopCalendarTests
{
    static string folder;
    static int checks;
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern IntPtr GetForegroundWindow();
    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    static extern int GetWindowText(IntPtr h, System.Text.StringBuilder b, int length);
    static string FocusTarget()
    {
        var h = GetForegroundWindow();
        var title = new System.Text.StringBuilder(200);
        GetWindowText(h, title, 200);
        return h + " / " + title;
    }

    static void Check(bool ok, string message)
    {
        if (!ok)
            throw new Exception("Desktop calendar: " + message);
        checks++;
        File.AppendAllText(Path.Combine(folder, "checks.txt"), "PASS " + message + "\n");
    }

    static T Find<T>(Control parent, string name)
        where T : Control
    {
        return (T)parent.Controls.Find(name, true).Single();
    }

    static string Json(object value)
    {
        return new JavaScriptSerializer
        {
            MaxJsonLength = 16777216
        }.Serialize(value);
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
        string old = Store.Data;
        folder = Path.Combine(Store.Root, "tests", "results", "desktop-calendar-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
        Directory.CreateDirectory(folder);
        Directory.CreateDirectory(Path.Combine(folder, "icons"));
        Store.Data = folder;
        checks = 0;
        try
        {
            Holidays();
            Appearance();
            CustomIcons();
            Projection();
            Deletion();
            WidgetMenus();
            File.WriteAllText(Path.Combine(folder, "PASS.json"), Json(new { checks, solarTerms2026 = 24, holidayLabels = true, birthdayAppearance = true, customIcons = true, independentViews = true, themedDeletion = true, taskDataOnlyFixtures = true }));
            Directory.CreateDirectory(Path.Combine(Store.Root, "docs"));
            File.WriteAllText(Path.Combine(Store.Root, "docs", "latest-desktop-calendar-tests.txt"), folder);
        }
        finally
        {
            Store.Data = old;
        }
    }

    static void Holidays()
    {
        // HKO 2026 conversion table, UTC+8 civil dates, https://www.hko.gov.hk/tc/gts/time/calendar/pdf/files/2026.pdf
        int[] days =
        {
            5,
            20,
            4,
            18,
            5,
            20,
            5,
            20,
            5,
            21,
            5,
            21,
            7,
            23,
            7,
            23,
            7,
            23,
            8,
            23,
            7,
            22,
            7,
            22
        };
        var terms = CalendarHolidays.SolarTerms(2026);
        Check(terms.Count == 24, "24 separate solar terms");
        for (int n = 0; n < 24; n++)
            Check(terms.ContainsKey(new DateTime(2026, n / 2 + 1, days[n])), "HKO term date " + (n + 1));
        Check(CalendarHolidays.Describe(new DateTime(2026, 2, 17)).labels.Contains("春节"), "lunar New Year follows lunar date");
        Check(CalendarHolidays.Describe(new DateTime(2026, 2, 16)).labels.Contains("除夕"), "New Year's Eve works for 29-day final month");
        Check(CalendarHolidays.Describe(new DateTime(2026, 6, 19)).labels.Contains("端午节"), "Dragon Boat Festival");
        Check(CalendarHolidays.Describe(new DateTime(2026, 9, 25)).labels.Contains("中秋节"), "Mid-Autumn Festival");
        Check(CalendarHolidays.Describe(new DateTime(2020, 10, 1)).labels.Contains("国庆节") && CalendarHolidays.Describe(new DateTime(2020, 10, 1)).labels.Contains("中秋节"), "coincident festivals retained");
        Check(CalendarHolidays.Describe(new DateTime(2026, 10, 8)).primary == "寒露", "solar term replaces lunar day caption");
        Check(!CalendarHolidays.Describe(new DateTime(2026, 10, 2)).special, "no guessed official adjusted vacation period");
        Check(CalendarHolidays.Describe(new DateTime(2026, 10, 4)).primary == "廿四", "normal dates retain lunar day");
    }

    static void Appearance()
    {
        using (var f = new TaskEditor(null, new DateTime(2027, 9, 15)))
        {
            f.Show();
            Application.DoEvents();
            Find<WoodText>(f, "TaskText").Text = "生日测试活动";
            Find<WoodChoice>(f, "EventKind").SelectedIndex = 2;
            Check(Find<WoodChoice>(f, "RepeatFrequency").SelectedIndex == 4, "birthday presets yearly recurrence");
            Check(Find<WoodChoice>(f, "EventEffect").SelectedIndex == 3, "birthday presets gentle confetti");
            Find<WoodChoice>(f, "EventColor").SelectedIndex = 7;
            Find<WoodText>(f, "EventColorHex").Text = "#784EC4";
            var scroll = Find<WoodScroll15>(f, "EditorScroll");
            scroll.ScrollControlIntoView(Find<EventAppearanceEditor>(f, "EventAppearance"));
            Capture(f, "birthday-editor");
            f.Controls.OfType<PixelButton>().Single(b => b.Text == "保存").PerformClick();
            Check(f.Value != null && f.Value.eventKind == "birthday" && f.Value.eventColor == "784EC4" && f.Value.icon == "stardew:object-221", "type color and cake saved in draft");
            Store.Update(v => Recurrence15.Save(v, null, f.Value, f.TimingChanged, false));
        }

        var series = Store.Load().series.Single();
        var later = Recurrence15.Instance(series, new DateTime(2028, 9, 15));
        Check(later.eventKind == "birthday" && later.eventColor == "784EC4" && later.eventEffect == "confetti", "future birthday inherits appearance");
        var state = new DesktopState();
        var t = new TaskItem
        {
            id = "active",
            mode = "pomodoro",
            remaining = 52.3,
            sessions = 2,
            running = false,
            alertPending = true
        };
        state.tasks.Add(t);
        var draft = Recurrence15.Copy(t);
        draft.eventColor = "339977";
        draft.eventEffect = "hearts";
        TaskClock.ApplyEdit(state, t.id, draft, false);
        Check(t.remaining == 52.3 && t.sessions == 2 && t.alertPending && t.eventEffect == "hearts", "appearance edit does not reset live timing state");
        bool invalid = false;
        try
        {
            EventAppearance.NormalizeColor("../invalid");
        }
        catch (ArgumentException)
        {
            invalid = true;
        }

        Check(invalid, "invalid color rejected");
    }

    static void CustomIcons()
    {
        string before = Json(Hotbar11.All(Store.Load()).ToArray());
        string file = Path.Combine(folder, "自选活动图.png");
        using (var picture = new Bitmap(16, 16))
        {
            using (var g = Graphics.FromImage(picture))
                g.Clear(Color.CornflowerBlue);
            picture.Save(file);
        }

        string id = IconLibrary11.Import(file), selected = null;
        Check(CustomIconLibrary.Items().Single().name == "自选活动图", "import stores a readable name without external dependency");
        using (var f = new IconPicker11(value => selected = value, null))
        {
            f.Show();
            Application.DoEvents();
            var category = Find<WoodChoice>(f, "IconCategory");
            category.SelectedIndex = Array.IndexOf(category.Items, "自定义");
            var grid = Find<IconGrid11>(f, "IconGrid");
            Check(grid.Items.Count == 1 && grid.Items[0].custom, "custom-only filter");
            grid.Selected = 0;
            Capture(f, "custom-icons");
            f.Controls.OfType<PixelButton>().Single(b => b.Text == "应用").PerformClick();
        }

        Check(selected == id && before == Json(Hotbar11.All(Store.Load()).ToArray()), "task icon reuse does not touch any hotbar entry");
        Check(IconLibrary11.Items().Count == 1124, "game icon catalog remains intact");
    }

    static void Projection()
    {
        DateTime day = new DateTime(2026, 10, 8);
        Store.Update(v =>
        {
            v.tasks.Clear();
            v.series.Clear();
            for (int i = 0; i < 5; i++)
                v.tasks.Add(new TaskItem { id = "desktop-" + i, text = "任务 " + i, plannedDate = TaskDates14.Key(day), done = i < 2, eventColor = "CE638B", eventEffect = i == 4 ? "hearts" : "none", icon = "stardew:weapon-65" });
        });
        string before = File.ReadAllText(Path.Combine(folder, "desktop.json"));
        DesktopCalendar.Initialize();
        DesktopCalendar.Select(day);
        var options = DesktopCalendar.Load();
        Check(options.selected == "2026-10-08", "selected date persists independently");
        Check(DesktopCalendar.AgendaItems(Store.Load(), options, new JournalFilter15()).Count == 3, "agenda hides completed while month retains counts");
        var filter = new JournalFilter15
        {
            completed = true
        };
        Check(DesktopCalendar.AgendaItems(Store.Load(), options, filter).Count == 5, "completed items can be included");
        var items = Recurrence15.Expand(Store.Load(), day, day);
        using (var bitmap = CalendarDrawing.Calendar(options, items))
        {
            Check(bitmap.Size == new Size(760, 620), "large independent calendar canvas");
            bitmap.Save(Path.Combine(folder, "calendar-with-tasks.png"));
        }

        using (var bitmap = CalendarDrawing.Agenda(options, Store.Load(), items, 0))
        {
            Check(bitmap.Size == new Size(576, 720), "clock-width agenda artwork with readable rows");
            bitmap.Save(Path.Combine(folder, "agenda-with-tasks.png"));
        }

        using (var a = CalendarDrawing.Effects(options, items, 0))
        using (var b = CalendarDrawing.Effects(options, items, 1))
        {
            bool differs = false;
            for (int y = 0; y < a.Height && !differs; y++)
                for (int x = 0; x < a.Width; x++)
                    if (a.GetPixel(x, y) != b.GetPixel(x, y))
                    {
                        differs = true;
                        break;
                    }

            Check(differs, "two gentle effect frames really differ");
            a.Save(Path.Combine(folder, "calendar-effects.png"));
        }

        Check(before == File.ReadAllText(Path.Combine(folder, "desktop.json")), "view changes never modify task completion or unread markers");
        Check(DesktopCalendar.FindShown(Store.Hex("desktop-4"), "2026-10-08").id == "desktop-4", "safe row ID resolves correct task");
        DesktopCalendar.Shift(1);
        Check(DesktopCalendar.Load().month == "2026-11-01", "next-month action");
        DesktopCalendar.Change(v => v.effects = false);
        DesktopCalendar.Publish(true);
        Check(File.ReadAllText(Path.Combine(DesktopCalendar.Output, "view.tsv")).Contains("effects\t0"), "effects toggle publishes to Rainmeter");
    }

    static void WidgetMenus()
    {
        using (var filter = new TaskFilterButton15(JournalFilter15.Load()))
        {
            filter.OpenAt(Cursor.Position);
            Application.DoEvents();
            Check(filter.Popup != null && filter.Popup.Visible, "desktop filter opens the native dropdown without a hidden host");
            filter.Popup.Close(ToolStripDropDownCloseReason.AppClicked);
            Application.DoEvents();
            Check(!filter.Popup.Visible, "outside-dismiss closes the dropdown");
        }

        using (var host = new DesktopMenuHost(null, null))
        {
            host.Show();
            var settle = System.Diagnostics.Stopwatch.StartNew();
            while (settle.ElapsedMilliseconds < 250)
            {
                Application.DoEvents();
                System.Threading.Thread.Sleep(10);
            }

            Check(host.Visible && host.Controls.OfType<PixelButton>().Count() >= 5, "explicit-click context menu stays open after activation settles");
            bool before = DesktopCalendar.Load().allTasks;
            host.Controls.OfType<PixelButton>().Single(b => b.Text.Contains("列表")).PerformClick();
            Application.DoEvents();
            Check(!host.Visible && DesktopCalendar.Load().allTasks != before, "menu selection changes setting once and closes");
        }

        using (var host = new DesktopMenuHost(null, null))
        using (var outside = new Form
        {
            Text = "StardewUI isolated outside click"
        }

        )
        {
            host.Show();
            Application.DoEvents();
            outside.Show();
            outside.Activate();
            Application.DoEvents();
            Check(!host.Visible, "context menu dismisses when another window receives focus");
            outside.Close();
        }
    }

    static void Deletion()
    {
        var task = Store.Load().tasks.First();
        using (var owner = new ParchmentForm())
        using (var timer = new System.Windows.Forms.Timer
        {
            Interval = 30
        }

        )
        {
            owner.Show();
            Application.DoEvents();
            timer.Tick += (s, e) =>
            {
                var dialog = Application.OpenForms.OfType<ThemedConfirm>().FirstOrDefault();
                if (dialog == null)
                    return;
                timer.Stop();
                Capture(dialog, "themed-delete");
                dialog.Controls.OfType<PixelButton>().Single(b => b.Text == "删除").PerformClick();
            };
            timer.Start();
            TaskActions15.Delete(owner, task);
            timer.Stop();
            owner.Close();
        }

        Check(!Store.Load().tasks.Any(t => t.id == task.id), "single-task deletion uses themed confirmation");
        Check(Store.Load().tasks.Count == 4, "deletion does not remove unrelated tasks");
    }
}
