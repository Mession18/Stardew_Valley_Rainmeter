"""Make scale changes derive from original design geometry, not cumulative rounded pixels."""
from pathlib import Path
R=Path(__file__).resolve().parents[2]
f=R/'src/Helper/Theme/ProportionalUnits.cs';s=f.read_text(encoding='utf-8')
s=s.replace('    sealed class State { public double Scale=1; }','''    sealed class State { public double Scale=1; }
    sealed class Geometry { public Rectangle Bounds; public float FontSize; public bool HasFont; }
    static readonly ConditionalWeakTable<Control,Geometry> geometry=new ConditionalWeakTable<Control,Geometry>();''')
s=s.replace('        if(Raw)return new Rectangle(x,y,w,h);','''        if(Raw)return new Rectangle(x,y,w,h);
        Geometry cached;
        if(geometry.TryGetValue(c,out cached))
        {
            var r=cached.Bounds;
            if((specified&BoundsSpecified.X)!=0)r.X=x;if((specified&BoundsSpecified.Y)!=0)r.Y=y;
            if((specified&BoundsSpecified.Width)!=0)r.Width=w;if((specified&BoundsSpecified.Height)!=0)r.Height=h;
            cached.Bounds=r;
        }''')
old='    public static Font FontFor(Control c,Font value) { if(Raw||value==null||Math.Abs(Factor(c)-1)<.0001)return value;return new Font(value.FontFamily,(float)(value.Size*Factor(c)),value.Style,value.Unit,value.GdiCharSet); }'
new='''    public static Font FontFor(Control c,Font value)
    {
        if(!Raw && value!=null) { Geometry g;if(geometry.TryGetValue(c,out g)){g.FontSize=value.Size;g.HasFont=true;} }
        if(Raw||value==null||Math.Abs(Factor(c)-1)<.0001)return value;
        return new Font(value.FontFamily,(float)(value.Size*Factor(c)),value.Style,value.Unit,value.GdiCharSet);
    }'''
assert old in s;s=s.replace(old,new)
start=s.index('    public static void Apply(Control root,double scale)')
s=s[:start]+'''    public static void Apply(Control root,double scale)
    {
        if(scale<.5||scale>3.5||Double.IsNaN(scale)||Double.IsInfinity(scale))throw new ArgumentOutOfRangeException("scale");
        double old=Factor(root);if(Math.Abs(old-scale)<.0001)return;
        ScaleTree(root,old,scale,true);
    }
    public static void Adopt(Control child,double scale)
    {
        if(Applying||Math.Abs(scale-1)<.0001)return;
        Geometry existing;if(geometry.TryGetValue(child,out existing))return;
        ScaleTree(child,1,scale,false);
    }
    static void ScaleTree(Control root,double old,double scale,bool defineRoot)
    {
        var nodes=new List<Control>(Tree(root));
        foreach(Control c in nodes)
        {
            Geometry saved;
            if(!geometry.TryGetValue(c,out saved))
            {
                var r=c.Bounds;bool screen=ScreenPosition(c);
                saved=new Geometry{Bounds=new Rectangle(screen?r.X:Round(r.X/old),screen?r.Y:Round(r.Y/old),Round(r.Width/old),Round(r.Height/old)),FontSize=c.Font==null?0:(float)(c.Font.Size/old),HasFont=c.Font!=null};
                geometry.Add(c,saved);
            }
            c.SuspendLayout();
        }
        if(defineRoot)roots.GetOrCreateValue(root).Scale=scale;
        applyingDepth++;
        try
        {
            RawAction(()=>
            {
                foreach(Control c in nodes)
                {
                    var g=geometry.GetOrCreateValue(c);var r=g.Bounds;bool screen=ScreenPosition(c);
                    State overrideState;if(c!=root&&roots.TryGetValue(c,out overrideState))overrideState.Scale=scale;
                    c.MinimumSize=Size.Empty;c.MaximumSize=Size.Empty;
                    c.Bounds=new Rectangle(screen?c.Left:Round(r.X*scale),screen?c.Top:Round(r.Y*scale),Math.Max(1,Round(r.Width*scale)),Math.Max(1,Round(r.Height*scale)));
                    var font=c.Font;if(g.HasFont&&font!=null)c.Font=new Font(font.FontFamily,(float)(g.FontSize*scale),font.Style,font.Unit,font.GdiCharSet);
                }
            });
        }
        finally{foreach(Control c in nodes)c.ResumeLayout(false);applyingDepth--;}
        root.Invalidate(true);
    }
}
'''
f.write_text(s,encoding='utf-8')
f=R/'src/Helper/Theme/ProportionalControls.cs';s=f.read_text(encoding='utf-8')
s=s.replace('    protected override void SetBoundsCore(int x,int y,int width,int height,BoundsSpecified specified)', '    protected override void OnControlAdded(ControlEventArgs e) { base.OnControlAdded(e); UiUnits.Adopt(e.Control,UiUnits.Factor(this)); }\n    protected override void SetBoundsCore(int x,int y,int width,int height,BoundsSpecified specified)')
f.write_text(s,encoding='utf-8')
f=R/'tests/source/CompactPanelsTests.cs';s=f.read_text(encoding='utf-8').replace('editor.Width==width&&host.Width==width','((Control)editor).Width==width&&((Control)host).Width==width');f.write_text(s,encoding='utf-8')
# Preserve original method names: only the control classes were intended to change.
for f in (R/'src/Helper').rglob('*.cs'):
    if f.name=='ProportionalControls.cs':continue
    s=f.read_text(encoding='utf-8').replace('.UnitLabel(','.Label(').replace('string UnitLabel(', 'string Label(')
    f.write_text(s,encoding='utf-8')
print('Exact design geometry is retained across repeated resize cycles; newly created controls inherit parent scale.')
