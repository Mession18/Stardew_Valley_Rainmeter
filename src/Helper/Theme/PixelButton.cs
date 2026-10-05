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

class PixelButton : UnitButton
{
    public PixelButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        FlatStyle = FlatStyle.Flat;
        TabStop = false;
        BackColor = Art.Paper;
        Cursor = Cursors.Hand;
    }

    protected override void OnUnitPaint(PaintEventArgs e)
    {
        Art.Nine(e.Graphics, "row", ClientRectangle, 2);
        if (ClientRectangle.Contains(PointToClient(Cursor.Position)))
            using (var b = new SolidBrush(Color.FromArgb(24, 255, 255, 255)))
                e.Graphics.FillRectangle(b, ClientRectangle);
        Art.Text(e.Graphics, Text, ClientRectangle, 18, Art.Ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        Invalidate();
    }
}
