"""Real Rainmeter compact panels + inline editor, using owned skins and isolated task data."""
from pathlib import Path
from datetime import datetime
import ctypes as C
from ctypes import wintypes as W
import json,shutil,subprocess,sys,time
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/'tools'))
import project as p
resources=p.runtime_skin()/'@Resources' if '--installed' in sys.argv else p.BUILD/'Resources'
skin=p.runtime_skin();T=p.ROOT/'tests/results'/('compact-desktop-'+datetime.now().strftime('%Y%m%d-%H%M%S'))
for name in ['Resources/Tools','Resources/Images','Resources/Fonts','data','docs']:(T/name).mkdir(parents=True,exist_ok=True)
exe=T/'Resources/Tools/StardewUI.exe';shutil.copy2(resources/'Tools/StardewUI.exe',exe);(exe.parent/'project.txt').write_text(str(T),encoding='utf-8')
for name in ['panel','row','close','checked','unchecked']:shutil.copy2(resources/f'Images/{name}.png',T/f'Resources/Images/{name}.png')
font=resources/'Fonts/KNMaiyuan-Regular.ttf'
if font.exists():shutil.copy2(font,T/'Resources/Fonts/KNMaiyuan-Regular.ttf')
shutil.copytree(resources/'IconLibrary',T/'Resources/IconLibrary')
fixture={'version':6,'slots':[None]*12,'extraSlots':[None]*24,'hotbarPage':0,'tasks':[
 {'id':'row-a','text':'隔离任务：测试嵌入编辑','plannedDate':'2026-10-08','mode':'none','eventEffect':'hearts','icon':'stardew:weapon-65'},
 {'id':'row-b','text':'完成记录','plannedDate':'2026-10-08','mode':'none','done':True}], 'series':[],'pomodoro':{'completedSinceLongRest':0}}
(T/'data/desktop.json').write_text(json.dumps(fixture,ensure_ascii=False),encoding='utf-8')
def run(*args):return subprocess.run([str(a) for a in args],check=True,timeout=25,creationflags=p.NO_WINDOW)
run(exe,'--desktop-init');run(exe,'--desktop-select','2026-10-08')
names={'Calendar':'_CompactCalendarTest','Agenda':'_CompactAgendaTest','Clock':'_CompactClockTest'};targets=[]
for kind,name in names.items():
 target=skin/name
 if target.exists():raise RuntimeError('Previous test skin remains; do not overwrite it.')
 target.mkdir();targets.append(target);(target/'.test-owner').write_text(str(T),encoding='utf-8')
 ini=p.read_ini(p.SOURCE/kind/(kind+'.ini'));ini.remove_option('Rainmeter','OnRefreshAction')
 ini['Variables']['DataPath']=str(T/'data')+'\\';ini['Variables']['WidgetHelper']=str(exe)
 ini['Variables']['@IncludeScaleDefaults']=str(p.SOURCE/'@Resources/ModuleDefaults.inc');ini['Variables'].pop('@IncludeScale',None);ini['Variables']['ModuleScale']='1'
 if kind!='Clock':ini['Variables']['WidgetScale']='0.35' if kind=='Calendar' else '0.5';ini['ViewScript']['ScriptFile']=str(p.SOURCE/'@Resources/DesktopCalendar.lua')
 for section in ini.sections():
  for key in list(ini[section]):
   if key.endswith('Action'):ini[section][key]=ini[section][key].replace('#@#Tools\\StardewUI.exe',str(exe))
 with (target/'Test.ini').open('w',encoding='utf-16') as f:ini.write(f,space_around_delimiters=False)
(T/'desktop-panel-test-map.json').write_text(json.dumps({kind:str(skin/name/'Test.ini') for kind,name in names.items() if kind!='Clock'}),encoding='utf-8')
u=C.windll.user32;u.SetProcessDPIAware()
u.SendMessageTimeoutW.argtypes=[W.HWND,W.UINT,W.WPARAM,W.LPARAM,W.UINT,W.UINT,C.POINTER(C.c_size_t)];u.SendMessageTimeoutW.restype=W.LPARAM
u.GetWindowRect.argtypes=[W.HWND,C.POINTER(W.RECT)];u.GetParent.argtypes=[W.HWND];u.GetParent.restype=W.HWND
u.IsWindow.argtypes=[W.HWND];u.IsWindowVisible.argtypes=[W.HWND];u.GetWindowThreadProcessId.argtypes=[W.HWND,C.POINTER(W.DWORD)]
u.GetWindowTextW.argtypes=[W.HWND,W.LPWSTR,C.c_int];u.GetClassNameW.argtypes=[W.HWND,W.LPWSTR,C.c_int]
k=C.windll.kernel32;k.OpenProcess.argtypes=[W.DWORD,W.BOOL,W.DWORD];k.OpenProcess.restype=W.HANDLE
k.QueryFullProcessImageNameW.argtypes=[W.HANDLE,W.DWORD,W.LPWSTR,C.POINTER(W.DWORD)];k.CloseHandle.argtypes=[W.HANDLE]
def text(h):
 b=C.create_unicode_buffer(2048);u.GetWindowTextW(h,b,len(b));return b.value
