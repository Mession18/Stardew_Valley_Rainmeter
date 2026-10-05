// StardewUI v0.3: local task timers, weather settings and compact slot menus.
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Drawing;
using System.Drawing.Text;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;

static class PixelFont
{
    public static string Face = "Microsoft YaHei UI";
    static FontFamily family;
    static PrivateFontCollection fonts = new PrivateFontCollection();
    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
    static extern int AddFontResourceEx(string file, uint flags, IntPtr reserved);
    public static void Load()
    {
        string dir = Path.GetFullPath(Path.Combine(Store.Images, "..", "Fonts"));
        foreach (string file in Directory.Exists(dir) ? Directory.GetFiles(dir, "KNMaiyuan-Regular.ttf") : new string[0])
        {
            AddFontResourceEx(file, 0x10, IntPtr.Zero);
            fonts.AddFontFile(file);
        }

        if (fonts.Families.Length > 0)
        {
            family = fonts.Families[0];
            Face = family.Name;
        }
        else
        {
            // Distribution does not bundle font files. Use an installed face, or
            // Windows' Chinese UI font; pre-rendered clock glyphs are unchanged.
            using (var installed = new InstalledFontCollection())
                if (installed.Families.Any(f => f.Name == "KN Maiyuan"))
                    Face = "KN Maiyuan";
        }
    }

    public static Font Make(float pixels)
    {
        return family != null ? new Font(family, pixels, FontStyle.Regular, GraphicsUnit.Pixel) : new Font(Face, pixels, FontStyle.Regular, GraphicsUnit.Pixel);
    }
}
