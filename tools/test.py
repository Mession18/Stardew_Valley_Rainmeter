"""Run real regression entry points with isolated data; require process exit code zero."""
import argparse, json, subprocess, sys
from datetime import datetime
from pathlib import Path
import project as p

SUITES = [
    '--selftest-input-repair',
    '--selftest-module-scaling',
    '--selftest-compact-panels',
    '--selftest-unified-date', '--selftest-desktop-calendar', '--selftest-tasks15', '--selftest-tasks15-extra', '--selftest-calendar14',
    '--selftest-pomodoro', '--selftest-v4', '--selftest-v7',
    '--selftest-hotbar', '--selftest-catalog12', '--selftest-tracking'
]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--installed', action='store_true')
    parser.add_argument('--quick', action='store_true')
    parser.add_argument('--desktop', action='store_true', help='Also test isolated Rainmeter skins.')
    args = parser.parse_args()
    resources = p.runtime_skin() / '@Resources' if args.installed else p.BUILD / 'Resources'
    exe = resources / 'Tools/StardewUI.exe'
    if not exe.is_file():
        raise RuntimeError('Run Build.cmd first.')
    report = {'at': datetime.now().isoformat(), 'installed': args.installed, 'helper_sha256': p.sha(exe), 'checks': [], 'passed': False}
    if not args.installed:
        report['build_info_sha256'] = p.sha(p.BUILD / 'build-info.json')
    destination = (p.ROOT / 'docs' if args.installed else p.BUILD) / 'test-report.json'
    state = p.ROOT / 'data/desktop.json'
    before = state.read_bytes() if state.exists() else None
    try:
        for name in SUITES[:2] if args.quick else SUITES:
            result = subprocess.run([str(exe), name], timeout=60, creationflags=p.NO_WINDOW)
            report['checks'].append({'test': name, 'exit': result.returncode})
            print(name + ' EXIT=' + str(result.returncode), flush=True)
            if result.returncode:
                raise RuntimeError('Regression failed: ' + name + '; inspect helper.log and the latest fixture, do not deploy.')
        if not args.quick:
            where = p.ROOT / 'tests/results' / ('menu-' + datetime.now().strftime('%Y%m%d-%H%M%S'))
            where.mkdir(parents=True, exist_ok=True)
            runner = where / 'MenuLifecycle.exe'
            compiler = Path(r'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe')
            p.run([compiler, '/nologo', '/target:exe', '/platform:x64', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll', '/out:' + str(runner), p.ROOT / 'tests/integration/MenuLifecycle.cs'])
            p.run([runner, exe, where])
            report['checks'].append({'test': 'menu-lifecycle', 'exit': 0, 'directory': str(where)})
            service_args = [sys.executable, p.ROOT / 'tests/integration/service.py'] + (['--installed'] if args.installed else [])
            p.run(service_args, timeout=60)
            report['checks'].append({'test': 'background-service', 'exit': 0})
        if args.desktop:
            for script in ['hotbar.py', 'module_scaling.py', 'input_regression.py']:
                result = subprocess.run([sys.executable, p.ROOT / 'tests/integration' / script] + (['--installed'] if args.installed and script == 'module_scaling.py' else []), timeout=90, creationflags=p.NO_WINDOW, stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
                print(result.stdout.decode('utf-8', errors='replace'), flush=True)
                result.check_returncode()
                report['checks'].append({'test': script, 'exit': 0})
        report['real_data_byte_unchanged'] = before == (state.read_bytes() if state.exists() else None)
        if not report['real_data_byte_unchanged']:
            raise RuntimeError('Live task data changed during tests; inspect without restoring an old snapshot.')
        report['passed'] = True
    finally:
        p.write_json(destination, report)
    print('PASS: ' + str(len(report['checks'])) + ' regression suites; report=' + str(destination), flush=True)


if __name__ == '__main__':
    main()
