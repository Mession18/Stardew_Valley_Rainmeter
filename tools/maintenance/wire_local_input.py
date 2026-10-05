"""Wire current Rainmeter meters to live proportional geometry and restricted hit areas."""
from pathlib import Path
import sys,json,configparser
sys.path.insert(0,str(Path(__file__).resolve().parents[1]));import project as p
R=p.ROOT;res=p.SOURCE/'@Resources'
lua='''-- Live edge resize updates pictures, hit targets and text without refreshing the skin.
function Initialize() end
function Update() return 0 end
function Resize(scale,x,y)
 scale=math.max(0.5,math.min(2.5,tonumber(scale) or 1))
 local kind=SKIN:GetVariable('ModuleName')
 SKIN:Bang('!SetVariable',kind..'Scale',tostring(scale))
 SKIN:Bang('!SetVariable','ModuleScale',tostring(scale))
 if kind=='Calendar' then SKIN:Bang('!SetVariable','WidgetScale',tostring(0.35*scale)) end
 if kind=='Agenda' then SKIN:Bang('!SetVariable','WidgetScale',tostring((tonumber(SKIN:GetVariable('ClockPixel')) or 4)/8*scale)) end
 if kind=='Clock' then SKIN:Bang('!CommandMeasure','ClockScript','Rescale()') end
 SKIN:Bang('!UpdateMeter','*');SKIN:Bang('!Redraw')
 if x and y then SKIN:MoveWindow(math.floor(x+0.5),math.floor(y+0.5)) end
end
'''
(res/'ModuleLayout.lua').write_text(lua,encoding='utf-16')
f=res/'Clock.lua';s=f.read_text(encoding='utf-16');s+='''\nfunction Rescale()
 pixel=(tonumber(SKIN:GetVariable('ClockPixel')) or 4)*(tonumber(SKIN:GetVariable('ModuleScale')) or 1)
 values={};lastSecond=nil
 Update()
end
''';f.write_text(s,encoding='utf-16')
for name in p.MODULES:
 file=p.SOURCE/name/(name+'.ini');c=p.read_ini(file);v=c['Variables'];v['ModuleName']=name
 # Determine the bounding rectangle from live meters; edge hit areas set exact width/height.
 c['Rainmeter']['DynamicWindowSize']='1';c['Rainmeter']['SkinWidth']='0';c['Rainmeter']['SkinHeight']='0'
 if name=='Clock':baseW,baseH='288','352'
 elif name=='Hotbar':baseW,baseH='600','96'
 elif name=='Vitals':baseW,baseH='(62*#S#)','(140*#S#)'
 elif name=='Calendar':baseW,baseH='266','217'
 else:baseW,baseH='(72*#ClockPixel#)','(90*#ClockPixel#)'
 v['BaseWidth']=baseW;v['BaseHeight']=baseH
 c['ModuleLayout']={'Measure':'Script','ScriptFile':'#@#ModuleLayout.lua'}
 native='FileDrop' if name=='Hotbar' else 'ModuleInput'
 if not c.has_section(native):c.add_section(native)
 c[native].update({'Measure':'Plugin','Plugin':'MessionStardewDrop','EnableDrop':'1' if name=='Hotbar' else '0','Helper':'#@#Tools\\StardewUI.exe','ModuleName':name,'ConfigName':'#CURRENTCONFIG#','SettingsFile':'#SETTINGSPATH#Rainmeter.ini','Scale':'#ModuleScale#','LogicalWidth':'#BaseWidth#','DynamicVariables':'1'})
 if name=='Clock':
  c['QuestHit'].update({'X':'(212*#ModuleScale#)','Y':'(240*#ModuleScale#)','W':'(44*#ModuleScale#)','H':'(56*#ModuleScale#)'})
 if name=='Agenda':
  c['Scope']={'Meter':'Image','SolidColor':'0,0,0,1','X':'(32*#WidgetScale#)','Y':'(22*#WidgetScale#)','W':'(310*#WidgetScale#)','H':'(40*#WidgetScale#)','LeftMouseUpAction':'["#@#Tools\\StardewUI.exe" "--desktop-scope"]','MouseActionCursor':'1'}
  c['Rainmeter']['DefaultWindowY']='400'
 for section in c.sections():
  if c.get(section,'Meter',fallback=''):
   c[section]['DynamicVariables']='1'
   if c.has_option(section,'LeftMouseUpAction') or section.startswith('Task') or section.startswith('Day') or section=='AddTask':
    c[section]['LeftMouseDownAction']='[!SetVariable InputPressed 1]'
 # Narrow perimeter grips; a Hotbar top grip follows the visible wooden bezel.
 top='(24*#ModuleScale#)' if name=='Hotbar' else '0'
 w='(#BaseWidth#*#ModuleScale#)';h='(#BaseHeight#*#ModuleScale#)'
 specs=[('L',1,'0','('+top+'+8)','6','('+h+'-'+top+'-16)','SIZE_WE'),('R',2,'('+w+'-6)','('+top+'+8)','6','('+h+'-'+top+'-16)','SIZE_WE'),('T',3,'8',top,'('+w+'-16)','6','SIZE_NS'),('TL',4,'0',top,'8','8','SIZE_NWSE'),('TR',5,'('+w+'-8)',top,'8','8','SIZE_NESW'),('B',6,'8','('+h+'-6)','('+w+'-16)','6','SIZE_NS'),('BL',7,'0','('+h+'-8)','8','8','SIZE_NESW'),('BR',8,'('+w+'-8)','('+h+'-8)','8','8','SIZE_NWSE')]
 for suffix,edge,x,y,ww,hh,cursor in specs:
  c['Resize'+suffix]={'Meter':'Image','SolidColor':'0,0,0,1','X':x,'Y':y,'W':ww,'H':hh,'DynamicVariables':'1','UpdateDivider':'-1','MouseActionCursor':'1','MouseActionCursorName':cursor,'LeftMouseDownAction':'[!CommandMeasure '+native+' "resize '+str(edge)+'"]'}
 with file.open('w',encoding='utf-16') as f:c.write(f,space_around_delimiters=False)
