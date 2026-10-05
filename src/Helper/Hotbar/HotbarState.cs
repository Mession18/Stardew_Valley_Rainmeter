// Three persistent rows. The original slots array remains row 1 for lossless migration.
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Web.Script.Serialization;

static class Hotbar11
{
    public const int Rows = 3, Columns = 12, Capacity = 36;
    public static void Normalize(DesktopState v)
    {
        if (v.extraSlots == null)
            v.extraSlots = new SlotItem[24];
        if (v.extraSlots.Length != 24 || v.hotbarPage < 0 || v.hotbarPage >= Rows)
            throw new InvalidDataException("道具栏页数据异常，未覆盖原数据。");
    }

    public static void Check(int i)
    {
        if (i < 0 || i >= Capacity)
            throw new ArgumentOutOfRangeException("slot");
    }

    public static SlotItem At(DesktopState v, int i)
    {
        Check(i);
        Normalize(v);
        return i < Columns ? v.slots[i] : v.extraSlots[i - Columns];
    }

    public static void Set(DesktopState v, int i, SlotItem item)
    {
        Check(i);
        Normalize(v);
        if (i < Columns)
            v.slots[i] = item;
        else
            v.extraSlots[i - Columns] = item;
    }

    public static IEnumerable<SlotItem> All(DesktopState v)
    {
        Normalize(v);
        return v.slots.Concat(v.extraSlots);
    }

    public static int VisibleIndex(DesktopState v, int local)
    {
        if (local < 0 || local >= Columns)
            throw new ArgumentOutOfRangeException("slot");
        Normalize(v);
        return v.hotbarPage * Columns + local;
    }

    public static void Step(int delta)
    {
        if (delta < -1000 || delta > 1000)
            throw new ArgumentOutOfRangeException("delta");
        if (delta % Rows != 0)
            Store.Update(v => v.hotbarPage = ((v.hotbarPage + delta) % Rows + Rows) % Rows);
    }

    public static void Page(int page)
    {
        if (page < 0 || page >= Rows)
            throw new ArgumentOutOfRangeException("page");
        Store.Update(v => v.hotbarPage = page);
    }

    public static void Swap(DesktopState v, int a, int b)
    {
        var item = At(v, a);
        if (item == null || a == b)
            return;
        Set(v, a, At(v, b));
        Set(v, b, item);
    }

    public static bool Same(SlotItem a, SlotItem b)
    {
        return a != null && b != null && a.entryId == b.entryId && a.path == b.path;
    }

    public static void SetIcon(string entryId, string icon)
    {
        if (icon != null && IconLibrary11.Resolve(icon) == null)
            throw new InvalidDataException("图标资源不存在。");
        Store.Update(v =>
        {
            var item = All(v).FirstOrDefault(s => s != null && s.entryId == entryId);
            if (item == null)
                throw new InvalidOperationException("入口已被移除，请重新选择。");
            item.customIcon = icon;
        });
    }

    public static void MoveToRow(int index, int row)
    {
        if (row < 0 || row >= Rows)
            throw new ArgumentOutOfRangeException("row");
        Store.Update(v =>
        {
            var item = At(v, index);
            if (item == null || index / Columns == row)
                return;
            int target = Enumerable.Range(row * Columns, Columns).Where(i => At(v, i) == null).DefaultIfEmpty(-1).First();
            if (target < 0)
                throw new InvalidOperationException("目标排已满；请先腾出一个格子。");
            Set(v, target, item);
            Set(v, index, null);
        });
    }

    public static string RenderIcon(SlotItem item)
    {
        string source = IconLibrary11.Resolve(item.customIcon);
        string key = Store.Hash(source == null ? item.path : "catalog-12-icon:" + item.customIcon) + ".png";
        string output = Path.Combine(Store.Data, "icons", key);
        if (File.Exists(output))
            return key;
        using (var picture = source == null ? Native.IconFor(item.path) : new Bitmap(source))
        using (var canvas = new Bitmap(34, 34))
        using (var g = Graphics.FromImage(canvas))
        {
            bool pixel = source != null && item.customIcon.StartsWith("stardew:");
            g.InterpolationMode = pixel ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            double s = Math.Min(32.0 / picture.Width, 32.0 / picture.Height);
            int w = Math.Max(1, (int)Math.Round(picture.Width * s)), h = Math.Max(1, (int)Math.Round(picture.Height * s));
            g.DrawImage(picture, new Rectangle((34 - w) / 2, (34 - h) / 2, w, h));
            canvas.Save(output, ImageFormat.Png);
        }

        return key;
    }

