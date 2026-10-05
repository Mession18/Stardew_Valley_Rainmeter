"""Inspect only this project's skins, positions and input contracts; no changes to live tasks."""
from pathlib import Path
import sys,json,ctypes as C,os,shutil,zipfile
from ctypes import wintypes as W
from datetime import datetime
sys.path.insert(0,str(Path(__file__).resolve().parents[1]));import project as p
stamp=datetime.now().strftime('%Y%m%d-%H%M%S');out=p.ROOT/'tests/results'/('input-before-'+stamp);out.mkdir(parents=True)
backup=p.ROOT/'backups'/('input-local-'+stamp);backup.mkdir()
for name in ['src/Helper','src/Native','src/StardewUI/Clock','src/StardewUI/Hotbar','src/StardewUI/Agenda','src/StardewUI/Calendar','src/StardewUI/Vitals','config']:
 shutil.copytree(p.ROOT/name,backup/name)
for name in ['Clock.lua','DesktopCalendar.lua','Hotbar.lua','ModuleDefaults.inc']:
 shutil.copy2(p.SOURCE/'@Resources'/name,backup/name)
shutil.copy2(p.SETTINGS,backup/'Rainmeter.ini');shutil.copy2(p.ROOT/'data/desktop.json',backup/'desktop.json')
u=C.windll.user32;u.SetProcessDPIAware();u.GetWindowRect.argtypes=[W.HWND,C.POINTER(W.RECT)];u.IsWindowVisible.argtypes=[W.HWND];u.GetParent.argtypes=[W.HWND];u.GetParent.restype=W.HWND
windows=[]
@C.WINFUNCTYPE(W.BOOL,W.HWND,W.LPARAM)
def each(h,_):
 b=C.create_unicode_buffer(1500);u.GetWindowTextW(h,b,len(b))
 if 'StardewUI' in b.value:
  r=W.RECT();u.GetWindowRect(h,C.byref(r));windows.append({'hwnd':int(h),'title':b.value,'rect':[r.left,r.top,r.right,r.bottom],'visible':bool(u.IsWindowVisible(h))})
 return True
u.EnumWindows(each,0)
report={'at':datetime.now().isoformat(),'backup':str(backup),'windows':windows,'modules':{}}
settings=p.read_ini(p.SETTINGS)
for mod in p.MODULES:
 f=p.runtime_skin()/mod/(mod+'.ini');c=p.read_ini(f)
 report['modules'][mod]={'settings':dict(settings['StardewUI\\'+mod]),'sections':{name:dict(c[name]) for name in c.sections() if name in ['Rainmeter','Variables','Quest','QuestHit','QuestPing','Filter','AddTask','Content','FileDrop','Background']}}
for name in ['module-scales.inc','desktop-calendar.json','module-movement-v101.txt']:
 f=p.ROOT/'data'/name
 if f.exists():report[name]=f.read_text(encoding='utf-16' if name.endswith('.inc') else 'utf-8-sig')
p.write_json(out/'inspection.json',report);p.write_json(p.ROOT/'docs/local-input-work.json',{'status':'inspecting','output':str(out),'backup':str(backup),'github_update':False})
print(json.dumps(report,ensure_ascii=True,indent=2))
