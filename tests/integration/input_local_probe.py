"""Exercise the actual candidate inside isolated Rainmeter windows; no live task writes."""
from pathlib import Path
from datetime import datetime
import sys,json,shutil,time,ctypes as C,subprocess
from ctypes import wintypes as W
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/'tools'));import project as p
R=p.ROOT;skin=p.runtime_skin();T=R/'tests/results'/('input-probe-'+datetime.now().strftime('%Y%m%d-%H%M%S'));T.mkdir(parents=True)
resources=T/'Resources';shutil.copytree(p.BUILD/'Resources',resources)
exe=resources/'Tools/StardewUI.exe';(exe.parent/'project.txt').write_text(str(T),encoding='utf-8')
for name in ['data','docs']:(T/name).mkdir()
fixture={'version':6,'tasks':[{'id':'local-test','text':'输入与显示测试','mode':'none','plannedDate':'2026-10-08'}],'series':[],'slots':[None]*12,'extraSlots':[None]*24,'hotbarPage':0}
(T/'data/desktop.json').write_text(json.dumps(fixture,ensure_ascii=False),encoding='utf-8')
# Use a uniquely named plugin so the currently running released binary is never replaced.
plugin='MessionInputProbe'+datetime.now().strftime('%H%M%S');dll=p.SETTINGS.parent/'Plugins'/(plugin+'.dll');shutil.copy2(R/'builds/native/MessionStardewDrop.dll',dll)
u=C.windll.user32;u.SetProcessDPIAware();u.FindWindowW.argtypes=[W.LPCWSTR,W.LPCWSTR];u.FindWindowW.restype=W.HWND;u.GetWindowRect.argtypes=[W.HWND,C.POINTER(W.RECT)];u.GetClientRect.argtypes=[W.HWND,C.POINTER(W.RECT)];u.IsWindowVisible.argtypes=[W.HWND];u.GetParent.argtypes=[W.HWND];u.GetParent.restype=W.HWND;u.GetWindow.argtypes=[W.HWND,W.UINT];u.GetWindow.restype=W.HWND
u.SendMessageTimeoutW.argtypes=[W.HWND,W.UINT,W.WPARAM,W.LPARAM,W.UINT,W.UINT,C.POINTER(C.c_size_t)];u.SendMessageTimeoutW.restype=W.LPARAM
u.WindowFromPoint.argtypes=[W.POINT];u.WindowFromPoint.restype=W.HWND
CB=C.WINFUNCTYPE(W.BOOL,W.HWND,W.LPARAM)
def run(*args):return subprocess.run([str(x) for x in args],timeout=30,check=True,creationflags=p.NO_WINDOW)
def rect(h):
 r=W.RECT();u.GetWindowRect(h,C.byref(r));return [r.left,r.top,r.right,r.bottom]
def text(h):
 b=C.create_unicode_buffer(1024);u.GetWindowTextW(h,b,len(b));return b.value
def windows():
 a=[]
 @CB
 def each(h,_):
  if 'StardewUI' in text(h):a.append((int(h),text(h),rect(h),bool(u.IsWindowVisible(h))))
  return True
 u.EnumWindows(each,0);return a
def send(h,msg,x=0,y=0,wp=0):
 lp=((round(y)&65535)<<16)|(round(x)&65535);out=C.c_size_t();assert u.SendMessageTimeoutW(h,msg,wp,lp,2,2500,C.byref(out));return out.value
def click(h,x,y):
 r=rect(h);u.SetCursorPos(round(r[0]+x),round(r[1]+y));send(h,0x201,x,y,1);send(h,0x202,x,y)
def capture(name):
 from PIL import ImageGrab
 ImageGrab.grab(bbox=(50,50,1450,1400)).save(T/(name+'.png'))
