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

partial class ParchmentForm : UnitForm
{
    protected Rectangle CloseBox
    {
        get
        {
            return new Rectangle(ClientSize.Width - 48, 8, 40, 40);
        }
    }

    protected string TitleText = "任务日志";
    bool closeArmed;
    protected virtual Rectangle? ModuleWorkingArea
    {
        get
        {
            return null;
        }
    }

    bool moduleReady;
    DialogModuleState moduleState;
    ContextMenuStrip moduleMenu;
    public bool ModuleLocked
    {
        get
        {
            return moduleState != null && moduleState.locked;
        }
    }

    public double ModuleScale
    {
        get
        {
            return UiUnits.Factor(this);
        }
    }

    public void SetModuleScale(double value)
    {
        if (value < .5 || value > 2.5 || Double.IsNaN(value) || Double.IsInfinity(value))
            throw new ArgumentOutOfRangeException("value");
        UiUnits.Apply(this, value);
        if (moduleState == null)
            moduleState = new DialogModuleState();
        moduleState.scale = value;
        if (TopLevel)
        {
            DialogModules.PlaceOnScreen(this, ModuleWorkingArea);
            DialogModules.Save(GetType().Name, moduleState);
        }
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (!TopLevel)
            return;
        moduleState = DialogModules.Load(GetType().Name);
        if (Math.Abs(moduleState.scale - 1) > .0001)
            UiUnits.Apply(this, moduleState.scale);
        if (moduleState.positioned)
            Location = new Point(moduleState.x, moduleState.y);
        DialogModules.PlaceOnScreen(this, ModuleWorkingArea);
        moduleReady = true;
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        if (moduleReady && TopLevel)
        {
            // A notification keeps its bottom-right automatic position unless explicitly moved.
            moduleState.x = Left;
            moduleState.y = Top;
            moduleState.positioned = GetType().Name != "ReminderToast" || moduleState.positioned;
            DialogModules.Save(GetType().Name, moduleState);
        }

        if (moduleMenu != null)
        {
            var menu = moduleMenu;
            moduleMenu = null;
            BeginDisposeMenu(menu);
        }

        base.OnFormClosed(e);
    }

    static void BeginDisposeMenu(ContextMenuStrip menu)
    {
        if (!menu.IsDisposed)
        {
            if (menu.Visible)
                menu.Close();
            menu.Dispose();
        }
    }

    void ShowModuleMenu(Point at)
    {
        if (!TopLevel)
            return;
        if (moduleMenu == null)
        {
            moduleMenu = WoodStyle.Menu();
            foreach (int percent in new[]
            {
                50,
                75,
                100,
                125,
                150,
                175,
                200
            }

            )
            {
                int selected = percent;
                var item = moduleMenu.Items.Add(percent + "% 等比例大小");
                item.Click += (s, e) => BeginInvoke(new Action(() =>
                {
                    if (!IsDisposed)
                        SetModuleScale(selected / 100.0);
                }));
            }

            moduleMenu.Items.Add(new ToolStripSeparator());
            var locked = moduleMenu.Items.Add("锁定 / 解锁窗口位置");
            locked.Click += (s, e) =>
            {
                if (moduleState == null)
                    moduleState = new DialogModuleState();
                moduleState.locked = !moduleState.locked;
                DialogModules.Save(GetType().Name, moduleState);
            };
        }

        moduleMenu.Show(this, UiUnits.ToPixels(this, at));
    }

    protected virtual bool AllowTitleDrag
    {
        get
        {
            return true;
        }
    }

    public ParchmentForm()
    {
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.Magenta;
        TransparencyKey = Color.Magenta;
        DoubleBuffered = true;
        Font = PixelFont.Make(24);
        MinimumSize = new Size(400, 240);
    }

    protected override void OnUnitPaint(PaintEventArgs e)
    {
        Art.Nine(e.Graphics, "panel", new Rectangle(8, 24, ClientSize.Width - 24, ClientSize.Height - 36), 4);
        Art.Nine(e.Graphics, "row", new Rectangle(ClientSize.Width / 2 - 115, 8, 230, 56), 3);
        Art.Text(e.Graphics, TitleText, new Rectangle(0, 10, ClientSize.Width, 50), 24, Art.Ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        Art.Draw(e.Graphics, "close", CloseBox);
    }

    protected override void OnUnitMouseDown(MouseEventArgs e)
    {
        base.OnUnitMouseDown(e);
        if (e.Button != MouseButtons.Left)
            return;
        if (CloseBox.Contains(e.Location))
        {
            closeArmed = true;
            Capture = true;
            return;
        }

        if (e.Y < 74 && AllowTitleDrag && !ModuleLocked)
        {
            if (moduleState != null)
                moduleState.positioned = true;
            Native.ReleaseCapture();
            Native.SendMessage(Handle, 0xA1, new IntPtr(2), IntPtr.Zero);
        }
    }

    protected override void OnUnitMouseUp(MouseEventArgs e)
    {
        base.OnUnitMouseUp(e);
        if (e.Button == MouseButtons.Right && e.Y < 74)
        {
            ShowModuleMenu(e.Location);
            return;
        }

        bool armed = closeArmed;
        closeArmed = false;
        if (!armed || e.Button != MouseButtons.Left)
            return;
        bool close = CloseBox.Contains(e.Location);
        Capture = false;
        if (close)
            Close();
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        if (!Capture)
            closeArmed = false;
    }

    protected PixelButton ButtonAt(string text, int x, int y, int w, Action action)
    {
        var b = new PixelButton
        {
            Text = text,
            Bounds = new Rectangle(x, y, w, 42)
        };
        b.Click += (s, e) =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                Store.Log(ex);
                MessageBox.Show(ex.Message, "StardewUI");
            }
        };
        Controls.Add(b);
        return b;
    }
}
