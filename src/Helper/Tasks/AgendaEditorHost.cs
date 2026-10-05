// Owned tool window aligned with Agenda; retained for compact editor integrations.
using System;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

class AgendaEditorHost : UnitForm
{
    [StructLayout(LayoutKind.Sequential)]
    struct Rect
    {
        public int Left, Top, Right, Bottom;
    }

    [DllImport("user32.dll")]
    static extern bool GetClientRect(IntPtr h, out Rect r);
    [DllImport("user32.dll")]
    static extern IntPtr GetParent(IntPtr h);
    [DllImport("user32.dll")]
    static extern bool GetWindowRect(IntPtr h, out Rect r);
    [DllImport("user32.dll")]
    static extern IntPtr GetWindow(IntPtr h, uint cmd);
    [DllImport("user32.dll")]
    static extern IntPtr GetWindowDpiAwarenessContext(IntPtr h);
    [DllImport("user32.dll")]
    static extern IntPtr SetThreadDpiAwarenessContext(IntPtr h);
    readonly IntPtr parentWindow;
    readonly TaskItem shown;
    readonly DateTime? planned;
    readonly string kind;
    readonly System.Windows.Forms.Timer lifetime;
    TaskEditor editor;
    bool ending;
    public TaskEditor Editor
    {
        get
        {
            return editor;
        }
    }

    public IntPtr NativeParent
    {
        get
        {
            return GetWindow(Handle, 4);
        }
    }

