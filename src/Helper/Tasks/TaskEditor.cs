// Parchment task editor: themed scrolling, local recurrence, icons, and explicit completion.
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Web.Script.Serialization;

partial class TaskEditor : ParchmentForm
{
    WoodText input;
    WoodChoice mode, transition;
    WoodNumber minutes, rest, longRest, rounds, every, hour, minute;
    WoodDate date;
    WoodDate plannedDate;
    WoodToggle14 arrangeDate, autoComplete;
    UnitLabel scheduleHelp;
    WoodScroll15 scroll;
    UnitPanel content, durationPanel, deadlinePanel;
    UnitLabel help, error, durationTitle;
    RepeatEditor15 recurrence;
    TaskIconButton15 taskIcon;
    EventAppearanceEditor appearance;
    Control[] pomoOnly;
    TaskItem original;
    int contentWidth;
    public TaskItem Value;
    public bool TimingChanged;
    public TaskEditor(TaskItem item) : this(item, null, false)
    {
    }

    public TaskEditor(TaskItem item, DateTime? plannedDay) : this(item, plannedDay, false)
    {
    }

    public TaskEditor(TaskItem item, DateTime? plannedDay, bool wholeSeries)
    {
        original = item;
        TitleText = item == null ? "添加任务" : "编辑任务";
        Text = "StardewUI - 任务编辑";
        var area = Screen.FromPoint(Cursor.Position).WorkingArea;
        ClientSize = new Size(Math.Min(940, Math.Max(650, area.Width - 32)), Math.Min(780, Math.Max(470, area.Height - 32)));
        var t = item == null ? new TaskItem
        {
            targetRounds = 4
        }

        : Recurrence15.Copy(item);
        TaskClock.Normalize(t);
        scroll = new WoodScroll15
        {
            Name = "EditorScroll",
            Bounds = new Rectangle(42, 76, ClientSize.Width - 84, ClientSize.Height - 152)
        };
        Controls.Add(scroll);
        content = scroll.Body;
        content.Name = "EditorContent";
        contentWidth = scroll.ContentWidth;
        LabelAt(content, "图标", 0, 0, 92, 26, 20);
        LabelAt(content, "任务内容", 100, 0, contentWidth - 100, 26, 24);
        taskIcon = new TaskIconButton15
        {
            Name = "TaskIcon",
            Icon = t.icon,
            Bounds = new Rectangle(0, 32, 86, 98)
        };
        content.Controls.Add(taskIcon);
        input = new WoodText(true)
        {
            Name = "TaskText",
            Bounds = new Rectangle(100, 32, contentWidth - 100, 98),
            Text = t.text ?? ""
        };
        content.Controls.Add(input);
        LabelAt(content, "时间模式", 0, 144, contentWidth, 26, 24);
        mode = new WoodChoice
        {
            Name = "TimingMode",
            Bounds = new Rectangle(0, 174, contentWidth, 48),
            Items = new[]
            {
                "不设时间",
                "倒计时",
                "番茄时钟",
                "截止时间 / 到点提醒"
            }
        };
        content.Controls.Add(mode);
        durationPanel = new UnitPanel
        {
            Name = "DurationPanel",
            Bounds = new Rectangle(0, 240, contentWidth, 214),
            BackColor = Art.Paper
        };
        content.Controls.Add(durationPanel);
        int gap = 18, col = (contentWidth - 2 * gap) / 3, x2 = col + gap, x3 = 2 * (col + gap);
        durationTitle = LabelAt(durationPanel, "专注（分钟）", 0, 0, col, 24, 18);
        minutes = Number(durationPanel, "FocusMinutes", 0, 28, col, 1, 1440, t.minutes);
        var shortLabel = LabelAt(durationPanel, "短休息（分钟）", x2, 0, col, 24, 18);
        rest = Number(durationPanel, "BreakMinutes", x2, 28, col, 1, 120, t.breakMinutes);
        var longLabel = LabelAt(durationPanel, "长休息（分钟）", x3, 0, col, 24, 18);
        longRest = Number(durationPanel, "LongBreakMinutes", x3, 28, col, 1, 120, t.longBreakMinutes);
        var roundLabel = LabelAt(durationPanel, "计划轮数（0 = 不限）", 0, 88, col, 24, 18);
        rounds = Number(durationPanel, "TargetRounds", 0, 116, col, 0, 999, t.mode == "pomodoro" ? t.targetRounds : 4);
        var everyLabel = LabelAt(durationPanel, "每几轮长休息", x2, 88, col, 24, 18);
        every = Number(durationPanel, "LongBreakEvery", x2, 116, col, 1, 24, t.longBreakEvery);
        var transitionLabel = LabelAt(durationPanel, "阶段切换", x3, 88, col, 24, 18);
        transition = new WoodChoice
        {
            Name = "AutoSwitch",
            Bounds = new Rectangle(x3, 116, col, 48),
            Items = new[]
            {
                "手动确认",
                "自动切换"
            },
            SelectedIndex = t.autoSwitch ? 1 : 0
        };
        durationPanel.Controls.Add(transition);
        var rhythm = LabelAt(durationPanel, "轮数只计算专注；长休息间隔跨任务累计。", 0, 180, contentWidth, 30, 18);
        pomoOnly = new Control[]
        {
            shortLabel,
            rest,
            longLabel,
            longRest,
            roundLabel,
            rounds,
            everyLabel,
            every,
            transitionLabel,
            transition,
            rhythm
        };
        deadlinePanel = new UnitPanel
        {
            Name = "DeadlinePanel",
            Bounds = new Rectangle(0, 240, contentWidth, 84),
            BackColor = Art.Paper
        };
        content.Controls.Add(deadlinePanel);
        int dw = contentWidth / 2 - 12, hx = dw + 18, hw = (contentWidth - hx - 18) / 2, mx = hx + hw + 18;
        LabelAt(deadlinePanel, "日期（阳历 / 阴历）", 0, 0, dw, 24, 18);
        LabelAt(deadlinePanel, "时", hx, 0, hw, 24, 18);
        LabelAt(deadlinePanel, "分", mx, 0, hw, 24, 18);
        DateTime d = t.mode == "deadline" && t.endUtc > 0 ? new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(t.endUtc).ToLocalTime() : DateTime.Now.AddHours(1);
        date = new WoodDate
        {
            Name = "DeadlineDate",
            Bounds = new Rectangle(0, 28, dw, 52),
            Value = d
        };
        deadlinePanel.Controls.Add(date);
        hour = Number(deadlinePanel, "DeadlineHour", hx, 28, hw, 0, 23, d.Hour);
        minute = Number(deadlinePanel, "DeadlineMinute", mx, 28, hw, 0, 59, d.Minute);
        autoComplete = new WoodToggle14
        {
            Name = "AutoComplete",
            Text = "到时自动完成并隐藏",
            Width = contentWidth,
            Height = 40,
            Checked = t.autoComplete
        };
        content.Controls.Add(autoComplete);
        var assigned = plannedDay ?? TaskDates14.ForTask(t);
        arrangeDate = new WoodToggle14
        {
            Name = "ArrangeDate",
            Text = "安排到日期",
            Width = 174,
            Height = 52,
            Checked = assigned.HasValue
        };
        content.Controls.Add(arrangeDate);
        plannedDate = new WoodDate
        {
            Name = "PlannedDate",
            Bounds = new Rectangle(184, 0, Math.Min(430, contentWidth - 184), 52),
            Value = assigned ?? DateTime.Today,
            Enabled = assigned.HasValue
        };
        content.Controls.Add(plannedDate);
        arrangeDate.CheckedChanged += (s, e) => plannedDate.Enabled = arrangeDate.Checked;
        scheduleHelp = LabelAt(content, "安排日期不会自动启动番茄或倒计时。", 0, 0, contentWidth, 30, 18);
        recurrence = new RepeatEditor15(contentWidth, t, assigned ?? d.Date)
        {
            Name = "RepeatEditor"
        };
        content.Controls.Add(recurrence);
        string dateBasis = t.repeat != null && t.repeat.calendar == "lunar" ? "lunar" : "solar";
        if (dateBasis == "lunar")
        {
            date.Basis = "lunar";
            plannedDate.Basis = "lunar";
        }

        date.DateChanged += (s, e) => ModeChanged();
        plannedDate.DateChanged += (s, e) => ModeChanged();
        appearance = new EventAppearanceEditor(contentWidth, t);
        content.Controls.Add(appearance);
        appearance.KindChanged += (s, e) =>
        {
            if (original == null && (appearance.Kind == "birthday" || appearance.Kind == "anniversary"))
            {
                arrangeDate.Checked = true;
                var choice = (WoodChoice)recurrence.Controls.Find("RepeatFrequency", true)[0];
                if (choice.SelectedIndex == 0)
                    choice.SelectedIndex = 4;
                if (appearance.Kind == "birthday" && String.IsNullOrEmpty(taskIcon.Icon))
                {
                    taskIcon.Icon = "stardew:object-221";
                    taskIcon.Invalidate();
                }
            }

            ModeChanged();
        };
        help = LabelAt(content, "", 0, 0, contentWidth, 54, 18);
        error = LabelAt(content, "", 0, 0, contentWidth, 54, 18);
        error.ForeColor = Color.FromArgb(172, 54, 27);
        ButtonAt("保存", ClientSize.Width - 278, ClientSize.Height - 66, 108, Save);
        ButtonAt("取消", ClientSize.Width - 158, ClientSize.Height - 66, 108, Close);
        mode.SelectedIndexChanged += (s, e) => ModeChanged();
        recurrence.LayoutChanged += (s, e) => ModeChanged();
        mode.SelectedIndex = Math.Max(0, Array.IndexOf(new[] { "none", "countdown", "pomodoro", "deadline" }, t.mode));
        ModeChanged();
        if (item != null && !String.IsNullOrEmpty(item.seriesId) && !wholeSeries)
            recurrence.LockSeriesRule();
        Shown += (s, e) => input.Input.Focus();
    }

