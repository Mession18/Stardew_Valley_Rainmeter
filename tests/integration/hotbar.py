"""Actual Rainmeter rendering/native row drag with an isolated project, not live entries."""
from pathlib import Path
from datetime import datetime
import json,shutil,subprocess,time,ctypes as C,configparser,hashlib
from ctypes import wintypes as W
import sys
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"tools"))
import project as d
R=d.ROOT;skin=Path(json.loads(d.STATE.read_text(encoding='utf-8'))['skin_path']);T=R/'tests/results'/('hotbar12-runtime-'+datetime.now().strftime('%Y%m%d-%H%M%S'))
for name in ('data','Tools','Images','Fonts'):(T/name).mkdir(parents=True,exist_ok=True)
exe=T/'Tools/StardewUI.exe';shutil.copy2(skin/'@Resources/Tools/StardewUI.exe',exe);(T/'Tools/project.txt').write_text(str(T),encoding='utf-8')
shutil.copytree(skin/'@Resources/IconLibrary',T/'IconLibrary')
for name in ('panel','row','close'):shutil.copy2(skin/'@Resources/Images'/(name+'.png'),T/'Images'/(name+'.png'))
if (skin/'@Resources/Fonts/KNMaiyuan-Regular.ttf').exists():
    shutil.copy2(skin/'@Resources/Fonts/KNMaiyuan-Regular.ttf',T/'Fonts/KNMaiyuan-Regular.ttf')
slots=[None]*12;extra=[None]*24
for n,index in enumerate((0,12,24)):
 file=T/('fixture-'+str(n)+'.txt');file.write_text('never executed',encoding='utf-8')
 entry=dict(path=str(file),name='隔离测试入口 '+str(n+1),entryId='fixture-'+str(n),customIcon='stardew:object-'+str((72,74,254)[n]))
 if index<12:slots[index]=entry
 else:extra[index-12]=entry
(T/'data/desktop.json').write_text(json.dumps(dict(version=5,slots=slots,extraSlots=extra,hotbarPage=0,tasks=[],pomodoro={'completedSinceLongRest':0}),ensure_ascii=False),encoding='utf-8')
def run(*args):return subprocess.run([str(x) for x in args],check=True,timeout=15,creationflags=subprocess.CREATE_NO_WINDOW)
run(exe,'--sync')
name='StardewUI\\_Hotbar12Test';target=skin/'_Hotbar12Test'
if target.exists():raise RuntimeError('Old test skin exists; refusing to replace it.')
target.mkdir();(target/'.test-owner').write_text(str(T))
c=configparser.ConfigParser(interpolation=None);c.optionxform=str;c.read(skin/'Hotbar/Hotbar.ini',encoding='utf-16')
c.set('Variables','@IncludeScaleDefaults',str(d.SOURCE/'@Resources/ModuleDefaults.inc'));c.remove_option('Variables','@IncludeScale');c.set('Variables','ModuleScale','1');c.set('Variables','DataPath',str(T/'data')+'\\');c.set('FileDrop','Helper',str(exe));c.set('FileDrop','Inbox',str(T/'data/inbox'));c.set('FileDrop','State',str(T/'data/slots.tsv'))
for sec in c.sections():
 for key in list(c[sec]):
  if key.endswith('Action'):c.set(sec,key,c.get(sec,key).replace('#@#Tools\\StardewUI.exe',str(exe)))
with (target/'Test.ini').open('w',encoding='utf-16') as f:c.write(f,space_around_delimiters=False)
u=C.windll.user32;u.SetProcessDPIAware();u.SendMessageTimeoutW.argtypes=[W.HWND,W.UINT,W.WPARAM,W.LPARAM,W.UINT,W.UINT,C.POINTER(C.c_size_t)];u.SendMessageTimeoutW.restype=W.LPARAM

def handles():
 out=[]
 @C.WINFUNCTYPE(W.BOOL,W.HWND,W.LPARAM)
 def enum(h,l):
  title=C.create_unicode_buffer(600);u.GetWindowTextW(h,title,600)
  if title.value.endswith('\\_Hotbar12Test\\Test.ini'):out.append(h)
  return True
 u.EnumWindows(enum,0);return out

def read():
 for i in range(20):
  try:return json.loads((T/'data/desktop.json').read_text(encoding='utf-8-sig'))
  except PermissionError:time.sleep(.03)
 raise RuntimeError('Test state remained locked')
