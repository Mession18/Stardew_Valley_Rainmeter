// Proportional wrappers; all public geometry is in design units.
using System;
using System.Drawing;
using System.Windows.Forms;

class UnitControl : Control
{
    public new int Width
    {
        get
        {
            return UiUnits.LogicalBounds(this).Width;
        }

        set
        {
            base.Width = value;
        }
    }

    public new int Height
    {
        get
        {
            return UiUnits.LogicalBounds(this).Height;
        }

        set
        {
            base.Height = value;
        }
    }

    public new int Left
    {
        get
        {
            return UiUnits.LogicalBounds(this).Left;
        }

        set
        {
            base.Left = value;
        }
    }

    public new int Top
    {
        get
        {
            return UiUnits.LogicalBounds(this).Top;
        }

        set
        {
            base.Top = value;
        }
    }

    public new int Right
    {
        get
        {
            return Left + Width;
        }
    }

    public new int Bottom
    {
        get
        {
            return Top + Height;
        }
    }

    public new Rectangle Bounds
    {
        get
        {
            return UiUnits.LogicalBounds(this);
        }

        set
        {
            base.Bounds = value;
        }
    }

    public new Size Size
    {
        get
        {
            return new Size(Width, Height);
        }

        set
        {
            base.Size = value;
        }
    }

    public new Point Location
    {
        get
        {
            return new Point(Left, Top);
        }

        set
        {
            base.Location = value;
        }
    }

    public new Size ClientSize
    {
        get
        {
            return UiUnits.LogicalSize(this);
        }

        set
        {
            UiUnits.RawAction(() => base.ClientSize = UiUnits.ToPixels(this, value));
        }
    }

    public new Rectangle ClientRectangle
    {
        get
        {
            return new Rectangle(Point.Empty, ClientSize);
        }
    }

    public new Point PointToScreen(Point p)
    {
        return base.PointToScreen(UiUnits.ToPixels(this, p));
    }

    public new Point PointToClient(Point p)
    {
        return UiUnits.ToUnits(this, base.PointToClient(p));
    }

    public new Rectangle RectangleToScreen(Rectangle r)
    {
        return base.RectangleToScreen(UiUnits.ToPixels(this, r));
    }

    public override Font Font
    {
        get
        {
            return base.Font;
        }

        set
        {
            base.Font = UiUnits.FontFor(this, value);
        }
    }

    protected override void OnControlAdded(ControlEventArgs e)
    {
        base.OnControlAdded(e);
        UiUnits.Adopt(e.Control, UiUnits.Factor(this));
    }

    protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
    {
        var r = UiUnits.SetBounds(this, x, y, width, height, specified);
        base.SetBoundsCore(r.X, r.Y, r.Width, r.Height, specified);
    }

    protected sealed override void OnPaint(PaintEventArgs e)
    {
        UiUnits.Paint(this, e, OnUnitPaint);
    }

    protected virtual void OnUnitPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
    }

    protected sealed override void OnMouseDown(MouseEventArgs e)
    {
        OnUnitMouseDown(UiUnits.Mouse(this, e));
    }

    protected virtual void OnUnitMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
    }

    protected sealed override void OnMouseUp(MouseEventArgs e)
    {
        OnUnitMouseUp(UiUnits.Mouse(this, e));
    }

    protected virtual void OnUnitMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
    }

    protected sealed override void OnMouseMove(MouseEventArgs e)
    {
        OnUnitMouseMove(UiUnits.Mouse(this, e));
    }

    protected virtual void OnUnitMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
    }

    protected sealed override void OnMouseDoubleClick(MouseEventArgs e)
    {
        OnUnitMouseDoubleClick(UiUnits.Mouse(this, e));
    }

    protected virtual void OnUnitMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
    }

    protected sealed override void OnResize(EventArgs e)
    {
        if (UiUnits.Applying)
        {
            base.OnResize(e);
            return;
        }

        OnUnitResize(e);
    }

    protected virtual void OnUnitResize(EventArgs e)
    {
        base.OnResize(e);
    }
}

