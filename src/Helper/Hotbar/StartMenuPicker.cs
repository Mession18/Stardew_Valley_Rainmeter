// Filesystem-backed Start-menu shortcuts. Virtual AppUserModel entries are not guessed.
using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;

public class StartShortcut9
{
    public string path, name, group;
    public override string ToString()
    {
        return name + (String.IsNullOrEmpty(group) ? "" : "  ·  " + group);
    }
}

static class StartMenu9
{
    public static List<StartShortcut9> Enumerate(params string[] roots)
    {
        var result = new List<StartShortcut9>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string root in roots)
        {
            if (String.IsNullOrEmpty(root) || !Directory.Exists(root))
                continue;
            var folders = new Stack<string>();
            folders.Push(root);
            int visited = 0;
            while (folders.Count > 0 && visited++ < 500 && result.Count < 3000)
            {
                string folder = folders.Pop();
                try
                {
                    foreach (string child in Directory.GetDirectories(folder))
                        if ((File.GetAttributes(child) & FileAttributes.ReparsePoint) == 0)
                            folders.Push(child);
                    foreach (string file in Directory.GetFiles(folder))
                    {
                        string ext = Path.GetExtension(file).ToLowerInvariant();
                        if (ext != ".lnk" && ext != ".appref-ms" && ext != ".url")
                            continue;
                        if (!seen.Add(file))
                            continue;
                        string relative = folder.Substring(root.TrimEnd('\\').Length).Trim('\\');
                        result.Add(new StartShortcut9 { path = file, name = Path.GetFileNameWithoutExtension(file), group = relative });
                    }
                }
                catch (UnauthorizedAccessException)
                {
                }
                catch (IOException)
                {
                }
            }
        }

        return result.OrderBy(x => x.name, StringComparer.CurrentCultureIgnoreCase).ThenBy(x => x.group).ToList();
    }

    public static List<StartShortcut9> Installed()
    {
        return Enumerate(Environment.GetFolderPath(Environment.SpecialFolder.Programs), Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms));
    }
}

class StartMenuPicker9 : ParchmentForm
{
    readonly int slot;
    readonly List<StartShortcut9> entries;
    readonly ListBox list;
    readonly WoodText search;
    readonly UnitLabel status;
    public StartMenuPicker9(int index)
    {
        slot = index;
        TitleText = "开始菜单";
        Text = "StardewUI - 选择开始菜单入口";
        ClientSize = new Size(860, 608);
        search = new WoodText
        {
            Bounds = new Rectangle(46, 84, 766, 52)
        };
        Controls.Add(search);
        list = new ListBox
        {
            Bounds = new Rectangle(54, 158, 750, 316),
            BackColor = WoodStyle.Fill,
            ForeColor = Art.Ink,
            BorderStyle = BorderStyle.None,
            Font = PixelFont.Make(22),
            IntegralHeight = false,
            HorizontalScrollbar = true
        };
        Controls.Add(list);
        status = new UnitLabel
        {
            Bounds = new Rectangle(46, 490, 766, 50),
            Text = "读取当前用户和公共开始菜单的快捷方式；不包含无快捷方式文件的虚拟应用。",
            Font = PixelFont.Make(18),
            ForeColor = Art.Ink,
            BackColor = Art.Paper
        };
        Controls.Add(status);
        ButtonAt("添加", 590, 548, 100, AddSelected);
        ButtonAt("取消", 708, 548, 100, Close);
        entries = StartMenu9.Installed();
        search.TextChanged += (s, e) => Filter();
        list.DoubleClick += (s, e) => AddSelected();
        Filter();
        Shown += (s, e) => search.Input.Focus();
    }

    void Filter()
    {
        string query = search.Text.Trim();
        list.BeginUpdate();
        list.Items.Clear();
        foreach (var entry in entries)
            if (query.Length == 0 || entry.ToString().IndexOf(query, StringComparison.CurrentCultureIgnoreCase) >= 0)
                list.Items.Add(entry);
        list.EndUpdate();
    }

    void AddSelected()
    {
        var entry = list.SelectedItem as StartShortcut9;
        if (entry == null)
        {
            status.Text = "请先选择一个入口。";
            return;
        }

        try
        {
            Store.Put(slot, entry.path);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            status.Text = ex.Message;
        }
    }

    protected override void OnUnitPaint(PaintEventArgs e)
    {
        base.OnUnitPaint(e);
        WoodStyle.Frame(e.Graphics, new Rectangle(46, 150, 766, 332), true);
    }
}
