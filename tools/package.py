"""Build a privacy-clean x64 RMSKIN using the official Rainmeter 16-byte footer."""
from pathlib import Path
import json, shutil, struct, zipfile
import project as p

VERSION=p.CONFIG['version']
FONT_SUFFIXES={'.ttf','.otf','.woff','.woff2','.ttc','.fnt'}
PORTABLE_INC='[Variables]\r\nProjectRoot=#@#UserData\\\r\nDataPath=#@#UserData\\data\\\r\nClockPixel=4\r\n'
SETUP=f'''[Rainmeter]
Update=-1
SkinWidth=1
SkinHeight=1
BackgroundMode=1
DefaultDraggable=0
OnRefreshAction=["#@#Tools\\StardewUI.exe" "--package-init" "#PROGRAMPATH#Rainmeter.exe"]

[Metadata]
Name=StardewUI / Setup
Author=Mession18
Version={VERSION}
Information=Initialize this skin's local data, then load the five desktop modules.

[Pixel]
Meter=Image
W=1
H=1
SolidColor=0,0,0,1
'''
NOTES=f'''Stardew Valley Rainmeter {VERSION} (64-bit)

Install Rainmeter 4.5 or later (64-bit), then double-click the .rmskin and click Install.
Keep "Load included skins" enabled. Setup initializes local data and loads Clock,
Hotbar, Vitals, Calendar and Agenda. No Python, compiler or game installation is
required to run the package. No keyboard shortcuts or Windows startup changes.

All five modules are movable by default. Use the native Rainmeter context menu on
outer borders to lock/unlock movement and select proportional scale (50%-250%).
Calendar defaults to 150% of the compact calendar; other modules default to 100%.
Click Clock date / quest marker to toggle Calendar / Agenda. Tasks are edited
in an independent parchment window with proportional scale controls.
Project-owned standalone dialogs have scale/lock controls on their titlebar menu.
System file/folder pickers remain native. Calendar and Agenda move independently.
Date picker: solar/lunar selection is inside the popup. Holiday names are not an
annual official vacation/make-up-work schedule. Task timing and calendar data stay
local; this package does not synchronize with Google Calendar.

For an upgrade, save/close task editors, exit Rainmeter and wait five seconds for
its task service to stop before installing. The package uses MergeSkins=1, excludes
all personal data, and preserves @Resources/UserData including module preferences. Back up UserData yourself.
Do not delete @Resources/UserData unless intentionally deleting personal records.

Fonts are not bundled. The helper uses an installed KN Maiyuan face when available,
otherwise Windows' Chinese UI font. Clock/date artwork is pre-rendered and retained.
Game-derived icon/UI images remain the property of the original rights holders;
this is an unofficial fan project, not a claim of ownership or endorsement.
'''
def main():
    candidate=p.BUILD/'Resources/Tools/StardewUI.exe'
    report=json.loads((p.BUILD/'test-report.json').read_text(encoding='utf-8'))
    info=json.loads((p.BUILD/'build-info.json').read_text(encoding='utf-8'))
    assert p.CONFIG['version']==VERSION and report.get('passed') and len(report['checks'])>=15
    assert report['helper_sha256']==p.sha(candidate)==info['helper_sha256']
    assert report['build_info_sha256']==p.sha(p.BUILD/'build-info.json'),'Build changed since tests'
    assert p.sha(p.BUILD/'Resources/Tools/MessionStardewDrop.dll')==info['native_sha256']
    assert all(p.sha(p.ROOT/name)==sha for name,sha in info['sources'].items()),'Source changed since tested build'
    dist=p.ROOT/'dist';dist.mkdir(exist_ok=True)
    package=dist/('Stardew_Valley_Rainmeter-'+VERSION+'.rmskin')
    entries={}
    for name in p.resource_manifest()['resources']:
        path=p.SOURCE/'@Resources'/name
        if path.suffix.lower() in FONT_SUFFIXES or name.startswith('Fonts/') or name in ('Project.inc','Tools/project.txt'):
            continue
        entries['Skins/StardewUI/@Resources/'+name]=path.read_bytes()
    for module in p.MODULES:
        entries['Skins/StardewUI/'+module+'/'+module+'.ini']=(p.SOURCE/module/(module+'.ini')).read_bytes()
    entries['Skins/StardewUI/@Resources/Tools/StardewUI.exe']=candidate.read_bytes()
    dll=p.BUILD/'Resources/Tools/MessionStardewDrop.dll'
    entries['Skins/StardewUI/@Resources/Tools/MessionStardewDrop.dll']=dll.read_bytes()
    entries['Plugins/64bit/MessionStardewDrop.dll']=dll.read_bytes()
    entries['Skins/StardewUI/@Resources/Tools/project.txt']=b'@skin-data\n'
    entries['Skins/StardewUI/@Resources/Project.inc']=PORTABLE_INC.encode('utf-16')
    entries['Skins/StardewUI/Setup/Setup.ini']=SETUP.encode('utf-16')
    entries['Skins/StardewUI/README.txt']=NOTES.encode('utf-8')
    metadata='[rmskin]\r\nName=Stardew Valley Rainmeter (64-bit)\r\nAuthor=Mession18\r\nVersion='+VERSION+'\r\nLoadType=Skin\r\nLoad=StardewUI\\Setup\\Setup.ini\r\nMinimumRainmeter=4.5\r\nMinimumWindows=10.0\r\nMergeSkins=1\r\n'
    entries['RMSKIN.ini']=metadata.encode('utf-16')
    private=[str(p.ROOT),str(Path.home()),str(p.runtime_skin())]
    for name,data in entries.items():
        assert Path(name).suffix.lower() not in FONT_SUFFIXES
        assert not any(x in name.lower() for x in ('/userdata/','desktop.json','weather-settings.json','.stardewui-owner','/.git/'))
        for text in private:
            assert text.encode('utf-8') not in data and text.encode('utf-16-le') not in data, 'Private path: '+name
    pending=package.with_suffix('.rmskin.pending')
    with zipfile.ZipFile(pending,'w',zipfile.ZIP_DEFLATED,compresslevel=9) as z:
        for name,data in sorted(entries.items()):
            zi=zipfile.ZipInfo(name,(2026,10,4,0,0,0));zi.compress_type=zipfile.ZIP_DEFLATED;z.writestr(zi,data)
    size=pending.stat().st_size
    with pending.open('ab') as f:f.write(struct.pack('<qB7s',size,0,b'RMSKIN\0'))
    with zipfile.ZipFile(pending) as z:
        assert z.testzip() is None and len(z.namelist())==len(entries)
    pending.replace(package)
    audit={'version':VERSION,'files':len(entries),'bytes':package.stat().st_size,'sha256':p.sha(package),'helper_sha256':p.sha(candidate),'native_sha256':p.sha(dll),'footer_checked':True,'font_files':0,'personal_task_files':0,'absolute_profile_paths':0,'modules':list(p.MODULES),'merge_preserves_user_data':True}
    p.write_json(dist/'package-audit.json',audit)
    (dist/'INSTALL.txt').write_text(NOTES,encoding='utf-8')
    print(json.dumps(audit,indent=2));print('PACKAGE='+str(package))
if __name__=='__main__':main()
