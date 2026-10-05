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

static class Art
{
    public static readonly Color Ink = Color.FromArgb(80, 37, 14), Paper = Color.FromArgb(255, 223, 160);
    static Dictionary<string, Bitmap> cache = new Dictionary<string, Bitmap>();
    public static Bitmap Image(string name)
    {
        Bitmap x;
        if (!cache.TryGetValue(name, out x))
        {
            x = new Bitmap(Path.Combine(Store.Images, name + ".png"));
            cache[name] = x;
        }

        return x;
    }

    public static void Draw(Graphics g, string name, Rectangle r)
    {
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.DrawImage(Image(name), r);
    }

    public static void Nine(Graphics g, string name, Rectangle r, int pixel)
    {
        var im = Image(name);
        int a = im.Width / 3, b = im.Height / 3, l = a * pixel, t = b * pixel;
        int[] dx =
        {
            r.X,
            r.X + l,
            r.Right - l,
            r.Right
        }, dy =
        {
            r.Y,
            r.Y + t,
            r.Bottom - t,
            r.Bottom
        }, sx =
        {
            0,
            a,
            im.Width - a,
            im.Width
        }, sy =
        {
            0,
            b,
            im.Height - b,
            im.Height
        };
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        for (int y = 0; y < 3; y++)
            for (int x = 0; x < 3; x++)
                g.DrawImage(im, Rectangle.FromLTRB(dx[x], dy[y], dx[x + 1], dy[y + 1]), Rectangle.FromLTRB(sx[x], sy[y], sx[x + 1], sy[y + 1]), GraphicsUnit.Pixel);
    }

    public static void Text(Graphics g, string s, Rectangle r, float size, Color color, TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis)
    {
        using (var f = PixelFont.Make(size))
        {
            if (!UiUnits.LogicalPainting)
            {
                TextRenderer.DrawText(g, s, f, r, color, flags | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                return;
            }

            // TextRenderer's memory HDC uses display font metrics. DrawString keeps
            // the logical canvas font metrics consistent before the whole image is scaled.
            using (var brush = new SolidBrush(color))
            using (var format = new StringFormat(StringFormat.GenericTypographic))
            {
                format.Alignment = (flags & TextFormatFlags.HorizontalCenter) != 0 ? StringAlignment.Center : (flags & TextFormatFlags.Right) != 0 ? StringAlignment.Far : StringAlignment.Near;
                format.LineAlignment = (flags & TextFormatFlags.VerticalCenter) != 0 ? StringAlignment.Center : StringAlignment.Near;
                format.Trimming = (flags & TextFormatFlags.EndEllipsis) != 0 ? StringTrimming.EllipsisCharacter : StringTrimming.None;
                if ((flags & TextFormatFlags.WordBreak) == 0)
                    format.FormatFlags |= StringFormatFlags.NoWrap;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                g.DrawString(s ?? "", f, brush, r, format);
            }
        }
    }
}
