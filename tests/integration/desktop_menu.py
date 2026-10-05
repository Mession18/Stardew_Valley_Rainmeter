"""Validate each desktop menu in its own helper process, exactly as Rainmeter launches it."""
from pathlib import Path
from datetime import datetime
import ctypes as C
from ctypes import wintypes as W
import json, shutil, subprocess, sys, time
sys.path.insert(0, str(Path(__file__).resolve().parents[2] / 'tools'))
import project as p
source = p.runtime_skin() / '@Resources' if '--installed' in sys.argv else p.BUILD / 'Resources'
T = p.ROOT / 'tests/results' / ('desktop-menu-' + datetime.now().strftime('%Y%m%d-%H%M%S'))
for name in ('Resources/Tools','Resources/Images','Resources/Fonts','data'):(T/name).mkdir(parents=True,exist_ok=True)
exe=T/'Resources/Tools/StardewUI.exe';shutil.copy2(source/'Tools/StardewUI.exe',exe)
(exe.parent/'project.txt').write_text(str(T),encoding='utf-8')
for name in ('panel','row','close','checked','unchecked'):shutil.copy2(source/f'Images/{name}.png',T/f'Resources/Images/{name}.png')
if (source/'Fonts/KNMaiyuan-Regular.ttf').exists():
    shutil.copy2(source/'Fonts/KNMaiyuan-Regular.ttf',T/'Resources/Fonts/KNMaiyuan-Regular.ttf')
u=C.windll.user32;u.SetProcessDPIAware();u.GetWindowThreadProcessId.argtypes=[W.HWND,C.POINTER(W.DWORD)];u.PostMessageW.argtypes=[W.HWND,W.UINT,W.WPARAM,W.LPARAM]
Callback=C.WINFUNCTYPE(W.BOOL,W.HWND,W.LPARAM)
def windows(pid, parent=None):
 result=[]
 @Callback
 def each(h,_):
  n=W.DWORD();u.GetWindowThreadProcessId(h,C.byref(n))
  if n.value==pid:
   title=C.create_unicode_buffer(512);u.GetWindowTextW(h,title,512);r=W.RECT();u.GetWindowRect(h,C.byref(r))
   result.append(dict(h=int(h),title=title.value,visible=bool(u.IsWindowVisible(h)),rect=[r.left,r.top,r.right,r.bottom]))
  return True
 if parent:u.EnumChildWindows(parent,each,0)
 else:u.EnumWindows(each,0)
 return result

def wait(test):
 end=time.monotonic()+6
 while time.monotonic()<end:
  value=test()
  if value:return value
  time.sleep(.05)
 raise AssertionError('Menu did not reach required state')
def popup(proc):
 if proc.poll() is not None:raise AssertionError('Menu process exited before user action: '+str(proc.returncode))
 return next((w for w in windows(proc.pid) if w['visible'] and w['rect'][2]-w['rect'][0]>=280 and w['rect'][3]-w['rect'][1]>=150),None)
def click(h):
 u.PostMessageW(h,0x201,1,(16<<16)|16);u.PostMessageW(h,0x202,0,(16<<16)|16)
results=[]
for command,label in [('--desktop-options','关闭日期格特效'),('--desktop-filter','已完成')]:
 proc=subprocess.Popen([str(exe),command],creationflags=p.NO_WINDOW)
 try:
  view=wait(lambda:popup(proc));children=windows(proc.pid,view['h']);control=next(w for w in children if w['title']==label)
  subprocess.run(['powershell.exe','-NoProfile','-File',str(p.ROOT/'tools/capture-window.ps1'),'-Handle',str(view['h']),'-Output',str(T/(command[2:]+'.png'))],check=True,timeout=10,creationflags=p.NO_WINDOW)
  click(control['h'])
  if command=='--desktop-options':
   wait(lambda:(T/'data/desktop-calendar.json').exists());proc.wait(timeout=8)
   assert proc.returncode==0 and json.loads((T/'data/desktop-calendar.json').read_text(encoding='utf-8'))['effects'] is False
  else:
   wait(lambda:(T/'data/journal-filter15.json').exists())
   assert json.loads((T/'data/journal-filter15.json').read_text(encoding='utf-8'))['completed'] is True
   assert popup(proc),'Multi-select closed after a single checkbox'
   owners=[w for w in windows(proc.pid) if w['visible'] and w['rect'][3]-w['rect'][1]<100]
   assert owners
   u.PostMessageW(owners[0]['h'],0x10,0,0);proc.wait(timeout=6);assert proc.returncode==0
  results.append({'command':command,'visible':True,'action':label,'passed':True,'exit':proc.returncode})
 finally:
  if proc.poll() is None:
   for w in windows(proc.pid):
    if w['visible']:u.PostMessageW(w['h'],0x10,0,0)
   proc.wait(timeout=6)
p.write_json(T/'PASS.json',{'passed':True,'helper_sha256':p.sha(exe),'menus':results,'real_data_touched':False})
(p.ROOT/'docs/latest-desktop-menu-tests.txt').write_text(str(T),encoding='utf-8')
print('PASS: real helper menu processes, visible controls, effect toggle, persistent multi-select and normal exit. '+str(T),flush=True)
