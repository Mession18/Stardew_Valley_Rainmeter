"""Wait for the explicit-click menu host to finish activation before entering ToolStrip modal mode."""
from pathlib import Path
R=Path(__file__).resolve().parents[2]
f=R/'src/Helper/Commands/DesktopCalendarCommands.cs';s=f.read_text(encoding='utf-8')
s=s.replace('    bool selected;\n    public DesktopMenuHost','    bool selected;\n    System.Windows.Forms.Timer openTimer;\n    public DesktopMenuHost')
old='''        Shown += (s, e) => BeginInvoke(new Action(() =>
        {
            if (IsDisposed) return;
            context.Show(Cursor.Position);
        }));'''
new='''        openTimer = new System.Windows.Forms.Timer { Interval = 120 };
        openTimer.Tick += (s, e) =>
        {
            openTimer.Stop();
            if (IsDisposed || Disposing || !Visible) return;
            // This host is created only after an explicit user click, never a reminder.
            Activate();
            context.Show(this, PointToClient(Cursor.Position));
        };
        Shown += (s, e) => openTimer.Start();'''
assert s.count(old)==1;s=s.replace(old,new)
s=s.replace('        if (disposing && menu != null) {','        if (disposing && openTimer != null) { openTimer.Stop(); openTimer.Dispose(); openTimer = null; }\n        if (disposing && menu != null) {')
f.write_text(s,encoding='utf-8')
t=R/'tests/source/DesktopCalendarTests.cs';s=t.read_text(encoding='utf-8')
old='''            host.Show();
            Application.DoEvents();
            File.AppendAllText'''
new='''            host.Show();
            var wait = System.Diagnostics.Stopwatch.StartNew();
            while (!menu.Visible && wait.ElapsedMilliseconds < 1500) { Application.DoEvents(); System.Threading.Thread.Sleep(10); }
            // Opening must remain stable after the host's focus transition settles.
            var settle = System.Diagnostics.Stopwatch.StartNew();
            while (settle.ElapsedMilliseconds < 200) { Application.DoEvents(); System.Threading.Thread.Sleep(10); }
            File.AppendAllText'''
assert s.count(old)==1;s=s.replace(old,new);t.write_text(s,encoding='utf-8')
print('Explicit context menu opens after host activation; regression also checks it stays open.')
