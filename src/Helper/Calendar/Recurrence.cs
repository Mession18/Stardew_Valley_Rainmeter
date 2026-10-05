// Local series + independently persisted occurrences. Calendar projection never writes user data.
using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;
using System.Web.Script.Serialization;

public class RepeatRule15
{
    public string frequency = "none", calendar = "solar", startDate, untilDate;
    public int interval = 1;
    public int[] weekdays;
    public string missingDay = "skip", leapMonth = "regular";
}

public class TaskSeries15
{
    public string id;
    public TaskItem template;
    public RepeatRule15 rule;
    public List<string> excluded = new List<string>();
}

static class Lunar15
{
    public static readonly ChineseLunisolarCalendar Calendar = new ChineseLunisolarCalendar();
    static readonly Dictionary<int, int> starts = new Dictionary<int, int>();
    static Lunar15()
    {
        int n = 0;
        for (int y = 1901; y <= 2100; y++)
        {
            starts[y] = n;
            n += Calendar.GetMonthsInYear(y);
        }
    }

    public static bool Supported(DateTime d)
    {
        return d.Date >= Calendar.MinSupportedDateTime.Date && d.Date <= Calendar.MaxSupportedDateTime.Date;
    }

    public static int Year(DateTime d)
    {
        return Calendar.GetYear(d);
    }

    public static int Month(DateTime d)
    {
        int m = Calendar.GetMonth(d), leap = Calendar.GetLeapMonth(Year(d));
        return leap > 0 && m >= leap ? m - 1 : m;
    }

    public static bool IsLeap(DateTime d)
    {
        return Calendar.GetLeapMonth(Year(d)) == Calendar.GetMonth(d);
    }

    public static int Day(DateTime d)
    {
        return Calendar.GetDayOfMonth(d);
    }

    public static int MonthSerial(DateTime d, bool includeLeap)
    {
        return includeLeap ? starts[Year(d)] + Calendar.GetMonth(d) - 1 : Year(d) * 12 + Month(d) - 1;
    }

    public static int Days(DateTime d)
    {
        return Calendar.GetDaysInMonth(Year(d), Calendar.GetMonth(d));
    }

    public static DateTime ToDate(int year, int month, int day, bool leap)
    {
        if (year < 1901 || year > 2100 || month < 1 || month > 12 || day < 1 || day > 30)
            throw new ArgumentException("农历范围：1901–2100年，1–12月，1–30日。");
        int extra = Calendar.GetLeapMonth(year), actual = month;
        if (leap)
        {
            if (extra != month + 1)
                throw new ArgumentException("所选农历年份没有这个闰月。");
            actual = extra;
        }
        else if (extra > 0 && month >= extra)
            actual++;
        if (day > Calendar.GetDaysInMonth(year, actual))
            throw new ArgumentException("所选农历月份没有这一天。");
        return Calendar.ToDateTime(year, actual, day, 0, 0, 0, 0).Date;
    }

    public static string Label(DateTime d)
    {
        if (!Supported(d))
            return "农历超出支持范围";
        return Year(d) + "年" + (IsLeap(d) ? "闰" : "") + Month(d) + "月" + Day(d) + "日";
    }

    public static string ShortLabel(DateTime d)
    {
        if (!Supported(d))
            return "";
        return "农历" + (IsLeap(d) ? "闰" : "") + Month(d) + "/" + Day(d);
    }
}

static class Recurrence15
{
    public static T Copy<T>(T value)
    {
        var json = new JavaScriptSerializer
        {
            MaxJsonLength = 16777216
        };
        return json.Deserialize<T>(json.Serialize(value));
    }

