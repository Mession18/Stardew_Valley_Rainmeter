// Application-owned dialogs keep their own proportional zoom and optional position lock.
// Native Windows file/folder pickers remain native and are not altered.
using System;
using System.IO;
using System.Text;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Windows.Forms;
using System.Web.Script.Serialization;

public class DialogModuleState
{
    public double scale = 1;
    public bool locked, positioned;
    public int x, y;
}

static class DialogModules
{
    static string PathName
    {
        get
        {
            return Path.Combine(Store.Data, "dialog-modules.json");
        }
    }

    static Dictionary<string, DialogModuleState> Read()
    {
        if (String.IsNullOrEmpty(Store.Data) || !File.Exists(PathName))
            return new Dictionary<string, DialogModuleState>();
        using (var stream = new FileStream(PathName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        using (var reader = new StreamReader(stream, Encoding.UTF8))
            return new JavaScriptSerializer().Deserialize<Dictionary<string, DialogModuleState>>(reader.ReadToEnd()) ?? new Dictionary<string, DialogModuleState>();
    }

    public static DialogModuleState Load(string key)
    {
        DialogModuleState value;
        if (!Read().TryGetValue(key, out value) || value == null)
            value = new DialogModuleState();
        if (Double.IsNaN(value.scale) || Double.IsInfinity(value.scale) || value.scale < .5 || value.scale > 2.5)
            value.scale = 1;
        return value;
    }

    public static void Save(string key, DialogModuleState state)
    {
        if (String.IsNullOrEmpty(Store.Data))
            return;
        using (var gate = new Mutex(false, "Local\\StardewUI-dialog-layout-" + Store.Hash(Store.Data)))
        {
            bool own;
            try
            {
                own = gate.WaitOne(3000);
            }
            catch (AbandonedMutexException)
            {
                own = true;
            }

            if (!own)
                return;
            try
            {
                var all = Read();
                all[key] = state;
                Store.Atomic(PathName, new JavaScriptSerializer().Serialize(all));
            }
            finally
            {
                gate.ReleaseMutex();
            }
        }
    }

    public static void PlaceOnScreen(Form form, Rectangle? requested = null)
    {
        var area = requested ?? Screen.FromRectangle(form.Bounds).WorkingArea;
        form.Location = new Point(Math.Max(area.Left, Math.Min(form.Left, area.Right - form.Width)), Math.Max(area.Top, Math.Min(form.Top, area.Bottom - form.Height)));
    }
}
