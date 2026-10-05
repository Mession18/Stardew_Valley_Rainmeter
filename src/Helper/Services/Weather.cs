using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Net;
using System.Drawing;
using System.Windows.Forms;
using System.Globalization;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Web.Script.Serialization;

public class Place
{
    public int id, population;
    public string name, admin1, admin2, admin3, admin4, country, country_code, feature_code, timezone;
    public double latitude, longitude;
    public override string ToString()
    {
        return name + " — " + country + " · " + admin1 + (String.IsNullOrEmpty(admin2) || admin2 == name ? "" : " · " + admin2) + (String.IsNullOrEmpty(admin3) || admin3 == name ? "" : " · " + admin3);
    }
}

public class WeatherSettings
{
    public Place place;
    public string hemisphere = "auto";
}

public class WeatherCache
{
    public string city, error;
    public double latitude, longitude, temperature, successUtc;
    public int code, isDay;
}

static class Weather
{
    static JavaScriptSerializer Json
    {
        get
        {
            return new JavaScriptSerializer();
        }
    }

    public static WeatherSettings Settings()
    {
        string p = Path.Combine(Store.Data, "weather-settings.json");
        return File.Exists(p) ? Json.Deserialize<WeatherSettings>(File.ReadAllText(p, Encoding.UTF8)) : new WeatherSettings();
    }

    public static WeatherCache Cache()
    {
        string p = Path.Combine(Store.Data, "weather-cache.json");
        return File.Exists(p) ? Json.Deserialize<WeatherCache>(File.ReadAllText(p, Encoding.UTF8)) : new WeatherCache();
    }

    public static void Save(WeatherSettings s)
    {
        Store.Atomic(Path.Combine(Store.Data, "weather-settings.json"), Json.Serialize(s));
        Store.Atomic(Path.Combine(Store.Data, "weather-refresh.flag"), DateTime.UtcNow.ToString("o"));
        Publish();
    }

    static string Get(string url)
    {
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        var q = (HttpWebRequest)WebRequest.Create(url);
        q.UserAgent = "StardewUI/0.3 (personal desktop)";
        q.Timeout = 12000;
        q.ReadWriteTimeout = 12000;
        using (var r = q.GetResponse())
        using (var sr = new StreamReader(r.GetResponseStream(), Encoding.UTF8))
            return sr.ReadToEnd();
    }

    static Place[] SearchOne(string term)
    {
        var d = Json.Deserialize<Dictionary<string, object>>(Get("https://geocoding-api.open-meteo.com/v1/search?name=" + Uri.EscapeDataString(term) + "&count=10&language=zh&format=json"));
        return d.ContainsKey("results") ? Json.Deserialize<Place[]>(Json.Serialize(d["results"])) : new Place[0];
    }

    public static Place[] Search(string term)
    {
        var terms = new List<string>
        {
            term
        };
        if (term.Length >= 2 && term.Length <= 6 && term.All(c => c >= 0x4e00 && c <= 0x9fff) && !"市区县镇国".Contains(term[term.Length - 1]))
            terms.Add(term + "市");
        var found = new List<Place>();
        Exception last = null;
        foreach (var q in terms)
        {
            try
            {
                found.AddRange(SearchOne(q));
            }
            catch (Exception ex)
            {
                last = ex;
            }
        }

        if (found.Count == 0 && last != null)
            throw last;
        return found.GroupBy(p => p.id > 0 ? p.id.ToString() : p.latitude + "," + p.longitude).Select(g => g.First()).OrderByDescending(p => p.name == term + "市").ThenByDescending(p => p.population).Take(30).ToArray();
    }

    public static int Season(int month, bool south)
    {
        int s = month >= 3 && month <= 5 ? 0 : month >= 6 && month <= 8 ? 1 : month >= 9 && month <= 11 ? 2 : 3;
        return south ? (s + 2) % 4 : s;
    }

    public static string Icon(int c)
    {
        if (c == 0)
            return "sunny";
        if (c <= 3)
            return "cloudy";
        if (c == 45 || c == 48)
            return "fog";
        if (c >= 95)
            return "storm";
        if (c == 71 || c == 73 || c == 75 || c == 77 || c == 85 || c == 86)
            return "snow";
        if (c >= 51 && c <= 82)
            return "rain";
        return "unknown";
    }

