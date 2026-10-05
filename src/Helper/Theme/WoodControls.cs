// Project-local parchment controls. No native white picker surfaces or global hooks.
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Globalization;

class WoodColors : ProfessionalColorTable
{
    public override Color ToolStripDropDownBackground
    {
        get
        {
            return Color.FromArgb(255, 221, 159);
        }
    }

    public override Color MenuBorder
    {
        get
        {
            return Art.Ink;
        }
    }

    public override Color MenuItemSelected
    {
        get
        {
            return Color.FromArgb(244, 184, 93);
        }
    }

    public override Color MenuItemBorder
    {
        get
        {
            return Color.FromArgb(152, 78, 26);
        }
    }

    public override Color ImageMarginGradientBegin
    {
        get
        {
            return Art.Paper;
        }
    }

    public override Color ImageMarginGradientMiddle
    {
        get
        {
            return Art.Paper;
        }
    }

    public override Color ImageMarginGradientEnd
    {
        get
        {
            return Art.Paper;
        }
    }

    public override Color SeparatorDark
    {
        get
        {
            return Color.FromArgb(173, 110, 52);
        }
    }

    public override Color SeparatorLight
    {
        get
        {
            return Color.FromArgb(255, 239, 184);
        }
    }
}

static class WoodStyle
{
    public static readonly Color Fill = Color.FromArgb(255, 232, 182);
    public static ContextMenuStrip Menu()
    {
        return new ContextMenuStrip
        {
            Font = PixelFont.Make(24),
            ForeColor = Art.Ink,
            BackColor = Art.Paper,
            ShowImageMargin = false,
            Renderer = new ToolStripProfessionalRenderer(new WoodColors())
            {
                RoundedEdges = false
            }
        };
    }

    public static void Frame(Graphics g, Rectangle r, bool enabled)
    {
        Art.Nine(g, "row", r, 2);
        using (var b = new SolidBrush(enabled ? Fill : Color.FromArgb(225, 194, 143)))
            g.FillRectangle(b, r.X + 8, r.Y + 8, Math.Max(0, r.Width - 16), Math.Max(0, r.Height - 16));
    }
}

class WoodText : UnitUserControl
{
    public readonly UnitTextBox Input;
    public WoodText(bool multi = false)
    {
        DoubleBuffered = true;
        BackColor = Art.Paper;
        Input = new UnitTextBox
        {
            BorderStyle = BorderStyle.None,
            BackColor = WoodStyle.Fill,
            ForeColor = Art.Ink,
            Font = PixelFont.Make(24),
            Multiline = multi,
            MaxLength = multi ? 500 : 100
        };
        Controls.Add(Input);
        Input.TextChanged += (s, e) => OnTextChanged(e);
        Size = new Size(300, multi ? 120 : 52);
    }

    public override string Text
    {
        get
        {
            return Input == null ? "" : Input.Text;
        }

        set
        {
            if (Input != null)
                Input.Text = value;
        }
    }

    protected override void OnUnitResize(EventArgs e)
    {
        base.OnUnitResize(e);
        if (Input == null)
            return;
        Input.Bounds = new Rectangle(14, Input.Multiline ? 12 : Math.Max(10, (Height - 30) / 2), Math.Max(1, Width - 28), Input.Multiline ? Math.Max(1, Height - 24) : 32);
    }

    protected override void OnUnitPaint(PaintEventArgs e)
    {
        WoodStyle.Frame(e.Graphics, ClientRectangle, Enabled);
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        Input.BackColor = Enabled ? WoodStyle.Fill : Color.FromArgb(225, 194, 143);
        Invalidate();
    }
}

class WoodChoice : UnitControl
{
    public float TextSize = 24;
    public string[] Items = new string[0];
    int selected = -1;
    ContextMenuStrip popup;
    string[] popupLabels = new string[0];
    public event EventHandler SelectedIndexChanged;
    public int SelectedIndex
    {
        get
        {
            return selected;
        }

        set
        {
            int n = value >= 0 && value < Items.Length ? value : -1;
            if (n == selected)
                return;
            selected = n;
            Invalidate();
            if (SelectedIndexChanged != null)
                SelectedIndexChanged(this, EventArgs.Empty);
        }
    }

