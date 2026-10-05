// Shared artwork for the two independent Rainmeter widgets. No interactive Form is kept open.
using System;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections.Generic;
using System.Windows.Forms;

static partial class CalendarDrawing
{
    const TextFormatFlags Center = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis;
    public static Rectangle Cell(int index)
    {
        return new Rectangle(23 + (index % 7) * 102, 108 + (index / 7) * 74, 98, 70);
    }

    static void Text(Graphics g, string text, Rectangle rect, float size, Color color, TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis)
    {
        using (var font = PixelFont.Make(size))
        using (var brush = new SolidBrush(color))
        using (var format = new StringFormat(StringFormat.GenericTypographic))
        {
            format.Alignment = (flags & TextFormatFlags.HorizontalCenter) != 0 ? StringAlignment.Center : StringAlignment.Near;
            format.LineAlignment = (flags & TextFormatFlags.VerticalCenter) != 0 ? StringAlignment.Center : StringAlignment.Near;
            format.Trimming = StringTrimming.EllipsisCharacter;
            if ((flags & TextFormatFlags.WordBreak) == 0)
                format.FormatFlags |= StringFormatFlags.NoWrap;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            g.DrawString(text ?? "", font, brush, rect, format);
        }
    }

    static void UnitButton(Graphics g, string label, Rectangle rect)
    {
        Art.Nine(g, "row", rect, 1);
        Text(g, label, rect, 20, Art.Ink, Center);
    }

    static Dictionary<DateTime, TaskItem[]> Groups(List<TaskItem> tasks)
    {
        return tasks.Where(t => TaskDates14.ForTask(t).HasValue).GroupBy(t => TaskDates14.ForTask(t).Value).ToDictionary(g => g.Key, g => g.ToArray());
    }

