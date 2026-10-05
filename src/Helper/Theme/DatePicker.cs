// Solar/lunar choice belongs to the date popup. The stored value is always a civil date.
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Globalization;
using System.Diagnostics;
using System.Text.RegularExpressions;

class CalendarDateGrid14 : UnitControl
{
    DateTime month, selected;
    int armed = -99;
    bool lunar;
    public event EventHandler Chosen, Cancelled;
    public DateTime Value
    {
        get
        {
            return selected;
        }
    }

    public bool Lunar
    {
        get
        {
            return lunar;
        }
    }

    public CalendarDateGrid14()
    {
        Size = new Size(364, 404);
        BackColor = Art.Paper;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        SetDate(DateTime.Today);
    }

    public void SetDate(DateTime d)
    {
        selected = d.Date;
        if (lunar && !Lunar15.Supported(selected))
            lunar = false;
        month = lunar ? selected.AddDays(1 - Lunar15.Day(selected)) : new DateTime(selected.Year, selected.Month, 1);
        Invalidate();
    }

    public void SetBasis(bool useLunar)
    {
        if (useLunar && !Lunar15.Supported(selected))
            return;
        lunar = useLunar;
        SetDate(selected);
    }

    int Days
    {
        get
        {
            return lunar ? Lunar15.Days(month) : DateTime.DaysInMonth(month.Year, month.Month);
        }
    }

    public int Hit(Point p)
    {
        if (p.Y >= 352 && p.Y < 396)
        {
            if (p.X >= 14 && p.X < 176)
                return -5;
            if (p.X >= 186 && p.X < 350)
                return -6;
        }

        if (p.Y >= 8 && p.Y < 54)
        {
            if (p.X >= 8 && p.X < 58)
                return -1;
            if (p.X >= 306 && p.X < 356)
                return -2;
        }

        if (p.Y >= 316 && p.Y < 348)
        {
            if (p.X < 160)
                return -3;
            if (p.X >= 240)
                return -4;
        }

        if (p.X < 14 || p.X >= 350 || p.Y < 94 || p.Y >= 310)
            return 0;
        int day = (p.Y - 94) / 36 * 7 + (p.X - 14) / 48 - ((int)month.DayOfWeek + 6) % 7 + 1;
        return day >= 1 && day <= Days ? day : 0;
    }

    protected override void OnUnitPaint(PaintEventArgs e)
    {
        WoodStyle.Frame(e.Graphics, ClientRectangle, true);
        const TextFormatFlags center = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter;
        string title = lunar ? Lunar15.Year(month) + "年" + (Lunar15.IsLeap(month) ? "闰" : "") + CalendarHolidays.LunarMonthName(Lunar15.Month(month)) : month.ToString("yyyy年M月");
        Art.Text(e.Graphics, "<", new Rectangle(12, 10, 40, 42), 24, Art.Ink, center);
        Art.Text(e.Graphics, title, new Rectangle(62, 10, 240, 42), 23, Art.Ink, center);
        Art.Text(e.Graphics, ">", new Rectangle(312, 10, 40, 42), 24, Art.Ink, center);
        string[] names =
        {
            "一",
            "二",
            "三",
            "四",
            "五",
            "六",
            "日"
        };
        for (int n = 0; n < 7; n++)
            Art.Text(e.Graphics, names[n], new Rectangle(14 + n * 48, 58, 44, 30), 18, Art.Ink, center);
        int offset = ((int)month.DayOfWeek + 6) % 7;
        for (int day = 1; day <= Days; day++)
        {
            int n = offset + day - 1;
            var r = new Rectangle(14 + n % 7 * 48, 94 + n / 7 * 36, 44, 32);
            var d = month.AddDays(day - 1);
            if (d == selected)
                using (var b = new SolidBrush(Color.FromArgb(239, 173, 77)))
                    e.Graphics.FillRectangle(b, r);
            if (d == DateTime.Today)
                using (var pen = new Pen(Color.FromArgb(160, 77, 25), 2))
                    e.Graphics.DrawRectangle(pen, r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2);
            Art.Text(e.Graphics, lunar ? CalendarHolidays.LunarDayName(day) : day.ToString(), r, lunar ? 18 : 22, Art.Ink, center);
        }

        Art.Text(e.Graphics, "今天", new Rectangle(20, 318, 108, 28), 18, Art.Ink, center);
        Art.Text(e.Graphics, "取消", new Rectangle(246, 318, 98, 28), 18, Art.Ink, center);
        for (int i = 0; i < 2; i++)
        {
            var r = new Rectangle(i == 0 ? 14 : 186, 352, 164, 42);
            Art.Nine(e.Graphics, "row", r, 1);
            if ((i == 1) == lunar)
                using (var b = new SolidBrush(Color.FromArgb(239, 173, 77)))
                    e.Graphics.FillRectangle(b, r.X + 4, r.Y + 4, r.Width - 8, r.Height - 8);
            Art.Text(e.Graphics, i == 0 ? "阳历（公历）" : "阴历（农历）", r, 18, Art.Ink, center);
        }
    }

