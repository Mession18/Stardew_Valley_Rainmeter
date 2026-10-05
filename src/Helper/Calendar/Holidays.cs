// Chinese calendar labels. Festivals are not an official leave/workday schedule.
// Solar terms: apparent solar longitude, 15-degree steps; civil date is UTC+08:00.
// References: HKO 24solarterms.htm and 2026 Gregorian-lunar conversion table.
using System;
using System.Collections.Generic;
using System.Linq;
using CosineKitty;

public class CalendarDayInfo
{
    public string primary, secondary, lunarText, color, effect;
    public string[] labels;
    public bool special;
}

static class CalendarHolidays
{
    static readonly object Gate = new object ();
    static readonly Dictionary<int, Dictionary<DateTime, string>> Terms = new Dictionary<int, Dictionary<DateTime, string>>();
    static readonly string[] TermNames =
    {
        "小寒",
        "大寒",
        "立春",
        "雨水",
        "惊蛰",
        "春分",
        "清明",
        "谷雨",
        "立夏",
        "小满",
        "芒种",
        "夏至",
        "小暑",
        "大暑",
        "立秋",
        "处暑",
        "白露",
        "秋分",
        "寒露",
        "霜降",
        "立冬",
        "小雪",
        "大雪",
        "冬至"
    };
    static readonly Dictionary<string, string> Solar = new Dictionary<string, string>
    {
        {
            "01-01",
            "元旦"
        },
        {
            "03-08",
            "妇女节"
        },
        {
            "03-12",
            "植树节"
        },
        {
            "05-01",
            "劳动节"
        },
        {
            "05-04",
            "青年节"
        },
        {
            "06-01",
            "儿童节"
        },
        {
            "08-01",
            "建军节"
        },
        {
            "09-10",
            "教师节"
        },
        {
            "10-01",
            "国庆节"
        },
        {
            "12-24",
            "平安夜"
        },
        {
            "12-25",
            "圣诞节"
        }
    };
    static readonly Dictionary<string, string> Lunar = new Dictionary<string, string>
    {
        {
            "1-1",
            "春节"
        },
        {
            "1-15",
            "元宵节"
        },
        {
            "2-2",
            "龙抬头"
        },
        {
            "5-5",
            "端午节"
        },
        {
            "7-7",
            "七夕"
        },
        {
            "7-15",
            "中元节"
        },
        {
            "8-15",
            "中秋节"
        },
        {
            "9-9",
            "重阳节"
        },
        {
            "10-1",
            "寒衣节"
        },
        {
            "10-15",
            "下元节"
        },
        {
            "12-8",
            "腊八节"
        },
        {
            "12-23",
            "小年（北）"
        },
        {
            "12-24",
            "小年（南）"
        }
    };
    public static Dictionary<DateTime, string> SolarTerms(int year)
    {
        lock (Gate)
        {
            Dictionary<DateTime, string> found;
            if (Terms.TryGetValue(year, out found))
                return found;
            found = new Dictionary<DateTime, string>();
            if (year >= 1901 && year <= 2100)
            {
                for (int n = 0; n < 24; n++)
                {
                    DateTime start = new DateTime(year, n / 2 + 1, n % 2 == 0 ? 1 : 15, 0, 0, 0, DateTimeKind.Utc);
                    var result = Astronomy.SearchSunLongitude((285 + n * 15) % 360, new AstroTime(start), 17);
                    if (result == null)
                        throw new InvalidOperationException("无法计算节气：" + year + " / " + TermNames[n]);
                    found[result.ToUtcDateTime().AddHours(8).Date] = TermNames[n];
                }
            }

            Terms[year] = found;
            return found;
        }
    }

    public static string LunarDayName(int day)
    {
        string[] names =
        {
            "初一",
            "初二",
            "初三",
            "初四",
            "初五",
            "初六",
            "初七",
            "初八",
            "初九",
            "初十",
            "十一",
            "十二",
            "十三",
            "十四",
            "十五",
            "十六",
            "十七",
            "十八",
            "十九",
            "二十",
            "廿一",
            "廿二",
            "廿三",
            "廿四",
            "廿五",
            "廿六",
            "廿七",
            "廿八",
            "廿九",
            "三十"
        };
        return day >= 1 && day <= names.Length ? names[day - 1] : "";
    }

    public static string LunarMonthName(int month)
    {
        string[] names =
        {
            "正月",
            "二月",
            "三月",
            "四月",
            "五月",
            "六月",
            "七月",
            "八月",
            "九月",
            "十月",
            "冬月",
            "腊月"
        };
        return month >= 1 && month <= 12 ? names[month - 1] : "";
    }

    public static CalendarDayInfo Describe(DateTime date)
    {
        date = date.Date;
        var labels = new List<string>();
        string text;
        if (Solar.TryGetValue(date.ToString("MM-dd"), out text))
            labels.Add(text);
        string lunarText = "";
        if (Lunar15.Supported(date))
        {
            int month = Lunar15.Month(date), day = Lunar15.Day(date);
            bool leap = Lunar15.IsLeap(date);
            lunarText = day == 1 ? (leap ? "闰" : "") + LunarMonthName(month) : LunarDayName(day);
            if (!leap && Lunar.TryGetValue(month + "-" + day, out text))
                labels.Add(text);
            if (date < DateTime.MaxValue.Date && Lunar15.Supported(date.AddDays(1)))
            {
                var tomorrow = date.AddDays(1);
                if (Lunar15.Month(tomorrow) == 1 && Lunar15.Day(tomorrow) == 1 && !Lunar15.IsLeap(tomorrow))
                    labels.Add("除夕");
            }
        }

        if (SolarTerms(date.Year).TryGetValue(date, out text))
            labels.Add(text);
        var unique = labels.Distinct().ToArray();
        return new CalendarDayInfo
        {
            labels = unique,
            lunarText = lunarText,
            primary = unique.Length > 0 ? unique[0] : lunarText,
            secondary = unique.Length > 1 ? String.Join(" · ", unique.Skip(1)) : "",
            special = unique.Length > 0,
            color = labels.Count > 0 && !SolarTerms(date.Year).ContainsKey(date) ? "C75A38" : "699455",
            effect = unique.Length > 0 ? "sparkle" : "none"
        };
    }
}
