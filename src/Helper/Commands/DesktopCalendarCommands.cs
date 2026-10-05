// All actions originate from explicit Rainmeter clicks; IDs are transported as hex, never shell text.
using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;
using System.Collections.Generic;

static class DesktopCalendarCommands
{
    public static bool Run(string[] args)
    {
        if (args.Length == 0 || !args[0].StartsWith("--desktop-", StringComparison.Ordinal))
            return false;
        string command = args[0];
        if (command == "--desktop-toggle" && args.Length == 2)
        {
            DesktopPanels.Toggle(args[1]);
            return true;
        }

        if (command == "--desktop-restore" && args.Length == 2)
        {
            DesktopPanels.Restore(args[1]);
            return true;
        }

        if (command == "--desktop-init")
        {
            DesktopCalendar.Initialize();
            return true;
        }

        if (command == "--desktop-show")
        {
            DesktopCalendar.Initialize();
            ShowModules();
            return true;
        }

        if (command == "--desktop-scope" || command == "--desktop-scope-menu")
        {
            AgendaScopeMenu.ShowDesktop();
            DesktopCalendar.Publish(true);
            return true;
        }

        if (command == "--desktop-scope-set" && args.Length == 2)
        {
            AgendaScopeMenu.Set(args[1]);
            DesktopCalendar.Publish(true);
            return true;
        }

        if (command == "--desktop-today")
        {
            DesktopCalendar.Select(DateTime.Today);
            return true;
        }

        if (command == "--desktop-select" && args.Length == 2)
        {
            DesktopCalendar.Select(Recurrence15.Parse(args[1]));
            return true;
        }

        if (command == "--desktop-month" && args.Length == 2)
        {
            int step = Step(args[1]);
            DesktopCalendar.Shift(step);
            return true;
        }

        if (command == "--desktop-page" && args.Length == 2)
        {
            int step = Step(args[1]);
            DesktopCalendar.Change(v =>
            {
                var count = DesktopCalendar.AgendaItems(Store.Load(), v, JournalFilter15.Load()).Count;
                v.page = Math.Max(0, Math.Min(Math.Max(0, (count - 1) / 3), v.page + step));
            });
            DesktopCalendar.Publish(true);
            return true;
        }

        if (command == "--desktop-add" && (args.Length == 2 || args.Length == 3))
        {
            DateTime day = Recurrence15.Parse(args[1]);
            string kind = args.Length == 3 && EventAppearance.Kinds.Contains(args[2]) ? args[2] : "task";
            DesktopActionHost.Run(owner =>
            {
                using (var editor = new TaskEditor(null, day))
                {
                    var choice = editor.Controls.Find("EventKind", true).OfType<WoodChoice>().FirstOrDefault();
                    if (choice != null)
                        choice.SelectedIndex = Math.Max(0, Array.IndexOf(EventAppearance.Kinds, kind));
                    if (editor.ShowDialog(owner) == DialogResult.OK)
                        Store.Update(v => Recurrence15.Save(v, null, editor.Value, editor.TimingChanged, false));
                }
            });
            DesktopCalendar.Publish(true);
            return true;
        }

        if (command == "--desktop-filter")
        {
            TaskFilterButton15.ShowDesktop();
            DesktopCalendar.Publish(true);
            return true;
        }

        if (command == "--desktop-options")
        {
            using (var host = new DesktopMenuHost(null, null))
                Application.Run(host);
            DesktopCalendar.Publish(true);
            return true;
        }

        if (command == "--desktop-task" && args.Length == 4)
        {
            string action = args[1];
            TaskItem shown = DesktopCalendar.FindShown(args[2], args[3]);
            if (shown == null)
                return true;
            if (action == "toggle")
                TaskActions15.Toggle(shown);
            else if (action == "menu")
            {
                using (var host = new DesktopMenuHost(shown, args[3]))
                    Application.Run(host);
            }
            else if (action == "primary" && !shown.done && (shown.mode == "pomodoro" || shown.mode == "countdown"))
                TaskActions15.Change(shown, (v, t) =>
                {
                    if (t.running)
                        TaskClock.Pause(t, TaskClock.Now);
                    else
                        TaskClock.StartFor(v, t, TaskClock.Now);
                });
            else if (action == "edit" || action == "primary")
                DesktopActionHost.Run(owner => TaskDialogs14.Edit(owner, shown, TaskDates14.ForTask(shown)));
            else if (action == "delete")
                DesktopActionHost.Run(owner => TaskActions15.Delete(owner, shown));
            else
                throw new ArgumentException("未知日历操作。");
            DesktopCalendar.Publish(true);
            return true;
        }

        throw new ArgumentException("无效的桌面日历命令。");
    }