    public AgendaEditorHost(IntPtr parent, TaskItem task, DateTime? day, string eventKind)
    {
        if (!DesktopPanels.IsWindow(parent))
            throw new ArgumentException("Agenda panel no longer exists.");
        parentWindow = parent;
        shown = task;
        planned = day;
        kind = eventKind;
        TopLevel = true;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Art.Paper;
        Text = "StardewUI - 面板内任务编辑";
        Rect r;
        GetWindowRect(parent, out r);
        Bounds = Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
        lifetime = new System.Windows.Forms.Timer
        {
            Interval = 60
        };
        lifetime.Tick += (s, e) => FollowPanel();
        Shown += (s, e) => lifetime.Start();
        if (task != null && !String.IsNullOrEmpty(task.seriesId))
            Scope();
        else
            BeginEdit(false);
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var p = base.CreateParams;
            p.Parent = parentWindow;
            p.Style = (p.Style & ~0x40000000) | unchecked((int)0x80000000);
            p.ExStyle |= 0x80;
            return p;
        }
    }

    public void Attach()
    {
        // Rainmeter uses UpdateLayeredWindow: native CHILD windows are not composited.
        // An owned, borderless surface at the identical rectangle remains visible and editable.
        Show(new PanelOwner(parentWindow));
        FollowPanel();
        if (NativeParent != parentWindow)
            throw new InvalidOperationException("无法关联任务面板。");
    }

    sealed class PanelOwner : IWin32Window
    {
        public IntPtr Handle { get; private set; }

        public PanelOwner(IntPtr h)
        {
            Handle = h;
        }
    }

    void FollowPanel()
    {
        if (!DesktopPanels.IsWindow(parentWindow))
        {
            Close();
            return;
        }

        bool shownNow = DesktopPanels.IsWindowVisible(parentWindow);
        if (!shownNow)
        {
            if (Visible)
                Hide();
            return;
        }

        Rect r;
        GetWindowRect(parentWindow, out r);
        var next = Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
        if (((Control)this).Bounds != next)
        {
            UiUnits.RawAction(() => ((Control)this).Bounds = next);
            if (editor != null)
                UiUnits.Apply(editor, Math.Max(.125, Math.Min(8, next.Width / 288.0)));
        }

        if (!Visible)
            Show(new PanelOwner(parentWindow));
    }

    protected override bool ShowWithoutActivation
    {
        get
        {
            return true;
        }
    }

    void UnitButton(string text, int y, Action action)
    {
        var b = new PixelButton
        {
            Text = text,
            Bounds = new Rectangle(20, y, Width - 40, 36)
        };
        b.Click += (s, e) => action();
        Controls.Add(b);
    }

    void Scope()
    {
        Controls.Add(new UnitLabel { Text = "编辑循环任务", Bounds = new Rectangle(20, 24, Width - 40, 32), Font = PixelFont.Make(18), ForeColor = Art.Ink, BackColor = Art.Paper, TextAlign = ContentAlignment.MiddleCenter });
        Controls.Add(new UnitLabel { Text = "选择修改这一次，或修改整个循环。已完成记录和单次例外仍然保留。", Bounds = new Rectangle(20, 72, Width - 40, 96), Font = PixelFont.Make(15), ForeColor = Art.Ink, BackColor = Art.Paper });
        UnitButton("仅这一次", 180, () => BeginEdit(false));
        UnitButton("整个系列", 224, () => BeginEdit(true));
        UnitButton("返回列表", 268, Close);
    }

    void BeginEdit(bool whole)
    {
        foreach (Control c in Controls.Cast<Control>().ToArray())
        {
            Controls.Remove(c);
            c.Dispose();
        }

        TaskItem seed = shown;
        DateTime? day = planned;
        if (whole && shown != null)
        {
            var series = Store.Load().series.FirstOrDefault(s => s.id == shown.seriesId);
            if (series == null)
            {
                Close();
                return;
            }

            seed = Recurrence15.Copy(series.template);
            seed.repeat = Recurrence15.Copy(series.rule);
            seed.seriesId = series.id;
            day = Recurrence15.Parse(series.rule.startDate);
            seed.plannedDate = series.rule.startDate;
        }

        editor = new TaskEditor(seed, day, whole);
        double scale = ((Control)this).ClientSize.Width / 288.0;
        editor.PrepareEmbedded(new Size(288, (int)Math.Round(((Control)this).ClientSize.Height / scale)));
        editor.Location = Point.Empty;
        UiUnits.Apply(editor, Math.Max(.125, Math.Min(8, scale)));
        editor.InlineSave += (draft, changed) =>
        {
            try
            {
                Store.Update(v => Recurrence15.Save(v, shown, draft, changed, whole));
                DesktopCalendar.Publish(true);
                Close();
            }
            catch (Exception ex)
            {
                Store.Log(ex);
                editor.ShowInlineError(ex.Message);
            }
        };
        editor.InlineDragRequested += () =>
        {
            if (!ModuleSettings.IsMovable("Agenda"))
                return;
            Native.ReleaseCapture();
            Native.SendMessage(parentWindow, 0x00A1, new IntPtr(2), IntPtr.Zero);
        };
        editor.InlineResizeRequested += edge =>
        {
            Native.ReleaseCapture();
            Native.SendMessage(parentWindow, 0x8000 + 217, new IntPtr(edge), IntPtr.Zero);
        };
        editor.FormClosed += (s, e) =>
        {
            if (!ending)
                Close();
        };
        Controls.Add(editor);
        if (shown == null && !String.IsNullOrEmpty(kind))
        {
            var choice = editor.Controls.Find("EventKind", true).OfType<WoodChoice>().FirstOrDefault();
            if (choice != null)
                choice.SelectedIndex = Math.Max(0, Array.IndexOf(EventAppearance.Kinds, kind));
        }

        editor.Show();
    }

    protected override void OnUnitPaint(PaintEventArgs e)
    {
        base.OnUnitPaint(e);
        if (editor == null)
            Art.Nine(e.Graphics, "panel", new Rectangle(3, 4, Width - 6, Height - 8), 2);
    }

    protected override void Dispose(bool disposing)
    {
        ending = true;
        if (disposing)
        {
            lifetime.Stop();
            lifetime.Dispose();
        }

        base.Dispose(disposing);
    }

    public static void Open(TaskItem task, DateTime? day, string eventKind = "task")
    {
        IntPtr parent = DesktopPanels.Show("Agenda");
        using (var gate = new Mutex(false, "Local\\StardewUI-inline-editor-" + Store.Hash(Store.Root)))
        {
            bool owns;
            try
            {
                owns = gate.WaitOne(0);
            }
            catch (AbandonedMutexException)
            {
                owns = true;
            }

            // Keep the first unsaved draft instead of opening another window or overwriting it.
            if (!owns)
                return;
            IntPtr oldContext = IntPtr.Zero;
            try
            {
                oldContext = SetThreadDpiAwarenessContext(GetWindowDpiAwarenessContext(parent));
                using (var host = new AgendaEditorHost(parent, task, day, eventKind))
                using (var context = new ApplicationContext(host))
                {
                    host.Attach();
                    Application.Run(context);
                }
            }
            finally
            {
                if (oldContext != IntPtr.Zero)
                    SetThreadDpiAwarenessContext(oldContext);
                gate.ReleaseMutex();
            }
        }
    }
}
