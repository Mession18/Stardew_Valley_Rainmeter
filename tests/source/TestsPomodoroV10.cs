// Deterministic state-machine tests and real WinForms layout checks in an isolated data directory.
using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Web.Script.Serialization;

static class TestsPomodoroV10
{
    static string folder;
    static int checks;
    static void Check(bool ok, string name)
    {
        if (!ok)
            throw new Exception("Pomodoro test: " + name);
        checks++;
        File.AppendAllText(Path.Combine(folder, "result.txt"), "PASS: " + name + "\n");
    }

    static TaskItem Task(string id, int target = 4, bool auto = false)
    {
        return new TaskItem
        {
            id = id,
            text = "番茄计划测试",
            mode = "pomodoro",
            minutes = 25,
            breakMinutes = 5,
            longBreakMinutes = 20,
            longBreakEvery = 4,
            targetRounds = target,
            autoSwitch = auto,
            autoComplete = false
        };
    }

    static DesktopState State(params TaskItem[] tasks)
    {
        return new DesktopState
        {
            tasks = tasks.ToList(),
            pomodoro = new PomodoroRhythm()
        };
    }

    static void Complete(DesktopState v, TaskItem t, bool auto = true)
    {
        Check(TaskClock.Advance(v, t.endUtc, auto).Count == 1, "one boundary creates one reminder");
    }

