"""Add proportional module settings to the current templates; never rewrite task data."""
from pathlib import Path
import configparser,json,re
R=Path(__file__).resolve().parents[2];S=R/'src/StardewUI';H=R/'src/Helper'
def edit(file,old,new):
    p=R/file;s=p.read_text(encoding='utf-8');assert s.count(old)==1,(file,old[:100],s.count(old));p.write_text(s.replace(old,new),encoding='utf-8')
def mul(value):
    value=value.strip();value=value[1:-1] if value.startswith('(') and value.endswith(')') else value
    return '('+value+'*#ModuleScale#)'
for name in ['Clock','Hotbar','Vitals','Calendar','Agenda']:
    f=S/name/(name+'.ini');c=configparser.ConfigParser(interpolation=None);c.optionxform=str;c.read(f,encoding='utf-16')
    v=c['Variables'];v['@IncludeScaleDefaults']='#@#ModuleDefaults.inc';v['@IncludeScale']='#DataPath#module-scales.inc';v['ModuleScale']='#'+name+'Scale#'
    # Include Project.inc before the scale include in the original Vitals skin too.
    if name=='Vitals': v['@IncludeProject']='#@#Project.inc';v.move_to_end if False else None
    r=c['Rainmeter'];r['DefaultDraggable']='1';r.pop('RightMouseUpAction',None)
    if name=='Calendar':v['WidgetScale']='(0.35*#ModuleScale#)'
    elif name=='Agenda':v['WidgetScale']='(#ClockPixel#/8*#ModuleScale#)'
    elif name in ['Clock','Hotbar']:
        for key in ['SkinWidth','SkinHeight']:r[key]=mul(r[key])
        for section in c.sections():
            if c[section].get('Meter'):
                for key in ['X','Y','W','H','FontSize']:
                    if key in c[section]:c[section][key]=mul(c[section][key])
        if name=='Hotbar':
            # Native highlight coordinates are logical. Transform this non-interactive overlay only.
            for key,value in {'X':'12','Y':'36','W':'48','H':'48','TransformationMatrix':'#ModuleScale#;0;0;#ModuleScale#;0;0'}.items():c['DragTarget'][key]=value
    else:
        for section in c.sections():
            for key in list(c[section]):
                if '#S#' in c[section][key]:c[section][key]=c[section][key].replace('#S#','#S#*#ModuleScale#')
    for k in list(r):
        if k.startswith('ContextTitle') or k.startswith('ContextAction'):del r[k]
    actions=[('等比例放大 10%', '--module-scale-step '+name+' 0.1'),('等比例缩小 10%', '--module-scale-step '+name+' -0.1')]
    actions += [(str(percent)+'% 比例','--module-scale '+name+' '+str(percent/100)) for percent in (50,75,100,125,150,200,250)]
    actions += [('恢复默认比例','--module-scale '+name+' '+('1.5' if name=='Calendar' else '1'))]
    if name=='Clock':actions += [('天气与季节设置','--weather')]
    if name in ('Calendar','Agenda'):actions += [('日历与任务显示设置','--desktop-options')]
    for n,(title,arg) in enumerate(actions,1):
        suffix='' if n==1 else str(n);r['ContextTitle'+suffix]=title
        r['ContextAction'+suffix]='["#@#Tools\\StardewUI.exe" "'+'" "'.join(arg.split())+'"]'
    c['Metadata']['Version']='1.0.1'
    # Project path is needed before the user-scale include is evaluated.
    if name=='Vitals':
        old=dict(v);c.remove_section('Variables');c.add_section('Variables')
        for key in ['@Include','@IncludeProject','@IncludeScaleDefaults','@IncludeScale','ModuleScale']:
            if key in old:c['Variables'][key]=old.pop(key)
        c['Variables'].update(old)
    with f.open('w',encoding='utf-16') as out:c.write(out,space_around_delimiters=False)
(S/'@Resources/ModuleDefaults.inc').write_text('[Variables]\nClockScale=1\nHotbarScale=1\nVitalsScale=1\nCalendarScale=1.5\nAgendaScale=1\n',encoding='utf-16')
f=S/'@Resources/Clock.lua';s=f.read_text(encoding='utf-16');old="pixel=tonumber(SKIN:GetVariable('ClockPixel')) or 4";assert s.count(old)==1
s=s.replace(old,"pixel=(tonumber(SKIN:GetVariable('ClockPixel')) or 4)*(tonumber(SKIN:GetVariable('ModuleScale','1')) or 1)");f.write_text(s,encoding='utf-16')
edit('src/Helper/Platform/DesktopPanels.cs','if (module != "Calendar" && module != "Agenda")','if (!ModuleSettings.Names.Contains(module))')
f=H/'Platform/DesktopPanels.cs';s=f.read_text(encoding='utf-8');s=s.replace('using System.IO;','using System.IO;\nusing System.Linq;');s=s.replace('    static void Check(string module)','    public static string ConfigName(string module) { Check(module); return Configuration(module); }\n    static void Check(string module)');f.write_text(s,encoding='utf-8')
f=H/'Program.cs';s=f.read_text(encoding='utf-8');needle='if (FeatureMain.Run(args))';assert needle in s;s=s.replace(needle,'if (ModuleSettings.Run(args)) return 0;\n            '+needle);f.write_text(s,encoding='utf-8')
edit('src/Helper/Platform/RuntimeBootstrap.cs','        DesktopCalendar.Initialize();','        DesktopCalendar.Initialize();\n        ModuleSettings.Initialize();')
edit('src/Helper/Platform/RuntimeBootstrap.cs','        Bang(rainmeter, "!Draggable 0 \\"StardewUI\\\\Hotbar\\"");'.replace('\\\\"','\\"'),'        ModuleSettings.EnableInitialMovement();') if False else None
f=H/'Platform/RuntimeBootstrap.cs';s=f.read_text(encoding='utf-8');line=next(x for x in s.splitlines() if '!Draggable 0' in x);s=s.replace(line,'        ModuleSettings.EnableInitialMovement();');f.write_text(s,encoding='utf-8')
f=R/'tools/deploy.py';s=f.read_text(encoding='utf-8');s=s.replace("        p.run([target, '--desktop-init'], timeout=30)","        p.run([target, '--module-init'], timeout=10)\n        p.run([target, '--desktop-init'], timeout=30)");s=s.replace("        p.bang('!Draggable', '0', 'StardewUI\\\\Hotbar')","        p.run([target, '--module-movement-defaults'], timeout=30)");f.write_text(s,encoding='utf-8')
f=R/'config/build.json';c=json.loads(f.read_text());c['production_sources'].append('src/Helper/Platform/ModuleSettings.cs');f.write_text(json.dumps(c,indent=2,ensure_ascii=False),encoding='utf-8')
f=R/'config/runtime-assets.json';c=json.loads(f.read_text());c['resources'].append('ModuleDefaults.inc');f.write_text(json.dumps(c,indent=2,ensure_ascii=False),encoding='utf-8')
print('Five independent scale factors; native Rainmeter context/locks retained. Calendar default 150%. Runtime/data unchanged.')
