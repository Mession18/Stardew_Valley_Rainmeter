// Local desktop helper for StardewUI. Built on this PC; no network or global keys.
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Threading;
using System.Web.Script.Serialization;

static class Native
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr FindWindow(string kind, string title);
    [DllImport("user32.dll")]
    static extern bool ShowWindow(IntPtr hwnd, int command);
    [DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32.dll")]
    static extern IntPtr GetLastActivePopup(IntPtr hwnd);
    public static void FocusNamedWindow(string title)
    {
        var h = FindWindow(null, title);
        if (h == IntPtr.Zero)
            return;
        var popup = GetLastActivePopup(h);
        if (popup != IntPtr.Zero)
            h = popup;
        ShowWindow(h, 9);
        SetForegroundWindow(h);
    }

    public static void FocusJournal()
    {
        FocusNamedWindow("StardewUI - 任务日志");
    }

    [DllImport("user32.dll")]
    public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")]
    static extern bool DestroyIcon(IntPtr h);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr SHGetFileInfo(string p, uint attr, out SHFILEINFO info, uint size, uint flags);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct SHFILEINFO
    {
        public IntPtr hIcon;
        public int iIcon;
        public uint attrs;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string display;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
        public string type;
    }

    public static Bitmap IconFor(string p)
    {
        SHFILEINFO info;
        var r = SHGetFileInfo(p, 0, out info, (uint)Marshal.SizeOf(typeof(SHFILEINFO)), 0x100);
        if (r != IntPtr.Zero && info.hIcon != IntPtr.Zero)
        {
            try
            {
                using (var icon = Icon.FromHandle(info.hIcon))
                    return icon.ToBitmap();
            }
            finally
            {
                DestroyIcon(info.hIcon);
            }
        }

        return SystemIcons.Application.ToBitmap();
    }

    [DllImport("user32.dll")]
    public static extern bool ReleaseCapture();
    [DllImport("user32.dll")]
    public static extern IntPtr SendMessage(IntPtr hwnd, uint msg, IntPtr wp, IntPtr lp);
}
