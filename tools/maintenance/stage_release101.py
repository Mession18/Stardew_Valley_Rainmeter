"""Stage only the reviewed clean export after hash-bound installation/package tests."""
from pathlib import Path
import hashlib,json,subprocess
R=Path(__file__).resolve().parents[2];stage=R/'publish/Stardew_Valley_Rainmeter'
export=json.loads((R/'docs/source-export.json').read_text(encoding='utf-8'))
installed=json.loads((R/'docs/test-report.json').read_text(encoding='utf-8'))
package=json.loads((R/'dist/package-tests.json').read_text(encoding='utf-8'))
source=json.loads((stage/'builds/current/test-report.json').read_text(encoding='utf-8'))
assert installed['passed'] and len(installed['checks'])>=18 and package['passed'] and source['passed']
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
assert sha(Path(export['source_zip']))==export['sha256']
assert sha(R/'dist/Stardew_Valley_Rainmeter-1.0.1.rmskin')==package['package_sha256']
def git(*args):return subprocess.check_output(['git','-C',str(stage),*args]).decode('utf-8').strip()
assert git('rev-parse','HEAD')==git('rev-parse','origin/main'),'Remote branch changed; inspect before committing.'
allowed=set(export['names']);tracked=set(x for x in git('ls-files','-z').split('\0') if x)
assert not tracked-allowed,'Previously tracked files outside current export: '+str(sorted(tracked-allowed))
for name in allowed:
 assert not any(x in name.split('/') for x in ['data','backups','archive','logs','UserData'])
 assert Path(name).suffix.lower() not in ['.ttf','.otf','.woff','.woff2','.ttc','.fnt']
paths=R/'builds/current/publish-paths.nul';paths.write_bytes(b'\0'.join(n.encode('utf-8') for n in sorted(allowed))+b'\0')
subprocess.run(['git','-C',str(stage),'add','--pathspec-from-file='+str(paths),'--pathspec-file-nul'],check=True)
changes=set(x for x in git('diff','--cached','--name-only','-z').split('\0') if x)
assert changes and changes<=allowed
report={'reviewed_files':len(allowed),'changed_files':len(changes),'font_files':0,'private_state_files':0,'installed_suites':len(installed['checks']),'source_suites':len(source['checks']),'package_suites':len(package['all_packaged_suites'])}
(R/'docs/publish-review101.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
print(json.dumps(report,indent=2));print(git('diff','--cached','--stat'))
