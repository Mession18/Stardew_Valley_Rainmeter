"""Capture only this project's windows; optionally list Rainmeter skin geometry."""
from pathlib import Path
import ctypes as C, json, sys
from ctypes import wintypes as W
from PIL import ImageGrab
C.windll.user32.SetProcessDPIAware()
u=C.windll.user32
rows=[]
@C.WINFUNCTYPE(W.BOOL,W.HWND,W.LPARAM)
def enum(hwnd,unused):
    name=C.create_unicode_buffer(512); kind=C.create_unicode_buffer(256)
    u.GetWindowTextW(hwnd,name,512);u.GetClassNameW(hwnd,kind,256)
    if 'StardewUI' in name.value or kind.value=='RainmeterMeterWindow':
        r=W.RECT();u.GetWindowRect(hwnd,C.byref(r))
        rows.append(dict(hwnd=int(hwnd),title=name.value,kind=kind.value,visible=bool(u.IsWindowVisible(hwnd)),rect=[r.left,r.top,r.right,r.bottom]))
    return True
u.EnumWindows(enum,0)
print(json.dumps(rows,ensure_ascii=True))
root=Path(__file__).resolve().parents[1]
(root/'docs/ui-windows.json').write_text(json.dumps(rows,ensure_ascii=False,indent=2),encoding='utf-8')
for row in rows:
    if row['visible'] and row['title'].startswith('StardewUI -'):
        im=ImageGrab.grab(bbox=tuple(row['rect']),all_screens=True)
        im.convert('RGB').save(root/'previews'/('window-'+str(row['hwnd'])+'.jpg'))