    public static DateTime Parse(string value)
    {
        DateTime d;
        if (!DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d))
            throw new ArgumentException("请选择有效的开始日期。");
        return d.Date;
    }

    public static bool Repeats(TaskItem t)
    {
        return !String.IsNullOrEmpty(t.seriesId) || (t.repeat != null && t.repeat.frequency != "none");
    }

    public static void Normalize(DesktopState v)
    {
        if (v.series == null)
            v.series = new List<TaskSeries15>();
        var ids = new HashSet<string>();
        foreach (var s in v.series)
        {
            if (s == null || String.IsNullOrEmpty(s.id) || !ids.Add(s.id) || s.template == null || s.rule == null)
                throw new InvalidDataException("循环系列数据不完整或ID重复，未覆盖原数据。");
            if (s.excluded == null)
                s.excluded = new List<string>();
            Validate(s.rule);
        }
    }

    public static void Validate(RepeatRule15 r)
    {
        if (r == null)
            return;
        if (!new[]
        {
            "none",
            "daily",
            "weekly",
            "monthly",
            "yearly"
        }.Contains(r.frequency) || r.interval < 1 || r.interval > 999)
            throw new ArgumentException("重复间隔应为1–999个日、周、月或年。");
        if (r.calendar != "solar" && r.calendar != "lunar")
            throw new ArgumentException("无效历法。");
        if (!new[]
        {
            "skip",
            "last"
        }.Contains(r.missingDay) || !new[]
        {
            "regular",
            "leap",
            "both"
        }.Contains(r.leapMonth))
            throw new ArgumentException("请检查缺失日期和闰月规则。");
        if (r.frequency == "none" && String.IsNullOrEmpty(r.startDate))
            return;
        DateTime start = Parse(r.startDate);
        if (!String.IsNullOrEmpty(r.untilDate) && Parse(r.untilDate) < start)
            throw new ArgumentException("循环结束日期不能早于开始日期。");
        if (r.calendar == "lunar" && !Lunar15.Supported(start))
            throw new ArgumentException("农历日期超出支持范围。");
        if (r.weekdays != null && r.weekdays.Any(n => n < 0 || n > 6))
            throw new ArgumentException("星期值无效。");
    }

    public static bool Matches(RepeatRule15 r, DateTime d)
    {
        if (r == null || r.frequency == "none")
            return false;
        DateTime a = Parse(r.startDate);
        d = d.Date;
        if (d < a || (!String.IsNullOrEmpty(r.untilDate) && d > Parse(r.untilDate)) || r.interval < 1)
            return false;
        int days = (d - a).Days;
        if (r.frequency == "daily")
            return days % r.interval == 0;
        if (r.frequency == "weekly")
        {
            if (r.weekdays == null || r.weekdays.Length == 0)
                return days % (7 * r.interval) == 0;
            DateTime week = a.AddDays(-((int)a.DayOfWeek + 6) % 7);
            return ((d - week).Days / 7) % r.interval == 0 && r.weekdays.Contains((int)d.DayOfWeek);
        }

        int monthDiff, yearDiff, ad, dd, maxDays, am, dm;
        if (r.calendar == "lunar")
        {
            if (!Lunar15.Supported(a) || !Lunar15.Supported(d))
                return false;
            bool leap = Lunar15.IsLeap(d);
            if ((r.leapMonth == "regular" && leap) || (r.leapMonth == "leap" && !leap))
                return false;
            monthDiff = Lunar15.MonthSerial(d, r.leapMonth == "both") - Lunar15.MonthSerial(a, r.leapMonth == "both");
            yearDiff = Lunar15.Year(d) - Lunar15.Year(a);
            ad = Lunar15.Day(a);
            dd = Lunar15.Day(d);
            maxDays = Lunar15.Days(d);
            am = Lunar15.Month(a);
            dm = Lunar15.Month(d);
        }
        else
        {
            monthDiff = (d.Year - a.Year) * 12 + d.Month - a.Month;
            yearDiff = d.Year - a.Year;
            ad = a.Day;
            dd = d.Day;
            maxDays = DateTime.DaysInMonth(d.Year, d.Month);
            am = a.Month;
            dm = d.Month;
        }

        int target = r.missingDay == "last" ? Math.Min(ad, maxDays) : ad;
        if (dd != target)
            return false;
        return r.frequency == "monthly" ? monthDiff >= 0 && monthDiff % r.interval == 0 : r.frequency == "yearly" && yearDiff >= 0 && yearDiff % r.interval == 0 && am == dm;
    }

    public static IEnumerable<DateTime> Dates(RepeatRule15 rule, DateTime from, DateTime to)
    {
        if (rule == null || rule.frequency == "none")
            yield break;
        DateTime start = Parse(rule.startDate);
        if (from < start)
            from = start;
        if (!String.IsNullOrEmpty(rule.untilDate) && to > Parse(rule.untilDate))
            to = Parse(rule.untilDate);
        if (rule.calendar == "lunar" && (rule.frequency == "monthly" || rule.frequency == "yearly") && to > Lunar15.Calendar.MaxSupportedDateTime.Date)
            to = Lunar15.Calendar.MaxSupportedDateTime.Date;
        for (DateTime d = from.Date; d <= to.Date;)
        {
            if (Matches(rule, d))
                yield return d;
            if (d == DateTime.MaxValue.Date)
                break;
            d = d.AddDays(1);
        }
    }

    public static TaskItem Instance(TaskSeries15 series, DateTime day)
    {
        var t = Copy(series.template);
        string key = TaskDates14.Key(day);
        t.id = "repeat-" + series.id + "-" + key;
        t.seriesId = series.id;
        t.occurrenceDate = key;
        t.recurrenceException = false;
        t.repeat = Copy(series.rule);
        t.plannedDate = key;
        t.done = false;
        t.running = false;
        t.notified = false;
        t.expired = false;
        t.alertPending = false;
        t.completedUtc = 0;
        t.sessions = 0;
        t.focusSeconds = 0;
        t.focusTimeIncomplete = false;
        t.planEnded = false;
        t.stage = "focus";
        t.remaining = t.minutes * 60;
        t.endUtc = 0;
        if (t.mode == "deadline")
        {
            var original = series.template.endUtc > 0 ? new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(series.template.endUtc).ToLocalTime() : day.AddHours(9);
            var at = day.Date.Add(original.TimeOfDay);
            t.endUtc = (at.ToUniversalTime() - new DateTime(1970, 1, 1)).TotalSeconds;
        }

        return t;
    }

    public static List<TaskItem> Expand(DesktopState state, DateTime from, DateTime to)
    {
        Normalize(state);
        var result = state.tasks.Where(t =>
        {
            var d = TaskDates14.ForTask(t);
            return d.HasValue && d >= from.Date && d <= to.Date;
        }).ToList();
        var present = new HashSet<string>(state.tasks.Where(t => !String.IsNullOrEmpty(t.seriesId)).Select(t => t.seriesId + "|" + t.occurrenceDate));
        foreach (var s in state.series)
        {
            var excluded = new HashSet<string>(s.excluded);
            foreach (var day in Dates(s.rule, from, to))
            {
                string key = TaskDates14.Key(day);
                if (!excluded.Contains(key) && !present.Contains(s.id + "|" + key))
                    result.Add(Instance(s, day));
            }
        }

        return result.OrderBy(t => TaskDates14.ForTask(t)).ThenBy(t => t.done).ToList();
    }

    public static List<TaskItem> Journal(DesktopState state)
    {
        return state.tasks.Concat(Expand(state, DateTime.Today, DateTime.Today)).GroupBy(t => t.id).Select(g => g.First()).ToList();
    }

    public static TaskItem Ensure(DesktopState v, TaskItem shown)
    {
        Normalize(v);
        var t = v.tasks.FirstOrDefault(x => x.id == shown.id);
        if (t != null)
            return t;
        if (String.IsNullOrEmpty(shown.seriesId))
            return null;
        t = v.tasks.FirstOrDefault(x => x.seriesId == shown.seriesId && x.occurrenceDate == shown.occurrenceDate);
        if (t != null)
            return t;
        var s = v.series.FirstOrDefault(x => x.id == shown.seriesId);
        if (s == null || s.excluded.Contains(shown.occurrenceDate) || !Matches(s.rule, Parse(shown.occurrenceDate)))
            return null;
        t = Instance(s, Parse(shown.occurrenceDate));
        v.tasks.Add(t);
        return t;
    }

    public static void EnsureToday()
    {
        var v = Store.Load();
        if (v.series.Count == 0)
            return;
        if (Expand(v, DateTime.Today, DateTime.Today).All(t => v.tasks.Any(x => x.id == t.id)))
            return;
        Store.Update(s =>
        {
            foreach (var t in Expand(s, DateTime.Today, DateTime.Today))
                Ensure(s, t);
        });
    }

    public static string Summary(TaskItem t)
    {
        var r = t.repeat;
        if (r == null || r.frequency == "none")
            return "单次任务";
        string unit = r.frequency == "daily" ? "天" : r.frequency == "weekly" ? "周" : r.frequency == "monthly" ? "月" : "年";
        return (r.calendar == "lunar" ? "农历 · " : "") + "每" + r.interval + unit + "重复";
    }

    public static void Delete(DesktopState v, TaskItem item, bool whole)
    {
        Normalize(v);
        if (String.IsNullOrEmpty(item.seriesId))
        {
            v.tasks.RemoveAll(t => t.id == item.id);
            return;
        }

        var s = v.series.FirstOrDefault(x => x.id == item.seriesId);
        if (whole)
        {
            v.series.RemoveAll(x => x.id == item.seriesId);
            v.tasks.RemoveAll(t => t.seriesId == item.seriesId);
        }
        else
        {
            if (s != null && !s.excluded.Contains(item.occurrenceDate))
                s.excluded.Add(item.occurrenceDate);
            v.tasks.RemoveAll(t => t.id == item.id || (t.seriesId == item.seriesId && t.occurrenceDate == item.occurrenceDate));
        }
    }

    public static void ApplyPreservingProgress(DesktopState v, TaskItem t, TaskItem draft, bool changed)
    {
        bool done = t.done;
        double completed = t.completedUtc;
        TaskClock.ApplyEdit(v, t.id, draft, changed);
        // Editing settings on a completed occurrence is not a request to reopen it.
        if (done)
        {
            t.done = true;
            t.completedUtc = completed;
            t.running = false;
        }
    }

    public static void Save(DesktopState v, TaskItem shown, TaskItem draft, bool changed, bool whole)
    {
        Normalize(v);
        Validate(draft.repeat);
        if (shown != null && !String.IsNullOrEmpty(shown.seriesId))
        {
            var current = Ensure(v, shown);
            if (current == null)
                throw new InvalidOperationException("这一项已被删除，请重新打开日历。");
            var series = v.series.FirstOrDefault(s => s.id == shown.seriesId);
            if (whole && series != null)
            {
                if (draft.repeat == null || draft.repeat.frequency == "none")
                    throw new ArgumentException("停止整个循环请删除整个系列；编辑本次可单独调整。");
                series.rule = Copy(draft.repeat);
                series.template = Copy(draft);
                foreach (var t in v.tasks.Where(x => x.seriesId == series.id).ToArray())
                {
                    // Completed instances and individually edited occurrences remain history/exceptions.
                    if (t.done || t.recurrenceException)
                        continue;
                    DateTime day = Parse(t.occurrenceDate);
                    if (!Matches(series.rule, day) && !t.running && t.sessions == 0 && t.focusSeconds == 0)
                    {
                        v.tasks.Remove(t);
                        continue;
                    }

                    var edit = Instance(series, TaskDates14.ForTask(t) ?? day);
                    edit.plannedDate = t.plannedDate;
                    ApplyPreservingProgress(v, t, edit, changed);
                    t.repeat = Copy(series.rule);
                }
            }
            else
            {
                draft.repeat = Copy(current.repeat);
                ApplyPreservingProgress(v, current, draft, changed);
                current.recurrenceException = true;
            }

            return;
        }

        if (shown != null && !v.tasks.Any(t => t.id == shown.id))
            throw new InvalidOperationException("任务已被删除；未重新创建。");
        if (draft.repeat != null && draft.repeat.frequency != "none")
        {
            string sid = Guid.NewGuid().ToString("N");
            var series = new TaskSeries15
            {
                id = sid,
                template = Copy(draft),
                rule = Copy(draft.repeat)
            };
            v.series.Add(series);
            draft.seriesId = sid;
            draft.occurrenceDate = series.rule.startDate;
            draft.plannedDate = series.rule.startDate;
            // A multi-weekday rule need not include its anchor weekday: materialize only actual matches.
            if (!Matches(series.rule, Parse(series.rule.startDate)))
            {
                if (shown == null)
                    return;
                draft.recurrenceException = true;
            }
        }

        if (shown == null)
            v.tasks.Add(draft);
        else
        {
            var current = v.tasks.First(t => t.id == shown.id);
            ApplyPreservingProgress(v, current, draft, changed);
            current.seriesId = draft.seriesId;
            current.occurrenceDate = draft.occurrenceDate;
            current.repeat = Copy(draft.repeat);
            current.recurrenceException = draft.recurrenceException;
        }
    }
}
