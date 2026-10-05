// Per-task plans with a shared, persistent long-break rhythm. No wall-clock catch-up loops.
using System;
using System.Linq;
using System.Collections.Generic;

public class PomodoroRhythm
{
    public int completedSinceLongRest;
    public double lastLongRestUtc;
}

static class TaskClock
{
    public static double Now
    {
        get
        {
            return (DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds;
        }
    }

    public static void Normalize(TaskItem t)
    {
        if (String.IsNullOrEmpty(t.mode))
            t.mode = "none";
        if (t.minutes < 1)
            t.minutes = 25;
        if (t.breakMinutes < 1)
            t.breakMinutes = 5;
        if (t.longBreakMinutes < 1)
            t.longBreakMinutes = 20;
        if (t.longBreakEvery < 1)
            t.longBreakEvery = 4;
        if (String.IsNullOrEmpty(t.stage))
            t.stage = "focus";
        t.targetRounds = Math.Max(0, t.targetRounds);
        t.sessions = Math.Max(0, t.sessions);
        if (Double.IsNaN(t.focusSeconds) || Double.IsInfinity(t.focusSeconds) || t.focusSeconds < 0)
            t.focusSeconds = 0;
    }

    public static PomodoroRhythm Rhythm(DesktopState v)
    {
        if (v.pomodoro == null)
            v.pomodoro = new PomodoroRhythm
            {
                completedSinceLongRest = (int)Math.Min(1000000L, v.tasks.Where(x => x.mode == "pomodoro").Sum(x => (long)Math.Max(0, x.sessions)))
            };
        return v.pomodoro;
    }

    public static void Migrate(DesktopState v)
    {
        if (v.version < 5)
            foreach (var t in v.tasks)
                if (t.mode == "pomodoro" && t.sessions > 0)
                    t.focusTimeIncomplete = true;
        foreach (var t in v.tasks)
            Normalize(t);
        Rhythm(v);
        v.version = Math.Max(v.version, 6);
    }

    public static bool IsBreak(TaskItem t)
    {
        return t.stage == "break" || t.stage == "long_break";
    }

    public static bool PlanComplete(TaskItem t)
    {
        return t.mode == "pomodoro" && (t.planEnded || (t.targetRounds > 0 && t.sessions >= t.targetRounds));
    }

    public static double Remaining(TaskItem t, double now)
    {
        Normalize(t);
        return t.running ? Math.Max(0, t.endUtc - now) : Math.Max(0, t.remaining);
    }

    public static bool Due(TaskItem t, double now)
    {
        Normalize(t);
        return !t.done && !t.notified && t.endUtc > 0 && now >= t.endUtc && (t.mode == "deadline" || t.running);
    }

    static void CreditFocus(TaskItem t, double now)
    {
        if (t.mode == "pomodoro" && t.stage == "focus" && t.running)
            t.focusSeconds += Math.Max(0, Math.Min(t.remaining, t.remaining - Math.Max(0, t.endUtc - now)));
    }

    public static void Pause(TaskItem t, double now)
    {
        if (!t.running)
            return;
        CreditFocus(t, now);
        t.remaining = Remaining(t, now);
        t.running = false;
    }

    static double Duration(TaskItem t)
    {
        return 60 * (t.mode == "pomodoro" && IsBreak(t) ? (t.stage == "long_break" ? t.longBreakMinutes : t.breakMinutes) : t.minutes);
    }

    static void Begin(TaskItem t, double now, bool acknowledge)
    {
        if (t.remaining <= 0)
            t.remaining = Duration(t);
        t.endUtc = now + t.remaining;
        t.running = true;
        t.notified = false;
        t.expired = false;
        if (acknowledge)
            t.alertPending = false;
    }

    public static void Start(TaskItem t, double now)
    {
        Normalize(t);
        if (t.done || t.mode == "none" || t.mode == "deadline" || t.running)
            return;
        if (t.mode == "pomodoro" && (t.planEnded || (!IsBreak(t) && PlanComplete(t))))
            return;
        if (t.stage == "complete")
        {
            t.stage = "focus";
            t.remaining = 0;
        }

        Begin(t, now, true);
    }

    public static void StartFor(DesktopState state, TaskItem t, double now)
    {
        Normalize(t);
        if (t.mode == "pomodoro")
        {
            if (t.done || t.planEnded || (!IsBreak(t) && PlanComplete(t)))
                return;
            if (state.tasks.Any(x => !Object.ReferenceEquals(x, t) && !x.done && x.mode == "pomodoro" && x.running))
                throw new InvalidOperationException("已有番茄钟正在运行，请先暂停它；普通倒计时和到点提醒不受影响。");
            if (!t.running && t.stage != "long_break" && (t.stage != "focus" || t.remaining <= 0 || t.endUtc <= 0) && Rhythm(state).completedSinceLongRest >= t.longBreakEvery)
            {
                t.stage = "long_break";
                t.remaining = t.longBreakMinutes * 60;
                t.endUtc = 0;
            }
        }

        Start(t, now);
    }

    public static void Complete(TaskItem t, double now)
    {
        Pause(t, now);
        t.done = true;
        t.completedUtc = now;
        t.remaining = 0;
        if (t.mode == "pomodoro")
            t.stage = "complete";
    }

    public static void Reset(TaskItem t)
    {
        Normalize(t);
        t.done = false;
        t.completedUtc = 0;
        t.running = false;
        t.remaining = t.minutes * 60;
        t.stage = "focus";
        t.notified = false;
        t.expired = false;
        t.alertPending = false;
        t.planEnded = false;
        if (t.mode != "deadline")
            t.endUtc = 0;
        if (t.mode == "pomodoro")
        {
            t.sessions = 0;
            t.focusSeconds = 0;
            t.focusTimeIncomplete = false;
        }
    }

    public static void EndPlan(TaskItem t, double now)
    {
        Pause(t, now);
        t.planEnded = true;
        t.stage = "complete";
        t.remaining = 0;
        t.alertPending = false;
        if (t.autoComplete)
            Complete(t, now);
    }

    public static void AddRound(TaskItem t)
    {
        if (t.mode != "pomodoro")
            return;
        t.done = false;
        t.completedUtc = 0;
        t.targetRounds = Math.Max(t.sessions, t.targetRounds) + 1;
        t.planEnded = false;
        if (t.stage == "complete")
        {
            t.stage = "focus";
            t.remaining = 0;
            t.endUtc = 0;
        }

        t.alertPending = false;
    }

    public static string Expire(TaskItem t)
    {
        var state = new DesktopState();
        state.tasks.Add(t);
        return Expire(state, t, Math.Max(t.endUtc, 0), false);
    }

    public static string Expire(DesktopState state, TaskItem t, double now, bool allowAuto)
    {
        Normalize(t);
        var rhythm = Rhythm(state);
        string message;
        CreditFocus(t, t.endUtc);
        t.running = false;
        t.notified = true;
        t.remaining = 0;
        t.expired = true;
        t.alertPending = true;
        if (t.mode != "pomodoro")
        {
            if (t.autoComplete)
                Complete(t, now);
            return (t.mode == "deadline" ? "已到截止时间。" : "倒计时结束。") + (t.done ? "已自动完成，可在筛选中查看。" : "请检查任务。");
        }

        bool wasFocus = !IsBreak(t);
        if (wasFocus)
        {
            t.sessions++;
            rhythm.completedSinceLongRest++;
            if (PlanComplete(t) && t.autoComplete)
            {
                Complete(t, now);
                return "本次番茄计划已完成（" + t.sessions + " / " + t.targetRounds + " 轮），已自动勾选；可在筛选中查看。";
            }

            bool longRest = rhythm.completedSinceLongRest >= t.longBreakEvery;
            t.stage = longRest ? "long_break" : "break";
            t.remaining = Duration(t);
            message = PlanComplete(t) ? "本次专注计划已完成（" + t.sessions + " / " + t.targetRounds + " 轮）。任务不会自动勾选；可休息、追加一轮或结束。" : "第 " + t.sessions + " 轮专注结束。接下来" + (longRest ? "长休息 " : "短休息 ") + (longRest ? t.longBreakMinutes : t.breakMinutes) + " 分钟。";
        }
        else
        {
            if (t.stage == "long_break")
            {
                rhythm.completedSinceLongRest = 0;
                rhythm.lastLongRestUtc = now;
            }

            if (PlanComplete(t))
            {
                t.stage = "complete";
                t.remaining = 0;
                message = "休息结束，本次专注计划已结束。需要继续时可追加一轮。";
            }
            else
            {
                t.stage = "focus";
                t.remaining = Duration(t);
                message = "休息结束，接下来是第 " + (t.sessions + 1) + " 轮专注。";
            }
        }

        if (t.autoComplete && PlanComplete(t) && t.stage == "complete")
        {
            Complete(t, now);
            message += " 已自动完成，可在筛选中查看。";
        }

        // Never invent unattended rounds after sleep/offline or auto-run beyond the chosen target.
        if (t.autoSwitch && !PlanComplete(t) && t.stage != "complete")
        {
            bool other = state.tasks.Any(x => !Object.ReferenceEquals(x, t) && !x.done && x.mode == "pomodoro" && x.running);
            if (allowAuto && !other)
            {
                Begin(t, now, false);
                message += "\n已自动开始下一阶段。";
            }
            else
                message += "\n本次等待手动开始，避免离线或延迟期间自动累计轮数。";
        }
        else if (!PlanComplete(t))
            message += "\n点击任务上的开始按钮继续。";
        return message;
    }

    public static List<string> Advance(DesktopState state, double now, bool allowAuto)
    {
        var messages = new List<string>();
        foreach (var t in state.tasks.Where(x => Due(x, now)).OrderBy(x => x.endUtc).ToArray())
            messages.Add(t.text + "\n" + Expire(state, t, now, allowAuto && now - t.endUtc <= 10));
        return messages;
    }

    public static string TimeText(double sec)
    {
        var s = TimeSpan.FromSeconds(Math.Max(0, Math.Ceiling(sec)));
        return s.TotalHours >= 1 ? ((int)s.TotalHours) + ":" + s.Minutes.ToString("00") + ":" + s.Seconds.ToString("00") : s.Minutes.ToString("00") + ":" + s.Seconds.ToString("00");
    }

    public static string StageName(TaskItem t)
    {
        return t.stage == "long_break" ? "长休息" : t.stage == "break" ? "短休息" : "专注";
    }

    public static string Label(TaskItem t)
    {
        Normalize(t);
        if (t.done)
            return "已完成";
        if (t.mode == "none")
            return "未设置计时";
        if (t.mode == "deadline")
            return (Now >= t.endUtc ? "已逾期 · " : "截止 · ") + new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(t.endUtc).ToLocalTime().ToString("MM-dd HH:mm");
        if (t.mode != "pomodoro")
            return "倒计时 " + TimeText(Remaining(t, Now)) + (t.running ? " · 进行中" : t.expired ? " · 已到时" : " · 待开始 / 暂停");
        string target = t.targetRounds > 0 ? t.targetRounds.ToString() : "不限";
        if (t.planEnded || t.stage == "complete")
            return "本次计划已结束 · 已完成 " + t.sessions + " / " + target + " 轮";
        string lead = PlanComplete(t) ? "计划已完成 " + t.sessions + " / " + target + " 轮" : "第 " + (IsBreak(t) ? t.sessions : t.sessions + 1) + " / " + target + " 轮";
        return lead + " · " + StageName(t) + " " + TimeText(Remaining(t, Now)) + (t.running ? " · 进行中" : " · 待开始 / 暂停");
    }

    public static string Detail(TaskItem t, DesktopState v)
    {
        if (t.mode != "pomodoro")
            return "";
        double seconds = t.focusSeconds;
        if (t.running && t.stage == "focus")
            seconds += Math.Max(0, Math.Min(t.remaining, t.remaining - Remaining(t, Now)));
        int n = Math.Max(0, t.longBreakEvery - Rhythm(v).completedSinceLongRest);
        return "完成 " + t.sessions + " 轮 · " + (t.focusTimeIncomplete ? "已记录专注 " : "累计专注 ") + TimeText(seconds) + " · " + (n == 0 ? "本组应长休息" : "距长休息 " + n + " 轮") + (t.autoSwitch ? " · 自动" : " · 手动");
    }

    public static bool CanStart(TaskItem t)
    {
        return !t.done && !t.running && !t.planEnded && (!PlanComplete(t) || IsBreak(t));
    }

    public static string PrimaryLabel(TaskItem t, DesktopState v)
    {
        if (t.running)
            return "暂停";
        if (!CanStart(t))
            return "已结束";
        if (t.mode == "pomodoro")
        {
            if (t.stage == "long_break")
                return "长休息";
            if (t.stage == "break")
                return "短休息";
            if ((t.endUtc <= 0 || t.remaining <= 0) && Rhythm(v).completedSinceLongRest >= t.longBreakEvery)
                return "长休息";
        }

        return t.endUtc > 0 && !t.expired ? "继续" : "开始";
    }

    // Merge settings into freshly loaded state. Never replace it with the stale editor snapshot.
    public static void ApplyEdit(DesktopState state, string id, TaskItem draft, bool timingChanged)
    {
        if (id == null)
        {
            state.tasks.Add(draft);
            return;
        }

        var t = state.tasks.FirstOrDefault(x => x.id == id);
        if (t == null)
            return;
        t.text = draft.text;
        t.plannedDate = draft.plannedDate;
        t.icon = draft.icon;
        t.eventKind = draft.eventKind;
        t.eventColor = draft.eventColor;
        t.eventEffect = draft.eventEffect;
        t.repeat = Recurrence15.Copy(draft.repeat);
        t.autoComplete = draft.autoComplete;
        if (!timingChanged)
            return;
        bool changedMode = t.mode != draft.mode;
        if (changedMode || t.mode != "pomodoro")
        {
            Pause(t, Now);
            t.mode = draft.mode;
            t.minutes = draft.minutes;
            t.breakMinutes = draft.breakMinutes;
            t.longBreakMinutes = draft.longBreakMinutes;
            t.longBreakEvery = draft.longBreakEvery;
            t.targetRounds = draft.targetRounds;
            t.autoSwitch = draft.autoSwitch;
            Reset(t);
            if (t.mode == "deadline")
                t.endUtc = draft.endUtc;
            return;
        }

        t.minutes = draft.minutes;
        t.breakMinutes = draft.breakMinutes;
        t.longBreakMinutes = draft.longBreakMinutes;
        t.longBreakEvery = draft.longBreakEvery;
        t.targetRounds = draft.targetRounds;
        t.autoSwitch = draft.autoSwitch;
        if (!t.running && t.endUtc <= 0 && t.stage == "focus")
            t.remaining = t.minutes * 60;
        if (PlanComplete(t) && t.stage == "focus")
        {
            Pause(t, Now);
            t.stage = "complete";
            t.remaining = 0;
        }

        if (!PlanComplete(t) && t.stage == "complete")
        {
            t.stage = "focus";
            t.remaining = 0;
            t.endUtc = 0;
        }
    }
}
