using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using CosineKitty;

static class TestsV7
{
    static void Check(bool value, string message)
    {
        if (!value)
            throw new Exception("V07 test: " + message);
    }

    static string Normalized(string text)
    {
        return text.Replace("\r", "").Replace("\n", "").Replace("\t", "    ");
    }

    public static void Run()
    {
        string dir = Path.Combine(Store.Root, "tests", "results", "v07-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
        Directory.CreateDirectory(dir);
        var records = new List<object>();
        var cases = new[]
        {
            "喝水时间到了。",
            String.Concat(Enumerable.Repeat("整理项目文件并检查所有任务的截止时间。", 25)) + "\n倒计时结束。",
            new string ('W', 400) + "\n这里是最后一行。",
            String.Concat(Enumerable.Repeat("长任务说明，内容需要完整保留。\n", 100)),
            "符号 & 字符 [!Quit] #变量# \"引号\" 😀 e\u0301\n下一行"
        };
        var areas = new[]
        {
            new Rectangle(0, 0, 1920, 1080),
            new Rectangle(0, 0, 1366, 768),
            new Rectangle(0, 0, 800, 600),
            new Rectangle(-1920, 0, 1920, 1080),
            new Rectangle(0, 0, 400, 300)
        };
        int index = 0;
        foreach (var area in areas)
            foreach (string text in cases)
            {
                using (var toast = new ReminderToast(text, area))
                {
                    toast.Show();
                    Application.DoEvents();
                    Check(toast.FitsWorkingArea, "popup inside screen work area");
                    Check(toast.Body.AllLinesFit(), "every wrapped line fits horizontally");
                    Check(toast.Body.RecoveredText == Normalized(text), "no characters removed or ellipsized");
                    Check(toast.Body.Bottom + 26 < toast.Controls.OfType<PixelButton>().Single().Top, "body and footer remain separate");
                    foreach (Control control in toast.Controls)
                        Check(toast.ClientRectangle.Contains(control.Bounds), "child stays inside popup");
                    if (toast.RequiresScrolling)
                    {
                        toast.Body.ScrollTo(int.MaxValue);
                        Check(toast.Body.FirstLine + toast.Body.VisibleLines >= toast.Body.LineCount, "last line remains reachable");
                        toast.Body.ScrollTo(0);
                    }

                    if (index < 5 || area.Width == 400)
                        using (var bitmap = new Bitmap(toast.Width, toast.Height))
                        {
                            toast.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
                            bitmap.Save(Path.Combine(dir, "toast-" + index + ".png"));
                        }

                    records.Add(new { kind = "toast", index, width = toast.Width, height = toast.Height, lines = toast.Body.LineCount, scroll = toast.RequiresScrolling, characters = text.Length });
                    toast.Close();
                }

                index++;
            }

        var start = new AstroTime(new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc));
        foreach (int target in new[]
        {
            0,
            90,
            180,
            270
        }

        )
        {
            var at = Astronomy.SearchMoonPhase(target, start, 40);
            Check(at != null, "phase crossing is found");
            var moon = MoonV7.Calculate(at.ToUtcDateTime(), false);
            double delta = Math.Abs((moon.phaseDegrees - target + 540) % 360 - 180);
            Check(delta < 0.01, "UTC astronomical phase angle");
            Check(moon.imageIndex == target * 64 / 360, "new / quarters / full select correct image");
            if (target == 0)
                Check(moon.illuminatedFraction < 0.005, "new moon mostly unlit");
            if (target == 180)
                Check(moon.illuminatedFraction > 0.995, "full moon mostly lit");
            if (target == 90 || target == 270)
                Check(Math.Abs(moon.illuminatedFraction - .5) < .02, "quarter moon approximately half lit");
            var south = MoonV7.Calculate(at.ToUtcDateTime(), true);
            Check(south.imageIndex == moon.imageIndex && south.hemisphere == "s", "hemisphere changes diagram orientation, not time/phase");
            records.Add(moon);
        }

        File.WriteAllText(Path.Combine(dir, "PASS.json"), new JavaScriptSerializer().Serialize(records));
        File.WriteAllText(Path.Combine(Store.Root, "docs", "latest-v07-tests.txt"), dir);
    }
}