def capture(h,name):run('powershell.exe','-NoProfile','-File',R/'tools/capture-window.ps1','-Handle',h,'-Output',T/name)
def message(h,code,x,y,keys=0):
 result=C.c_size_t();lp=(int(y)<<16)|(int(x)&65535)
 if not u.SendMessageTimeoutW(h,code,keys,lp,2,2000,C.byref(result)):raise RuntimeError('Test window failed to process mouse message')
real_before=((R/'data/desktop.json').read_bytes() if (R/'data/desktop.json').exists() else None)
try:
 d.bang('!RefreshApp');time.sleep(.5);d.bang('!ActivateConfig',name,'Test.ini');time.sleep(.8);d.bang('!SetWindowPosition','0','0','0%','0%',name)
 h=handles()[0]
 for page in range(3):
  run(exe,'--hotbar-page',str(page));time.sleep(.4);d.bang('!UpdateMeasure','HotbarScript',name);time.sleep(.2);capture(h,'row-'+str(page+1)+'.png')
  assert read()['hotbarPage']==page
 # Real native input goes to row 2. Only fixture files are referenced; no click/launch.
 run(exe,'--hotbar-page','1');time.sleep(.4)
 rect=W.RECT();u.GetClientRect(h,C.byref(rect));scale=rect.right/600.0
 x1=36*scale;x2=84*scale;y=60*scale
 message(h,0x201,x1,y,1);message(h,0x200,x2,y,1);message(h,0x202,x2,y)
 end=time.monotonic()+5
 while time.monotonic()<end:
  v=read()
  if v['extraSlots'][0] is None and v['extraSlots'][1] is not None:break
  time.sleep(.1)
 assert v['extraSlots'][0] is None and v['extraSlots'][1]['entryId']=='fixture-1'
 assert v['slots'][0]['entryId']=='fixture-0' and v['extraSlots'][12]['entryId']=='fixture-2'
 assert v['extraSlots'][1]['customIcon']=='stardew:object-74'
 capture(h,'row2-after-drag.png')
 # Check the actual page tab click invokes the isolated helper.
 message(h,0x201,368*scale,14*scale,1);message(h,0x202,368*scale,14*scale)
 end=time.monotonic()+4
 while read()['hotbarPage']!=2 and time.monotonic()<end:time.sleep(.1)
 assert read()['hotbarPage']==2,'Row tab click did not change page'
 # Deliver wheel messages to the real, isolated Rainmeter skin. No global mouse/keys.
 def wheel(delta,x=100,y=60):
  pt=W.POINT(round(x*scale),round(y*scale));u.ClientToScreen(h,C.byref(pt))
  result=C.c_size_t();wp=(delta&65535)<<16;lp=((pt.y&65535)<<16)|(pt.x&65535)
  if not u.SendMessageTimeoutW(h,0x20A,wp,lp,2,2000,C.byref(result)):raise RuntimeError('wheel message timeout')
 def wait_page(page):
  end=time.monotonic()+4
  while time.monotonic()<end:
   if read()['hotbarPage']==page:return
   time.sleep(.08)
  raise AssertionError('Wheel did not reach row '+str(page+1))
 wheel(-120);wait_page(0)
 wheel(120);wait_page(2)
 wheel(-120,-10,60);time.sleep(.25);assert read()['hotbarPage']==2
 # Holding the third-row item must not change rows or accidentally open its file.
 message(h,0x201,36*scale,60*scale,1);wheel(-120);time.sleep(.3);assert read()['hotbarPage']==2
 message(h,0x200,-8*scale,60*scale,1);message(h,0x202,-8*scale,60*scale)
 assert read()['extraSlots'][12]['entryId']=='fixture-2'
 time.sleep(.4);capture(h,'wheel-third-row.png')
 assert real_before==((R/'data/desktop.json').read_bytes() if (R/'data/desktop.json').exists() else None),'Live data changed during test; do not restore over it.'
 report={'actual_rainmeter_rows':3,'native_hover_wheel':'passed','wheel_wraparound':'passed','wheel_drag_guard':'passed','outside_hover_ignored':'passed','native_drag_on_row2':'passed','page3_button':'passed','user_data_unchanged':True,'scale':scale}
 (T/'PASS.json').write_text(json.dumps(report,indent=2),encoding='utf-8');(R/'docs/latest-hotbar12-runtime.txt').write_text(str(T),encoding='utf-8')
 print('PASS: Rainmeter hover wheel, wrapping, outside/drag guards, page tabs and native icon drag; original data untouched.')
finally:
 d.bang('!DeactivateConfig',name);time.sleep(.3)
 if (target/'.test-owner').read_text()==str(T):
  (target/'Test.ini').unlink();(target/'.test-owner').unlink();target.rmdir()
print('TEST_ROOT='+str(T))
