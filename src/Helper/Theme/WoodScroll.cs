// Clipped content with a local pixel-art scrollbar. No native grey scrollbar or global hook.
using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;

class WoodScroll15 : UnitPanel, IMessageFilter
{
    public readonly UnitPanel Body;
    readonly UnitPanel viewport;
    readonly WoodScrollBar15 bar;
    int offset;
    bool filter;
    public int Offset
    {
        get
        {
            return offset;
        }
    }

    public int ContentWidth
    {
        get
        {
            return Math.Max(1, ClientSize.Width - 28);
        }
    }

    public int Maximum
    {
        get
        {
            return Body == null ? 0 : Math.Max(0, Body.Height - viewport.Height);
        }
    }

    public WoodScroll15()
    {
        AutoScroll = false;
        BackColor = Art.Paper;
        viewport = new UnitPanel
        {
            Name = "ParchmentViewport",
            BackColor = Art.Paper,
            AutoScroll = false
        };
        Body = new UnitPanel
        {
            Name = "ParchmentContent",
            BackColor = Art.Paper,
            AutoScroll = false
        };
        viewport.Controls.Add(Body);
        bar = new WoodScrollBar15(this)
        {
            Name = "WoodVerticalScroll"
        };
        Controls.Add(viewport);
        Controls.Add(bar);
        Body.SizeChanged += (s, e) => Relayout();
        Body.ControlAdded += (s, e) => Watch(e.Control);
    }

    void Watch(Control c)
    {
        c.Enter += (s, e) =>
        {
            if (c.Height <= viewport.Height)
                ScrollControlIntoView(c);
        };
        c.ControlAdded += (s, e) => Watch(e.Control);
        foreach (Control x in c.Controls)
            Watch(x);
    }

    public void SetHeight(int height)
    {
        Body.Height = Math.Max(1, height);
        Relayout();
    }

    void Relayout()
    {
        if (UiUnits.Applying)
            return;
        if (Body == null || viewport == null || bar == null)
            return;
        viewport.Bounds = new Rectangle(0, 0, ContentWidth, ClientSize.Height);
        Body.Width = ContentWidth;
        bar.Bounds = new Rectangle(ClientSize.Width - 22, 0, 22, ClientSize.Height);
        bar.Visible = Maximum > 0;
        ScrollTo(offset);
    }

    public void ScrollTo(int value)
    {
        offset = Math.Max(0, Math.Min(Maximum, value));
        Body.Location = new Point(0, -offset);
        bar.Invalidate();
    }

    public new Point AutoScrollPosition
    {
        get
        {
            return new Point(0, -offset);
        }

        set
        {
            ScrollTo(value.Y);
        }
    }

    public new void ScrollControlIntoView(Control c)
    {
        if (c == null || c == Body || !Body.Contains(c) && !IsDescendant(c, Body))
            return;
        int top = 0;
        Control n = c;
        while (n != null && n != Body)
        {
            top += UiUnits.LogicalBounds(n).Top;
            n = n.Parent;
        }

        if (top < offset)
            ScrollTo(top - 8);
        else if (top + UiUnits.LogicalBounds(c).Height > offset + viewport.Height)
            ScrollTo(top + UiUnits.LogicalBounds(c).Height - viewport.Height + 8);
    }

    static bool IsDescendant(Control c, Control parent)
    {
        for (var n = c; n != null; n = n.Parent)
            if (n == parent)
                return true;
        return false;
    }

    protected override void OnUnitResize(EventArgs e)
    {
        base.OnUnitResize(e);
        Relayout();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (!filter)
        {
            Application.AddMessageFilter(this);
            filter = true;
        }
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        if (filter)
        {
            Application.RemoveMessageFilter(this);
            filter = false;
        }

        base.OnHandleDestroyed(e);
    }

