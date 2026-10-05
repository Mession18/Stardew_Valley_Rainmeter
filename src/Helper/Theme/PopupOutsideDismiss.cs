// A short-lived outside-click observer for an explicitly opened menu on a nonactivating desktop.
// No mouse hook, capture, input injection or foreground-window changes.
using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

sealed class PopupOutsideDismiss : IDisposable
{
    [DllImport("user32.dll")]
    static extern short GetAsyncKeyState(int key);
    readonly ToolStripDropDown popup;
    readonly Timer tick;
    bool previousDown;
    public PopupOutsideDismiss(ToolStripDropDown owner)
    {
        popup = owner;
        tick = new Timer
        {
            Interval = 25
        };
        tick.Tick += (s, e) => Observe();
        popup.Opened += Opened;
        popup.Closed += Closed;
    }

    bool IsDown()
    {
        return (GetAsyncKeyState(1) & 0x8000) != 0 || (GetAsyncKeyState(2) & 0x8000) != 0;
    }

    void Opened(object sender, EventArgs e)
    {
        previousDown = IsDown();
        tick.Start();
    }

    void Closed(object sender, ToolStripDropDownClosedEventArgs e)
    {
        tick.Stop();
    }

    void Observe()
    {
        if (popup.IsDisposed || !popup.Visible)
        {
            tick.Stop();
            return;
        }

        bool down = IsDown();
        if (down && !previousDown && !popup.Bounds.Contains(Cursor.Position))
            popup.Close(ToolStripDropDownCloseReason.AppClicked);
        previousDown = down;
    }

    public void Dispose()
    {
        tick.Stop();
        tick.Dispose();
        popup.Opened -= Opened;
        popup.Closed -= Closed;
    }
}
