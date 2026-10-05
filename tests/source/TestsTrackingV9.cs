// End-to-end lookup tests only touch this run's isolated directory.
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using System.Web.Script.Serialization;

static class TestsTracking9
{
    static void Check(bool ok, string message)
    {
        if (!ok)
            throw new Exception("Tracking regression: " + message);
    }

    public static void Run()
    {
        string original = Store.Data;
        string test = Path.Combine(Store.Root, "tests", "results", "tracking-v09-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
        Directory.CreateDirectory(test);
        Store.Data = Path.Combine(test, "data");
        Directory.CreateDirectory(Store.Data);
        Directory.CreateDirectory(Path.Combine(Store.Data, "icons"));
        var passed = new System.Collections.Generic.List<string>();
        try
        {
            Store.Update(v => v.tasks.Add(new TaskItem { id = "kept", text = "保留任务", mode = "countdown", remaining = 123, minutes = 25 }));
            string a = Path.Combine(test, "文件.txt");
            File.WriteAllText(a, "isolated text fixture");
            Store.Put(0, a);
            Check(Store.Load().slots[0].identity != null, "identity enrollment");
            string b = Path.Combine(test, "改名后的文件.txt");
            File.Move(a, b);
            Check(SlotTracking9.Resolve(0) == b && Store.Load().slots[0].path == b, "file rename updates path");
            passed.Add("file rename");
            string folder = Path.Combine(test, "folder");
            Directory.CreateDirectory(folder);
            Store.Put(1, folder);
            string renamed = Path.Combine(test, "moved folder");
            Directory.Move(folder, renamed);
            Check(SlotTracking9.Resolve(1) == renamed, "directory rename");
            passed.Add("directory rename");
            string nested = Path.Combine(renamed, "nested.txt");
            File.WriteAllText(nested, "nested fixture");
            Store.Put(2, nested);
            string moved = Path.Combine(test, "parent moved");
            Directory.Move(renamed, moved);
            Check(SlotTracking9.Resolve(1) == moved && SlotTracking9.Resolve(2) == Path.Combine(moved, "nested.txt"), "renamed ancestor");
            passed.Add("parent folder move including child references");
            string exe = Path.Combine(test, "fixture-program.exe");
            File.Copy(Store.Exe, exe);
            Store.Put(3, exe);
            string relocatedExe = Path.Combine(moved, "moved-program.exe");
            File.Move(exe, relocatedExe);
            Check(SlotTracking9.Resolve(3) == relocatedExe, "EXE path relocation");
            passed.Add("program executable move, without launching");
            string target = Path.Combine(test, "swap-source.txt");
            File.WriteAllText(target, "true original");
            Store.Put(4, target);
            string targetMoved = Path.Combine(moved, "original.txt");
            File.Move(target, targetMoved);
            File.WriteAllText(target, "unrelated replacement");
            Check(SlotTracking9.Resolve(4) == targetMoved, "do not switch to unrelated old-path file");
            passed.Add("original identity preferred over same-name replacement");
            string deleted = Path.Combine(test, "deleted.txt");
            File.WriteAllText(deleted, "delete fixture");
            Store.Put(5, deleted);
            File.Delete(deleted);
            Check(SlotTracking9.Resolve(5) == null, "deleted target remains missing");
            passed.Add("deleted file is not guessed");
            string recycleSource = Path.Combine(test, "recycle-fixture.txt");
            File.WriteAllText(recycleSource, "recycle fixture");
            Store.Put(6, recycleSource);
            string recycleDir = Path.Combine(test, "$Recycle.Bin", "fixture");
            Directory.CreateDirectory(recycleDir);
            File.Move(recycleSource, Path.Combine(recycleDir, "hidden.txt"));
            Check(SlotTracking9.Resolve(6) == null, "recycle bin target refused");
            passed.Add("no launching targets from recycle bin");
            Store.Update(v =>
            {
                v.slots[7] = new SlotItem
                {
                    path = Path.Combine(test, "legacy-missing.txt"),
                    name = "旧入口"
                };
                v.slots[8] = new SlotItem
                {
                    path = b,
                    name = "保留自定义名称"
                };
            });
            SlotTracking9.EnrollExisting();
            Check(SlotTracking9.Resolve(7) == null && Store.Load().slots[8].identity != null, "legacy upgrade");
            Check(Store.Load().slots[8].name == "保留自定义名称", "custom label retained");
            passed.Add("legacy entries enroll only when original still exists");
            string afterRestart = Path.Combine(moved, "after restart.txt");
            File.Move(b, afterRestart);
            string tools = Path.Combine(test, "Tools");
            Directory.CreateDirectory(tools);
            string helper = Path.Combine(tools, "StardewUI.exe");
            File.Copy(Store.Exe, helper);
            File.WriteAllText(Path.Combine(tools, "project.txt"), test, new UTF8Encoding(false));
            using (var child = Process.Start(new ProcessStartInfo(helper, "--selftest-resolve 1") { UseShellExecute = false, CreateNoWindow = true }))
            {
                if (!child.WaitForExit(10000))
                    throw new Exception("Isolated resolver did not finish in 10 seconds.");
                Check(child.ExitCode == 0, "new process exit status");
            }

            Check(File.ReadAllText(Path.Combine(Store.Data, "resolve-result.txt"), Encoding.UTF8) == afterRestart, "persistent identity resolves in a fresh process");
            passed.Add("persistent lookup after helper restart");
            var task = Store.Load().tasks.Single();
            Check(task.id == "kept" && task.remaining == 123 && !task.done, "task data untouched");
            string programRoot = Path.Combine(test, "Programs");
            Directory.CreateDirectory(Path.Combine(programRoot, "Group"));
            File.WriteAllText(Path.Combine(programRoot, "Group", "sample.lnk"), "metadata fixture only");
            File.WriteAllText(Path.Combine(programRoot, "ignore.txt"), "not an entry");
            var entries = StartMenu9.Enumerate(programRoot);
            Check(entries.Count == 1 && entries[0].name == "sample", "Start-menu filesystem enumeration");
            passed.Add("Start-menu shortcut picker file filtering");
            File.WriteAllText(Path.Combine(test, "PASS.json"), new JavaScriptSerializer().Serialize(new { tests = passed, realUserDataTouched = false, programsLaunched = false, virtualStartMenuDropTested = false }), Encoding.UTF8);
            File.WriteAllText(Path.Combine(Store.Root, "docs", "latest-tracking-v09.txt"), test, Encoding.UTF8);
        }
        finally
        {
            Store.Data = original;
        }
    }
}
