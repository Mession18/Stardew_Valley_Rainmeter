"""Supply logical-coordinate WinForms base controls and adapt current owner-drawn views."""
from pathlib import Path
import json,re
R=Path(__file__).resolve().parents[2];H=R/'src/Helper'
config=json.loads((R/'config/build.json').read_text(encoding='utf-8'))
headers='using System;\nusing System.Drawing;\nusing System.Windows.Forms;\n\n'
classes=[]
for name,base in [('UnitControl','Control'),('UnitUserControl','UserControl'),('UnitPanel','Panel'),('UnitButton','Button'),('UnitLabel','Label'),('UnitTextBox','TextBox'),('UnitForm','Form')]:
    properties='''
    public new int Width { get { return UiUnits.LogicalBounds(this).Width; } set { base.Width=value; } }
    public new int Height { get { return UiUnits.LogicalBounds(this).Height; } set { base.Height=value; } }
    public new int Left { get { return UiUnits.LogicalBounds(this).Left; } set { base.Left=value; } }
    public new int Top { get { return UiUnits.LogicalBounds(this).Top; } set { base.Top=value; } }
    public new int Right { get { return Left+Width; } }
    public new int Bottom { get { return Top+Height; } }
    public new Rectangle Bounds { get { return UiUnits.LogicalBounds(this); } set { base.Bounds=value; } }
    public new Size Size { get { return new Size(Width,Height); } set { base.Size=value; } }
    public new Point Location { get { return new Point(Left,Top); } set { base.Location=value; } }
    public new Size ClientSize { get { return UiUnits.LogicalSize(this); } set { UiUnits.RawAction(()=>base.ClientSize=UiUnits.ToPixels(this,value)); } }
    public new Rectangle ClientRectangle { get { return new Rectangle(Point.Empty,ClientSize); } }
    public new Point PointToScreen(Point p) { return base.PointToScreen(UiUnits.ToPixels(this,p)); }
    public new Point PointToClient(Point p) { return UiUnits.ToUnits(this,base.PointToClient(p)); }
    public new Rectangle RectangleToScreen(Rectangle r) { return base.RectangleToScreen(UiUnits.ToPixels(this,r)); }
    public override Font Font { get { return base.Font; } set { base.Font=UiUnits.FontFor(this,value); } }
    protected override void SetBoundsCore(int x,int y,int width,int height,BoundsSpecified specified)
    {
        var r=UiUnits.SetBounds(this,x,y,width,height,specified);
        base.SetBoundsCore(r.X,r.Y,r.Width,r.Height,specified);
    }
'''
    # Native textbox and label rendering already use their scaled bounds and scaled font.
    if base not in ('TextBox','Label'):
        properties+='''
    protected sealed override void OnPaint(PaintEventArgs e) { UiUnits.Paint(this,e,OnUnitPaint); }
    protected virtual void OnUnitPaint(PaintEventArgs e) { base.OnPaint(e); }
'''
        for event in ['MouseDown','MouseUp','MouseMove','MouseDoubleClick']:
            properties+=f'    protected sealed override void On{event}(MouseEventArgs e) {{ OnUnit{event}(UiUnits.Mouse(this,e)); }}\n'
            properties+=f'    protected virtual void OnUnit{event}(MouseEventArgs e) {{ base.On{event}(e); }}\n'
        properties+='''
    protected sealed override void OnResize(EventArgs e) { if(UiUnits.Applying) { base.OnResize(e); return; } OnUnitResize(e); }
    protected virtual void OnUnitResize(EventArgs e) { base.OnResize(e); }
'''
    classes.append('class '+name+' : '+base+'\n{'+properties+'}\n')
(H/'Theme/ProportionalControls.cs').write_text('// Proportional wrappers; all public geometry is in design units.\n'+headers+'\n'.join(classes),encoding='utf-8')
count=0
for rel in config['production_sources']:
    if rel.endswith(('ProportionalControls.cs','ProportionalUnits.cs','DialogModules.cs','ModuleSettings.cs')):continue
    p=R/rel;s=p.read_text(encoding='utf-8');prior=s
    # Use native subclasses, not flattened screenshots, so text input/IME keeps working.
    for old,new in [('UserControl','UnitUserControl'),('Panel','UnitPanel'),('Button','UnitButton'),('Label','UnitLabel'),('TextBox','UnitTextBox')]:
        s=re.sub(r'\b'+old+r'\b',new,s)
    s=re.sub(r'(class\s+\w+\s*:\s*)Control\b',r'\1UnitControl',s)
    s=re.sub(r'(class\s+\w+\s*:\s*)Form\b',r'\1UnitForm',s)
    for event in ['Paint','MouseDown','MouseUp','MouseMove','MouseDoubleClick','Resize']:
        s=s.replace('override void On'+event+'(', 'override void OnUnit'+event+'(').replace('base.On'+event+'(', 'base.OnUnit'+event+'(')
    # Popup offsets are screen pixels although our custom control's geometry is logical.
    s=s.replace('popup.Show(this, new Point(0, Height))','popup.Show(this, UiUnits.ToPixels(this,new Point(0, Height)))')
    s=s.replace('popup.Show(this, PointToClient(at))','popup.Show(this, UiUnits.ToPixels(this,PointToClient(at)))')
    s=s.replace('popup.Show(this, PointToClient(point))','popup.Show(this, UiUnits.ToPixels(this,PointToClient(point)))')
    if s!=prior:p.write_text(s,encoding='utf-8');count+=1
# Areas iterating raw Control values must explicitly convert child positions to design units.
p=H/'Theme/WoodScroll.cs';s=p.read_text(encoding='utf-8');s=s.replace('top += n.Top;','top += UiUnits.LogicalBounds(n).Top;').replace('top + c.Height','top + UiUnits.LogicalBounds(c).Height')
s=s.replace('    void Relayout()\n    {','    void Relayout()\n    {\n        if (UiUnits.Applying) return;');p.write_text(s,encoding='utf-8')
for name in ['ProportionalUnits.cs','ProportionalControls.cs']:
    config['production_sources'].append('src/Helper/Theme/'+name)
(R/'config/build.json').write_text(json.dumps(config,ensure_ascii=False,indent=2),encoding='utf-8')
print('Logical painting/input wrappers applied to',count,'current source files. No running files updated.')