    public WoodChoice()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        Size = new Size(300, 52);
        Cursor = Cursors.Hand;
        TabStop = true;
    }

    protected override void OnUnitPaint(PaintEventArgs e)
    {
        WoodStyle.Frame(e.Graphics, ClientRectangle, Enabled);
        Art.Text(e.Graphics, selected >= 0 && selected < Items.Length ? Items[selected] : "请选择", new Rectangle(12, 7, Width - 44, Height - 14), TextSize, Art.Ink);
        using (var b = new SolidBrush(Art.Ink))
        {
            int x = Width - 28, y = Height / 2;
            e.Graphics.FillRectangle(b, x - 6, y - 3, 14, 3);
            e.Graphics.FillRectangle(b, x - 3, y, 8, 3);
            e.Graphics.FillRectangle(b, x, y + 3, 2, 2);
        }
    }

    bool LabelsChanged()
    {
        if (popupLabels.Length != Items.Length)
            return true;
        for (int i = 0; i < Items.Length; i++)
            if (popupLabels[i] != Items[i])
                return true;
        return false;
    }

    protected override void OnUnitMouseUp(MouseEventArgs e)
    {
        base.OnUnitMouseUp(e);
        if (e.Button != MouseButtons.Left || !Enabled || IsDisposed || Disposing || Items.Length == 0)
            return;
        if (popup != null && popup.Visible)
        {
            popup.Close();
            return;
        }

        if (popup == null)
        {
            popup = WoodStyle.Menu();
            popup.Name = "WoodChoicePopup";
        }

        // Closed means hidden, not destroyed. WinForms still uses its handle while
        // finishing SetVisibleCore and focus processing after raising Closed.
        if (LabelsChanged())
        {
            while (popup.Items.Count > 0)
            {
                ToolStripItem old = popup.Items[0];
                popup.Items.RemoveAt(0);
                old.Dispose();
            }

            popupLabels = (string[])Items.Clone();
            for (int i = 0; i < Items.Length; i++)
            {
                int index = i;
                var item = new ToolStripMenuItem(Items[i])
                {
                    AutoSize = false
                };
                item.Click += (s, a) =>
                {
                    if (!IsDisposed && !Disposing && index < Items.Length)
                        SelectedIndex = index;
                };
                popup.Items.Add(item);
            }
        }

        for (int i = 0; i < popup.Items.Count; i++)
        {
            var item = (ToolStripMenuItem)popup.Items[i];
            item.Size = new Size(Math.Max(240, Width - 4), 40);
            item.Checked = i == selected;
        }

        popup.Show(this, UiUnits.ToPixels(this, new Point(0, Height)));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && popup != null)
        {
            var owned = popup;
            popup = null;
            var ownedFont = owned.Font;
            if (!owned.IsDisposed)
            {
                if (owned.Visible)
                    owned.Close();
                owned.Dispose();
            }

            ownedFont.Dispose();
        }

        base.Dispose(disposing);
    }
}

class WoodNumber : UnitUserControl
{
    public readonly UnitTextBox Input;
    public int Minimum = 0, Maximum = 100;
    int last;
    public int Value
    {
        get
        {
            int n;
            return Int32.TryParse(Input.Text, out n) ? Math.Max(Minimum, Math.Min(Maximum, n)) : last;
        }

        set
        {
            last = Math.Max(Minimum, Math.Min(Maximum, value));
            Input.Text = last.ToString(CultureInfo.InvariantCulture);
        }
    }

    public bool Valid
    {
        get
        {
            int n;
            return Int32.TryParse(Input.Text, out n) && n >= Minimum && n <= Maximum;
        }
    }

    public WoodNumber()
    {
        DoubleBuffered = true;
        BackColor = Art.Paper;
        Input = new UnitTextBox
        {
            BorderStyle = BorderStyle.None,
            BackColor = WoodStyle.Fill,
            ForeColor = Art.Ink,
            Font = PixelFont.Make(24),
            TextAlign = HorizontalAlignment.Center,
            MaxLength = 5
        };
        Controls.Add(Input);
        Input.Leave += (s, e) =>
        {
            Value = Value;
        };
        Size = new Size(210, 52);
        Value = 0;
    }

    protected override void OnUnitResize(EventArgs e)
    {
        base.OnUnitResize(e);
        if (Input != null)
            Input.Bounds = new Rectangle(44, Math.Max(10, (Height - 30) / 2), Math.Max(1, Width - 88), 32);
    }

    protected override void OnUnitPaint(PaintEventArgs e)
    {
        WoodStyle.Frame(e.Graphics, ClientRectangle, Enabled);
        Art.Text(e.Graphics, "−", new Rectangle(8, 7, 30, Height - 14), 24, Art.Ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        Art.Text(e.Graphics, "+", new Rectangle(Width - 38, 7, 30, Height - 14), 24, Art.Ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    protected override void OnUnitMouseUp(MouseEventArgs e)
    {
        base.OnUnitMouseUp(e);
        if (e.Button == MouseButtons.Left)
        {
            if (e.X < 40)
                Value = Value - 1;
            else if (e.X > Width - 40)
                Value = Value + 1;
        }
    }
}
