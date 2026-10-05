
from pathlib import Path
R=Path(r'C:\Users\Mession\Desktop\Rainmeter\StardewUI')

def rep(path, old, new, count=1):
    p=R/path
    s=p.read_text(encoding='utf-8')
    n=s.count(old)
    assert n==count, (path, n, old[:100])
    p.write_text(s.replace(old,new,count),encoding='utf-8')

# 1) Desktop agenda uses the same independent parchment task dialog as the original journal.
p=R/'src/Helper/Commands/DesktopCalendarCommands.cs'
s=p.read_text(encoding='utf-8')
s=s.replace(
'''        if(command=="--desktop-scope") { DesktopCalendar.Change(v=>{v.allTasks=!v.allTasks;v.page=0;});DesktopCalendar.Publish(true);return true; }
''',
'''        if (command == "--desktop-scope" || command == "--desktop-scope-menu")
        {
            AgendaScopeMenu.ShowDesktop();
            DesktopCalendar.Publish(true);
            return true;
        }
''')
s=s.replace(
'''            AgendaEditorHost.Open(null, day, kind);
            DesktopCalendar.Publish(true); return true;
''',
'''            DesktopActionHost.Run(owner =>
            {
                using (var editor = new TaskEditor(null, day))
                {
                    var choice = editor.Controls.Find("EventKind", true).OfType<WoodChoice>().FirstOrDefault();
                    if (choice != null) choice.SelectedIndex = Math.Max(0, Array.IndexOf(EventAppearance.Kinds, kind));
                    if (editor.ShowDialog(owner) == DialogResult.OK)
                        Store.Update(v => Recurrence15.Save(v, null, editor.Value, editor.TimingChanged, false));
                }
            });
            DesktopCalendar.Publish(true); return true;
''',1)
s=s.replace(
'''            else if (action == "edit" || action == "primary")
                AgendaEditorHost.Open(shown, TaskDates14.ForTask(shown));
''',
'''            else if (action == "edit" || action == "primary")
                DesktopActionHost.Run(owner => TaskDialogs14.Edit(owner, shown, TaskDates14.ForTask(shown)));
''')
s=s.replace(
'''    public static void Add(Form owner, DateTime day, string kind)
    {
        AgendaEditorHost.Open(null, day, kind);
    }
''',
'''    public static void Add(Form owner, DateTime day, string kind)
    {
        using (var editor = new TaskEditor(null, day))
        {
            var choice = editor.Controls.Find("EventKind", true).OfType<WoodChoice>().FirstOrDefault();
            if (choice != null) choice.SelectedIndex = Math.Max(0, Array.IndexOf(EventAppearance.Kinds, kind));
            if (editor.ShowDialog(owner) == DialogResult.OK)
                Store.Update(v => Recurrence15.Save(v, null, editor.Value, editor.TimingChanged, false));
        }
    }
''')
s=s.replace(
'''            add("编辑任务 / 活动…", () => { Hide(); AgendaEditorHost.Open(task, TaskDates14.ForTask(task)); });
''',
'''            add("编辑任务 / 活动…", () => { Hide(); TaskDialogs14.Edit(this, task, TaskDates14.ForTask(task)); });
''')
# Insert quick scope menu before DesktopActionHost.
marker='''class DesktopActionHost : UnitForm
'''
scope=r'''static class AgendaScopeMenu
{
    public static void ShowDesktop()
    {
        using (var gate = new Mutex(false, "Local\\StardewUI-agenda-scope-" + Store.Hash(Store.Data)))
        {
            bool owns;
            try { owns = gate.WaitOne(0); } catch (AbandonedMutexException) { owns = true; }
            if (!owns) return;
            try
            {
                using (var menu = WoodStyle.Menu())
                using (var context = new ApplicationContext())
                using (var timer = new System.Windows.Forms.Timer { Interval = 1 })
                using (var outside = new PopupOutsideDismiss(menu))
                {
                    Action<string, Action, bool> add = (label, action, selected) =>
                    {
                        var item = new ToolStripMenuItem(label) { Checked = selected, AutoSize = false, Size = new Size(260, 40) };
                        item.Click += (s, e) => { action(); DesktopCalendar.Publish(true); menu.Close(); };
                        menu.Items.Add(item);
                    };
                    var options = DesktopCalendar.Load();
                    DateTime selectedDate = Recurrence15.Parse(options.selected);
                    add("所选日期 · " + selectedDate.ToString("M月d日"), () => DesktopCalendar.Change(v => { v.allTasks = false; v.page = 0; }), !options.allTasks && selectedDate.Date != DateTime.Today);
                    add("今天 · " + DateTime.Today.ToString("M月d日"), () => DesktopCalendar.Select(DateTime.Today), !options.allTasks && selectedDate.Date == DateTime.Today);
                    add("全部任务", () => DesktopCalendar.Change(v => { v.allTasks = true; v.page = 0; }), options.allTasks);
                    timer.Tick += (s, e) =>
                    {
                        timer.Stop();
                        menu.Closed += (a, b) => context.ExitThread();
                        menu.Show(Cursor.Position);
                    };
                    timer.Start();
                    Application.Run(context);
                }
            }
            finally { gate.ReleaseMutex(); }
        }
    }
}

'''
assert marker in s
s=s.replace(marker,scope+marker,1)
p.write_text(s,encoding='utf-8')

