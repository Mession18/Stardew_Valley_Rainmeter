"""Verify installed Add/Filter on the real desktop without saving a task or changing filters."""
from pathlib import Path
from datetime import datetime
import ctypes as C,json,time,sys
from ctypes import wintypes as W
from PIL import ImageGrab
sys.path.insert(0,str(Path(__file__).resolve().parents[1]));import project as p
u=C.windll.user32;u.SetProcessDPIAware()
u.FindWindowW.argtypes=[W.LPCWSTR,W.LPCWSTR];u.FindWindowW.restype=W.HWND
u.GetWindowRect.argtypes=[W.HWND,C.POINTER(W.RECT)];u.GetWindow.argtypes=[W.HWND,W.UINT];u.GetWindow.restype=W.HWND
u.WindowFromPoint.argtypes=[W.POINT];u.WindowFromPoint.restype=W.HWND;u.GetAncestor.argtypes=[W.HWND,W.UINT];u.GetAncestor.restype=W.HWND;u.IsWindowVisible.argtypes=[W.HWND]
u.mouse_event.argtypes=[W.DWORD,W.DWORD,W.DWORD,W.DWORD,C.c_size_t];u.GetWindowTextW.argtypes=[W.HWND,W.LPWSTR,C.c_int]
CB=C.WINFUNCTYPE(W.BOOL,W.HWND,W.LPARAM)
def rect(h):
 r=W.RECT();u.GetWindowRect(h,C.byref(r));return [r.left,r.top,r.right,r.bottom]
def text(h):
 b=C.create_unicode_buffer(512);u.GetWindowTextW(h,b,len(b));return b.value
def descendants(h):
 out=[]
 @CB
 def each(c,_):out.append(int(c));return True
 u.EnumChildWindows(h,each,0);return out
def editor_for(parent):
 out=[]
 @CB
 def each(h,_):
  if u.GetWindow(h,4)==parent and text(h)=='StardewUI - 面板内任务编辑':out.append(int(h))
  return True
 u.EnumWindows(each,0);return out
h=u.FindWindowW('RainmeterMeterWindow',str(p.runtime_skin()/'Agenda/Agenda.ini'))
assert h and u.IsWindowVisible(h),'Task panel is not visible; no other windows will be clicked.'
assert not editor_for(h),'An existing user draft is open; do not interfere.'
T=p.ROOT/'tests/results'/('installed-buttons-'+datetime.now().strftime('%Y%m%d-%H%M%S'));T.mkdir(parents=True)
state=p.ROOT/'data/desktop.json';before=state.read_bytes();fp=p.ROOT/'data/journal-filter15.json';filter_before=fp.read_bytes() if fp.exists() else None
pt=W.POINT();u.GetCursorPos(C.byref(pt));host=None

def click(top,x,y):
 r=rect(top);at=W.POINT(round(r[0]+x),round(r[1]+y));u.SetCursorPos(at.x,at.y);time.sleep(.08)
 assert u.GetAncestor(u.WindowFromPoint(at),2)==top,('click intercepted',x,y,text(u.GetAncestor(u.WindowFromPoint(at),2)))
 u.mouse_event(2,0,0,0,0);time.sleep(.06);u.mouse_event(4,0,0,0,0);time.sleep(.45)
try:
 r=rect(h);scale=(r[2]-r[0])/576;click(h,490*scale,42*scale)
 own=editor_for(h);assert len(own)==1;host=own[0];assert u.IsWindowVisible(host) and rect(host)==rect(h)
 ImageGrab.grab(bbox=tuple(rect(host))).save(T/'installed-visible-editor.png')
 button=next(c for c in descendants(host) if text(c)=='返回');br=rect(button);hr=rect(host);click(host,(br[0]+br[2])/2-hr[0],(br[1]+br[3])/2-hr[1]);assert not editor_for(h);host=None
 click(h,391*scale,42*scale)
 popups=[]
 @CB
 def find(hh,_):
  if u.IsWindowVisible(hh) and any(text(c)=='其他循环（含间隔多天）' for c in descendants(hh)):popups.append(int(hh))
  return True
 u.EnumWindows(find,0);assert len(popups)==1,'Filter list did not appear.'
 ImageGrab.grab(bbox=tuple(rect(popups[0]))).save(T/'installed-visible-filter.png')
 # Close by clicking non-interactive empty paper on the real agenda, not any task action.
 r=rect(h);u.SetCursorPos(r[0]+15,r[1]+round(150*scale));u.mouse_event(2,0,0,0,0);time.sleep(.1);u.mouse_event(4,0,0,0,0);time.sleep(.35)
 assert not u.IsWindowVisible(popups[0]) and u.IsWindowVisible(h)
 assert before==state.read_bytes() and filter_before==(fp.read_bytes() if fp.exists() else None)
 result={'real_installed_add_button':True,'editor_visible_on_screen':True,'same_panel_rectangle':True,'return_to_list':True,'real_installed_filter_button':True,'filter_outside_close':True,'actual_window_hit_check':True,'user_tasks_unchanged':True,'user_filter_unchanged':True,'screenshots':str(T)}
 p.write_json(T/'PASS.json',result);p.write_json(p.ROOT/'docs/installed-button-check.json',result);print(json.dumps(result,ensure_ascii=True,indent=2))
finally:
 u.mouse_event(4,0,0,0,0);u.SetCursorPos(pt.x,pt.y)
