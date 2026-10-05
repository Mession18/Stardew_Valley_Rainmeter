from pathlib import Path
R=Path(__file__).resolve().parents[2]
f=R/'src/Helper/Theme/ProportionalUnits.cs';s=f.read_text(encoding='utf-8')
s=s.replace('PixelFormat.Format32bppPArgb','PixelFormat.Format24bppRgb')
s=s.replace('        double k=Factor(c);bool screen=ScreenPosition(c);\n        if(!screen', '        double k=Factor(c);bool screen=ScreenPosition(c);\n        int unitX=(specified&BoundsSpecified.X)!=0?x:LogicalBounds(c).X;\n        int unitY=(specified&BoundsSpecified.Y)!=0?y:LogicalBounds(c).Y;\n        if(!screen')
s=s.replace('if((specified&BoundsSpecified.Width)!=0)w=Round(w*k);','if((specified&BoundsSpecified.Width)!=0)w=screen?Round(w*k):Round((unitX+w)*k)-Round(unitX*k);')
s=s.replace('if((specified&BoundsSpecified.Height)!=0)h=Round(h*k);','if((specified&BoundsSpecified.Height)!=0)h=screen?Round(h*k):Round((unitY+h)*k)-Round(unitY*k);')
f.write_text(s,encoding='utf-8')
print('Dynamic bounds use edge rounding. GDI text is rendered onto an opaque RGB logical canvas before scaling.')
