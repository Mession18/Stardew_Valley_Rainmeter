"""Verify cleanup, current build and protected live resources without changing user state."""
from pathlib import Path
from datetime import datetime
from collections import defaultdict
import json, os, sys
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import project as p


def main():
    baseline = json.loads((p.ROOT / 'docs/refactor16-runtime-baseline.json').read_text(encoding='utf-8'))
    cleanup = json.loads((p.ROOT / 'docs/cleanup-report.json').read_text(encoding='utf-8'))
    release = json.loads((p.ROOT / 'docs/current-release.json').read_text(encoding='utf-8'))
    installed_tests = json.loads((p.ROOT / 'docs/test-report.json').read_text(encoding='utf-8'))
    skin = p.runtime_skin()
    installed = skin / '@Resources/Tools/StardewUI.exe'
    hashes = [p.sha(x) for x in [installed, p.SOURCE / '@Resources/Tools/StardewUI.exe', p.BUILD / 'Resources/Tools/StardewUI.exe']]
    if len(set(hashes)) != 1:raise RuntimeError('Current/source/installed helper mismatch.')
    if not installed_tests['passed'] or installed_tests['helper_sha256'] != hashes[0]:raise RuntimeError('Installed regression report does not match.')
    checked = 0
    resources = ['Clock/Clock.ini','Hotbar/Hotbar.ini','Vitals/Vitals.ini','@Resources/Clock.lua','@Resources/Hotbar.lua','@Resources/Theme.inc','@Resources/Fonts/KNMaiyuan-Regular.ttf','@Resources/Tools/MessionStardewDrop.dll']
    resources += [x.relative_to(skin).as_posix() for base in ['Images','IconLibrary'] for x in (skin/'@Resources'/base).rglob('*') if x.is_file()]
    for name in resources:
        file = skin / name
        if p.sha(file) != baseline['files'][str(file.relative_to(skin))]:raise RuntimeError('Accepted resource changed: '+name)
        checked += 1
    old = p.read_ini(Path(release['backup']) / 'Rainmeter.ini');now = p.read_ini(p.SETTINGS)
    for module in p.MODULES:
        for field in ['WindowX','WindowY','AnchorX','AnchorY']:
            if old.get('StardewUI\\'+module,field,fallback='') != now.get('StardewUI\\'+module,field,fallback=''):raise RuntimeError('Position differs: '+module+'/'+field)
    state = json.loads((p.ROOT / 'data/desktop.json').read_text(encoding='utf-8-sig'))
    previous = json.loads((Path(release['backup']) / 'desktop.json').read_text(encoding='utf-8-sig'))
    slot_data_preserved = all(state.get(k)==previous.get(k) for k in ['slots','extraSlots','hotbarPage'])
    if not slot_data_preserved:raise RuntimeError('Entry/page data changed since release; inspect user edits rather than restore old data.')
    assert len(state['slots'])==12 and len(state['extraSlots'])==24
    assert not (p.ROOT/'tools/desktop').exists()
    assert not list((p.ROOT/'tools').glob('build_v*.py'))
    assert cleanup['completed'] and Path(cleanup['archive']).is_file()
    sizes=defaultdict(lambda:[0,0])
    for root,dirs,files in os.walk(p.ROOT,followlinks=False):
        dirs[:]=[d for d in dirs if not (Path(root)/d).is_symlink() and not (Path(root)/d).is_junction()]
        for name in files:
            file=Path(root)/name;key=file.relative_to(p.ROOT).parts[0];sizes[key][0]+=1;sizes[key][1]+=file.stat().st_size
    report={'at':datetime.now().isoformat(),'version':p.CONFIG['version'],'verified':True,'helper_hash_matches':True,'helper_sha256':hashes[0],'protected_runtime_resources_unchanged':checked,'positions_preserved':True,'hotbar_data_preserved':slot_data_preserved,'task_state_unchanged_since_deploy':state==previous,'task_count':len(state['tasks']),'series_count':len(state.get('series',[])),'entry_count':sum(x is not None for x in state['slots']+state['extraSlots']),'current_source_files':len(p.CONFIG['production_sources']),'test_source_files':len(p.CONFIG['test_sources']),'installed_suite_count':len(installed_tests['checks']),'obsolete_tool_chain_removed':True,'cleanup':cleanup,'directory_sizes':dict(sizes)}
    p.write_json(p.ROOT/'docs/post-cleanup-check.json',report)
    print(json.dumps({k:v for k,v in report.items() if k not in ['cleanup','directory_sizes']},ensure_ascii=True,indent=2))
    print('FINAL CHECK PASSED. See docs/post-cleanup-check.json.')


if __name__=='__main__':main()