# 2) Shrink the clickable scope area; blank strip between scope/filter becomes native draggable area.
ini=R/'src/StardewUI/Agenda/Agenda.ini'
data=ini.read_text(encoding='utf-16')
data=data.replace('Information=Clock-width task panel; tasks are edited inside the module.','Information=Clock-width task panel; task editing opens the parchment dialog.')
data=data.replace('W=(310*#WidgetScale#)\nH=(40*#WidgetScale#)\nLeftMouseUpAction=["#@#Tools\\StardewUI.exe" "--desktop-scope"]',
                  'W=(180*#WidgetScale#)\nH=(40*#WidgetScale#)\nLeftMouseUpAction=["#@#Tools\\StardewUI.exe" "--desktop-scope-menu"]',1)
ini.write_text(data,encoding='utf-16')

# 3) Make the painted title match the smaller real hit target.
rep('src/Helper/Calendar/AgendaDrawing.cs',
'''            Text(g, title, new Rectangle(32, 20, 310, 42), 24, Art.Ink);
''',
'''            Text(g, title, new Rectangle(32, 20, 180, 42), 22, Art.Ink);
''')

# 4) Re-layout calendar cells: lunar/holiday left, event/birthday right, status bottom.
p=R/'src/Helper/Calendar/CalendarDrawing.cs'
s=p.read_text(encoding='utf-8')
old='''                Text(g, day.Day.ToString(), new Rectangle(r.X + 8, r.Y + 2, 40, 30), 30, day.Month == month.Month ? Art.Ink : Color.FromArgb(153, 116, 76));
                var icons = entries.Where(t => !String.IsNullOrEmpty(t.icon)).Take(2).ToArray();
                for (int k = 0; k < icons.Length; k++)
                    TaskIcon15.Draw(g, icons[k].icon, new Rectangle(r.Right - 25 - k * 21, r.Y + 6, 20, 20));
                string label = info.labels.Length > 1 ? String.Join("·", info.labels) : info.primary;
                if (!info.special && entries.Any(t => t.eventKind == "birthday"))
                    label = "生日";
                else if (!info.special && entries.Any(t => t.eventKind == "anniversary"))
                    label = "纪念日";
                Text(g, label, new Rectangle(r.X + 8, r.Y + 30, r.Width - 16, 20), info.labels.Length > 1 ? 15 : 18, info.special ? EventAppearance.ColorOf(info.color) : Art.Ink, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                if (entries.Length > 0)
                {
                    int complete = entries.Count(t => t.done), pending = entries.Length - complete;
                    Text(g, "待" + pending + " · 完" + complete, new Rectangle(r.X + 5, r.Y + 50, r.Width - 10, 18), 17, pending == 0 ? Color.FromArgb(69, 115, 57) : Art.Ink, Center);
                }

                if (!String.IsNullOrEmpty(info.secondary) && entries.Length > 0)
                    Text(g, entries.Length.ToString(), new Rectangle(r.Right - 19, r.Y + 4, 16, 19), 13, Art.Ink, Center);
'''
new='''                Text(g, day.Day.ToString(), new Rectangle(r.X + 7, r.Y + 2, 38, 27), 27, day.Month == month.Month ? Art.Ink : Color.FromArgb(153, 116, 76));
                string lunar = info.primary;
                Text(g, lunar, new Rectangle(r.X + 6, r.Y + 29, 40, 18), info.special ? 12 : 13, info.special ? EventAppearance.ColorOf(info.color) : Color.FromArgb(112, 77, 47), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

                var events = entries.Where(t => t.eventKind == "birthday" || t.eventKind == "event" || t.eventKind == "anniversary").Take(2).ToArray();
                if (events.Length > 0)
                {
                    string[] labels = events.Select(t =>
                    {
                        string text = (t.text ?? "").Replace("\\n", " ").Replace("\\r", " ").Trim();
                        string kind = EventAppearance.KindLabel(t);
                        if (text.Length == 0) return kind;
                        if (kind == "生日" && !text.Contains("生日")) return text + "生日";
                        if (kind == "纪念日" && !text.Contains("纪念")) return text + "纪念";
                        if (kind == "活动" && !text.Contains("活动")) return text + "活动";
                        return text;
                    }).ToArray();
                    Text(g, String.Join("\\n", labels), new Rectangle(r.X + 47, r.Y + 4, r.Width - 52, 43), 11, Art.Ink, TextFormatFlags.Left | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis);
                }

                if (entries.Length > 0)
                {
                    int complete = entries.Count(t => t.done), unfinished = entries.Length - complete;
                    string status = "待" + entries.Length + "  完" + complete + "  未" + unfinished;
                    Text(g, status, new Rectangle(r.X + 4, r.Y + 50, r.Width - 8, 17), 13, unfinished == 0 ? Color.FromArgb(69, 115, 57) : Art.Ink, Center);
                }
'''
assert s.count(old)==1, s.count(old)
s=s.replace(old,new)
p.write_text(s,encoding='utf-8')

