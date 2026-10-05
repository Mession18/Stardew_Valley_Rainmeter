// Only manages this skin's two optional modules. Hiding keeps an embedded draft alive.
using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

static class DesktopPanels
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr FindWindow(string type, string title);
    [DllImport("user32.dll")]
    public static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")]
    public static extern bool IsWindowVisible(IntPtr h);
    public static string SkinRoot
    {
        get
        {
            return Path.GetFullPath(Path.Combine(Store.Images, "..", ".."));
        }
    }

    public static IntPtr Find(string module)
    {
        Check(module);
        return FindWindow("RainmeterMeterWindow", TargetFile(module));
    }

    static string TargetFile(string module)
    {
        // Test maps exist only in isolated fixture projects, never in the release package.
        string map = Path.Combine(Store.Root, "desktop-panel-test-map.json");
        if (File.Exists(map))
        {
            var entries = new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<System.Collections.Generic.Dictionary<string, string>>(File.ReadAllText(map));
            string target;
            if (entries == null || !entries.TryGetValue(module, out target))
                throw new InvalidDataException("Missing isolated panel mapping.");
            target = Path.GetFullPath(target);
            string marker = Path.Combine(Path.GetDirectoryName(target), ".test-owner");
            if (!File.Exists(marker) || Path.GetFullPath(File.ReadAllText(marker).Trim()) != Path.GetFullPath(Store.Root))
                throw new InvalidDataException("Test panel ownership mismatch.");
            return target;
        }

        return Path.Combine(SkinRoot, module, module + ".ini");
    }

    static string Configuration(string module)
    {
        return "StardewUI\\" + new DirectoryInfo(Path.GetDirectoryName(TargetFile(module))).Name;
    }

    public static string ConfigName(string module)
    {
        Check(module);
        return Configuration(module);
    }

    static void Check(string module)
    {
        if (!ModuleSettings.Names.Contains(module))
            throw new ArgumentException("Unknown desktop panel.");
    }

    public static void Bang(string args)
    {
        using (var p = Process.Start(new ProcessStartInfo(RuntimeBootstrap.RainmeterPath(), args) { UseShellExecute = false, CreateNoWindow = true }))
            if (!p.WaitForExit(5000))
                throw new IOException("Rainmeter面板响应超时。");
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Rect
    {
        public int L, T, R, B;
    }

    [DllImport("user32.dll")]
    static extern bool GetWindowRect(IntPtr h, out Rect r);
    [DllImport("user32.dll")]
    static extern bool SetWindowPos(IntPtr h, IntPtr order, int x, int y, int w, int height, uint flags);
    static void AvoidClockHeaderOverlap(IntPtr panel)
    {
        var clock = Find("Clock");
        if (clock == IntPtr.Zero || !ModuleSettings.IsMovable("Agenda"))
            return;
        Rect a, c;
        GetWindowRect(panel, out a);
        GetWindowRect(clock, out c);
        var header = System.Drawing.Rectangle.FromLTRB(a.L, a.T, a.R, a.T + (int)((a.R - a.L) * .13));
        var clockHit = System.Drawing.Rectangle.FromLTRB(c.L, c.T, c.R, c.B);
        if (header.IntersectsWith(clockHit))
        {
            int x = a.L, y = c.B + 12;
            var area = System.Windows.Forms.Screen.FromHandle(panel).WorkingArea;
            if (y + a.B - a.T > area.Bottom)
            {
                x = c.L - (a.R - a.L) - 12;
                y = Math.Max(area.Top, c.T);
            }

            x = Math.Max(area.Left, Math.Min(x, area.Right - (a.R - a.L)));
            SetWindowPos(panel, IntPtr.Zero, x, y, 0, 0, 0x15);
        }
    }

    public static IntPtr Show(string module)
    {
        Check(module);
        DesktopCalendar.Change(v =>
        {
            if (module == "Calendar")
                v.calendarVisible = true;
            else
                v.agendaVisible = true;
        });
        var h = Find(module);
        if (h == IntPtr.Zero)
        {
            Bang("!ActivateConfig \"" + Configuration(module) + "\" \"" + Path.GetFileName(TargetFile(module)) + "\"");
            var clock = Stopwatch.StartNew();
            while ((h = Find(module)) == IntPtr.Zero && clock.ElapsedMilliseconds < 3500)
                Thread.Sleep(35);
        }

        if (h == IntPtr.Zero)
            throw new InvalidOperationException("请先加载StardewUI的" + module + "模块。");
        Bang("!Show \"" + Configuration(module) + "\"");
        if (module == "Agenda")
            AvoidClockHeaderOverlap(h);
        return h;
    }

    public static void Toggle(string module)
    {
        Check(module);
        var h = Find(module);
        if (h != IntPtr.Zero && IsWindowVisible(h))
        {
            DesktopCalendar.Change(v =>
            {
                if (module == "Calendar")
                    v.calendarVisible = false;
                else
                    v.agendaVisible = false;
            });
            Bang("!Hide \"" + Configuration(module) + "\"");
        }
        else
        {
            Show(module);
            if (module == "Agenda")
                AlertState.Acknowledge();
        }
    }

    public static void Restore(string module)
    {
        Check(module);
        var v = DesktopCalendar.Load();
        bool visible = module == "Calendar" ? v.calendarVisible : v.agendaVisible;
        Bang((visible ? "!Show" : "!Hide") + " \"" + Configuration(module) + "\"");
    }
}
