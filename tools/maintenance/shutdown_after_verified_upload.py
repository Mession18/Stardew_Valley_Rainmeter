"""One-time user-requested normal OS shutdown, gated on a verified GitHub source upload.
No scheduled startup task, no forced program termination, no security setting changes.
"""
from pathlib import Path
from datetime import datetime
import json,subprocess,os,sys
R=Path(__file__).resolve().parents[2];S=R/'publish/Stardew_Valley_Rainmeter'
record=R/'docs/inputfix-upload-and-shutdown.json';state=json.loads(record.read_text(encoding='utf-8'))
assert state['source_uploaded'] and state['remote_verified'] and state['remote_tree_verified']
assert state['repo']=='Mession18/Stardew_Valley_Rainmeter'
def run(args):
 return subprocess.check_output(args,cwd=S,timeout=45,creationflags=subprocess.CREATE_NO_WINDOW).decode('utf-8').strip()
assert run(['git','rev-parse','HEAD'])==state['commit']
assert not run(['git','status','--porcelain'])
remote=run(['gh','api','repos/'+state['repo']+'/git/ref/heads/main','--jq','.object.sha'])
assert remote==state['commit'],'Remote is not the verified upload; no shutdown attempted.'
def save():
 with record.open('w',encoding='utf-8') as file:
  json.dump(state,file,ensure_ascii=False,indent=2);file.flush();os.fsync(file.fileno())
for name in ['local-input-fix.json','local-input-work.json']:
 file=R/'docs'/name
 if file.exists():
  item=json.loads(file.read_text(encoding='utf-8'));item.update(source_uploaded=True,github_changed=True,source_commit=state['commit'],release_published=False)
  if name=='local-input-work.json':item['status']='source-uploaded-and-verified'
  file.write_text(json.dumps(item,ensure_ascii=False,indent=2),encoding='utf-8')
agents=R/'AGENTS.md';text=agents.read_text(encoding='utf-8')
text=text.replace('（1.0.1 + 本机交互修复，未上传）','（1.0.1 + 交互修复源码已上传）')
text+='\n## 源码上传与关机记录\n用户随后授权上传修复源码并在成功后关机。main已推送提交 '+state['commit']+'，远程完整树校验通过；v1.0.1 Release/历史附件未更改。过程见docs/inputfix-upload-and-shutdown.json。不要把源码已上传误说成新的安装包已发布。\n'
agents.write_text(text,encoding='utf-8')
state.update(shutdown_requested=True,shutdown_requested_at=datetime.now().isoformat(),shutdown_method='Windows shutdown.exe /s /t 0',force_close=False,shutdown_result='issuing');save()
print('UPLOAD_VERIFIED='+state['commit'],flush=True)
print('ISSUING_NORMAL_WINDOWS_SHUTDOWN_NO_FORCE',flush=True)
cmd=[str(Path(os.environ['SystemRoot'])/'System32/shutdown.exe'),'/s','/t','0']
result=subprocess.run(cmd,stdout=subprocess.PIPE,stderr=subprocess.STDOUT,timeout=15,creationflags=subprocess.CREATE_NO_WINDOW)
state.update(shutdown_command_exit=result.returncode,shutdown_result='accepted' if result.returncode==0 else 'rejected')
if result.returncode:state['shutdown_error']=result.stdout.decode('utf-8','replace')
save();print('SHUTDOWN_COMMAND_EXIT='+str(result.returncode),flush=True)
if result.returncode:raise SystemExit(result.returncode)
