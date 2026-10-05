"""Compile the native hotbar plugin into builds/native. Does not install or restart anything."""
from pathlib import Path
import os, subprocess
import project as p


def main():
    candidates = sorted(Path(os.environ.get('ProgramFiles', r'C:\Program Files')).glob('Microsoft Visual Studio/*/*/VC/Auxiliary/Build/vcvars64.bat'))
    if not candidates:
        raise RuntimeError('Visual C++ build tools not found.')
    folder = p.ROOT / 'builds/native'
    folder.mkdir(parents=True, exist_ok=True)
    source = p.ROOT / p.CONFIG['native_source']
    output = folder / 'MessionStardewDrop.dll'
    command = folder / 'build.cmd'
    command.write_text('@echo off\ncall "' + str(candidates[-1]) + '" >nul\nif errorlevel 1 exit /b 1\ncl /nologo /LD /O2 /MT /EHsc /utf-8 "' + str(source) + '" /link /OUT:"' + str(output) + '" ole32.lib shell32.lib user32.lib uuid.lib comctl32.lib\nexit /b %errorlevel%\n', encoding='utf-8')
    result = subprocess.run(['cmd.exe', '/d', '/c', str(command)], cwd=folder, timeout=60, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, creationflags=p.NO_WINDOW)
    (folder / 'compiler.log').write_bytes(result.stdout)
    if result.returncode:
        raise RuntimeError('Native build failed; inspect builds/native/compiler.log.')
    p.write_json(folder / 'build-info.json', {'source_sha256': p.sha(source), 'binary_sha256': p.sha(output), 'installed': False})
    print('BUILT: ' + str(output))
    print('Not installed. The pinned plugin must only be replaced after a normal Rainmeter exit.')


if __name__ == '__main__':
    main()
