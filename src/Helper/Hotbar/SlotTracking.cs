// Track file references by identity, not a filename search. Never open a guessed match.
using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;

static class SlotTracking9
{
    public static SlotItem Create(string path)
    {
        path = Store.Normalize(path);
        return new SlotItem
        {
            path = path,
            name = Directory.Exists(path) ? new DirectoryInfo(path).Name : Path.GetFileNameWithoutExtension(path),
            entryId = Guid.NewGuid().ToString("N"),
            identity = FileIdentityApi9.Capture(path)
        };
    }

    public static void EnrollExisting()
    {
        var state = Store.Load();
        bool needed = Hotbar11.All(state).Any(s => s != null && (String.IsNullOrEmpty(s.entryId) || (s.identity == null && Store.Exists(s.path))));
        if (!needed)
            return;
        Store.Update(v =>
        {
            foreach (var slot in Hotbar11.All(v))
            {
                if (slot == null)
                    continue;
                if (String.IsNullOrEmpty(slot.entryId))
                    slot.entryId = Guid.NewGuid().ToString("N");
                if (slot.identity == null && Store.Exists(slot.path))
                    slot.identity = FileIdentityApi9.Capture(slot.path);
            }
        });
    }

    public static string Resolve(int index)
    {
        Hotbar11.Check(index);
        var snapshot = Hotbar11.At(Store.Load(), index);
        if (snapshot == null)
            return null;
        string path = null;
        FileIdentity9 atPath = Store.Exists(snapshot.path) ? FileIdentityApi9.Capture(snapshot.path) : null;
        if (Store.Exists(snapshot.path) && !FileIdentityApi9.InRecycleBin(snapshot.path))
        {
            if (snapshot.identity == null || FileIdentityApi9.Same(snapshot.identity, atPath))
                path = snapshot.path;
            else
            {
                // A moved original takes precedence over an unrelated file at its old path.
                path = FileIdentityApi9.Find(snapshot.identity);
                // Editors/installers may atomically replace the file at the unchanged path.
                if (path == null)
                    path = snapshot.path;
            }
        }
        else
            path = FileIdentityApi9.Find(snapshot.identity);
        if (String.IsNullOrEmpty(path) || FileIdentityApi9.InRecycleBin(path) || !Store.Exists(path))
            return null;
        var identity = FileIdentityApi9.Capture(path);
        bool changed = path != snapshot.path || !FileIdentityApi9.Same(identity, snapshot.identity);
        if (changed)
        {
            string candidate = path;
            bool stored = false;
            Store.Update(v =>
            {
                var slot = Hotbar11.At(v, index);
                if (slot == null || slot.path != snapshot.path || slot.entryId != snapshot.entryId)
                    return;
                slot.path = candidate;
                slot.identity = identity;
                if (String.IsNullOrEmpty(slot.entryId))
                    slot.entryId = Guid.NewGuid().ToString("N");
                stored = true;
            });
            // Do not launch a stale slot if the user replaced it while resolution was running.
            if (!stored)
                return null;
        }

        return path;
    }

    public static void RepairFromMenu(int index)
    {
        var item = Hotbar11.At(Store.Load(), index);
        if (item == null)
            return;
        string found = Resolve(index);
        MessageBox.Show(found == null ? "未能确定原文件的新位置。请使用“修改文件 / 程序”重新指定一次。\n\n旧版已经失效的入口没有提前记录文件身份，不能只凭同名文件猜测。" : "入口已核对。\n\n" + found, "物品栏", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}