    public static string Description(int c)
    {
        switch (Icon(c))
        {
            case "sunny":
                return "晴";
            case "cloudy":
                return "多云 / 阴";
            case "fog":
                return "雾";
            case "storm":
                return "雷雨";
            case "snow":
                return "降雪";
            case "rain":
                return "降雨";
            default:
                return "天气未知";
        }
    }

    public static void Fetch()
    {
        var settings = Settings();
        if (settings.place == null)
        {
            Publish();
            return;
        }

        var p = settings.place;
        var old = Cache();
        var c = new WeatherCache
        {
            city = p.ToString(),
            latitude = p.latitude,
            longitude = p.longitude
        };
        try
        {
            string url = "https://api.open-meteo.com/v1/forecast?latitude=" + p.latitude.ToString(CultureInfo.InvariantCulture) + "&longitude=" + p.longitude.ToString(CultureInfo.InvariantCulture) + "&current=temperature_2m,weather_code,is_day&timezone=auto&forecast_days=1";
            var root = Json.Deserialize<Dictionary<string, object>>(Get(url));
            var current = (Dictionary<string, object>)root["current"];
            foreach (string field in new[]
            {
                "temperature_2m",
                "weather_code",
                "is_day"
            }

            )
                if (!current.ContainsKey(field) || current[field] == null)
                    throw new InvalidDataException("Weather data is missing a current value.");
            c.temperature = Convert.ToDouble(current["temperature_2m"]);
            c.code = Convert.ToInt32(current["weather_code"]);
            c.isDay = Convert.ToInt32(current["is_day"]);
            c.successUtc = TaskClock.Now;
        }
        catch (Exception ex)
        {
            if (Math.Abs(old.latitude - p.latitude) < 0.00001 && Math.Abs(old.longitude - p.longitude) < 0.00001)
                c = old;
            c.error = "联网失败，稍后重试";
            Store.Log(new Exception("Weather request: " + ex.Message));
        }

        // Do not publish an old city's response after the user changes their selection.
        var latest = Settings();
        if (latest.place == null || latest.place.latitude != p.latitude || latest.place.longitude != p.longitude)
            return;
        Store.Atomic(Path.Combine(Store.Data, "weather-cache.json"), Json.Serialize(c));
        Publish();
    }

    public static void Publish()
    {
        var s = Settings();
        var c = Cache();
        bool south = s.hemisphere == "south" || (s.hemisphere == "auto" && s.place != null && s.place.latitude < 0);
        int season = Season(DateTime.Now.Month, south);
        string icon = "unknown", info = "未设置天气城市。点击天气图标选择城市。";
        if (s.place != null)
        {
            info = s.place.ToString() + "\n天气尚未更新";
            if (c.successUtc > 0 && Math.Abs(c.latitude - s.place.latitude) < 0.00001 && Math.Abs(c.longitude - s.place.longitude) < 0.00001)
            {
                icon = Icon(c.code);
                var at = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(c.successUtc).ToLocalTime();
                info = s.place.ToString() + "\n" + Description(c.code) + " " + c.temperature.ToString("0.#", CultureInfo.InvariantCulture) + " °C" + (c.isDay == 1 ? " · 白天" : " · 夜间") + "\n更新 " + at.ToString("MM-dd HH:mm") + (String.IsNullOrEmpty(c.error) && TaskClock.Now - c.successUtc < 1800 ? "" : " · 离线 / 旧缓存");
            }
            else if (!String.IsNullOrEmpty(c.error))
                info += "\n" + c.error;
        }

        info += "\n来源 Open-Meteo，模型估算当前天气。";
        string seasonInfo = (south ? "南半球" : "北半球") + "日历季节：" + new[]
        {
            "春",
            "夏",
            "秋",
            "冬"
        }[season] + "\n按月份划分，不因单次降雨/降雪改变季节。";
        Store.Atomic(Path.Combine(Store.Data, "weather.tsv"), icon + "\n" + Store.Hex(info) + "\n" + season + "\n" + Store.Hex(seasonInfo));
    }
}
