// Direct border drag on actual themed windows, with independent preferences and state.
using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;

static class InputRepairTests
{
    static IntPtr PointValue(Point p)
    {
        return new IntPtr((p.Y << 16) | (p.X & 65535));
    }

    static void Check(bool yes, string message)
    {
        if (!yes)
            throw new Exception("Input repair: " + message);
    }

    public static void Run()
    {
        string folder = Path.Combine(Store.Root, "tests", "results", "input-dialog-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
        Directory.CreateDirectory(folder);
        Point cursor = Cursor.Position;
        try
        {
            using (var form = new ThemedConfirm("删除测试任务", "这只是隔离测试，不删除实际任务。", "删除"))
            {
                form.Show();
                Application.DoEvents();
                var original = ((Control)form).Bounds;
                foreach (int edge in new[]
                {
                    1,
                    2,
                    3,
                    4,
                    5,
                    6,
                    7,
                    8
                }

                )
                {
                    form.SetModuleScale(1);
                    UiUnits.RawAction(() => ((Control)form).Location = new Point(100, 100));
                    Application.DoEvents();
                    Rectangle before = ((Control)form).Bounds;
                    bool left = edge == 1 || edge == 4 || edge == 7, top = edge == 3 || edge == 4 || edge == 5;
                    Point start = new Point(left ? before.Left + 12 : edge == 5 ? before.Right - 10 : edge == 2 || edge == 8 ? before.Right - 16 : before.Left + 80, top ? before.Top + 28 : edge == 6 || edge == 7 || edge == 8 ? before.Bottom - 16 : before.Top + 120);
                    int expected = new[]
                    {
                        0,
                        10,
                        11,
                        12,
                        13,
                        14,
                        15,
                        16,
                        17
                    }[edge];
                    int actual = Native.SendMessage(form.Handle, 0x84, IntPtr.Zero, PointValue(start)).ToInt32();
                    Check(actual == expected, "sizing cursor edge " + edge + " actual " + actual);
                    Cursor.Position = start;
                    Native.SendMessage(form.Handle, 0xA1, new IntPtr(actual), PointValue(start));
                    Cursor.Position = new Point(start.X + (left ? -72 : 72), start.Y + (top ? -34 : 34));
                    Native.SendMessage(form.Handle, 0x200, new IntPtr(1), IntPtr.Zero);
                    Application.DoEvents();
                    Rectangle during = ((Control)form).Bounds;
                    Check(during.Width > before.Width + 10 && during.Height > before.Height + 5, "live border sizing " + edge);
                    Check(Math.Abs(during.Width / (double)before.Width - during.Height / (double)before.Height) < .02, "dialog ratio " + edge);
                    Native.SendMessage(form.Handle, 0x202, IntPtr.Zero, IntPtr.Zero);
                    Check(Math.Abs(DialogModules.Load("ThemedConfirm").scale - form.ModuleScale) < .0001, "scale saved on mouse release");
                }

                using (var bitmap = new Bitmap(((Control)form).Width, ((Control)form).Height))
                {
                    form.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
                    bitmap.Save(Path.Combine(folder, "edge-resized-confirm.png"));
                }

                form.Close();
            }

            File.WriteAllText(Path.Combine(folder, "PASS.json"), new JavaScriptSerializer().Serialize(new { passed = true, edges = 8, liveDialogResize = true, aspectRatio = true, savedOnRelease = true, realDataTouched = false }));
            File.WriteAllText(Path.Combine(Store.Root, "docs", "latest-input-dialog-tests.txt"), folder);
        }
        finally
        {
            Cursor.Position = cursor;
        }
    }
}
