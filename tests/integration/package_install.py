"""Validate the exact RMSKIN in a clean Unicode profile. No live Rainmeter/data writes."""
from pathlib import Path
from datetime import datetime
import json,struct,subprocess,sys,zipfile
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/'tools'))
import project as p
package=p.ROOT/('dist/Stardew_Valley_Rainmeter-'+p.CONFIG['version']+'.rmskin')
audit=json.loads((p.ROOT/'dist/package-audit.json').read_text(encoding='utf-8'))
assert p.sha(package)==audit['sha256']
with package.open('rb') as f:
 f.seek(-16,2);size,flags,key=struct.unpack('<qB7s',f.read())
 assert size==package.stat().st_size-16 and flags==0 and key==b'RMSKIN\0'
T=p.ROOT/'builds'/('包 '+datetime.now().strftime('%H%M%S'))
T.mkdir(parents=True)
with zipfile.ZipFile(package) as z:
 assert all('..' not in Path(x).parts and not Path(x).is_absolute() for x in z.namelist())
 z.extractall(T)
resources=T/'Skins/StardewUI/@Resources';exe=resources/'Tools/StardewUI.exe'
assert not list(T.rglob('*.ttf')) and not list(T.rglob('*.otf'))
assert not list(T.rglob('desktop.json'))
live=((p.ROOT/'data/desktop.json').read_bytes() if (p.ROOT/'data/desktop.json').exists() else None)
# The stub records the arguments that bootstrap would send to the actual Rainmeter.
# It is only built in this fixture and is never part of the distribution.
stub=T/'RainmeterStub.cs';stub.write_text('''using System;using System.IO;class Stub{static int Main(string[] a){File.AppendAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"bootstrap-actions.txt"),String.Join("|",a)+"\\n");return 0;}}''',encoding='utf-8')
compiler=Path(r'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe')
subprocess.run([str(compiler),'/nologo','/target:winexe','/out:'+str(T/'Rainmeter.exe'),str(stub)],check=True,timeout=30,creationflags=p.NO_WINDOW)
def run(*args):
 result=subprocess.run([str(exe),*args],timeout=90,creationflags=p.NO_WINDOW)
 if result.returncode:raise RuntimeError('Package test failed: '+str(args)+' exit '+str(result.returncode)+'; see '+str(resources/'UserData/logs/helper.log'))
run('--package-init',str(T/'Rainmeter.exe'))
user=resources/'UserData';file=user/'data/desktop.json';state=json.loads(file.read_text(encoding='utf-8'))
assert state['tasks']==[] and state['series']==[] and len(state['slots'])==12 and len(state['extraSlots'])==24
assert not any(state['slots']+state['extraSlots'])
assert (user/'data/desktop-widgets/view.tsv').exists()
scales=user/'data/module-scales.inc';assert scales.exists() and 'CalendarScale=1.5' in scales.read_text(encoding='utf-16')
assert str(user) in (resources/'Project.inc').read_text(encoding='utf-16')
actions=(T/'bootstrap-actions.txt').read_text();assert actions.count('!ActivateConfig')==5 and '!DeactivateConfig|StardewUI\\Setup' in actions
# Install-over-existing uses merge, and the archive has no UserData entries.
state['tasks'].append({'id':'package-preserve','text':'升级不丢失的隔离任务','mode':'none','plannedDate':'2026-10-08','done':False})
file.write_text(json.dumps(state,ensure_ascii=False),encoding='utf-8')
custom=user/'data/custom-icons';custom.mkdir();(custom/'keep.txt').write_text('fixture only')
before=file.read_bytes()
old_scales=scales.read_text(encoding='utf-16').replace('ClockScale=1','ClockScale=1.25');scales.write_text(old_scales,encoding='utf-16')
with zipfile.ZipFile(package) as z:z.extractall(T)
run('--package-init',str(T/'Rainmeter.exe'))
assert before==file.read_bytes() and (custom/'keep.txt').read_text()=='fixture only'
assert scales.read_text(encoding='utf-16')==old_scales,'merge install reset module zoom'
assert (T/'bootstrap-actions.txt').read_text().count('!Draggable')==5,'upgrade reset user movement locks'
(user/'docs').mkdir(exist_ok=True)
checks=[]
for name in ['--selftest-input-repair','--selftest-module-scaling','--selftest-compact-panels','--selftest-unified-date','--selftest-desktop-calendar','--selftest-tasks15','--selftest-tasks15-extra','--selftest-calendar14','--selftest-pomodoro','--selftest-v4','--selftest-v7','--selftest-hotbar','--selftest-catalog12','--selftest-tracking']:
 run(name);checks.append({'test':name,'exit':0});print('NO-FONT PACKAGE '+name+' EXIT=0',flush=True)
assert before==file.read_bytes(),'Tests changed top-level fixture profile'
assert live==((p.ROOT/'data/desktop.json').read_bytes() if (p.ROOT/'data/desktop.json').exists() else None),'Live data changed concurrently; inspect rather than restore'
result={'passed':True,'package_sha256':p.sha(package),'fresh_profile':True,'unicode_path':True,'no_font_binaries':True,'no_developer_path_dependency':True,'bootstrap_five_modules':True,'merge_upgrade_preserves_data':True,'all_packaged_suites':checks,'live_data_unchanged':True,'bootstrap_action_target':'isolated stub; real Rainmeter skins separately tested'}
p.write_json(T/'PASS.json',result);p.write_json(p.ROOT/'dist/package-tests.json',result)
p.write_json(p.ROOT/'docs/package-install-test.json',dict(result,test_directory=str(T)))
print('PASS: clean profile, bootstrap actions, merged upgrade and all packaged UI/data regressions. Test directory='+str(T),flush=True)
