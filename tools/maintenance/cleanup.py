"""Archive obsolete project material, verify the archive, then remove unchanged originals.
Default is a dry-run plan. Live data, current sources and accepted visual assets are protected.
"""
from pathlib import Path
from datetime import datetime
import argparse, hashlib, json, os, shutil, sys, zipfile
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from concurrent.futures import ThreadPoolExecutor
import project as p
RUNTIME = p.runtime_skin()


def collect_tree(path):
    if path.is_symlink() or path.is_junction():
        raise RuntimeError('Do not clean linked directories: ' + str(path))
    if path.is_file():
        return [path]
    found = []
    if not path.exists():
        return found
    for root, dirs, files in os.walk(path, followlinks=False):
        for name in dirs:
            child = Path(root) / name
            if child.is_symlink() or child.is_junction():
                raise RuntimeError('Linked directory in cleanup scope: ' + str(child))
        found.extend(Path(root) / name for name in files if not (Path(root) / name).is_symlink())
    return found


def plan():
    chosen = {}
    def add(path, scope='project'):
        root = p.ROOT if scope == 'project' else RUNTIME
        for file in collect_tree(path):
            relative = file.relative_to(root).as_posix()
            if scope == 'project' and (relative.startswith('data/') or relative.startswith('src/Helper/')):
                raise RuntimeError('Protected user data or current source selected.')
            chosen[str(file)] = {'scope': scope, 'relative': relative, 'bytes': file.stat().st_size, 'sha256': p.sha(file)}
    keep_tools = {'build.py', 'deploy.py', 'project.py', 'test.py', 'validate.py', 'capture-window.ps1', 'ui_probe.py', 'assets', 'formatter', 'maintenance', 'native.py', '__pycache__'}
    for child in (p.ROOT / 'tools').iterdir():
        if child.name not in keep_tools:
            add(child)
    for child in (p.ROOT / 'tools/maintenance').iterdir():
        if child.name not in {'cleanup.py', 'check.py', '__pycache__'}:
            add(child)
    for child in (p.ROOT / 'tests').iterdir():
        if child.name not in {'source', 'integration', 'results'}:
            add(child)
    # Old per-version builds are historical snapshots. Current candidate is never selected.
    for child in (p.ROOT / 'builds').iterdir():
        if child.name not in {'current', 'artwork-check'}:
            add(child)
    release = json.loads((p.ROOT / 'docs/current-release.json').read_text(encoding='utf-8'))
    preserve = {Path(release['backup']).resolve()}
    snapshots = sorted((p.ROOT / 'backups').glob('pre-refactor-*.zip'))
    if snapshots:
        preserve.add(snapshots[-1].resolve())
    previous = sorted((p.ROOT / 'backups').glob('tasks15-release-*'))
    if previous:
        preserve.add(previous[-1].resolve())
    for child in (p.ROOT / 'backups').iterdir():
        if child.resolve() not in preserve:
            add(child)
    for name in ['local-type', 'pixel-font', 'typeface-v5', 'icon-source']:
        add(p.ROOT / 'assets' / name)
    for child in (p.ROOT / 'previews').iterdir():
        if child.name != 'current':add(child)
    keep_docs = {'ARCHITECTURE.md','DEVELOPMENT.md','TESTS.md','TASKS.md','current-release.json','test-report.json','cleanup-plan.json','cleanup-report.json','artwork-rebuild.json','refactor16-plan.json','refactor16-assets.json','refactor16-runtime-baseline.json','project16-inventory.json','post-cleanup-check.json'}
    for child in (p.ROOT / 'docs').iterdir():
        if child.name not in keep_docs:add(child)
    assets = json.loads((p.ROOT / 'docs/refactor16-assets.json').read_text(encoding='utf-8'))
    for record in assets['legacy_candidates']:
        file = p.ROOT / record['path']
        if not file.resolve().is_relative_to((p.SOURCE / '@Resources/Images').resolve()):
            raise RuntimeError('Invalid retired-image path.')
        if file.exists() and p.sha(file) == record['sha256']:
            add(file)
            mirror = RUNTIME / file.relative_to(p.SOURCE)
            if mirror.exists() and p.sha(mirror) == record['sha256']:
                add(mirror, 'runtime')
    for root, scope in [(p.SOURCE, 'project'), (RUNTIME, 'runtime')]:
        add(root / '@Resources/Fonts/fusion-pixel-12px-proportional-zh_hans.ttf', scope)
        add(root / '@Resources/Fonts/LICENSES', scope)
        # The replaced-font license is archived before installing the active font's license.
        add(root / '@Resources/Fonts/OFL.txt', scope)
    return chosen, preserve


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--apply', action='store_true')
    parser.add_argument('--use-plan', action='store_true', help='Use the already-reviewed plan; every file is still checksum-verified before archiving and deletion.')
    args = parser.parse_args()
    release = json.loads((p.ROOT / 'docs/current-release.json').read_text(encoding='utf-8'))
    installed = RUNTIME / '@Resources/Tools/StardewUI.exe'
    if not release['deployed'] or p.sha(installed) != release['helper_sha256']:
        raise RuntimeError('Cleanup requires the verified current release to be installed first.')
    if args.use_plan:
        saved = json.loads((p.ROOT / 'docs/cleanup-plan.json').read_text(encoding='utf-8'))
        chosen = saved['entries']; preserved = {Path(x) for x in saved['preserved_backups']}
        checked_dirs = set()
        for path, record in chosen.items():
            if record['scope'] not in ['project', 'runtime']:raise RuntimeError('Invalid plan scope.')
            root = p.ROOT if record['scope'] == 'project' else RUNTIME
            relative = Path(record['relative'])
            if relative.is_absolute() or '..' in relative.parts or str(root / relative) != path:raise RuntimeError('Invalid saved path.')
            if record['scope'] == 'project' and relative.parts[0] in ['data', 'archive']:raise RuntimeError('Protected data selected.')
            if record['scope'] == 'project' and relative.as_posix().startswith('src/Helper/'):raise RuntimeError('Current source selected.')
            parent = Path(path).parent
            while parent != root:
                if parent in checked_dirs:break
                if parent.is_symlink() or parent.is_junction():raise RuntimeError('Linked parent in saved plan.')
                checked_dirs.add(parent);parent=parent.parent
            if Path(path).is_symlink():raise RuntimeError('Linked file in saved plan.')
    else:
        chosen, preserved = plan()
    result = {'at': datetime.now().isoformat(), 'planned_files': len(chosen), 'planned_bytes': sum(v['bytes'] for v in chosen.values()), 'preserved_backups': [str(x) for x in preserved], 'entries': chosen}
    p.write_json(p.ROOT / 'docs/cleanup-plan.json', result)
    print('PLAN: ' + str(len(chosen)) + ' obsolete files, ' + str(round(result['planned_bytes'] / 1048576, 1)) + ' MiB; data/current source excluded.', flush=True)
    if not args.apply:return
    stamp = datetime.now().strftime('%Y%m%d-%H%M%S')
    archive = p.ROOT / 'archive' / ('history-before-0.16-' + stamp + '.zip')
    archive.parent.mkdir(exist_ok=True)
    pending = archive.with_suffix('.zip.pending')
    def read_verified(item):
        path, record = item;content = Path(path).read_bytes()
        if hashlib.sha256(content).hexdigest() != record['sha256']:raise RuntimeError('File changed before archive: '+path)
        return record['scope']+'/'+record['relative'],content
    with ThreadPoolExecutor(max_workers=8) as pool:
        with zipfile.ZipFile(pending, 'w', zipfile.ZIP_DEFLATED, compresslevel=3, allowZip64=True) as z:
            for number, (name, content) in enumerate(pool.map(read_verified, chosen.items(), buffersize=32), 1):
                z.writestr(name, content)
                if number % 15000 == 0:print('ARCHIVED ' + str(number), flush=True)
            z.writestr('MANIFEST.json', json.dumps(result, ensure_ascii=False, indent=2))
    with zipfile.ZipFile(pending) as z:
        for record in chosen.values():
            content = z.read(record['scope'] + '/' + record['relative'])
            if hashlib.sha256(content).hexdigest() != record['sha256']:
                raise RuntimeError('Archive verification failed: ' + record['relative'])
    pending.replace(archive)
    print('Archive verified. Removing only files still matching recorded checksums.', flush=True)
    removed = 0; retained_changed = []; parents = set()
    def remove_verified(item):
        path, record = item;file=Path(path)
        if not file.exists():return path,record,False
        if p.sha(file)!=record['sha256']:return path,record,None
        try:file.unlink()
        except OSError:return path,record,None
        return path,record,True
    with ThreadPoolExecutor(max_workers=8) as pool:
        for number,(path,record,done) in enumerate(pool.map(remove_verified, chosen.items(), buffersize=32),1):
            if done is None:retained_changed.append(path);continue
            if not done:continue
            removed+=1;stop=p.ROOT if record['scope']=='project' else RUNTIME;parent=Path(path).parent
            while parent!=stop:
                if parent in parents:break
                parents.add(parent);parent=parent.parent
            if number%15000==0:print('REMOVED '+str(removed),flush=True)
    for folder in sorted(parents, key=lambda f: len(f.parts), reverse=True):
        try:folder.rmdir()
        except OSError:pass
    # These are generated, disposable caches. No source/test data is selected.
    generated = [p.ROOT / 'tools/__pycache__', p.ROOT / 'tools/formatter/bin', p.ROOT / 'tools/formatter/obj', p.ROOT / 'builds/artwork-check']
    cache_count = 0; cache_bytes = 0
    for folder in generated:
        contents = collect_tree(folder)
        for file in contents:
            cache_count += 1;cache_bytes += file.stat().st_size;file.unlink()
        if folder.exists():
            for root, dirs, files in os.walk(folder, topdown=False):
                try:Path(root).rmdir()
                except OSError:pass
    for root in [p.SOURCE, RUNTIME]:
        destination = root / '@Resources/Fonts/OFL.txt'
        destination.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(p.ROOT / 'assets/fonts/OFL.txt', destination)
    manifest = p.resource_manifest()
    manifest['resources'] = [x for x in manifest['resources'] if not x.startswith('Fonts/') or x in ['Fonts/KNMaiyuan-Regular.ttf', 'Fonts/OFL.txt']]
    p.write_json(p.ROOT / 'config/runtime-assets.json', manifest)
    summary = {k: v for k, v in result.items() if k != 'entries'}
    summary.update(archived_file_count=len(chosen), removed_archived_originals=removed, retained_changed=retained_changed, archive=str(archive), archive_bytes=archive.stat().st_size, deleted_cache_files=cache_count, deleted_cache_bytes=cache_bytes, reclaimed_bytes=result['planned_bytes']+cache_bytes-archive.stat().st_size, completed=True)
    p.write_json(p.ROOT / 'docs/cleanup-report.json', summary)
    print(json.dumps(summary, ensure_ascii=True, indent=2), flush=True)


if __name__ == '__main__':main()
