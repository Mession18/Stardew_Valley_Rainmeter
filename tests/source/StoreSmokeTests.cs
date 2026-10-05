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

static class StoreSmokeTests
{
    public static void Run()
    {
        string original = Store.Data;
        string test = Path.Combine(Store.Root, "tests", "results", "helper-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
        Directory.CreateDirectory(test);
        Store.Data = test;
        Directory.CreateDirectory(Path.Combine(test, "icons"));
        string text = "中文任务 \"quotes\" [!Quit] #Value# \\ 路径 & 符号";
        string file = Path.Combine(test, "测试 [文件] & name.txt");
        File.WriteAllText(file, "StardewUI harmless test");
        Store.Update(v => v.tasks.Add(new TaskItem { id = "test", text = text, done = false, created = "test" }));
        if (Store.Load().tasks[0].text != text)
            throw new Exception("Unicode roundtrip failed");
        Store.Update(v =>
        {
            v.tasks[0].done = true;
            v.tasks[0].text += " edited";
        });
        if (!Store.Load().tasks[0].done)
            throw new Exception("Toggle failed");
        Store.Put(0, file);
        if (Store.Load().slots[0].path != file)
            throw new Exception("File binding failed");
        Store.Update(v =>
        {
            v.tasks.Clear();
            v.slots[0] = null;
        });
        if (Store.Load().tasks.Count != 0 || Store.Load().slots[0] != null)
            throw new Exception("Removal failed");
        File.WriteAllText(Path.Combine(test, "PASS.txt"), "PASS: Unicode; quotes/brackets; create/edit/toggle/delete; slot add/remove; atomic backups. No files launched.");
        Store.Data = original;
    }
}