class UnitUserControl : UserControl
{
    public new int Width
    {
        get
        {
            return UiUnits.LogicalBounds(this).Width;
        }

        set
        {
            base.Width = value;
        }
    }

    public new int Height
    {
        get
        {
            return UiUnits.LogicalBounds(this).Height;
        }

        set
        {
            base.Height = value;
        }
    }

    public new int Left
    {
        get
        {
            return UiUnits.LogicalBounds(this).Left;
        }

        set
        {
            base.Left = value;
        }
    }

    public new int Top
    {
        get
        {
            return UiUnits.LogicalBounds(this).Top;
        }

        set
        {
            base.Top = value;
        }
    }

    public new int Right
    {
        get
        {
            return Left + Width;
        }
    }

    public new int Bottom
    {
        get
        {
            return Top + Height;
        }
    }

    public new Rectangle Bounds
    {
        get
        {
            return UiUnits.LogicalBounds(this);
        }

        set
        {
            base.Bounds = value;
        }
    }

    public new Size Size
    {
        get
        {
            return new Size(Width, Height);
        }

        set
        {
            base.Size = value;
        }
    }

    public new Point Location
    {
        get
        {
            return new Point(Left, Top);
        }

        set
        {
            base.Location = value;
        }
    }

    public new Size ClientSize
    {
        get
        {
            return UiUnits.LogicalSize(this);
        }

        set
        {
            UiUnits.RawAction(() => base.ClientSize = UiUnits.ToPixels(this, value));
        }
    }

    public new Rectangle ClientRectangle
    {
        get
        {
            return new Rectangle(Point.Empty, ClientSize);
        }
    }

    public new Point PointToScreen(Point p)
    {
        return base.PointToScreen(UiUnits.ToPixels(this, p));
    }

    public new Point PointToClient(Point p)
    {
        return UiUnits.ToUnits(this, base.PointToClient(p));
    }

    public new Rectangle RectangleToScreen(Rectangle r)
    {
        return base.RectangleToScreen(UiUnits.ToPixels(this, r));
    }

    public override Font Font
    {
        get
        {
            return base.Font;
        }

        set
        {
            base.Font = UiUnits.FontFor(this, value);
        }
    }

    protected override void OnControlAdded(ControlEventArgs e)
    {
        base.OnControlAdded(e);
        UiUnits.Adopt(e.Control, UiUnits.Factor(this));
    }

    protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
    {
        var r = UiUnits.SetBounds(this, x, y, width, height, specified);
        base.SetBoundsCore(r.X, r.Y, r.Width, r.Height, specified);
    }

    protected sealed override void OnPaint(PaintEventArgs e)
    {
        UiUnits.Paint(this, e, OnUnitPaint);
    }

    protected virtual void OnUnitPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
    }

    protected sealed override void OnMouseDown(MouseEventArgs e)
    {
        OnUnitMouseDown(UiUnits.Mouse(this, e));
    }

    protected virtual void OnUnitMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
    }

    protected sealed override void OnMouseUp(MouseEventArgs e)
    {
        OnUnitMouseUp(UiUnits.Mouse(this, e));
    }

    protected virtual void OnUnitMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
    }

    protected sealed override void OnMouseMove(MouseEventArgs e)
    {
        OnUnitMouseMove(UiUnits.Mouse(this, e));
    }

    protected virtual void OnUnitMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
    }

    protected sealed override void OnMouseDoubleClick(MouseEventArgs e)
    {
        OnUnitMouseDoubleClick(UiUnits.Mouse(this, e));
    }

    protected virtual void OnUnitMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
    }

    protected sealed override void OnResize(EventArgs e)
    {
        if (UiUnits.Applying)
        {
            base.OnResize(e);
            return;
        }

        OnUnitResize(e);
    }

    protected virtual void OnUnitResize(EventArgs e)
    {
        base.OnResize(e);
    }
}

class UnitPanel : Panel
{
    public new int Width
    {
        get
        {
            return UiUnits.LogicalBounds(this).Width;
        }

        set
        {
            base.Width = value;
        }
    }

    public new int Height
    {
        get
        {
            return UiUnits.LogicalBounds(this).Height;
        }

        set
        {
            base.Height = value;
        }
    }

