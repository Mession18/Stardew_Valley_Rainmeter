"""Dismiss only project filter popups normally; no process termination or task/editor changes."""
import ctypes as C,json,subprocess,time
from ctypes import wintypes as W
command="@(Get-CimInstance Win32_Process | Where-Object {$_.Name -eq 'StardewUI.exe' -and $_.CommandLine -like '*--desktop-filter*'} | Select-Object ProcessId,ExecutablePath) | ConvertTo-Json -Compress"
raw=subprocess.check_output(['powershell.exe','-NoProfile','-Command',command],creationflags=subprocess.CREATE_NO_WINDOW,text=True).strip()
records=json.loads(raw) if raw else [];records=records if isinstance(records,list) else [records]
expected=r'C:\Users\Mession\Documents\Rainmeter\Skins\StardewUI\@Resources\Tools\StardewUI.exe'
pids={r['ProcessId'] for r in records if (r.get('ExecutablePath') or '').lower()==expected.lower()}
u=C.windll.user32;u.GetWindowTextW.argtypes=[W.HWND,W.LPWSTR,C.c_int];u.SendMessageTimeoutW.argtypes=[W.HWND,W.UINT,W.WPARAM,W.LPARAM,W.UINT,W.UINT,C.POINTER(C.c_size_t)]
CB=C.WINFUNCTYPE(W.BOOL,W.HWND,W.LPARAM);menus=[]
@CB
def each(h,_):
 pid=W.DWORD();u.GetWindowThreadProcessId(h,C.byref(pid))
 if pid.value not in pids:return True
 labels=[]
 @CB
 def child(c,_):
  b=C.create_unicode_buffer(512);u.GetWindowTextW(c,b,len(b));labels.append(b.value);return True
 u.EnumChildWindows(h,child,0)
 if '其他循环（含间隔多天）' in labels:menus.append(int(h))
 return True
u.EnumWindows(each,0)
for h in menus:
 out=C.c_size_t();u.SendMessageTimeoutW(h,0x10,0,0,2,1500,C.byref(out))
time.sleep(.3);print('Normally dismissed filter menus: '+str(len(menus)))