# 5) Focus regression: verify toast preserves whatever foreground Windows allowed, not that test process can steal foreground.
p=R/'tests/source/TestsCalendar14.cs'
s=p.read_text(encoding='utf-8')
old='''            Check(GetForegroundWindow() == typing.Handle && GetFocus() == box.Handle, "fixture textbox owns foreground input before toast");
            for (int n = 0; n < 8; n++)
                using (var toast = new ReminderToast("阶段完成：不应打断输入。"))
                {
                    toast.Show();
                    Application.DoEvents();
                    Check((GetWindowLongPtrW(toast.Handle, -20).ToInt64() & 0x08000000) != 0, "notification has WS_EX_NOACTIVATE");
                    Check(GetForegroundWindow() == typing.Handle && GetFocus() == box.Handle, "toast arrival preserves active textbox " + n + " foreground=" + GetForegroundWindow() + " expected=" + typing.Handle + " focus=" + GetFocus() + " expectedBox=" + box.Handle);
'''
new='''            Check(GetFocus() == box.Handle, "fixture textbox owns this UI thread's input focus before toast");
            for (int n = 0; n < 8; n++)
                using (var toast = new ReminderToast("阶段完成：不应打断输入。"))
                {
                    IntPtr foregroundBefore = GetForegroundWindow(), focusBefore = GetFocus();
                    toast.Show();
                    Application.DoEvents();
                    Check((GetWindowLongPtrW(toast.Handle, -20).ToInt64() & 0x08000000) != 0, "notification has WS_EX_NOACTIVATE");
                    Check(GetForegroundWindow() == foregroundBefore && GetFocus() == focusBefore, "toast arrival preserves foreground/focus " + n);
'''
assert s.count(old)==1
s=s.replace(old,new)
s=s.replace('''                    Check(GetForegroundWindow() == typing.Handle && GetFocus() == box.Handle, "toast dismissal preserves textbox " + n);
''','''                    Check(GetFocus() == box.Handle, "toast dismissal preserves textbox " + n);
''')
p.write_text(s,encoding='utf-8')

print('Applied independent task dialog, compact scope menu/hit area, calendar status/event layout, and robust focus regression.')