    protected override void OnUnitMouseDown(MouseEventArgs e)
    {
        base.OnUnitMouseDown(e);
        armed = e.Button == MouseButtons.Left ? Hit(e.Location) : 0;
    }

    protected override void OnUnitMouseUp(MouseEventArgs e)
    {
        base.OnUnitMouseUp(e);
        int action = armed;
        armed = -99;
        if (e.Button != MouseButtons.Left || action != Hit(e.Location))
            return;
        if (action == -5 || action == -6)
        {
            SetBasis(action == -6);
            return;
        }

        if (action == -1 || action == -2)
        {
            try
            {
                month = lunar ? Lunar15.Calendar.AddMonths(month, action == -1 ? -1 : 1) : month.AddMonths(action == -1 ? -1 : 1);
            }
            catch (ArgumentOutOfRangeException)
            {
            }

            Invalidate();
            return;
        }

        if (action == -4)
        {
            if (Cancelled != null)
                Cancelled(this, EventArgs.Empty);
        }
        else if (action == -3 || action > 0)
        {
            selected = action == -3 ? DateTime.Today : month.AddDays(action - 1);
            if (Chosen != null)
                Chosen(this, EventArgs.Empty);
        }
    }
}

class WoodDate : UnitUserControl
{
    public readonly WoodText Field;
    readonly PixelButton choose;
    ToolStripDropDown popup;
    CalendarDateGrid14 calendar;
    long anchorDismiss;
    bool lunar;
    public event EventHandler DateChanged;
    public string Basis
    {
        get
        {
            return lunar ? "lunar" : "solar";
        }

        set
        {
            DateTime date = Value;
            bool next = value == "lunar";
            if (next && !Lunar15.Supported(date))
                throw new ArgumentException("农历支持1901–2100年。");
            lunar = next;
            Value = date;
        }
    }

    public DateTime Value
    {
        get
        {
            DateTime d;
            if (!lunar)
            {
                if (!DateTime.TryParseExact(Field.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d))
                    throw new ArgumentException("阳历日期请填写 yyyy-MM-dd。");
                return d.Date;
            }

            var m = Regex.Match(Field.Text.Trim(), @"^(\d{4})-(闰?)(\d{1,2})-(\d{1,2})$");
            if (!m.Success)
                throw new ArgumentException("阴历日期请填写 yyyy-MM-dd；闰月例如2023-闰02-15。");
            return Lunar15.ToDate(Int32.Parse(m.Groups[1].Value), Int32.Parse(m.Groups[3].Value), Int32.Parse(m.Groups[4].Value), m.Groups[2].Length > 0);
        }

        set
        {
            if (lunar && !Lunar15.Supported(value))
                throw new ArgumentException("农历日期超出支持范围。");
            Field.Text = lunar ? Lunar15.Year(value).ToString("0000") + "-" + (Lunar15.IsLeap(value) ? "闰" : "") + Lunar15.Month(value).ToString("00") + "-" + Lunar15.Day(value).ToString("00") : value.ToString("yyyy-MM-dd");
            choose.Text = lunar ? "阴历 ▾" : "阳历 ▾";
            if (DateChanged != null)
                DateChanged(this, EventArgs.Empty);
        }
    }

    public void SetLunar(int year, int month, int day, bool leap = false)
    {
        var date = Lunar15.ToDate(year, month, day, leap);
        lunar = true;
        Value = date;
    }

    public WoodDate()
    {
        DoubleBuffered = true;
        BackColor = Art.Paper;
        Field = new WoodText();
        choose = new PixelButton
        {
            Text = "阳历 ▾",
            Name = "DatePickerButton"
        };
        Controls.Add(Field);
        Controls.Add(choose);
        Size = new Size(386, 52);
        Value = DateTime.Today;
        choose.Click += (s, e) => OpenCalendar();
    }

