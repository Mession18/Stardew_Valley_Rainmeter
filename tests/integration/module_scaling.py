"""Actual Rainmeter module scaling and native input on isolated owned skins only."""
from pathlib import Path
from datetime import datetime
import ctypes as C
from ctypes import wintypes as W
import json,shutil,subprocess,sys,time
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/'tools'))
import project as p
resources=p.runtime_skin()/'@Resources' if '--installed' in sys.argv else p.BUILD/'Resources'
T=p.ROOT/'tests/results'/('module-scaling-'+datetime.now().strftime('%Y%m%d-%H%M%S'));skin=p.runtime_skin()
for name in ['Resources/Tools','Resources/Images','Resources/Fonts','data','docs']:(T/name).mkdir(parents=True,exist_ok=True)
exe=T/'Resources/Tools/StardewUI.exe';shutil.copy2(resources/'Tools/StardewUI.exe',exe);(exe.parent/'project.txt').write_text(str(T),encoding='utf-8')
for name in ['panel','row','close','checked','unchecked']:shutil.copy2(resources/f'Images/{name}.png',T/f'Resources/Images/{name}.png')
font=resources/'Fonts/KNMaiyuan-Regular.ttf'
if font.exists():shutil.copy2(font,T/'Resources/Fonts/KNMaiyuan-Regular.ttf')
shutil.copytree(resources/'IconLibrary',T/'Resources/IconLibrary')
file=T/'fixture.txt';file.write_text('Not launched during this test.')
slots=[None]*12;slots[0]={'path':str(file),'name':'test','entryId':'fixture','customIcon':'stardew:weapon-65'}
(T/'data/desktop.json').write_text(json.dumps({'version':6,'slots':slots,'extraSlots':[None]*24,'hotbarPage':0,'tasks':[],'series':[],'pomodoro':{'completedSinceLongRest':0}}),encoding='utf-8')
def run(*args):return subprocess.run([str(a) for a in args],check=True,timeout=25,creationflags=p.NO_WINDOW)
run(exe,'--module-init');run(exe,'--sync');run(exe,'--desktop-init')
projectInc=T/'Project.inc';projectInc.write_text('[Variables]\nDataPath='+str(T/'data')+'\\\nProjectRoot='+str(T)+'\\\nClockPixel=4\n',encoding='utf-16')
names={m:'_Scale101'+m for m in p.MODULES};targets=[]
for module,name in names.items():
 target=skin/name
 if target.exists():raise RuntimeError('Previous owned test skin remains; refusing to overwrite.')
 target.mkdir();targets.append(target);(target/'.test-owner').write_text(str(T),encoding='utf-8')
 ini=p.read_ini(p.SOURCE/module/(module+'.ini'));ini.remove_option('Rainmeter','OnRefreshAction')
 for key in list(ini['Variables']):
  if key.lower().startswith('@include'):
   if 'Project.inc' in ini['Variables'][key]:ini['Variables'][key]=str(projectInc)
   elif 'ModuleDefaults.inc' in ini['Variables'][key]:ini['Variables'][key]=str(p.SOURCE/'@Resources/ModuleDefaults.inc')
 ini['Variables']['WidgetHelper']=str(exe)
 for section in ini.sections():
  for key,value in list(ini[section].items()):
   if key.startswith('ContextAction') or key.endswith('Action'):ini[section][key]=value.replace('#@#Tools\\StardewUI.exe',str(exe))
   if key=='ScriptFile':ini[section][key]=str(p.SOURCE/'@Resources'/Path(value.replace('#@#','').replace('\\','/')))
 if module=='Hotbar':
  ini['FileDrop']['Helper']=str(exe);ini['FileDrop']['Inbox']=str(T/'data/inbox');ini['FileDrop']['State']=str(T/'data/slots.tsv')
 with (target/'Test.ini').open('w',encoding='utf-16') as f:ini.write(f,space_around_delimiters=False)
(T/'desktop-panel-test-map.json').write_text(json.dumps({m:str(skin/name/'Test.ini') for m,name in names.items()}),encoding='utf-8')
u=C.windll.user32;u.SetProcessDPIAware()
u.SendMessageTimeoutW.argtypes=[W.HWND,W.UINT,W.WPARAM,W.LPARAM,W.UINT,W.UINT,C.POINTER(C.c_size_t)];u.SendMessageTimeoutW.restype=W.LPARAM
u.GetWindowRect.argtypes=[W.HWND,C.POINTER(W.RECT)];u.GetClientRect.argtypes=[W.HWND,C.POINTER(W.RECT)];u.ClientToScreen.argtypes=[W.HWND,C.POINTER(W.POINT)]
CALLBACK=C.WINFUNCTYPE(W.BOOL,W.HWND,W.LPARAM)
def windows():
 result={}
 @CALLBACK
 def collect(h,_):
  title=C.create_unicode_buffer(1024);u.GetWindowTextW(h,title,len(title))
  for m,name in names.items():
   if title.value.endswith('\\'+name+'\\Test.ini'):result[m]=h
  return True
 u.EnumWindows(collect,0);return result
def size(h):
 r=W.RECT();u.GetClientRect(h,C.byref(r));return (r.right,r.bottom)