def content(h):
    # GetWindowText on another process reads the cached caption, not edited control text.
    b=C.create_unicode_buffer(2048);result=C.c_size_t()
    if not u.SendMessageTimeoutW(h,0x0D,len(b),C.cast(b,C.c_void_p).value,2,2500,C.byref(result)):raise RuntimeError('Owned textbox read timed out')
    return b.value
def cls(h):
 b=C.create_unicode_buffer(160);u.GetClassNameW(h,b,len(b));return b.value
def owned(h):
 pid=W.DWORD();u.GetWindowThreadProcessId(h,C.byref(pid));handle=k.OpenProcess(0x1000,False,pid.value)
 if not handle:return False
 try:
  b=C.create_unicode_buffer(32768);n=W.DWORD(len(b));return bool(k.QueryFullProcessImageNameW(handle,0,b,C.byref(n))) and b.value.lower()==str(exe).lower()
 finally:k.CloseHandle(handle)
CALLBACK=C.WINFUNCTYPE(W.BOOL,W.HWND,W.LPARAM)
def windows():
 result={}
 @CALLBACK
 def collect(h,_):
  title=text(h)
  for kind,name in names.items():
   if title.endswith('\\'+name+'\\Test.ini'):result[kind]=h
  if title=='StardewUI - 任务编辑' and owned(h):result['PopupEditor']=h
  return True
 u.EnumWindows(collect,0);return result
def children(h):
 found=[]
 @CALLBACK
 def collect(child,_):
  if owned(child):found.append(child)
  return True
 u.EnumChildWindows(h,collect,0);return found
def host(h):return next((c for c in children(h) if text(c)=='StardewUI - 面板内任务编辑'),None)
def message(h,code,x=0,y=0,flags=0):
 result=C.c_size_t();lp=((round(y)&65535)<<16)|(round(x)&65535)
 if not u.SendMessageTimeoutW(h,code,flags,lp,2,2500,C.byref(result)):raise RuntimeError('Owned test window timed out: '+text(h))
def click(h,x,y):message(h,0x201,x,y,1);message(h,0x202,x,y)
def rect(h):
 r=W.RECT();u.GetWindowRect(h,C.byref(r));return [r.left,r.top,r.right,r.bottom]
def capture(h,name):run('powershell.exe','-NoProfile','-File',p.ROOT/'tools/capture-window.ps1','-Handle',h,'-Output',T/name)
def wait(check,label):
 end=time.monotonic()+10
 while time.monotonic()<end:
  if check():return
  time.sleep(.08)
 raise AssertionError(label)
def state(name='desktop.json'):
 for _ in range(20):
  try:return json.loads((T/'data'/name).read_text(encoding='utf-8-sig'))
  except PermissionError:time.sleep(.04)
 raise RuntimeError('Fixture locked')
def button(h,label):return next(c for c in children(h) if text(c)==label and 'BUTTON' in cls(c).upper())
def press(h):
 # Button.Click via native BM_CLICK; no global cursor movement or mismatched DPI coordinates.
 message(h,0x00F5)
def settext(h,value):
 string=C.create_unicode_buffer(value);result=C.c_size_t()
 if not u.SendMessageTimeoutW(h,0x0C,0,C.cast(string,C.c_void_p).value,2,2500,C.byref(result)):raise RuntimeError('Test textbox write timed out')
