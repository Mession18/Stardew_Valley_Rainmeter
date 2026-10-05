"""Validate only the declared release files before publishing. Never stage live user data."""
from pathlib import Path
from datetime import datetime
import configparser, hashlib, json, struct, sys, zipfile
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import project as p

def load(path):
    return json.loads(Path(path).read_text(encoding='utf-8-sig'))

export = load(p.ROOT / 'docs/source-export.json')
stage = Path(export['stage'])
assert stage.resolve() == (p.ROOT / 'publish/Stardew_Valley_Rainmeter').resolve()
audit = load(p.ROOT / 'dist/package-audit.json')
package_tests = load(p.ROOT / 'dist/package-tests.json')
installed_tests = load(p.ROOT / 'docs/test-report.json')
source_tests = load(stage / 'builds/current/test-report.json')
original_info = load(p.BUILD / 'build-info.json')
source_info = load(stage / 'builds/current/build-info.json')
assert p.CONFIG['version'] == '1.0.0'
assert installed_tests['passed'] and len(installed_tests['checks']) == 15
assert source_tests['passed'] and len(source_tests['checks']) == 13
assert all(c['exit'] == 0 for report in (installed_tests, source_tests) for c in report['checks'])
assert p.sha(p.runtime_skin() / '@Resources/Tools/StardewUI.exe') == installed_tests['helper_sha256'] == audit['helper_sha256']
assert package_tests['passed'] and package_tests['package_sha256'] == audit['sha256']
for name, sha in original_info['sources'].items():
    assert p.sha(p.ROOT / name) == sha == p.sha(stage / name), 'Exported source differs: ' + name
assert all(p.sha(stage / name) == sha for name, sha in source_info['sources'].items())
for name in export['names']:
    path = stage / name
    assert path.is_file() and path.suffix.lower() not in {'.ttf','.otf','.woff','.woff2','.ttc','.fnt'}
    assert not any(part in {'data','UserData','backups','archive','logs','.git','publish'} for part in Path(name).parts)
    content = path.read_bytes()
    for raw in (str(p.ROOT), str(Path.home())):
        for variant in (raw, raw.replace('\\','\\\\'), raw.replace('\\','/')):
            assert variant.encode('utf-8') not in content and variant.encode('utf-16-le') not in content, 'Private path: ' + name
    assert not any(token in content for token in (b'ghp_', b'github_pat_', b'-----BEGIN OPENSSH PRIVATE KEY-----', b'-----BEGIN RSA PRIVATE KEY-----')), 'Secret-like content requires review: ' + name
package = p.ROOT / 'dist/Stardew_Valley_Rainmeter-1.0.0.rmskin'
assert p.sha(package) == audit['sha256']
with zipfile.ZipFile(package) as z:
    assert z.testzip() is None
    ini = configparser.ConfigParser(interpolation=None)
    ini.read_string(z.read('RMSKIN.ini').decode('utf-16'))
    assert ini['rmskin']['Version'] == '1.0.0' and ini['rmskin'].getboolean('MergeSkins')
    assert ini['rmskin']['Load'] == 'StardewUI\\Setup\\Setup.ini'
    assert all(Path(name).suffix.lower() not in {'.ttf','.otf','.woff','.woff2','.ttc','.fnt'} for name in z.namelist())
    assert not any('/UserData/' in name or name.endswith('desktop.json') for name in z.namelist())
    assert hashlib.sha256(z.read('Skins/StardewUI/@Resources/Tools/StardewUI.exe')).hexdigest() == audit['helper_sha256']
with package.open('rb') as f:
    f.seek(-16, 2)
    size, flags, key = struct.unpack('<qB7s', f.read())
    assert size == package.stat().st_size - 16 and flags == 0 and key == b'RMSKIN\0'
source_zip = Path(export['source_zip'])
assert p.sha(source_zip) == export['sha256']
with zipfile.ZipFile(source_zip) as z:
    assert z.testzip() is None and len(z.namelist()) == len(export['names'])
    for name in export['names']:
        assert z.read('Stardew_Valley_Rainmeter/' + name) == (stage / name).read_bytes(), 'Source ZIP differs: ' + name
assets = [package, source_zip, p.ROOT / 'dist/INSTALL.txt']
checksums = ''.join(p.sha(file) + '  ' + file.name + '\n' for file in assets)
(p.ROOT / 'dist/SHA256SUMS.txt').write_text(checksums, encoding='utf-8')
manifest = {'version':'1.0.0','repository':'Mession18/Stardew_Valley_Rainmeter','source_files':len(export['names']),
            'installed_suites':len(installed_tests['checks']), 'exported_source_suites':len(source_tests['checks']),
            'packaged_suites':len(package_tests['all_packaged_suites']), 'font_files':0, 'personal_data_files':0,
            'helper_sha256':audit['helper_sha256'], 'assets':[{'name':f.name,'bytes':f.stat().st_size,'sha256':p.sha(f)} for f in assets]}
p.write_json(p.ROOT / 'dist/RELEASE_MANIFEST.json', manifest)
pathspec = p.BUILD / 'release-pathspec.bin'
pathspec.write_bytes(b'\0'.join(name.encode('utf-8') for name in export['names']) + b'\0')
p.write_json(p.ROOT / 'docs/release-status.json', dict(manifest,checked_at=datetime.now().isoformat(),
    phase='verified_ready_for_git',github_published=False,stage=str(stage),merge_skins_verified=True,installer_recognized=True,
    installer_install_clicked=False,source_zip_verified=True,live_state_modified=False))
print(json.dumps(manifest, ensure_ascii=True, indent=2))
print('PASS: release files, exact package, source ZIP and private-data exclusions verified; ready to stage only the whitelist.')
