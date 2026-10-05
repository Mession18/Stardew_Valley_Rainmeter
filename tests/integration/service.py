"""Run the real reminder service against independent test data, never the user's tasks."""
from pathlib import Path
from datetime import datetime
import sys,json,shutil,subprocess,time
R=Path(__file__).resolve().parents[2]
S=R/'builds/current/Resources'
if '--installed' in sys.argv:S=Path(json.loads((R/'config/deployment.json').read_text(encoding='utf-8'))['skin_path'])/'@Resources'
T=R/'tests/results'/('tasks15-service-'+datetime.now().strftime('%Y%m%d-%H%M%S'))
for name in ('Tools','data','Images','Fonts'):(T/name).mkdir(parents=True,exist_ok=True)
exe=T/'Tools/StardewUI.exe';shutil.copy2(S/'Tools/StardewUI.exe',exe);(T/'Tools/project.txt').write_text(str(T),encoding='utf-8')
for name in ('panel','row','close'):shutil.copy2(S/'Images'/(name+'.png'),T/'Images'/(name+'.png'))
if (S/'Fonts/KNMaiyuan-Regular.ttf').exists():
    shutil.copy2(S/'Fonts/KNMaiyuan-Regular.ttf',T/'Fonts/KNMaiyuan-Regular.ttf')
file=T/'data/desktop.json'
def load():
 for n in range(30):
  try:return json.loads(file.read_text(encoding='utf-8-sig'))
  except PermissionError:time.sleep(.025)
 raise RuntimeError('Test state stayed locked')
def save(value):
 pending=file.with_suffix('.test.tmp');pending.write_text(json.dumps(value,ensure_ascii=False),encoding='utf-8')
 for n in range(30):
  try:pending.replace(file);return
  except PermissionError:time.sleep(.025)
 raise RuntimeError('Test state could not be saved')
def run(arg):return subprocess.run([str(exe),arg],check=True,timeout=10,creationflags=subprocess.CREATE_NO_WINDOW)
def wait(predicate):
 end=time.monotonic()+10
 while time.monotonic()<end:
  state=load()
  if predicate(state):return state
  time.sleep(.1)
 raise AssertionError('Test service condition not reached: '+str(load()))
def pomo(v):return next(t for t in v['tasks'] if t['id']=='pomo')
now=time.time();day=datetime.fromtimestamp(now).strftime('%Y-%m-%d')
rule={'frequency':'daily','calendar':'solar','interval':1,'startDate':day,'missingDay':'skip','leapMonth':'regular'}
save({'version':6,'pomodoro':{'completedSinceLongRest':0},'slots':[None]*12,'extraSlots':[None]*24,'hotbarPage':0,
 'tasks':[{'id':'pomo','text':'隔离验证：专注阶段与自动完成','mode':'pomodoro','stage':'focus','minutes':1,'breakMinutes':1,'longBreakMinutes':1,'longBreakEvery':1,'targetRounds':2,'autoSwitch':True,'autoComplete':True,'remaining':2,'running':True,'endUtc':now+2}],
 'series':[{'id':'daily','rule':rule,'excluded':[],'template':{'text':'隔离验证：今日循环到点提醒','mode':'deadline','endUtc':now+3,'autoComplete':True}}]})
service=subprocess.Popen([str(exe),'--service'],creationflags=subprocess.CREATE_NO_WINDOW)
try:
 v=wait(lambda v:pomo(v).get('sessions')==1)
 assert pomo(v)['stage']=='long_break' and pomo(v)['running'] and not pomo(v)['done']
 v=wait(lambda v:any(t.get('seriesId')=='daily' and t.get('done') for t in v['tasks']))
 assert len([t for t in v['tasks'] if t.get('seriesId')=='daily'])==1
 run('--ack-alerts');v=load();assert pomo(v)['running'] and not any(t['alertPending'] for t in v['tasks'])
 pomo(v).update(remaining=2,endUtc=time.time()+2);save(v)
 v=wait(lambda v:pomo(v)['stage']=='focus');assert pomo(v)['running'] and v['pomodoro']['completedSinceLongRest']==0
 pomo(v).update(remaining=2,endUtc=time.time()+2);save(v)
 v=wait(lambda v:pomo(v)['done']);assert pomo(v)['sessions']==2 and not pomo(v)['running'] and pomo(v)['alertPending']
 time.sleep(1.2);assert pomo(load())['sessions']==2
 run('--ack-alerts');v=load();assert all(t['done'] and not t['alertPending'] for t in v['tasks'])
 report={'daily_instance_generated_once':True,'recurring_deadline_auto_completed':True,'focus_to_long_rest_to_focus':True,'plan_completed_at_target':True,'no_extra_rounds':True,'acknowledge_keeps_completion':True,'real_user_data_touched':False}
 (T/'PASS.json').write_text(json.dumps(report,indent=2),encoding='utf-8');(R/'docs/latest-tasks15-service.txt').write_text(str(T),encoding='utf-8')
 print('PASS: actual recurring reminder and pomodoro service complete correctly with isolated data.',flush=True)
finally:
 run('--stop-service');service.wait(timeout=10)
print('TEST_ROOT='+str(T),flush=True)