    public ToolStripDropDown CalendarPopup
    {
        get
        {
            return popup;
        }
    }

    public void OpenCalendar()
    {
        if (IsDisposed || Disposing || !Enabled)
            return;
        if (popup != null && popup.Visible)
        {
            popup.Close();
            return;
        }

        if (anchorDismiss != 0 && (Stopwatch.GetTimestamp() - anchorDismiss) / (double)Stopwatch.Frequency < .35)
        {
            anchorDismiss = 0;
            return;
        }

        if (popup == null)
        {
            calendar = new CalendarDateGrid14();
            var host = new ToolStripControlHost(calendar)
            {
                AutoSize = false,
                Size = calendar.Size,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            popup = new ToolStripDropDown
            {
                Name = "WoodDatePopup14",
                AutoClose = true,
                AutoSize = false,
                Size = calendar.Size,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Art.Paper,
                DropShadowEnabled = false
            };
            popup.Items.Add(host);
            calendar.Chosen += (s, e) =>
            {
                lunar = calendar.Lunar;
                Value = calendar.Value;
                popup.Close(ToolStripDropDownCloseReason.ItemClicked);
            };
            calendar.Cancelled += (s, e) => popup.Close();
            popup.Closing += (s, e) =>
            {
                if (e.CloseReason == ToolStripDropDownCloseReason.AppClicked && choose.RectangleToScreen(choose.ClientRectangle).Contains(Cursor.Position))
                    anchorDismiss = Stopwatch.GetTimestamp();
            };
        }

        DateTime initial;
        try
        {
            initial = Value;
        }
        catch
        {
            initial = DateTime.Today;
        }

        UiUnits.Apply(calendar, UiUnits.Factor(this));
        var controlHost = (ToolStripControlHost)popup.Items[0];
        controlHost.Size = ((Control)calendar).Size;
        popup.Size = ((Control)calendar).Size;
        calendar.SetDate(initial);
        calendar.SetBasis(lunar);
        Point at = PointToScreen(new Point(0, Height));
        var area = Screen.FromControl(this).WorkingArea;
        if (at.Y + popup.Height > area.Bottom)
            at.Y = PointToScreen(Point.Empty).Y - popup.Height;
        at.X = Math.Max(area.Left, Math.Min(at.X, area.Right - popup.Width));
        at.Y = Math.Max(area.Top, Math.Min(at.Y, area.Bottom - popup.Height));
        popup.Show(this, UiUnits.ToPixels(this, PointToClient(at)));
    }

    protected override void OnUnitResize(EventArgs e)
    {
        base.OnUnitResize(e);
        if (Field == null)
            return;
        Field.Bounds = new Rectangle(0, 0, Math.Max(1, Width - 94), Height);
        choose.Bounds = new Rectangle(Width - 88, 4, 88, Height - 8);
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (!Visible && popup != null && popup.Visible)
            popup.Close();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && popup != null)
        {
            var owned = popup;
            popup = null;
            if (owned.Visible)
                owned.Close();
            owned.Dispose();
        }

        base.Dispose(disposing);
    }
}

class WoodToggle14 : UnitControl
{
    public float TextSize = 18;
    bool value, armed;
    public event EventHandler CheckedChanged;
    public bool Checked
    {
        get
        {
            return value;
        }

        set
        {
            if (this.value == value)
                return;
            this.value = value;
            Invalidate();
            if (CheckedChanged != null)
                CheckedChanged(this, EventArgs.Empty);
        }
    }

    public WoodToggle14()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        Size = new Size(180, 48);
        BackColor = Art.Paper;
        Cursor = Cursors.Hand;
    }

    protected override void OnUnitPaint(PaintEventArgs e)
    {
        Art.Draw(e.Graphics, value ? "checked" : "unchecked", new Rectangle(0, (Height - 24) / 2, 24, 24));
        Art.Text(e.Graphics, Text, new Rectangle(30, 0, Width - 30, Height), TextSize, Art.Ink);
    }

    protected override void OnUnitMouseDown(MouseEventArgs e)
    {
        base.OnUnitMouseDown(e);
        armed = e.Button == MouseButtons.Left;
    }

    protected override void OnUnitMouseUp(MouseEventArgs e)
    {
        base.OnUnitMouseUp(e);
        bool act = armed;
        armed = false;
        if (act && e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location))
            Checked = !Checked;
    }
}
