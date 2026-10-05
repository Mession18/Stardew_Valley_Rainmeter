// Per-module proportional scale. Rainmeter owns position and the Draggable setting.
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Globalization;
using System.Collections.Generic;
using System.Threading;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;
using System.Windows.Forms;

static class ModuleSettings
{
    public static readonly string[] Names =
    {
        "Clock",
        "Hotbar",
        "Vitals",
        "Calendar",
        "Agenda"
    };
    public static string FilePath
    {
        get
        {
            return Path.Combine(Store.Data, "module-scales.inc");
        }
    }

    public static double Default(string name)
    {
        Check(name);
        return name == "Calendar" ? 1.5 : 1.0;
    }

    static void Check(string name)
    {
        if (!Names.Contains(name))
            throw new ArgumentException("未知桌面模块。");
    }

    public static Dictionary<string, double> Read()
    {
        var result = Names.ToDictionary(n => n, n => Default(n));
        if (!File.Exists(FilePath))
            return result;
        using (var f = new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        using (var r = new StreamReader(f, Encoding.Unicode, true))
        {
            string line;
            while ((line = r.ReadLine()) != null)
            {
                int pos = line.IndexOf('=');
                if (pos < 0)
                    continue;
                string key = line.Substring(0, pos).Trim();
                if (!key.EndsWith("Scale", StringComparison.Ordinal))
                    continue;
                string module = key.Substring(0, key.Length - 5);
                double value;
                if (Names.Contains(module) && Double.TryParse(line.Substring(pos + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out value) && value >= .5 && value <= 2.5)
                    result[module] = value;
            }
        }

        return result;
    }

    static void Write(Dictionary<string, double> values)
    {
        Directory.CreateDirectory(Store.Data);
        string body = "[Variables]\r\n" + String.Join("\r\n", Names.Select(n => n + "Scale=" + values[n].ToString("0.###", CultureInfo.InvariantCulture))) + "\r\n";
        string pending = FilePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        File.WriteAllText(pending, body, Encoding.Unicode);
        if (File.Exists(FilePath))
            File.Replace(pending, FilePath, FilePath + ".bak", true);
        else
            File.Move(pending, FilePath);
    }

    static void Change(Action<Dictionary<string, double>> action)
    {
        using (var mutex = new Mutex(false, "Local\\StardewUI-module-scale-" + Store.Hash(Store.Data)))
        {
            bool own;
            try
            {
                own = mutex.WaitOne(4000);
            }
            catch (AbandonedMutexException)
            {
                own = true;
            }

            if (!own)
                throw new IOException("模块设置正忙，请重试。");
            try
            {
                var values = Read();
                action(values);
                Write(values);
            }
            finally
            {
                mutex.ReleaseMutex();
            }
        }
    }

    public static void Initialize()
    {
        if (!File.Exists(FilePath))
            Change(v =>
            {
            });
    }

    delegate bool EnumChild(IntPtr hwnd, IntPtr data);
    [DllImport("user32.dll")]
    static extern bool EnumChildWindows(IntPtr parent, EnumChild callback, IntPtr data);
    [DllImport("user32.dll")]
    static extern bool EnumWindows(EnumChild callback, IntPtr data);
    [DllImport("user32.dll")]
    static extern IntPtr GetWindow(IntPtr hwnd, uint cmd);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int GetWindowText(IntPtr hwnd, StringBuilder text, int size);
    public static bool HasEditor(IntPtr parent)
    {
        bool found = false;
        if (parent == IntPtr.Zero)
            return false;
        EnumChildWindows(parent, (h, d) =>
        {
            var text = new StringBuilder(128);
            GetWindowText(h, text, 128);
            if (text.ToString() == "StardewUI - 面板内任务编辑")
                found = true;
            return !found;
        }, IntPtr.Zero);
        if (!found)
            EnumWindows((h, d) =>
            {
                var text = new StringBuilder(128);
                GetWindowText(h, text, 128);
                if (GetWindow(h, 4) == parent && text.ToString() == "StardewUI - 面板内任务编辑")
                    found = true;
                return !found;
            }, IntPtr.Zero);
        return found;
    }

    public static void Set(string name, double value, bool refresh = true)
    {
        Check(name);
        if (Double.IsNaN(value) || Double.IsInfinity(value) || value < .5 || value > 2.5)
            throw new ArgumentException("缩放范围为50%–250%，宽高保持同一比例。");
        Change(v => v[name] = Math.Round(value, 3));
        if (refresh)
            DesktopPanels.Bang("!CommandMeasure ModuleLayout \"Resize(" + value.ToString(CultureInfo.InvariantCulture) + ")\" \"" + DesktopPanels.ConfigName(name) + "\"");
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern uint GetPrivateProfileInt(string section, string key, int fallback, string file);
    public static bool IsMovable(string name)
    {
        Check(name);
        string portable = Path.Combine(Path.GetDirectoryName(RuntimeBootstrap.RainmeterPath()), "Rainmeter.ini");
        string settings = File.Exists(portable) ? portable : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Rainmeter", "Rainmeter.ini");
        return GetPrivateProfileInt(DesktopPanels.ConfigName(name), "Draggable", 1, settings) != 0;
    }

    public static void EnableInitialMovement()
    {
        // Applied once for this feature upgrade. Later Rainmeter user locks remain untouched.
        string flag = Path.Combine(Store.Data, "module-movement-v101.txt");
        if (File.Exists(flag))
            return;
        foreach (string name in Names)
            DesktopPanels.Bang("!Draggable 1 \"" + DesktopPanels.ConfigName(name) + "\"");
        File.WriteAllText(flag, "Initialized movable defaults for 1.0.1; subsequent Rainmeter locks are preserved.", Encoding.UTF8);
    }

    public static bool Run(string[] args)
    {
        if (args.Length == 0 || !args[0].StartsWith("--module-", StringComparison.Ordinal))
            return false;
        if (args[0] == "--module-init")
        {
            Initialize();
            return true;
        }

        if (args[0] == "--module-movement-defaults")
        {
            EnableInitialMovement();
            return true;
        }

        if (args.Length != 3)
            throw new ArgumentException("无效模块设置命令。");
        Check(args[1]);
        double value;
        if (!Double.TryParse(args[2], NumberStyles.Float, CultureInfo.InvariantCulture, out value))
            throw new ArgumentException("无效缩放比例。");
        if (args[0] == "--module-save-scale")
            Set(args[1], value, false);
        else if (args[0] == "--module-scale")
            Set(args[1], value);
        else if (args[0] == "--module-scale-step")
            Set(args[1], Math.Max(.5, Math.Min(2.5, Math.Round(Read()[args[1]] + value, 2))));
        else
            throw new ArgumentException("未知模块设置操作。");
        return true;
    }
}
