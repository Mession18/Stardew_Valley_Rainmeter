from pathlib import Path
import configparser
R=Path(__file__).resolve().parents[2]
for name in ('Clock','Hotbar','Vitals','Calendar','Agenda'):
 p=R/'src/StardewUI'/name/(name+'.ini');c=configparser.ConfigParser(interpolation=None);c.optionxform=str;c.read(p,encoding='utf-16');v=dict(c['Variables'])
 ordered={}
 for key in v:
  if key.startswith('@Include'):ordered[key]=v[key]
 ordered['ModuleScale']=v['ModuleScale']
 for key in v:
  if key not in ordered:ordered[key]=v[key]
 c['Variables']=ordered
 with p.open('w',encoding='utf-16') as f:c.write(f,space_around_delimiters=False)
p=R/'tests/integration/module_scaling.py';s=p.read_text(encoding='utf-8');s=s.replace(" dpi=base['Clock'][0]/288"," p.write_json(T/'dimensions.json',base)\n print('BASE_DIMENSIONS='+json.dumps(base),flush=True)\n dpi=base['Clock'][0]/288");p.write_text(s,encoding='utf-8')
print('Scale definitions now precede WidgetScale formulas.')
