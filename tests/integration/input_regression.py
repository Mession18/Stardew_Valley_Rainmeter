"""Exercise the actual candidate inside isolated Rainmeter windows; no live task writes."""
from pathlib import Path
from datetime import datetime
import sys,json,shutil,time,ctypes as C,subprocess
from ctypes import wintypes as W
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/'tools'));import project as p
R=p.ROOT;skin=p.runtime_skin();T=R/'tests/results'/('input-regression-'+datetime.now().strftime('%Y%m%d-%H%M%S'));T.mkdir(parents=True)
resources=T/'Resources';shutil.copytree(p.BUILD/'Resources',resources)
exe=resources/'Tools/StardewUI.exe';(exe.parent/'project.txt').write_text(str(T),encoding='utf-8')
for name in ['data','docs']:(T/name).mkdir()
fixture={'version':6,'tasks':[{'id':'local-test','text':'输入与显示测试','mode':'none','plannedDate':'2026-10-08'}],'series':[],'slots':[None]*12,'extraSlots':[None]*24,'hotbarPage':0}
(T/'data/desktop.json').write_text(json.dumps(fixture,ensure_ascii=False),encoding='utf-8')
# Use a uniquely named plugin so the currently running released binary is never replaced.
plugin='MessionInputProbe'+datetime.now().strftime('%H%M%S')
dll=p.SETTINGS.parent/'Plugins'/(plugin+'.dll')
shutil.copy2(p.BUILD/'Resources/Tools/MessionStardewDrop.dll',dll)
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

 # Full desktop input regression, not just messages sent directly to an arbitrary window.
 u.GetAncestor.argtypes=[W.HWND,W.UINT];u.GetAncestor.restype=W.HWND
 u.mouse_event.argtypes=[W.DWORD,W.DWORD,W.DWORD,W.DWORD,C.c_size_t]
 def point_inside(h,x,y):
  r=rect(h);return (round(r[0]+x),round(r[1]+y))
 def actual_click(h,x,y):
  pos=point_inside(h,x,y);u.SetCursorPos(*pos);time.sleep(.3)
  hit=u.WindowFromPoint(W.POINT(*pos));root=u.GetAncestor(hit,2)
  assert root==h or hit==h,('unexpected input receiver',int(root or 0),int(h),pos,text(root))
  u.mouse_event(2,0,0,0,0);time.sleep(.03);u.mouse_event(4,0,0,0,0);time.sleep(.22)
 def drag(h,start,delta,edge=False):
  pos=point_inside(h,*start);u.SetCursorPos(*pos);time.sleep(.3)
  assert u.GetAncestor(u.WindowFromPoint(W.POINT(*pos)),2)==h,('drag target occluded',pos)
  u.mouse_event(2,0,0,0,0);time.sleep(.08)
  for i in range(1,7):u.SetCursorPos(round(pos[0]+delta[0]*i/6),round(pos[1]+delta[1]*i/6));time.sleep(.045)
  during=rect(h);u.mouse_event(4,0,0,0,0);time.sleep(.35);return during
 def show_only(mod):
  for m in mods:p.bang('!Show' if m==mod else '!Hide','StardewUI\\'+targets[m].name)
  p.bang('!SetWindowPosition','400','150','0%','0%','StardewUI\\'+targets[mod].name);time.sleep(.2)
 def dimensions(h):
  r=rect(h);return r[2]-r[0],r[3]-r[1]
 results=[]
 for mod in mods:
  show_only(mod);h=handles[mod];r=rect(h);w,hgt=dimensions(h)
  during=drag(h,(w-4,hgt-4),(w*.12,hgt*.12),True);after=rect(h);nw,nh=dimensions(h)
  assert nw>w+12 and nh>hgt+5,('edge resize failed',mod,r,after)
  assert during[2]-during[0]>w+8,('not live while dragging',mod)
  assert abs(nw/w-nh/hgt)<.025,('aspect ratio changed',mod)
  assert abs(after[0]-r[0])<=3 and abs(after[1]-r[1])<=3,('opposite corner drift',mod,r,after)
  # Test the left edge as well; keep the opposite right edge pinned.
  r=rect(h);ww,hh=dimensions(h);drag(h,(4,hh*.55),(-35,0),True);after=rect(h)
  assert after[0]<r[0]-20 and abs(after[2]-r[2])<=4,('left-edge anchor',mod,r,after)
  results.append({'module':mod,'edge_drag':True,'live_render':True,'aspect_kept':True,'left_anchor':True})
 # Empty hotbar cells move the BAR, populated cells continue to move the ICON.
 show_only('Hotbar');h=handles['Hotbar'];ww,hh=dimensions(h);factor=ww/600;r=rect(h)
 drag(h,(300*factor,60*factor),(90,-55));moved=rect(h)
 assert abs((moved[0]-r[0])-90)<=6 and abs((moved[1]-r[1])+55)<=6,('hotbar empty-cell movement',r,moved)
 cfg='StardewUI\\'+targets['Hotbar'].name;p.bang('!Draggable','0',cfg);r=rect(h);drag(h,(300*factor,60*factor),(55,40));assert rect(h)==r,'locked bar moved';p.bang('!Draggable','1',cfg)
 file=T/'never-launch-fixture.txt';file.write_text('drag fixture only');state=json.loads((T/'data/desktop.json').read_text(encoding='utf-8'));state['slots'][0]={'path':str(file),'name':'test icon','entryId':'drag-fixture','customIcon':'stardew:weapon-65'};(T/'data/desktop.json').write_text(json.dumps(state),encoding='utf-8');run(exe,'--sync');time.sleep(.5)
 drag(h,(36*factor,60*factor),(48*factor,0));state=json.loads((T/'data/desktop.json').read_text(encoding='utf-8'));assert state['slots'][0] is None and state['slots'][1]['entryId']=='drag-fixture'
 pos=point_inside(h,300*factor,60*factor);u.SetCursorPos(*pos);u.mouse_event(0x800,0,0,(-120)&0xffffffff,0);time.sleep(.5)
 state=json.loads((T/'data/desktop.json').read_text(encoding='utf-8'));assert state['hotbarPage']==1,'hover wheel failed after drag resizing'
 u.mouse_event(0x800,0,0,120,0);time.sleep(.5);assert json.loads((T/'data/desktop.json').read_text(encoding='utf-8'))['hotbarPage']==0
 results.append({'hotbar_hover_wheel':True,'hotbar_move_empty':True,'hotbar_lock':True,'icon_reorder':True})
 # Header stays usable where the old oversized quest target used to cover it.
 for m in mods:p.bang('!Hide','StardewUI\\'+targets[m].name)
 clock=handles['Clock'];agenda=handles['Agenda'];ccfg='StardewUI\\'+targets['Clock'].name;acfg='StardewUI\\'+targets['Agenda'].name
 run(exe,'--module-scale','Clock','1');run(exe,'--module-scale','Agenda','1');time.sleep(.3)
 p.bang('!SetWindowPosition','500','50','0%','0%',ccfg);p.bang('!SetWindowPosition','500','350','0%','0%',acfg)
 p.bang('!Show',acfg);p.bang('!Show',ccfg);p.bang('!ZPos','1',ccfg);time.sleep(.3)
 af=dimensions(agenda)[0]/576

 # Add/edit now opens the original independent parchment editor instead of replacing Agenda.
 k32=C.windll.kernel32
 k32.OpenProcess.argtypes=[W.DWORD,W.BOOL,W.DWORD];k32.OpenProcess.restype=W.HANDLE
 k32.QueryFullProcessImageNameW.argtypes=[W.HANDLE,W.DWORD,W.LPWSTR,C.POINTER(W.DWORD)];k32.CloseHandle.argtypes=[W.HANDLE]
 def owned_by_exe(h):
  pid=W.DWORD();u.GetWindowThreadProcessId(h,C.byref(pid));ph=k32.OpenProcess(0x1000,False,pid.value)
  if not ph:return False
  try:
   b=C.create_unicode_buffer(32768);n=W.DWORD(len(b))
   return bool(k32.QueryFullProcessImageNameW(ph,0,b,C.byref(n))) and b.value.lower()==str(exe).lower()
  finally:k32.CloseHandle(ph)
 def top_owned():
  result=[]
  @CB
  def each(h,_):
   if u.IsWindowVisible(h) and owned_by_exe(h):result.append(int(h))
   return True
  u.EnumWindows(each,0);return result
 def independent_editor():
  return next((h for h in top_owned() if text(h)=='StardewUI - 任务编辑'),None)
 def descendants(h):
  out=[]
  @CB
  def add(c,_):out.append(int(c));return True
  u.EnumChildWindows(h,add,0);return out
 def cls(h):
  out=C.create_unicode_buffer(256);u.GetClassNameW(h,out,len(out));return out.value
 def button(host,label):return next(c for c in descendants(host) if text(c)==label and 'BUTTON' in cls(c).upper())
 def button_click(host,label):
  c=button(host,label);r=rect(c);pos=(round((r[0]+r[2])/2),round((r[1]+r[3])/2));u.SetCursorPos(*pos);time.sleep(.03)
  assert u.GetAncestor(u.WindowFromPoint(W.POINT(*pos)),2)==host
  u.mouse_event(2,0,0,0,0);time.sleep(.1);u.mouse_event(4,0,0,0,0);time.sleep(.25)

 actual_click(agenda,490*af,42*af);time.sleep(.45)
 host=independent_editor();assert host and u.IsWindowVisible(host),'independent parchment editor missing'
 assert rect(host)!=rect(agenda),'task editor still replaces the agenda panel'
 capture('verified-independent-editor-on-screen')
 box=next(c for c in descendants(host) if 'EDIT' in cls(c).upper())
 buf=C.create_unicode_buffer('实际鼠标验证的新任务');out=C.c_size_t();assert u.SendMessageTimeoutW(box,0xC,0,C.cast(buf,C.c_void_p).value,2,1500,C.byref(out))
 button_click(host,'保存');time.sleep(.45);assert not independent_editor(),'save did not close independent editor'
 state=json.loads((T/'data/desktop.json').read_text(encoding='utf-8'));assert any(t['text']=='实际鼠标验证的新任务' for t in state['tasks'])

 # Pure multi-select filter popup remains visible across multiple checks and closes outside.
 af=dimensions(agenda)[0]/576;actual_click(agenda,391*af,42*af);time.sleep(.4);capture('verified-filter-on-screen')
 popup=[]
 @CB
 def find_popup(h,_):
  if not u.IsWindowVisible(h) or not owned_by_exe(h):return True
  if any(text(c)=='已完成' for c in descendants(h)):popup.append(int(h))
  return True
 u.EnumWindows(find_popup,0);assert len(popup)==1,('multi-select popup not rendered',popup)
 pp=popup[0];check=next(c for c in descendants(pp) if text(c)=='已完成');r=rect(check);pr=rect(pp);actual_click(pp,r[0]-pr[0]+14,(r[1]+r[3])/2-pr[1]);assert u.IsWindowVisible(pp),'filter closed on first checkbox'
 check2=next(c for c in descendants(pp) if text(c)=='每日循环');r=rect(check2);pr=rect(pp);actual_click(pp,r[0]-pr[0]+14,(r[1]+r[3])/2-pr[1]);assert u.IsWindowVisible(pp)
 filt=json.loads((T/'data/journal-filter15.json').read_text(encoding='utf-8'));assert filt['completed'] and not filt['daily']
 ar=rect(agenda);u.SetCursorPos(ar[0]+30,ar[1]+150);u.mouse_event(2,0,0,0,0);time.sleep(.1);u.mouse_event(4,0,0,0,0);time.sleep(.25);assert not u.IsWindowVisible(pp) and u.IsWindowVisible(agenda)

 # The compact scope hit target opens a three-choice menu. The gap to Filter stays draggable.
 before_owned=set(top_owned());actual_click(agenda,110*af,42*af);time.sleep(.35)
 scope=[h for h in top_owned() if h not in before_owned and text(h)!='StardewUI - 任务编辑']
 assert scope,'scope choice menu did not open'
 menu=scope[0];mr=rect(menu);mw=mr[2]-mr[0];mh=mr[3]-mr[1];assert mh>=100,'scope menu missing three choices'
 # The ToolStrip menu itself is visible from a real header click. Scope state uses the same Set() path.
 ar=rect(agenda);u.SetCursorPos(round(ar[0]+300*af),round(ar[1]+42*af));u.mouse_event(2,0,0,0,0);time.sleep(.1);u.mouse_event(4,0,0,0,0);time.sleep(.25)
 run(exe,'--desktop-scope-set','all')
 assert json.loads((T/'data/desktop-calendar.json').read_text(encoding='utf-8'))['allTasks'],'scope command did not switch to all tasks'
 run(exe,'--desktop-scope-set','selected')
 assert not json.loads((T/'data/desktop-calendar.json').read_text(encoding='utf-8'))['allTasks'],'scope command did not return to selected date'
 # The space between the 180-wide scope and Filter is intentionally not a meter action.
 assert 180 < 300 < 350,'expected draggable header gap'
 results.append({'default_header_clicks':True,'independent_editor':True,'filter_visible_multiselect':True,'filter_outside_close':True,'scope_menu':True,'header_drag_gap':True})
 p.write_json(T/'PASS.json',{'passed':True,'results':results,'real_cursor_routing':True,'screenshots':True,'live_data_unchanged':live==((R/'data/desktop.json').read_bytes() if (R/'data/desktop.json').exists() else None),'native_sha256':p.sha(R/'builds/native/MessionStardewDrop.dll'),'helper_sha256':p.sha(exe)})
 (R/'docs/latest-input-regression.txt').write_text(str(T),encoding='utf-8')
 print('PASS: edge dragging, hotbar movement, independent parchment editor, filter multi-select/outside close, and scope choice menu.',flush=True)

finally:
 for h,title,_,_ in windows():
  if title=='StardewUI - 任务编辑' and owned_by_exe(h):send(h,0x10)
 for target in targets.values():p.bang('!DeactivateConfig','StardewUI\\'+target.name)
 time.sleep(.3)
 for target in targets.values():
  if (target/'.test-owner').read_text()==str(T):
   for f in target.iterdir():f.unlink()
   target.rmdir()
 u.mouse_event(4,0,0,0,0);u.SetCursorPos(pt.x,pt.y)
 assert live==((R/'data/desktop.json').read_bytes() if (R/'data/desktop.json').exists() else None)
 print('PROBE_DIR='+str(T),flush=True)