    public new int Left
    {
        get
        {
            return UiUnits.LogicalBounds(this).Left;
        }

        set
        {
            base.Left = value;
        }
    }

    public new int Top
    {
        get
        {
            return UiUnits.LogicalBounds(this).Top;
        }

        set
        {
            base.Top = value;
        }
    }

    public new int Right
    {
        get
        {
            return Left + Width;
        }
    }

    public new int Bottom
    {
        get
        {
            return Top + Height;
        }
    }

    public new Rectangle Bounds
    {
        get
        {
            return UiUnits.LogicalBounds(this);
        }

        set
        {
            base.Bounds = value;
        }
    }

    public new Size Size
    {
        get
        {
            return new Size(Width, Height);
        }

        set
        {
            base.Size = value;
        }
    }

    public new Point Location
    {
        get
        {
            return new Point(Left, Top);
        }

        set
        {
            base.Location = value;
        }
    }

    public new Size ClientSize
    {
        get
        {
            return UiUnits.LogicalSize(this);
        }

        set
        {
            UiUnits.RawAction(() => base.ClientSize = UiUnits.ToPixels(this, value));
        }
    }

    public new Rectangle ClientRectangle
    {
        get
        {
            return new Rectangle(Point.Empty, ClientSize);
        }
    }

    public new Point PointToScreen(Point p)
    {
        return base.PointToScreen(UiUnits.ToPixels(this, p));
    }

    public new Point PointToClient(Point p)
    {
        return UiUnits.ToUnits(this, base.PointToClient(p));
    }

    public new Rectangle RectangleToScreen(Rectangle r)
    {
        return base.RectangleToScreen(UiUnits.ToPixels(this, r));
    }

    public override Font Font
    {
        get
        {
            return base.Font;
        }

        set
        {
            base.Font = UiUnits.FontFor(this, value);
        }
    }

    protected override void OnControlAdded(ControlEventArgs e)
    {
        base.OnControlAdded(e);
        UiUnits.Adopt(e.Control, UiUnits.Factor(this));
    }

    protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
    {
        var r = UiUnits.SetBounds(this, x, y, width, height, specified);
        base.SetBoundsCore(r.X, r.Y, r.Width, r.Height, specified);
    }

    protected sealed override void OnPaint(PaintEventArgs e)
    {
        UiUnits.Paint(this, e, OnUnitPaint);
    }

    protected virtual void OnUnitPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
    }

    protected sealed override void OnMouseDown(MouseEventArgs e)
    {
        OnUnitMouseDown(UiUnits.Mouse(this, e));
    }

    protected virtual void OnUnitMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
    }

    protected sealed override void OnMouseUp(MouseEventArgs e)
    {
        OnUnitMouseUp(UiUnits.Mouse(this, e));
    }

    protected virtual void OnUnitMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
    }

    protected sealed override void OnMouseMove(MouseEventArgs e)
    {
        OnUnitMouseMove(UiUnits.Mouse(this, e));
    }

    protected virtual void OnUnitMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
    }

    protected sealed override void OnMouseDoubleClick(MouseEventArgs e)
    {
        OnUnitMouseDoubleClick(UiUnits.Mouse(this, e));
    }

    protected virtual void OnUnitMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
    }

    protected sealed override void OnResize(EventArgs e)
    {
        if (UiUnits.Applying)
        {
            base.OnResize(e);
            return;
        }

        OnUnitResize(e);
    }

    protected virtual void OnUnitResize(EventArgs e)
    {
        base.OnResize(e);
    }
}

class UnitButton : Button
{
    public new int Width
    {
        get
        {
            return UiUnits.LogicalBounds(this).Width;
        }

        set
        {
            base.Width = value;
        }
    }

    public new int Height
    {
        get
        {
            return UiUnits.LogicalBounds(this).Height;
        }

        set
        {
            base.Height = value;
        }
    }

    public new int Left
    {
        get
        {
            return UiUnits.LogicalBounds(this).Left;
        }

        set
        {
            base.Left = value;
        }
    }