    public static void Run()
    {
        string previous = Store.Data;
        folder = Path.Combine(Store.Root, "tests", "results", "pomodoro-v10-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
        Directory.CreateDirectory(folder);
        Directory.CreateDirectory(Path.Combine(folder, "icons"));
        Store.Data = folder;
        try
        {
            ManualPlan();
            LongBreaks();
            Automatic();
            Persistence();
            ReadContention();
            Editor();
            File.WriteAllText(Path.Combine(folder, "PASS.json"), new JavaScriptSerializer().Serialize(new { checks = checks, realUserDataTouched = false, stateMachine = "passed", editor = "passed" }));
            File.WriteAllText(Path.Combine(Store.Root, "docs", "latest-pomodoro-tests.txt"), folder);
        }
        finally
        {
            Store.Data = previous;
        }
    }

    static void ManualPlan()
    {
        var t = Task("two", 2);
        var v = State(t);
        TaskClock.StartFor(v, t, 100);
        Check(!TaskClock.Due(t, 1599) && TaskClock.Due(t, 1600), "deadline exact boundary");
        Complete(v, t);
        Check(t.sessions == 1 && t.stage == "break" && !t.running && t.remaining == 300 && t.focusSeconds == 1500, "first round and short break wait for confirmation");
        Check(TaskClock.Advance(v, 90000, true).Count == 0, "waiting phase cannot accrue unattended rounds");
        TaskClock.StartFor(v, t, 2000);
        Complete(v, t);
        Check(t.sessions == 1 && t.stage == "focus", "rest is not a focus round");
        TaskClock.StartFor(v, t, 3000);
        Complete(v, t);
        Check(TaskClock.PlanComplete(t) && t.sessions == 2 && !t.running && !t.done && t.focusSeconds == 3000, "target completes plan, not the task");
        TaskClock.StartFor(v, t, 5000);
        Check(t.stage == "break" && t.running, "final optional rest can be started explicitly");
        Complete(v, t);
        Check(t.stage == "complete" && !t.running, "final rest cannot auto-start extra focus");
        TaskClock.AddRound(t);
        Check(t.targetRounds == 3 && t.sessions == 2 && t.focusSeconds == 3000, "append keeps previous rounds and recorded effort");
        TaskClock.StartFor(v, t, 6000);
        Check(t.running && t.stage == "focus", "appended round can start");
        TaskClock.Pause(t, 6100);
        Check(t.remaining == 1400 && t.focusSeconds == 3100, "pause credits only elapsed focus");
        TaskClock.StartFor(v, t, 7000);
        Complete(v, t);
        Check(t.focusSeconds == 4500 && t.sessions == 3, "resume does not double-count effort");
        int rhythm = v.pomodoro.completedSinceLongRest;
        TaskClock.Reset(t);
        Check(t.sessions == 0 && t.focusSeconds == 0 && !t.planEnded && v.pomodoro.completedSinceLongRest == rhythm, "reset affects plan, not global long-rest rhythm");
        TaskClock.EndPlan(t, 9000);
        Check(t.planEnded && !t.done && !t.running, "ending plan is not completing task");
    }

    static void LongBreaks()
    {
        var t = Task("four", 5);
        var v = State(t);
        double now = 100;
        for (int n = 1; n <= 4; n++)
        {
            TaskClock.StartFor(v, t, now);
            Complete(v, t);
            Check(t.sessions == n, "count completed focus round " + n);
            now = t.endUtc + 10;
            if (n < 4)
            {
                TaskClock.StartFor(v, t, now);
                Complete(v, t);
                now = t.endUtc + 10;
            }
        }

        Check(t.stage == "long_break" && t.remaining == 1200 && v.pomodoro.completedSinceLongRest == 4, "fourth round goes directly to long rest, not short plus long");
        TaskClock.StartFor(v, t, now);
        Complete(v, t);
        Check(v.pomodoro.completedSinceLongRest == 0 && t.stage == "focus", "completed long rest resets shared interval");
        var a = Task("a", 1);
        var b = Task("b", 0);
        v = State(a, b);
        TaskClock.StartFor(v, a, 100);
        Complete(v, a);
        for (int n = 1; n <= 3; n++)
        {
            TaskClock.StartFor(v, b, 10000 * n);
            Complete(v, b);
            if (n < 3)
            {
                TaskClock.StartFor(v, b, 10000 * n + 2000);
                Complete(v, b);
            }
        }

        Check(b.stage == "long_break" && a.sessions == 1 && b.sessions == 3, "long-rest count follows task A to task B");
        var c = Task("c", 0);
        v.tasks.Add(c);
        TaskClock.StartFor(v, c, 50000);
        Check(c.stage == "long_break" && c.running && c.sessions == 0, "new task respects an outstanding long break");
        bool refused = false;
        try
        {
            TaskClock.StartFor(v, b, 50000);
        }
        catch (InvalidOperationException)
        {
            refused = true;
        }

        Check(refused, "two pomodoros cannot run at once");
    }

    static void Automatic()
    {
        var t = Task("auto", 2, true);
        var v = State(t);
        TaskClock.StartFor(v, t, 100);
        Complete(v, t);
        Check(t.running && t.stage == "break" && t.alertPending && !t.notified, "auto starts short rest while retaining unread notification");
        t.alertPending = false;
        Complete(v, t);
        Check(t.running && t.stage == "focus" && t.sessions == 1, "auto rest begins second focus, not another rest count");
        Complete(v, t);
        Check(t.sessions == 2 && TaskClock.PlanComplete(t) && !t.running && !t.done, "automatic mode stops at the target");
        t = Task("offline", 0, true);
        v = State(t);
        TaskClock.StartFor(v, t, 100);
        TaskClock.Advance(v, 20000, true);
        Check(t.sessions == 1 && !t.running && t.stage == "break", "late processing never fast-forwards multiple rounds");
        t = Task("gap", 0, true);
        v = State(t);
        TaskClock.StartFor(v, t, 100);
        TaskClock.Advance(v, t.endUtc, false);
        Check(!t.running, "service interruption suppresses automatic continuation");
        t = Task("unlimited", 0, true);
        v = State(t);
        t.longBreakEvery = 1;
        TaskClock.StartFor(v, t, 100);
        Complete(v, t);
        Check(t.stage == "long_break" && t.running && !TaskClock.PlanComplete(t), "zero target means unlimited; interval of one supported");
        t.done = true;
        Check(!TaskClock.Due(t, t.endUtc + 1), "completed tasks never alert");
        var plain = new TaskItem
        {
            id = "countdown",
            mode = "countdown",
            minutes = 1
        };
        v = State(plain);
        TaskClock.StartFor(v, plain, 100);
        Complete(v, plain);
        Check(plain.expired && !plain.running && plain.alertPending, "ordinary countdown remains a one-shot reminder");
    }

    static void Persistence()
    {
        var json = new JavaScriptSerializer();
        var old = Task("legacy", 0);
        old.minutes = 1;
        old.breakMinutes = 1;
        old.sessions = 1;
        old.stage = "break";
        old.remaining = 58.86295986175537;
        var legacy = new DesktopState
        {
            version = 4,
            tasks = new List<TaskItem>
            {
                old
            }
        };
        File.WriteAllText(Path.Combine(Store.Data, "desktop.json"), json.Serialize(legacy));
        var restored = Store.Load();
        var t = restored.tasks[0];
        Check(t.remaining == old.remaining && t.stage == "break" && t.sessions == 1 && !t.running && t.targetRounds == 0, "legacy phase, partial remaining, count and unlimited target preserved");
        Check(t.focusTimeIncomplete && t.focusSeconds == 0 && restored.pomodoro.completedSinceLongRest == 1, "historical minutes not invented; existing completed round enrolled");
        Store.Update(v =>
        {
            v.tasks[0].targetRounds = 6;
            v.tasks[0].autoSwitch = true;
            v.pomodoro.completedSinceLongRest = 3;
        });
        restored = Store.Load();
        Check(restored.tasks[0].targetRounds == 6 && restored.tasks[0].autoSwitch && restored.pomodoro.completedSinceLongRest == 3, "settings and shared rhythm survive JSON reload");
        t = restored.tasks[0];
        var draft = json.Deserialize<TaskItem>(json.Serialize(t));
        draft.text = "只修改文字";
        t.sessions = 2;
        t.alertPending = true;
        t.remaining = 40;
        TaskClock.ApplyEdit(restored, t.id, draft, false);
        Check(t.sessions == 2 && t.alertPending && t.remaining == 40 && t.text == draft.text, "text edit does not overwrite a concurrent phase change");
        draft.minutes = 30;
        draft.targetRounds = 8;
        TaskClock.ApplyEdit(restored, t.id, draft, true);
        Check(t.sessions == 2 && t.remaining == 40 && t.alertPending && t.minutes == 30 && t.targetRounds == 8, "pomodoro settings edit preserves current remaining and reminders");
        TaskClock.Reset(t);
        Check(t.remaining == 1800 && t.sessions == 0 && restored.pomodoro.completedSinceLongRest == 3, "explicit reset applies new focus duration without clearing shared count");
    }

    static void ReadContention()
    {
        string path = Path.Combine(Store.Data, "desktop.json");
        Exception failure = null;
        DesktopState loaded = null;
        using (var started = new System.Threading.ManualResetEvent(false))
        {
            var blocker = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None);
            var worker = new System.Threading.Thread(() =>
            {
                started.Set();
                try
                {
                    loaded = Store.Load();
                }
                catch (Exception ex)
                {
                    failure = ex;
                }
            });
            try
            {
                worker.Start();
                started.WaitOne(1000);
                System.Threading.Thread.Sleep(80);
            }
            finally
            {
                blocker.Dispose();
            }

            Check(worker.Join(2000) && failure == null && loaded != null, "state reader recovers from temporary exclusive lock without resetting data");
        }
    }

