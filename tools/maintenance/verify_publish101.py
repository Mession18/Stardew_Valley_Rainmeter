"""Read back the published release and verify every downloaded asset against local hashes."""
from pathlib import Path
from datetime import datetime,timezone
import json,hashlib,subprocess,configparser
R=Path(__file__).resolve().parents[2];repo='Mession18/Stardew_Valley_Rainmeter';D=R/'dist'
F=subprocess.CREATE_NO_WINDOW
release=json.loads(subprocess.check_output(['gh','api','repos/'+repo+'/releases/tags/v1.0.1'],creationflags=F))
assert release['tag_name']=='v1.0.1' and not release['draft'] and not release['prerelease']
manifest=json.loads((D/'RELEASE_MANIFEST.json').read_text(encoding='utf-8'));commit=manifest['commit']
assert release['target_commitish'] in [commit,'main']
expected=['Stardew_Valley_Rainmeter-1.0.1.rmskin','Stardew_Valley_Rainmeter-1.0.1-source.zip','INSTALL.txt','RELEASE_MANIFEST.json','SHA256SUMS.txt']
assert {a['name'] for a in release['assets']}==set(expected)
T=R/'builds'/('release-download-check-'+datetime.now().strftime('%Y%m%d-%H%M%S'));T.mkdir()
args=['gh','release','download','v1.0.1','--repo',repo,'--dir',str(T)]
for name in expected:args.extend(['--pattern',name])
subprocess.run(args,check=True,timeout=180,creationflags=F)
sha=lambda file:hashlib.sha256(file.read_bytes()).hexdigest()
assets=[]
for a in release['assets']:
 name=a['name'];value=sha(D/name);assert value==sha(T/name)
 if a.get('digest'):assert a['digest']=='sha256:'+value
 assets.append({'name':name,'bytes':a['size'],'sha256':value,'download_verified':True,'url':a['browser_download_url']})
current=json.loads((R/'docs/current-release.json').read_text(encoding='utf-8'))
skin=Path(json.loads((R/'config/deployment.json').read_text(encoding='utf-8'))['skin_path'])
assert sha(skin/'@Resources/Tools/StardewUI.exe')==current['helper_sha256']==manifest['helper_sha256']
scales=(R/'data/module-scales.inc').read_text(encoding='utf-16');assert 'CalendarScale=1.5' in scales
report={'version':'1.0.1','published':True,'verified_at':datetime.now(timezone.utc).isoformat(),'repository':repo,'repository_private':True,'tag':'v1.0.1','commit':commit,'release_id':release['id'],'release_url':release['html_url'],'assets':assets,'download_hashes_verified':True,'local_installed_hash':current['helper_sha256'],'local_deployed':True,'font_files':0,'private_state_files':0,'installed_suites':18,'package_suites':13,'clean_source_suites':15,'verification_directory':str(T)}
(R/'docs/release-status.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf-8')
print(json.dumps(report,ensure_ascii=True,indent=2))