    public new int Top
    {
        get
        {
            return UiUnits.LogicalBounds(this).Top;
        }

        set
        {
            base.Top = value;
        }
    }

    public new int Right
    {
        get
        {
            return Left + Width;
        }
    }

    public new int Bottom
    {
        get
        {
            return Top + Height;
        }
    }

    public new Rectangle Bounds
    {
        get
        {
            return UiUnits.LogicalBounds(this);
        }

        set
        {
            base.Bounds = value;
        }
    }

    public new Size Size
    {
        get
        {
            return new Size(Width, Height);
        }

        set
        {
            base.Size = value;
        }
    }

    public new Point Location
    {
        get
        {
            return new Point(Left, Top);
        }

        set
        {
            base.Location = value;
        }
    }

    public new Size ClientSize
    {
        get
        {
            return UiUnits.LogicalSize(this);
        }

        set
        {
            UiUnits.RawAction(() => base.ClientSize = UiUnits.ToPixels(this, value));
        }
    }

    public new Rectangle ClientRectangle
    {
        get
        {
            return new Rectangle(Point.Empty, ClientSize);
        }
    }

    public new Point PointToScreen(Point p)
    {
        return base.PointToScreen(UiUnits.ToPixels(this, p));
    }

    public new Point PointToClient(Point p)
    {
        return UiUnits.ToUnits(this, base.PointToClient(p));
    }

    public new Rectangle RectangleToScreen(Rectangle r)
    {
        return base.RectangleToScreen(UiUnits.ToPixels(this, r));
    }

    public override Font Font
    {
        get
        {
            return base.Font;
        }

        set
        {
            base.Font = UiUnits.FontFor(this, value);
        }
    }

    protected override void OnControlAdded(ControlEventArgs e)
    {
        base.OnControlAdded(e);
        UiUnits.Adopt(e.Control, UiUnits.Factor(this));
    }

    protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
    {
        var r = UiUnits.SetBounds(this, x, y, width, height, specified);
        base.SetBoundsCore(r.X, r.Y, r.Width, r.Height, specified);
    }

    protected sealed override void OnPaint(PaintEventArgs e)
    {
        UiUnits.Paint(this, e, OnUnitPaint);
    }

    protected virtual void OnUnitPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
    }

    protected sealed override void OnMouseDown(MouseEventArgs e)
    {
        OnUnitMouseDown(UiUnits.Mouse(this, e));
    }

    protected virtual void OnUnitMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
    }

    protected sealed override void OnMouseUp(MouseEventArgs e)
    {
        OnUnitMouseUp(UiUnits.Mouse(this, e));
    }

    protected virtual void OnUnitMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
    }

    protected sealed override void OnMouseMove(MouseEventArgs e)
    {
        OnUnitMouseMove(UiUnits.Mouse(this, e));
    }

    protected virtual void OnUnitMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
    }

    protected sealed override void OnMouseDoubleClick(MouseEventArgs e)
    {
        OnUnitMouseDoubleClick(UiUnits.Mouse(this, e));
    }

    protected virtual void OnUnitMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
    }

    protected sealed override void OnResize(EventArgs e)
    {
        if (UiUnits.Applying)
        {
            base.OnResize(e);
            return;
        }

        OnUnitResize(e);
    }

    protected virtual void OnUnitResize(EventArgs e)
    {
        base.OnResize(e);
    }
}

class UnitLabel : Label
{
    public new int Width
    {
        get
        {
            return UiUnits.LogicalBounds(this).Width;
        }

        set
        {
            base.Width = value;
        }
    }

    public new int Height
    {
        get
        {
            return UiUnits.LogicalBounds(this).Height;
        }

        set
        {
            base.Height = value;
        }
    }

    public new int Left
    {
        get
        {
            return UiUnits.LogicalBounds(this).Left;
        }

        set
        {
            base.Left = value;
        }
    }

    public new int Top
    {
        get
        {
            return UiUnits.LogicalBounds(this).Top;
        }

        set
        {
            base.Top = value;
        }
    }

    public new int Right
    {
        get
        {
            return Left + Width;
        }
    }

    public new int Bottom
    {
        get
        {
            return Top + Height;
        }
    }