def rect(h):
 r=W.RECT();u.GetWindowRect(h,C.byref(r));return (r.left,r.top,r.right,r.bottom)
def message(h,code,x=0,y=0,keys=0):
 out=C.c_size_t();lp=((round(y)&65535)<<16)|(round(x)&65535)
 if not u.SendMessageTimeoutW(h,code,keys,lp,2,3000,C.byref(out)):raise RuntimeError('Fixture input timeout')
def wait(check,label):
 end=time.monotonic()+8
 while time.monotonic()<end:
  if check():return
  time.sleep(.1)
 raise AssertionError(label)
def state():
 for _ in range(30):
  try:return json.loads((T/'data/desktop.json').read_text(encoding='utf-8-sig'))
  except PermissionError:time.sleep(.03)
 raise RuntimeError('Test state locked')
def capture(module,file):run('powershell.exe','-NoProfile','-File',p.ROOT/'tools/capture-window.ps1','-Handle',windows()[module],'-Output',T/file)
live=((p.ROOT/'data/desktop.json').read_bytes() if (p.ROOT/'data/desktop.json').exists() else None);checks=[]
try:
 p.bang('!RefreshApp');time.sleep(.4)
 for m,name in names.items():p.bang('!ActivateConfig','StardewUI\\'+name,'Test.ini')
 wait(lambda:len(windows())==5,'all module test windows exist')
 for n,m in enumerate(names):p.bang('!SetWindowPosition',str(20+n*40),str(20+n*40),'0%','0%','StardewUI\\'+names[m])
 time.sleep(.8);base={m:size(h) for m,h in windows().items()}
 p.write_json(T/'dimensions.json',base)
 print('BASE_DIMENSIONS='+json.dumps(base),flush=True)
 dpi=base['Clock'][0]/288
 assert abs(base['Calendar'][0]-760*.35*1.5*dpi)<=2 and abs(base['Calendar'][1]-620*.35*1.5*dpi)<=2,'calendar default not 150 percent'
 assert base['Agenda'][0]==base['Clock'][0],'default agenda must match clock width'
 run(exe,'--module-movement-defaults');time.sleep(.4)
 cfg=p.read_ini(p.SETTINGS)
 assert all(cfg.getint('StardewUI\\'+names[m],'Draggable')==1 for m in names),'new module defaults not movable'
 p.bang('!Draggable','0','StardewUI\\'+names['Clock'])
 for m in names:
  default=1.5 if m=='Calendar' else 1
  for factor in [.75,1,1.5,2]:
   run(exe,'--module-scale',m,str(factor));wait(lambda:abs(size(windows()[m])[0]-base[m][0]*factor/default)<=2,'scale width '+m+str(factor))
   actual=size(windows()[m]);assert abs(actual[1]-base[m][1]*factor/default)<=2,(m,factor,actual,base[m])
   checks.append({'module':m,'scale':factor,'size':actual})
  run(exe,'--module-scale',m,str(default))
 # Later setup calls must never undo a user lock.
 run(exe,'--module-movement-defaults');time.sleep(.5)
 assert p.read_ini(p.SETTINGS).getint('StardewUI\\'+names['Clock'],'Draggable')==0,'user lock overwritten'
 capture('Calendar','calendar-default150.png');capture('Clock','clock-default100.png')
 # Actual native file-slot dragging at 200%: no source program is opened.
 run(exe,'--module-scale','Hotbar','2');time.sleep(.5);h=windows()['Hotbar'];scale=size(h)[0]/600
 message(h,0x201,36*scale,60*scale,1);message(h,0x200,84*scale,60*scale,1);time.sleep(.3)
 capture('Hotbar','hotbar-drag-highlight200.png')
 message(h,0x202,84*scale,60*scale);wait(lambda:state()['slots'][0] is None and state()['slots'][1] is not None,'scaled native slot swap')
 pt=W.POINT(round(100*scale),round(60*scale));u.ClientToScreen(h,C.byref(pt));message(h,0x20A,pt.x,pt.y,(-120&65535)<<16)
 wait(lambda:state()['hotbarPage']==1,'scaled hover wheel switch')
 assert live==((p.ROOT/'data/desktop.json').read_bytes() if (p.ROOT/'data/desktop.json').exists() else None),'live task data changed'
 result={'passed':True,'helper_sha256':p.sha(exe),'checks':checks,'calendar_default150':True,'default_movable':True,'rainmeter_lock_preserved':True,'hotbar_native_drag200':True,'hotbar_wheel200':True,'real_data_unchanged':True,'dpi':dpi}
 p.write_json(T/'PASS.json',result);(p.ROOT/'docs/latest-module-scaling-runtime.txt').write_text(str(T),encoding='utf-8')
 print('PASS: five real Rainmeter modules scale proportionally, default movement/user locks, calendar 150%, native hotbar input at 200%.',flush=True)
finally:
 for name in names.values():p.bang('!DeactivateConfig','StardewUI\\'+name)
 time.sleep(.3)
 for target in targets:
  if (target/'.test-owner').read_text(encoding='utf-8')==str(T):
   (target/'Test.ini').unlink();(target/'.test-owner').unlink();target.rmdir()
print('TEST_ROOT='+str(T),flush=True)
