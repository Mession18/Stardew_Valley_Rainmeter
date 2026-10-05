// Local icon selection: changing a picture never changes the target file or executable.
using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Collections.Generic;

class IconGrid11 : UnitControl
{
    public List<CatalogIcon11> Items = new List<CatalogIcon11>();
    public int Page, Selected = -1;
    public event EventHandler SelectionChanged, ApplyRequested;
    readonly Dictionary<string, Bitmap> pictures = new Dictionary<string, Bitmap>();
    public int Columns
    {
        get
        {
            return Math.Max(1, Width / 92);
        }
    }

    public int Rows
    {
        get
        {
            return Math.Max(1, Height / 82);
        }
    }

    public int Capacity
    {
        get
        {
            return Columns * Rows;
        }
    }

    public int Pages
    {
        get
        {
            return Math.Max(1, (Items.Count + Capacity - 1) / Capacity);
        }
    }

    public CatalogIcon11 Current
    {
        get
        {
            return Selected >= 0 && Selected < Items.Count ? Items[Selected] : null;
        }
    }

    public IconGrid11()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        BackColor = Art.Paper;
        Cursor = Cursors.Hand;
    }

    public void Reset(List<CatalogIcon11> items)
    {
        Items = items;
        Page = 0;
        Selected = -1;
        Invalidate();
    }

    protected override void OnUnitPaint(PaintEventArgs e)
    {
        base.OnUnitPaint(e);
        Page = Math.Max(0, Math.Min(Page, Pages - 1));
        int cell = Width / Columns;
        for (int j = 0; j < Capacity; j++)
        {
            int i = Page * Capacity + j;
            if (i >= Items.Count)
                break;
            int x = j % Columns * cell, y = j / Columns * 82;
            var rect = new Rectangle(x + 3, y + 2, cell - 6, 78);
            Art.Nine(e.Graphics, "row", rect, 1);
            if (i == Selected)
                using (var brush = new SolidBrush(Color.FromArgb(245, 190, 87)))
                    e.Graphics.FillRectangle(brush, rect.X + 5, rect.Y + 5, rect.Width - 10, rect.Height - 10);
            var item = Items[i];
            Bitmap image;
            if (!pictures.TryGetValue(CustomIconLibrary.Id(item), out image))
            {
                image = new Bitmap(CustomIconLibrary.ImagePath(item));
                pictures[CustomIconLibrary.Id(item)] = image;
            }

            e.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.Half;
            double s = Math.Min(42.0 / image.Width, 42.0 / image.Height);
            int w = Math.Max(1, (int)(image.Width * s)), h = Math.Max(1, (int)(image.Height * s));
            // 16px game objects use an integer enlargement, not a softened arbitrary scale.
            if (image.Width <= 16 && image.Height <= 16)
            {
                w = image.Width * 2;
                h = image.Height * 2;
            }

            e.Graphics.DrawImage(image, new Rectangle(x + (cell - w) / 2, y + 7 + (42 - h) / 2, w, h));
            Art.Text(e.Graphics, item.name, new Rectangle(x + 7, y + 53, cell - 14, 22), 16, Art.Ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    protected override void OnUnitMouseUp(MouseEventArgs e)
    {
        base.OnUnitMouseUp(e);
        if (e.Button != MouseButtons.Left)
            return;
        int col = e.X / (Width / Columns), row = e.Y / 82;
        if (col >= Columns || row >= Rows)
            return;
        int i = Page * Capacity + row * Columns + col;
        if (i >= Items.Count)
            return;
        Selected = i;
        Invalidate();
        if (SelectionChanged != null)
            SelectionChanged(this, EventArgs.Empty);
    }

    protected override void OnUnitMouseDoubleClick(MouseEventArgs e)
    {
        base.OnUnitMouseDoubleClick(e);
        if (e.Button == MouseButtons.Left && Current != null && ApplyRequested != null)
            ApplyRequested(this, EventArgs.Empty);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            foreach (var p in pictures.Values)
                p.Dispose();
            pictures.Clear();
        }

        base.Dispose(disposing);
    }
}

class IconPicker11 : ParchmentForm
{
    readonly string entryId;
    Action<string> selectTaskIcon;
    readonly WoodText query;
    readonly WoodChoice category;
    readonly IconGrid11 grid;
    readonly UnitLabel status, page;
    readonly PixelButton previous, next;
    public IconPicker11(Action<string> apply, string initial) : this(-1)
    {
        selectTaskIcon = apply;
        TitleText = "选择任务图标";
        foreach (var b in Controls.OfType<PixelButton>())
            if (b.Text == "恢复原图标")
                b.Text = "不设图标";
    }

    public IconPicker11(int index)
    {
        if (index >= 0)
        {
            var item = Hotbar11.At(Store.Load(), index);
            if (item == null)
                throw new InvalidOperationException("请先给空格添加一个入口。");
            if (String.IsNullOrEmpty(item.entryId))
            {
                SlotTracking9.EnrollExisting();
                item = Hotbar11.At(Store.Load(), index);
            }

            entryId = item.entryId;
        }

        Text = "StardewUI - 更换图标";
        TitleText = "更换图标";
        var area = Screen.FromPoint(Cursor.Position).WorkingArea;
        ClientSize = new Size(Math.Min(900, Math.Max(700, area.Width - 32)), Math.Min(650, Math.Max(520, area.Height - 32)));
        int width = ClientSize.Width - 92;
        query = new WoodText
        {
            Name = "IconSearch",
            Bounds = new Rectangle(46, 80, width - 244, 48)
        };
        Controls.Add(query);
        // Categories describe item type. Region, generation and colour remain searchable tags.
        var cats = new[]
        {
            "全部图标"
        }.Concat(IconLibrary11.Items().Select(i => i.category).Where(c => !String.IsNullOrWhiteSpace(c)).Distinct()).Concat(new[] { "自定义" }).ToArray();
        category = new WoodChoice
        {
            Name = "IconCategory",
            Bounds = new Rectangle(ClientSize.Width - 274, 80, 228, 48),
            Items = cats,
            SelectedIndex = 0
        };
        Controls.Add(category);
        grid = new IconGrid11
        {
            Name = "IconGrid",
            Bounds = new Rectangle(43, 146, ClientSize.Width - 86, Math.Max(164, ClientSize.Height - 302))
        };
        Controls.Add(grid);
        status = new UnitLabel
        {
            Name = "IconStatus",
            Bounds = new Rectangle(46, ClientSize.Height - 150, width, 28),
            Font = PixelFont.Make(18),
            ForeColor = Art.Ink,
            BackColor = Art.Paper
        };
        Controls.Add(status);
        page = new UnitLabel
        {
            Name = "IconPage",
            Bounds = new Rectangle(136, ClientSize.Height - 110, 112, 30),
            Font = PixelFont.Make(18),
            ForeColor = Art.Ink,
            BackColor = Art.Paper,
            TextAlign = ContentAlignment.MiddleCenter
        };
        Controls.Add(page);
        previous = ButtonAt("上一页", 46, ClientSize.Height - 114, 86, () =>
        {
            grid.Page--;
            RefreshPage();
        });
        next = ButtonAt("下一页", 252, ClientSize.Height - 114, 86, () =>
        {
            grid.Page++;
            RefreshPage();
        });
        ButtonAt("导入图片…", 46, ClientSize.Height - 62, 140, Import);
        ButtonAt("恢复原图标", 198, ClientSize.Height - 62, 140, () => SetIcon(null));
        ButtonAt("应用", ClientSize.Width - 270, ClientSize.Height - 62, 102, Apply);
        ButtonAt("取消", ClientSize.Width - 154, ClientSize.Height - 62, 108, Close);
        query.TextChanged += (s, e) => Filter();
        category.SelectedIndexChanged += (s, e) => Filter();
        grid.SelectionChanged += (s, e) =>
        {
            status.Text = grid.Current == null ? "" : grid.Current.name + " · " + grid.Current.category;
        };
        grid.ApplyRequested += (s, e) => Apply();
        Filter();
        Shown += (s, e) => query.Input.Focus();
    }

    static bool MatchesQuery(CatalogIcon11 item, string[] terms)
    {
        string text = item.name + " " + item.id + " " + item.category + " " + item.keywords + " " + String.Join(" ", item.tags ?? new string[0]);
        return terms.All(term => text.IndexOf(term, StringComparison.CurrentCultureIgnoreCase) >= 0);
    }

    void Filter()
    {
        string[] terms = query.Text.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
        string cat = category.SelectedIndex > 0 ? category.Items[category.SelectedIndex] : null;
        grid.Reset(CustomIconLibrary.PickerItems().Where(i => (cat == null || i.category == cat) && MatchesQuery(i, terms)).ToList());
        status.Text = "共 " + grid.Items.Count + " 个图标；选中后应用，或双击图标。";
        RefreshPage();
    }

    void RefreshPage()
    {
        grid.Page = Math.Max(0, Math.Min(grid.Page, grid.Pages - 1));
        previous.Enabled = grid.Page > 0;
        next.Enabled = grid.Page + 1 < grid.Pages;
        page.Text = (grid.Page + 1) + " / " + grid.Pages;
        grid.Invalidate();
    }

    void Apply()
    {
        if (grid.Current == null)
        {
            status.Text = "请先选择一个图标。";
            return;
        }

        SetIcon(CustomIconLibrary.Id(grid.Current));
    }

    void SetIcon(string id)
    {
        try
        {
            if (selectTaskIcon != null)
                selectTaskIcon(id);
            else
                Hotbar11.SetIcon(entryId, id);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            Store.Log(ex);
            status.Text = ex.Message;
        }
    }

    void Import()
    {
        using (var d = new OpenFileDialog
        {
            Title = "选择图标图片",
            Filter = "图标图片|*.png;*.ico;*.jpg;*.jpeg;*.bmp",
            CheckFileExists = true
        }

        )
        {
            if (d.ShowDialog(this) != DialogResult.OK)
                return;
            try
            {
                SetIcon(IconLibrary11.Import(d.FileName));
            }
            catch (Exception ex)
            {
                status.Text = ex.Message;
            }
        }
    }
}
