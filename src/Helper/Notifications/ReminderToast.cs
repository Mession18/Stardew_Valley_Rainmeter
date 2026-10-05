// Adaptive parchment reminders. Text is wrapped before sizing, never ellipsized.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using System.Diagnostics;

class ReminderText : UnitControl
{
    readonly List<string> lines = new List<string>();
    readonly Font bodyFont;
    int firstLine;
    public int LineHeight { get; private set; }

    public int LineCount
    {
        get
        {
            return lines.Count;
        }
    }

    public int FullHeight
    {
        get
        {
            return lines.Count * LineHeight + 8;
        }
    }

    public int VisibleLines
    {
        get
        {
            return Math.Max(1, (Height - 8) / LineHeight);
        }
    }

    public bool Scrollable
    {
        get
        {
            return lines.Count > VisibleLines;
        }
    }

    public int FirstLine
    {
        get
        {
            return firstLine;
        }
    }

    const TextFormatFlags Flags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
    public ReminderText(string text, int width, float fontSize)
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        SetStyle(ControlStyles.Selectable, false);
        bodyFont = PixelFont.Make(fontSize);
        BackColor = Art.Paper;
        ForeColor = Art.Ink;
        TabStop = false;
        Width = width;
        LineHeight = TextRenderer.MeasureText("国Ag", bodyFont, new Size(1000, 1000), Flags).Height + 5;
        Wrap(text, width - 24);
        Height = FullHeight;
    }

    public static int MeasureWidth(string text, Font font)
    {
        return TextRenderer.MeasureText(text, font, new Size(100000, 1000), Flags).Width;
    }

    void Wrap(string text, int limit)
    {
        string normalized = (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Replace("\t", "    ");
        foreach (string paragraph in normalized.Split('\n'))
        {
            if (paragraph.Length == 0)
            {
                lines.Add("");
                continue;
            }

            string line = "";
            var iter = StringInfo.GetTextElementEnumerator(paragraph);
            while (iter.MoveNext())
            {
                string token = iter.GetTextElement(), candidate = line + token;
                if (line.Length > 0 && MeasureWidth(candidate, bodyFont) > limit)
                {
                    lines.Add(line);
                    line = token;
                }
                else
                    line = candidate;
            }

            lines.Add(line);
        }

        if (lines.Count == 0)
            lines.Add("");
    }

    public bool AllLinesFit()
    {
        return lines.All(x => MeasureWidth(x, bodyFont) <= Width - 24);
    }

    public string RecoveredText
    {
        get
        {
            return String.Concat(lines);
        }
    }

    protected override void OnUnitPaint(PaintEventArgs e)
    {
        base.OnUnitPaint(e);
        firstLine = Math.Max(0, Math.Min(firstLine, Math.Max(0, lines.Count - VisibleLines)));
        for (int i = 0; i < VisibleLines && firstLine + i < lines.Count; i++)
            TextRenderer.DrawText(e.Graphics, lines[firstLine + i], bodyFont, new Rectangle(2, 4 + i * LineHeight, Width - 24, LineHeight), ForeColor, Flags);
        if (Scrollable)
        {
            int track = Math.Max(1, Height - 8), thumb = Math.Max(18, track * VisibleLines / lines.Count);
            int y = 4 + (track - thumb) * firstLine / Math.Max(1, lines.Count - VisibleLines);
            using (var b = new SolidBrush(Color.FromArgb(215, 163, 87)))
                e.Graphics.FillRectangle(b, Width - 10, 4, 6, track);
            using (var b = new SolidBrush(Color.FromArgb(117, 65, 30)))
                e.Graphics.FillRectangle(b, Width - 11, y, 8, thumb);
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        ScrollTo(firstLine - (e.Delta > 0 ? 3 : -3));
    }

    public void ScrollTo(int line)
    {
        firstLine = Math.Max(0, Math.Min(line, Math.Max(0, lines.Count - VisibleLines)));
        Invalidate();
    }

    protected override void OnUnitMouseDown(MouseEventArgs e)
    {
        base.OnUnitMouseDown(e);
        if (!(FindForm() is ReminderToast))
            Focus();
        if (Scrollable && e.X >= Width - 24)
            ScrollTo((int)Math.Round((e.Y - 4.0) / Math.Max(1, Height - 8) * (lines.Count - VisibleLines)));
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Down)
        {
            ScrollTo(firstLine + 1);
            e.Handled = true;
        }

        if (e.KeyCode == Keys.Up)
        {
            ScrollTo(firstLine - 1);
            e.Handled = true;
        }

        if (e.KeyCode == Keys.PageDown)
        {
            ScrollTo(firstLine + VisibleLines);
            e.Handled = true;
        }

        if (e.KeyCode == Keys.PageUp)
        {
            ScrollTo(firstLine - VisibleLines);
            e.Handled = true;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            bodyFont.Dispose();
        base.Dispose(disposing);
    }
}

class ReminderToast : ParchmentForm
{
    readonly System.Windows.Forms.Timer closeTimer;
    readonly Rectangle working;
    protected override Rectangle? ModuleWorkingArea
    {
        get
        {
            return working;
        }
    }

    readonly ReminderText body;
    int idleSeconds;
    public string FullMessage { get; private set; }

    public bool RequiresScrolling
    {
        get
        {
            return body.Scrollable;
        }
    }

    public ReminderText Body
    {
        get
        {
            return body;
        }
    }

    public bool FitsWorkingArea
    {
        get
        {
            return working.Contains(((Control)this).Bounds);
        }
    }

    protected override bool ShowWithoutActivation
    {
        get
        {
            return true;
        }
    }

    protected override bool AllowTitleDrag
    {
        get
        {
            return true;
        }
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int height, uint flags);
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        // Form.TopMost setter activates during CreateHandle on .NET Framework.
        // Set the z-order with SWP_NOACTIVATE instead, without ever taking focus first.
        SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0013);
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var p = base.CreateParams;
            p.ExStyle |= 0x08000000 | 0x00000080 | 0x00000008;
            return p;
        }
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x0021)
        {
            m.Result = new IntPtr(3);
            return;
        } // MA_NOACTIVATE: mouse actions still work.

        base.WndProc(ref m);
    }

    public ReminderToast(string text) : this(text, Screen.PrimaryScreen.WorkingArea)
    {
    }

    public ReminderToast(string text, Rectangle area)
    {
        working = area;
        FullMessage = text ?? "";
        TitleText = "任务提醒";
        Text = "StardewUI - 任务提醒";
        MinimumSize = Size.Empty;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        int margin = Math.Min(24, Math.Max(4, area.Width / 40));
        int maxWidth = Math.Min(720, Math.Max(220, area.Width - margin * 2));
        float size = maxWidth < 420 ? 20 : 24;
        int natural;
        using (var font = PixelFont.Make(size))
            natural = FullMessage.Split('\n').Select(x => ReminderText.MeasureWidth(x, font)).DefaultIfEmpty(0).Max() + 104;
        int width = Math.Min(maxWidth, Math.Max(Math.Min(440, maxWidth), natural));
        int maxHeight = Math.Min(820, Math.Max(210, (int)(area.Height * .72)));
        maxHeight = Math.Min(maxHeight, area.Height - margin * 2);
        body = new ReminderText(FullMessage, Math.Max(120, width - 88), size)
        {
            Name = "ReminderBody",
            Location = new Point(44, 82)
        };
        int available = Math.Max(body.LineHeight, maxHeight - 174);
        int visible = Math.Max(1, Math.Min(body.LineCount, (available - 8) / body.LineHeight));
        body.Height = visible * body.LineHeight + 8;
        int height = 82 + body.Height + 82;
        ClientSize = new Size(width, height);
        Controls.Add(body);
        Location = new Point(Math.Max(area.Left + margin, area.Right - Width - margin), Math.Max(area.Top + margin, area.Bottom - Height - margin));
        if (body.Scrollable)
            Controls.Add(new UnitLabel { Text = "内容较长，可滚动查看", Bounds = new Rectangle(44, body.Bottom + 4, Math.Max(140, width - 88), 22), BackColor = Art.Paper, ForeColor = Art.Ink, Font = PixelFont.Make(16), AutoSize = false });
        ButtonAt("查看任务", width - 190, height - 52, 146, () =>
        {
            Process.Start(Store.Exe, "--todo");
            Close();
        });
        closeTimer = new System.Windows.Forms.Timer
        {
            Interval = 1000
        };
        closeTimer.Tick += (s, e) =>
        {
            // An overflow reminder stays open. Hovering any reminder pauses dismissal.
            if (body.Scrollable || Bounds.Contains(Cursor.Position))
            {
                idleSeconds = 0;
                return;
            }

            idleSeconds++;
            if (idleSeconds >= Math.Min(45, 20 + FullMessage.Length / 20))
                Close();
        };
        closeTimer.Start();
        FormClosed += (s, e) => closeTimer.Dispose();
    }
}