    static T Find<T>(Control parent, string name)
        where T : Control
    {
        return (T)parent.Controls.Find(name, true).Single();
    }

    static void Capture(Form f, string name)
    {
        using (var image = new Bitmap(f.Width, f.Height))
        {
            f.DrawToBitmap(image, new Rectangle(0, 0, image.Width, image.Height));
            image.Save(Path.Combine(folder, name + ".png"));
        }
    }

    static void Layout(Control parent)
    {
        var themed = parent as WoodScroll15;
        if (themed != null)
        {
            Check(!themed.AutoScroll && !themed.HorizontalScroll.Visible && !themed.VerticalScroll.Visible, "theme viewport has no native scrollbar");
            Check(themed.Body.Width <= themed.Width - 22 && themed.Offset >= 0 && themed.Offset <= themed.Maximum, "theme content fits horizontal viewport and valid scroll offset");
            Layout(themed.Body);
            return;
        }

        var visible = parent.Controls.Cast<Control>().Where(c => c.Visible).ToArray();
        var scroll = parent as ScrollableControl;
        int width = parent.ClientSize.Width, height = parent.ClientSize.Height;
        if (scroll != null && scroll.AutoScroll)
        {
            width = Math.Max(width, scroll.DisplayRectangle.Width);
            height = Math.Max(height, scroll.DisplayRectangle.Height);
        }

        for (int i = 0; i < visible.Length; i++)
        {
            var c = visible[i];
            Check(c.Left >= 0 && c.Top >= 0 && c.Right <= width && c.Bottom <= height, "inside " + parent.Name + " / " + c.Name);
            for (int j = i + 1; j < visible.Length; j++)
                Check(!c.Bounds.IntersectsWith(visible[j].Bounds), "no visible controls overlap: " + c.Name + " / " + visible[j].Name);
            Layout(c);
        }
    }