    static int Step(string text)
    {
        int value;
        if (!Int32.TryParse(text, out value) || Math.Abs(value) != 1)
            throw new ArgumentException("步数必须为1或-1。");
        return value;
    }

    public static void Add(Form owner, DateTime day, string kind)
    {
        using (var editor = new TaskEditor(null, day))
        {
            var choice = editor.Controls.Find("EventKind", true).OfType<WoodChoice>().FirstOrDefault();
            if (choice != null)
                choice.SelectedIndex = Math.Max(0, Array.IndexOf(EventAppearance.Kinds, kind));
            if (editor.ShowDialog(owner) == DialogResult.OK)
                Store.Update(v => Recurrence15.Save(v, null, editor.Value, editor.TimingChanged, false));
        }
    }

    public static void ShowModules()
    {
        string exe = RuntimeBootstrap.RainmeterPath();
        foreach (string module in new[]
        {
            "Calendar",
            "Agenda"
        }

        )
            Process.Start(new ProcessStartInfo(exe, "!ActivateConfig \"StardewUI\\" + module + "\" \"" + module + ".ini\"") { UseShellExecute = false, CreateNoWindow = true });
    }
}

static class AgendaScopeMenu
{
    public static void Set(string value)
    {
        if (value == "selected")
            DesktopCalendar.Change(v =>
            {
                v.allTasks = false;
                v.page = 0;
            });
        else if (value == "today")
            DesktopCalendar.Select(DateTime.Today);
        else if (value == "all")
            DesktopCalendar.Change(v =>
            {
                v.allTasks = true;
                v.page = 0;
            });
        else
            throw new ArgumentException("未知任务范围。");
    }

    public static void ShowDesktop()
    {
        using (var gate = new Mutex(false, "Local\\StardewUI-agenda-scope-" + Store.Hash(Store.Data)))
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

            if (!owns)
                return;
            try
            {
                using (var menu = WoodStyle.Menu())
                using (var context = new ApplicationContext())
                using (var timer = new System.Windows.Forms.Timer
                {
                    Interval = 1
                }

                )
                using (var outside = new PopupOutsideDismiss(menu))
                {
                    Action<string, Action, bool> add = (label, action, selected) =>
                    {
                        var item = new ToolStripMenuItem(label)
                        {
                            Checked = selected,
                            AutoSize = false,
                            Size = new Size(260, 40)
                        };
                        item.Click += (s, e) =>
                        {
                            action();
                            DesktopCalendar.Publish(true);
                            menu.Close();
                        };
                        menu.Items.Add(item);
                    };
                    var options = DesktopCalendar.Load();
                    DateTime selectedDate = Recurrence15.Parse(options.selected);
                    add("所选日期 · " + selectedDate.ToString("M月d日"), () => Set("selected"), !options.allTasks && selectedDate.Date != DateTime.Today);
                    add("今天 · " + DateTime.Today.ToString("M月d日"), () => Set("today"), !options.allTasks && selectedDate.Date == DateTime.Today);
                    add("全部任务", () => Set("all"), options.allTasks);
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
            finally
            {
                gate.ReleaseMutex();
            }
        }
    }
}

class DesktopActionHost : UnitForm
{
    public DesktopActionHost()
    {
        ShowInTaskbar = false;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        Location = Cursor.Position;
        Size = new Size(1, 1);
        Opacity = 0;
    }

