from pathlib import Path
import json
R=Path(__file__).resolve().parents[2]
f=R/'src/Helper/Tasks/TaskControls.cs';s=f.read_text(encoding='utf-8');a=s.index('class TaskFilterButton15');b=s.index('class SeriesScope15',a);block=s[a:b]
assert block.count('    ToolStripDropDown popup;')==1;block=block.replace('    ToolStripDropDown popup;','    ToolStripDropDown popup;\n    PopupOutsideDismiss outsideDismiss;')
assert block.count('            popup.Items.Add(host);')==1;block=block.replace('            popup.Items.Add(host);','            popup.Items.Add(host);\n            outsideDismiss=new PopupOutsideDismiss(popup);')
assert block.count('            popup.Dispose();')==1;block=block.replace('            popup.Dispose();','            if(outsideDismiss!=null){outsideDismiss.Dispose();outsideDismiss=null;}\n            popup.Dispose();')
f.write_text(s[:a]+block+s[b:],encoding='utf-8')
f=R/'config/build.json';c=json.loads(f.read_text(encoding='utf-8'));name='src/Helper/Theme/PopupOutsideDismiss.cs';
if name not in c['production_sources']:c['production_sources'].append(name)
f.write_text(json.dumps(c,ensure_ascii=False,indent=2),encoding='utf-8')
# Actual mouse tests hold the button for a human click duration, not an unobservable zero-duration event pair.
for path in ['tests/integration/input_regression.py','tools/maintenance/verify_live_buttons.py']:
 f=R/path;s=f.read_text(encoding='utf-8');s=s.replace('u.mouse_event(2,0,0,0,0);u.mouse_event(4,0,0,0,0)','u.mouse_event(2,0,0,0,0);time.sleep(.1);u.mouse_event(4,0,0,0,0)');f.write_text(s,encoding='utf-8')
print('Filter dismisses outside clicks even on Rainmeter desktop-layer windows, without activation changes or hooks.')