    public new Rectangle Bounds
    {
        get
        {
            return UiUnits.LogicalBounds(this);
        }

        set
        {
            base.Bounds = value;
        }
    }

    public new Size Size
    {
        get
        {
            return new Size(Width, Height);
        }

        set
        {
            base.Size = value;
        }
    }

    public new Point Location
    {
        get
        {
            return new Point(Left, Top);
        }

        set
        {
            base.Location = value;
        }
    }

    public new Size ClientSize
    {
        get
        {
            return UiUnits.LogicalSize(this);
        }

        set
        {
            UiUnits.RawAction(() => base.ClientSize = UiUnits.ToPixels(this, value));
        }
    }

    public new Rectangle ClientRectangle
    {
        get
        {
            return new Rectangle(Point.Empty, ClientSize);
        }
    }

    public new Point PointToScreen(Point p)
    {
        return base.PointToScreen(UiUnits.ToPixels(this, p));
    }

    public new Point PointToClient(Point p)
    {
        return UiUnits.ToUnits(this, base.PointToClient(p));
    }

    public new Rectangle RectangleToScreen(Rectangle r)
    {
        return base.RectangleToScreen(UiUnits.ToPixels(this, r));
    }

    public override Font Font
    {
        get
        {
            return base.Font;
        }

        set
        {
            base.Font = UiUnits.FontFor(this, value);
        }
    }

    protected override void OnControlAdded(ControlEventArgs e)
    {
        base.OnControlAdded(e);
        UiUnits.Adopt(e.Control, UiUnits.Factor(this));
    }

    protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
    {
        var r = UiUnits.SetBounds(this, x, y, width, height, specified);
        base.SetBoundsCore(r.X, r.Y, r.Width, r.Height, specified);
    }
}

class UnitTextBox : TextBox
{
    public new int Width
    {
        get
        {
            return UiUnits.LogicalBounds(this).Width;
        }

        set
        {
            base.Width = value;
        }
    }

    public new int Height
    {
        get
        {
            return UiUnits.LogicalBounds(this).Height;
        }

        set
        {
            base.Height = value;
        }
    }

    public new int Left
    {
        get
        {
            return UiUnits.LogicalBounds(this).Left;
        }

        set
        {
            base.Left = value;
        }
    }

    public new int Top
    {
        get
        {
            return UiUnits.LogicalBounds(this).Top;
        }

        set
        {
            base.Top = value;
        }
    }

    public new int Right
    {
        get
        {
            return Left + Width;
        }
    }

    public new int Bottom
    {
        get
        {
            return Top + Height;
        }
    }

    public new Rectangle Bounds
    {
        get
        {
            return UiUnits.LogicalBounds(this);
        }

        set
        {
            base.Bounds = value;
        }
    }

    public new Size Size
    {
        get
        {
            return new Size(Width, Height);
        }

        set
        {
            base.Size = value;
        }
    }

    public new Point Location
    {
        get
        {
            return new Point(Left, Top);
        }

        set
        {
            base.Location = value;
        }
    }

    public new Size ClientSize
    {
        get
        {
            return UiUnits.LogicalSize(this);
        }

        set
        {
            UiUnits.RawAction(() => base.ClientSize = UiUnits.ToPixels(this, value));
        }
    }

    public new Rectangle ClientRectangle
    {
        get
        {
            return new Rectangle(Point.Empty, ClientSize);
        }
    }

    public new Point PointToScreen(Point p)
    {
        return base.PointToScreen(UiUnits.ToPixels(this, p));
    }

    public new Point PointToClient(Point p)
    {
        return UiUnits.ToUnits(this, base.PointToClient(p));
    }

    public new Rectangle RectangleToScreen(Rectangle r)
    {
        return base.RectangleToScreen(UiUnits.ToPixels(this, r));
    }

    public override Font Font
    {
        get
        {
            return base.Font;
        }

        set
        {
            base.Font = UiUnits.FontFor(this, value);
        }
    }

    protected override void OnControlAdded(ControlEventArgs e)
    {
        base.OnControlAdded(e);
        UiUnits.Adopt(e.Control, UiUnits.Factor(this));
    }

    protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
    {
        var r = UiUnits.SetBounds(this, x, y, width, height, specified);
        base.SetBoundsCore(r.X, r.Y, r.Width, r.Height, specified);
    }
}

class UnitForm : Form
{
    public new int Width
    {
        get
        {
            return UiUnits.LogicalBounds(this).Width;
        }

        set
        {
            base.Width = value;
        }
    }

    public new int Height
    {
        get
        {
            return UiUnits.LogicalBounds(this).Height;
        }

        set
        {
            base.Height = value;
        }
    }

    public new int Left
    {
        get
        {
            return UiUnits.LogicalBounds(this).Left;
        }

        set
        {
            base.Left = value;
        }
    }

    public new int Top
    {
        get
        {
            return UiUnits.LogicalBounds(this).Top;
        }

        set
        {
            base.Top = value;
        }
    }

    public new int Right
    {
        get
        {
            return Left + Width;
        }
    }

    public new int Bottom
    {
        get
        {
            return Top + Height;
        }
    }

    public new Rectangle Bounds
    {
        get
        {
            return UiUnits.LogicalBounds(this);
        }

        set
        {
            base.Bounds = value;
        }
    }

    public new Size Size
    {
        get
        {
            return new Size(Width, Height);
        }

        set
        {
            base.Size = value;
        }
    }

    public new Point Location
    {
        get
        {
            return new Point(Left, Top);
        }

        set
        {
            base.Location = value;
        }
    }

    public new Size ClientSize
    {
        get
        {
            return UiUnits.LogicalSize(this);
        }

        set
        {
            UiUnits.RawAction(() => base.ClientSize = UiUnits.ToPixels(this, value));
        }
    }

    public new Rectangle ClientRectangle
    {
        get
        {
            return new Rectangle(Point.Empty, ClientSize);
        }
    }

    public new Point PointToScreen(Point p)
    {
        return base.PointToScreen(UiUnits.ToPixels(this, p));
    }

    public new Point PointToClient(Point p)
    {
        return UiUnits.ToUnits(this, base.PointToClient(p));
    }

    public new Rectangle RectangleToScreen(Rectangle r)
    {
        return base.RectangleToScreen(UiUnits.ToPixels(this, r));
    }

    public override Font Font
    {
        get
        {
            return base.Font;
        }

        set
        {
            base.Font = UiUnits.FontFor(this, value);
        }
    }

    protected override void OnControlAdded(ControlEventArgs e)
    {
        base.OnControlAdded(e);
        UiUnits.Adopt(e.Control, UiUnits.Factor(this));
    }

    protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
    {
        var r = UiUnits.SetBounds(this, x, y, width, height, specified);
        base.SetBoundsCore(r.X, r.Y, r.Width, r.Height, specified);
    }

    protected sealed override void OnPaint(PaintEventArgs e)
    {
        UiUnits.Paint(this, e, OnUnitPaint);
    }

    protected virtual void OnUnitPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
    }

    protected sealed override void OnMouseDown(MouseEventArgs e)
    {
        OnUnitMouseDown(UiUnits.Mouse(this, e));
    }

    protected virtual void OnUnitMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
    }

    protected sealed override void OnMouseUp(MouseEventArgs e)
    {
        OnUnitMouseUp(UiUnits.Mouse(this, e));
    }

    protected virtual void OnUnitMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
    }

    protected sealed override void OnMouseMove(MouseEventArgs e)
    {
        OnUnitMouseMove(UiUnits.Mouse(this, e));
    }

    protected virtual void OnUnitMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
    }

    protected sealed override void OnMouseDoubleClick(MouseEventArgs e)
    {
        OnUnitMouseDoubleClick(UiUnits.Mouse(this, e));
    }

    protected virtual void OnUnitMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
    }

    protected sealed override void OnResize(EventArgs e)
    {
        if (UiUnits.Applying)
        {
            base.OnResize(e);
            return;
        }

        OnUnitResize(e);
    }

    protected virtual void OnUnitResize(EventArgs e)
    {
        base.OnResize(e);
    }
}
