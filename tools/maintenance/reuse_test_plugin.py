from pathlib import Path
R=Path(__file__).resolve().parents[2];f=R/'tests/integration/input_regression.py';s=f.read_text(encoding='utf-8')
old="plugin='MessionInputProbe'+datetime.now().strftime('%H%M%S');dll=p.SETTINGS.parent/'Plugins'/(plugin+'.dll');shutil.copy2(R/'builds/native/MessionStardewDrop.dll',dll)"
new="""installed_plugin=p.SETTINGS.parent/'Plugins/MessionStardewDrop.dll'
if installed_plugin.exists() and p.sha(installed_plugin)==p.sha(R/'builds/native/MessionStardewDrop.dll'):
 plugin='MessionStardewDrop';dll=installed_plugin
else:
 plugin='MessionInputProbe'+datetime.now().strftime('%H%M%S');dll=p.SETTINGS.parent/'Plugins'/(plugin+'.dll');shutil.copy2(R/'builds/native/MessionStardewDrop.dll',dll)"""
assert old in s;s=s.replace(old,new);f.write_text(s,encoding='utf-8')
print('Reuse the installed native bridge only when its checksum matches the candidate exactly.')
