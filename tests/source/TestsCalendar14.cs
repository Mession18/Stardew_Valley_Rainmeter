// Uses only this process's fixture windows and an isolated data directory; no global input.
using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Web.Script.Serialization;

static class TestsCalendar14
{
    static string folder;
    static int checks;
    static readonly BindingFlags Hidden = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    [DllImport("user32.dll")]
    static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]
    static extern IntPtr GetFocus();
    [DllImport("user32.dll")]
    static extern IntPtr GetWindowLongPtrW(IntPtr hwnd, int index);
    [DllImport("user32.dll")]
    static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
    static void Check(bool ok, string text)
    {
        if (!ok)
            throw new Exception("Calendar14: " + text);
        checks++;
        File.AppendAllText(Path.Combine(folder, "checks.txt"), "PASS: " + text + "\n");
    }

    static T Find<T>(Control c, string name)
        where T : Control
    {
        return (T)c.Controls.Find(name, true).Single();
    }

    static void Call(object o, string name, params object[] args)
    {
        o.GetType().GetMethod(name, Hidden).Invoke(o, args);
    }

    static void Mouse(Control c, string method, int x, int y)
    {
        Call(c, method, new MouseEventArgs(MouseButtons.Left, 1, x, y, 0));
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
        folder = Path.Combine(Store.Root, "tests", "results", "calendar14-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
        Directory.CreateDirectory(folder);
        Directory.CreateDirectory(Path.Combine(folder, "icons"));
        Store.Data = folder;
        checks = 0;
        var errors = new List<Exception>();
        System.Threading.ThreadExceptionEventHandler handler = (s, e) => errors.Add(e.Exception);
        Application.ThreadException += handler;
        try
        {
            Dates();
            Editor();
            Popup();
            Closing();
            Calendar();
            Notifications();
            Check(errors.Count == 0, "no UI-thread exception: " + String.Join(";", errors.Select(x => x.Message)));
            File.WriteAllText(Path.Combine(folder, "PASS.json"), new JavaScriptSerializer().Serialize(new { checks, dates = true, calendarCrud = true, outsideClose = true, noOrphanMouseUp = true, notificationFocus = true, realDataTouched = false }));
            File.WriteAllText(Path.Combine(Store.Root, "docs", "latest-calendar14-tests.txt"), folder);
        }
        finally
        {
            Application.ThreadException -= handler;
            Store.Data = old;
        }
    }

    static void Dates()
    {
        Check(TaskDates14.ForTask(new TaskItem { text = "old", created = "2026-10-03T09:00:00" }) == null, "old unplanned tasks are not silently assigned to creation day");
        Check(TaskDates14.ForTask(new TaskItem { plannedDate = "2024-02-29" }) == new DateTime(2024, 2, 29), "leap day is accepted");
        Check(TaskDates14.ForTask(new TaskItem { plannedDate = "2025-02-29" }) == null, "invalid scheduled date is not invented");
        DateTime target = DateTime.Today.AddDays(3).AddHours(14);
        double utc = (target.ToUniversalTime() - new DateTime(1970, 1, 1)).TotalSeconds;
        Check(TaskDates14.ForTask(new TaskItem { mode = "deadline", endUtc = utc, plannedDate = "2001-01-01" }) == target.Date, "deadline day uses local deadline, not stale planned date");
        using (var grid = new MonthGrid14())
        {
            foreach (int year in new[]
            {
                2024,
                2025,
                2026
            }

            )
                for (int month = 1; month <= 12; month++)
                {
                    grid.SetMonth(new DateTime(year, month, 1));
                    Check(grid.CellDate(grid.LeadingDays) == new DateTime(year, month, 1), "month starts at correct weekday " + year + "-" + month);
                    Check(grid.CellDate(grid.LeadingDays + DateTime.DaysInMonth(year, month) - 1).Month == month, "last day exists within month");
                }

            grid.SetMonth(new DateTime(2024, 1, 31));
            grid.ShiftMonth(1);
            Check(grid.SelectedDate == new DateTime(2024, 2, 29), "January31 moves to February29");
            grid.SetMonth(new DateTime(2026, 12, 31));
            grid.ShiftMonth(1);
            Check(grid.Month == new DateTime(2027, 1, 1), "year transition");
        }
    }

    static void Editor()
    {
        var task = new TaskItem
        {
            id = "paused",
            text = "现有番茄",
            mode = "pomodoro",
            stage = "break",
            sessions = 1,
            remaining = 58.86,
            minutes = 1,
            breakMinutes = 1
        };
        using (var f = new TaskEditor(task))
        {
            f.Show();
            Application.DoEvents();
            Find<WoodToggle14>(f, "ArrangeDate").Checked = true;
            Find<WoodDate>(f, "PlannedDate").Value = new DateTime(2026, 10, 9);
            f.Controls.OfType<PixelButton>().Single(b => b.Text == "保存").PerformClick();
            Check(f.Value.plannedDate == "2026-10-09" && !f.TimingChanged && f.Value.remaining == 58.86, "date-only edit does not reset paused timer");
            var state = new DesktopState();
            state.tasks.Add(task);
            task.sessions = 3;
            task.alertPending = true;
            TaskClock.ApplyEdit(state, task.id, f.Value, f.TimingChanged);
            Check(task.sessions == 3 && task.alertPending && task.remaining == 58.86 && task.plannedDate == "2026-10-09", "schedule merge preserves newer timer and unread state");
        }

        using (var f = new TaskEditor(null, new DateTime(2026, 10, 9)))
        {
            f.Show();
            Application.DoEvents();
            Find<WoodText>(f, "TaskText").Text = "指定日期新任务";
            Check(Find<WoodToggle14>(f, "ArrangeDate").Checked, "new task from calendar preselects chosen date");
            Capture(f, "editor-scheduled");
            Find<WoodChoice>(f, "TimingMode").SelectedIndex = 2;
            Application.DoEvents();
            Capture(f, "editor-pomodoro");
            f.Controls.OfType<PixelButton>().Single(b => b.Text == "保存").PerformClick();
            Check(f.Value.plannedDate == "2026-10-09" && f.Value.mode == "pomodoro", "calendar scheduling supports pomodoro without starting it");
        }
    }

    static void Popup()
    {
        using (var f = new TaskEditor(new TaskItem { text = "点外部关闭日期", mode = "deadline" }))
        {
            f.Show();
            f.Activate();
            Application.DoEvents();
            var date = Find<WoodDate>(f, "DeadlineDate");
            date.Value = new DateTime(2024, 2, 17);
            date.OpenCalendar();
            Application.DoEvents();
            var popup = date.CalendarPopup;
            Check(popup != null && popup.Visible && f.Enabled && popup.AutoClose, "calendar dropdown opens modeless with owner enabled");
            var text = Find<WoodText>(f, "TaskText").Input;
            PostMessage(text.Handle, 0x201, new IntPtr(1), new IntPtr(0x000A000A));
            PostMessage(text.Handle, 0x202, IntPtr.Zero, new IntPtr(0x000A000A));
            Application.DoEvents();
            Check(!popup.Visible && !popup.IsDisposed && date.Value == new DateTime(2024, 2, 17), "actual outside mouse messages dismiss without selecting a date");
            for (int n = 0; n < 24; n++)
            {
                date.OpenCalendar();
                Application.DoEvents();
                Check(popup.Visible, "date popup reopens " + n);
                popup.Close(n % 2 == 0 ? ToolStripDropDownCloseReason.AppClicked : ToolStripDropDownCloseReason.Keyboard);
                Application.DoEvents();
                Check(!popup.IsDisposed, "date popup survives close " + n);
            }

            date.OpenCalendar();
            Application.DoEvents();
            var calendar = (CalendarDateGrid14)((ToolStripControlHost)popup.Items[0]).Control;
            // February 2024 starts on Thursday (Monday-first column 3); choose the 29th.
            int index = 3 + 28;
            Mouse(calendar, "OnMouseDown", 14 + index % 7 * 48 + 18, 94 + index / 7 * 36 + 15);
            Mouse(calendar, "OnMouseUp", 14 + index % 7 * 48 + 18, 94 + index / 7 * 36 + 15);
            Application.DoEvents();
            Check(date.Value == new DateTime(2024, 2, 29) && !popup.Visible, "picking leap day applies once and closes");
            date.OpenCalendar();
            Application.DoEvents();
            f.Close();
            Application.DoEvents();
            Check(!popup.Visible, "closing editor also hides its date popup");
            f.Dispose();
            Check(popup.IsDisposed, "owner disposal releases date-popup resources");
        }
    }

    static void Closing()
    {
        using (var journal = new Journal())
        {
            journal.Show();
            Application.DoEvents();
            using (var editor = new TaskEditor(null))
            {
                editor.Show(journal);
                Application.DoEvents();
                int closed = 0;
                editor.FormClosed += (s, e) => closed++;
                Mouse(editor, "OnMouseDown", editor.Width - 28, 28);
                Check(editor.Visible && closed == 0, "close button waits for mouse release");
                Mouse(editor, "OnMouseUp", editor.Width - 28, 28);
                Application.DoEvents();
                Check(closed == 1 && !editor.Visible, "close happens exactly once on release");
            }

            Store.Update(v => v.tasks.Add(new TaskItem { id = "orphan", text = "不应被误打开" }));
            Call(journal, "RefreshState");
            Mouse(journal, "OnMouseUp", 790, 160);
            Application.DoEvents();
            Check(!Application.OpenForms.OfType<TaskEditor>().Any(), "orphan mouse-up on underlying edit row is ignored");
            journal.Close();
        }
    }

    static void FinishModal(Action<TaskEditor> action, Action open)
    {
        using (var timer = new System.Windows.Forms.Timer
        {
            Interval = 100
        }

        )
        {
            int attempts = 0;
            timer.Tick += (s, e) =>
            {
                var f = Application.OpenForms.OfType<TaskEditor>().FirstOrDefault();
                if (f == null)
                {
                    if (++attempts > 30)
                        throw new Exception("Expected fixture editor missing");
                    return;
                }

                timer.Stop();
                action(f);
            };
            timer.Start();
            open();
            timer.Stop();
        }
    }

    static void Calendar()
    {
        Store.Update(v =>
        {
            v.tasks.Clear();
            v.tasks.Add(new TaskItem { id = "unscheduled", text = "未安排任务" });
            v.tasks.Add(new TaskItem { id = "scheduled", text = "整理网络资料", plannedDate = "2026-10-09" });
        });
        using (var f = new TaskCalendar14())
        {
            f.Show();
            Application.DoEvents();
            var grid = Find<MonthGrid14>(f, "MonthGrid");
            grid.SetMonth(new DateTime(2026, 10, 9));
            Call(f, "RefreshTasks", true);
            Capture(f, "month-calendar");
            Check(Find<Panel>(f, "DayTasks").Controls.OfType<CalendarTaskRow14>().Count() == 1, "selected day shows task from the shared store");
            FinishModal(editor =>
            {
                Find<WoodText>(editor, "TaskText").Text = "日历新增测试";
                editor.Controls.OfType<PixelButton>().Single(b => b.Text == "保存").PerformClick();
            }, () => Find<PixelButton>(f, "AddDayTask").PerformClick());
            var added = Store.Load().tasks.Single(t => t.text == "日历新增测试");
            Check(added.plannedDate == "2026-10-09" && !added.running && !added.done, "calendar add writes one dated todo, no automatic timer");
            var row = Find<Panel>(f, "DayTasks").Controls.OfType<CalendarTaskRow14>().Last();
            FinishModal(editor =>
            {
                Find<WoodText>(editor, "TaskText").Text = "日历修改测试";
                editor.Controls.OfType<PixelButton>().Single(b => b.Text == "保存").PerformClick();
            }, () => row.Controls.OfType<PixelButton>().Single(b => b.Text == "编辑").PerformClick());
            Check(Store.Load().tasks.Any(t => t.text == "日历修改测试" && t.plannedDate == "2026-10-09"), "calendar edit saved through real row button");
            row = Find<Panel>(f, "DayTasks").Controls.OfType<CalendarTaskRow14>().Last();
            Mouse(row, "OnMouseDown", 22, 25);
            Mouse(row, "OnMouseUp", 22, 25);
            Application.DoEvents();
            Check(Store.Load().tasks.Single(t => t.text == "日历修改测试").done, "calendar completion checkbox uses same task as journal");
            Capture(f, "calendar-completed");
            Store.Update(v => v.tasks.RemoveAll(t => t.id == added.id));
            Call(f, "RefreshTasks", true);
            Check(TaskDates14.OnDay(Store.Load(), new DateTime(2026, 10, 9)).Count == 1, "removed task disappears from date view");
            f.Close();
        }
    }

    static void Notifications()
    {
        using (var typing = new Form
        {
            Text = "StardewUI - 隔离输入测试",
            Bounds = new Rectangle(90, 90, 520, 180),
            StartPosition = FormStartPosition.Manual
        }

        )
        {
            var box = new TextBox
            {
                Multiline = true,
                Dock = DockStyle.Fill
            };
            typing.Controls.Add(box);
            typing.Show();
            typing.Activate();
            box.Focus();
            Application.DoEvents();
            Check(GetFocus() == box.Handle, "fixture textbox owns this UI thread's input focus before toast");
            for (int n = 0; n < 8; n++)
                using (var toast = new ReminderToast("阶段完成：不应打断输入。"))
                {
                    IntPtr foregroundBefore = GetForegroundWindow(), focusBefore = GetFocus();
                    toast.Show();
                    Application.DoEvents();
                    Check((GetWindowLongPtrW(toast.Handle, -20).ToInt64() & 0x08000000) != 0, "notification has WS_EX_NOACTIVATE");
                    Check(GetForegroundWindow() == foregroundBefore && GetFocus() == focusBefore, "toast arrival preserves foreground/focus " + n);
                    var activate = Native.SendMessage(toast.Handle, 0x21, typing.Handle, new IntPtr(0x02010001));
                    Check(activate.ToInt32() == 3, "mouse hover/click activation refused, input still delivered");
                    Native.SendMessage(box.Handle, 0x102, new IntPtr(65 + n), new IntPtr(1));
                    Check(box.Text.Length == n + 1, "fixture continues receiving its own characters");
                    if (n == 0)
                        Capture(toast, "nonactivating-toast");
                    toast.Close();
                    Application.DoEvents();
                    Check(GetFocus() == box.Handle, "toast dismissal preserves textbox " + n);
                }

            typing.Close();
        }
    }
}
