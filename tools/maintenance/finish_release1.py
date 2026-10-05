"""Finish the interrupted calendar menu using the established WinForms menu lifecycle."""
from pathlib import Path
R=Path(__file__).resolve().parents[2]
f=R/'src/Helper/Commands/DesktopCalendarCommands.cs'
s=f.read_text(encoding='utf-8')
a=s.index('        var panel = new Panel { BackColor = Art.Paper, Size = new Size(324, 20 + actions.Count * 42) };')
b=s.index('\n    }\n    void QueueClose()',a)
s=s[:a]+'''        var context = WoodStyle.Menu();
        context.Name = "DesktopCalendarMenu";
        menu = context;
        foreach (var entry in actions)
        {
            var action = entry.Item2;
            var item = new ToolStripMenuItem(entry.Item1);
            item.Click += (s, e) =>
            {
                selected = true;
                BeginInvoke(new Action(() =>
                {
                    try { action(); DesktopCalendar.Publish(true); }
                    catch (Exception ex) { Store.Log(ex); using (var notice = new ThemedConfirm("任务提示", ex.Message, "关闭")) notice.ShowDialog(this); }
                    finally { Close(); }
                }));
            };
            context.Items.Add(item);
        }
        context.Closed += (s, e) => { if (!selected) QueueClose(); };
        // An ordinary context menu owns its focus bookkeeping. The previous
        // anonymous ToolStripControlHost got reactivated and immediately dismissed.
        Shown += (s, e) => BeginInvoke(new Action(() =>
        {
            if (IsDisposed) return;
            context.Show(Cursor.Position);
        }));''' + s[b:]
f.write_text(s,encoding='utf-8')
t=R/'tests/source/DesktopCalendarTests.cs';s=t.read_text(encoding='utf-8')
s=s.replace('((ToolStripControlHost)menu.Items[0]).Control.Controls.OfType<PixelButton>().Count() >= 5','menu.Items.OfType<ToolStripMenuItem>().Count() >= 5')
t.write_text(s,encoding='utf-8')
print('Context menu uses the established item-based lifecycle. Tests still require a visible, dismissible menu.')
