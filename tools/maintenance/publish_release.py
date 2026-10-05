"""Upload a draft release, verify uploaded bytes, then publish the verified 1.0.0."""
from pathlib import Path
from datetime import datetime
import json, os, subprocess, sys
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import project as p

repo = 'Mession18/Stardew_Valley_Rainmeter'
status_file = p.ROOT / 'docs/release-status.json'
status = json.loads(status_file.read_text(encoding='utf-8'))
assert status['phase'] == 'source_and_tag_pushed' and status['tag'] == 'v1.0.0'
env = dict(os.environ, GH_PROMPT_DISABLED='1')
def gh(*args, timeout=120):
    result = subprocess.run(['gh',*map(str,args)], check=True, timeout=timeout, env=env,
                            stdout=subprocess.PIPE, stderr=subprocess.PIPE, creationflags=p.NO_WINDOW)
    return result.stdout.decode('utf-8')
def api(endpoint):
    return json.loads(gh('api',endpoint))
repository = api('repos/' + repo)
assert repository['full_name'] == repo and repository['private'], 'Repository visibility changed; stop and review'
assert api('repos/' + repo + '/branches/main')['commit']['sha'] == status['commit']
releases = api('repos/' + repo + '/releases?per_page=100')
assert not any(r['tag_name'] == 'v1.0.0' for r in releases), 'Release already exists; inspect it rather than overwrite'
files = [p.ROOT / 'dist' / name for name in ['Stardew_Valley_Rainmeter-1.0.0.rmskin',
    'Stardew_Valley_Rainmeter-1.0.0-source.zip','SHA256SUMS.txt','INSTALL.txt','RELEASE_MANIFEST.json']]
expected = {f.name:{'sha256':p.sha(f),'bytes':f.stat().st_size} for f in files}
print('Uploading verified distribution as a draft...',flush=True)
url = gh('release','create','v1.0.0',*files,'--repo',repo,'--verify-tag','--draft',
         '--title','Stardew Valley Rainmeter 1.0.0','--notes-file',p.ROOT/'dist/RELEASE_NOTES.md').strip()
releases = api('repos/' + repo + '/releases?per_page=100')
release = next(r for r in releases if r['tag_name'] == 'v1.0.0')
assert release['draft']
status.update(phase='release_draft_uploaded',release_id=release['id'],release_url=release['html_url'])
p.write_json(status_file,status)
assets = {a['name']:a for a in release['assets']}
assert set(assets) == set(expected), 'Unexpected release asset list'
for name, value in expected.items():
    asset = assets[name]
    assert asset['state'] == 'uploaded' and asset['size'] == value['bytes'], 'Incomplete asset: ' + name
    if asset.get('digest'):
        assert asset['digest'] == 'sha256:' + value['sha256'], 'Server digest differs: ' + name
# Read the distribution back from GitHub, not just trusting the upload command.
verify = p.BUILD / ('github-download-' + datetime.now().strftime('%Y%m%d-%H%M%S'))
verify.mkdir(parents=True)
gh('release','download','v1.0.0','--repo',repo,'--dir',verify,timeout=180)
for name,value in expected.items():
    assert p.sha(verify/name) == value['sha256'], 'Downloaded asset differs: ' + name
print('All five uploaded assets downloaded and matched SHA256. Publishing release...',flush=True)
gh('release','edit','v1.0.0','--repo',repo,'--draft=false','--latest')
release = api('repos/' + repo + '/releases/tags/v1.0.0')
assert not release['draft'] and not release['prerelease'] and release['published_at']
assert api('repos/' + repo)['private'], 'Repository visibility unexpectedly changed'
status.update(phase='published',github_published=True,published_at=release['published_at'],
              release_url=release['html_url'],release_id=release['id'],private_repository=True,
              remote_download_hashes_verified=True,assets=[{'name':a['name'],'bytes':a['size'],
                 'sha256':expected[a['name']]['sha256'],'url':a['browser_download_url']} for a in release['assets']])
p.write_json(status_file,status)
print(json.dumps({'published':True,'tag':release['tag_name'],'commit':status['commit'],
                 'url':release['html_url'],'visibility':'private','verified_assets':list(expected)},indent=2),flush=True)