    public static Bitmap Calendar(DesktopCalendarOptions options, List<TaskItem> tasks)
    {
        var image = new Bitmap(DesktopCalendar.Width, DesktopCalendar.Height);
        using (var g = Graphics.FromImage(image))
        {
            Art.Nine(g, "panel", new Rectangle(6, 8, image.Width - 12, image.Height - 16), 3);
            Art.Nine(g, "row", new Rectangle(243, 0, 274, 60), 2);
            DateTime month = Recurrence15.Parse(options.month), selected = Recurrence15.Parse(options.selected), first = DesktopCalendar.FirstCell(options);
            Text(g, month.ToString("yyyy年 M月"), new Rectangle(180, 4, 400, 48), 30, Art.Ink, Center);
            UnitButton(g, "<", new Rectangle(26, 24, 60, 40));
            UnitButton(g, ">", new Rectangle(674, 24, 60, 40));
            string[] week =
            {
                "一",
                "二",
                "三",
                "四",
                "五",
                "六",
                "日"
            };
            for (int n = 0; n < 7; n++)
                Text(g, week[n], new Rectangle(23 + n * 102, 72, 98, 30), 23, n >= 5 ? Color.FromArgb(159, 77, 41) : Art.Ink, Center);
            var groups = Groups(tasks);
            for (int n = 0; n < 42; n++)
            {
                DateTime day = first.AddDays(n);
                var r = Cell(n);
                var info = CalendarHolidays.Describe(day);
                TaskItem[] entries;
                if (!groups.TryGetValue(day, out entries))
                    entries = new TaskItem[0];
                Art.Nine(g, "row", r, 1);
                Color fill = day.Month != month.Month ? Color.FromArgb(228, 200, 148) : day == selected ? Color.FromArgb(249, 188, 91) : Art.Paper;
                using (var b = new SolidBrush(fill))
                    g.FillRectangle(b, r.X + 4, r.Y + 4, r.Width - 8, r.Height - 8);
                var colored = entries.FirstOrDefault(t => !String.IsNullOrEmpty(t.eventColor));
                if (colored != null)
                    using (var b = new SolidBrush(Color.FromArgb(44, EventAppearance.ColorOf(colored.eventColor))))
                        g.FillRectangle(b, r.X + 4, r.Y + 4, r.Width - 8, r.Height - 8);
                if (info.special)
                    using (var b = new SolidBrush(Color.FromArgb(35, EventAppearance.ColorOf(info.color))))
                        g.FillRectangle(b, r.X + 4, r.Y + 4, r.Width - 8, r.Height - 8);
                if (day == DateTime.Today)
                    using (var p = new Pen(Color.FromArgb(163, 71, 28), 2))
                        g.DrawRectangle(p, r.X + 5, r.Y + 5, r.Width - 11, r.Height - 11);
                Text(g, day.Day.ToString(), new Rectangle(r.X + 7, r.Y + 2, 38, 27), 27, day.Month == month.Month ? Art.Ink : Color.FromArgb(153, 116, 76));
                Text(g, info.primary, new Rectangle(r.X + 6, r.Y + 29, 40, 18), info.special ? 12 : 13, info.special ? EventAppearance.ColorOf(info.color) : Color.FromArgb(112, 77, 47), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                var events = entries.Where(t => t.eventKind == "birthday" || t.eventKind == "event" || t.eventKind == "anniversary").Take(2).ToArray();
                if (events.Length > 0)
                {
                    string[] labels = events.Select(t =>
                    {
                        string text = (t.text ?? "").Replace('\n', ' ').Replace('\r', ' ').Trim();
                        string kind = EventAppearance.KindLabel(t);
                        if (text.Length == 0)
                            return kind;
                        if (kind == "生日" && !text.Contains("生日"))
                            return text + "生日";
                        if (kind == "纪念日" && !text.Contains("纪念"))
                            return text + "纪念";
                        if (kind == "活动" && !text.Contains("活动"))
                            return text + "活动";
                        return text;
                    }).ToArray();
                    Text(g, String.Join("\n", labels), new Rectangle(r.X + 47, r.Y + 4, r.Width - 52, 43), 11, Art.Ink, TextFormatFlags.Left | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis);
                }

                if (entries.Length > 0)
                {
                    int complete = entries.Count(t => t.done), unfinished = entries.Length - complete;
                    Text(g, "待" + entries.Length + "  完" + complete + "  未" + unfinished, new Rectangle(r.X + 4, r.Y + 50, r.Width - 8, 17), 13, unfinished == 0 ? Color.FromArgb(69, 115, 57) : Art.Ink, Center);
                }
            }

            UnitButton(g, "今天", new Rectangle(26, 568, 94, 36));
            UnitButton(g, "添加任务 / 活动", new Rectangle(520, 568, 214, 36));
            var chosen = tasks.Where(t => TaskDates14.ForTask(t) == selected).ToArray();
            string count = selected.ToString("M月d日") + " · 共 " + chosen.Length + "项" + "  未完 " + chosen.Count(t => !t.done) + "  完成 " + chosen.Count(t => t.done);
            Text(g, count, new Rectangle(130, 568, 382, 36), 17, Art.Ink, Center);
        }

        return image;
    }

    public static Bitmap Effects(DesktopCalendarOptions options, List<TaskItem> tasks, int frame)
    {
        var image = new Bitmap(DesktopCalendar.Width, DesktopCalendar.Height);
        if (!options.effects)
            return image;
        using (var g = Graphics.FromImage(image))
        {
            var groups = Groups(tasks);
            DateTime first = DesktopCalendar.FirstCell(options);
            for (int n = 0; n < 42; n++)
            {
                DateTime day = first.AddDays(n);
                TaskItem[] entries;
                if (!groups.TryGetValue(day, out entries))
                    entries = new TaskItem[0];
                var custom = entries.FirstOrDefault(t => !String.IsNullOrEmpty(t.eventEffect) && t.eventEffect != "none");
                var info = CalendarHolidays.Describe(day);
                string effect = custom != null ? custom.eventEffect : info.effect;
                Color color = EventAppearance.ColorOf(custom != null ? custom.eventColor : info.color);
                EventAppearance.DrawEffect(g, Cell(n), effect, color, frame);
            }
        }

        return image;
    }
}