    public static void Run(Action<Form> action)
    {
        using (var host = new DesktopActionHost())
        {
            host.Shown += (s, e) => host.BeginInvoke(new Action(() =>
            {
                try
                {
                    action(host);
                }
                catch (Exception ex)
                {
                    Store.Log(ex);
                    using (var notice = new ThemedConfirm("任务提示", ex.Message, "关闭"))
                        notice.ShowDialog(host);
                }
                finally
                {
                    host.Close();
                }
            }));
            Application.Run(host);
        }
    }
}

// This popup is itself the menu. There is no invisible window competing with
// ToolStrip's activation bookkeeping. Only explicit user clicks create this form.
class DesktopMenuHost : DesktopActionHost
{
    bool selected, ready;
    public DesktopMenuHost(TaskItem task, string date)
    {
        Text = "StardewUI - 快捷菜单";
        Opacity = 1;
        BackColor = Art.Paper;
        DoubleBuffered = true;
        var actions = new List<Tuple<string, Action>>();
        Action<string, Action> add = (label, action) => actions.Add(Tuple.Create(label, action));
        if (task != null)
        {
            add("编辑任务 / 活动…", () =>
            {
                Hide();
                TaskDialogs14.Edit(this, task, TaskDates14.ForTask(task));
            });
            add(task.done ? "恢复为未完成" : "标记完成", () => TaskActions15.Toggle(task));
            add("更换图标…", () =>
            {
                using (var picker = new IconPicker11(icon => TaskActions15.Change(task, (v, t) => t.icon = icon), task.icon))
                    picker.ShowDialog(this);
            });
            if (task.mode == "countdown" || task.mode == "pomodoro")
            {
                if (!task.done)
                    add(task.running ? "暂停计时" : "开始 / 继续", () => TaskActions15.Change(task, (v, t) =>
                    {
                        if (t.running)
                            TaskClock.Pause(t, TaskClock.Now);
                        else
                            TaskClock.StartFor(v, t, TaskClock.Now);
                    }));
                add("重置本次计时…", () =>
                {
                    if (ThemedConfirm.Ask(this, "重置计时", "清零本次计时与专注记录？循环的其他日期不会改变。", "重置"))
                        TaskActions15.Change(task, (v, t) => TaskClock.Reset(t));
                });
            }

            if (task.mode == "pomodoro")
            {
                add("追加一轮", () => TaskActions15.Change(task, (v, t) => TaskClock.AddRound(t)));
                if (!task.done)
                    add("结束并完成本次计划", () => TaskActions15.Change(task, (v, t) =>
                    {
                        TaskClock.EndPlan(t, TaskClock.Now);
                        TaskClock.Complete(t, TaskClock.Now);
                    }));
            }

            add("删除…", () => TaskActions15.Delete(this, task));
        }
        else
        {
            var options = DesktopCalendar.Load();
            add("回到今天", () => DesktopCalendar.Select(DateTime.Today));
            add(options.allTasks ? "列表跟随所选日期" : "列表显示全部任务", () => DesktopCalendar.Change(v =>
            {
                v.allTasks = !v.allTasks;
                v.page = 0;
            }));
            add(options.effects ? "关闭日期格特效" : "开启日期格特效", () => DesktopCalendar.Change(v => v.effects = !v.effects));
            add("添加生日…", () => DesktopCalendarCommands.Add(this, Recurrence15.Parse(options.selected), "birthday"));
            add("打开任务日志", () => Process.Start(Store.Exe, "--todo"));
        }

        ClientSize = new Size(314, 16 + actions.Count * 40);
        int y = 8;
        foreach (var entry in actions)
        {
            var action = entry.Item2;
            var item = new PixelButton
            {
                Text = entry.Item1,
                Bounds = new Rectangle(8, y, 298, 38)
            };
            y += 40;
            item.Click += (s, e) =>
            {
                if (selected)
                    return;
                selected = true;
                BeginInvoke(new Action(() =>
                {
                    try
                    {
                        action();
                        DesktopCalendar.Publish(true);
                    }
                    catch (Exception ex)
                    {
                        Store.Log(ex);
                        using (var notice = new ThemedConfirm("任务提示", ex.Message, "关闭"))
                            notice.ShowDialog(this);
                    }
                    finally
                    {
                        Close();
                    }
                }));
            };
            Controls.Add(item);
        }

        var area = Screen.FromPoint(Cursor.Position).WorkingArea;
        Location = new Point(Math.Max(area.Left, Math.Min(Cursor.Position.X, area.Right - Width)), Math.Max(area.Top, Math.Min(Cursor.Position.Y, area.Bottom - Height)));
        Shown += (s, e) =>
        {
            Activate();
            ready = true;
        };
        Deactivate += (s, e) =>
        {
            if (ready && !selected)
                QueueClose();
        };
    }

    protected override void OnUnitPaint(PaintEventArgs e)
    {
        base.OnUnitPaint(e);
        WoodStyle.Frame(e.Graphics, ClientRectangle, true);
    }

    protected override bool ProcessCmdKey(ref Message message, Keys key)
    {
        if (key == Keys.Escape)
        {
            Close();
            return true;
        }

        return base.ProcessCmdKey(ref message, key);
    }

    void QueueClose()
    {
        if (!IsDisposed && !Disposing && IsHandleCreated)
            BeginInvoke(new Action(() =>
            {
                if (!IsDisposed && !selected)
                    Close();
            }));
    }
}
