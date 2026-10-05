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

static class ClockWindow
{
    delegate bool EnumProc(IntPtr hwnd, IntPtr data);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool EnumWindows(EnumProc proc, IntPtr data);
    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    static extern int GetClassName(IntPtr hwnd, System.Text.StringBuilder text, int max);
    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    static extern int GetWindowText(IntPtr hwnd, System.Text.StringBuilder text, int max);
    public static bool Exists()
    {
        bool found = false;
        EnumWindows((h, l) =>
        {
            var kind = new System.Text.StringBuilder(80);
            GetClassName(h, kind, 80);
            if (kind.ToString() == "RainmeterMeterWindow")
            {
                var title = new System.Text.StringBuilder(600);
                GetWindowText(h, title, 600);
                if (new[]
                {
                    @"\StardewUI\Clock\Clock.ini",
                    @"\StardewUI\Calendar\Calendar.ini",
                    @"\StardewUI\Agenda\Agenda.ini"
                }.Any(suffix => title.ToString().EndsWith(suffix, StringComparison.OrdinalIgnoreCase)))
                    found = true;
            }

            return !found;
        }, IntPtr.Zero);
        return found;
    }
}
