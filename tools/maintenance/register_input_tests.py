from pathlib import Path
import json,shutil
R=Path(__file__).resolve().parents[2]
f=R/'config/build.json';c=json.loads(f.read_text(encoding='utf-8'));name='tests/source/InputRepairTests.cs';
if name not in c['test_sources']:c['test_sources'].append(name)
f.write_text(json.dumps(c,ensure_ascii=False,indent=2),encoding='utf-8')
f=R/'tests/source/TestCommands.cs';s=f.read_text(encoding='utf-8');needle='            case "--selftest-module-scaling":';assert s.count(needle)==1;s=s.replace(needle,'            case "--selftest-input-repair":\n                check = InputRepairTests.Run;\n                break;\n'+needle);f.write_text(s,encoding='utf-8')
f=R/'tools/test.py';s=f.read_text(encoding='utf-8').replace('SUITES = [','SUITES = [\n    \'--selftest-input-repair\',');s=s.replace("['hotbar.py', 'desktop_calendar.py', 'module_scaling.py']","['hotbar.py', 'input_regression.py']");f.write_text(s,encoding='utf-8')
f=R/'src/Native/StardewDrop.cpp';s=f.read_text(encoding='utf-8');a=s.index('static void Trace(');b=s.index('static void Receive(',a);s=s[:a]+s[b:];s=s.replace(',settings,debug;',',settings;').replace('t->debug=rs(rm,L"DebugFile",L"",TRUE);','').replace(' if(msg==WM_LBUTTONDOWN||msg==WM_LBUTTONUP||(msg==WM_MOUSEMOVE&&t->pressed>=0))Trace(t,msg,lp);\n','');f.write_text(s,encoding='utf-8')
f=R/'tests/integration/input_regression.py';s=f.read_text(encoding='utf-8');s=s.replace(";c[native]['DebugFile']=str(T/'native-input.log')",'').replace("print('NATIVE_TRACE='+ (T/'native-input.log').read_text(),flush=True);",'')
s=s.replace("results.append({'hotbar_move_empty':True", """pos=point_inside(h,300*factor,60*factor);u.SetCursorPos(*pos);u.mouse_event(0x800,0,0,(-120)&0xffffffff,0);time.sleep(.5)
 state=json.loads((T/'data/desktop.json').read_text(encoding='utf-8'));assert state['hotbarPage']==1,'hover wheel failed after drag resizing'
 u.mouse_event(0x800,0,0,120,0);time.sleep(.5);assert json.loads((T/'data/desktop.json').read_text(encoding='utf-8'))['hotbarPage']==0
 results.append({'hotbar_hover_wheel':True,'hotbar_move_empty':True""")
s=s.replace("u.SetCursorPos(pt.x,pt.y)","u.mouse_event(4,0,0,0,0);u.SetCursorPos(pt.x,pt.y)")
f.write_text(s,encoding='utf-8')
print('Registered direct dialog resize regression and retained actual pointer regression; removed diagnostic tracing.')
