from pathlib import Path
R=Path(__file__).resolve().parents[2]
f=R/'tests/source/DesktopCalendarTests.cs';s=f.read_text(encoding='utf-8')
old='menu.Closing += (s, e) => File.AppendAllText(Path.Combine(folder, "menu-trace.txt"), "Closing="'
new='menu.Closing += (s, e) => File.AppendAllText(Path.Combine(folder, "menu-trace.txt"), Environment.StackTrace + "\\nClosing="'
assert old in s;s=s.replace(old,new);f.write_text(s,encoding='utf-8')
