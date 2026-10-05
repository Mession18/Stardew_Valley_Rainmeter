"""Publish the audited 1.0.0 whitelist to the user's specified empty repository."""
from pathlib import Path
from datetime import datetime
import hashlib, json, os, subprocess, sys
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import project as p

repo = 'Mession18/Stardew_Valley_Rainmeter'
url = 'https://github.com/' + repo + '.git'
export = json.loads((p.ROOT / 'docs/source-export.json').read_text(encoding='utf-8'))
stage = Path(export['stage'])
expected = set(export['names'])
status_file = p.ROOT / 'docs/release-status.json'
status = json.loads(status_file.read_text(encoding='utf-8'))
assert status['phase'] == 'verified_ready_for_git'
assert stage.resolve() == (p.ROOT / 'publish/Stardew_Valley_Rainmeter').resolve()
env = dict(os.environ, GIT_TERMINAL_PROMPT='0', GH_PROMPT_DISABLED='1')
def git(*args, timeout=90):
    return subprocess.run(['git','-C',str(stage),*args], check=True, timeout=timeout,
                          stdout=subprocess.PIPE,stderr=subprocess.PIPE,creationflags=p.NO_WINDOW,env=env)
assert git('remote','get-url','origin').stdout.decode().strip() == url
assert git('rev-parse','--show-object-format').stdout.strip() == b'sha1'
entries = git('ls-files','--stage','-z').stdout.split(b'\0')
actual = set()
for entry in entries:
    if not entry: continue
    metadata, raw_name = entry.split(b'\t',1)
    mode, oid, level = metadata.split()
    name = raw_name.decode('utf-8')
    assert level == b'0' and mode == b'100644' and name in expected, 'Unexpected staged entry: ' + name
    data = (stage / name).read_bytes()
    digest = hashlib.sha1(b'blob ' + str(len(data)).encode('ascii') + b'\0' + data).hexdigest().encode('ascii')
    assert digest == oid, 'Staged content differs from audited worktree: ' + name
    actual.add(name)
assert actual == expected, 'Git index does not match the export whitelist'
assert not git('diff','--name-only').stdout.strip(), 'Worktree changed after staging'
git('diff','--cached','--check')
# Refuse to overwrite a repository populated by another operation while reviewing.
assert not git('ls-remote','origin').stdout.strip(), 'Remote now has refs; inspect before publishing'
git('commit','--quiet','-m','Release 1.0.0: desktop calendar, agenda and installable Rainmeter package')
commit = git('rev-parse','HEAD').stdout.decode().strip()
status.update(phase='git_committed',commit=commit,source_files=len(actual),git_index_verified=True)
p.write_json(status_file,status)
for args in [('push','-u','origin','main'),('tag','-a','v1.0.0','-m','Stardew Valley Rainmeter 1.0.0'),('push','origin','refs/tags/v1.0.0')]:
    result = git(*args)
    print(result.stdout.decode('utf-8',errors='replace').strip())
    print(result.stderr.decode('utf-8',errors='replace').strip())
refs = git('ls-remote','origin','refs/heads/main','refs/tags/v1.0.0^{}').stdout.decode()
assert all(line.split()[0] == commit for line in refs.splitlines()) and len(refs.splitlines()) == 2
status.update(phase='source_and_tag_pushed',pushed_at=datetime.now().isoformat(),github_published=False,tag='v1.0.0',repository_url='https://github.com/'+repo)
p.write_json(status_file,status)
print('PUSH VERIFIED: main and v1.0.0 point to ' + commit)
print('No force push, visibility change, or real-data upload.')
