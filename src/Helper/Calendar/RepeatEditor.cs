// Repetition follows the calendar selected in the date field; no duplicate lunar date editor.
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;

partial class RepeatEditor15 : UnitPanel
{
    readonly WoodChoice frequency, missing, leapPolicy;
    readonly WoodNumber interval;
    readonly WoodToggle14 hasEnd;
    readonly WoodDate until;
    readonly UnitPanel policyPanel, endPanel, weekPanel;
    readonly WoodToggle14[] weekdays;
    readonly UnitLabel basisLabel, note;
    string basis = "solar";
    bool locked;
    public event EventHandler LayoutChanged;
    public string Frequency
    {
        get
        {
            return new[]
            {
                "none",
                "daily",
                "weekly",
                "monthly",
                "yearly"
            }[Math.Max(0, frequency.SelectedIndex)];
        }
    }

    public bool Repeating
    {
        get
        {
            return Frequency != "none";
        }
    }

    public bool Lunar
    {
        get
        {
            return basis == "lunar";
        }
    }

    public RepeatEditor15(int width, TaskItem task, DateTime anchor)
    {
        BackColor = Art.Paper;
        Width = width;
        int col = (width - 28) / 3;
        var rule = task.repeat ?? new RepeatRule15();
        basis = rule.calendar == "lunar" ? "lunar" : "solar";
        LabelAt(this, "重复方式", 0, 0, col);
        LabelAt(this, "每隔多少", col + 14, 0, col);
        LabelAt(this, "跟随日期的历法", 2 * (col + 14), 0, col);
        frequency = Choice(this, "RepeatFrequency", 0, 28, col, new[] { "不重复", "每天", "每周", "每月", "每年" });
        interval = new WoodNumber
        {
            Name = "RepeatInterval",
            Bounds = new Rectangle(col + 14, 28, col, 48),
            Minimum = 1,
            Maximum = 999,
            Value = rule.interval
        };
        Controls.Add(interval);
        basisLabel = new UnitLabel
        {
            Name = "RepeatBasisLabel",
            Bounds = new Rectangle(2 * (col + 14), 28, col, 48),
            Font = PixelFont.Make(22),
            ForeColor = Art.Ink,
            BackColor = Art.Paper,
            TextAlign = ContentAlignment.MiddleLeft
        };
        Controls.Add(basisLabel);
        policyPanel = new UnitPanel
        {
            BackColor = Art.Paper,
            Width = width,
            Height = 84
        };
        Controls.Add(policyPanel);
        int half = (width - 18) / 2;
        LabelAt(policyPanel, "当月没有这一天", 0, 0, half);
        missing = Choice(policyPanel, "MissingDatePolicy", 0, 28, half, new[] { "跳过本月 / 本年", "按当月最后一天" });
        LabelAt(policyPanel, "阴历重复的闰月处理", half + 18, 0, half);
        leapPolicy = Choice(policyPanel, "LunarLeapPolicy", half + 18, 28, half, new[] { "只按普通月", "只在对应闰月", "普通月与闰月都安排" });
        endPanel = new UnitPanel
        {
            BackColor = Art.Paper,
            Width = width,
            Height = 58
        };
        Controls.Add(endPanel);
        hasEnd = new WoodToggle14
        {
            Name = "RepeatHasEnd",
            Text = "循环截止日",
            Bounds = new Rectangle(0, 0, 178, 52),
            Checked = !String.IsNullOrEmpty(rule.untilDate)
        };
        endPanel.Controls.Add(hasEnd);
        until = new WoodDate
        {
            Name = "RepeatUntil",
            Bounds = new Rectangle(186, 0, width - 186, 52),
            Value = String.IsNullOrEmpty(rule.untilDate) ? (anchor.Year < 9999 ? anchor.AddYears(1) : anchor) : Recurrence15.Parse(rule.untilDate)
        };
        endPanel.Controls.Add(until);
        weekPanel = new UnitPanel
        {
            BackColor = Art.Paper,
            Width = width,
            Height = 74
        };
        Controls.Add(weekPanel);
        LabelAt(weekPanel, "每周重复的星期 · 可多选", 0, 0, width);
        weekdays = new WoodToggle14[7];
        string[] names =
        {
            "周一",
            "周二",
            "周三",
            "周四",
            "周五",
            "周六",
            "周日"
        };
        for (int n = 0; n < 7; n++)
        {
            int weekday = (n + 1) % 7;
            var check = new WoodToggle14
            {
                Name = "RepeatWeekday" + weekday,
                Text = names[n],
                Bounds = new Rectangle(n * (width / 7), 28, width / 7, 42),
                Checked = rule.weekdays != null && rule.weekdays.Length > 0 ? rule.weekdays.Contains(weekday) : (int)anchor.DayOfWeek == weekday
            };
            weekdays[n] = check;
            weekPanel.Controls.Add(check);
        }

        note = new UnitLabel
        {
            Name = "RepeatHelp",
            BackColor = Art.Paper,
            ForeColor = Art.Ink,
            Font = PixelFont.Make(18),
            AutoSize = false,
            Width = width,
            Height = 56
        };
        Controls.Add(note);
        frequency.SelectedIndex = Math.Max(0, Array.IndexOf(new[] { "none", "daily", "weekly", "monthly", "yearly" }, rule.frequency));
        missing.SelectedIndex = rule.missingDay == "last" ? 1 : 0;
        leapPolicy.SelectedIndex = Math.Max(0, Array.IndexOf(new[] { "regular", "leap", "both" }, rule.leapMonth));
        frequency.SelectedIndexChanged += (s, e) => Arrange();
        hasEnd.CheckedChanged += (s, e) => until.Enabled = !locked && hasEnd.Checked;
        Arrange();
    }

