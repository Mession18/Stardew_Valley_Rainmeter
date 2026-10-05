// Shared real-month calendar with lazy recurring occurrences and themed local scrolling.
using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Diagnostics;
using System.Web.Script.Serialization;

static class TaskDates14
{
    public static string Key(DateTime value)
    {
        return value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    public static DateTime? ForTask(TaskItem task)
    {
        if (task.mode == "deadline" && task.endUtc > 0)
        {
            try
            {
                return new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(task.endUtc).ToLocalTime().Date;
            }
            catch (ArgumentOutOfRangeException)
            {
                return null;
            }
        }

        DateTime d;
        return DateTime.TryParseExact(task.plannedDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d) ? (DateTime? )d.Date : null;
    }

    public static string DayTitle(DateTime d)
    {
        return d.ToString("M月d日") + "（" + new[]
        {
            "日",
            "一",
            "二",
            "三",
            "四",
            "五",
            "六"
        }[(int)d.DayOfWeek] + "）";
    }

    public static List<TaskItem> OnDay(DesktopState state, DateTime? day)
    {
        return (day.HasValue ? Recurrence15.Expand(state, day.Value, day.Value) : state.tasks.Where(t => !ForTask(t).HasValue)).OrderBy(t => t.done).ThenBy(t => t.mode == "deadline" ? t.endUtc : Double.MaxValue).ToList();
    }
}

static class TaskDialogs14
{
    static readonly HashSet<Form> active = new HashSet<Form>();
    public static bool Edit(Form owner, TaskItem task, DateTime? planned = null)
    {
        if (owner.IsDisposed || !active.Add(owner))
            return false;
        try
        {
            bool whole = false;
            TaskItem seed = task;
            if (task != null && !String.IsNullOrEmpty(task.seriesId))
            {
                using (var scope = new SeriesScope15(false))
                {
                    if (scope.ShowDialog(owner) != DialogResult.OK)
                        return false;
                    whole = scope.Whole;
                }

                if (whole)
                {
                    var s = Store.Load().series.FirstOrDefault(x => x.id == task.seriesId);
                    if (s == null)
                        return false;
                    seed = Recurrence15.Copy(s.template);
                    seed.repeat = Recurrence15.Copy(s.rule);
                    seed.seriesId = s.id;
                    planned = Recurrence15.Parse(s.rule.startDate);
                    seed.plannedDate = s.rule.startDate;
                }
            }

            using (var editor = new TaskEditor(seed, planned, whole))
            {
                if (editor.ShowDialog(owner) != DialogResult.OK)
                    return false;
                Store.Update(v => Recurrence15.Save(v, task, editor.Value, editor.TimingChanged, whole));
                return true;
            }
        }
        finally
        {
            active.Remove(owner);
        }
    }
}

class MonthGrid14 : UnitControl
{
    DateTime month, selected;
    int armed = -1;
    public DesktopState State = new DesktopState();
    public JournalFilter15 Filters = new JournalFilter15();
    public event EventHandler SelectedDateChanged;
    public DateTime Month
    {
        get
        {
            return month;
        }
    }

    public DateTime SelectedDate
    {
        get
        {
            return selected;
        }
    }

    public int LeadingDays
    {
        get
        {
            return ((int)month.DayOfWeek + 6) % 7;
        }
    }

    public MonthGrid14()
    {
        DoubleBuffered = true;
        BackColor = Art.Paper;
        Cursor = Cursors.Hand;
        SetMonth(DateTime.Today);
    }

    public void SetMonth(DateTime date)
    {
        month = new DateTime(date.Year, date.Month, 1);
        selected = date.Date;
        Invalidate();
    }

    public void ShiftMonth(int delta)
    {
        if (month.Year == 1 && month.Month == 1 && delta < 0 || month.Year == 9999 && month.Month == 12 && delta > 0)
            return;
        var next = month.AddMonths(delta);
        SetMonth(new DateTime(next.Year, next.Month, Math.Min(selected.Day, DateTime.DaysInMonth(next.Year, next.Month))));
        if (SelectedDateChanged != null)
            SelectedDateChanged(this, EventArgs.Empty);
    }

