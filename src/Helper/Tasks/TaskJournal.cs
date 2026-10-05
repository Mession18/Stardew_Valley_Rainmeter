// Filterable task journal. Completed entries are retained but hidden by default.
using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;

class Journal : ParchmentForm
{
    DesktopState state;
    List<TaskItem> items = new List<TaskItem>();
    int page;
    const int Rows = 4, RowY = 142, RowStep = 122;
    string pressedTask;
    int pressedAction;
    PixelButton previous, next;
    System.Windows.Forms.Timer timer;
    ContextMenuStrip actions;
    readonly JournalFilter15 filters;
    readonly TaskFilterButton15 filterButton;
    public Journal()
    {
        Text = "StardewUI - 任务日志";
        TitleText = "任务日志";
        ClientSize = new Size(1000, 750);
        filters = JournalFilter15.Load();
        state = Store.Load();
        ButtonAt("日历", 454, 78, 128, () => System.Diagnostics.Process.Start(Store.Exe, "--desktop-show"));
        filterButton = new TaskFilterButton15(filters)
        {
            Location = new Point(606, 78)
        };
        Controls.Add(filterButton);
        filterButton.Changed += (s, e) =>
        {
            page = 0;
            RefreshState();
        };
        ButtonAt("添加任务", 786, 78, 160, () => Edit(null));
        previous = ButtonAt("上一页", 50, 672, 128, () =>
        {
            page--;
            RefreshState();
        });
        next = ButtonAt("下一页", 820, 672, 128, () =>
        {
            page++;
            RefreshState();
        });
        actions = WoodStyle.Menu();
        actions.Name = "TaskActionsMenu";
        timer = new System.Windows.Forms.Timer
        {
            Interval = 1000
        };
        timer.Tick += (s, e) =>
        {
            if (!IsDisposed)
                try
                {
                    RefreshState();
                }
                catch (Exception ex)
                {
                    Store.Log(ex);
                }
        };
        timer.Start();
        MouseWheel += (s, e) =>
        {
            if (filterButton.Popup != null && filterButton.Popup.Visible)
                return;
            page += e.Delta < 0 ? 1 : -1;
            RefreshState();
        };
        RefreshState();
    }

    void RefreshState()
    {
        state = Store.Load();
        if (Visible && Enabled && Form.ActiveForm == this && state.tasks.Any(t => t.alertPending))
        {
            AlertState.Acknowledge();
            state = Store.Load();
        }

        items = Recurrence15.Journal(state).Where(filters.Matches).OrderBy(t => t.done).ThenBy(t => TaskDates14.ForTask(t) ?? DateTime.MinValue).ToList();
        page = Math.Max(0, Math.Min(page, Math.Max(0, (items.Count - 1) / Rows)));
        previous.Enabled = page > 0;
        next.Enabled = (page + 1) * Rows < items.Count;
        Invalidate();
    }

    void Edit(TaskItem item)
    {
        TaskDialogs14.Edit(this, item);
        RefreshState();
    }

    void Change(TaskItem item, Action<DesktopState, TaskItem> action)
    {
        TaskActions15.Change(item, action);
        RefreshState();
    }

    void AddAction(string text, Action action, bool enabled = true)
    {
        var item = new ToolStripMenuItem(text)
        {
            Enabled = enabled
        };
        item.Click += (s, e) => BeginInvoke(new Action(() =>
        {
            if (IsDisposed)
                return;
            try
            {
                action();
                RefreshState();
            }
            catch (Exception ex)
            {
                Store.Log(ex);
                MessageBox.Show(this, ex.Message, "任务日志");
            }
        }));
        actions.Items.Add(item);
    }

