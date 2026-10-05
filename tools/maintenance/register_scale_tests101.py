from pathlib import Path
import json
R=Path(__file__).resolve().parents[2]
f=R/'config/build.json';c=json.loads(f.read_text(encoding='utf-8'))
name='tests/source/ModuleScalingTests.cs'
if name not in c['test_sources']:c['test_sources'].append(name)
f.write_text(json.dumps(c,ensure_ascii=False,indent=2),encoding='utf-8')
f=R/'tests/source/TestCommands.cs';s=f.read_text(encoding='utf-8')
if '--selftest-module-scaling' not in s:
    s=s.replace('        switch (args[0])\n        {','        switch (args[0])\n        {\n            case "--selftest-module-scaling":\n                check = ModuleScalingTests.Run;\n                break;')
f.write_text(s,encoding='utf-8')
f=R/'tools/test.py';s=f.read_text(encoding='utf-8')
if "'--selftest-module-scaling'" not in s:s=s.replace('SUITES = [',"SUITES = [\n    '--selftest-module-scaling',")
f.write_text(s,encoding='utf-8')
print('Proportional scaling regression registered in the current explicit build and test lists.')
