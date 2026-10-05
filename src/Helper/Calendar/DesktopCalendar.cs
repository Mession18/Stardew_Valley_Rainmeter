// Persistent desktop view state. Rendering never changes task records or marks reminders read.
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.Collections.Generic;
using System.Threading;
using System.Web.Script.Serialization;

public class DesktopCalendarOptions
{
    public string month = DateTime.Today.ToString("yyyy-MM-01"), selected = DateTime.Today.ToString("yyyy-MM-dd");
    public int page;
    public bool effects = true, allTasks;
    public bool calendarVisible, agendaVisible;
}

static class DesktopCalendar
{
    public const int Width = 760, Height = 620, AgendaWidth = 576, AgendaHeight = 720, PageSize = 3;
    static string cachedRoot, lastCalendar, lastAgenda, calendarFile, effect0File, effect1File, agendaFile;
    public static string OptionsPath
    {
        get
        {
            return Path.Combine(Store.Data, "desktop-calendar.json");
        }
    }

    public static string Output
    {
        get
        {
            return Path.Combine(Store.Data, "desktop-widgets");
        }
    }

    static JavaScriptSerializer Json()
    {
        return new JavaScriptSerializer
        {
            MaxJsonLength = 16777216
        };
    }

    public static DesktopCalendarOptions Load()
    {
        if (!File.Exists(OptionsPath))
            return new DesktopCalendarOptions();
        using (var stream = new FileStream(OptionsPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        using (var reader = new StreamReader(stream, Encoding.UTF8))
        {
            var value = Json().Deserialize<DesktopCalendarOptions>(reader.ReadToEnd());
            if (value == null)
                throw new InvalidDataException("桌面日历设置格式异常，未重置设置。");
            Recurrence15.Parse(value.month);
            Recurrence15.Parse(value.selected);
            value.page = Math.Max(0, value.page);
            return value;
        }
    }

    public static void Change(Action<DesktopCalendarOptions> change)
    {
        using (var mutex = new Mutex(false, "Local\\StardewUI-calendar-view-" + Store.Hash(Store.Data)))
        {
            bool owns;
            try
            {
                owns = mutex.WaitOne(3000);
            }
            catch (AbandonedMutexException)
            {
                owns = true;
            }

            if (!owns)
                throw new IOException("日历正在更新，请稍后重试。");
            try
            {
                var options = Load();
                change(options);
                Store.Atomic(OptionsPath, Json().Serialize(options));
            }
            finally
            {
                mutex.ReleaseMutex();
            }
        }
    }

    public static void Initialize()
    {
        if (!File.Exists(OptionsPath))
            Change(v =>
            {
            });
        Publish(true);
    }

    public static void Select(DateTime date)
    {
        Change(v =>
        {
            v.selected = TaskDates14.Key(date);
            v.month = new DateTime(date.Year, date.Month, 1).ToString("yyyy-MM-dd");
            v.page = 0;
            v.allTasks = false;
        });
        Publish(true);
    }

    public static void Shift(int months)
    {
        Change(v =>
        {
            var day = Recurrence15.Parse(v.selected);
            var month = Recurrence15.Parse(v.month).AddMonths(months);
            v.month = TaskDates14.Key(month);
            v.selected = TaskDates14.Key(new DateTime(month.Year, month.Month, Math.Min(day.Day, DateTime.DaysInMonth(month.Year, month.Month))));
            v.page = 0;
        });
        Publish(true);
    }

    public static DateTime FirstCell(DesktopCalendarOptions options)
    {
        DateTime month = Recurrence15.Parse(options.month);
        return month.AddDays(-((int)month.DayOfWeek + 6) % 7);
    }

    public static List<TaskItem> AgendaItems(DesktopState state, DesktopCalendarOptions options, JournalFilter15 filter)
    {
        return (options.allTasks ? Recurrence15.Journal(state) : TaskDates14.OnDay(state, Recurrence15.Parse(options.selected))).Where(filter.Matches).OrderBy(t => t.done).ThenBy(t => TaskDates14.ForTask(t) ?? DateTime.Today).ThenBy(t => t.mode == "deadline" ? t.endUtc : Double.MaxValue).ToList();
    }

    public static TaskItem FindShown(string hexId, string date)
    {
        if (hexId.Length > 2048 || hexId.Length % 2 != 0 || !hexId.All(Uri.IsHexDigit))
            throw new ArgumentException("无效任务编号。");
        byte[] bytes = Enumerable.Range(0, hexId.Length / 2).Select(i => Convert.ToByte(hexId.Substring(i * 2, 2), 16)).ToArray();
        string id = Encoding.UTF8.GetString(bytes);
        var state = Store.Load();
        return state.tasks.FirstOrDefault(t => t.id == id) ?? Recurrence15.Expand(state, Recurrence15.Parse(date), Recurrence15.Parse(date)).FirstOrDefault(t => t.id == id);
    }

    static string SaveImage(string name, Bitmap image)
    {
        Directory.CreateDirectory(Output);
        string file = name + ".png", destination = Path.Combine(Output, file);
        if (!File.Exists(destination))
        {
            string pending = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
            image.Save(pending, ImageFormat.Png);
            if (File.Exists(destination))
                File.Delete(pending);
            else
                File.Move(pending, destination);
        }

        return file;
    }

    public static void Publish(bool force = false)
    {
        if (!File.Exists(OptionsPath))
            return;
        using (var mutex = new Mutex(false, "Local\\StardewUI-calendar-render-" + Store.Hash(Store.Data)))
        {
            bool owns;
            try
            {
                owns = mutex.WaitOne(120);
            }
            catch (AbandonedMutexException)
            {
                owns = true;
            }

            if (!owns)
                return;
            try
            {
                PublishCore(force);
            }
            finally
            {
                mutex.ReleaseMutex();
            }
        }
    }

    static void PublishCore(bool force)
    {
        if (cachedRoot != Store.Data)
        {
            cachedRoot = Store.Data;
            lastCalendar = lastAgenda = null;
        }

        var options = Load();
        var state = Store.Load();
        var filter = JournalFilter15.Load();
        DateTime first = FirstCell(options);
        var monthItems = Recurrence15.Expand(state, first, first.AddDays(41));
        var agenda = AgendaItems(state, options, filter);
        int page = Math.Min(options.page, Math.Max(0, (agenda.Count - 1) / PageSize));
        string calendarKey = Store.Hash("calendar-compact-left-v1" + options.month + options.selected + options.effects + DateTime.Today + Json().Serialize(monthItems.Select(t => new { t.id, t.text, t.done, t.icon, t.eventKind, t.eventColor, t.eventEffect, date = TaskDates14.ForTask(t) })));
        string agendaKey = Store.Hash("agenda-input-fix-v2" + Json().Serialize(options) + Json().Serialize(filter) + Json().Serialize(agenda) + (agenda.Any(t => t.running) ? Math.Floor(TaskClock.Now).ToString(CultureInfo.InvariantCulture) : ""));
        if (force || calendarKey != lastCalendar || !File.Exists(Path.Combine(Output, calendarFile ?? "missing")))
        {
            using (var image = CalendarDrawing.Calendar(options, monthItems))
                calendarFile = SaveImage("calendar-" + calendarKey, image);
            for (int frame = 0; frame < 2; frame++)
                using (var image = CalendarDrawing.Effects(options, monthItems, frame))
                {
                    string file = SaveImage("effect" + frame + "-" + calendarKey, image);
                    if (frame == 0)
                        effect0File = file;
                    else
                        effect1File = file;
                }

            lastCalendar = calendarKey;
        }

        if (force || agendaKey != lastAgenda || !File.Exists(Path.Combine(Output, agendaFile ?? "missing")))
        {
            using (var image = CalendarDrawing.Agenda(options, state, agenda, page))
                agendaFile = SaveImage("agenda-" + agendaKey, image);
            lastAgenda = agendaKey;
        }

        var lines = new StringBuilder();
        lines.Append("calendar\t").Append(calendarFile).Append('\n').Append("effect0\t").Append(effect0File).Append('\n').Append("effect1\t").Append(effect1File).Append('\n').Append("agenda\t").Append(agendaFile).Append('\n');
        lines.Append("selected\t").Append(options.selected).Append('\n').Append("effects\t").Append(options.effects ? "1" : "0").Append('\n');
        for (int i = 0; i < 42; i++)
            lines.Append("cell\t").Append(i).Append('\t').Append(TaskDates14.Key(first.AddDays(i))).Append('\n');
        for (int i = 0; i < PageSize; i++)
        {
            int at = page * PageSize + i;
            if (at < agenda.Count)
            {
                var t = agenda[at];
                lines.Append("task\t").Append(i).Append('\t').Append(Store.Hex(t.id)).Append('\t').Append(TaskDates14.Key(TaskDates14.ForTask(t) ?? Recurrence15.Parse(options.selected))).Append('\n');
            }
            else
                lines.Append("task\t").Append(i).Append("\t\t\n");
        }

        string path = Path.Combine(Output, "view.tsv"), text = lines.ToString();
        if (!File.Exists(path) || File.ReadAllText(path, Encoding.UTF8) != text)
            Store.Atomic(path, text);
        // Only discard old derived pictures; never touch imported icons or task records.
        var keep = new HashSet<string>(new[] { calendarFile, effect0File, effect1File, agendaFile });
        foreach (var old in new DirectoryInfo(Output).GetFiles("*.png").OrderByDescending(f => f.LastWriteTimeUtc).Skip(48))
            if (!keep.Contains(old.Name) && old.LastWriteTimeUtc < DateTime.UtcNow.AddMinutes(-2))
                try
                {
                    old.Delete();
                }
                catch (IOException)
                {
                }
    }
}
