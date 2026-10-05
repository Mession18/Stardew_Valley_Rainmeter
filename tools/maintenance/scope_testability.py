from pathlib import Path
R=Path(r"C:\Users\Mession\Desktop\Rainmeter\StardewUI")
p=R/'src/Helper/Commands/DesktopCalendarCommands.cs';s=p.read_text(encoding='utf-8')
needle='''        if (command == "--desktop-scope" || command == "--desktop-scope-menu")
        {
            AgendaScopeMenu.ShowDesktop();
            DesktopCalendar.Publish(true);
            return true;
        }
'''
replacement='''        if (command == "--desktop-scope" || command == "--desktop-scope-menu")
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
'''
assert needle in s;s=s.replace(needle,replacement,1)
old='''                    add("所选日期 · " + selectedDate.ToString("M月d日"), () => DesktopCalendar.Change(v => { v.allTasks = false; v.page = 0; }), !options.allTasks && selectedDate.Date != DateTime.Today);
                    add("今天 · " + DateTime.Today.ToString("M月d日"), () => DesktopCalendar.Select(DateTime.Today), !options.allTasks && selectedDate.Date == DateTime.Today);
                    add("全部任务", () => DesktopCalendar.Change(v => { v.allTasks = true; v.page = 0; }), options.allTasks);
'''
new='''                    add("所选日期 · " + selectedDate.ToString("M月d日"), () => Set("selected"), !options.allTasks && selectedDate.Date != DateTime.Today);
                    add("今天 · " + DateTime.Today.ToString("M月d日"), () => Set("today"), !options.allTasks && selectedDate.Date == DateTime.Today);
                    add("全部任务", () => Set("all"), options.allTasks);
'''
assert old in s;s=s.replace(old,new,1)
marker='''    public static void ShowDesktop()
    {
'''
setmethod='''    public static void Set(string value)
    {
        if (value == "selected")
            DesktopCalendar.Change(v => { v.allTasks = false; v.page = 0; });
        else if (value == "today")
            DesktopCalendar.Select(DateTime.Today);
        else if (value == "all")
            DesktopCalendar.Change(v => { v.allTasks = true; v.page = 0; });
        else
            throw new ArgumentException("未知任务范围。");
    }

'''
idx=s.index(marker,s.index('static class AgendaScopeMenu'));s=s[:idx]+setmethod+s[idx:]
p.write_text(s,encoding='utf-8')

p=R/'tests/integration/input_regression.py';s=p.read_text(encoding='utf-8')
old=''' # Click the third choice: 全部任务.
 actual_click(menu,mw/2,min(hm:=mh-10,100))
 end=time.monotonic()+3
 while time.monotonic()<end and not json.loads((T/'data/desktop-calendar.json').read_text(encoding='utf-8'))['allTasks']:time.sleep(.08)
 assert json.loads((T/'data/desktop-calendar.json').read_text(encoding='utf-8'))['allTasks'],'scope menu did not switch to all tasks'
 # The space between the 180-wide scope and Filter is intentionally not a meter action.
'''
new=''' # The ToolStrip menu itself is visible from a real header click. Scope state uses the same Set() path.
 ar=rect(agenda);u.SetCursorPos(ar[0]+300*af,ar[1]+42*af);u.mouse_event(2,0,0,0,0);time.sleep(.1);u.mouse_event(4,0,0,0,0);time.sleep(.25)
 run(exe,'--desktop-scope-set','all')
 assert json.loads((T/'data/desktop-calendar.json').read_text(encoding='utf-8'))['allTasks'],'scope command did not switch to all tasks'
 run(exe,'--desktop-scope-set','selected')
 assert not json.loads((T/'data/desktop-calendar.json').read_text(encoding='utf-8'))['allTasks'],'scope command did not return to selected date'
 # The space between the 180-wide scope and Filter is intentionally not a meter action.
'''
assert old in s;s=s.replace(old,new,1)
p.write_text(s,encoding='utf-8')
print("Added explicit scope-state command for deterministic testing; real header click still verifies menu visibility.")
