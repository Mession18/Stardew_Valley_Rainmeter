"""Replace an invisible-owner context menu with one explicit-click popup surface."""
from pathlib import Path
from datetime import datetime
import zipfile
R=Path(__file__).resolve().parents[2]
backup=R/'backups'/('release1-menu-'+datetime.now().strftime('%Y%m%d-%H%M%S')+'.zip')
with zipfile.ZipFile(backup,'w',zipfile.ZIP_DEFLATED) as z:
 for name in ('src/Helper/Commands/DesktopCalendarCommands.cs','tests/source/DesktopCalendarTests.cs','config/build.json','src/Helper/Program.cs'):
  z.write(R/name,name)
f=R/'src/Helper/Commands/DesktopCalendarCommands.cs'
s=f.read_text(encoding='utf-8');a=s.index('class DesktopMenuHost : DesktopActionHost')
s=s[:a]+'''// This popup is itself the menu. There is no invisible window competing with
// ToolStrip's activation bookkeeping. Only explicit user clicks create this form.
class DesktopMenuHost : DesktopActionHost
{
    TaskFilterButton15 filter;
    bool selected, ready;
    public DesktopMenuHost(TaskItem task, string date, bool filtering)
    {
        Text = "StardewUI - 快捷菜单";
        if (filtering)
        {
            filter = new TaskFilterButton15(JournalFilter15.Load());
            Controls.Add(filter);
            filter.Changed += (s, e) => DesktopCalendar.Publish(true);
            Shown += (s, e) => BeginInvoke(new Action(() =>
            {
                if (IsDisposed) return;
                filter.Open();
                filter.Popup.Closed += (a, b) => QueueClose();
            }));
            return;
        }
        Opacity = 1;
        BackColor = Art.Paper;
        DoubleBuffered = true;
        var actions = new List<Tuple<string, Action>>();
        Action<string, Action> add = (label, action) => actions.Add(Tuple.Create(label, action));
        if (task != null)
        {
            add("编辑任务 / 活动…", () => TaskDialogs14.Edit(this, task));
            add(task.done ? "恢复为未完成" : "标记完成", () => TaskActions15.Toggle(task));
            add("更换图标…", () => { using (var picker = new IconPicker11(icon => TaskActions15.Change(task, (v, t) => t.icon = icon), task.icon)) picker.ShowDialog(this); });
            if (task.mode == "pomodoro") add("追加一轮", () => TaskActions15.Change(task, (v, t) => TaskClock.AddRound(t)));
            add("删除…", () => TaskActions15.Delete(this, task));
        }
        else
        {
            var options = DesktopCalendar.Load();
            add("回到今天", () => DesktopCalendar.Select(DateTime.Today));
            add(options.allTasks ? "列表跟随所选日期" : "列表显示全部任务", () => DesktopCalendar.Change(v => { v.allTasks = !v.allTasks; v.page = 0; }));
            add(options.effects ? "关闭日期格特效" : "开启日期格特效", () => DesktopCalendar.Change(v => v.effects = !v.effects));
            add("添加生日…", () => DesktopCalendarCommands.Add(this, Recurrence15.Parse(options.selected), "birthday"));
            add("打开任务日志", () => Process.Start(Store.Exe, "--todo"));
        }
        ClientSize = new Size(314, 16 + actions.Count * 40);
        int y = 8;
        foreach (var entry in actions)
        {
            var action = entry.Item2;
            var item = new PixelButton { Text = entry.Item1, Bounds = new Rectangle(8, y, 298, 38) };
            y += 40;
            item.Click += (s, e) =>
            {
                if (selected) return;
                selected = true;
                BeginInvoke(new Action(() =>
                {
                    try { action(); DesktopCalendar.Publish(true); }
                    catch (Exception ex) { Store.Log(ex); using (var notice = new ThemedConfirm("任务提示", ex.Message, "关闭")) notice.ShowDialog(this); }
                    finally { Close(); }
                }));
            };
            Controls.Add(item);
        }
        var area = Screen.FromPoint(Cursor.Position).WorkingArea;
        Location = new Point(Math.Max(area.Left, Math.Min(Cursor.Position.X, area.Right - Width)), Math.Max(area.Top, Math.Min(Cursor.Position.Y, area.Bottom - Height)));
        Shown += (s, e) => { Activate(); ready = true; };
        Deactivate += (s, e) => { if (ready && !selected) QueueClose(); };
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (filter == null) WoodStyle.Frame(e.Graphics, ClientRectangle, true);
    }
    protected override bool ProcessCmdKey(ref Message message, Keys key)
    {
        if (key == Keys.Escape) { Close(); return true; }
        return base.ProcessCmdKey(ref message, key);
    }
    void QueueClose()
    {
        if (!IsDisposed && !Disposing && IsHandleCreated)
            BeginInvoke(new Action(() => { if (!IsDisposed && !selected) Close(); }));
    }
}
'''
f.write_text(s,encoding='utf-8')
f=R/'tests/source/DesktopCalendarTests.cs';s=f.read_text(encoding='utf-8')
a=s.index('        using (var host = new DesktopMenuHost(null, null, false))')
b=s.index('\n    static void Deletion()',a)
s=s[:a]+'''        using (var host = new DesktopMenuHost(null, null, false))
        {
            host.Show();
            var settle = System.Diagnostics.Stopwatch.StartNew();
            while (settle.ElapsedMilliseconds < 250) { Application.DoEvents(); System.Threading.Thread.Sleep(10); }
            Check(host.Visible && host.Controls.OfType<PixelButton>().Count() >= 5, "explicit-click context menu stays open after activation settles");
            bool before = DesktopCalendar.Load().allTasks;
            host.Controls.OfType<PixelButton>().Single(b => b.Text.Contains("列表")).PerformClick();
            Application.DoEvents();
            Check(!host.Visible && DesktopCalendar.Load().allTasks != before, "menu selection changes setting once and closes");
        }
        using (var host = new DesktopMenuHost(null, null, false))
        using (var outside = new Form { Text = "StardewUI isolated outside click" })
        {
            host.Show(); Application.DoEvents();
            outside.Show(); outside.Activate(); Application.DoEvents();
            Check(!host.Visible, "context menu dismisses when another window receives focus");
            outside.Close();
        }
    }
''' + s[b:]
f.write_text(s,encoding='utf-8')
print('Menu surface repaired; action/dismissal tests updated. Backup='+str(backup))
