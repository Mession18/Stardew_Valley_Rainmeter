// One logical coordinate system per module. Rendering, hit testing and controls share one scale.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

static class UiUnits
{
    sealed class State
    {
        public double Scale = 1;
    }

    sealed class Geometry
    {
        public Rectangle Bounds;
        public float FontSize;
        public bool HasFont;
    }

    static readonly ConditionalWeakTable<Control, Geometry> geometry = new ConditionalWeakTable<Control, Geometry>();
    static readonly ConditionalWeakTable<Control, State> roots = new ConditionalWeakTable<Control, State>();
    [ThreadStatic]
    static int rawDepth;
    [ThreadStatic]
    static int applyingDepth;
    [ThreadStatic]
    static Control painting;
    public static bool LogicalPainting
    {
        get
        {
            return painting != null;
        }
    }

    public static bool Raw
    {
        get
        {
            return rawDepth > 0;
        }
    }

    public static bool Applying
    {
        get
        {
            return applyingDepth > 0;
        }
    }

    public static double Factor(Control c)
    {
        for (Control n = c; n != null; n = n.Parent)
        {
            State state;
            if (roots.TryGetValue(n, out state))
                return state.Scale;
        }

        return 1;
    }

    static int Round(double x)
    {
        return (int)Math.Round(x, MidpointRounding.AwayFromZero);
    }

    public static bool ScreenPosition(Control c)
    {
        var f = c as Form;
        return f != null && f.TopLevel;
    }

    public static Size LogicalSize(Control c)
    {
        double k = Factor(c);
        return new Size(Round(c.ClientSize.Width / k), Round(c.ClientSize.Height / k));
    }

    public static Rectangle LogicalBounds(Control c)
    {
        double k = Factor(c);
        var r = c.Bounds;
        return new Rectangle(ScreenPosition(c) ? r.X : Round(r.X / k), ScreenPosition(c) ? r.Y : Round(r.Y / k), Round(r.Width / k), Round(r.Height / k));
    }

    public static Point ToPixels(Control c, Point value)
    {
        double k = Factor(c);
        return new Point(Round(value.X * k), Round(value.Y * k));
    }

    public static Size ToPixels(Control c, Size value)
    {
        double k = Factor(c);
        return new Size(Round(value.Width * k), Round(value.Height * k));
    }

    public static Point ToUnits(Control c, Point value)
    {
        double k = Factor(c);
        return new Point(Round(value.X / k), Round(value.Y / k));
    }

    public static Rectangle ToPixels(Control c, Rectangle value)
    {
        return new Rectangle(ToPixels(c, value.Location), ToPixels(c, value.Size));
    }

    public static MouseEventArgs Mouse(Control c, MouseEventArgs e)
    {
        var at = ToUnits(c, e.Location);
        return new MouseEventArgs(e.Button, e.Clicks, at.X, at.Y, e.Delta);
    }

    public static void RawAction(Action action)
    {
        rawDepth++;
        try
        {
            action();
        }
        finally
        {
            rawDepth--;
        }
    }

    public static Rectangle SetBounds(Control c, int x, int y, int w, int h, BoundsSpecified specified)
    {
        if (Raw)
            return new Rectangle(x, y, w, h);
        Geometry cached;
        if (geometry.TryGetValue(c, out cached))
        {
            var r = cached.Bounds;
            if ((specified & BoundsSpecified.X) != 0)
                r.X = x;
            if ((specified & BoundsSpecified.Y) != 0)
                r.Y = y;
            if ((specified & BoundsSpecified.Width) != 0)
                r.Width = w;
            if ((specified & BoundsSpecified.Height) != 0)
                r.Height = h;
            cached.Bounds = r;
        }

        double k = Factor(c);
        bool screen = ScreenPosition(c);
        int unitX = (specified & BoundsSpecified.X) != 0 ? x : LogicalBounds(c).X;
        int unitY = (specified & BoundsSpecified.Y) != 0 ? y : LogicalBounds(c).Y;
        if (!screen && (specified & BoundsSpecified.X) != 0)
            x = Round(x * k);
        if (!screen && (specified & BoundsSpecified.Y) != 0)
            y = Round(y * k);
        if ((specified & BoundsSpecified.Width) != 0)
            w = screen ? Round(w * k) : Round((unitX + w) * k) - Round(unitX * k);
        if ((specified & BoundsSpecified.Height) != 0)
            h = screen ? Round(h * k) : Round((unitY + h) * k) - Round(unitY * k);
        return new Rectangle(x, y, w, h);
    }

