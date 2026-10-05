// Direct edge/corner resizing for our own dialogs. Native system pickers are unchanged.
using System;
using System.Drawing;
using System.Windows.Forms;

partial class ParchmentForm
{
    int sizingEdge;
    Rectangle sizingStart;
    Point sizingCursor;
    double sizingScale;
    static int EdgeAt(Point p, Size s)
    {
        bool l = p.X >= 5 && p.X <= 20, r = p.X >= s.Width - 24 && p.X <= s.Width - 8;
        bool t = p.Y >= 20 && p.Y <= 35, b = p.Y >= s.Height - 24 && p.Y <= s.Height - 8;
        if (l && t)
            return 4;
        if (r && t)
            return 5;
        if (l && b)
            return 7;
        if (r && b)
            return 8;
        if (l)
            return 1;
        if (r)
            return 2;
        if (t)
            return 3;
        if (b)
            return 6;
        return 0;
    }

    protected override void WndProc(ref Message m)
    {
        if (TopLevel && moduleReady)
        {
            if (m.Msg == 0x84)
            {
                long at = m.LParam.ToInt64();
                var screen = new Point((short)(at & 65535), (short)((at >> 16) & 65535));
                var point = UiUnits.ToUnits(this, ((Control)this).PointToClient(screen));
                int edge = CloseBox.Contains(point) && point.X < ClientSize.Width - 12 ? 0 : EdgeAt(point, ClientSize);
                if (edge != 0)
                {
                    m.Result = new IntPtr(new[] { 0, 10, 11, 12, 13, 14, 15, 16, 17 }[edge]);
                    return;
                }
            }

            if (m.Msg == 0xA1)
            {
                int ht = m.WParam.ToInt32();
                int edge = ht >= 10 && ht <= 17 ? new[]
                {
                    1,
                    2,
                    3,
                    4,
                    5,
                    6,
                    7,
                    8
                }[ht - 10] : 0;
                if (edge > 0)
                {
                    sizingEdge = edge;
                    sizingStart = ((Control)this).Bounds;
                    sizingCursor = Cursor.Position;
                    sizingScale = ModuleScale;
                    Capture = true;
                    m.Result = IntPtr.Zero;
                    return;
                }
            }

            if (sizingEdge != 0 && (m.Msg == 0x200 || m.Msg == 0x202))
            {
                ResizeFromCursor();
                if (m.Msg == 0x202)
                    EndEdgeResize();
                m.Result = IntPtr.Zero;
                return;
            }

            if (sizingEdge != 0 && m.Msg == 0x215)
                EndEdgeResize();
        }

        base.WndProc(ref m);
    }

    void ResizeFromCursor()
    {
        int e = sizingEdge;
        var p = Cursor.Position;
        double w = sizingStart.Width, h = sizingStart.Height;
        bool left = e == 1 || e == 4 || e == 7, top = e == 3 || e == 4 || e == 5;
        double kx = (w + (left ? -1 : 1) * (p.X - sizingCursor.X)) / w, ky = (h + (top ? -1 : 1) * (p.Y - sizingCursor.Y)) / h;
        double k = e == 1 || e == 2 ? kx : e == 3 || e == 6 ? ky : (w * w * kx + h * h * ky) / (w * w + h * h);
        double scale = Math.Max(.5, Math.Min(2.5, sizingScale * k));
        UiUnits.Apply(this, scale);
        var bounds = ((Control)this).Bounds;
        var location = new Point(left ? sizingStart.Right - bounds.Width : sizingStart.Left, top ? sizingStart.Bottom - bounds.Height : sizingStart.Top);
        UiUnits.RawAction(() => ((Control)this).Location = location);
        if (moduleState == null)
            moduleState = new DialogModuleState();
        moduleState.scale = scale;
        moduleState.positioned = true;
    }

    void EndEdgeResize()
    {
        sizingEdge = 0;
        Capture = false;
        if (moduleState != null)
        {
            moduleState.x = ((Control)this).Left;
            moduleState.y = ((Control)this).Top;
            DialogModules.Save(GetType().Name, moduleState);
        }
    }
}
