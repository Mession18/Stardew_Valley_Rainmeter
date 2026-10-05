// All mutations are isolated fixtures. No real task, application file, or keyboard hook is touched.
using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Reflection;
using System.Globalization;
using System.Web.Script.Serialization;

static class TestsTasks15
{
    static string folder;
    static int checks;
    static readonly BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    static void Check(bool ok, string name)
    {
        if (!ok)
            throw new Exception("Tasks15: " + name);
        checks++;
        File.AppendAllText(Path.Combine(folder, "checks.txt"), "PASS: " + name + "\n");
    }

    static T Find<T>(Control p, string name)
        where T : Control
    {
        return (T)p.Controls.Find(name, true).Single();
    }

    static void Call(object o, string name, params object[] args)
    {
        o.GetType().GetMethod(name, Hidden).Invoke(o, args);
    }

    static void Mouse(Control c, string method, int x, int y)
    {
        Call(c, method, new MouseEventArgs(MouseButtons.Left, 1, x, y, 0));
    }

    static void Click(Control c, int x = 14, int y = 16)
    {
        Mouse(c, "OnMouseDown", x, y);
        Mouse(c, "OnMouseUp", x, y);
        Application.DoEvents();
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

    static string J(object o)
    {
        return new JavaScriptSerializer
        {
            MaxJsonLength = 16777216
        }.Serialize(o);
    }

    static RepeatRule15 Rule(string freq, string start, int interval = 1, string basis = "solar")
    {
        return new RepeatRule15
        {
            frequency = freq,
            startDate = start,
            interval = interval,
            calendar = basis
        };
    }

    static TaskItem Draft(string name, DateTime day, string mode = "none")
    {
        return new TaskItem
        {
            id = Guid.NewGuid().ToString("N"),
            text = name,
            plannedDate = TaskDates14.Key(day),
            mode = mode,
            minutes = 1,
            breakMinutes = 1,
            targetRounds = 2,
            autoSwitch = true,
            icon = "stardew:weapon-65"
        };
    }

    static void Fresh()
    {
        Store.Update(v =>
        {
            v.tasks.Clear();
            v.series.Clear();
            v.pomodoro = new PomodoroRhythm();
        });
    }

    public static void Run()
    {
        string old = Store.Data;
        folder = Path.Combine(Store.Root, "tests", "results", "tasks15-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
        Directory.CreateDirectory(folder);
        Directory.CreateDirectory(Path.Combine(folder, "icons"));
        Store.Data = folder;
        checks = 0;
        var errors = new List<Exception>();
        System.Threading.ThreadExceptionEventHandler handler = (s, e) => errors.Add(e.Exception);
        Application.ThreadException += handler;
        try
        {
            Rules();
            Lunar();
            Series();
            Completion();
            Filters();
            Editor();
            Calendar();
            Icons();
            Check(errors.Count == 0, "no UI-thread errors: " + String.Join(";", errors.Select(e => e.Message)));
            File.WriteAllText(Path.Combine(folder, "PASS.json"), J(new { checks, solarRecurrence = true, lunarRecurrence = true, deleteOneOrSeries = true, themeScrollbar = true, multiSelect = true, completedHidden = true, autoComplete = true, sharedTaskIcons = true, realDataTouched = false }));
            File.WriteAllText(Path.Combine(Store.Root, "docs", "latest-tasks15-tests.txt"), folder);
        }
        finally
        {
            Application.ThreadException -= handler;
            Store.Data = old;
        }
    }

    static void Rules()
    {
        var r = Rule("daily", "2026-10-01", 3);
        Check(Recurrence15.Matches(r, new DateTime(2026, 10, 4)) && !Recurrence15.Matches(r, new DateTime(2026, 10, 3)), "custom three-day interval");
        r.untilDate = "2026-10-07";
        Check(Recurrence15.Dates(r, new DateTime(2026, 10, 1), new DateTime(2026, 11, 1)).Count() == 3, "inclusive end date and no extra occurrences");
        r = Rule("weekly", "2026-10-05", 2);
        r.weekdays = new[]
        {
            1,
            3,
            5
        };
        var ds = Recurrence15.Dates(r, new DateTime(2026, 10, 5), new DateTime(2026, 10, 25)).ToArray();
        Check(ds.Select(x => x.Day).SequenceEqual(new[] { 5, 7, 9, 19, 21, 23 }), "every other week on Monday Wednesday Friday");
        r = Rule("monthly", "2024-01-31");
        Check(!Recurrence15.Matches(r, new DateTime(2024, 2, 29)) && Recurrence15.Matches(r, new DateTime(2024, 3, 31)), "missing month day skipped without date drift");
        r.missingDay = "last";
        Check(Recurrence15.Matches(r, new DateTime(2024, 2, 29)) && Recurrence15.Matches(r, new DateTime(2024, 3, 31)) && !Recurrence15.Matches(r, new DateTime(2024, 3, 29)), "last-day clamp always uses original day");
        r = Rule("yearly", "2024-02-29");
        Check(!Recurrence15.Matches(r, new DateTime(2025, 2, 28)) && Recurrence15.Matches(r, new DateTime(2028, 2, 29)), "annual leap-day rule");
        r.missingDay = "last";
        Check(Recurrence15.Matches(r, new DateTime(2025, 2, 28)), "annual fallback to last day");
        bool bad = false;
        try
        {
            Recurrence15.Validate(Rule("monthly", "2026-10-01", 0));
        }
        catch (ArgumentException)
        {
            bad = true;
        }

        Check(bad, "zero repeat interval rejected");
    }

    static void Lunar()
    {
        Check(Lunar15.ToDate(2024, 1, 1, false) == new DateTime(2024, 2, 10), "lunar New Year 2024 conversion");
        Check(Lunar15.ToDate(2025, 1, 1, false) == new DateTime(2025, 1, 29), "lunar New Year 2025 conversion");
        int count = 0;
        for (DateTime d = Lunar15.Calendar.MinSupportedDateTime.Date; d <= Lunar15.Calendar.MaxSupportedDateTime.Date; d = d.AddDays(1))
        {
            if (Lunar15.ToDate(Lunar15.Year(d), Lunar15.Month(d), Lunar15.Day(d), Lunar15.IsLeap(d)) != d)
                throw new Exception("Lunar roundtrip failed " + d);
            count++;
        }

        Check(count > 73000, "every supported solar day roundtrips including leap months");
        var start = Lunar15.ToDate(2023, 1, 15, false);
        var r = Rule("monthly", TaskDates14.Key(start), 1, "lunar");
        var regular = Lunar15.ToDate(2023, 2, 15, false);
        var leap = Lunar15.ToDate(2023, 2, 15, true);
        Check(Recurrence15.Matches(r, regular) && !Recurrence15.Matches(r, leap), "lunar monthly ordinary months only");
        r.leapMonth = "both";
        Check(Recurrence15.Matches(r, regular) && Recurrence15.Matches(r, leap), "lunar monthly includes both ordinary and leap month");
        r = Rule("yearly", TaskDates14.Key(regular), 1, "lunar");
        r.leapMonth = "both";
        Check(Recurrence15.Matches(r, regular) && Recurrence15.Matches(r, leap), "annual lunar rule matches same month and both variants");
        r.leapMonth = "leap";
        Check(!Recurrence15.Matches(r, regular) && Recurrence15.Matches(r, leap), "leap-month-only recurrence");
        var largeMonth = Enumerable.Range(1, 10).Select(m => Lunar15.ToDate(2024, m, 1, false)).First(d => Lunar15.Days(d) == 30);
        var thirty = largeMonth.AddDays(29);
        r = Rule("monthly", TaskDates14.Key(thirty), 1, "lunar");
        r.missingDay = "last";
        var small = Enumerable.Range(Lunar15.Month(largeMonth) + 1, 12 - Lunar15.Month(largeMonth)).Select(m => Lunar15.ToDate(2024, m, 1, false)).First(d => Lunar15.Days(d) == 29).AddDays(28);
        Check(Recurrence15.Matches(r, small), "lunar day 30 falls back to 29 in a small month");
        bool rejected = false;
        try
        {
            Lunar15.ToDate(2024, 2, 1, true);
        }
        catch (ArgumentException)
        {
            rejected = true;
        }

        Check(rejected, "nonexistent leap month rejected");
    }

    static void Series()
    {
        Fresh();
        DateTime day = DateTime.Today.AddDays(2);
        var draft = Draft("循环图标任务", day);
        draft.repeat = Rule("daily", TaskDates14.Key(day));
        Store.Update(v => Recurrence15.Save(v, null, draft, true, false));
        var state = Store.Load();
        var series = state.series.Single();
        string stateText = J(state);
        var all = Recurrence15.Expand(state, day, day.AddDays(6));
        Check(all.Count == 7 && all.All(t => t.seriesId == series.id && t.icon == draft.icon), "seven projected instances inherit task icon and series ID");
        Check(J(Store.Load()) == stateText, "projection never writes or pre-generates future rows");
        var one = all[2];
        TaskActions15.Toggle(one);
        Check(Recurrence15.Expand(Store.Load(), day, day.AddDays(6)).Count(t => t.done) == 1, "completion affects exactly one occurrence");
        Store.Update(v => Recurrence15.Delete(v, one, false));
        Check(Recurrence15.Expand(Store.Load(), day, day.AddDays(6)).Count == 6, "delete one adds persistent exception");
        Check(!Recurrence15.Expand(Store.Load(), day, day.AddDays(6)).Any(t => t.occurrenceDate == one.occurrenceDate), "deleted occurrence does not return after reload");
        var editItem = Recurrence15.Expand(Store.Load(), day, day.AddDays(6))[1];
        var edit = Recurrence15.Copy(editItem);
        edit.text = "仅这一次改名";
        edit.icon = "stardew:object-74";
        edit.plannedDate = TaskDates14.Key(day.AddDays(10));
        Store.Update(v => Recurrence15.Save(v, editItem, edit, false, false));
        var moved = Store.Load().tasks.Single(t => t.id == editItem.id);
        Check(moved.recurrenceException && moved.icon == edit.icon && Recurrence15.Expand(Store.Load(), day.AddDays(1), day.AddDays(1)).Count == 0, "one occurrence can move without regenerating its original date");
        var other = Recurrence15.Expand(Store.Load(), day.AddDays(3), day.AddDays(3)).Single();
        TaskActions15.Toggle(other);
        var whole = Recurrence15.Copy(Store.Load().series.Single().template);
        whole.text = "整个系列改名";
        whole.icon = "stardew:object-72";
        Store.Update(v => Recurrence15.Save(v, other, whole, false, true));
        state = Store.Load();
        Check(state.tasks.Single(t => t.id == other.id).done && state.tasks.Single(t => t.id == moved.id).text == "仅这一次改名", "whole-series edits preserve completion and individual exceptions");
        Check(Recurrence15.Expand(state, day.AddDays(5), day.AddDays(5)).Single().text == "整个系列改名", "future instances use updated series template");
        Store.Update(v => Recurrence15.Delete(v, other, true));
        Check(Store.Load().series.Count == 0 && Store.Load().tasks.Count == 0 && Recurrence15.Expand(Store.Load(), day, day.AddYears(2)).Count == 0, "whole-series deletion removes all associated history and future generation");
        var repeated = Draft("自动日期但不启动", DateTime.Today, "countdown");
        repeated.repeat = Rule("daily", TaskDates14.Key(DateTime.Today));
        Store.Update(v => Recurrence15.Save(v, null, repeated, true, false));
        Recurrence15.EnsureToday();
        Recurrence15.EnsureToday();
        Check(Store.Load().tasks.Count == 1 && !Store.Load().tasks[0].running, "today materialization is idempotent and does not start countdown");
        string preserved = J(Store.Load().series);
        string fixture = Path.Combine(folder, "entry.txt");
        File.WriteAllText(fixture, "never launched");
        Store.Put(0, fixture);
        Hotbar11.Step(1);
        Hotbar11.Step(-1);
        Check(J(Store.Load().series) == preserved, "hotbar and generic writes retain repeat rules and exclusions");
    }

    static void Completion()
    {
        var t = new TaskItem
        {
            id = "count",
            mode = "countdown",
            minutes = 1
        };
        var v = new DesktopState();
        v.tasks.Add(t);
        TaskClock.StartFor(v, t, 100);
        TaskClock.Advance(v, 160, true);
        Check(t.done && t.completedUtc == 160 && !t.running && t.alertPending && AlertState.Count(v) == 1, "default countdown auto-completes but retains reminder notification");
        Check(TaskClock.Advance(v, 1000, true).Count == 0, "completed countdown never alerts twice");
        t = new TaskItem
        {
            id = "pomo",
            mode = "pomodoro",
            minutes = 1,
            breakMinutes = 1,
            longBreakMinutes = 1,
            targetRounds = 2,
            autoSwitch = true
        };
        v = new DesktopState();
        v.tasks.Add(t);
        TaskClock.StartFor(v, t, 100);
        TaskClock.Advance(v, t.endUtc, true);
        Check(t.sessions == 1 && !t.done && t.running && t.stage == "break", "one focus phase does not complete a multi-round task");
        TaskClock.Advance(v, t.endUtc, true);
        TaskClock.Advance(v, t.endUtc, true);
        Check(t.done && !t.running && t.sessions == 2 && t.focusSeconds == 120, "last planned focus automatically completes entire task");
        TaskClock.AddRound(t);
        Check(!t.done && t.targetRounds == 3 && t.sessions == 2, "appending a completed plan reopens it without deleting effort");
        t = new TaskItem
        {
            id = "infinite",
            mode = "pomodoro",
            minutes = 1,
            targetRounds = 0
        };
        v = new DesktopState();
        v.tasks.Add(t);
        TaskClock.StartFor(v, t, 100);
        TaskClock.Advance(v, t.endUtc, false);
        Check(!t.done, "unlimited plan does not finish after a single round");
        TaskClock.EndPlan(t, 200);
        Check(t.done, "ending unlimited plan completes it");
        t = new TaskItem
        {
            mode = "deadline",
            endUtc = 500
        };
        v = new DesktopState();
        v.tasks.Add(t);
        TaskClock.Advance(v, 500, true);
        Check(t.done, "deadline auto-completes at scheduled time");
        t = new TaskItem
        {
            mode = "countdown",
            minutes = 1,
            autoComplete = false
        };
        v = new DesktopState();
        v.tasks.Add(t);
        TaskClock.StartFor(v, t, 100);
        TaskClock.Advance(v, 160, true);
        Check(!t.done && t.alertPending, "automatic completion can be explicitly disabled");
    }

    static void Filters()
    {
        Fresh();
        var f = new JournalFilter15();
        Check(!f.Matches(new TaskItem { done = true }) && f.Matches(new TaskItem()), "completed hidden by default without deleting records");
        f.single = false;
        Check(!f.Matches(new TaskItem()) && f.Matches(new TaskItem { repeat = Rule("daily", "2026-10-01") }), "source filters independently select recurring tasks");
        f.daily = false;
        Check(!f.Matches(new TaskItem { repeat = Rule("daily", "2026-10-01") }) && f.Matches(new TaskItem { repeat = Rule("monthly", "2026-10-01") }), "daily and other recurring filters are independent");
        Check(f.Matches(new TaskItem { repeat = Rule("daily", "2026-10-01", 3) }), "multi-day interval belongs to other recurring filter");
        f = new JournalFilter15();
        using (var owner = new ParchmentForm
        {
            ClientSize = new Size(700, 610)
        }

        )
        {
            var button = new TaskFilterButton15(f)
            {
                Location = new Point(420, 80)
            };
            owner.Controls.Add(button);
            owner.Show();
            owner.Activate();
            Application.DoEvents();
            button.Open();
            Application.DoEvents();
            var popup = button.Popup;
            Check(popup.Visible && popup.AutoClose, "filter is a small auto-closing dropdown, not a modal form");
            var host = (ToolStripControlHost)popup.Items[0];
            Click(Find<WoodToggle14>(host.Control, "Filter_completed"));
            Check(popup.Visible && f.completed, "checking a filter keeps multi-select dropdown open");
            Click(Find<WoodToggle14>(host.Control, "Filter_single"));
            Check(popup.Visible && !f.single && f.completed, "several filters can change before dismissing");
            popup.Close(ToolStripDropDownCloseReason.AppClicked);
            Application.DoEvents();
            Check(!popup.Visible && !popup.IsDisposed, "outside-close hides, does not dispose filter dropdown");
            button.Open();
            Application.DoEvents();
            Check(Object.ReferenceEquals(popup, button.Popup) && popup.Visible, "filter dropdown safely reopens");
            popup.Close();
            Check(JournalFilter15.Load().completed && !JournalFilter15.Load().single, "filter preferences survive reload");
            owner.Close();
        }

        new JournalFilter15().Save();
        Store.Update(v =>
        {
            v.tasks.Add(new TaskItem { id = "one", text = "已完成应隐藏", done = true });
            v.tasks.Add(new TaskItem { id = "two", text = "未完成可见" });
        });
        using (var journal = new Journal())
        {
            journal.Show();
            Application.DoEvents();
            Check(!journal.Controls.OfType<PixelButton>().Any(b => b.Text == "确认提醒"), "redundant acknowledge button removed");
            var visible = (List<TaskItem>)typeof(Journal).GetField("items", Hidden).GetValue(journal);
            Check(visible.Count == 1 && visible[0].id == "two", "journal actually hides completed row");
            var filter = (JournalFilter15)typeof(Journal).GetField("filters", Hidden).GetValue(journal);
            filter.completed = true;
            Call(journal, "RefreshState");
            visible = (List<TaskItem>)typeof(Journal).GetField("items", Hidden).GetValue(journal);
            Check(visible.Count == 2, "show-completed restores retained row");
            Capture(journal, "journal-with-completed");
            journal.Close();
        }
    }

    static void ContentLayout(Control parent)
    {
        var children = parent.Controls.Cast<Control>().Where(c => c.Visible).ToArray();
        foreach (var c in children)
        {
            Check(c.Left >= 0 && c.Top >= 0 && c.Right <= parent.ClientSize.Width && c.Bottom <= parent.ClientSize.Height, "content bounds: " + parent.Name + "/" + c.Name);
            ContentLayout(c);
        }

        for (int i = 0; i < children.Length; i++)
            for (int j = i + 1; j < children.Length; j++)
                Check(!children[i].Bounds.IntersectsWith(children[j].Bounds), "no overlapping siblings: " + children[i].Name + "/" + children[j].Name);
    }

    static void Editor()
    {
        using (var editor = new TaskEditor(null, DateTime.Today.AddDays(1)))
        {
            editor.Show();
            Application.DoEvents();
            Find<WoodText>(editor, "TaskText").Text = "每隔两周整理资料";
            var timing = Find<WoodChoice>(editor, "TimingMode");
            var scroll = Find<WoodScroll15>(editor, "EditorScroll");
            for (int n = 0; n < 4; n++)
            {
                timing.SelectedIndex = n;
                Application.DoEvents();
                scroll.ScrollTo(0);
                ContentLayout(scroll.Body);
                Check(!scroll.AutoScroll && !scroll.HorizontalScroll.Visible && !scroll.VerticalScroll.Visible, "no native scrollbars in mode " + n);
            }

            timing.SelectedIndex = 2;
            Application.DoEvents();
            scroll.ScrollTo(0);
            Capture(editor, "editor-pomodoro-top");
            var frequency = Find<WoodChoice>(editor, "RepeatFrequency");
            frequency.SelectedIndex = 2;
            Find<WoodNumber>(editor, "RepeatInterval").Value = 2;
            foreach (int weekday in Enumerable.Range(0, 7))
                Find<WoodToggle14>(editor, "RepeatWeekday" + weekday).Checked = new[]
                {
                    1,
                    3,
                    5
                }.Contains(weekday);
            scroll.ScrollControlIntoView(Find<RepeatEditor15>(editor, "RepeatEditor"));
            Application.DoEvents();
            Check(scroll.Maximum > 0 && scroll.Offset > 0, "theme scroll reaches recurrence settings");
            Capture(editor, "editor-weekly-scrolled");
            var footer = editor.Controls.OfType<PixelButton>().Single(b => b.Text == "保存");
            Check(footer.Bottom <= editor.ClientSize.Height && footer.Top > scroll.Bottom, "save stays visible below the scrolling viewport");
            footer.PerformClick();
            Check(editor.Value != null && editor.Value.repeat.frequency == "weekly" && editor.Value.repeat.interval == 2 && editor.Value.repeat.weekdays.SequenceEqual(new[] { 1, 3, 5 }), "real editor saves every-two-weeks and weekday selections");
            Check(editor.Value.autoComplete && !editor.Value.running, "new timed tasks default to automatic completion but do not start themselves");
        }

        using (var editor = new TaskEditor(null, DateTime.Today))
        {
            editor.Show();
            Application.DoEvents();
            Find<WoodText>(editor, "TaskText").Text = "农历生日";
            Find<WoodChoice>(editor, "RepeatFrequency").SelectedIndex = 4;
            Find<WoodDate>(editor, "PlannedDate").SetLunar(2027, 1, 1, false);
            var scroll = Find<WoodScroll15>(editor, "EditorScroll");
            scroll.ScrollTo(0);
            ContentLayout(scroll.Body);
            scroll.ScrollTo(scroll.Maximum);
            Capture(editor, "editor-lunar-scrolled");
            editor.Controls.OfType<PixelButton>().Single(b => b.Text == "保存").PerformClick();
            Check(editor.Value != null && editor.Value.repeat.calendar == "lunar" && editor.Value.repeat.frequency == "yearly" && editor.Value.plannedDate == TaskDates14.Key(Lunar15.ToDate(2027, 1, 1, false)), "lunar yearly schedule saves converted date through real editor");
        }

        using (var editor = new TaskEditor(null, DateTime.Today))
        {
            editor.Show();
            Find<WoodText>(editor, "TaskText").Text = "无循环农历安排";
            Find<WoodDate>(editor, "PlannedDate").SetLunar(2027, 8, 15, false);
            editor.Controls.OfType<PixelButton>().Single(b => b.Text == "保存").PerformClick();
            Check(editor.Value != null && editor.Value.repeat.frequency == "none" && editor.Value.plannedDate == TaskDates14.Key(Lunar15.ToDate(2027, 8, 15, false)), "one-off lunar schedule is supported");
        }
    }

    static void ScopeAction(bool whole, Action action)
    {
        using (var timer = new System.Windows.Forms.Timer
        {
            Interval = 50
        }

        )
        {
            int attempts = 0;
            timer.Tick += (s, e) =>
            {
                var form = Application.OpenForms.OfType<SeriesScope15>().FirstOrDefault();
                if (form == null)
                {
                    if (++attempts > 40)
                    {
                        timer.Stop();
                        throw new Exception("scope dialog did not appear");
                    }

                    return;
                }

                timer.Stop();
                form.Controls.OfType<PixelButton>().Single(b => b.Text == (whole ? "整个系列" : "仅这一次")).PerformClick();
            };
            timer.Start();
            action();
            timer.Stop();
        }
    }

    static void Calendar()
    {
        Fresh();
        new JournalFilter15().Save();
        DateTime day = DateTime.Today;
        var draft = Draft("每天的循环任务", day);
        draft.repeat = Rule("daily", TaskDates14.Key(day));
        Store.Update(v => Recurrence15.Save(v, null, draft, true, false));
        using (var calendar = new TaskCalendar14())
        {
            calendar.Show();
            Application.DoEvents();
            var grid = Find<MonthGrid14>(calendar, "MonthGrid");
            grid.SetMonth(day.AddDays(3));
            Call(calendar, "RefreshTasks", true);
            Check(Find<Panel>(calendar, "DayTasks").Controls.OfType<CalendarTaskRow14>().Count() == 1, "calendar displays lazy future occurrence");
            Capture(calendar, "calendar-recurring-icons");
            var occurrence = TaskDates14.OnDay(Store.Load(), day.AddDays(3)).Single();
            ScopeAction(false, () => TaskActions15.Delete(calendar, occurrence));
            Call(calendar, "RefreshTasks", true);
            Check(TaskDates14.OnDay(Store.Load(), day.AddDays(3)).Count == 0 && TaskDates14.OnDay(Store.Load(), day.AddDays(4)).Count == 1, "real delete-single dialog preserves next day");
            occurrence = TaskDates14.OnDay(Store.Load(), day.AddDays(4)).Single();
            ScopeAction(true, () => TaskActions15.Delete(calendar, occurrence));
            Check(Store.Load().series.Count == 0, "real delete-series dialog removes generator");
            calendar.Close();
        }
    }

    static void Icons()
    {
        Fresh();
        string picked = "initial";
        using (var picker = new IconPicker11(value => picked = value, null))
        {
            picker.Show();
            Application.DoEvents();
            Find<WoodText>(picker, "IconSearch").Text = "彩虹猫剑";
            var grid = Find<IconGrid11>(picker, "IconGrid");
            Check(grid.Items.Count == 1, "task picker reuses full searchable icon catalog");
            grid.Selected = 0;
            picker.Controls.OfType<PixelButton>().Single(b => b.Text == "应用").PerformClick();
            Check(picked == "stardew:weapon-65", "task icon callback returns stable library ID");
        }

        Check(Store.Load().tasks.Count == 0, "icon selection does not create a task");
        using (var editor = new TaskEditor(null, DateTime.Today))
        {
            editor.Show();
            Find<WoodText>(editor, "TaskText").Text = "带图标的任务";
            Find<TaskIconButton15>(editor, "TaskIcon").Icon = picked;
            editor.Controls.OfType<PixelButton>().Single(b => b.Text == "保存").PerformClick();
            Check(editor.Value.icon == picked, "task editor retains selected icon");
            Store.Update(v => Recurrence15.Save(v, null, editor.Value, true, false));
        }

        Check(Store.Load().tasks.Single().icon == picked, "task icon survives state reload");
    }
}
