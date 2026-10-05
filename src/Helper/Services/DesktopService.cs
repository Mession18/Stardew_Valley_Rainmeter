using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Collections.Generic;
using System.Web.Script.Serialization;

class DesktopService : ApplicationContext
{
    System.Windows.Forms.Timer tick;
    EventWaitHandle stop;
    double nextWeather, lastTick;
    int busy, steps, missingClock;
    string refreshStamp = "";
    ReminderToast toast;
    public DesktopService()
    {
        lastTick = TaskClock.Now;
        stop = new EventWaitHandle(false, EventResetMode.ManualReset, FeatureMain.StopName);
        stop.Reset();
        tick = new System.Windows.Forms.Timer
        {
            Interval = 1000
        };
        tick.Tick += (s, e) => Tick();
        tick.Start();
        Weather.Publish();
        MoonV7.Publish();
    }

    void Tick()
    {
        try
        {
            missingClock = ClockWindow.Exists() ? 0 : missingClock + 1;
            if (stop.WaitOne(0) || missingClock >= 5 || Process.GetProcessesByName("Rainmeter").Length == 0)
            {
                ExitThread();
                return;
            }

            steps++;
            Recurrence15.EnsureToday();
            double now = TaskClock.Now;
            double gap = now - lastTick;
            lastTick = now;
            var current = Store.Load();
            var due = current.tasks.Where(t => TaskClock.Due(t, now)).ToArray();
            if (due.Length > 0)
            {
                var messages = new List<string>();
                Store.Update(v => messages.AddRange(TaskClock.Advance(v, now, gap >= 0 && gap <= 10)));
                if (messages.Count > 0)
                {
                    if (toast != null && !toast.IsDisposed)
                        toast.Close();
                    toast = new ReminderToast(String.Join("\n", messages));
                    toast.Show();
                    System.Media.SystemSounds.Asterisk.Play();
                }
            }

            AlertState.Publish(Store.Load());
            DesktopCalendar.Publish();
            var active = Store.Load().tasks.Where(t => !t.done && (t.running || t.mode == "deadline" || t.expired)).Take(4).ToArray();
            string summary = active.Length == 0 ? "" : String.Join("\n", active.Select(t => t.text + "：" + TaskClock.Label(t)));
            string summaryFile = Path.Combine(Store.Data, "timers-summary.txt");
            string hex = Store.Hex(summary);
            if (!File.Exists(summaryFile) || File.ReadAllText(summaryFile) != hex)
                Store.Atomic(summaryFile, hex);
            string flag = Path.Combine(Store.Data, "weather-refresh.flag"), stamp = File.Exists(flag) ? File.ReadAllText(flag) : "";
            if (stamp != refreshStamp)
            {
                refreshStamp = stamp;
                nextWeather = 0;
            }

            if (now >= nextWeather && Interlocked.CompareExchange(ref busy, 1, 0) == 0)
            {
                nextWeather = now + 900;
                Task.Run(() =>
                {
                    try
                    {
                        Weather.Fetch();
                    }
                    catch (Exception ex)
                    {
                        Store.Log(ex);
                    }
                    finally
                    {
                        Interlocked.Exchange(ref busy, 0);
                    }
                });
            }

            if (steps % 60 == 0)
            {
                Weather.Publish();
                MoonV7.Publish();
            }
        }
        catch (Exception ex)
        {
            Store.Log(ex);
        }
    }

    protected override void ExitThreadCore()
    {
        tick.Stop();
        tick.Dispose();
        stop.Dispose();
        if (toast != null && !toast.IsDisposed)
            toast.Close();
        base.ExitThreadCore();
    }
}