manifest=p.resource_manifest();manifest['resources']=sorted(set(manifest['resources']+['ModuleLayout.lua']));p.write_json(R/'config/runtime-assets.json',manifest)
f=R/'src/Helper/Platform/ModuleSettings.cs';s=f.read_text(encoding='utf-8');a=s.index('        if (refresh && name=="Agenda"');b=s.index('        Change(v=>v[name]=Math.Round(value,3));',a);s=s[:a]+s[b:]
s=s.replace('if(refresh) DesktopPanels.Bang("!Refresh \\""+DesktopPanels.ConfigName(name)+"\\\"");','') if False else s
old='if(refresh) DesktopPanels.Bang("!Refresh \\""+DesktopPanels.ConfigName(name)+"\\\"");'
# Match exact source line rather than risk changing other commands.
lines=s.splitlines();new=[]
for line in lines:
 if 'if(refresh) DesktopPanels.Bang(' in line:
  line='        if(refresh) DesktopPanels.Bang("!CommandMeasure ModuleLayout \\\"Resize("+value.ToString(CultureInfo.InvariantCulture)+")\\\" \\\""+DesktopPanels.ConfigName(name)+"\\\"");'
 new.append(line)
s='\n'.join(new)+'\n';s=s.replace('if(args[0]=="--module-scale")Set(args[1],value);','if(args[0]=="--module-save-scale")Set(args[1],value,false);\n        else if(args[0]=="--module-scale")Set(args[1],value);');f.write_text(s,encoding='utf-8')
print('Current skins: live resize, 8 edge handles, small quest hitbox, reliable button press and scope toggle.')
