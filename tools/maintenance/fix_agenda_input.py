"""Repair rendered input surfaces and compact task actions. No live data or repository writes."""
from pathlib import Path
import json
R=Path(__file__).resolve().parents[2];D=R/'src/Helper'
def change(name,old,new):
 p=D/name;s=p.read_text(encoding='utf-8');assert s.count(old)==1,(name,old[:70],s.count(old));p.write_text(s.replace(old,new),encoding='utf-8')
change('Tasks/AgendaEditorHost.cs','TopLevel = false; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false;','TopLevel = true; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false;\n        StartPosition = FormStartPosition.Manual;')
change('Tasks/AgendaEditorHost.cs','[DllImport("user32.dll")] static extern IntPtr GetParent(IntPtr h);','[DllImport("user32.dll")] static extern IntPtr GetParent(IntPtr h);\n    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out Rect r);\n    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, uint cmd);')
change('Tasks/AgendaEditorHost.cs','public IntPtr NativeParent { get { return GetParent(Handle); } }','public IntPtr NativeParent { get { return GetWindow(Handle, 4); } }')
change('Tasks/AgendaEditorHost.cs','Rect r; GetClientRect(parent, out r); Bounds = new Rectangle(0, 0, r.Right, r.Bottom);','Rect r; GetWindowRect(parent, out r); Bounds = Rectangle.FromLTRB(r.Left,r.Top,r.Right,r.Bottom);')
change('Tasks/AgendaEditorHost.cs','lifetime = new System.Windows.Forms.Timer { Interval = 300 };\n        lifetime.Tick += (s,e) => { if (!DesktopPanels.IsWindow(parentWindow)) Close(); };','lifetime = new System.Windows.Forms.Timer { Interval = 60 };\n        lifetime.Tick += (s,e) => FollowPanel();')
change('Tasks/AgendaEditorHost.cs','get { var p = base.CreateParams; p.Parent = parentWindow; p.Style = (p.Style | 0x40000000) & unchecked((int)~0x80000000); return p; }','get { var p = base.CreateParams; p.Parent = parentWindow; p.Style = (p.Style & ~0x40000000) | unchecked((int)0x80000000); p.ExStyle |= 0x80; return p; }')
change('Tasks/AgendaEditorHost.cs','''        var h = Handle;
        if (GetParent(h) != parentWindow) SetParent(h, parentWindow);
        if (GetParent(h) != parentWindow) throw new InvalidOperationException("无法将编辑器放入任务列表。");
        Location = Point.Empty; Show();''','''        // Rainmeter uses UpdateLayeredWindow: native CHILD windows are not composited.
        // An owned, borderless surface at the identical rectangle remains visible and editable.
        Show(new PanelOwner(parentWindow)); FollowPanel();
        if (NativeParent != parentWindow) throw new InvalidOperationException("无法关联任务面板。");''')
change('Tasks/AgendaEditorHost.cs','    void UnitButton(string text, int y, Action action)','''    sealed class PanelOwner : IWin32Window { public IntPtr Handle { get; private set; } public PanelOwner(IntPtr h){Handle=h;} }
    void FollowPanel()
    {
        if (!DesktopPanels.IsWindow(parentWindow)) { Close(); return; }
        bool shownNow=DesktopPanels.IsWindowVisible(parentWindow);
        if (!shownNow) { if(Visible)Hide(); return; }
        Rect r; GetWindowRect(parentWindow,out r);
        var next=Rectangle.FromLTRB(r.Left,r.Top,r.Right,r.Bottom);
        if(((Control)this).Bounds!=next)
        {
            UiUnits.RawAction(()=>((Control)this).Bounds=next);
            if(editor!=null)UiUnits.Apply(editor,Math.Max(.125,Math.Min(8,next.Width/288.0)));
        }
        if(!Visible)Show(new PanelOwner(parentWindow));
    }
    protected override bool ShowWithoutActivation { get { return true; } }
    void UnitButton(string text, int y, Action action)''')
