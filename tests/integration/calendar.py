"""Check date-click binding, calendar singleton and journal placement in an isolated Rainmeter skin."""
from pathlib import Path
from datetime import datetime,date
import json,shutil,subprocess,time,ctypes as C,configparser
from ctypes import wintypes as W
import sys
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"tools"))
import project as d
R=d.ROOT;skin=Path(json.loads(d.STATE.read_text(encoding='utf-8'))['skin_path'])
T=R/'tests/results'/('calendar14-runtime-'+datetime.now().strftime('%Y%m%d-%H%M%S'))
for name in ('Tools','Images','Fonts','data'):(T/name).mkdir(parents=True,exist_ok=True)
exe=T/'Tools/StardewUI.exe';shutil.copy2(skin/'@Resources/Tools/StardewUI.exe',exe);(T/'Tools/project.txt').write_text(str(T),encoding='utf-8')
for name in ('row','panel','close','checked','unchecked'):shutil.copy2(skin/'@Resources/Images'/(name+'.png'),T/'Images'/(name+'.png'))
if (skin/'@Resources/Fonts/KNMaiyuan-Regular.ttf').exists():
    shutil.copy2(skin/'@Resources/Fonts/KNMaiyuan-Regular.ttf',T/'Fonts/KNMaiyuan-Regular.ttf')
(T/'data/desktop.json').write_text(json.dumps(dict(version=5,slots=[None]*12,extraSlots=[None]*24,hotbarPage=0,pomodoro={'completedSinceLongRest':0},tasks=[dict(id='fixture',text='日历联动测试：不改真实待办',mode='none',plannedDate=date.today().isoformat(),alertPending=True)]),ensure_ascii=False),encoding='utf-8')
def run(*args):return subprocess.run([str(x) for x in args],check=True,timeout=15,creationflags=subprocess.CREATE_NO_WINDOW)
run(exe,'--sync')
name='StardewUI\\_Calendar14Test';target=skin/'_Calendar14Test'
if target.exists():raise RuntimeError('Previous test skin remains; do not overwrite it.')
target.mkdir();(target/'.test-owner').write_text(str(T))
c=configparser.ConfigParser(interpolation=None);c.optionxform=str;c.read(skin/'Clock/Clock.ini',encoding='utf-16')
c.remove_option('Rainmeter','OnRefreshAction');c.set('Variables','DataPath',str(T/'data')+'\\')
for sec in c.sections():
 for key in list(c[sec]):
  if key.endswith('Action'):c.set(sec,key,c.get(sec,key).replace('#@#Tools\\StardewUI.exe',str(exe)))
with (target/'Test.ini').open('w',encoding='utf-16') as f:c.write(f,space_around_delimiters=False)
u=C.windll.user32;u.SetProcessDPIAware();u.SendMessageTimeoutW.argtypes=[W.HWND,W.UINT,W.WPARAM,W.LPARAM,W.UINT,W.UINT,C.POINTER(C.c_size_t)];u.SendMessageTimeoutW.restype=W.LPARAM
u.GetWindowThreadProcessId.argtypes=[W.HWND,C.POINTER(W.DWORD)]
k=C.windll.kernel32;k.OpenProcess.argtypes=[W.DWORD,W.BOOL,W.DWORD];k.OpenProcess.restype=W.HANDLE
k.QueryFullProcessImageNameW.argtypes=[W.HANDLE,W.DWORD,W.LPWSTR,C.POINTER(W.DWORD)];k.CloseHandle.argtypes=[W.HANDLE]
def process_exe(pid):
 handle=k.OpenProcess(0x1000,False,pid)
 if not handle:return ''
 try:
  text=C.create_unicode_buffer(32768);size=W.DWORD(len(text))
  return text.value if k.QueryFullProcessImageNameW(handle,0,text,C.byref(size)) else ''
 finally:k.CloseHandle(handle)
def windows(calendar=False):
 out=[]
 @C.WINFUNCTYPE(W.BOOL,W.HWND,W.LPARAM)
 def each(h,l):
  text=C.create_unicode_buffer(600);u.GetWindowTextW(h,text,600)
  if not calendar:
   if text.value.endswith('\\_Calendar14Test\\Test.ini'):out.append(h)
  elif text.value=='StardewUI - 任务日历':
   pid=W.DWORD();u.GetWindowThreadProcessId(h,C.byref(pid))
   if process_exe(pid.value).lower()==str(exe).lower():out.append(h)
  return True
 u.EnumWindows(each,0);return out

def message(h,msg,x=0,y=0,keys=0):
 result=C.c_size_t();lp=(int(y)<<16)|(int(x)&65535)
 if not u.SendMessageTimeoutW(h,msg,keys,lp,2,2000,C.byref(result)):raise RuntimeError('Owned test window did not respond')
def capture(h,file):run('powershell.exe','-NoProfile','-File',R/'tools/capture-window.ps1','-Handle',h,'-Output',T/file)
real=((R/'data/desktop.json').read_bytes() if (R/'data/desktop.json').exists() else None)
try:
 d.bang('!RefreshApp');time.sleep(.4);d.bang('!ActivateConfig',name,'Test.ini');time.sleep(.9);d.bang('!SetWindowPosition','0','0','0%','0%',name)
 h=windows()[0];time.sleep(1.1);capture(h,'clock-alert-below.png')
 assert c.getint('Quest','Y')==c.getint('UptimeFrame','Y')+c.getint('UptimeFrame','H')
 assert c.getfloat('QuestPing','Y')>=c.getfloat('Quest','Y')+c.getfloat('Quest','H')
 assert abs((c.getfloat('QuestPing','X')+c.getfloat('QuestPing','W')/2)-(c.getfloat('Quest','X')+c.getfloat('Quest','W')/2))<.01
 (T/'data/alerts-count.txt').write_text('0');time.sleep(1.2);capture(h,'clock-no-alert.png')
 r=W.RECT();u.GetClientRect(h,C.byref(r));scale=r.right/c.getint('Rainmeter','SkinWidth')
 x=(c.getfloat('Date','X')+c.getfloat('Date','W')/2)*scale;y=(c.getfloat('Date','Y')+c.getfloat('Date','H')/2)*scale
 message(h,0x201,x,y,1);message(h,0x202,x,y)
 until=time.monotonic()+6
 while not windows(True) and time.monotonic()<until:time.sleep(.1)
 own=windows(True);assert len(own)==1,'Clicking date did not open one calendar'
 capture(own[0],'calendar-from-date-click.png')
 run(exe,'--calendar');time.sleep(.4);assert len(windows(True))==1,'Repeated calendar invocation made another window'
 message(own[0],0x10);time.sleep(.3)
 assert real==((R/'data/desktop.json').read_bytes() if (R/'data/desktop.json').exists() else None),'Live data changed; do not restore over user changes.'
 report=dict(date_click=True,singleton=True,quest_attached=True,ping_centered_below=True,live_data_unchanged=True,scale=scale)
 (T/'PASS.json').write_text(json.dumps(report,indent=2),encoding='utf-8');(R/'docs/latest-calendar14-runtime.txt').write_text(str(T),encoding='utf-8')
 print('PASS: Rainmeter date click opens one task calendar; journal tab attached and reminder below; real data unchanged.')
finally:
 for h in windows(True):message(h,0x10)
 d.bang('!DeactivateConfig',name);time.sleep(.25)
 if (target/'.test-owner').read_text()==str(T):
  (target/'Test.ini').unlink();(target/'.test-owner').unlink();target.rmdir()
print('TEST_ROOT='+str(T))