live=((p.ROOT/'data/desktop.json').read_bytes() if (p.ROOT/'data/desktop.json').exists() else None)
try:
 p.bang('!RefreshApp');time.sleep(.5)
 for kind,name in names.items():p.bang('!ActivateConfig','StardewUI\\'+name,'Test.ini')
 wait(lambda:all(x in windows() for x in names),'test skins did not load');ws=windows();calendar=ws['Calendar'];agenda=ws['Agenda'];clock=ws['Clock']
 for kind,x,y in [('Clock',40,40),('Calendar',350,40),('Agenda',350,300)]:p.bang('!SetWindowPosition',str(x),str(y),'0%','0%','StardewUI\\'+names[kind])
 time.sleep(1)
 scale=(rect(clock)[2]-rect(clock)[0])/288;calScale=(rect(calendar)[2]-rect(calendar)[0])/760;agendaScale=(rect(agenda)[2]-rect(agenda)[0])/576
 assert abs((rect(calendar)[2]-rect(calendar)[0])-760*.35*scale)<=2
 assert abs((rect(calendar)[3]-rect(calendar)[1])-620*.35*scale)<=2
 assert abs((rect(agenda)[2]-rect(agenda)[0])-(rect(clock)[2]-rect(clock)[0]))<=1,'agenda not clock width'
 capture(calendar,'calendar-compact.png');capture(agenda,'agenda-compact.png')
 # Click the actual clock date and quest hit meters; each independently toggles its panel.
 click(clock,186*scale,39*scale);wait(lambda:not u.IsWindowVisible(calendar),'date did not hide calendar');assert u.IsWindowVisible(agenda)
 click(clock,186*scale,39*scale);wait(lambda:u.IsWindowVisible(calendar),'date did not show calendar')
 click(clock,234*scale,286*scale);wait(lambda:not u.IsWindowVisible(agenda),'quest did not hide agenda');assert u.IsWindowVisible(calendar)
 click(clock,234*scale,286*scale);wait(lambda:u.IsWindowVisible(agenda),'quest did not show agenda')
 # Open an existing task through its Rainmeter text hit target.
 time.sleep(.7);click(agenda,210*agendaScale,130*agendaScale)
 wait(lambda:host(agenda) is not None,'inline editor did not attach');editorHost=host(agenda)
 assert u.GetParent(editorHost)==agenda and 'PopupEditor' not in windows(),'editor opened as another top-level window'
 capture(editorHost,'editor-in-agenda.png');capture(agenda,'agenda-with-embedded-editor.png')
 p.bang('!ZPos','1','StardewUI\\'+names['Agenda']);time.sleep(.2)
 from PIL import ImageGrab
 ImageGrab.grab(bbox=tuple(rect(agenda)),all_screens=True).save(T/'editor-screen.png')
 box=next(c for c in children(editorHost) if 'EDIT' in cls(c).upper() and text(c)=='隔离任务：测试嵌入编辑')
 settext(box,'隐藏面板仍保留此草稿')
 click(clock,234*scale,286*scale);wait(lambda:not u.IsWindowVisible(agenda),'failed to hide editor panel')
 p.write_json(T/'draft-hide-debug.json',{'host_alive':bool(u.IsWindow(editorHost)),'host_visible':bool(u.IsWindowVisible(editorHost)),'box_alive':bool(u.IsWindow(box)),'text':content(box),'class':cls(box)})
 assert u.IsWindow(editorHost) and content(box)=='隐藏面板仍保留此草稿'
 click(clock,234*scale,286*scale);wait(lambda:u.IsWindowVisible(editorHost),'failed to restore draft')
 press(button(editorHost,'返回'));wait(lambda:host(agenda) is None,'return did not close inline editor')
 assert state()['tasks'][0]['text']=='隔离任务：测试嵌入编辑','cancel overwrote task'
 # Calendar add uses the SAME agenda child host and retains the selected date.
 click(calendar,627*calScale,586*calScale);wait(lambda:host(agenda) is not None,'calendar add did not use inline editor')
 editorHost=host(agenda);emptyEdits=[c for c in children(editorHost) if 'EDIT' in cls(c).upper() and not text(c)]
 box=emptyEdits[0];settext(box,'从小日历新增任务')
 press(button(editorHost,'保存'));wait(lambda:host(agenda) is None,'inline save did not return')
 wait(lambda:any(t['text']=='从小日历新增任务' for t in state()['tasks']),'inline add not saved')
 added=next(t for t in state()['tasks'] if t['text']=='从小日历新增任务');assert added['plannedDate']=='2026-10-08'
 assert 'PopupEditor' not in windows()
 # Row completion and month navigation stay functional with the new hit rectangles.
 time.sleep(.7);click(agenda,57*agendaScale,125*agendaScale);wait(lambda:state()['tasks'][0].get('done'),'new checkbox hit rectangle failed')
 click(calendar,703*calScale,44*calScale);wait(lambda:state('desktop-calendar.json')['month']=='2026-11-01','next month failed')
 assert live==((p.ROOT/'data/desktop.json').read_bytes() if (p.ROOT/'data/desktop.json').exists() else None),'real data changed during isolated verification'
 report={'passed':True,'helper_sha256':p.sha(exe),'calendar_half_width_height':True,'agenda_clock_width':True,'independent_toggles':True,'editor_is_child':True,'no_task_edit_popup':True,'draft_preserved_while_hidden':True,'save_cancel_and_date':True,'checkbox_hit_test':True,'month_navigation':True,'real_data_unchanged':True,'dpi_factor':scale}
 p.write_json(T/'PASS.json',report);(p.ROOT/'docs/latest-desktop-calendar-runtime.txt').write_text(str(T),encoding='utf-8')
 print('PASS: compact dimensions, independent clock toggles, real child editor, hidden draft, save/cancel, calendar date and checkbox.',flush=True)
finally:
 ws=windows()
 if 'Agenda' in ws:
  h=host(ws['Agenda'])
  if h:message(h,0x10)
 for name in names.values():p.bang('!DeactivateConfig','StardewUI\\'+name)
 time.sleep(.4)
 for target in targets:
  if (target/'.test-owner').read_text(encoding='utf-8')==str(T):
   (target/'Test.ini').unlink();(target/'.test-owner').unlink();target.rmdir()
print('TEST_ROOT='+str(T),flush=True)
