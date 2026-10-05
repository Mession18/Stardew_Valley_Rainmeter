// Additional edge cases: independent recurrence dates, progress preservation and actual input.
using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Web.Script.Serialization;

static class TestsTasks15Extra
{
    static string folder;
    static int checks;
    [DllImport("user32.dll")]
    static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
    static void Check(bool ok, string text)
    {
        if (!ok)
            throw new Exception("Tasks15Extra: " + text);
        checks++;
        File.AppendAllText(Path.Combine(folder, "checks.txt"), "PASS: " + text + "\n");
    }

    static string Json(object value)
    {
        return new JavaScriptSerializer
        {
            MaxJsonLength = 16777216
        }.Serialize(value);
    }

    static T Find<T>(Control c, string name)
        where T : Control
    {
        return (T)c.Controls.Find(name, true).Single();
    }

    public static void Run()
    {
        string old = Store.Data;
        folder = Path.Combine(Store.Root, "tests", "results", "tasks15-extra-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
        Directory.CreateDirectory(folder);
        Directory.CreateDirectory(Path.Combine(folder, "icons"));
        Store.Data = folder;
        checks = 0;
        try
        {
            Series();
            Dates();
            Controls();
            Icons();
            File.WriteAllText(Path.Combine(folder, "PASS.json"), Json(new { checks, recurrenceProgress = true, lunarPolicies = true, scrollInput = true, multiSelectOutsideClose = true, taskIconsDoNotChangeHotbar = true }));
            File.WriteAllText(Path.Combine(Store.Root, "docs", "latest-tasks15-extra.txt"), folder);
        }
        finally
        {
            Store.Data = old;
        }
    }

    static void Series()
    {
        DateTime monday = new DateTime(2026, 10, 5);
        var t = new TaskItem
        {
            id = "existing",
            text = "进行中的任务",
            mode = "pomodoro",
            stage = "focus",
            plannedDate = "2026-10-05",
            sessions = 1,
            remaining = 123,
            endUtc = TaskClock.Now + 123,
            running = true,
            focusSeconds = 1500
        };
        var state = new DesktopState();
        state.tasks.Add(t);
        var draft = Recurrence15.Copy(t);
        draft.repeat = new RepeatRule15
        {
            frequency = "weekly",
            startDate = "2026-10-05",
            weekdays = new[]
            {
                3
            }
        };
        Recurrence15.Save(state, t, draft, false, false);
        Check(state.tasks.Count == 1 && t.running && t.remaining == 123 && t.sessions == 1 && t.focusSeconds == 1500, "converting existing progress to a different weekday does not delete it");
        Check(t.recurrenceException && state.series.Count == 1, "unmatched original date remains an explicit exception");
        Check(Recurrence15.Expand(state, monday, monday.AddDays(7)).Count == 2, "exception plus one matching Wednesday, no duplicate Monday");
        string first = Json(state);
        Recurrence15.Expand(state, monday, monday.AddYears(1));
        Check(Json(state) == first, "calendar expansion does not materialize or mutate tasks");
        var next = Recurrence15.Expand(state, monday.AddDays(2), monday.AddDays(2)).Single();
        var latest = Recurrence15.Ensure(state, next);
        latest.running = true;
        latest.remaining = 77;
        latest.endUtc = TaskClock.Now + 77;
        latest.sessions = 2;
        latest.focusSeconds = 3000;
        latest.alertPending = true;
        var edit = Recurrence15.Copy(latest);
        edit.text = "整个系列只改名称";
        Recurrence15.Save(state, latest, edit, false, true);
        Check(latest.running && latest.remaining == 77 && latest.sessions == 2 && latest.focusSeconds == 3000 && latest.alertPending, "series rename preserves an active occurrence and unread marker");
        Check(t.text == "进行中的任务", "independent occurrence is not overwritten by a series rename");
        Recurrence15.Delete(state, latest, false);
        Check(Recurrence15.Ensure(state, next) == null, "stale editor cannot resurrect a deleted occurrence");
        Recurrence15.Delete(state, t, true);
        Check(state.series.Count == 0 && state.tasks.Count == 0 && Recurrence15.Ensure(state, next) == null, "whole deletion prevents stale future instances from returning");
        var a = new TaskSeries15
        {
            id = "a",
            rule = new RepeatRule15
            {
                frequency = "daily",
                startDate = "2026-10-05"
            },
            template = new TaskItem
            {
                mode = "pomodoro",
                minutes = 2,
                remaining = 1,
                running = true,
                sessions = 7,
                done = true,
                icon = "stardew:weapon-65"
            }
        };
        var one = Recurrence15.Instance(a, monday);
        var two = Recurrence15.Instance(a, monday.AddDays(1));
        Check(one.id != two.id && one.remaining == 120 && !one.running && !one.done && one.sessions == 0, "new daily occurrence has independent fresh timer state");
        one.done = true;
        Check(!two.done && two.icon == a.template.icon, "completion only affects one date; series icon inherited");
    }

    static void Dates()
    {
        var leap = Lunar15.ToDate(2023, 2, 15, true);
        using (var f = new TaskEditor(null, leap))
        {
            f.Show();
            Application.DoEvents();
            Find<WoodText>(f, "TaskText").Text = "闰月起点但只按普通月";
            Find<WoodChoice>(f, "RepeatFrequency").SelectedIndex = 4;
            Find<WoodDate>(f, "PlannedDate").SetLunar(2023, 2, 15, true);
            Find<WoodChoice>(f, "LunarLeapPolicy").SelectedIndex = 0;
            f.Controls.OfType<PixelButton>().Single(b => b.Text == "保存").PerformClick();
            Check(f.Value != null && f.Value.repeat.leapMonth == "regular", "visible ordinary-month policy is not silently rewritten");
            Check(!Recurrence15.Matches(f.Value.repeat, leap) && Recurrence15.Matches(f.Value.repeat, Lunar15.ToDate(2024, 2, 15, false)), "ordinary policy skips starting leap month and matches following year");
        }

        foreach (int step in new[]
        {
            1,
            2,
            3,
            6
        }

        )
        {
            var r = new RepeatRule15
            {
                frequency = "monthly",
                interval = step,
                calendar = "lunar",
                startDate = TaskDates14.Key(Lunar15.ToDate(2023, 1, 15, false)),
                leapMonth = "both"
            };
            var dates = Recurrence15.Dates(r, new DateTime(2023, 1, 1), new DateTime(2025, 1, 1)).ToArray();
            Check(dates.Length > 0 && dates.All(d => Lunar15.Day(d) == 15), "lunar interval retains day for step " + step);
            for (int i = 1; i < dates.Length; i++)
                Check(Lunar15.MonthSerial(dates[i], true) - Lunar15.MonthSerial(dates[i - 1], true) == step, "lunar month interval includes leap slot " + step);
        }
    }

    static void Controls()
    {
        using (var editor = new TaskEditor(null, DateTime.Today))
        {
            editor.Show();
            Application.DoEvents();
            Find<WoodChoice>(editor, "TimingMode").SelectedIndex = 2;
            var scroll = Find<WoodScroll15>(editor, "EditorScroll");
            scroll.ScrollTo(0);
            var target = Find<WoodText>(editor, "TaskText").Input;
            var m = Message.Create(target.Handle, 0x20A, new IntPtr(0xFF880000L), IntPtr.Zero);
            Check(scroll.PreFilterMessage(ref m) && scroll.Offset > 0, "wheel message in editor moves the themed content");
            scroll.ScrollTo(scroll.Maximum);
            Check(scroll.Body.Bottom == scroll.Height, "last content pixel is reachable without horizontal scrolling");
            var formButton = editor.Controls.OfType<PixelButton>().Single(b => b.Text == "保存");
            Check(formButton.Visible && formButton.Top > scroll.Bottom, "footer is fixed outside scrollable region");
            editor.Close();
        }

        var filters = new JournalFilter15();
        using (var form = new ParchmentForm
        {
            ClientSize = new Size(700, 620)
        }

        )
        {
            var box = new TextBox
            {
                Bounds = new Rectangle(48, 80, 210, 40)
            };
            form.Controls.Add(box);
            var button = new TaskFilterButton15(filters)
            {
                Location = new Point(470, 80)
            };
            form.Controls.Add(button);
            form.Show();
            form.Activate();
            Application.DoEvents();
            button.Open();
            Application.DoEvents();
            var popup = button.Popup;
            var host = (ToolStripControlHost)popup.Items[0];
            var check = Find<WoodToggle14>(host.Control, "Filter_completed");
            PostMessage(check.Handle, 0x201, new IntPtr(1), new IntPtr(0x00100010));
            PostMessage(check.Handle, 0x202, IntPtr.Zero, new IntPtr(0x00100010));
            Application.DoEvents();
            Check(popup.Visible && filters.completed, "native mouse messages toggle checkbox without closing multi-select");
            using (var image = new Bitmap(popup.Width, popup.Height))
            {
                popup.DrawToBitmap(image, new Rectangle(0, 0, image.Width, image.Height));
                image.Save(Path.Combine(folder, "filter-menu.png"));
            }

            PostMessage(box.Handle, 0x201, new IntPtr(1), new IntPtr(0x000A000A));
            PostMessage(box.Handle, 0x202, IntPtr.Zero, new IntPtr(0x000A000A));
            Application.DoEvents();
            Check(!popup.Visible && !popup.IsDisposed && filters.completed, "native outside click closes filter and keeps chosen values");
            for (int n = 0; n < 12; n++)
            {
                button.Open();
                Application.DoEvents();
                Check(popup.Visible, "filter reopens " + n);
                popup.Close(ToolStripDropDownCloseReason.Keyboard);
                Application.DoEvents();
            }

            form.Close();
            form.Dispose();
            Check(popup.IsDisposed, "filter popup is disposed with its owner");
        }
    }

    static void Icons()
    {
        var before = Store.Load();
        string slots = Json(before.slots) + Json(before.extraSlots);
        string choice = null;
        using (var picker = new IconPicker11(value => choice = value, null))
        {
            picker.Show();
            Application.DoEvents();
            Find<WoodText>(picker, "IconSearch").Text = "彩虹猫剑";
            var grid = Find<IconGrid11>(picker, "IconGrid");
            grid.Selected = 0;
            picker.Controls.OfType<PixelButton>().Single(b => b.Text == "应用").PerformClick();
        }

        var after = Store.Load();
        Check(choice == "stardew:weapon-65" && slots == Json(after.slots) + Json(after.extraSlots), "task icon selection does not mutate any of the 36 hotbar entries");
        using (var picker = new IconPicker11(value => choice = value, choice))
        {
            picker.Show();
            Application.DoEvents();
            picker.Controls.OfType<PixelButton>().Single(b => b.Text == "不设图标").PerformClick();
        }

        Check(choice == null, "task icon can be cleared without removing task");
    }
}
