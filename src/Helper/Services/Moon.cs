// Lunar phase calculations stay on this PC; no location or task data leaves it.
using System;
using System.IO;
using System.Globalization;
using System.Web.Script.Serialization;
using CosineKitty;

public class MoonSnapshot
{
    public string utc, hemisphere;
    public double phaseDegrees, illuminatedFraction;
    public int imageIndex;
}

static class MoonV7
{
    public static MoonSnapshot Calculate(DateTime utc, bool south)
    {
        var time = new AstroTime(utc.ToUniversalTime());
        double phase = Astronomy.MoonPhase(time);
        var light = Astronomy.Illumination(Body.Moon, time);
        return new MoonSnapshot
        {
            utc = utc.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture),
            phaseDegrees = phase,
            illuminatedFraction = light.phase_fraction,
            imageIndex = ((int)Math.Floor(phase / 360.0 * 64 + 0.5)) % 64,
            hemisphere = south ? "s" : "n"
        };
    }

    public static void Publish()
    {
        var settings = Weather.Settings();
        bool south = settings.place != null && settings.place.latitude < 0;
        var value = Calculate(DateTime.UtcNow, south);
        string text = value.imageIndex.ToString(CultureInfo.InvariantCulture) + "\n" + value.hemisphere;
        string path = Path.Combine(Store.Data, "moon.tsv");
        if (!File.Exists(path) || File.ReadAllText(path) != text)
            Store.Atomic(path, text);
        Store.Atomic(Path.Combine(Store.Data, "moon-state.json"), new JavaScriptSerializer().Serialize(value));
    }
}