    public static Font FontFor(Control c, Font value)
    {
        if (!Raw && value != null)
        {
            Geometry g;
            if (geometry.TryGetValue(c, out g))
            {
                g.FontSize = value.Size;
                g.HasFont = true;
            }
        }

        if (Raw || value == null || Math.Abs(Factor(c) - 1) < .0001)
            return value;
        return new Font(value.FontFamily, (float)(value.Size * Factor(c)), value.Style, value.Unit, value.GdiCharSet);
    }

    public static void Paint(Control c, PaintEventArgs target, Action<PaintEventArgs> draw)
    {
        double k = Factor(c);
        if (Math.Abs(k - 1) < .0001 || painting == c)
        {
            draw(target);
            return;
        }

        var size = LogicalSize(c);
        if (size.Width < 1 || size.Height < 1)
            return;
        Control previous = painting;
        painting = c;
        try
        {
            using (var bitmap = new Bitmap(size.Width, size.Height, PixelFormat.Format24bppRgb))
            using (var g = Graphics.FromImage(bitmap))
            {
                g.Clear(c.BackColor);
                draw(new PaintEventArgs(g, new Rectangle(Point.Empty, size)));
                target.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
                target.Graphics.PixelOffsetMode = PixelOffsetMode.Half;
                target.Graphics.DrawImage(bitmap, new Rectangle(Point.Empty, c.ClientSize), new Rectangle(Point.Empty, size), GraphicsUnit.Pixel);
            }
        }
        finally
        {
            painting = previous;
        }
    }

    static IEnumerable<Control> Tree(Control root)
    {
        yield return root;
        foreach (Control c in root.Controls)
            foreach (var n in Tree(c))
                yield return n;
    }

    public static void Apply(Control root, double scale)
    {
        if (scale < .125 || scale > 8 || Double.IsNaN(scale) || Double.IsInfinity(scale))
            throw new ArgumentOutOfRangeException("scale");
        double old = Factor(root);
        if (Math.Abs(old - scale) < .0001)
            return;
        ScaleTree(root, old, scale, true);
    }

    public static void Adopt(Control child, double scale)
    {
        if (Applying || Math.Abs(scale - 1) < .0001)
            return;
        Geometry existing;
        if (geometry.TryGetValue(child, out existing))
            return;
        ScaleTree(child, 1, scale, false);
    }

    static void ScaleTree(Control root, double old, double scale, bool defineRoot)
    {
        var nodes = new List<Control>(Tree(root));
        foreach (Control c in nodes)
        {
            Geometry saved;
            if (!geometry.TryGetValue(c, out saved))
            {
                var r = c.Bounds;
                bool screen = ScreenPosition(c);
                saved = new Geometry
                {
                    Bounds = new Rectangle(screen ? r.X : Round(r.X / old), screen ? r.Y : Round(r.Y / old), Round(r.Width / old), Round(r.Height / old)),
                    FontSize = c.Font == null ? 0 : (float)(c.Font.Size / old),
                    HasFont = c.Font != null
                };
                geometry.Add(c, saved);
            }

            c.SuspendLayout();
        }

        if (defineRoot)
            roots.GetOrCreateValue(root).Scale = scale;
        applyingDepth++;
        try
        {
            RawAction(() =>
            {
                foreach (Control c in nodes)
                {
                    var g = geometry.GetOrCreateValue(c);
                    var r = g.Bounds;
                    bool screen = ScreenPosition(c);
                    State overrideState;
                    if (c != root && roots.TryGetValue(c, out overrideState))
                        overrideState.Scale = scale;
                    c.MinimumSize = Size.Empty;
                    c.MaximumSize = Size.Empty;
                    c.Bounds = new Rectangle(screen ? c.Left : Round(r.X * scale), screen ? c.Top : Round(r.Y * scale), Math.Max(1, screen ? Round(r.Width * scale) : Round(r.Right * scale) - Round(r.Left * scale)), Math.Max(1, screen ? Round(r.Height * scale) : Round(r.Bottom * scale) - Round(r.Top * scale)));
                    var font = c.Font;
                    if (g.HasFont && font != null)
                        c.Font = new Font(font.FontFamily, (float)(g.FontSize * scale), font.Style, font.Unit, font.GdiCharSet);
                }
            });
        }
        finally
        {
            foreach (Control c in nodes)
                c.ResumeLayout(false);
            applyingDepth--;
        }

        root.Invalidate(true);
    }
}
