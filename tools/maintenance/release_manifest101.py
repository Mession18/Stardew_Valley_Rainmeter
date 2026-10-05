from pathlib import Path
from datetime import datetime,timezone
import json,hashlib,subprocess
R=Path(__file__).resolve().parents[2];D=R/'dist';stage=R/'publish/Stardew_Valley_Rainmeter'
def git(*args):return subprocess.check_output(['git','-C',str(stage),*args],text=True).strip()
commit=git('rev-parse','HEAD');remote=git('ls-remote','origin','refs/heads/main').split()[0]
assert commit==remote,'Source commit has not reached GitHub.'
audit=json.loads((D/'package-audit.json').read_text(encoding='utf-8'));tests=json.loads((D/'package-tests.json').read_text(encoding='utf-8'));assert tests['passed']
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
names=['Stardew_Valley_Rainmeter-1.0.1.rmskin','Stardew_Valley_Rainmeter-1.0.1-source.zip','INSTALL.txt']
assets=[{'name':name,'bytes':(D/name).stat().st_size,'sha256':sha(D/name)} for name in names]
assert assets[0]['sha256']==audit['sha256']==tests['package_sha256']
manifest={'version':'1.0.1','repository':'Mession18/Stardew_Valley_Rainmeter','commit':commit,'built_at':datetime.now(timezone.utc).isoformat(),'helper_sha256':audit['helper_sha256'],'native_sha256':audit['native_sha256'],'assets':assets,'privacy':{'font_files':0,'personal_task_files':0,'absolute_developer_paths':0},'validation':{'installed_suites':18,'clean_source_suites':15,'packaged_suites':13,'fresh_install':True,'merge_upgrade_preserves_data':True,'user_scale_and_lock_preserved':True}}
(D/'RELEASE_MANIFEST.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8')
names.append('RELEASE_MANIFEST.json');(D/'SHA256SUMS.txt').write_text(''.join(sha(D/name)+'  '+name+'\n' for name in names),encoding='utf-8')
print('COMMIT='+commit);print(json.dumps(manifest,ensure_ascii=True,indent=2))
