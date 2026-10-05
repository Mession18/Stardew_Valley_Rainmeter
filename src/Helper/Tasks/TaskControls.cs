// Local task icons, a compact multi-select filter, and explicit recurring-series deletion.
using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Web.Script.Serialization;

static class TaskIcon15
{
    static readonly Dictionary<string, Bitmap> cache = new Dictionary<string, Bitmap>();
    public static void Draw(Graphics g, string icon, Rectangle box)
    {
        string path = IconLibrary11.Resolve(icon);
        if (path == null)
            return;
        Bitmap image;
        if (!cache.TryGetValue(path, out image))
        {
            image = new Bitmap(path);
            cache[path] = image;
        }

        double s = Math.Min(box.Width / (double)image.Width, box.Height / (double)image.Height);
        int w = Math.Max(1, (int)(image.Width * s)), h = Math.Max(1, (int)(image.Height * s));
        g.InterpolationMode = icon.StartsWith("stardew:") ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.DrawImage(image, new Rectangle(box.X + (box.Width - w) / 2, box.Y + (box.Height - h) / 2, w, h));
    }
}

class TaskIconButton15 : UnitControl
{
    public string Icon;
    bool armed;
    public TaskIconButton15()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        Cursor = Cursors.Hand;
        BackColor = Art.Paper;
    }

    protected override void OnUnitPaint(PaintEventArgs e)
    {
        Art.Nine(e.Graphics, "row", ClientRectangle, 2);
        if (String.IsNullOrEmpty(Icon))
            Art.Text(e.Graphics, "图标", ClientRectangle, 18, Art.Ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        else
            TaskIcon15.Draw(e.Graphics, Icon, new Rectangle(12, 12, Width - 24, Height - 24));
    }

    protected override void OnUnitMouseDown(MouseEventArgs e)
    {
        base.OnUnitMouseDown(e);
        armed = e.Button == MouseButtons.Left;
    }

    protected override void OnUnitMouseUp(MouseEventArgs e)
    {
        base.OnUnitMouseUp(e);
        if (!armed || e.Button != MouseButtons.Left || !ClientRectangle.Contains(e.Location))
        {
            armed = false;
            return;
        }

        armed = false;
        using (var f = new IconPicker11((string icon) =>
        {
            Icon = icon;
            Invalidate();
        }, Icon))
            f.ShowDialog(FindForm());
    }
}

public class JournalFilter15
{
    public bool single = true, daily = true, recurring = true, plain = true, countdown = true, pomodoro = true, deadline = true, incomplete = true, completed = false, todayOnly = false;
    public bool Matches(TaskItem t)
    {
        bool repeat = Recurrence15.Repeats(t), day = repeat && t.repeat != null && t.repeat.frequency == "daily" && t.repeat.interval == 1;
        if (repeat ? (day ? !daily : !recurring) : !single)
            return false;
        if (t.done ? !completed : !incomplete)
            return false;
        if (t.mode == "pomodoro" ? !pomodoro : t.mode == "countdown" ? !countdown : t.mode == "deadline" ? !deadline : !plain)
            return false;
        return !todayOnly || TaskDates14.ForTask(t) == DateTime.Today;
    }

    public static JournalFilter15 Load()
    {
        string path = Path.Combine(Store.Data, "journal-filter15.json");
        return File.Exists(path) ? new JavaScriptSerializer().Deserialize<JournalFilter15>(File.ReadAllText(path, System.Text.Encoding.UTF8)) ?? new JournalFilter15() : new JournalFilter15();
    }

    public void Save()
    {
        Store.Atomic(Path.Combine(Store.Data, "journal-filter15.json"), new JavaScriptSerializer().Serialize(this));
    }
}

class TaskFilterButton15 : UnitControl
{
    readonly JournalFilter15 state;
    long anchorDismiss;
    ToolStripDropDown popup;
    PopupOutsideDismiss outsideDismiss;
    public event EventHandler Changed;
    bool armed;
    public ToolStripDropDown Popup
    {
        get
        {
            return popup;
        }
    }

