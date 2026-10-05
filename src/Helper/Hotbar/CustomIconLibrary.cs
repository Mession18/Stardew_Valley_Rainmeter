// Reuse imported local pictures in every icon picker without changing the game catalog.
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Web.Script.Serialization;

static class CustomIconLibrary
{
    public static List<CatalogIcon11> Items()
    {
        string folder = Path.Combine(Store.Data, "custom-icons");
        var items = new List<CatalogIcon11>();
        if (!Directory.Exists(folder))
            return items;
        foreach (string file in Directory.GetFiles(folder, "*.png").OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
        {
            string key = Path.GetFileNameWithoutExtension(file);
            if (!key.All(c => Char.IsLetterOrDigit(c) || c == '-' || c == '_'))
                continue;
            string captionFile = Path.Combine(folder, key + ".name.txt");
            string name = File.Exists(captionFile) ? File.ReadAllText(captionFile, Encoding.UTF8).Trim() : "自定义图标 " + key.Substring(0, Math.Min(6, key.Length));
            items.Add(new CatalogIcon11 { id = key, file = key + ".png", name = name, category = "自定义", keywords = name + " 用户图片 自定义", tags = new[] { "自定义" }, custom = true });
        }

        return items;
    }

    public static List<CatalogIcon11> PickerItems()
    {
        return IconLibrary11.Items().Concat(Items()).ToList();
    }

    public static string Id(CatalogIcon11 item)
    {
        return (item.custom ? "custom:" : "stardew:") + item.id;
    }

    public static string ImagePath(CatalogIcon11 item)
    {
        return IconLibrary11.Resolve(Id(item));
    }

    public static void RememberName(string id, string originalPath)
    {
        if (String.IsNullOrEmpty(id) || !id.StartsWith("custom:", StringComparison.Ordinal))
            return;
        string key = id.Substring(7);
        if (!key.All(c => Char.IsLetterOrDigit(c) || c == '-' || c == '_'))
            return;
        string name = Path.GetFileNameWithoutExtension(originalPath);
        File.WriteAllText(Path.Combine(Store.Data, "custom-icons", key + ".name.txt"), name.Length > 80 ? name.Substring(0, 80) : name, new UTF8Encoding(false));
    }
}
