from pathlib import Path
R=Path(__file__).resolve().parents[2]
f=R/'src/Helper/Theme/DatePicker.cs';s=f.read_text(encoding='utf-8');s=s.replace('        calendar.SetDate(initial);','''        UiUnits.Apply(calendar,UiUnits.Factor(this));
        var controlHost=(ToolStripControlHost)popup.Items[0];
        controlHost.Size=((Control)calendar).Size;popup.Size=((Control)calendar).Size;
        calendar.SetDate(initial);''');f.write_text(s,encoding='utf-8')
f=R/'src/Helper/Platform/ModuleSettings.cs';s=f.read_text(encoding='utf-8');needle='    public static void EnableInitialMovement()';s=s.replace(needle,'''    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern uint GetPrivateProfileInt(string section,string key,int fallback,string file);
    public static bool IsMovable(string name)
    {
        Check(name);
        string portable=Path.Combine(Path.GetDirectoryName(RuntimeBootstrap.RainmeterPath()),"Rainmeter.ini");
        string settings=File.Exists(portable)?portable:Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"Rainmeter","Rainmeter.ini");
        return GetPrivateProfileInt(DesktopPanels.ConfigName(name),"Draggable",1,settings)!=0;
    }
'''+needle);f.write_text(s,encoding='utf-8')
f=R/'src/Helper/Tasks/CompactTaskEditor.cs';s=f.read_text(encoding='utf-8');s=s.replace('    public event Action<TaskItem, bool> InlineSave;','    public event Action<TaskItem, bool> InlineSave;\n    public event Action InlineDragRequested;')
s=s.replace('    protected override void OnUnitMouseDown(MouseEventArgs e) { if (!Embedded) base.OnUnitMouseDown(e); }','''    protected override void OnUnitMouseDown(MouseEventArgs e)
    {
        if(!Embedded) { base.OnUnitMouseDown(e);return; }
        if(e.Button==MouseButtons.Left&&e.Y<42&&InlineDragRequested!=null) InlineDragRequested();
    }''');f.write_text(s,encoding='utf-8')
f=R/'src/Helper/Tasks/AgendaEditorHost.cs';s=f.read_text(encoding='utf-8');s=s.replace('        editor.FormClosed +=', '''        editor.InlineDragRequested += () =>
        {
            if(!ModuleSettings.IsMovable("Agenda"))return;
            Native.ReleaseCapture();Native.SendMessage(parentWindow,0x00A1,new IntPtr(2),IntPtr.Zero);
        };
        editor.FormClosed +=''');f.write_text(s,encoding='utf-8')
f=R/'src/Helper/Theme/ParchmentForm.cs';s=f.read_text(encoding='utf-8');s=s.replace('            Native.ReleaseCapture();\n            Native.SendMessage', '            if(moduleState!=null)moduleState.positioned=true;\n            Native.ReleaseCapture();\n            Native.SendMessage');f.write_text(s,encoding='utf-8')
# Tests for existing desktop layouts explicitly use module scale 1; the separate module test
# validates the new defaults and all zoom factors through the actual Rainmeter settings.
for filename in ['desktop_calendar.py','hotbar.py']:
 f=R/'tests/integration'/filename;s=f.read_text(encoding='utf-8')
 if filename=='desktop_calendar.py':
  s=s.replace(" ini['Variables']['WidgetHelper']=str(exe)"," ini['Variables']['WidgetHelper']=str(exe)")
  needle=" ini['Variables']['DataPath']=str(T/'data')+'\\\\';ini['Variables']['WidgetHelper']=str(exe)"
  s=s.replace(needle,needle+"\n ini['Variables']['@IncludeScaleDefaults']=str(p.SOURCE/'@Resources/ModuleDefaults.inc');ini['Variables'].pop('@IncludeScale',None);ini['Variables']['ModuleScale']='1'")
 else:
  needle="c.set('Variables','DataPath',str(T/'data')+'\\\\');"
  s=s.replace(needle,"c.set('Variables','@IncludeScaleDefaults',str(d.SOURCE/'@Resources/ModuleDefaults.inc'));c.remove_option('Variables','@IncludeScale');c.set('Variables','ModuleScale','1');"+needle)
 f.write_text(s,encoding='utf-8')
f=R/'tools/test.py';s=f.read_text(encoding='utf-8').replace("['hotbar.py', 'desktop_calendar.py']","['hotbar.py', 'desktop_calendar.py', 'module_scaling.py']").replace("script == 'desktop_calendar.py'","script in ('desktop_calendar.py','module_scaling.py')");f.write_text(s,encoding='utf-8')
print('Date dropdown follows its owner scale. Inline editor header moves Agenda only when Rainmeter has not locked it.')