    public TaskFilterButton15(JournalFilter15 state)
    {
        this.state = state;
        Name = "TaskFilter";
        Size = new Size(164, 42);
        Cursor = Cursors.Hand;
        BackColor = Art.Paper;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    protected override void OnUnitPaint(PaintEventArgs e)
    {
        Art.Nine(e.Graphics, "row", ClientRectangle, 2);
        Art.Text(e.Graphics, "筛选  ▾", ClientRectangle, 20, Art.Ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    protected override void OnUnitMouseDown(MouseEventArgs e)
    {
        base.OnUnitMouseDown(e);
        armed = e.Button == MouseButtons.Left;
    }

    protected override void OnUnitMouseUp(MouseEventArgs e)
    {
        base.OnUnitMouseUp(e);
        bool go = armed;
        armed = false;
        if (go && e.Button == MouseButtons.Left)
            Open();
    }

    public void Open()
    {
        if (popup != null && popup.Visible)
        {
            popup.Close();
            return;
        }

        if (anchorDismiss != 0 && (System.Diagnostics.Stopwatch.GetTimestamp() - anchorDismiss) / (double)System.Diagnostics.Stopwatch.Frequency < 0.35)
        {
            anchorDismiss = 0;
            return;
        }

        EnsurePopup();
        var area = Screen.FromControl(this).WorkingArea;
        var point = PointToScreen(new Point(Width - popup.Width, Height));
        point.X = Math.Max(area.Left, Math.Min(area.Right - popup.Width, point.X));
        if (point.Y + popup.Height > area.Bottom)
            point.Y = Math.Max(area.Top, PointToScreen(Point.Empty).Y - popup.Height);
        popup.Show(this, UiUnits.ToPixels(this, PointToClient(point)));
    }

    void EnsurePopup()
    {
        if (popup == null)
        {
            var panel = new UnitPanel
            {
                BackColor = Art.Paper,
                Size = new Size(318, 568)
            };
            int y = 12;
            Action<string> heading = text =>
            {
                panel.Controls.Add(new UnitLabel { Text = text, Bounds = new Rectangle(16, y, 282, 26), Font = PixelFont.Make(20), ForeColor = Art.Ink, BackColor = Art.Paper });
                y += 30;
            };
            Action<string, string> add = (field, text) =>
            {
                var info = typeof(JournalFilter15).GetField(field);
                var check = new WoodToggle14
                {
                    Name = "Filter_" + field,
                    Text = text,
                    Bounds = new Rectangle(18, y, 280, 32),
                    Checked = (bool)info.GetValue(state)
                };
                panel.Controls.Add(check);
                y += 34;
                check.CheckedChanged += (s, e) =>
                {
                    info.SetValue(state, check.Checked);
                    state.Save();
                    if (Changed != null)
                        Changed(this, EventArgs.Empty);
                };
            };
            heading("任务来源 · 可多选");
            add("single", "单次任务");
            add("daily", "每日循环");
            add("recurring", "其他循环（含间隔多天）");
            heading("计时类型 · 可多选");
            add("plain", "普通待办");
            add("countdown", "倒计时");
            add("pomodoro", "番茄时钟");
            add("deadline", "到点提醒");
            heading("完成状态 · 可多选");
            add("incomplete", "未完成");
            add("completed", "已完成");
            add("todayOnly", "只显示今天安排的任务");
            panel.Height = y + 12;
            popup = new ToolStripDropDown
            {
                Name = "TaskFilterPopup",
                AutoClose = true,
                AutoSize = false,
                Size = panel.Size,
                Padding = Padding.Empty,
                Margin = Padding.Empty,
                DropShadowEnabled = false,
                BackColor = Art.Paper
            };
            panel.Paint += (s, e) => WoodStyle.Frame(e.Graphics, panel.ClientRectangle, true);
            popup.Closing += (s, e) =>
            {
                if (e.CloseReason == ToolStripDropDownCloseReason.AppClicked && RectangleToScreen(ClientRectangle).Contains(Cursor.Position))
                    anchorDismiss = System.Diagnostics.Stopwatch.GetTimestamp();
            };
            var host = new ToolStripControlHost(panel)
            {
                AutoSize = false,
                Size = panel.Size,
                Padding = Padding.Empty,
                Margin = Padding.Empty
            };
            popup.Items.Add(host);
            outsideDismiss = new PopupOutsideDismiss(popup);
        }
    }

    public void OpenAt(Point position)
    {
        EnsurePopup();
        var area = Screen.FromPoint(position).WorkingArea;
        position.X = Math.Max(area.Left, Math.Min(position.X, area.Right - popup.Width));
        position.Y = Math.Max(area.Top, Math.Min(position.Y, area.Bottom - popup.Height));
        popup.Show(position);
    }

    public static void ShowDesktop()
    {
        using (var button = new TaskFilterButton15(JournalFilter15.Load()))
        using (var context = new ApplicationContext())
        using (var timer = new System.Windows.Forms.Timer
        {
            Interval = 1
        }

        )
        {
            button.Changed += (s, e) => DesktopCalendar.Publish(true);
            timer.Tick += (s, e) =>
            {
                timer.Stop();
                button.OpenAt(Cursor.Position);
                button.Popup.Closed += (a, b) => context.ExitThread();
            };
            timer.Start();
            Application.Run(context);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && popup != null)
        {
            if (popup.Visible)
                popup.Close();
            if (outsideDismiss != null)
            {
                outsideDismiss.Dispose();
                outsideDismiss = null;
            }

            popup.Dispose();
            popup = null;
        }

        base.Dispose(disposing);
    }
}

class SeriesScope15 : ParchmentForm
{
    public bool Whole;
    public SeriesScope15(bool deleting)
    {
        TitleText = deleting ? "删除循环任务" : "编辑循环任务";
        Text = "StardewUI - 循环范围";
        ClientSize = new Size(620, 268);
        Controls.Add(new UnitLabel { Text = deleting ? "仅删除本次会保留其他日期；删除整个系列会移除全部关联任务及后续循环。" : "仅编辑这一次，或把设置应用到整个系列。已完成状态和已记录的专注时间不会重置。", Bounds = new Rectangle(44, 82, 532, 94), Font = PixelFont.Make(22), BackColor = Art.Paper, ForeColor = Art.Ink });
        ButtonAt("仅这一次", 44, 192, 156, () =>
        {
            Whole = false;
            DialogResult = DialogResult.OK;
            Close();
        });
        ButtonAt("整个系列", 228, 192, 156, () =>
        {
            Whole = true;
            DialogResult = DialogResult.OK;
            Close();
        });
        ButtonAt("取消", 414, 192, 156, Close);
    }
}

static class TaskActions15
{
    public static void Delete(Form owner, TaskItem item)
    {
        bool whole = false;
        if (!String.IsNullOrEmpty(item.seriesId))
        {
            using (var f = new SeriesScope15(true))
            {
                if (f.ShowDialog(owner) != DialogResult.OK)
                    return;
                whole = f.Whole;
            }
        }
        else if (!ThemedConfirm.Ask(owner, "删除任务", "删除这项任务或活动？\n此操作不会删除任务图标或其他日期的任务。", "删除"))
            return;
        Store.Update(v => Recurrence15.Delete(v, item, whole));
    }

    public static void Change(TaskItem shown, Action<DesktopState, TaskItem> change)
    {
        Store.Update(v =>
        {
            var current = Recurrence15.Ensure(v, shown);
            if (current != null)
                change(v, current);
        });
    }

    public static void Toggle(TaskItem shown)
    {
        Change(shown, (v, t) =>
        {
            TaskClock.Pause(t, TaskClock.Now);
            t.done = !t.done;
            t.completedUtc = t.done ? TaskClock.Now : 0;
            t.alertPending = false;
        });
    }
}
