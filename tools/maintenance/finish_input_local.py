"""Finish the local input correction; preserve active user settings and release metadata."""
from pathlib import Path
import json
R=Path(__file__).resolve().parents[2];D=R/'src/Helper'
def edit(name,old,new):
 f=D/name;s=f.read_text(encoding='utf-8');assert s.count(old)==1,(name,old[:80]);f.write_text(s.replace(old,new),encoding='utf-8')
edit('Theme/ParchmentForm.cs','class ParchmentForm : UnitForm','partial class ParchmentForm : UnitForm')
p=R/'config/build.json';c=json.loads(p.read_text(encoding='utf-8'));c['production_sources'].append('src/Helper/Theme/ParchmentResize.cs');p.write_text(json.dumps(c,ensure_ascii=False,indent=2),encoding='utf-8')
edit('Tasks/CompactTaskEditor.cs','    protected override void OnUnitMouseDown(MouseEventArgs e)','''    public event Action<int> InlineResizeRequested;
    int InlineEdge(Point p)
    {
        bool l=p.X<9,r=p.X>Width-9,t=p.Y<9,b=p.Y>Height-9;
        return l&&t?4:r&&t?5:l&&b?7:r&&b?8:l?1:r?2:t?3:b?6:0;
    }
    protected override void OnUnitMouseMove(MouseEventArgs e)
    {
        base.OnUnitMouseMove(e);if(!Embedded)return;
        int edge=InlineEdge(e.Location);
        Cursor=edge==4||edge==8?Cursors.SizeNWSE:edge==5||edge==7?Cursors.SizeNESW:edge==1||edge==2?Cursors.SizeWE:edge==3||edge==6?Cursors.SizeNS:Cursors.Default;
    }
    protected override void OnUnitMouseDown(MouseEventArgs e)''')
edit('Tasks/CompactTaskEditor.cs','        if(e.Button==MouseButtons.Left&&e.Y<42&&InlineDragRequested!=null) InlineDragRequested();','''        int edge=InlineEdge(e.Location);
        if(e.Button==MouseButtons.Left&&edge>0&&InlineResizeRequested!=null){InlineResizeRequested(edge);return;}
        if(e.Button==MouseButtons.Left&&e.Y<42&&InlineDragRequested!=null) InlineDragRequested();''')
edit('Tasks/AgendaEditorHost.cs','        editor.FormClosed += (s,e) => { if (!ending) Close(); };','''        editor.InlineResizeRequested += edge => { Native.ReleaseCapture();Native.SendMessage(parentWindow,0x8000+217,new IntPtr(edge),IntPtr.Zero); };
        editor.FormClosed += (s,e) => { if (!ending) Close(); };''')
# Set a newly shown overlapping panel below the clock, without moving an already-clear custom layout.
edit('Platform/DesktopPanels.cs','    public static IntPtr Show(string module)','''    [StructLayout(LayoutKind.Sequential)] struct Rect { public int L,T,R,B; }
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out Rect r);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr order,int x,int y,int w,int height,uint flags);
    static void AvoidClockHeaderOverlap(IntPtr panel)
    {
        var clock=Find("Clock");if(clock==IntPtr.Zero||!ModuleSettings.IsMovable("Agenda"))return;
        Rect a,c;GetWindowRect(panel,out a);GetWindowRect(clock,out c);
        var header=System.Drawing.Rectangle.FromLTRB(a.L,a.T,a.R,a.T+(int)((a.R-a.L)*.13));
        var clockHit=System.Drawing.Rectangle.FromLTRB(c.L,c.T,c.R,c.B);
        if(header.IntersectsWith(clockHit))
        {
            int x=a.L,y=c.B+12;var area=System.Windows.Forms.Screen.FromHandle(panel).WorkingArea;
            if(y+a.B-a.T>area.Bottom){x=c.L-(a.R-a.L)-12;y=Math.Max(area.Top,c.T);}
            x=Math.Max(area.Left,Math.Min(x,area.Right-(a.R-a.L)));
            SetWindowPos(panel,IntPtr.Zero,x,y,0,0,0x15);
        }
    }
    public static IntPtr Show(string module)''')
edit('Platform/DesktopPanels.cs','        Bang("!Show \\"" + Configuration(module) + "\\\"");','') if False else None
p=D/'Platform/DesktopPanels.cs';s=p.read_text(encoding='utf-8');needle='        return h;\n    }\n    public static void Toggle';assert needle in s;s=s.replace(needle,'        if(module=="Agenda")AvoidClockHeaderOverlap(h);\n'+needle);p.write_text(s,encoding='utf-8')
p=R/'src/Native/StardewDrop.cpp';s=p.read_text(encoding='utf-8');s=s.replace(' if(!t->enableDrop)return DefSubclassProc(h,msg,wp,lp);',' if(!t->enableDrop){if(msg==WM_NCDESTROY){RemoveWindowSubclass(h,DropProc,id);t->registered=false;t->hwnd=nullptr;}return DefSubclassProc(h,msg,wp,lp);}')
s=s.replace(' else if(rl)rl(rm,1,L"StardewUI file-drop registration failed.',' if(!t->registered&&rl)rl(rm,1,L"StardewUI file-drop registration failed.')
p.write_text(s,encoding='utf-8')
print('Direct dialog resizing, live docked editor resize and non-overlapping panel reveal wired.')
