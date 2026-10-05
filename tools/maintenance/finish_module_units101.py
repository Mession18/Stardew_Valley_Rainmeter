"""Finish scale-aware window behavior and invariant checks for the current sources."""
from pathlib import Path
import json
R=Path(__file__).resolve().parents[2]
f=R/'tools/validate.py';s=f.read_text(encoding='utf-8');s=s.replace('import json, re','import json, re, ast, operator')
helper='''
def number(ini,section,key,scale=1):
    text=ini.get(section,key).replace('#ModuleScale#',str(scale))
    tree=ast.parse(text,mode='eval')
    def calc(n):
        if isinstance(n,ast.Expression): return calc(n.body)
        if isinstance(n,ast.Constant) and isinstance(n.value,(int,float)): return n.value
        if isinstance(n,ast.BinOp) and type(n.op) in {ast.Mult,ast.Add,ast.Sub,ast.Div}:
            return {ast.Mult:operator.mul,ast.Add:operator.add,ast.Sub:operator.sub,ast.Div:operator.truediv}[type(n.op)](calc(n.left),calc(n.right))
        raise ValueError('Unexpected layout expression: '+text)
    return calc(tree)
'''
s=s.replace('\ndef validate_source():',helper+'\ndef validate_source():')
s=s.replace("clock.getint('Quest', 'Y')", "number(clock,'Quest','Y')").replace("clock.getint('UptimeFrame', 'Y')", "number(clock,'UptimeFrame','Y')").replace("clock.getint('UptimeFrame', 'H')", "number(clock,'UptimeFrame','H')").replace("clock.getfloat('QuestPing', 'Y')", "number(clock,'QuestPing','Y')").replace("clock.getint('Quest', 'H')", "number(clock,'Quest','H')").replace("DefaultDraggable') == '0'", "DefaultDraggable') == '1'")
f.write_text(s,encoding='utf-8')
f=R/'src/Helper/Theme/ParchmentForm.cs';s=f.read_text(encoding='utf-8')
s=s.replace('    bool closeArmed;','''    bool closeArmed;
    bool moduleReady;
    DialogModuleState moduleState;
    ContextMenuStrip moduleMenu;
    public bool ModuleLocked { get { return moduleState != null && moduleState.locked; } }
    public double ModuleScale { get { return UiUnits.Factor(this); } }
    public void SetModuleScale(double value)
    {
        UiUnits.Apply(this,value);
        if (moduleState == null) moduleState = new DialogModuleState();
        moduleState.scale=value;
        if (TopLevel) { DialogModules.PlaceOnScreen(this); DialogModules.Save(GetType().Name,moduleState); }
    }
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (!TopLevel) return;
        moduleState=DialogModules.Load(GetType().Name);
        if (Math.Abs(moduleState.scale-1)>.0001) UiUnits.Apply(this,moduleState.scale);
        if (moduleState.positioned) Location=new Point(moduleState.x,moduleState.y);
        DialogModules.PlaceOnScreen(this);moduleReady=true;
    }
    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        if (moduleReady && TopLevel)
        {
            // A notification keeps its bottom-right automatic position unless explicitly moved.
            moduleState.x=Left;moduleState.y=Top;
            moduleState.positioned=GetType().Name!="ReminderToast" || moduleState.positioned;
            DialogModules.Save(GetType().Name,moduleState);
        }
        if (moduleMenu!=null) { var menu=moduleMenu;moduleMenu=null;BeginDisposeMenu(menu); }
        base.OnFormClosed(e);
    }
    static void BeginDisposeMenu(ContextMenuStrip menu) { if (!menu.IsDisposed) { if(menu.Visible)menu.Close();menu.Dispose(); } }
    void ShowModuleMenu(Point at)
    {
        if (!TopLevel) return;
        if (moduleMenu==null)
        {
            moduleMenu=WoodStyle.Menu();
            foreach(int percent in new[]{50,75,100,125,150,175,200})
            {
                int selected=percent;var item=moduleMenu.Items.Add(percent+"% 等比例大小");
                item.Click+=(s,e)=>BeginInvoke(new Action(()=> { if(!IsDisposed)SetModuleScale(selected/100.0); }));
            }
            moduleMenu.Items.Add(new ToolStripSeparator());
            var locked=moduleMenu.Items.Add("锁定 / 解锁窗口位置");
            locked.Click+=(s,e)=> { if(moduleState==null)moduleState=new DialogModuleState();moduleState.locked=!moduleState.locked;DialogModules.Save(GetType().Name,moduleState); };
        }
        moduleMenu.Show(this,UiUnits.ToPixels(this,at));
    }
''')
s=s.replace('if (e.Y < 74 && AllowTitleDrag)','if (e.Y < 74 && AllowTitleDrag && !ModuleLocked)')
s=s.replace('        base.OnUnitMouseUp(e);\n        bool armed', '        base.OnUnitMouseUp(e);\n        if(e.Button==MouseButtons.Right && e.Y<74) { ShowModuleMenu(e.Location); return; }\n        bool armed')
f.write_text(s,encoding='utf-8')
f=R/'config/build.json';c=json.loads(f.read_text());c['production_sources'].append('src/Helper/Theme/DialogModules.cs');f.write_text(json.dumps(c,indent=2,ensure_ascii=False),encoding='utf-8')
# Embedded agenda uses a fixed logical canvas; the parent gets to determine only the uniform scale.
f=R/'src/Helper/Tasks/AgendaEditorHost.cs';s=f.read_text(encoding='utf-8')
s=s.replace('        editor.PrepareEmbedded(ClientSize); editor.Location = Point.Empty;', '''        double scale=((Control)this).ClientSize.Width/288.0;
        editor.PrepareEmbedded(new Size(288,(int)Math.Round(((Control)this).ClientSize.Height/scale))); editor.Location=Point.Empty;
        UiUnits.Apply(editor,Math.Max(.5,Math.Min(2.5,scale)));''')
f.write_text(s,encoding='utf-8')
print('Window proportional scale, header position locks, persistent dialog preferences and layout checks integrated.')