    public Rectangle Cell(int index)
    {
        int w = Width / 7, h = (Height - 34) / 6;
        return new Rectangle(index % 7 * w + 2, 34 + index / 7 * h + 2, w - 4, h - 4);
    }

    public int Hit(Point p)
    {
        if (p.X < 0 || p.X >= Width / 7 * 7 || p.Y < 34 || p.Y >= 34 + (Height - 34) / 6 * 6)
            return -1;
        return (p.Y - 34) / ((Height - 34) / 6) * 7 + p.X / (Width / 7);
    }

    public DateTime CellDate(int index)
    {
        double ticks = month.Ticks + (double)(index - LeadingDays) * TimeSpan.TicksPerDay;
        return new DateTime((long)Math.Max(DateTime.MinValue.Ticks, Math.Min(DateTime.MaxValue.Date.Ticks, ticks)));
    }

    protected override void OnUnitPaint(PaintEventArgs e)
    {
        base.OnUnitPaint(e);
        string[] names =
        {
            "一",
            "二",
            "三",
            "四",
            "五",
            "六",
            "日"
        };
        var groups = Recurrence15.Expand(State, CellDate(0), CellDate(41)).Where(Filters.Matches).GroupBy(t => TaskDates14.ForTask(t).Value).ToDictionary(x => x.Key, x => x.ToArray());
        for (int n = 0; n < 7; n++)
            Art.Text(e.Graphics, names[n], new Rectangle(n * (Width / 7), 0, Width / 7, 30), 20, Art.Ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        for (int n = 0; n < 42; n++)
        {
            var r = Cell(n);
            DateTime d = CellDate(n);
            bool current = d.Month == month.Month && d.Year == month.Year;
            Art.Nine(e.Graphics, "row", r, 1);
            if (!current)
                using (var b = new SolidBrush(Color.FromArgb(238, 204, 148)))
                    e.Graphics.FillRectangle(b, r.X + 4, r.Y + 4, r.Width - 8, r.Height - 8);
            if (d == selected)
                using (var b = new SolidBrush(Color.FromArgb(246, 185, 79)))
                    e.Graphics.FillRectangle(b, r.X + 4, r.Y + 4, r.Width - 8, r.Height - 8);
            if (d == DateTime.Today)
                using (var pen = new Pen(Color.FromArgb(151, 65, 28), 2))
                    e.Graphics.DrawRectangle(pen, r.X + 5, r.Y + 5, r.Width - 11, r.Height - 11);
            Art.Text(e.Graphics, d.Day.ToString(), new Rectangle(r.X + 8, r.Y + 4, 30, 26), 20, current ? Art.Ink : Color.FromArgb(147, 110, 70));
            if (r.Height >= 68)
                Art.Text(e.Graphics, CalendarHolidays.Describe(d).primary, new Rectangle(r.X + 6, r.Y + 31, r.Width - 12, 16), 11, Color.FromArgb(145, 100, 57));
            TaskItem[] tasks;
            if (groups.TryGetValue(d, out tasks))
            {
                var icons = tasks.Where(t => !String.IsNullOrEmpty(t.icon)).Take(2).ToArray();
                for (int k = 0; k < icons.Length; k++)
                    TaskIcon15.Draw(e.Graphics, icons[k].icon, new Rectangle(r.Right - 22 - k * 17, r.Y + 8, 16, 16));
                int todo = tasks.Count(t => !t.done), done = tasks.Length - todo;
                bool overdue = tasks.Any(t => !t.done && t.mode == "deadline" && t.endUtc < TaskClock.Now);
                Art.Text(e.Graphics, todo > 0 ? "待办 " + todo : "已完 " + done, new Rectangle(r.X + 6, r.Bottom - 26, r.Width - 12, 22), 16, overdue ? Color.FromArgb(164, 48, 29) : todo > 0 ? Art.Ink : Color.FromArgb(73, 104, 48), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }
    }

    protected override void OnUnitMouseDown(MouseEventArgs e)
    {
        base.OnUnitMouseDown(e);
        armed = e.Button == MouseButtons.Left ? Hit(e.Location) : -1;
    }

    protected override void OnUnitMouseUp(MouseEventArgs e)
    {
        base.OnUnitMouseUp(e);
        int n = armed;
        armed = -1;
        if (e.Button != MouseButtons.Left || n < 0 || n != Hit(e.Location))
            return;
        selected = CellDate(n);
        if (selected.Month != month.Month || selected.Year != month.Year)
            month = new DateTime(selected.Year, selected.Month, 1);
        Invalidate();
        if (SelectedDateChanged != null)
            SelectedDateChanged(this, EventArgs.Empty);
    }
}

class CalendarTaskRow14 : UnitControl
{
    readonly TaskItem task;
    bool pressed;
    public event EventHandler ToggleRequested, EditRequested, DeleteRequested;
    PixelButton edit, delete;
    public CalendarTaskRow14(TaskItem task, int width)
    {
        this.task = task;
        DoubleBuffered = true;
        BackColor = Art.Paper;
        Size = new Size(width, 136);
        edit = new PixelButton
        {
            Text = "编辑",
            Bounds = new Rectangle(width - 150, 94, 66, 30)
        };
        delete = new PixelButton
        {
            Text = "删除",
            Bounds = new Rectangle(width - 78, 94, 66, 30)
        };
        Controls.Add(edit);
        Controls.Add(delete);
        edit.Click += (s, e) =>
        {
            if (EditRequested != null)
                EditRequested(this, EventArgs.Empty);
        };
        delete.Click += (s, e) =>
        {
            if (DeleteRequested != null)
                DeleteRequested(this, EventArgs.Empty);
        };
    }

    protected override void OnUnitPaint(PaintEventArgs e)
    {
        Art.Nine(e.Graphics, "row", ClientRectangle, 2);
        Art.Draw(e.Graphics, task.done ? "checked" : "unchecked", new Rectangle(12, 16, 24, 24));
        bool icon = !String.IsNullOrEmpty(task.icon);
        if (icon)
            TaskIcon15.Draw(e.Graphics, task.icon, new Rectangle(45, 15, 32, 32));
        int left = icon ? 86 : 48;
        Color ink = task.done ? Color.FromArgb(129, 115, 78) : Art.Ink;
        Art.Text(e.Graphics, (task.text ?? "").Replace('\n', ' '), new Rectangle(left, 10, Width - left - 16, 52), 20, ink, TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis);
        if (task.done)
            e.Graphics.DrawLine(Pens.SaddleBrown, left, 32, Width - 18, 32);
        Art.Text(e.Graphics, Recurrence15.Summary(task), new Rectangle(14, 65, Width - 28, 22), 16, ink);
        string label = task.mode == "deadline" ? "截止 " + new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(task.endUtc).ToLocalTime().ToString("HH:mm") : task.mode == "pomodoro" ? "番茄计划" : task.mode == "countdown" ? "倒计时" : "普通待办";
        Art.Text(e.Graphics, task.done ? "已完成" : label, new Rectangle(14, 96, Math.Max(68, Width - 176), 28), 16, ink);
    }

    protected override void OnUnitMouseDown(MouseEventArgs e)
    {
        base.OnUnitMouseDown(e);
        pressed = e.Button == MouseButtons.Left && e.X < 44 && e.Y < 58;
    }

    protected override void OnUnitMouseUp(MouseEventArgs e)
    {
        base.OnUnitMouseUp(e);
        bool go = pressed;
        pressed = false;
        if (go && e.Button == MouseButtons.Left && e.X < 44 && e.Y < 58 && ToggleRequested != null)
            ToggleRequested(this, EventArgs.Empty);
    }
}

class TaskCalendar14 : ParchmentForm
{
    readonly MonthGrid14 grid;
    readonly UnitPanel rows;
    readonly WoodScroll15 taskScroll;
    readonly UnitLabel monthTitle, dayTitle, legend, empty;
    readonly PixelButton add, unplanned;
    readonly System.Windows.Forms.Timer timer;
    readonly JournalFilter15 filters;
    readonly TaskFilterButton15 filter;
    DesktopState state;
    bool showUnplanned;
    string signature = "";
    public TaskCalendar14()
    {
        TitleText = "任务日历";
        Text = "StardewUI - 任务日历";
        var area = Screen.FromPoint(Cursor.Position).WorkingArea;
        ClientSize = new Size(Math.Min(1100, Math.Max(820, area.Width - 32)), Math.Min(750, Math.Max(520, area.Height - 32)));
        int gridWidth = (ClientSize.Width - 108) * 61 / 100;
        gridWidth = gridWidth / 7 * 7;
        int right = 52 + gridWidth + 26, rightWidth = ClientSize.Width - right - 50;
        monthTitle = new UnitLabel
        {
            Bounds = new Rectangle(130, 80, gridWidth - 156, 40),
            Font = PixelFont.Make(26),
            ForeColor = Art.Ink,
            BackColor = Art.Paper,
            TextAlign = ContentAlignment.MiddleCenter
        };
        Controls.Add(monthTitle);
        ButtonAt("<", 50, 78, 64, () => grid.ShiftMonth(-1));
        ButtonAt(">", gridWidth - 8, 78, 64, () => grid.ShiftMonth(1));
        filters = JournalFilter15.Load();
        grid = new MonthGrid14
        {
            Name = "MonthGrid",
            Filters = filters,
            Bounds = new Rectangle(50, 142, gridWidth, ClientSize.Height - 244)
        };
        Controls.Add(grid);
        grid.SelectedDateChanged += (s, e) =>
        {
            showUnplanned = false;
            RefreshTasks(true);
        };
        dayTitle = new UnitLabel
        {
            Name = "SelectedDayTitle",
            Bounds = new Rectangle(right, 82, rightWidth - 130, 36),
            Font = PixelFont.Make(18),
            ForeColor = Art.Ink,
            BackColor = Art.Paper,
            AutoEllipsis = true
        };
        Controls.Add(dayTitle);
        filter = new TaskFilterButton15(filters)
        {
            Bounds = new Rectangle(ClientSize.Width - 172, 78, 122, 42)
        };
        Controls.Add(filter);
        filter.Changed += (s, e) => RefreshTasks(true);
        taskScroll = new WoodScroll15
        {
            Name = "DayTaskScroll",
            Bounds = new Rectangle(right, 130, rightWidth, ClientSize.Height - 240)
        };
        Controls.Add(taskScroll);
        rows = taskScroll.Body;
        rows.Name = "DayTasks";
        empty = new UnitLabel
        {
            Text = "当天没有安排任务。",
            Bounds = new Rectangle(12, 18, taskScroll.ContentWidth - 24, 80),
            Font = PixelFont.Make(20),
            ForeColor = Art.Ink,
            BackColor = Art.Paper
        };
        add = ButtonAt("添加当天任务", right, ClientSize.Height - 96, rightWidth, () => EditTask(null));
        add.Name = "AddDayTask";
        ButtonAt("回到今天", 50, ClientSize.Height - 82, 126, () =>
        {
            grid.SetMonth(DateTime.Today);
            showUnplanned = false;
            RefreshTasks(true);
        });
        unplanned = ButtonAt("未安排", 190, ClientSize.Height - 82, 126, () =>
        {
            showUnplanned = true;
            RefreshTasks(true);
        });
        legend = new UnitLabel
        {
            Bounds = new Rectangle(334, ClientSize.Height - 82, Math.Max(100, gridWidth - 282), 42),
            Font = PixelFont.Make(16),
            ForeColor = Art.Ink,
            BackColor = Art.Paper,
            Text = "方框：今天\n深色底：选中日期"
        };
        Controls.Add(legend);
        timer = new System.Windows.Forms.Timer
        {
            Interval = 1500
        };
        timer.Tick += (s, e) =>
        {
            if (!IsDisposed && Enabled)
                try
                {
                    RefreshTasks(false);
                }
                catch (Exception ex)
                {
                    Store.Log(ex);
                }
        };
        timer.Start();
        RefreshTasks(true);
    }

    void RefreshTasks(bool force)
    {
        state = Store.Load();
        if (Visible && Enabled && Form.ActiveForm == this && state.tasks.Any(t => t.alertPending))
        {
            AlertState.Acknowledge();
            state = Store.Load();
        }

        string next = new JavaScriptSerializer
        {
            MaxJsonLength = 16777216
        }.Serialize(state) + DateTime.Today.ToString("s");
        if (!force && next == signature)
            return;
        signature = next;
        grid.State = state;
        grid.Invalidate();
        monthTitle.Text = grid.Month.ToString("yyyy年 M月");
        DateTime? date = showUnplanned ? (DateTime? )null : grid.SelectedDate;
        var tasks = TaskDates14.OnDay(state, date).Where(filters.Matches).ToList();
        dayTitle.Text = (showUnplanned ? "未安排" : grid.SelectedDate.ToString("M月d日")) + " · " + tasks.Count + "项";
        int unassigned = state.tasks.Count(t => !TaskDates14.ForTask(t).HasValue && filters.Matches(t));
        unplanned.Text = "未安排 " + unassigned;
        add.Text = showUnplanned ? "添加未安排任务" : "添加当天任务";
        int oldScroll = taskScroll.Offset;
        rows.SuspendLayout();
        foreach (Control c in rows.Controls.Cast<Control>().ToArray())
        {
            rows.Controls.Remove(c);
            if (c != empty)
                c.Dispose();
        }

        int y = 0;
        foreach (var item in tasks)
        {
            var row = new CalendarTaskRow14(item, taskScroll.ContentWidth)
            {
                Location = new Point(0, y)
            };
            y += 144;
            row.ToggleRequested += (s, e) =>
            {
                TaskActions15.Toggle(item);
                RefreshTasks(true);
            };
            row.EditRequested += (s, e) => EditTask(item);
            row.DeleteRequested += (s, e) =>
            {
                TaskActions15.Delete(this, item);
                RefreshTasks(true);
            };
            rows.Controls.Add(row);
        }

        if (tasks.Count == 0)
        {
            empty.Text = "没有符合筛选的任务。\n可添加任务，或在筛选里显示已完成。";
            rows.Controls.Add(empty);
            y = 120;
        }

        rows.ResumeLayout();
        taskScroll.SetHeight(Math.Max(1, y));
        taskScroll.ScrollTo(force ? 0 : oldScroll);
    }

    void EditTask(TaskItem item)
    {
        TaskDialogs14.Edit(this, item, item == null && !showUnplanned ? (DateTime? )grid.SelectedDate : null);
        RefreshTasks(true);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (timer != null)
            {
                timer.Stop();
                timer.Dispose();
            }

            if (empty != null && !empty.IsDisposed)
                empty.Dispose();
        }

        base.Dispose(disposing);
    }
}

static class CalendarEntry14
{
    public static void Run()
    {
        using (var gate = new Mutex(false, "Local\\StardewUI-calendar-" + Store.Hash(Store.Root)))
        {
            bool own;
            try
            {
                own = gate.WaitOne(0);
            }
            catch (AbandonedMutexException)
            {
                own = true;
            }

            if (!own)
            {
                Native.FocusNamedWindow("StardewUI - 任务日历");
                return;
            }

            try
            {
                Application.Run(new TaskCalendar14());
            }
            finally
            {
                gate.ReleaseMutex();
            }
        }
    }
}