    static void Editor()
    {
        using (var f = new TaskEditor(null))
        {
            f.Show();
            Application.DoEvents();
            Find<WoodText>(f, "TaskText").Text = "整理家庭网络方案";
            for (int mode = 0; mode < 4; mode++)
            {
                Find<WoodChoice>(f, "TimingMode").SelectedIndex = mode;
                Application.DoEvents();
                Layout(f);
                Capture(f, "editor-mode-" + mode);
            }

            Find<WoodChoice>(f, "TimingMode").SelectedIndex = 2;
            Check(Find<WoodNumber>(f, "TargetRounds").Value == 4 && Find<WoodNumber>(f, "LongBreakMinutes").Value == 20 && Find<WoodNumber>(f, "LongBreakEvery").Value == 4 && Find<WoodChoice>(f, "AutoSwitch").SelectedIndex == 0, "new plan defaults 4 rounds, 20-minute long rest, every 4, manual");
            Find<WoodNumber>(f, "TargetRounds").Value = 2;
            Find<WoodNumber>(f, "FocusMinutes").Value = 35;
            Find<WoodNumber>(f, "BreakMinutes").Value = 7;
            Find<WoodNumber>(f, "LongBreakMinutes").Value = 22;
            Find<WoodNumber>(f, "LongBreakEvery").Value = 3;
            Find<WoodChoice>(f, "AutoSwitch").SelectedIndex = 1;
            f.Controls.OfType<PixelButton>().Single(b => b.Text == "保存").PerformClick();
            Check(f.Value != null && f.Value.targetRounds == 2 && f.Value.minutes == 35 && f.Value.breakMinutes == 7 && f.Value.longBreakMinutes == 22 && f.Value.longBreakEvery == 3 && f.Value.autoSwitch, "all six settings save via actual editor Save button");
        }

        var legacy = Task("legacy-edit", 0);
        legacy.sessions = 1;
        legacy.remaining = 58;
        legacy.stage = "break";
        using (var f = new TaskEditor(legacy))
        {
            f.Show();
            Application.DoEvents();
            Find<WoodText>(f, "TaskText").Text = "改名，不重置";
            f.Controls.OfType<PixelButton>().Single(b => b.Text == "保存").PerformClick();
            Check(!f.TimingChanged && f.Value.remaining == 58 && f.Value.sessions == 1, "unchanged timer settings retain old pause and count");
        }

        var demo = Task("demo", 4);
        demo.text = "整理家庭网络方案";
        demo.sessions = 1;
        demo.focusSeconds = 1500;
        demo.remaining = 1500;
        demo.running = true;
        demo.endUtc = TaskClock.Now + 1112;
        File.WriteAllText(Path.Combine(Store.Data, "desktop.json"), new JavaScriptSerializer().Serialize(new DesktopState { tasks = new List<TaskItem> { demo }, pomodoro = new PomodoroRhythm { completedSinceLongRest = 1 } }));
        using (var f = new Journal())
        {
            f.Show();
            Application.DoEvents();
            Capture(f, "journal-progress");
            f.Close();
        }
    }
}
