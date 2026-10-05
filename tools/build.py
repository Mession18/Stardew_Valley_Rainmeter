"""Build the current helper in isolation. No historical migrations or live-data writes."""
import argparse, os, shutil, subprocess, time
from pathlib import Path
from datetime import datetime
import project as p


def copy_changed(source, destination):
    destination.parent.mkdir(parents=True, exist_ok=True)
    if not destination.exists() or p.sha(source) != p.sha(destination):
        shutil.copy2(source, destination)


def compile_helper():
    output = p.BUILD / 'Resources/Tools'
    output.mkdir(parents=True, exist_ok=True)
    sources = [p.ROOT / s for key in ['production_sources', 'test_sources', 'vendor_sources'] for s in p.CONFIG[key]]
    if len(sources) != len(set(sources)) or any(not s.is_file() for s in sources):
        raise RuntimeError('Build manifest has duplicate or missing source files.')
    compilers = sorted(Path(os.environ.get('ProgramFiles', r'C:\Program Files')).glob('Microsoft Visual Studio/*/*/MSBuild/Current/Bin/Roslyn/csc.exe'))
    if not compilers:
        raise RuntimeError('Roslyn compiler not found. Use Deploy.cmd --no-build for the already-tested local build.')
    destination = output / 'StardewUI.exe'
    pending = output / 'StardewUI.build-pending.exe'
    args = [compilers[-1], '/nologo', '/utf8output', '/optimize+', '/deterministic+', '/target:winexe', '/main:Program', '/platform:x64', '/codepage:65001', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll', '/r:System.Web.Extensions.dll', '/out:' + str(pending), *sources]
    result = subprocess.run([str(x) for x in args], timeout=60, creationflags=p.NO_WINDOW, stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    diagnostic = result.stdout.decode('utf-8', errors='replace')
    (p.BUILD / 'compiler.log').write_text(diagnostic, encoding='utf-8')
    if diagnostic:
        print(diagnostic.encode('ascii',errors='backslashreplace').decode('ascii'), flush=True)
    if result.returncode:
        raise RuntimeError('Compiler failed; details: ' + str(p.BUILD / 'compiler.log'))
    os.replace(pending, destination)
    (output / 'project.txt').write_text(str(p.BUILD), encoding='utf-8')
    # The native input bridge is unchanged; do not regenerate or reload its pinned DLL.
    native = p.SOURCE / '@Resources/Tools/MessionStardewDrop.dll'
    copy_changed(native, output / native.name)
    verified = sources + [p.ROOT / p.CONFIG['native_source'], p.ROOT / 'config/build.json', p.ROOT / 'config/runtime-assets.json']
    verified += [p.SOURCE / module / (module + '.ini') for module in p.MODULES]
    verified += [p.SOURCE / '@Resources' / name for name in p.resource_manifest()['resources']]
    p.write_json(p.BUILD / 'build-info.json', {'built_at': datetime.now().isoformat(), 'version': p.CONFIG['version'], 'helper_sha256': p.sha(destination), 'native_sha256': p.sha(native), 'sources': {str(s.relative_to(p.ROOT)): p.sha(s) for s in verified}})
    return destination


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--validate-only', action='store_true')
    args = parser.parse_args()
    import validate
    validate.validate_source()
    if args.validate_only:
        return
    for directory in ['docs', 'tests', 'logs']:
        (p.BUILD / directory).mkdir(parents=True, exist_ok=True)
    for name in p.resource_manifest()['resources']:
        copy_changed(p.SOURCE / '@Resources' / name, p.BUILD / 'Resources' / name)
    exe = compile_helper()
    print('BUILT: ' + str(exe))
    print('Current sources only; installed skin, user data and desktop layout were not changed.')


if __name__ == '__main__':
    main()