    public bool PreFilterMessage(ref Message m)
    {
        if (m.Msg != 0x20A || !Visible || !Enabled || !IsHandleCreated || Maximum == 0)
            return false;
        var target = Control.FromHandle(m.HWnd);
        if (target == null || !IsDescendant(target, this))
            return false;
        int delta = (short)((m.WParam.ToInt64() >> 16) & 65535);
        ScrollTo(offset - (int)Math.Round(delta / 120.0 * 72));
        return true;
    }

    protected override void Dispose(bool disposing)
    {
        if (filter)
        {
            Application.RemoveMessageFilter(this);
            filter = false;
        }

        base.Dispose(disposing);
    }
}

class WoodScrollBar15 : UnitControl
{
    readonly WoodScroll15 owner;
    bool dragging;
    int dragY, dragOffset;
    public WoodScrollBar15(WoodScroll15 owner)
    {
        this.owner = owner;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        BackColor = Art.Paper;
        Cursor = Cursors.Hand;
    }

    Rectangle Track
    {
        get
        {
            return new Rectangle(4, 24, Math.Max(1, Width - 8), Math.Max(1, Height - 48));
        }
    }

    Rectangle Thumb
    {
        get
        {
            var track = Track;
            int h = Math.Max(30, track.Height * owner.Height / Math.Max(1, owner.Body.Height));
            h = Math.Min(h, track.Height);
            int top = track.Y + (track.Height - h) * owner.Offset / Math.Max(1, owner.Maximum);
            return new Rectangle(2, top, Width - 4, h);
        }
    }

    protected override void OnUnitPaint(PaintEventArgs e)
    {
        using (var b = new SolidBrush(Color.FromArgb(174, 111, 47)))
            e.Graphics.FillRectangle(b, Track);
        using (var p = new Pen(Art.Ink))
            e.Graphics.DrawRectangle(p, Track);
        Art.Nine(e.Graphics, "row", new Rectangle(0, 0, Width, 22), 1);
        Art.Nine(e.Graphics, "row", new Rectangle(0, Height - 22, Width, 22), 1);
        using (var b = new SolidBrush(Art.Ink))
        {
            e.Graphics.FillPolygon(b, new[] { new Point(Width / 2, 7), new Point(5, 14), new Point(Width - 5, 14) });
            e.Graphics.FillPolygon(b, new[] { new Point(5, Height - 14), new Point(Width - 5, Height - 14), new Point(Width / 2, Height - 7) });
        }

        Art.Nine(e.Graphics, "row", Thumb, 1);
        using (var p = new Pen(Color.FromArgb(145, 77, 24)))
        {
            int y = Thumb.Y + Thumb.Height / 2;
            for (int n = -1; n <= 1; n++)
                e.Graphics.DrawLine(p, 7, y + 3 * n, Width - 8, y + 3 * n);
        }
    }

    protected override void OnUnitMouseDown(MouseEventArgs e)
    {
        base.OnUnitMouseDown(e);
        if (e.Button != MouseButtons.Left)
            return;
        if (e.Y < 24)
            owner.ScrollTo(owner.Offset - 48);
        else if (e.Y > Height - 24)
            owner.ScrollTo(owner.Offset + 48);
        else if (Thumb.Contains(e.Location))
        {
            dragging = true;
            dragY = e.Y;
            dragOffset = owner.Offset;
            Capture = true;
        }
        else
            owner.ScrollTo(owner.Offset + (e.Y < Thumb.Top ? -owner.Height : owner.Height));
    }

    protected override void OnUnitMouseMove(MouseEventArgs e)
    {
        base.OnUnitMouseMove(e);
        if (dragging)
            owner.ScrollTo(dragOffset + (e.Y - dragY) * owner.Maximum / Math.Max(1, Track.Height - Thumb.Height));
    }

    protected override void OnUnitMouseUp(MouseEventArgs e)
    {
        base.OnUnitMouseUp(e);
        dragging = false;
        Capture = false;
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        if (!Capture)
            dragging = false;
    }
}
