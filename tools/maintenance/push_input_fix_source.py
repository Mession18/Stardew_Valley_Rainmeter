"""Upload only the audited source worktree, and verify the remote commit/tree before shutdown.
No Release/tag edits, force-push, credential reads, or shutdown calls occur here.
"""
from pathlib import Path
from datetime import datetime
import hashlib,json,subprocess,sys,zipfile,re
sys.path.insert(0,str(Path(__file__).resolve().parents[1]));import project as p
R=p.ROOT;S=R/'publish/Stardew_Valley_Rainmeter';REPO='Mession18/Stardew_Valley_Rainmeter'
def command(args,timeout=60,content=None):
 result=subprocess.run([str(a) for a in args],cwd=S,input=content,stdout=subprocess.PIPE,stderr=subprocess.PIPE,timeout=timeout,creationflags=p.NO_WINDOW)
 if result.returncode:raise RuntimeError('Command failed: '+str(args[:4])+'\n'+result.stderr.decode('utf-8','replace'))
 return result.stdout

def git(*args,**kwargs):return command(['git','-c','core.hooksPath=NUL',*args],**kwargs)
def github(path):return json.loads(command(['gh','api',path]))
export=json.loads((R/'docs/source-export.json').read_text(encoding='utf-8'));names=export['names'];allowed=set(names)
assert Path(export['stage']).resolve()==S.resolve()
local=json.loads((R/'docs/local-input-fix.json').read_text(encoding='utf-8'))
source_test=json.loads((S/'builds/current/test-report.json').read_text(encoding='utf-8'))
source_build=json.loads((S/'builds/current/build-info.json').read_text(encoding='utf-8'))
assert source_test['passed'] and len(source_test['checks'])>=16 and all(t['exit']==0 for t in source_test['checks'])
assert source_test['helper_sha256']==source_build['helper_sha256']==p.sha(S/'builds/current/Resources/Tools/StardewUI.exe')
assert all(p.sha(S/name)==sha for name,sha in source_build['sources'].items()),'Source changed after tests'
assert p.sha(R/'dist'/Path(export['source_zip']).name)==export['sha256']
repo=github('repos/'+REPO);assert repo['private'] is True and repo['default_branch']=='main'
release=github('repos/'+REPO+'/releases/tags/v1.0.1')
release_before={'id':release['id'],'tag':release['tag_name'],'assets':[(a['id'],a['name'],a.get('digest')) for a in release['assets']]}
assert git('branch','--show-current').decode().strip()=='main'
assert git('remote','get-url','origin').decode().strip()=='https://github.com/'+REPO+'.git'
git('fetch','origin','main')
base=git('rev-parse','HEAD').decode().strip();assert base==git('rev-parse','origin/main').decode().strip(),'Remote changed; reconcile before upload'
assert not git('diff','--cached','--name-only').strip(),'Existing staged changes require review'
changed=[n.decode('utf-8') for n in git('diff','--name-only','-z').split(b'\0') if n]
untracked=[n.decode('utf-8') for n in git('ls-files','--others','--exclude-standard','-z').split(b'\0') if n]
assert set(changed+untracked).issubset(allowed),'Unexpected changes outside source export'
private=[]
for text in [str(R),str(Path.home()),str(p.runtime_skin())]:
 for variant in [text,text.replace('\\','\\\\'),text.replace('\\','/')]:
  private.extend([variant.encode('utf-8').lower(),variant.encode('utf-16-le').lower()])
for name in names:
 path=S/name;data=path.read_bytes();low=name.lower()
 assert path.suffix.lower() not in {'.ttf','.otf','.ttc','.woff','.woff2','.pfx','.pem','.key','.env'},name
 assert not low.startswith(('data/','archive/','backups/','logs/','assets/','publish/','tests/results/')),name
 assert not any(x in low for x in ['desktop.json','weather-settings.json','module-scales.inc','dialog-modules.json','.stardewui-owner']),name
 assert not any(needle in data.lower() for needle in private),'Private data in '+name
 if path.suffix.lower() in {'.py','.cs','.cpp','.json','.md','.txt','.cmd'}:
  assert not re.search(rb'(gh[pousr]_[A-Za-z0-9]{30,}|github_pat_[A-Za-z0-9_]{40,}|-----BEGIN .*PRIVATE KEY-----)',data),name
with zipfile.ZipFile(export['source_zip']) as z:
 assert z.testzip() is None
 assert set(z.namelist())=={'Stardew_Valley_Rainmeter/'+n for n in names}
 for name in names:assert z.read('Stardew_Valley_Rainmeter/'+name)==(S/name).read_bytes(),name
payload=b'\0'.join(n.encode('utf-8') for n in names)+b'\0'
git('add','--pathspec-from-file=-','--pathspec-file-nul',content=payload)
assert set(git('diff','--cached','--name-only').decode('utf-8').splitlines()).issubset(allowed)
# Verify staged content matches reviewed files; no wildcard git-add of the live project.
index=git('ls-files','-s','-z').split(b'\0');tree={}
for entry in index:
 if not entry:continue
 metadata,name=entry.split(b'\t',1);mode,oid,stage=metadata.split();name=name.decode('utf-8');assert stage==b'0'
 data=(S/name).read_bytes() if name in allowed else None
 if data is not None:assert hashlib.sha1(b'blob '+str(len(data)).encode()+b'\0'+data).hexdigest()==oid.decode(),name
 tree[name]=oid.decode()
print('AUDIT PASS: '+str(len(names))+' allowed files; '+str(len(changed+untracked))+' changes; no fonts/private tasks/credentials.',flush=True)
if not (changed or untracked):raise RuntimeError('No source changes to upload; do not invent a new commit')
git('commit','-m','Fix desktop input: live edge resizing, visible task editor, filters and hotbar movement')
commit=git('rev-parse','HEAD').decode().strip()
git('push','origin','HEAD:main',timeout=120)
remote=git('ls-remote','origin','refs/heads/main').decode().split()[0];assert remote==commit
api=github('repos/'+REPO+'/commits/'+commit);assert api['sha']==commit
remote_tree=github('repos/'+REPO+'/git/trees/'+api['commit']['tree']['sha']+'?recursive=1');assert not remote_tree.get('truncated')
blobs={v['path']:v['sha'] for v in remote_tree['tree'] if v['type']=='blob'}
assert blobs==tree,'Remote tree differs from reviewed index'
assert not git('status','--porcelain').strip(),'Worktree changed during upload'
release=github('repos/'+REPO+'/releases/tags/v1.0.1')
assert release_before=={'id':release['id'],'tag':release['tag_name'],'assets':[(a['id'],a['name'],a.get('digest')) for a in release['assets']]}
proof={'at':datetime.now().isoformat(),'source_uploaded':True,'remote_verified':True,'repo':REPO,'branch':'main','commit':commit,'commit_url':'https://github.com/'+REPO+'/commit/'+commit,'remote_tree_verified':True,'reviewed_files':len(names),'changed_files':len(changed+untracked),'source_suites':len(source_test['checks']),'installed_suites':local['installed_suites'],'fonts_uploaded':False,'personal_data_uploaded':False,'release_updated':False,'preserved_release':'v1.0.1','shutdown_requested':False}
p.write_json(R/'docs/inputfix-upload-and-shutdown.json',proof)
print(json.dumps(proof,ensure_ascii=True,indent=2),flush=True)
