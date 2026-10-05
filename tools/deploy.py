"""Deploy a verified current build; never run historical migration scripts or replace task JSON."""
from pathlib import Path
from datetime import datetime
import argparse, json, os, shutil, subprocess, sys, time
import project as p


def helper_processes(exe):
    path = str(exe).replace("'", "''")
    cmd = "@(Get-CimInstance Win32_Process | Where-Object {$_.Name -eq 'StardewUI.exe' -and $_.ExecutablePath -eq '" + path + "'} | Select-Object ProcessId,CommandLine) | ConvertTo-Json -Compress"
    raw = subprocess.check_output(['powershell.exe', '-NoProfile', '-Command', cmd], text=True, creationflags=p.NO_WINDOW).strip()
    if not raw:
        return []
    data = json.loads(raw)
    return data if isinstance(data, list) else [data]


def replace_file(source, target):
    target.parent.mkdir(parents=True, exist_ok=True)
    if target.exists() and p.sha(source) == p.sha(target):
        return False
    pending = target.with_name(target.name + '.deploy-pending')
    shutil.copy2(source, pending)
    if p.sha(source) != p.sha(pending):
        raise RuntimeError('Copy checksum mismatch: ' + str(target))
    os.replace(pending, target)
    return True


def restore():
    state = json.loads(p.STATE.read_text(encoding='utf-8'))
    for module in p.MODULES:
        p.bang('!DeactivateConfig', 'StardewUI\\' + module)
    for item in state['original_samples']:
        p.bang('!ActivateConfig', item['config'], item['file'])
    print('Skin display restored to the original samples. Task data and project files retained.')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--restore', action='store_true')
    parser.add_argument('--no-build', action='store_true')
    parser.add_argument('--helper-only', action='store_true')
    parser.add_argument('--reset-layout', action='store_true')
    args = parser.parse_args()
    if args.restore:
        restore(); return
    if not args.no_build:
        p.run([sys.executable, p.ROOT / 'tools/build.py'], timeout=90)
        p.run([sys.executable, p.ROOT / 'tools/test.py'], timeout=300)
    import validate
    validate.validate_source()
    candidate = p.BUILD / 'Resources/Tools/StardewUI.exe'
    report = json.loads((p.BUILD / 'test-report.json').read_text(encoding='utf-8'))
    if not report.get('passed') or report['helper_sha256'] != p.sha(candidate):
        raise RuntimeError('This exact build has not passed tests. Run Test.cmd before deploying.')
    skin = p.runtime_skin(); existed = skin.exists()
    if existed and not (skin / '.stardewui-owner.json').is_file():
        raise RuntimeError('Refusing to overwrite an unmanaged skin.')
    target = skin / '@Resources/Tools/StardewUI.exe'
    if existed and any('--service' not in (item.get('CommandLine') or '') for item in helper_processes(target)):
        raise RuntimeError('Save and close open StardewUI editors/pickers first. Nothing replaced.')
    native = p.BUILD / 'Resources/Tools/MessionStardewDrop.dll'
    native_installed = p.SETTINGS.parent / 'Plugins/MessionStardewDrop.dll'
    if native_installed.exists() and p.sha(native) != p.sha(native_installed):
        raise RuntimeError('Native plugin change requires a separate normal Rainmeter restart; this helper-only release does not replace it.')
    stamp = datetime.now().strftime('%Y%m%d-%H%M%S')
    backup = p.ROOT / 'backups' / ('release-' + p.CONFIG['version'] + '-' + stamp)
    backup.mkdir(parents=True)
    if target.exists():shutil.copy2(target, backup / 'StardewUI.exe')
    shutil.copy2(p.SETTINGS, backup / 'Rainmeter.ini')
    if not args.helper_only:
        for module in p.MODULES:
            old_ini = skin / module / (module + '.ini')
            if old_ini.exists():
                saved = backup / module / (module + '.ini')
                saved.parent.mkdir(parents=True, exist_ok=True)
                shutil.copy2(old_ini, saved)
        old_lua = skin / '@Resources/DesktopCalendar.lua'
        if old_lua.exists(): shutil.copy2(old_lua, backup / 'DesktopCalendar.lua')
    weather = (p.ROOT / 'data/weather-settings.json').read_bytes()
    settings = p.SETTINGS.read_bytes()
    stopped = False; replaced = False
    try:
        if target.exists():
            p.run([target, '--stop-service'], timeout=10); stopped = True
            for attempt in range(30):
                if not helper_processes(target):break
                time.sleep(.2)
            else:raise RuntimeError('Helper remains active; executable not replaced.')
        state_before = (p.ROOT / 'data/desktop.json').read_bytes()
        (backup / 'desktop.json').write_bytes(state_before)
        if not args.helper_only or not existed:
            for name in p.resource_manifest()['resources']:
                replace_file(p.SOURCE / '@Resources' / name, skin / '@Resources' / name)
            for module in p.MODULES:
                replace_file(p.SOURCE / module / (module + '.ini'), skin / module / (module + '.ini'))
            if not native_installed.exists():replace_file(native, native_installed)
            replace_file(native, skin / '@Resources/Tools/MessionStardewDrop.dll')
            inc = skin / '@Resources/Project.inc'
            import re
            text = inc.read_text(encoding='utf-16')
            for key, value in [('ProjectRoot', p.ROOT), ('DataPath', p.ROOT / 'data')]:
                text = re.sub(r'(?m)^' + key + '=.*$', lambda m, k=key, v=value: k + '=' + str(v) + '\\', text)
            inc.write_text(text, encoding='utf-16')
        replace_file(candidate, target); replaced = True
        (target.parent / 'project.txt').write_text(str(p.ROOT), encoding='utf-8')
        replace_file(candidate, p.SOURCE / '@Resources/Tools/StardewUI.exe')
        p.write_json(skin / '.stardewui-owner.json', {'project': str(p.ROOT)})
        if state_before != (p.ROOT / 'data/desktop.json').read_bytes():
            raise RuntimeError('Concurrent task changes detected. Never restore an old data snapshot over them.')
    except Exception:
        if replaced and (backup / 'StardewUI.exe').exists():
            replace_file(backup / 'StardewUI.exe', target)
        raise
    finally:
        if stopped or replaced:subprocess.Popen([str(target), '--service'], creationflags=p.NO_WINDOW)
    if not args.helper_only:
        p.run([target, '--module-init'], timeout=10)
        p.run([target, '--desktop-init'], timeout=30)
        p.bang('!RefreshApp')
        time.sleep(.4)
        for module in p.MODULES:
            p.bang('!ActivateConfig', 'StardewUI\\' + module, module + '.ini')
            p.bang('!Refresh', 'StardewUI\\' + module)
        p.run([target, '--module-movement-defaults'], timeout=30)
    if args.reset_layout or not existed:
        for module, pos in {'Clock': ('24R', '24', '100%', '0%'), 'Hotbar': ('50%', '39B', '50%', '100%'), 'Vitals': ('24R', '228B', '100%', '100%')}.items():
            p.bang('!SetWindowPosition', *pos, 'StardewUI\\' + module)
    time.sleep(1.2)
    if not helper_processes(target):raise RuntimeError('Service did not return; inspect logs.')
    if weather != (p.ROOT / 'data/weather-settings.json').read_bytes():raise RuntimeError('Weather settings changed concurrently; inspect.')
    if args.helper_only and settings != p.SETTINGS.read_bytes():raise RuntimeError('Layout settings changed concurrently; inspect.')
    state = json.loads(p.STATE.read_text(encoding='utf-8'))
    state.update(last_deployed=datetime.now().isoformat(), last_backup=str(backup), release_version=p.CONFIG['version'], skin_path=str(skin), host=os.environ.get('COMPUTERNAME', ''))
    p.write_json(p.STATE, state)
    p.write_json(p.ROOT / 'docs/current-release.json', {'at': datetime.now().isoformat(), 'version': p.CONFIG['version'], 'state_schema': 6, 'deployed': True, 'helper_sha256': p.sha(target), 'backup': str(backup), 'helper_only': args.helper_only, 'tests': report, 'user_data_not_overwritten': True, 'service_running': True})
    print('DEPLOYED ' + p.CONFIG['version'] + ': verified helper; existing tasks, recurring rules, icons and layout retained.')


if __name__ == '__main__':
    main()
