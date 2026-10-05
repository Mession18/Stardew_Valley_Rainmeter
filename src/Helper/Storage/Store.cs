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

static class Store
{
    public static string Root, Data, Images, Exe;
    static JavaScriptSerializer json = new JavaScriptSerializer
    {
        MaxJsonLength = 16777216
    };
    public static string Hex(string s)
    {
        return BitConverter.ToString(Encoding.UTF8.GetBytes(s ?? "")).Replace("-", "");
    }

    public static string Hash(string s)
    {
        using (var h = SHA256.Create())
            return BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(s))).Replace("-", "").Substring(0, 20);
    }

    public static void Init(string root)
    {
        Root = root;
        Data = Path.Combine(root, "data");
        Images = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "Images");
        Exe = Application.ExecutablePath;
        Directory.CreateDirectory(Data);
        Directory.CreateDirectory(Path.Combine(Data, "icons"));
        Directory.CreateDirectory(Path.Combine(Data, "inbox"));
    }

    public static void Atomic(string path, string value)
    {
        string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        File.WriteAllText(temp, value, new UTF8Encoding(false));
        if (File.Exists(path))
            File.Replace(temp, path, path + ".bak", true);
        else
            File.Move(temp, path);
    }

    // State is replaced atomically; readers must allow that replacement to finish.
    static string ReadStateText(string path)
    {
        for (int attempt = 0;; attempt++)
        {
            try
            {
                using (var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var reader = new StreamReader(file, Encoding.UTF8, true))
                    return reader.ReadToEnd();
            }
            catch (IOException ex)
            {
                int code = ex.HResult & 65535;
                if ((code != 32 && code != 33) || attempt >= 7)
                    throw;
                Thread.Sleep(20 * (attempt + 1));
            }
        }
    }

    public static DesktopState Load()
    {
        string p = Path.Combine(Data, "desktop.json");
        if (!File.Exists(p))
            return new DesktopState();
        var v = json.Deserialize<DesktopState>(ReadStateText(p));
        if (v == null || v.tasks == null || v.slots == null || v.slots.Length != 12)
            throw new InvalidDataException("任务数据格式异常；未覆盖数据，请检查 data/desktop.json.bak。");
        if (v.version < 4)
            foreach (var task in v.tasks)
                if (task.expired && task.notified && !task.done)
                    task.alertPending = true;
        TaskClock.Migrate(v);
        Hotbar11.Normalize(v);
        Recurrence15.Normalize(v);
        return v;
    }

    public static void Update(Action<DesktopState> change)
    {
        using (var m = new Mutex(false, "Local\\StardewUI-data-" + Hash(Data)))
        {
            bool owns = false;
            try
            {
                try
                {
                    owns = m.WaitOne(5000);
                }
                catch (AbandonedMutexException)
                {
                    owns = true;
                }

                if (!owns)
                    throw new IOException("数据正忙，请稍后再试。");
                var v = Load();
                change(v);
                Atomic(Path.Combine(Data, "desktop.json"), json.Serialize(v));
                Sync(v);
            }
            finally
            {
                if (owns)
                    m.ReleaseMutex();
            }
        }
    }

    public static void Sync(DesktopState v)
    {
        Hotbar11.Publish(v);
        Atomic(Path.Combine(Data, "tasks-count.txt"), v.tasks.Count(x => !x.done).ToString());
        AlertState.Publish(v);
    }

    public static bool Exists(string path)
    {
        return File.Exists(path) || Directory.Exists(path);
    }

    public static string Normalize(string p)
    {
        if (String.IsNullOrWhiteSpace(p))
            throw new ArgumentException("请选择文件。");
        p = Path.GetFullPath(p);
        if (!Exists(p))
            throw new FileNotFoundException("路径不存在：" + p);
        return p;
    }

    public static void Put(int i, string path)
    {
        var item = SlotTracking9.Create(path);
        Update(v =>
        {
            var old = Hotbar11.At(v, i);
            item.customIcon = old == null ? null : old.customIcon;
            Hotbar11.Set(v, i, item);
        });
    }

    public static void Launch(int i)
    {
        if (Hotbar11.At(Load(), i) == null)
            return;
        string path = SlotTracking9.Resolve(i);
        if (path == null)
        {
            MessageBox.Show("无法确认原文件的新位置。请右键此格，使用修改文件 / 程序重新指定一次。\n\n已被删除的文件、没有提前记录身份的旧入口，以及部分跨磁盘移动，不能自动找回。", "StardewUI", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var p = new ProcessStartInfo
        {
            FileName = path,
            UseShellExecute = true
        };
        if (File.Exists(path))
            p.WorkingDirectory = Path.GetDirectoryName(path);
        Process.Start(p);
    }

    public static void Pick(int i)
    {
        using (var d = new OpenFileDialog
        {
            Title = "为第 " + (i / 12 + 1) + " 排第 " + (i % 12 + 1) + " 格选择程序、快捷方式或文件",
            Filter = "所有文件 (*.*)|*.*",
            CheckFileExists = true,
            DereferenceLinks = false,
            Multiselect = false
        }

        )
        {
            if (d.ShowDialog() == DialogResult.OK)
                Put(i, d.FileName);
        }
    }

    public static void Drop(int i, string[] paths)
    {
        Hotbar11.Check(i);
        paths = paths.Where(Exists).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (paths.Length == 0)
            return;
        var state = Load();
        if (paths.Length == 1)
        {
            if (Hotbar11.At(state, i) != null && MessageBox.Show("替换第 " + (i / 12 + 1) + " 排第 " + (i % 12 + 1) + " 格的入口？原文件不会被删除。", "物品栏", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            Put(i, paths[0]);
            return;
        }

        int end = i / 12 * 12 + 12;
        int free = Enumerable.Range(i, end - i).Count(n => Hotbar11.At(state, n) == null);
        if (free < paths.Length)
        {
            MessageBox.Show("本排从此格到末尾只有 " + free + " 个空位；本次未添加，请分批拖入。", "物品栏");
            return;
        }

        var entries = paths.Select(SlotTracking9.Create).ToArray();
        Update(v =>
        {
            var indices = Enumerable.Range(i, end - i).Where(n => Hotbar11.At(v, n) == null).ToArray();
            if (indices.Length < entries.Length)
                throw new IOException("空位已改变，请重试。");
            for (int k = 0; k < entries.Length; k++)
                Hotbar11.Set(v, indices[k], entries[k]);
        });
    }

    public static void Log(Exception ex)
    {
        Directory.CreateDirectory(Path.Combine(Root, "logs"));
        File.AppendAllText(Path.Combine(Root, "logs", "helper.log"), DateTime.Now + " " + ex + "\n");
    }
}