    public static void Publish(DesktopState v)
    {
        Normalize(v);
        var lines = new StringBuilder("page\t" + v.hotbarPage + "\n");
        for (int local = 0; local < Columns; local++)
        {
            var item = At(v, VisibleIndex(v, local));
            lines.Append(local + 1).Append('\t').Append(item == null ? "0\t\t" : "1\t" + Store.Hex(item.name) + "\t" + RenderIcon(item)).Append('\n');
        }

        Store.Atomic(Path.Combine(Store.Data, "slots.tsv"), lines.ToString());
    }
}

public class CatalogIcon11
{
    public string id, name, category, file, keywords;
    public string[] tags;
    public bool custom;
}

static class IconLibrary11
{
    static List<CatalogIcon11> cached;
    static string loadedRoot;
    public static string Root
    {
        get
        {
            return Path.GetFullPath(Path.Combine(Store.Images, "..", "IconLibrary"));
        }
    }

    public static List<CatalogIcon11> Items()
    {
        if (cached == null || loadedRoot != Root)
        {
            loadedRoot = Root;
            string f = Path.Combine(Root, "catalog.json");
            cached = File.Exists(f) ? new JavaScriptSerializer().Deserialize<List<CatalogIcon11>>(File.ReadAllText(f, Encoding.UTF8)) : new List<CatalogIcon11>();
        }

        return cached;
    }

    static bool Token(string s)
    {
        return !String.IsNullOrEmpty(s) && s.All(c => Char.IsLetterOrDigit(c) || c == '-' || c == '_');
    }

    public static string Resolve(string id)
    {
        if (String.IsNullOrEmpty(id))
            return null;
        string f = null;
        if (id.StartsWith("stardew:"))
        {
            string key = id.Substring(8);
            if (!Token(key))
                return null;
            var item = Items().FirstOrDefault(i => i.id == key);
            if (item == null || Path.GetFileName(item.file) != item.file)
                return null;
            f = Path.Combine(Root, item.file);
        }
        else if (id.StartsWith("custom:"))
        {
            string key = id.Substring(7);
            if (!Token(key))
                return null;
            f = Path.Combine(Store.Data, "custom-icons", key + ".png");
        }

        return f != null && File.Exists(f) ? f : null;
    }

    public static Bitmap LoadPicture(string path)
    {
        if (Path.GetExtension(path).Equals(".ico", StringComparison.OrdinalIgnoreCase))
        {
            using (var icon = new Icon(path, 64, 64))
                return icon.ToBitmap();
        }

        return new Bitmap(path);
    }

    public static string Import(string path)
    {
        var info = new FileInfo(path);
        if (!info.Exists || info.Length > 8 * 1024 * 1024)
            throw new ArgumentException("请选择8MB以内的PNG、ICO或JPG图片。");
        using (var source = LoadPicture(path))
        {
            if (source.Width > 4096 || source.Height > 4096)
                throw new ArgumentException("图片尺寸不能超过4096×4096。");
            string dir = Path.Combine(Store.Data, "custom-icons");
            Directory.CreateDirectory(dir);
            string key = Guid.NewGuid().ToString("N");
            using (var b = new Bitmap(64, 64))
            using (var g = Graphics.FromImage(b))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                double s = Math.Min(60.0 / source.Width, 60.0 / source.Height);
                int w = Math.Max(1, (int)Math.Round(source.Width * s)), h = Math.Max(1, (int)Math.Round(source.Height * s));
                g.DrawImage(source, new Rectangle((64 - w) / 2, (64 - h) / 2, w, h));
                b.Save(Path.Combine(dir, key + ".png"), ImageFormat.Png);
            }

            CustomIconLibrary.RememberName("custom:" + key, path);
            return "custom:" + key;
        }
    }
}