    static WoodNumber Number(Control parent, string name, int x, int y, int width, int min, int max, int value)
    {
        var n = new WoodNumber
        {
            Name = name,
            Minimum = min,
            Maximum = max,
            Bounds = new Rectangle(x, y, width, 48),
            Value = Math.Max(min, Math.Min(max, value))
        };
        parent.Controls.Add(n);
        return n;
    }

    static UnitLabel LabelAt(Control parent, string text, int x, int y, int width, int height, int size)
    {
        var l = new UnitLabel
        {
            Text = text,
            Bounds = new Rectangle(x, y, width, height),
            BackColor = Art.Paper,
            ForeColor = Art.Ink,
            Font = PixelFont.Make(size),
            AutoEllipsis = false
        };
        parent.Controls.Add(l);
        return l;
    }

    void ModeChanged()
    {
        if (recurrence == null || help == null)
            return;
        recurrence.SetBasis(mode.SelectedIndex == 3 ? date.Basis : plannedDate.Basis);
        bool pomo = mode.SelectedIndex == 2;
        durationPanel.Visible = mode.SelectedIndex == 1 || pomo;
        durationPanel.Height = pomo ? 214 : 84;
        deadlinePanel.Visible = mode.SelectedIndex == 3;
        durationTitle.Text = pomo ? "专注（分钟）" : "倒计时（分钟）";
        foreach (var c in pomoOnly)
            c.Visible = pomo;
        int bottom = mode.SelectedIndex == 0 ? 232 : pomo ? 454 : 324;
        autoComplete.Visible = mode.SelectedIndex != 0;
        autoComplete.Text = pomo ? "整套番茄计划结束后自动完成并隐藏" : "计时到点后自动完成并隐藏";
        if (mode.SelectedIndex != 0)
        {
            autoComplete.Top = bottom + 8;
            bottom = autoComplete.Bottom + 4;
        }

        bool schedule = mode.SelectedIndex != 3;
        arrangeDate.Visible = schedule;
        plannedDate.Visible = schedule;
        scheduleHelp.Visible = schedule;
        if (schedule)
        {
            arrangeDate.Top = bottom + 8;
            plannedDate.Top = arrangeDate.Top;
            scheduleHelp.Top = plannedDate.Bottom + 4;
            bottom = scheduleHelp.Bottom + 8;
            if (recurrence.Repeating || recurrence.Lunar)
                arrangeDate.Checked = true;
            plannedDate.Enabled = arrangeDate.Checked;
            arrangeDate.Enabled = !recurrence.Repeating;
        }

        date.Enabled = true;
        appearance.Top = bottom + 12;
        recurrence.Top = appearance.Bottom + 8;
        help.Top = recurrence.Bottom + 12;
        error.Top = help.Bottom + 6;
        scroll.SetHeight(error.Bottom + 8);
        help.Text = pomo ? "每段专注 / 休息仍会提醒；做满计划才自动完成。0轮不限需手动结束。新时长从下一阶段生效。" : mode.SelectedIndex == 0 ? "普通待办手动勾选。循环中的每一天独立完成，已完成默认隐藏，可在筛选中显示。" : "保存后生效；倒计时仍需在日志点击开始。关闭自动完成可仅提醒。";
        error.Text = "";
        if (Embedded)
            LayoutCompact();
    }