    void ShowActions(TaskItem item, Point where)
    {
        if (actions.Visible)
            actions.Close();
        while (actions.Items.Count > 0)
        {
            var old = actions.Items[0];
            actions.Items.RemoveAt(0);
            old.Dispose();
        }

        AddAction("更换任务图标…", () =>
        {
            using (var picker = new IconPicker11(icon => Change(item, (v, t) =>
            {
                t.icon = icon;
                if (!String.IsNullOrEmpty(t.seriesId))
                    t.recurrenceException = true;
            }), item.icon))
                picker.ShowDialog(this);
        });
        if (item.mode == "pomodoro")
        {
            AddAction("追加一轮", () => Change(item, (v, t) => TaskClock.AddRound(t)), item.targetRounds < 999);
            AddAction("结束并完成本次计划", () => Change(item, (v, t) =>
            {
                TaskClock.EndPlan(t, TaskClock.Now);
                TaskClock.Complete(t, TaskClock.Now);
            }), !item.done);
        }

        if (item.mode == "countdown" || item.mode == "pomodoro")
            AddAction("重置本次计时…", () =>
            {
                if (MessageBox.Show(this, "重置本次轮数、计时记录和剩余时间？循环的其他日期不受影响。", "任务日志", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                    Change(item, (v, t) => TaskClock.Reset(t));
            });
        actions.Show(this, where);
    }

    protected override void OnUnitPaint(PaintEventArgs e)
    {
        base.OnUnitPaint(e);
        Art.Text(e.Graphics, "显示 " + items.Count + " 项 · 已完成 " + items.Count(t => t.done), new Rectangle(52, 78, 388, 42), 24, Art.Ink);
        for (int row = 0; row < Rows; row++)
        {
            int i = page * Rows + row;
            if (i >= items.Count)
                break;
            var t = items[i];
            int y = RowY + row * RowStep;
            Art.Nine(e.Graphics, "row", new Rectangle(44, y, 904, 112), 3);
            Art.Draw(e.Graphics, t.done ? "checked" : "unchecked", new Rectangle(60, y + 39, 28, 28));
            TaskIcon15.Draw(e.Graphics, t.icon, new Rectangle(105, y + 12, 36, 36));
            int textX = String.IsNullOrEmpty(t.icon) ? 108 : 151;
            Color ink = t.done ? Color.FromArgb(133, 121, 79) : Art.Ink;
            Art.Text(e.Graphics, (t.text ?? "").Replace('\n', ' ').Replace('\r', ' '), new Rectangle(textX, y + 7, 730 - textX, 32), 24, ink);
            if (t.done)
                e.Graphics.DrawLine(Pens.SaddleBrown, textX, y + 26, 710, y + 26);
            Art.Text(e.Graphics, TaskClock.Label(t), new Rectangle(108, y + 43, 622, 27), 18, t.alertPending ? Color.FromArgb(164, 48, 29) : ink);
            var day = TaskDates14.ForTask(t);
            string detail = day.HasValue ? day.Value.ToString("MM-dd") + " · " : "未安排 · ";
            detail += Recurrence15.Summary(t);
            if (t.mode == "pomodoro")
                detail += " · " + TaskClock.Detail(t, state);
            Art.Text(e.Graphics, detail, new Rectangle(108, y + 75, 622, 25), 18, ink);
            Art.Text(e.Graphics, "编辑", new Rectangle(768, y + 5, 70, 34), 24, Art.Ink);
            Art.Text(e.Graphics, "删除", new Rectangle(854, y + 5, 70, 34), 24, Art.Ink);
            if (!t.done && (t.mode == "countdown" || t.mode == "pomodoro"))
                Art.Text(e.Graphics, TaskClock.PrimaryLabel(t, state), new Rectangle(754, y + 51, 84, 38), 20, TaskClock.CanStart(t) || t.running ? Art.Ink : Color.FromArgb(143, 115, 77));
            Art.Text(e.Graphics, "操作", new Rectangle(854, y + 51, 70, 38), 22, Art.Ink);
        }

        if (items.Count == 0)
            Art.Text(e.Graphics, "没有符合筛选的任务。已完成的任务可在筛选中显示。", new Rectangle(80, 294, 840, 80), 24, Art.Ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
        Art.Text(e.Graphics, "循环按次完成；完成记录保留。跨任务累计 " + TaskClock.Rhythm(state).completedSinceLongRest + " 轮专注。", new Rectangle(52, 633, 890, 26), 18, Art.Ink);
        Art.Text(e.Graphics, (page + 1) + " / " + Math.Max(1, (items.Count + Rows - 1) / Rows), new Rectangle(330, 672, 340, 42), 24, Art.Ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    int RowAction(Point p)
    {
        int dy = (p.Y - RowY) % RowStep;
        if (p.Y < RowY || p.Y >= RowY + Rows * RowStep || dy >= 112)
            return 0;
        if (p.X >= 52 && p.X < 100)
            return 1;
        if (dy < 42)
        {
            if (p.X >= 854 && p.X < 938)
                return 2;
            if (p.X >= 108 && p.X < 854)
                return 3;
        }

        if (dy >= 43 && p.X >= 750 && p.X < 938)
            return p.X >= 854 ? 5 : 4;
        return 0;
    }

    protected override void OnUnitMouseDown(MouseEventArgs e)
    {
        base.OnUnitMouseDown(e);
        pressedTask = null;
        pressedAction = 0;
        if (IsDisposed || !Visible || !Enabled || e.Button != MouseButtons.Left)
            return;
        int action = RowAction(e.Location);
        if (action == 0)
            return;
        int i = page * Rows + (e.Y - RowY) / RowStep;
        if (i >= items.Count)
            return;
        pressedTask = items[i].id;
        pressedAction = action;
    }

    protected override void OnUnitMouseUp(MouseEventArgs e)
    {
        string pressed = pressedTask;
        int action = pressedAction;
        pressedTask = null;
        pressedAction = 0;
        base.OnUnitMouseUp(e);
        if (IsDisposed || !Visible || !Enabled || pressed == null || action != RowAction(e.Location) || e.Button != MouseButtons.Left)
            return;
        int i = page * Rows + (e.Y - RowY) / RowStep;
        if (i < 0 || i >= items.Count || items[i].id != pressed)
            return;
        var item = items[i];
        try
        {
            if (action == 1)
                TaskActions15.Toggle(item);
            else if (action == 2)
                TaskActions15.Delete(this, item);
            else if (action == 3)
                Edit(item);
            else if (action == 5)
                ShowActions(item, e.Location);
            else if (action == 4 && !item.done && (item.mode == "countdown" || item.mode == "pomodoro"))
                Change(item, (v, t) =>
                {
                    if (t.running)
                        TaskClock.Pause(t, TaskClock.Now);
                    else
                        TaskClock.StartFor(v, t, TaskClock.Now);
                });
            RefreshState();
        }
        catch (Exception ex)
        {
            Store.Log(ex);
            MessageBox.Show(this, ex.Message, "任务日志");
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (timer != null)
            {
                timer.Stop();
                timer.Dispose();
                timer = null;
            }

            if (actions != null)
            {
                var font = actions.Font;
                if (actions.Visible)
                    actions.Close();
                actions.Dispose();
                font.Dispose();
                actions = null;
            }
        }

        base.Dispose(disposing);
    }
}
