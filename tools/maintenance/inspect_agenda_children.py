"""Read the Agenda's own child windows and current input only; do not close or edit any draft."""
import ctypes as C,json
from ctypes import wintypes as W
from pathlib import Path
u=C.windll.user32;u.SetProcessDPIAware()
u.GetWindowTextW.argtypes=[W.HWND,W.LPWSTR,C.c_int];u.GetWindowRect.argtypes=[W.HWND,C.POINTER(W.RECT)];u.IsWindowVisible.argtypes=[W.HWND];u.GetWindowLongPtrW.argtypes=[W.HWND,C.c_int];u.GetWindowLongPtrW.restype=C.c_ssize_t
u.SendMessageTimeoutW.argtypes=[W.HWND,W.UINT,W.WPARAM,W.LPARAM,W.UINT,W.UINT,C.POINTER(C.c_size_t)];u.SendMessageTimeoutW.restype=W.LPARAM
rows=[];CB=C.WINFUNCTYPE(W.BOOL,W.HWND,W.LPARAM)
@CB
def child(h,_):
 b=C.create_unicode_buffer(4096);c=C.create_unicode_buffer(256);u.GetClassNameW(h,c,len(c));r=W.RECT();u.GetWindowRect(h,C.byref(r));pid=W.DWORD();u.GetWindowThreadProcessId(h,C.byref(pid))
 if 'EDIT' in c.value.upper():
  result=C.c_size_t();u.SendMessageTimeoutW(h,0xD,len(b),C.cast(b,C.c_void_p).value,2,1500,C.byref(result))
 else:u.GetWindowTextW(h,b,len(b))
 rows.append({'hwnd':int(h),'class':c.value,'text':b.value,'rect':[r.left,r.top,r.right,r.bottom],'visible':bool(u.IsWindowVisible(h)),'pid':pid.value})
 return True
u.EnumChildWindows(3344692,child,0)
out=Path(r'C:\Users\Mession\Desktop\Rainmeter\StardewUI\tests\results\agenda-child-inspection.json');out.write_text(json.dumps(rows,ensure_ascii=False,indent=2),encoding='utf-8')
print('AGENDA_EXSTYLE='+hex(u.GetWindowLongPtrW(3344692,-20)))
print(json.dumps(rows[:16],ensure_ascii=True,indent=2));print('CHILD_COUNT='+str(len(rows)))
