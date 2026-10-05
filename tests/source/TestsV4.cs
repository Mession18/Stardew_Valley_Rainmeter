using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;

static class TestsV4
{
    static string dir;
    static void Check(bool ok, string name)
    {
        if (!ok)
            throw new Exception("V4 test: " + name);
        File.AppendAllText(Path.Combine(dir, "result.txt"), "PASS: " + name + "\n");
    }

    static T Find<T>(Control c, string name)
        where T : Control
    {
        return (T)c.Controls.Find(name, true).Single();
    }

    static void Capture(Form form, string name)
    {
        form.Show();
        Application.DoEvents();
        using (var image = new Bitmap(form.Width, form.Height))
        {
            form.DrawToBitmap(image, new Rectangle(0, 0, image.Width, image.Height));
            image.Save(Path.Combine(dir, name + ".png"));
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

        var children = parent.Controls.Cast<Control>().Where(c => c.Visible).ToArray();
        for (int i = 0; i < children.Length; i++)
        {
            Check(children[i].Left >= 0 && children[i].Top >= 0 && children[i].Right <= parent.ClientSize.Width && children[i].Bottom <= parent.ClientSize.Height, "control inside " + parent.Name + " / " + children[i].Name);
            for (int j = i + 1; j < children.Length; j++)
                Check(!children[i].Bounds.IntersectsWith(children[j].Bounds), "no overlap: " + children[i].Name + " / " + children[j].Name);
            Layout(children[i]);
        }
    }

    public static void Network()
    {
        string original = Store.Data;
        string folder = Path.Combine(Store.Root, "tests", "results", "city-v04-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
        Directory.CreateDirectory(folder);
        Store.Data = folder;
        try
        {
            var places = Weather.Search("烟台");
            var correct = places.Single(p => p.id == 1787093);
            if (correct.admin1 != "山东" || correct.admin2 != "烟台市")
                throw new Exception("Shandong Yantai was not found by the short Chinese name");
            if (!places.Any(p => p.admin1 == "辽宁" && !String.IsNullOrEmpty(p.admin2)))
                throw new Exception("Homonymous place administrative details lost");
            Weather.Save(new WeatherSettings { place = correct });
            Weather.Fetch();
            if (Weather.Cache().successUtc <= 0)
                throw new Exception("Yantai weather fetch failed");
            File.WriteAllText(Path.Combine(folder, "places.json"), new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(places));
            File.WriteAllText(Path.Combine(folder, "PASS.txt"), "PASS: 烟台 finds 山东烟台市 (1787093); Liaoning names retain their admin2; separate fixture current weather fetched.");
            File.WriteAllText(Path.Combine(Store.Root, "docs", "latest-v04-city.txt"), folder);
        }
        finally
        {
            Store.Data = original;
        }
    }

    public static void Run()
    {
        string original = Store.Data;
        dir = Path.Combine(Store.Root, "tests", "results", "v04-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
        Directory.CreateDirectory(dir);
        Directory.CreateDirectory(Path.Combine(dir, "icons"));
        Store.Data = dir;
        try
        {
            Store.Update(state => state.tasks.Add(new TaskItem { id = "timer", text = "任务提醒测试", mode = "countdown", minutes = 1, autoComplete = false }));
            Store.Update(state => TaskClock.Start(state.tasks[0], 100));
            Check(!TaskClock.Due(Store.Load().tasks[0], 159), "before deadline");
            Check(TaskClock.Due(Store.Load().tasks[0], 160), "at deadline");
            Store.Update(state => TaskClock.Expire(state.tasks[0]));
            Check(Store.Load().tasks[0].alertPending && File.ReadAllText(Path.Combine(dir, "alerts-count.txt")) == "1", "arrival persists unread badge");
            AlertState.Acknowledge();
            var task = Store.Load().tasks[0];
            Check(!task.alertPending && !task.done && task.notified && File.ReadAllText(Path.Combine(dir, "alerts-count.txt")) == "0", "acknowledge clears animation, not completion");
            Store.Update(state => TaskClock.Start(state.tasks[0], 200));
            Store.Update(state => TaskClock.Expire(state.tasks[0]));
            Check(AlertState.Count(Store.Load()) == 1, "new timer cycle alerts again");
            Store.Update(state =>
            {
                state.tasks[0].done = true;
                state.tasks[0].alertPending = false;
            });
            Check(AlertState.Count(Store.Load()) == 0, "manual completion clears its pending badge");
            using (var editor = new TaskEditor(new TaskItem { text = "界面与排版测试", mode = "pomodoro", minutes = 25, breakMinutes = 5 }))
            {
                editor.Name = "Editor";
                editor.Show();
                Application.DoEvents();
                for (int i = 0; i < 4; i++)
                {
                    Find<WoodChoice>(editor, "TimingMode").SelectedIndex = i;
                    Application.DoEvents();
                    Layout(editor);
                    Capture(editor, "editor-mode-" + i);
                }

                editor.Close();
            }

            var item = new TaskItem
            {
                text = "旧任务",
                mode = "countdown",
                minutes = 25,
                remaining = 701,
                running = false,
                notified = true,
                expired = true,
                alertPending = true
            };
            using (var editor = new TaskEditor(item))
            {
                editor.Show();
                Find<WoodText>(editor, "TaskText").Text = "只修改文字";
                editor.Controls.OfType<PixelButton>().Single(b => b.Text == "保存").PerformClick();
                Check(editor.Value != null && !editor.TimingChanged && editor.Value.remaining == 701 && editor.Value.alertPending, "text edit retains timer and unread state");
            }

            using (var editor = new TaskEditor(null))
            {
                editor.Show();
                Find<WoodText>(editor, "TaskText").Text = "指定时间之前完成";
                Find<WoodChoice>(editor, "TimingMode").SelectedIndex = 3;
                DateTime when = DateTime.Now.AddHours(2);
                Find<WoodDate>(editor, "DeadlineDate").Value = when;
                Find<WoodNumber>(editor, "DeadlineHour").Value = when.Hour;
                Find<WoodNumber>(editor, "DeadlineMinute").Value = when.Minute;
                editor.Controls.OfType<PixelButton>().Single(b => b.Text == "保存").PerformClick();
                Check(editor.Value != null && editor.Value.mode == "deadline" && editor.Value.endUtc > TaskClock.Now, "parchment date and time save");
                Check(editor.Value.endUtc % 60 == 0, "deadline is minute aligned");
            }

            using (var calendarHost = new Form())
            using (var calendar = new CalendarDateGrid14())
            {
                calendar.SetDate(DateTime.Today);
                calendarHost.ClientSize = calendar.Size;
                calendarHost.Controls.Add(calendar);
                Capture(calendarHost, "calendar");
                calendarHost.Close();
            }

            using (var weather = new WeatherDialog())
            {
                Capture(weather, "weather-dialog");
                weather.Close();
            }

            Check(!PixelFont.Make(24).Bold && !String.IsNullOrEmpty(PixelFont.Face), "readable regular project or system fallback font");
            File.AppendAllText(Path.Combine(dir, "result.txt"), "ALL PASSED\n");
            File.WriteAllText(Path.Combine(Store.Root, "docs", "latest-v04-tests.txt"), dir);
        }
        finally
        {
            Store.Data = original;
        }
    }
}
