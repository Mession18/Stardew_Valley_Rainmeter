using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Collections.Generic;
using System.Web.Script.Serialization;

static class TestsV3
{
    public static void Network()
    {
        string old = Store.Data;
        string test = Path.Combine(Store.Root, "tests", "results", "weather-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
        Directory.CreateDirectory(test);
        Store.Data = test;
        try
        {
            var places = Weather.Search("Berlin");
            if (places.Length == 0)
                throw new Exception("geocoding network");
            Weather.Save(new WeatherSettings { place = places[0] });
            Weather.Fetch();
            var c = Weather.Cache();
            if (c.successUtc <= 0)
                throw new Exception("weather network");
            File.WriteAllText(Path.Combine(test, "PASS.txt"), "PASS: Open-Meteo city lookup and current weather fetch; isolated Berlin fixture, never used as user's city.");
        }
        finally
        {
            Store.Data = old;
        }
    }
}
