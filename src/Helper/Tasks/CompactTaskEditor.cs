// The same task editor can occupy the Agenda skin. State validation/save logic remains shared.
using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

static class CompactTheme
{
    public static void Apply(Control root)
    {
        foreach (Control c in root.Controls)
        {
            var text = c as UnitTextBox;
            if (text != null)
            {
                var old = text.Font;
                text.Font = PixelFont.Make(16);
            }

            var label = c as UnitLabel;
            if (label != null)
            {
                label.Font = PixelFont.Make(14);
                label.AutoEllipsis = false;
            }

            var choice = c as WoodChoice;
            if (choice != null)
                choice.TextSize = 16;
            var toggle = c as WoodToggle14;
            if (toggle != null)
                toggle.TextSize = 14;
            Apply(c);
        }
    }

    public static void Date(WoodDate field, Rectangle box)
    {
        field.Bounds = box;
        field.Field.Bounds = new Rectangle(0, 0, box.Width - 68, box.Height);
        var button = field.Controls.OfType<PixelButton>().Single();
        button.Bounds = new Rectangle(box.Width - 64, 3, 64, box.Height - 6);
        field.Field.Input.Font = PixelFont.Make(14);
    }
}

partial class TaskEditor
{
    public bool Embedded { get; private set; }

    public event Action<TaskItem, bool> InlineSave;
    public event Action InlineDragRequested;
    protected override bool AllowTitleDrag
    {
        get
        {
            return !Embedded;
        }
    }

    public void PrepareEmbedded(Size size)
    {
        if (IsHandleCreated)
            throw new InvalidOperationException("Prepare the editor before creating its window.");
        Embedded = true;
        TopLevel = false;
        ShowInTaskbar = false;
        MinimumSize = Size.Empty;
        TransparencyKey = Color.Empty;
        BackColor = Art.Paper;
        ClientSize = size;
        CompactTheme.Apply(this);
        scroll.Bounds = new Rectangle(14, 50, Width - 28, Height - 102);
        contentWidth = scroll.ContentWidth;
        appearance.UseCompact(contentWidth);
        recurrence.UseCompact(contentWidth);
        LayoutCompact();
        var save = Controls.OfType<PixelButton>().Single(b => b.Text == "保存");
        var cancel = Controls.OfType<PixelButton>().Single(b => b.Text == "取消");
        save.Bounds = new Rectangle(Width / 2 - 86, Height - 44, 78, 32);
        cancel.Bounds = new Rectangle(Width / 2 + 8, Height - 44, 78, 32);
        cancel.Text = "返回";
    }

    void FieldRow(Control label, Control field, int y)
    {
        label.Bounds = new Rectangle(0, y + 2, contentWidth - 144, 40);
        field.Bounds = new Rectangle(contentWidth - 136, y, 136, 42);
    }

