"""Install the verified LOCAL input repair only. Never publish, reset tasks, or kill edited drafts."""
from pathlib import Path
from datetime import datetime
import sys,json,subprocess,time,shutil,ctypes as C,os
from ctypes import wintypes as W
import project as p
from deploy import helper_processes,replace_file
root=p.ROOT;skin=p.runtime_skin();exe=skin/'@Resources/Tools/StardewUI.exe';candidate=p.BUILD/'Resources/Tools/StardewUI.exe';dll=root/'builds/native/MessionStardewDrop.dll'
report=json.loads((p.BUILD/'test-report.json').read_text(encoding='utf-8'));proof=Path((root/'docs/latest-input-regression.txt').read_text(encoding='utf-8').strip());input_report=json.loads((proof/'PASS.json').read_text(encoding='utf-8'))
assert report['passed'] and report['helper_sha256']==p.sha(candidate)
assert input_report['passed'] and input_report['helper_sha256']==p.sha(candidate) and input_report['native_sha256']==p.sha(dll)
assert (skin/'.stardewui-owner.json').is_file()
backup=root/'backups'/('inputfix-runtime-'+datetime.now().strftime('%Y%m%d-%H%M%S'));backup.mkdir()
u=C.windll.user32;u.SetProcessDPIAware();u.GetWindowTextW.argtypes=[W.HWND,W.LPWSTR,C.c_int];u.SendMessageTimeoutW.argtypes=[W.HWND,W.UINT,W.WPARAM,W.LPARAM,W.UINT,W.UINT,C.POINTER(C.c_size_t)];u.SendMessageTimeoutW.restype=W.LPARAM
CB=C.WINFUNCTYPE(W.BOOL,W.HWND,W.LPARAM)
def text(h,edited=False):
 b=C.create_unicode_buffer(4096)
 if edited:
  out=C.c_size_t();u.SendMessageTimeoutW(h,0xD,len(b),C.cast(b,C.c_void_p).value,2,2000,C.byref(out))
 else:u.GetWindowTextW(h,b,len(b))
 return b.value
# The reported invisible blank new-task editor is safe to return from, NOT an edited task.
# Persist the inspected fields before closing; reject any nonempty task text or other open editor.
for proc in helper_processes(exe):
 command=proc.get('CommandLine') or ''
 if '--service' in command:continue
 if '--desktop-add' not in command:raise RuntimeError('Save/close the open project window first; nothing deployed.')
 pid=proc['ProcessId'];owned=[]
 @CB
 def collect(h,_):
  found=W.DWORD();u.GetWindowThreadProcessId(h,C.byref(found))
  if found.value==pid:
   c=C.create_unicode_buffer(256);u.GetClassNameW(h,c,len(c));owned.append({'hwnd':int(h),'class':c.value,'text':text(h,'EDIT' in c.value.upper())})
  return True
 @CB
 def parents(h,_):
  collect(h,0);u.EnumChildWindows(h,collect,0);return True
 u.EnumWindows(parents,0)
 fields=[v for v in owned if 'EDIT' in v['class'].upper()]
 if not fields or fields[0]['text'].strip():raise RuntimeError('An unsaved task contains text. Save/return before installing; no draft was closed.')
 p.write_json(backup/('blank-draft-'+str(pid)+'.json'),owned)
 buttons=[v for v in owned if 'BUTTON' in v['class'].upper() and v['text']=='返回']
 if not buttons:raise RuntimeError('Cannot safely return from blank editor.')
 result=C.c_size_t();u.SendMessageTimeoutW(buttons[0]['hwnd'],0xF5,0,0,2,2000,C.byref(result));time.sleep(.4)
if any('--service' not in (v.get('CommandLine') or '') for v in helper_processes(exe)):raise RuntimeError('An editor is still open; no deployment.')
def running_rm():
 code="@(Get-Process Rainmeter -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Id) -join ','"
 return subprocess.check_output(['powershell.exe','-NoProfile','-Command',code],text=True,creationflags=p.NO_WINDOW).strip()
# Only changed program/config files; approved image bytes and user records are not rebuilt.
changed=[('helper',exe,candidate),('native',skin/'@Resources/Tools/MessionStardewDrop.dll',dll),('plugin',p.SETTINGS.parent/'Plugins/MessionStardewDrop.dll',dll)]
for name in ['Clock.lua','ModuleLayout.lua','DesktopCalendar.lua']:
 changed.append(('resource-'+name,skin/'@Resources'/name,p.SOURCE/'@Resources'/name))
for mod in p.MODULES:changed.append((mod+'.ini',skin/mod/(mod+'.ini'),p.SOURCE/mod/(mod+'.ini')))
for label,target,source in changed:
 if target.exists():shutil.copy2(target,backup/label)
shutil.copy2(p.SETTINGS,backup/'Rainmeter.ini');before=(root/'data/desktop.json').read_bytes();(backup/'desktop.json').write_bytes(before)
scales=(root/'data/module-scales.inc').read_bytes();weather=(root/'data/weather-settings.json').read_bytes()
old_settings=p.read_ini(p.SETTINGS);positions={mod:{k:old_settings.get('StardewUI\\'+mod,k,fallback='') for k in ['WindowX','WindowY','AnchorX','AnchorY','Draggable']} for mod in p.MODULES}
installed=False
try:
 p.run([exe,'--stop-service'],timeout=10)
 p.bang('!Quit')
 for _ in range(30):
  if not running_rm():break
  time.sleep(.2)
 else:raise RuntimeError('Rainmeter did not exit normally. Files not replaced.')
 for label,target,source in changed:replace_file(source,target)
 replace_file(candidate,p.SOURCE/'@Resources/Tools/StardewUI.exe')
 installed=True
finally:
 if not running_rm():subprocess.Popen([str(p.RAINMETER)],creationflags=p.NO_WINDOW)
time.sleep(2)
assert installed and p.sha(exe)==p.sha(candidate)
assert before==(root/'data/desktop.json').read_bytes(),'Unexpected task change; never roll back over concurrent user data.'
assert scales==(root/'data/module-scales.inc').read_bytes() and weather==(root/'data/weather-settings.json').read_bytes()
for _ in range(20):
 if any('--service' in (v.get('CommandLine') or '') for v in helper_processes(exe)):break
 time.sleep(.25)
else:raise RuntimeError('Helper did not resume; inspect logs.')
new_settings=p.read_ini(p.SETTINGS)
positions_same=all(new_settings.get('StardewUI\\'+mod,key,fallback='')==value for mod,row in positions.items() for key,value in row.items())
# Remove only the exact temporary probe plugins created by this project's retained tests after unload.
removed=[]
for path in (p.SETTINGS.parent/'Plugins').glob('MessionInputProbe*.dll'):
 if path.is_file():
  shutil.copy2(path,backup/path.name);path.unlink();removed.append(path.name)
summary={'at':datetime.now().isoformat(),'local_revision':'1.0.1-inputfix','deployed':True,'github_changed':False,'helper_sha256':p.sha(exe),'native_sha256':p.sha(dll),'user_task_bytes_preserved':True,'scale_weather_preserved':True,'positions_and_locks_preserved':positions_same,'normal_rainmeter_restart':True,'regression_suites':len(report['checks']),'actual_input_test':str(proof),'backup':str(backup),'temporary_probe_plugins_removed':removed}
p.write_json(root/'docs/local-input-fix.json',summary);print(json.dumps(summary,ensure_ascii=True,indent=2),flush=True)