mods=['Calendar','Agenda','Clock','Hotbar','Vitals'];targets={};handles={};live=((R/'data/desktop.json').read_bytes() if (R/'data/desktop.json').exists() else None);pt=W.POINT();u.GetCursorPos(C.byref(pt))
run(exe,'--module-init');run(exe,'--desktop-init');run(exe,'--desktop-select','2026-10-08')
try:
 for i,mod in enumerate(mods):
  target=skin/('_InputLocal'+mod);assert not target.exists();target.mkdir();targets[mod]=target;(target/'.test-owner').write_text(str(T))
  c=p.read_ini(p.SOURCE/mod/(mod+'.ini'));c.remove_option('Rainmeter','OnRefreshAction');c['Variables']['DataPath']=str(T/'data')+'\\';c['Variables']['WidgetHelper']=str(exe)
  c['Variables']['@IncludeScale']=str(T/'data/module-scales.inc');native='FileDrop' if mod=='Hotbar' else 'ModuleInput';c[native]['Plugin']=plugin;c[native]['Helper']=str(exe)
  if mod=='Hotbar':c[native]['State']=str(T/'data/slots.tsv');c[native]['Inbox']=str(T/'data/inbox')
  for sec in c.sections():
   for key in list(c[sec]):
    if key.endswith('Action'):c[sec][key]=c[sec][key].replace('#@#Tools\\StardewUI.exe',str(exe))
  for measure,filename in [('ModuleLayout','ModuleLayout.lua'),('ViewScript','DesktopCalendar.lua'),('ClockScript','Clock.lua')]:
   if c.has_section(measure):c[measure]['ScriptFile']=str(p.SOURCE/'@Resources'/filename)
  with (target/'Test.ini').open('w',encoding='utf-16') as f:c.write(f,space_around_delimiters=False)
 (T/'desktop-panel-test-map.json').write_text(json.dumps({m:str(t/'Test.ini') for m,t in targets.items()}),encoding='utf-8')
 p.bang('!RefreshApp');time.sleep(.3)
 for i,mod in enumerate(mods):
  cfg='StardewUI\\'+targets[mod].name;p.bang('!ActivateConfig',cfg,'Test.ini');p.bang('!Draggable','1',cfg);p.bang('!ZPos','1',cfg)
  p.bang('!SetWindowPosition',str(50+i*220),str(60 if i<3 else 740),'0%','0%',cfg)
 time.sleep(1)
 for mod in mods:handles[mod]=u.FindWindowW('RainmeterMeterWindow',str(targets[mod]/'Test.ini'));assert handles[mod]
 print('BEFORE='+json.dumps({m:rect(h) for m,h in handles.items()}),flush=True)
 h=handles['Calendar'];cfg='StardewUI\\'+targets['Calendar'].name;p.bang('!CommandMeasure','ModuleLayout','Resize(2)',cfg);time.sleep(.6)
 print('CAL_AFTER='+str(rect(h)),flush=True);capture('resized')
 # Reposition the agenda clear of other widgets, then click its real add button.
 p.bang('!SetWindowPosition','450','420','0%','0%','StardewUI\\'+targets['Agenda'].name);time.sleep(.3)
 h=handles['Agenda'];r=rect(h);k=(r[2]-r[0])/576;click(h,490*k,42*k);time.sleep(1)
 print('WINDOWS_AFTER_ADD='+json.dumps(windows(),ensure_ascii=True),flush=True);capture('editor-visible')
 owners=[x for x in windows() if x[1]=='StardewUI - 面板内任务编辑' and u.GetWindow(x[0],4)==h]
 assert len(owners)==1 and owners[0][3],'owned editor is not visible'
 print('DOCK_RECT='+str(owners[0][2]),flush=True)
 # Close only this test's new blank draft.
 send(owners[0][0],0x10);time.sleep(.3);click(h,391*k,42*k);time.sleep(.6);capture('filter-visible')
 print('WINDOWS_AFTER_FILTER='+json.dumps(windows(),ensure_ascii=True),flush=True)
 p.write_json(T/'probe.json',{'folder':str(T),'plugin':str(dll),'rects':{m:rect(x) for m,x in handles.items()},'windows':windows()})
finally:
 for h,title,_,_ in windows():
  if title=='StardewUI - 面板内任务编辑' and u.GetWindow(h,4) in handles.values():send(h,0x10)
 for target in targets.values():p.bang('!DeactivateConfig','StardewUI\\'+target.name)
 time.sleep(.3)
 for target in targets.values():
  if (target/'.test-owner').read_text()==str(T):
   for f in target.iterdir():f.unlink()
   target.rmdir()
 u.SetCursorPos(pt.x,pt.y)
 assert live==((R/'data/desktop.json').read_bytes() if (R/'data/desktop.json').exists() else None)
 print('PROBE_DIR='+str(T),flush=True)