    void LayoutCompact()
    {
        if (!Embedded || recurrence == null)
            return;
        int w = contentWidth;
        content.Controls.OfType<UnitLabel>().First(l => l.Text == "图标").Bounds = new Rectangle(0, 0, 54, 22);
        content.Controls.OfType<UnitLabel>().First(l => l.Text == "任务内容").Bounds = new Rectangle(60, 0, w - 60, 22);
        taskIcon.Bounds = new Rectangle(0, 24, 52, 72);
        input.Bounds = new Rectangle(60, 24, w - 60, 72);
        content.Controls.OfType<UnitLabel>().First(l => l.Text == "时间模式").Bounds = new Rectangle(0, 108, w, 22);
        mode.Bounds = new Rectangle(0, 134, w, 42);
        durationPanel.Location = new Point(0, 188);
        durationPanel.Width = w;
        FieldRow(durationTitle, minutes, 0);
        bool pomo = mode.SelectedIndex == 2;
        durationPanel.Height = pomo ? 336 : 48;
        if (pomo)
        {
            FieldRow(pomoOnly[0], rest, 48);
            FieldRow(pomoOnly[2], longRest, 96);
            FieldRow(pomoOnly[4], rounds, 144);
            FieldRow(pomoOnly[6], every, 192);
            FieldRow(pomoOnly[8], transition, 240);
            pomoOnly[10].Bounds = new Rectangle(0, 290, w, 44);
        }

        deadlinePanel.Bounds = new Rectangle(0, 188, w, 146);
        var labels = deadlinePanel.Controls.OfType<UnitLabel>().ToArray();
        labels[0].Bounds = new Rectangle(0, 0, w, 22);
        CompactTheme.Date(date, new Rectangle(0, 26, w, 44));
        int half = (w - 12) / 2;
        labels[1].Bounds = new Rectangle(0, 79, half, 22);
        labels[2].Bounds = new Rectangle(half + 12, 79, half, 22);
        hour.Bounds = new Rectangle(0, 104, half, 40);
        minute.Bounds = new Rectangle(half + 12, 104, half, 40);
        int bottom = mode.SelectedIndex == 0 ? 178 : mode.SelectedIndex == 3 ? deadlinePanel.Bottom : durationPanel.Bottom;
        autoComplete.Width = w;
        autoComplete.Height = 46;
        autoComplete.Text = pomo ? "计划完成后自动划掉" : "到时自动完成并隐藏";
        if (mode.SelectedIndex != 0)
        {
            autoComplete.Top = bottom + 5;
            bottom = autoComplete.Bottom;
        }

        if (mode.SelectedIndex != 3)
        {
            arrangeDate.Bounds = new Rectangle(0, bottom + 8, w, 32);
            CompactTheme.Date(plannedDate, new Rectangle(0, arrangeDate.Bottom + 4, w, 44));
            scheduleHelp.Bounds = new Rectangle(0, plannedDate.Bottom + 5, w, 44);
            bottom = scheduleHelp.Bottom;
        }

        appearance.Top = bottom + 12;
        recurrence.Top = appearance.Bottom + 12;
        help.Bounds = new Rectangle(0, recurrence.Bottom + 12, w, 88);
        error.Bounds = new Rectangle(0, help.Bottom + 4, w, 76);
        scroll.SetHeight(error.Bottom + 8);
    }

    public void ShowInlineError(string message)
    {
        error.Text = message;
        scroll.ScrollControlIntoView(error);
    }

    protected override void OnUnitPaint(PaintEventArgs e)
    {
        if (!Embedded)
        {
            base.OnUnitPaint(e);
            return;
        }

        Art.Nine(e.Graphics, "panel", new Rectangle(3, 4, Width - 6, Height - 8), 2);
        Art.Nine(e.Graphics, "row", new Rectangle(Width / 2 - 85, 2, 170, 40), 2);
        Art.Text(e.Graphics, TitleText, new Rectangle(14, 4, Width - 28, 34), 18, Art.Ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    public event Action<int> InlineResizeRequested;
    int InlineEdge(Point p)
    {
        bool l = p.X < 9, r = p.X > Width - 9, t = p.Y < 9, b = p.Y > Height - 9;
        return l && t ? 4 : r && t ? 5 : l && b ? 7 : r && b ? 8 : l ? 1 : r ? 2 : t ? 3 : b ? 6 : 0;
    }

    protected override void OnUnitMouseMove(MouseEventArgs e)
    {
        base.OnUnitMouseMove(e);
        if (!Embedded)
            return;
        int edge = InlineEdge(e.Location);
        Cursor = edge == 4 || edge == 8 ? Cursors.SizeNWSE : edge == 5 || edge == 7 ? Cursors.SizeNESW : edge == 1 || edge == 2 ? Cursors.SizeWE : edge == 3 || edge == 6 ? Cursors.SizeNS : Cursors.Default;
    }

    protected override void OnUnitMouseDown(MouseEventArgs e)
    {
        if (!Embedded)
        {
            base.OnUnitMouseDown(e);
            return;
        }

        int edge = InlineEdge(e.Location);
        if (e.Button == MouseButtons.Left && edge > 0 && InlineResizeRequested != null)
        {
            InlineResizeRequested(edge);
            return;
        }

        if (e.Button == MouseButtons.Left && e.Y < 42 && InlineDragRequested != null)
            InlineDragRequested();
    }

    protected override void OnUnitMouseUp(MouseEventArgs e)
    {
        if (!Embedded)
            base.OnUnitMouseUp(e);
    }
}
