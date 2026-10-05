"""Wire portable startup and explicit 1.0.0 metadata without altering saved user state."""
from pathlib import Path
import json
R=Path(__file__).resolve().parents[2]
def replace(path,old,new):
 p=R/path;s=p.read_text(encoding='utf-8');assert s.count(old)==1,(path,old[:80]);p.write_text(s.replace(old,new),encoding='utf-8')
replace('src/Helper/Program.cs','string root = File.ReadAllText(config, Encoding.UTF8).Trim();','string root = RuntimeBootstrap.ResolveRoot(config);')
replace('src/Helper/Program.cs','            if (TestCommands.Run(args))','            if (args[0] == "--package-init")\n            {\n                if (args.Length != 2) throw new ArgumentException("缺少Rainmeter路径。");\n                RuntimeBootstrap.InitializePackage(args[1]);\n                return 0;\n            }\n            if (TestCommands.Run(args))')
replace('src/Helper/Commands/DesktopCalendarCommands.cs','string exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Rainmeter", "Rainmeter.exe");','string exe = RuntimeBootstrap.RainmeterPath();')
p=R/'config/build.json';c=json.loads(p.read_text(encoding='utf-8'));c['version']='1.0.0';c['production_sources'].append('src/Helper/Platform/RuntimeBootstrap.cs');p.write_text(json.dumps(c,ensure_ascii=False,indent=2),encoding='utf-8')
replace('src/Helper/Theme/PixelFont.cs','''        if (!Directory.Exists(dir))
            return;
        foreach (string file in Directory.GetFiles(dir, "KNMaiyuan-Regular.ttf"))''','''        foreach (string file in Directory.Exists(dir) ? Directory.GetFiles(dir, "KNMaiyuan-Regular.ttf") : new string[0])''')
replace('src/Helper/Theme/PixelFont.cs','''            Face = family.Name;
        }
    }''','''            Face = family.Name;
        }
        else
        {
            // Distribution does not bundle font files. Use an installed face, or
            // Windows' Chinese UI font; pre-rendered clock glyphs are unchanged.
            using (var installed = new InstalledFontCollection())
                if (installed.Families.Any(f => f.Name == "KN Maiyuan")) Face = "KN Maiyuan";
        }
    }''')
p=R/'tests/source/TestsV4.cs';s=p.read_text(encoding='utf-8');s=s.replace('!PixelFont.Make(24).Bold && PixelFont.Face != "Microsoft YaHei UI", "rounded font, no synthetic bold"','!PixelFont.Make(24).Bold && !String.IsNullOrEmpty(PixelFont.Face), "readable regular project or system fallback font"');p.write_text(s,encoding='utf-8')
for module in ('Clock','Hotbar','Vitals','Calendar','Agenda'):
 p=R/'src/StardewUI'/module/(module+'.ini');s=p.read_text(encoding='utf-16');import re;s=re.sub(r'(?m)^Version=.*$', 'Version=1.0.0',s);p.write_text(s,encoding='utf-16')
print('1.0.0 bootstrap registered; local data and fonts preserved. Distribution can use a self-contained profile with no Python.')
