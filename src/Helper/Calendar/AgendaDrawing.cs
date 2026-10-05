// Narrow agenda: a 2x artwork canvas for a clock-width desktop panel.
using System;
using System.Linq;
using System.Drawing;
using System.Collections.Generic;
using System.Windows.Forms;

static partial class CalendarDrawing
{
    public static Bitmap Agenda(DesktopCalendarOptions options, DesktopState state, List<TaskItem> tasks, int page)
    {
        var image = new Bitmap(DesktopCalendar.AgendaWidth, DesktopCalendar.AgendaHeight);
        using (var g = Graphics.FromImage(image))
        {
            Art.Nine(g, "panel", new Rectangle(6, 8, image.Width - 12, image.Height - 16), 3);
            string title = options.allTasks ? "全部任务 ▾" : Recurrence15.Parse(options.selected).ToString("M月d日") + " · 待办 ▾";
            Text(g, title, new Rectangle(32, 20, 180, 42), 22, Art.Ink);
            Text(g, "标题切换 / 空白区域拖动", new Rectangle(32, 64, 310, 18), 13, Color.FromArgb(150, 120, 80));
            UnitButton(g, "筛选", new Rectangle(350, 22, 82, 40));
            UnitButton(g, "+ 添加", new Rectangle(442, 22, 104, 40));
            for (int n = 0; n < DesktopCalendar.PageSize; n++)
            {
                int index = page * DesktopCalendar.PageSize + n;
                if (index >= tasks.Count)
                    break;
                var t = tasks[index];
                int y = 90 + n * 182;
                Art.Nine(g, "row", new Rectangle(24, y, 528, 168), 2);
                using (var brush = new SolidBrush(EventAppearance.ColorOf(t.eventColor)))
                    g.FillRectangle(brush, 30, y + 8, 5, 151);
                Art.Draw(g, t.done ? "checked" : "unchecked", new Rectangle(44, y + 17, 32, 32));
                bool icon = !String.IsNullOrEmpty(t.icon);
                if (icon)
                    TaskIcon15.Draw(g, t.icon, new Rectangle(86, y + 14, 42, 42));
                int left = icon ? 140 : 88;
                Color ink = t.done ? Color.FromArgb(143, 124, 86) : Art.Ink;
                Text(g, (t.text ?? "").Replace('\n', ' '), new Rectangle(left, y + 12, 532 - left, 63), 30, ink, TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis);
                if (t.done)
                    using (var pen = new Pen(ink, 2))
                        g.DrawLine(pen, left, y + 31, 520, y + 31);
                Text(g, TaskClock.Label(t), new Rectangle(46, y + 80, 482, 32), 22, ink);
                Text(g, EventAppearance.KindLabel(t) + " · " + Recurrence15.Summary(t), new Rectangle(46, y + 122, 280, 27), 20, ink);
                string primary = t.done ? "完成" : (t.mode == "countdown" || t.mode == "pomodoro") ? TaskClock.PrimaryLabel(t, state) : "编辑";
                Text(g, primary, new Rectangle(348, y + 116, 86, 40), 25, Art.Ink, Center);
                Text(g, "操作", new Rectangle(445, y + 116, 84, 40), 25, Art.Ink, Center);
            }

            if (tasks.Count == 0)
                Text(g, "没有符合筛选的任务\n点击左上日期切换全部任务\n点击“+ 添加”新建", new Rectangle(45, 230, 486, 150), 28, Art.Ink, Center | TextFormatFlags.WordBreak);
            UnitButton(g, "<", new Rectangle(26, 660, 64, 42));
            UnitButton(g, ">", new Rectangle(486, 660, 64, 42));
            Text(g, "共 " + tasks.Count + " 项 · " + (page + 1) + " / " + Math.Max(1, (tasks.Count + 2) / 3), new Rectangle(104, 660, 368, 42), 24, Art.Ink, Center);
        }

        return image;
    }
}
