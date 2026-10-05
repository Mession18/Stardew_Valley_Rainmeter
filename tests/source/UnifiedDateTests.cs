// Verify one date selector owns the civil date and chosen calendar; repeat controls own only rules.
using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using System.Web.Script.Serialization;

static class UnifiedDateTests
{
    static int checks;
    static string folder;
    static void Check(bool ok, string message)
    {
        if (!ok)
            throw new Exception("Unified date: " + message);
        checks++;
        File.AppendAllText(Path.Combine(folder, "checks.txt"), "PASS " + message + "\n");
    }

    static T Find<T>(Control c, string name)
        where T : Control
    {
        return (T)c.Controls.Find(name, true).Single();
    }

    static void Click(Control c, int x, int y)
    {
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        foreach (string name in new[]
        {
            "OnMouseDown",
            "OnMouseUp"
        }

        )
            c.GetType().GetMethod(name, flags).Invoke(c, new object[] { new MouseEventArgs(MouseButtons.Left, 1, x, y, 0) });
        Application.DoEvents();
    }

    public static void Run()
    {
        string old = Store.Data;
        folder = Path.Combine(Store.Root, "tests", "results", "unified-date-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
        Directory.CreateDirectory(folder);
        Directory.CreateDirectory(Path.Combine(folder, "icons"));
        Store.Data = folder;
        checks = 0;
        try
        {
            using (var field = new WoodDate())
            {
                DateTime day = new DateTime(2024, 2, 10);
                field.Value = day;
                field.Basis = "lunar";
                Check(field.Value == day && field.Field.Text == "2024-01-01", "changing basis preserves civil date and displays lunar input");
                field.Basis = "solar";
                Check(field.Value == day && field.Field.Text == "2024-02-10", "solar roundtrip");
                field.SetLunar(2023, 2, 15, true);
                Check(field.Field.Text == "2023-闰02-15" && Lunar15.IsLeap(field.Value), "leap month roundtrip");
                bool bad = false;
                try
                {
                    field.SetLunar(2024, 2, 1, true);
                }
                catch (ArgumentException)
                {
                    bad = true;
                }

                Check(bad && Lunar15.IsLeap(field.Value), "invalid lunar input preserves last valid date");
            }

            using (var f = new TaskEditor(null, new DateTime(2024, 2, 10)))
            {
                f.Show();
                f.Activate();
                Application.DoEvents();
                Find<WoodText>(f, "TaskText").Text = "阴历新年活动";
                var date = Find<WoodDate>(f, "PlannedDate");
                date.OpenCalendar();
                Application.DoEvents();
                var popup = date.CalendarPopup;
                var grid = (CalendarDateGrid14)((ToolStripControlHost)popup.Items[0]).Control;
                Click(grid, 230, 372);
                Check(grid.Lunar && popup.Visible && date.Basis == "solar", "switching calendar previews without premature commit");
                using (var bitmap = new Bitmap(popup.Width, popup.Height))
                {
                    popup.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
                    bitmap.Save(Path.Combine(folder, "lunar-date-popup.png"));
                }

                popup.Close(ToolStripDropDownCloseReason.Keyboard);
                Application.DoEvents();
                Check(date.Basis == "solar" && date.Value == new DateTime(2024, 2, 10), "cancel keeps original basis and date");
                date.OpenCalendar();
                Application.DoEvents();
                Click(grid, 230, 372);
                // Lunar 2024-01-01 is Saturday, Monday-first column five.
                Click(grid, 14 + 5 * 48 + 16, 94 + 15);
                Check(!popup.Visible && date.Basis == "lunar" && date.Value == new DateTime(2024, 2, 10), "chosen lunar date commits and closes");
                Find<WoodChoice>(f, "RepeatFrequency").SelectedIndex = 4;
                Check(f.Controls.Find("RepeatCalendar", true).Length == 0 && f.Controls.Find("LunarYear", true).Length == 0, "duplicate lunar controls removed from task editor");
                Find<WoodScroll15>(f, "EditorScroll").ScrollTo(0);
                using (var bitmap = new Bitmap(f.Width, f.Height))
                {
                    f.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
                    bitmap.Save(Path.Combine(folder, "unified-date-editor.png"));
                }

                f.Controls.OfType<PixelButton>().Single(b => b.Text == "保存").PerformClick();
                Check(f.Value != null && f.Value.repeat.calendar == "lunar" && f.Value.repeat.frequency == "yearly" && f.Value.plannedDate == "2024-02-10", "recurrence follows integrated date selector");
                var rule = f.Value.repeat;
                Check(Recurrence15.Matches(rule, new DateTime(2025, 1, 29)) && !Recurrence15.Matches(rule, new DateTime(2025, 2, 10)), "annual lunar schedule does not become fixed solar date");
                using (var again = new TaskEditor(f.Value))
                {
                    again.Show();
                    Application.DoEvents();
                    var saved = Find<WoodDate>(again, "PlannedDate");
                    Check(saved.Basis == "lunar" && saved.Value == new DateTime(2024, 2, 10), "reopening saved lunar task keeps its date and display calendar");
                    again.Close();
                }
            }

            using (var f = new TaskEditor(null, DateTime.Today))
            {
                f.Show();
                Application.DoEvents();
                Find<WoodText>(f, "TaskText").Text = "阴历定时提醒";
                Find<WoodChoice>(f, "TimingMode").SelectedIndex = 3;
                DateTime future = DateTime.Today.AddDays(8);
                var field = Find<WoodDate>(f, "DeadlineDate");
                field.Value = future;
                field.Basis = "lunar";
                Find<WoodNumber>(f, "DeadlineHour").Value = 10;
                Find<WoodNumber>(f, "DeadlineMinute").Value = 35;
                f.Controls.OfType<PixelButton>().Single(b => b.Text == "保存").PerformClick();
                Check(f.Value != null && f.Value.repeat.calendar == "lunar" && TaskDates14.ForTask(f.Value) == future && f.Value.endUtc > TaskClock.Now, "deadline uses converted date and retains time of day");
            }

            File.WriteAllText(Path.Combine(folder, "PASS.json"), new JavaScriptSerializer().Serialize(new { checks, integratedSolarLunar = true, popupCancel = true, leapMonth = true, recurrenceBasis = true, deadlineDate = true, realDataTouched = false }));
            File.WriteAllText(Path.Combine(Store.Root, "docs", "latest-unified-date-tests.txt"), folder);
        }
        finally
        {
            Store.Data = old;
        }
    }
}