    static void LabelAt(Control parent, string text, int x, int y, int width)
    {
        parent.Controls.Add(new UnitLabel { Text = text, Bounds = new Rectangle(x, y, width, 24), Font = PixelFont.Make(18), BackColor = Art.Paper, ForeColor = Art.Ink });
    }

    static WoodChoice Choice(Control parent, string name, int x, int y, int width, string[] items)
    {
        var c = new WoodChoice
        {
            Name = name,
            Bounds = new Rectangle(x, y, width, 48),
            Items = items
        };
        parent.Controls.Add(c);
        return c;
    }

    public void SetBasis(string value)
    {
        string next = value == "lunar" ? "lunar" : "solar";
        if (basis == next)
            return;
        basis = next;
        Arrange();
    }

    void Arrange()
    {
        if (note == null)
            return;
        interval.Enabled = !locked && Repeating;
        until.Enabled = !locked && hasEnd.Checked;
        basisLabel.Text = Lunar ? "阴历（农历）" : "阳历（公历）";
        bool policies = Repeating && (Frequency == "monthly" || Frequency == "yearly");
        policyPanel.Visible = policies;
        endPanel.Visible = Repeating;
        leapPolicy.Enabled = !locked && Lunar;
        weekPanel.Visible = Frequency == "weekly";
        int y = 88;
        if (Frequency == "weekly")
        {
            weekPanel.Top = y;
            y += weekPanel.Height + 10;
        }

        if (policies)
        {
            policyPanel.Top = y;
            y += policyPanel.Height + 10;
        }

        if (Repeating)
        {
            endPanel.Top = y;
            y += endPanel.Height + 8;
        }

        note.Top = y;
        note.Text = locked ? "仅编辑本次：系列规则保持不变。" : Lunar ? "阴历日期在上方日期选择器中设置；月 / 年循环按该阴历日期，闰月处理按此处选项。" : Repeating ? "历法跟随日期选择器。重复日期不会自动开始番茄钟或倒计时。" : "不重复：只安排这一次；阳历 / 阴历在日期选择器中切换。";
        Height = note.Bottom + 4;
        if (compact)
            ArrangeCompact();
        if (LayoutChanged != null)
            LayoutChanged(this, EventArgs.Empty);
    }

    public DateTime ResolveAnchor(DateTime value)
    {
        return value.Date;
    }

    public RepeatRule15 Rule(DateTime anchor)
    {
        if (Repeating && !interval.Valid)
            throw new ArgumentException("循环间隔需为1–999。");
        var r = new RepeatRule15
        {
            frequency = Frequency,
            calendar = basis,
            interval = interval.Value,
            startDate = TaskDates14.Key(anchor),
            untilDate = Repeating && hasEnd.Checked ? TaskDates14.Key(until.Value) : null,
            missingDay = missing.SelectedIndex == 1 ? "last" : "skip",
            leapMonth = new[]
            {
                "regular",
                "leap",
                "both"
            }[Math.Max(0, leapPolicy.SelectedIndex)]
        };
        if (Frequency == "weekly")
        {
            r.weekdays = weekdays.Select((c, n) => new { c, n }).Where(v => v.c.Checked).Select(v => (v.n + 1) % 7).ToArray();
            if (r.weekdays.Length == 0)
                throw new ArgumentException("每周循环至少选择一个星期。");
        }

        Recurrence15.Validate(r);
        return r;
    }

    public void LockSeriesRule()
    {
        locked = true;
        foreach (var c in weekdays)
            c.Enabled = false;
        frequency.Enabled = false;
        interval.Enabled = false;
        missing.Enabled = false;
        leapPolicy.Enabled = false;
        hasEnd.Enabled = false;
        until.Enabled = false;
        Arrange();
    }
}