# Remove SetParent code entirely: owner and parent are deliberately different concepts.
change('Tasks/AgendaEditorHost.cs','[DllImport("user32.dll", SetLastError=true)] static extern IntPtr SetParent(IntPtr child, IntPtr parent);','')
change('Platform/ModuleSettings.cs','[DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr parent, EnumChild callback, IntPtr data);','[DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr parent, EnumChild callback, IntPtr data);\n    [DllImport("user32.dll")] static extern bool EnumWindows(EnumChild callback, IntPtr data);\n    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr hwnd, uint cmd);')
change('Platform/ModuleSettings.cs','        return found;\n    }\n    public static void Set','        if(!found)EnumWindows((h,d)=>{var text=new StringBuilder(128);GetWindowText(h,text,128);if(GetWindow(h,4)==parent&&text.ToString()=="StardewUI - 面板内任务编辑")found=true;return !found;},IntPtr.Zero);\n        return found;\n    }\n    public static void Set')
# Build the filter popup without an invisible 1x1 top-level host taking activation away.
p=D/'Tasks/TaskControls.cs';s=p.read_text(encoding='utf-8');a=s.index('        if (popup == null)',s.index('class TaskFilterButton15'));b=s.index('        var area = Screen.FromControl(this).WorkingArea;',a)
block=s[a:b];s=s[:a]+'        EnsurePopup();\n\n'+s[b:];insert=s.index('    protected override void Dispose(bool disposing)',s.index('class TaskFilterButton15'))
extra='''    void EnsurePopup()
    {
'''+block+'''    }
    public void OpenAt(Point position)
    {
        EnsurePopup();
        var area=Screen.FromPoint(position).WorkingArea;
        position.X=Math.Max(area.Left,Math.Min(position.X,area.Right-popup.Width));
        position.Y=Math.Max(area.Top,Math.Min(position.Y,area.Bottom-popup.Height));
        popup.Show(position);
    }
    public static void ShowDesktop()
    {
        using(var button=new TaskFilterButton15(JournalFilter15.Load()))
        using(var context=new ApplicationContext())
        using(var timer=new System.Windows.Forms.Timer{Interval=1})
        {
            button.Changed+=(s,e)=>DesktopCalendar.Publish(true);
            timer.Tick+=(s,e)=>{timer.Stop();button.OpenAt(Cursor.Position);button.Popup.Closed+=(a,b)=>context.ExitThread();};
            timer.Start();Application.Run(context);
        }
    }

'''
s=s[:insert]+extra+s[insert:];p.write_text(s,encoding='utf-8')
change('Commands/DesktopCalendarCommands.cs','''            using (var host = new DesktopMenuHost(null, null, true))
                Application.Run(host);''','''            TaskFilterButton15.ShowDesktop();''')
change('Commands/DesktopCalendarCommands.cs','        if (command == "--desktop-today")','''        if(command=="--desktop-scope") { DesktopCalendar.Change(v=>{v.allTasks=!v.allTasks;v.page=0;});DesktopCalendar.Publish(true);return true; }
        if (command == "--desktop-today")''')
needle='            if (task.mode == "pomodoro") add("追加一轮", () => TaskActions15.Change(task, (v, t) => TaskClock.AddRound(t)));'
change('Commands/DesktopCalendarCommands.cs',needle,'''            if(task.mode=="countdown"||task.mode=="pomodoro")
            {
                if(!task.done)add(task.running?"暂停计时":"开始 / 继续",()=>TaskActions15.Change(task,(v,t)=>{if(t.running)TaskClock.Pause(t,TaskClock.Now);else TaskClock.StartFor(v,t,TaskClock.Now);}));
                add("重置本次计时…",()=>{if(ThemedConfirm.Ask(this,"重置计时","清零本次计时与专注记录？循环的其他日期不会改变。","重置"))TaskActions15.Change(task,(v,t)=>TaskClock.Reset(t));});
            }
            if (task.mode == "pomodoro")
            {
                add("追加一轮", () => TaskActions15.Change(task, (v, t) => TaskClock.AddRound(t)));
                if(!task.done)add("结束并完成本次计划",()=>TaskActions15.Change(task,(v,t)=>{TaskClock.EndPlan(t,TaskClock.Now);TaskClock.Complete(t,TaskClock.Now);}));
            }''')
change('Calendar/AgendaDrawing.cs','new Rectangle(32, 20, 310, 42), 28','new Rectangle(32, 20, 310, 42), 24')
change('Calendar/AgendaDrawing.cs','"任务列表 · 全部"','"全部任务 ▾"')
change('Calendar/AgendaDrawing.cs','+ " · 待办"','+ " · 待办 ▾"')
change('Calendar/AgendaDrawing.cs','没有符合筛选的任务\\n点击“+ 添加”在此面板编辑','没有符合筛选的任务\\n点击左上日期切换全部任务\\n点击“+ 添加”新建')
change('Calendar/DesktopCalendar.cs','"agenda-compact-v1"','"agenda-input-fix-v2"')
# Adapt architectural tests to an owned visual editor, keeping all save/hide/state tests.
p=R/'tests/source/CompactPanelsTests.cs';s=p.read_text(encoding='utf-8').replace('host.NativeParent==parent.Handle&&!host.TopLevel&&!editor.TopLevel','host.NativeParent==parent.Handle&&host.TopLevel&&!host.ShowInTaskbar&&!editor.TopLevel').replace('editor is a native child, not a task popup','editor is an owned visible surface aligned with the task panel')
s=s.replace('parent.Hide();Application.DoEvents();','parent.Hide();System.Threading.Thread.Sleep(90);Application.DoEvents();').replace('parent.Show();Application.DoEvents();Check(host.Visible','parent.Show();System.Threading.Thread.Sleep(90);Application.DoEvents();Check(host.Visible');p.write_text(s,encoding='utf-8')
print('Repaired docked editor compositor, filter popup activation and full task action menu. Live program unchanged.')
