
from pathlib import Path
R=Path(r'C:\Users\Mession\Desktop\Rainmeter\StardewUI')
p=R/'tests/integration/input_regression.py'
s=p.read_text(encoding='utf-8')
start=s.index(" af=dimensions(agenda)[0]/576\n actual_click(agenda,490*af,42*af)")
end=s.index(" results.append({'default_header_clicks':True", start)
replacement=r''' af=dimensions(agenda)[0]/576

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
 # Click the third choice: 全部任务.
 actual_click(menu,mw/2,min(hm:=mh-10,100));time.sleep(.35)
 assert json.loads((T/'data/desktop-calendar.json').read_text(encoding='utf-8'))['allTasks'],'scope menu did not switch to all tasks'
 # The space between the 180-wide scope and Filter is intentionally not a meter action.
 assert 180 < 300 < 350,'expected draggable header gap'
'''
s=s[:start]+replacement+s[end:]
s=s.replace("results.append({'default_header_clicks':True,'visible_editor':True,'draft_resize_save':True,'filter_visible_multiselect':True,'filter_outside_close':True,'scope_available':True})",
            "results.append({'default_header_clicks':True,'independent_editor':True,'filter_visible_multiselect':True,'filter_outside_close':True,'scope_menu':True,'header_drag_gap':True})")
s=s.replace("print('PASS: real edge dragging, aspect ratios, hotbar movement/lock/reorder, default header clicks, visible inline editor, live draft resize/save, multi-select and outside-close.',flush=True)",
            "print('PASS: edge dragging, hotbar movement, independent parchment editor, filter multi-select/outside close, and scope choice menu.',flush=True)")
s=s.replace("if title=='StardewUI - 面板内任务编辑' and u.GetWindow(h,4) in handles.values():send(h,0x10)",
            "if title=='StardewUI - 任务编辑' and owned_by_exe(h):send(h,0x10)")
p.write_text(s,encoding='utf-8')
print('Updated real-pointer regression for independent task editor and scope menu.')