    void Save()
    {
        try
        {
            if (input.Text.Trim().Length == 0)
                throw new ArgumentException("请填写任务内容。");
            string m = new[]
            {
                "none",
                "countdown",
                "pomodoro",
                "deadline"
            }[mode.SelectedIndex];
            if ((m == "countdown" || m == "pomodoro") && !minutes.Valid)
                throw new ArgumentException("专注 / 倒计时需为1–1440分钟。");
            if (m == "pomodoro" && (!rest.Valid || !longRest.Valid || !every.Valid || !rounds.Valid))
                throw new ArgumentException("休息1–120分钟，间隔1–24轮，计划0–999轮。");
            recurrence.SetBasis(m == "deadline" ? date.Basis : plannedDate.Basis);
            DateTime anchor = m == "deadline" ? date.Value : (arrangeDate.Checked || recurrence.Repeating || recurrence.Lunar ? plannedDate.Value : DateTime.Today);
            var repeat = recurrence.Rule(anchor);
            double end = 0;
            string plan = m == "deadline" || (!arrangeDate.Checked && !recurrence.Repeating && !recurrence.Lunar) ? null : TaskDates14.Key(anchor);
            if (m == "deadline")
            {
                if (!hour.Valid || !minute.Valid)
                    throw new ArgumentException("小时0–23，分钟0–59。");
                DateTime local = anchor.AddHours(hour.Value).AddMinutes(minute.Value);
                end = (local.ToUniversalTime() - new DateTime(1970, 1, 1)).TotalSeconds;
                if (end <= TaskClock.Now && !recurrence.Repeating && (original == null || original.mode != "deadline" || Math.Abs(original.endUtc - end) > 1))
                    throw new ArgumentException("截止时间需晚于当前时间。");
            }

            Value = original == null ? new TaskItem
            {
                id = Guid.NewGuid().ToString("N"),
                created = DateTime.Now.ToString("s"),
                targetRounds = 4
            }

            : Recurrence15.Copy(original);
            int focus = m == "countdown" || m == "pomodoro" ? minutes.Value : Value.minutes;
            int pause = m == "pomodoro" ? rest.Value : Value.breakMinutes, longMinutes = m == "pomodoro" ? longRest.Value : Value.longBreakMinutes;
            int gap = m == "pomodoro" ? every.Value : Value.longBreakEvery, target = m == "pomodoro" ? rounds.Value : Value.targetRounds;
            bool auto = m == "pomodoro" ? transition.SelectedIndex == 1 : Value.autoSwitch;
            TimingChanged = Value.mode != m || Value.minutes != focus || Value.breakMinutes != pause || Value.longBreakMinutes != longMinutes || Value.longBreakEvery != gap || Value.targetRounds != target || Value.autoSwitch != auto || (m == "deadline" && Math.Abs(Value.endUtc - end) > 1);
            Value.plannedDate = plan;
            Value.text = input.Text.Trim();
            Value.icon = taskIcon.Icon;
            Value.eventKind = appearance.Kind;
            Value.eventColor = appearance.ColorValue;
            Value.eventEffect = appearance.Effect;
            Value.repeat = repeat;
            Value.autoComplete = autoComplete.Checked;
            Value.mode = m;
            Value.minutes = focus;
            Value.breakMinutes = pause;
            Value.longBreakMinutes = longMinutes;
            Value.longBreakEvery = gap;
            Value.targetRounds = target;
            Value.autoSwitch = auto;
            if (original == null)
                TaskClock.Reset(Value);
            if (m == "deadline")
                Value.endUtc = end;
            if (Embedded)
            {
                if (InlineSave != null)
                    InlineSave(Value, TimingChanged);
            }
            else
            {
                DialogResult = DialogResult.OK;
                Close();
            }
        }
        catch (Exception ex)
        {
            error.Text = ex.Message;
            scroll.ScrollControlIntoView(error);
        }
    }
}
