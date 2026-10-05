// Exercises the real compact controls inside a parent window, with isolated persistent state.
using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Reflection;
using System.Web.Script.Serialization;

static class CompactPanelsTests
{
    static string folder;
    static int checks;
    static void Check(bool ok, string label)
    {
        if (!ok)
            throw new Exception("Compact panels: " + label);
        checks++;
        File.AppendAllText(Path.Combine(folder, "checks.txt"), "PASS: " + label + "\n");
    }

    static T Find<T>(Control c, string name)
        where T : Control
    {
        return (T)c.Controls.Find(name, true).Single();
    }

    static void Capture(Control c, string name)
    {
        Application.DoEvents();
        using (var b = new Bitmap(c.Width, c.Height))
        {
            c.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size));
            b.Save(Path.Combine(folder, name + ".png"));
        }
    }

    static void BoundsCheck(Control root)
    {
        foreach (Control c in root.Controls)
        {
            if (!c.Visible)
                continue;
            Check(c.Left >= 0 && c.Top >= 0 && c.Right <= root.ClientSize.Width && c.Bottom <= root.ClientSize.Height, "control stays in content: " + root.Name + "/" + c.Name + " " + c.Bounds);
            BoundsCheck(c);
        }
    }

    public static void Run()
    {
        string previous = Store.Data;
        folder = Path.Combine(Store.Root, "tests", "results", "compact-panels-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
        Directory.CreateDirectory(folder);
        Directory.CreateDirectory(Path.Combine(folder, "icons"));
        Store.Data = folder;
        checks = 0;
        var errors = new List<Exception>();
        System.Threading.ThreadExceptionEventHandler error = (s, e) => errors.Add(e.Exception);
        Application.ThreadException += error;
        try
        {
            Store.Update(v =>
            {
            });
            DesktopCalendar.Initialize();
            foreach (int width in new[]
            {
                288,
                360,
                432,
                864,
                1080
            }

            )
                using (var parent = new Form
                {
                    Text = "StardewUI isolated agenda",
                    StartPosition = FormStartPosition.Manual,
                    Location = new Point(50, 70),
                    ClientSize = new Size(width, Math.Max(360, width)),
                    FormBorderStyle = FormBorderStyle.None
                }

                )
                {
                    parent.Show();
                    Application.DoEvents();
                    using (var host = new AgendaEditorHost(parent.Handle, null, new DateTime(2027, 1, 15), "task"))
                    {
                        host.Attach();
                        Application.DoEvents();
                        var editor = host.Editor;
                        Check(host.NativeParent == parent.Handle && host.TopLevel && !host.ShowInTaskbar && !editor.TopLevel, "editor is an owned visible surface aligned with the task panel, width " + width);
                        Check(((Control)editor).Width == width && ((Control)host).Width == width, "editor and parent widths match");
                        Find<WoodText>(editor, "TaskText").Text = "保留中文输入与草稿";
                        foreach (int mode in Enumerable.Range(0, 4))
                        {
                            Find<WoodChoice>(editor, "TimingMode").SelectedIndex = mode;
                            Application.DoEvents();
                            var scroll = Find<WoodScroll15>(editor, "EditorScroll");
                            scroll.ScrollTo(0);
                            BoundsCheck(scroll.Body);
                            Check(!scroll.HorizontalScroll.Visible && !scroll.VerticalScroll.Visible, "no system scrollbars in compact mode " + mode);
                            if (width == 288 && mode == 2)
                                Capture(host, "embedded-pomodoro");
                        }

                        Find<WoodChoice>(editor, "TimingMode").SelectedIndex = 2;
                        Find<WoodChoice>(editor, "RepeatFrequency").SelectedIndex = 2;
                        Application.DoEvents();
                        BoundsCheck(Find<WoodScroll15>(editor, "EditorScroll").Body);
                        var scroll2 = Find<WoodScroll15>(editor, "EditorScroll");
                        scroll2.ScrollTo(scroll2.Maximum);
                        if (width == 288)
                            Capture(host, "embedded-weekly-bottom");
                        parent.Hide();
                        System.Threading.Thread.Sleep(90);
                        Application.DoEvents();
                        Check(!host.IsDisposed && Find<WoodText>(editor, "TaskText").Text == "保留中文输入与草稿", "hiding the panel preserves the draft");
                        parent.Show();
                        System.Threading.Thread.Sleep(90);
                        Application.DoEvents();
                        Check(host.Visible, "showing parent restores inline editor");
                        editor.Controls.OfType<PixelButton>().Single(b => b.Text == "返回").PerformClick();
                        Application.DoEvents();
                        Check(!host.Visible && Store.Load().tasks.Count == 0, "return closes only editor and creates no task");
                    }

                    parent.Close();
                }

            SaveAndMerge();
            using (var picture = CalendarDrawing.Agenda(DesktopCalendar.Load(), Store.Load(), Store.Load().tasks, 0))
            {
                Check(picture.Size == new Size(576, 720), "compact agenda rendering dimensions");
                picture.Save(Path.Combine(folder, "agenda.png"));
            }

            using (var picture = CalendarDrawing.Calendar(DesktopCalendar.Load(), Store.Load().tasks))
            {
                using (var small = new Bitmap(picture, new Size(399, 326)))
                    small.Save(Path.Combine(folder, "calendar-half-size.png"));
            }

            Check(errors.Count == 0, "no UI thread exception: " + String.Join(";", errors.Select(e => e.Message)));
            File.WriteAllText(Path.Combine(folder, "PASS.json"), new JavaScriptSerializer().Serialize(new { checks, inlineEditor = true, compactWidths = true, draftSurvivesHide = true, saveAndMerge = true, realDataTouched = false }));
            File.WriteAllText(Path.Combine(Store.Root, "docs", "latest-compact-panels-tests.txt"), folder);
        }
        finally
        {
            Application.ThreadException -= error;
            Store.Data = previous;
        }
    }

    static void SaveAndMerge()
    {
        using (var parent = new Form
        {
            ClientSize = new Size(288, 420),
            FormBorderStyle = FormBorderStyle.None
        }

        )
        {
            parent.Show();
            Application.DoEvents();
            using (var host = new AgendaEditorHost(parent.Handle, null, DateTime.Today.AddDays(1), "birthday"))
            {
                host.Attach();
                Application.DoEvents();
                var editor = host.Editor;
                Find<WoodText>(editor, "TaskText").Text = "生日活动";
                Check(Find<WoodChoice>(editor, "RepeatFrequency").SelectedIndex == 4, "inline birthday preserves yearly preset");
                Find<WoodChoice>(editor, "RepeatFrequency").SelectedIndex = 0;
                editor.Controls.OfType<PixelButton>().Single(b => b.Text == "保存").PerformClick();
                Application.DoEvents();
                Check(!host.Visible && Store.Load().tasks.Single().text == "生日活动", "inline save writes once and returns to list");
            }

            var task = Store.Load().tasks.Single();
            Store.Update(v =>
            {
                var t = v.tasks.Single();
                t.mode = "pomodoro";
                t.stage = "break";
                t.minutes = 1;
                t.breakMinutes = 1;
                t.remaining = 58.5;
                t.sessions = 1;
            });
            task = Store.Load().tasks.Single();
            using (var host = new AgendaEditorHost(parent.Handle, task, TaskDates14.ForTask(task), "task"))
            {
                host.Attach();
                Application.DoEvents();
                Find<WoodText>(host.Editor, "TaskText").Text = "只改标题";
                Store.Update(v =>
                {
                    v.tasks.Single().sessions = 3;
                    v.tasks.Single().alertPending = true;
                });
                host.Editor.Controls.OfType<PixelButton>().Single(b => b.Text == "保存").PerformClick();
                Application.DoEvents();
                var saved = Store.Load().tasks.Single();
                Check(saved.text == "只改标题" && saved.sessions == 3 && saved.remaining == 58.5 && saved.alertPending, "saving inline draft preserves later timer updates");
            }

            task = Store.Load().tasks.Single();
            using (var host = new AgendaEditorHost(parent.Handle, task, TaskDates14.ForTask(task), "task"))
            {
                host.Attach();
                Application.DoEvents();
                Store.Update(v => v.tasks.Clear());
                host.Editor.Controls.OfType<PixelButton>().Single(b => b.Text == "保存").PerformClick();
                Application.DoEvents();
                Check(host.Visible && Store.Load().tasks.Count == 0, "a stale editor never resurrects a deleted task");
                host.Editor.Controls.OfType<PixelButton>().Single(b => b.Text == "返回").PerformClick();
            }

            parent.Close();
        }
    }
}
