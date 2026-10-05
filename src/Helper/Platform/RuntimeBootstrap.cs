// A distributable skin must not depend on the developer's project directory.
using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Web.Script.Serialization;
using System.Collections.Generic;

static class RuntimeBootstrap
{
    public const string PortableMarker = "@skin-data";
    public static string ResolveRoot(string config)
    {
        string value = File.Exists(config) ? File.ReadAllText(config, Encoding.UTF8).Trim() : PortableMarker;
        if (value != PortableMarker)
        {
            if (!Path.IsPathRooted(value))
                throw new InvalidDataException("开发配置需要绝对项目路径。");
            return Path.GetFullPath(value);
        }

        string resources = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(config), ".."));
        string skin = Directory.GetParent(resources).FullName;
        string owner = Path.Combine(skin, ".stardewui-owner.json");
        // Upgrade of a locally deployed development copy: keep its existing store.
        if (File.Exists(owner))
        {
            var record = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(File.ReadAllText(owner, Encoding.UTF8));
            object existing;
            if (record != null && record.TryGetValue("project", out existing))
            {
                string root = existing as string;
                if (!String.IsNullOrWhiteSpace(root) && Path.IsPathRooted(root) && File.Exists(Path.Combine(root, "data", "desktop.json")))
                    return Path.GetFullPath(root);
            }
        }

        return Path.Combine(resources, "UserData");
    }

    public static void InitializePackage(string rainmeter)
    {
        if (!Environment.Is64BitProcess)
            throw new PlatformNotSupportedException("请使用64位Rainmeter。");
        rainmeter = Path.GetFullPath(rainmeter);
        if (!File.Exists(rainmeter) || !Path.GetFileName(rainmeter).Equals("Rainmeter.exe", StringComparison.OrdinalIgnoreCase))
            throw new FileNotFoundException("找不到Rainmeter安装程序目录。", rainmeter);
        string resources = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ".."));
        string file = Path.Combine(Store.Data, "desktop.json");
        if (!File.Exists(file))
            Store.Update(v =>
            {
            });
        else
            Store.Sync(Store.Load());
        DesktopCalendar.Initialize();
        ModuleSettings.Initialize();
        // This file is generated locally. The release archive contains only relative placeholders.
        string root = Store.Root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        string data = Store.Data.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        File.WriteAllText(Path.Combine(resources, "Project.inc"), "[Variables]\r\nProjectRoot=" + root + "\r\nDataPath=" + data + "\r\nClockPixel=4\r\n", Encoding.Unicode);
        File.WriteAllText(Path.Combine(Store.Root, "rainmeter-path.txt"), rainmeter, new UTF8Encoding(false));
        foreach (string module in new[]
        {
            "Clock",
            "Hotbar",
            "Vitals",
            "Calendar",
            "Agenda"
        }

        )
        {
            Bang(rainmeter, "!ActivateConfig \"StardewUI\\" + module + "\" \"" + module + ".ini\"");
            Bang(rainmeter, "!Refresh \"StardewUI\\" + module + "\"");
        }

        ModuleSettings.EnableInitialMovement();
        Bang(rainmeter, "!DeactivateConfig \"StardewUI\\Setup\"");
    }

    static void Bang(string exe, string arguments)
    {
        using (var process = Process.Start(new ProcessStartInfo(exe, arguments) { UseShellExecute = false, CreateNoWindow = true }))
            if (!process.WaitForExit(10000))
                throw new IOException("Rainmeter初始化超时，请重新加载Setup皮肤。");
    }

    public static string RainmeterPath()
    {
        string saved = Path.Combine(Store.Root, "rainmeter-path.txt");
        if (File.Exists(saved))
        {
            string value = File.ReadAllText(saved, Encoding.UTF8).Trim();
            if (File.Exists(value) && Path.GetFileName(value).Equals("Rainmeter.exe", StringComparison.OrdinalIgnoreCase))
                return value;
        }

        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Rainmeter", "Rainmeter.exe");
    }
}
