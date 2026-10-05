"""Read target routing, then dismiss the displayed filter on the task panel's blank paper."""
import ctypes as C,time,json
from ctypes import wintypes as W
u=C.windll.user32;u.SetProcessDPIAware();u.FindWindowW.argtypes=[W.LPCWSTR,W.LPCWSTR];u.FindWindowW.restype=W.HWND;u.GetWindowRect.argtypes=[W.HWND,C.POINTER(W.RECT)];u.WindowFromPoint.argtypes=[W.POINT];u.WindowFromPoint.restype=W.HWND;u.GetAncestor.argtypes=[W.HWND,W.UINT];u.GetAncestor.restype=W.HWND;u.GetForegroundWindow.restype=W.HWND;u.GetWindowTextW.argtypes=[W.HWND,W.LPWSTR,C.c_int]
pt=W.POINT();u.GetCursorPos(C.byref(pt))
h=u.FindWindowW('RainmeterMeterWindow',r'C:\Users\Mession\Documents\Rainmeter\Skins\StardewUI\Agenda\Agenda.ini');assert h;r=W.RECT();u.GetWindowRect(h,C.byref(r))
pos=W.POINT(r.left+60,r.top+300);hit=u.WindowFromPoint(pos);b=C.create_unicode_buffer(1024);u.GetWindowTextW(u.GetAncestor(hit,2),b,len(b));print(json.dumps({'target':int(h),'hit':int(hit),'root_title':b.value,'foreground':int(u.GetForegroundWindow()),'rect':[r.left,r.top,r.right,r.bottom]},ensure_ascii=True))
assert hit==h or u.GetAncestor(hit,2)==h
u.SetCursorPos(pos.x,pos.y);time.sleep(.15);u.mouse_event(2,0,0,0,0);time.sleep(.12);u.mouse_event(4,0,0,0,0);time.sleep(.4);u.SetCursorPos(pt.x,pt.y)
