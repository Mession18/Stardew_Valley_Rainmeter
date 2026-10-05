"""Version the privacy-clean package/export and refresh only current release documentation."""
from pathlib import Path
import re
R=Path(__file__).resolve().parents[2]
f=R/'tools/package.py';s=f.read_text(encoding='utf-8');s=s.replace("VERSION='1.0.0'","VERSION=p.CONFIG['version']").replace('Version=1.0.0','Version=1.0.1').replace('Rainmeter 1.0.0','Rainmeter 1.0.1')
s=s.replace('Calendar and Agenda are independent: drag the title or outer border to reposition.','''All five modules are movable by default. Use the native Rainmeter context menu on
outer borders to lock/unlock movement and select proportional scale (50%-250%).
Calendar defaults to 150% of the compact calendar; other modules default to 100%.
Click Clock date / quest marker to toggle Calendar / Agenda. Tasks are edited
inside Agenda. Save or return from an embedded draft before changing Agenda scale.
Project-owned standalone dialogs have scale/lock controls on their titlebar menu.
System file/folder pickers remain native. Calendar and Agenda move independently.''')
s=s.replace('all personal data, and preserves @Resources/UserData.', 'all personal data, and preserves @Resources/UserData including module preferences.')
f.write_text(s,encoding='utf-8')
f=R/'tests/integration/package_install.py';s=f.read_text(encoding='utf-8').replace("package=p.ROOT/'dist/Stardew_Valley_Rainmeter-1.0.0.rmskin'","package=p.ROOT/('dist/Stardew_Valley_Rainmeter-'+p.CONFIG['version']+'.rmskin')")
s=s.replace("for name in ['--selftest-unified-date'", "for name in ['--selftest-module-scaling','--selftest-compact-panels','--selftest-unified-date'")
s=s.replace("assert (user/'data/desktop-widgets/view.tsv').exists()", "assert (user/'data/desktop-widgets/view.tsv').exists()\nscales=user/'data/module-scales.inc';assert scales.exists() and 'CalendarScale=1.5' in scales.read_text(encoding='utf-16')")
s=s.replace("before=file.read_bytes()", "before=file.read_bytes()\nold_scales=scales.read_text(encoding='utf-16').replace('ClockScale=1','ClockScale=1.25');scales.write_text(old_scales,encoding='utf-16')")
s=s.replace("assert before==file.read_bytes() and (custom/'keep.txt').read_text()=='fixture only'", "assert before==file.read_bytes() and (custom/'keep.txt').read_text()=='fixture only'\nassert scales.read_text(encoding='utf-16')==old_scales,'merge install reset module zoom'\nassert (T/'bootstrap-actions.txt').read_text().count('!Draggable')==5,'upgrade reset user movement locks'")
f.write_text(s,encoding='utf-8')
f=R/'tools/export_source.py';s=f.read_text(encoding='utf-8');a=s.index("README='''");b=s.index("\n\ndef main():",a)
s=s[:a]+"README=(p.ROOT/'README.md').read_text(encoding='utf-8')\n"+s[b:]
s=s.replace('1.0.0','1.0.1')
s=s.replace("'docs/CALENDAR.md']=(p.ROOT/'docs/CALENDAR.md').read_text(encoding='utf-8').replace('0.17.0','1.0.1').encode('utf-8')", "'docs/CALENDAR.md']=(p.ROOT/'docs/CALENDAR.md').read_text(encoding='utf-8').replace('0.17.0','1.0.1').encode('utf-8')")
# White-listed representative screenshots contain only isolated fixture tasks.
s=s.replace("location=Path((p.BUILD/'docs/latest-desktop-calendar-tests.txt').read_text(encoding='utf-8').strip())", "location=Path((p.BUILD/'docs/latest-desktop-calendar-tests.txt').read_text(encoding='utf-8').strip())")
f.write_text(s,encoding='utf-8')
print('1.0.1 package, clean-source exporter and font-free merge-install regression updated.')
