"""Promote the successful screen probe to retained real-pointer regression tests."""
from pathlib import Path
R=Path(__file__).resolve().parents[2]
s=(R/'tests/integration/input_local_probe.py').read_text(encoding='utf-8')
s=s.replace("fixture={'version':6", "fixture={'version':6")
a=s.index(" print('BEFORE='");b=s.index('\nfinally:',a)
body=r'''
 # Full desktop input regression, not just messages sent directly to an arbitrary window.
 u.GetAncestor.argtypes=[W.HWND,W.UINT];u.GetAncestor.restype=W.HWND
 u.mouse_event.argtypes=[W.DWORD,W.DWORD,W.DWORD,W.DWORD,C.c_size_t]
 def point_inside(h,x,y):
  r=rect(h);return (round(r[0]+x),round(r[1]+y))
 def actual_click(h,x,y):
  pos=point_inside(h,x,y);u.SetCursorPos(*pos);time.sleep(.04)
  hit=u.WindowFromPoint(W.POINT(*pos));root=u.GetAncestor(hit,2)
  assert root==h or hit==h,('unexpected input receiver',int(root or 0),int(h),pos,text(root))
  u.mouse_event(2,0,0,0,0);time.sleep(.03);u.mouse_event(4,0,0,0,0);time.sleep(.22)
 def drag(h,start,delta,edge=False):
  pos=point_inside(h,*start);u.SetCursorPos(*pos);time.sleep(.06)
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
  r=rect(h);ww,hh=dimensions(h);drag(h,(3,hh*.55),(-35,0),True);after=rect(h)
  assert after[0]<r[0]-20 and abs(after[2]-r[2])<=4,('left-edge anchor',mod,r,after)
  results.append({'module':mod,'edge_drag':True,'live_render':True,'aspect_kept':True,'left_anchor':True})
 # Empty hotbar cells move the BAR, populated cells continue to move the ICON.
 show_only('Hotbar');h=handles['Hotbar'];ww,hh=dimensions(h);factor=ww/600;r=rect(h)
 drag(h,(300*factor,60*factor),(90,-55));moved=rect(h)
 assert abs((moved[0]-r[0])-90)<=6 and abs((moved[1]-r[1])+55)<=6,('hotbar empty-cell movement',r,moved)
 cfg='StardewUI\\'+targets['Hotbar'].name;p.bang('!Draggable','0',cfg);r=rect(h);drag(h,(300*factor,60*factor),(55,40));assert rect(h)==r,'locked bar moved';p.bang('!Draggable','1',cfg)
 file=T/'never-launch-fixture.txt';file.write_text('drag fixture only');state=json.loads((T/'data/desktop.json').read_text(encoding='utf-8'));state['slots'][0]={'path':str(file),'name':'test icon','entryId':'drag-fixture','customIcon':'stardew:weapon-65'};(T/'data/desktop.json').write_text(json.dumps(state),encoding='utf-8');run(exe,'--sync');time.sleep(.5)
 drag(h,(36*factor,60*factor),(48*factor,0));state=json.loads((T/'data/desktop.json').read_text(encoding='utf-8'));assert state['slots'][0] is None and state['slots'][1]['entryId']=='drag-fixture'
 results.append({'hotbar_move_empty':True,'hotbar_lock':True,'icon_reorder':True})
 # Header stays usable where the old oversized quest target used to cover it.
 for m in mods:p.bang('!Hide','StardewUI\\'+targets[m].name)
 clock=handles['Clock'];agenda=handles['Agenda'];ccfg='StardewUI\\'+targets['Clock'].name;acfg='StardewUI\\'+targets['Agenda'].name
 run(exe,'--module-scale','Clock','1');run(exe,'--module-scale','Agenda','1');time.sleep(.3)
 p.bang('!SetWindowPosition','500','50','0%','0%',ccfg);p.bang('!SetWindowPosition','500','350','0%','0%',acfg)
 p.bang('!Show',acfg);p.bang('!Show',ccfg);p.bang('!ZPos','1',ccfg);time.sleep(.3)
 af=dimensions(agenda)[0]/576
 actual_click(agenda,490*af,42*af);time.sleep(.4)
 def owned_editor():return next((h for h,title,_,visible in windows() if title=='StardewUI - 面板内任务编辑' and u.GetWindow(h,4)==agenda),None)
 host=owned_editor();assert host and u.IsWindowVisible(host),'editor missing at real default-position click'
 assert rect(host)==rect(agenda),'editor is not aligned with agenda'
 capture('verified-editor-on-screen')
 def descendants(h):
  out=[]
  @CB
  def add(c,_):out.append(int(c));return True
  u.EnumChildWindows(h,add,0);return out
 def cls(h):
  out=C.create_unicode_buffer(256);u.GetClassNameW(h,out,len(out));return out.value
 def button(label):return next(c for c in descendants(host) if text(c)==label and 'BUTTON' in cls(c).upper())
 def button_click(label):
  c=button(label);r=rect(c);pos=(round((r[0]+r[2])/2),round((r[1]+r[3])/2));u.SetCursorPos(*pos);time.sleep(.03);assert u.GetAncestor(u.WindowFromPoint(W.POINT(*pos)),2)==host;u.mouse_event(2,0,0,0,0);u.mouse_event(4,0,0,0,0);time.sleep(.25)
 box=next(c for c in descendants(host) if 'EDIT' in cls(c).upper())
 buf=C.create_unicode_buffer('实际鼠标验证的新任务');out=C.c_size_t();assert u.SendMessageTimeoutW(box,0xC,0,C.cast(buf,C.c_void_p).value,2,1500,C.byref(out))
 # Resize the existing editor without losing its HWND or unsaved text.
 wr,hr=dimensions(host);drag(host,(wr-5,hr-5),(40,50),True);time.sleep(.3)
 assert owned_editor()==host and rect(host)==rect(agenda),'resize destroyed or detached the draft'
 button_click('保存');time.sleep(.4);assert not owned_editor(),'save failed to return to list'
 state=json.loads((T/'data/desktop.json').read_text(encoding='utf-8'));assert any(t['text']=='实际鼠标验证的新任务' for t in state['tasks'])
 # Pure ToolStrip popup: no zero-opacity host to steal activation or paint underneath.
 af=dimensions(agenda)[0]/576;actual_click(agenda,391*af,42*af);time.sleep(.4);capture('verified-filter-on-screen')
 k32=C.windll.kernel32;k32.OpenProcess.argtypes=[W.DWORD,W.BOOL,W.DWORD];k32.OpenProcess.restype=W.HANDLE;k32.QueryFullProcessImageNameW.argtypes=[W.HANDLE,W.DWORD,W.LPWSTR,C.POINTER(W.DWORD)];k32.CloseHandle.argtypes=[W.HANDLE]
 popup=[]
 @CB
 def find_popup(h,_):
  if not u.IsWindowVisible(h):return True
  pid=W.DWORD();u.GetWindowThreadProcessId(h,C.byref(pid));ph=k32.OpenProcess(0x1000,False,pid.value)
  if not ph:return True
  b=C.create_unicode_buffer(32768);n=W.DWORD(len(b));ok=k32.QueryFullProcessImageNameW(ph,0,b,C.byref(n));k32.CloseHandle(ph)
  if ok and b.value.lower()==str(exe).lower() and any(text(c)=='已完成' for c in descendants(h)):popup.append(int(h))
  return True
 u.EnumWindows(find_popup,0);assert len(popup)==1,('multi-select popup not rendered',popup)
 pp=popup[0];check=next(c for c in descendants(pp) if text(c)=='已完成');r=rect(check);pr=rect(pp);actual_click(pp,r[0]-pr[0]+14,(r[1]+r[3])/2-pr[1]);assert u.IsWindowVisible(pp),'filter closed on first checkbox'
 check2=next(c for c in descendants(pp) if text(c)=='每日循环');r=rect(check2);pr=rect(pp);actual_click(pp,r[0]-pr[0]+14,(r[1]+r[3])/2-pr[1]);assert u.IsWindowVisible(pp)
 filt=json.loads((T/'data/journal-filter15.json').read_text(encoding='utf-8'));assert filt['completed'] and not filt['daily']
 # Clicking the panel body closes the popup without selecting or hiding the task module.
 ar=rect(agenda);u.SetCursorPos(ar[0]+30,ar[1]+150);u.mouse_event(2,0,0,0,0);u.mouse_event(4,0,0,0,0);time.sleep(.25);assert not u.IsWindowVisible(pp) and u.IsWindowVisible(agenda)
 actual_click(agenda,150*af,42*af);time.sleep(.3);assert json.loads((T/'data/desktop-calendar.json').read_text(encoding='utf-8'))['allTasks'],'all-task scope toggle unavailable'
 results.append({'default_header_clicks':True,'visible_editor':True,'draft_resize_save':True,'filter_visible_multiselect':True,'filter_outside_close':True,'scope_available':True})
 p.write_json(T/'PASS.json',{'passed':True,'results':results,'real_cursor_routing':True,'screenshots':True,'live_data_unchanged':live==(R/'data/desktop.json').read_bytes(),'native_sha256':p.sha(R/'builds/native/MessionStardewDrop.dll'),'helper_sha256':p.sha(exe)})
 (R/'docs/latest-input-regression.txt').write_text(str(T),encoding='utf-8')
 print('PASS: real edge dragging, aspect ratios, hotbar movement/lock/reorder, default header clicks, visible inline editor, live draft resize/save, multi-select and outside-close.',flush=True)
'''
s=s[:a]+body+s[b:]
s=s.replace('input-probe-','input-regression-')
(R/'tests/integration/input_regression.py').write_text(s,encoding='utf-8')
print('Retained actual-pointer regression includes the user-reported failure scenarios.')
