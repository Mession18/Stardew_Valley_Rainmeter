"""Native per-skin edge gestures. No global mouse hook; existing drop/scroll bridge retained."""
from pathlib import Path
R=Path(__file__).resolve().parents[2];p=R/'src/Native/StardewDrop.cpp';s=p.read_text(encoding='utf-8')
s=s.replace('#include <windowsx.h>','#include <windowsx.h>\n#include <cmath>\n#include <iomanip>')
s=s.replace(' int left=12,top=12,step=48,width=600;',''' bool enableDrop=true;std::wstring module,config,settings;
 int resizeEdge=0;RECT resizeStart={};POINT resizeOrigin={};double resizeScale=1,currentScale=1,dpi=1;
 int left=12,top=12,step=48,width=600;''')
mark='// Hotbar hover wheel v12: no global hook, high-resolution deltas accumulate.'
extra=r'''
static std::wstring Number(double value){std::wostringstream s;s.imbue(std::locale::classic());s<<std::fixed<<std::setprecision(6)<<value;return s.str();}
static bool Movable(Target* t){return GetPrivateProfileIntW(t->config.c_str(),L"Draggable",1,t->settings.c_str())!=0;}
static void StartResize(Target* t,int edge){
 if(edge<1||edge>8||t->module.empty()||!IsWindow(t->hwnd))return;
 GetWindowRect(t->hwnd,&t->resizeStart);GetCursorPos(&t->resizeOrigin);
 t->resizeScale=rf(t->rm,L"Scale",1);if(t->resizeScale<=0)t->resizeScale=1;t->currentScale=t->resizeScale;
 double logical=rf(t->rm,L"LogicalWidth",600);t->dpi=(t->resizeStart.right-t->resizeStart.left)/std::max(1.0,logical*t->resizeScale);
 t->resizeEdge=edge;SetCapture(t->hwnd);
}
static void ResizeTo(Target* t,POINT cursor){
 if(!t->resizeEdge)return;int e=t->resizeEdge;RECT r=t->resizeStart;
 double w=r.right-r.left,h=r.bottom-r.top,dx=cursor.x-t->resizeOrigin.x,dy=cursor.y-t->resizeOrigin.y;
 bool left=e==1||e==4||e==7,top=e==3||e==4||e==5;
 bool horizontal=e==1||e==2,vertical=e==3||e==6;
 double kx=(w+(left?-dx:dx))/w,ky=(h+(top?-dy:dy))/h;
 double ratio=horizontal?kx:vertical?ky:((w*w*kx+h*h*ky)/(w*w+h*h));
 double scale=std::max(.5,std::min(2.5,t->resizeScale*ratio));ratio=scale/t->resizeScale;t->currentScale=scale;
 double x=left?r.right-w*ratio:r.left,y=top?r.bottom-h*ratio:r.top;
 // Lua updates all geometry in place. No skin refresh or draft disposal occurs.
 std::wstring code=L"[!CommandMeasure ModuleLayout \"Resize("+Number(scale)+L","+Number(x/t->dpi)+L","+Number(y/t->dpi)+L")\"]";
 execute(t->skin,code.c_str());
}
static void FinishResize(Target* t,bool persist){
 if(!t->resizeEdge)return;t->resizeEdge=0;ReleaseCapture();
 if(persist)Helper(t,L"--module-save-scale "+t->module+L" "+Number(t->currentScale));
}
'''
assert s.count(mark)==1;s=s.replace(mark,extra+'\n'+mark)
s=s.replace(' auto t=reinterpret_cast<Target*>(ref);',''' auto t=reinterpret_cast<Target*>(ref);
 if(msg==WM_APP+217){StartResize(t,(int)wp);return 0;}
 if(t->resizeEdge){
  if(msg==WM_MOUSEMOVE||msg==WM_LBUTTONUP){POINT at={GET_X_LPARAM(lp),GET_Y_LPARAM(lp)};ClientToScreen(h,&at);ResizeTo(t,at);if(msg==WM_LBUTTONUP)FinishResize(t,true);return 0;}
  if(msg==WM_CAPTURECHANGED){FinishResize(t,true);return 0;}
  if(msg==WM_KEYDOWN&&wp==VK_ESCAPE){FinishResize(t,false);return 0;}
 }
 if(!t->enableDrop)return DefSubclassProc(h,msg,wp,lp);''')
s=s.replace('if(slot>=0){ClearWheel(t);if(Occupied(t,slot)){t->pressed=slot;t->origin=pt;t->dragging=false;SetCapture(h);}return 0;}','''if(slot>=0){ClearWheel(t);if(Occupied(t,slot)){t->pressed=slot;t->origin=pt;t->dragging=false;SetCapture(h);return 0;}
   // Empty cells have no left-click action; permit Rainmeter's own move gesture.
   return DefSubclassProc(h,msg,wp,lp);
  }''')
s=s.replace(' t->helper=rs(rm,L"Helper",L"",TRUE);',''' t->enableDrop=rf(rm,L"EnableDrop",1)!=0;
 t->module=rs(rm,L"ModuleName",L"",TRUE);t->config=rs(rm,L"ConfigName",L"",TRUE);t->settings=rs(rm,L"SettingsFile",L"",TRUE);
 t->helper=rs(rm,L"Helper",L"",TRUE);''')
s=s.replace(' if(t->registered)DragAcceptFiles(t->hwnd,TRUE);',' if(t->registered&&t->enableDrop)DragAcceptFiles(t->hwnd,TRUE);')
s=s.replace('extern "C" __declspec(dllexport) double Update', '''extern "C" __declspec(dllexport) void ExecuteBang(void* data,LPCWSTR args){
 auto t=(Target*)data;std::wistringstream input(args?args:L"");std::wstring action;int edge=0;input>>action>>edge;
 if(action==L"resize")StartResize(t,edge);
}
extern "C" __declspec(dllexport) double Update''')
p.write_text(s,encoding='utf-8')
print('Per-module edge capture and empty-slot movement added to native source; not installed yet.')
