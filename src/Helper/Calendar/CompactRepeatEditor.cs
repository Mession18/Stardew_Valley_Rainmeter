// Reflow existing recurrence controls instead of clipping or shrinking the entire form.
using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

partial class RepeatEditor15
{
    bool compact;
    public void UseCompact(int width)
    {
        compact = true;
        Width = width;
        CompactTheme.Apply(this);
        Arrange();
    }

    void ArrangeCompact()
    {
        int w = Width;
        var labels = Controls.OfType<UnitLabel>().Where(l => l != note && l != basisLabel).ToArray();
        labels[0].Bounds = new Rectangle(0, 0, w, 22);
        frequency.Bounds = new Rectangle(0, 25, w, 42);
        labels[1].Bounds = new Rectangle(0, 77, w - 140, 32);
        interval.Bounds = new Rectangle(w - 132, 73, 132, 42);
        labels[2].Visible = false;
        basisLabel.Bounds = new Rectangle(0, 119, w, 28);
        basisLabel.Font = PixelFont.Make(14);
        basisLabel.Text = Lunar ? "跟随所选日期 · 阴历" : "跟随所选日期 · 阳历";
        weekPanel.Width = w;
        weekPanel.Height = 134;
        weekPanel.Controls.OfType<UnitLabel>().First().Bounds = new Rectangle(0, 0, w, 24);
        for (int n = 0; n < weekdays.Length; n++)
            weekdays[n].Bounds = new Rectangle(n % 3 * (w / 3), 29 + n / 3 * 34, w / 3, 32);
        policyPanel.Width = w;
        policyPanel.Height = 156;
        var policies = policyPanel.Controls.OfType<UnitLabel>().ToArray();
        policies[0].Bounds = new Rectangle(0, 0, w, 22);
        missing.Bounds = new Rectangle(0, 26, w, 42);
        policies[1].Bounds = new Rectangle(0, 80, w, 22);
        leapPolicy.Bounds = new Rectangle(0, 106, w, 42);
        endPanel.Width = w;
        endPanel.Height = 84;
        hasEnd.Bounds = new Rectangle(0, 0, w, 32);
        CompactTheme.Date(until, new Rectangle(0, 36, w, 44));
        int y = 158;
        if (Frequency == "weekly")
        {
            weekPanel.Top = y;
            y += weekPanel.Height + 8;
        }

        if (Repeating && (Frequency == "monthly" || Frequency == "yearly"))
        {
            policyPanel.Top = y;
            y += policyPanel.Height + 8;
        }

        if (Repeating)
        {
            endPanel.Top = y;
            y += endPanel.Height + 8;
        }

        note.Bounds = new Rectangle(0, y, w, 88);
        Height = note.Bottom + 4;
    }
}

partial class EventAppearanceEditor
{
    public void UseCompact(int width)
    {
        Width = width;
        Height = 218;
        CompactTheme.Apply(this);
        var labels = Controls.OfType<UnitLabel>().Where(l => l != customLabel).ToArray();
        WoodChoice[] fields =
        {
            kind,
            color,
            effect
        };
        for (int n = 0; n < fields.Length; n++)
        {
            labels[n].Bounds = new Rectangle(0, n * 48 + 4, 76, 34);
            fields[n].Bounds = new Rectangle(82, n * 48, width - 82, 42);
        }

        customLabel.Bounds = new Rectangle(0, 148, width, 22);
        custom.Bounds = new Rectangle(0, 174, width, 42);
    }
}
