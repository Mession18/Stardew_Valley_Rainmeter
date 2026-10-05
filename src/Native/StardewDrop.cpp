// StardewUI file-drop bridge: Windows messages, no COM drag loop or keyboard hooks.
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include <commctrl.h>
#include <shellapi.h>
#include <objbase.h>
#include <string>
#include <vector>
#include <algorithm>
#include <fstream>
#include <sstream>
#include <windowsx.h>
#include <cmath>
#include <iomanip>
using ReadStringT=LPCWSTR(__stdcall*)(void*,LPCWSTR,LPCWSTR,BOOL);
using ReadFormulaT=double(__stdcall*)(void*,LPCWSTR,double);
using GetT=void*(__stdcall*)(void*,int);
using LogT=void(__stdcall*)(void*,int,LPCWSTR);
using ExecuteT=void(__stdcall*)(void*,LPCWSTR);
static ExecuteT execute;
static HMODULE pinnedModule=nullptr;
static ReadStringT rs; static ReadFormulaT rf; static GetT rg; static LogT rl;
struct Target {
 HWND hwnd=nullptr; void* rm=nullptr;
 bool registered=false,previousAccept=false;
 std::wstring helper,inbox,state; void* skin=nullptr;
 int pressed=-1,hover=-1; bool dragging=false; POINT origin={};
 int wheelRemainder=0,queuedSteps=0; UINT_PTR wheelTimer=0; ULONGLONG lastWheel=0;
 bool enableDrop=true;std::wstring module,config,settings;
 int resizeEdge=0;RECT resizeStart={};POINT resizeOrigin={};double resizeScale=1,currentScale=1,dpi=1;
 int left=12,top=12,step=48,width=600;
 int Slot(POINT p) const {
  RECT r={};GetClientRect(hwnd,&r);
  double scale=r.right>0 ? double(r.right)/width : 1.0;
  double x=p.x/scale,y=p.y/scale;
  if(y<top||y>=top+step||x<left||x>=left+12*step)return -1;
  return int((x-left)/step);
 }
};
static void Receive(Target* t,HDROP drop){
 POINT point={};DragQueryPoint(drop,&point);int ix=t->Slot(point);
 UINT count=DragQueryFileW(drop,0xffffffff,nullptr,0);
 std::wstring paths;
 if(ix>=0&&count<=100){
  for(UINT i=0;i<count;i++){
   UINT len=DragQueryFileW(drop,i,nullptr,0);
   std::vector<wchar_t> buf(len+1);
   if(len&&DragQueryFileW(drop,i,buf.data(),len+1)){
    paths.append(buf.data(),len);paths.push_back(L'\0');
   }
  }
 }
 DragFinish(drop);
 if(paths.empty())return;
 GUID id={};if(FAILED(CoCreateGuid(&id)))return;
 wchar_t guid[40];StringFromGUID2(id,guid,40);
 CreateDirectoryW(t->inbox.c_str(),nullptr);
 std::wstring path=t->inbox+L"\\drop-"+guid+L".bin";
 HANDLE h=CreateFileW(path.c_str(),GENERIC_WRITE,0,nullptr,CREATE_NEW,FILE_ATTRIBUTE_NORMAL,nullptr);
 if(h==INVALID_HANDLE_VALUE)return;
 DWORD n=0;WORD bom=0xfeff;DWORD size=DWORD(paths.size()*sizeof(wchar_t));
 bool ok=WriteFile(h,&bom,2,&n,nullptr)&&n==2;
 ok=ok&&WriteFile(h,paths.data(),size,&n,nullptr)&&n==size;CloseHandle(h);
 if(!ok){DeleteFileW(path.c_str());return;}
 std::wstring args=L"--drop "+std::to_wstring(ix+1)+L" \""+path+L"\"";
 auto result=ShellExecuteW(t->hwnd,L"open",t->helper.c_str(),args.c_str(),nullptr,SW_SHOWNORMAL);
 if((INT_PTR)result<=32){DeleteFileW(path.c_str());if(rl)rl(t->rm,1,L"StardewUI file-drop helper could not start.");}
}
static bool Occupied(Target* t,int slot){
 if(slot<0||slot>=12)return false;
 std::ifstream f(t->state);std::string line;
 while(std::getline(f,line)){std::istringstream row(line);int index;std::string value;if(row>>index>>value && index==slot+1)return value=="1";}
 return false;
}
static void Helper(Target* t,const std::wstring& args){
 ShellExecuteW(t->hwnd,L"open",t->helper.c_str(),args.c_str(),nullptr,SW_SHOWNORMAL);
}
static void Highlight(Target* t,int slot){
 if(t->hover==slot)return;t->hover=slot;if(!execute||!t->skin)return;
 std::wstring cmd=slot<0?L"[!HideMeter DragTarget][!Redraw]":L"[!SetOption DragTarget X "+std::to_wstring(t->left+slot*t->step)+L"][!ShowMeter DragTarget][!UpdateMeter DragTarget][!Redraw]";
 execute(t->skin,cmd.c_str());
}

static std::wstring Number(double value){std::wostringstream s;s.imbue(std::locale::classic());s<<std::fixed<<std::setprecision(6)<<value;return s.str();}
static bool Movable(Target* t){return GetPrivateProfileIntW(t->config.c_str(),L"Draggable",1,t->settings.c_str())!=0;}
static int ResizeEdge(Target* t,POINT pt){
 RECT r={};GetClientRect(t->hwnd,&r);if(!PtInRect(&r,pt))return 0;
 double scale=rf(t->rm,L"Scale",1),logical=rf(t->rm,L"LogicalWidth",600);
 double dpi=r.right/std::max(1.0,logical*scale);
 if(dpi<=0)return 0;
 double x=pt.x/dpi,y=pt.y/dpi,w=r.right/dpi,height=r.bottom/dpi;
 if(y<8){if(x<8)return 4;if(x>=w-8)return 5;if(y<6)return 3;}
 if(y>=height-8){if(x<8)return 7;if(x>=w-8)return 8;if(y>=height-6)return 6;}
 if(x<6)return 1;if(x>=w-6)return 2;return 0;
}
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

// Hotbar hover wheel v12: no global hook, high-resolution deltas accumulate.
static void ClearWheel(Target* t){
 if(t->wheelTimer&&IsWindow(t->hwnd))KillTimer(t->hwnd,t->wheelTimer);
 t->wheelTimer=0;t->wheelRemainder=0;t->queuedSteps=0;
}
static LRESULT CALLBACK DropProc(HWND h,UINT msg,WPARAM wp,LPARAM lp,UINT_PTR id,DWORD_PTR ref){
 auto t=reinterpret_cast<Target*>(ref);
 if(msg==WM_APP+217){StartResize(t,(int)wp);return 0;}
 if(t->resizeEdge){
  if(msg==WM_MOUSEMOVE||msg==WM_LBUTTONUP){POINT at={};GetCursorPos(&at);ResizeTo(t,at);if(msg==WM_LBUTTONUP)FinishResize(t,true);return 0;}
  if(msg==WM_CAPTURECHANGED){FinishResize(t,true);return 0;}
  if(msg==WM_KEYDOWN&&wp==VK_ESCAPE){FinishResize(t,false);return 0;}
 }
 if(!t->module.empty()&&(msg==WM_NCHITTEST||msg==WM_LBUTTONDOWN)){
  POINT pt={GET_X_LPARAM(lp),GET_Y_LPARAM(lp)};
  if(msg==WM_NCHITTEST)ScreenToClient(h,&pt);
  int edge=ResizeEdge(t,pt);
  if(edge){if(msg==WM_LBUTTONDOWN)StartResize(t,edge);return msg==WM_NCHITTEST?HTCLIENT:0;}
 }
 if(!t->enableDrop){if(msg==WM_NCDESTROY){RemoveWindowSubclass(h,DropProc,id);t->registered=false;t->hwnd=nullptr;}return DefSubclassProc(h,msg,wp,lp);}
 // Rainmeter returns HTCAPTION for draggable areas before WM_LBUTTONDOWN.
 // Populated slots must stay client input so dragging moves the icon, not the bar.
 if(msg==WM_NCHITTEST){POINT pt={GET_X_LPARAM(lp),GET_Y_LPARAM(lp)};ScreenToClient(h,&pt);int slot=t->Slot(pt);if(slot>=0&&Occupied(t,slot))return HTCLIENT;}
 if(msg==WM_NCRBUTTONUP){POINT pt={GET_X_LPARAM(lp),GET_Y_LPARAM(lp)};ScreenToClient(h,&pt);int slot=t->Slot(pt);if(slot>=0){Helper(t,L"--context "+std::to_wstring(slot+1));return 0;}}
 if(msg==WM_DROPFILES){Receive(t,reinterpret_cast<HDROP>(wp));return 0;}
 if(msg==WM_MOUSEWHEEL){
  POINT pt={GET_X_LPARAM(lp),GET_Y_LPARAM(lp)};ScreenToClient(h,&pt);
  RECT rect={};GetClientRect(h,&rect);double scale=rect.right>0?double(rect.right)/t->width:1.0;
  double x=pt.x/scale,y=pt.y/scale;
  bool onBar=x>=0&&x<t->width&&y>=t->top-12&&y<t->top+t->step+12;
  bool onTabs=t->top>=36&&x>=200&&x<400&&y>=0&&y<28;
  if(!PtInRect(&rect,pt)||(!onBar&&!onTabs))return DefSubclassProc(h,msg,wp,lp);
  if(t->pressed>=0||t->dragging||(GET_KEYSTATE_WPARAM(wp)&MK_LBUTTON)){ClearWheel(t);return 0;}
  ULONGLONG now=GetTickCount64();if(now-t->lastWheel>500)t->wheelRemainder=0;t->lastWheel=now;
  t->wheelRemainder+=GET_WHEEL_DELTA_WPARAM(wp);
  int steps=-(t->wheelRemainder/WHEEL_DELTA);t->wheelRemainder%=WHEEL_DELTA;
  if(steps){
   t->queuedSteps=(t->queuedSteps+steps)%3;
   if(t->wheelTimer)KillTimer(h,t->wheelTimer);t->wheelTimer=0;
   if(t->queuedSteps)t->wheelTimer=SetTimer(h,(UINT_PTR)t,60,nullptr);
  }
  return 0;
 }
 if(msg==WM_TIMER&&t->wheelTimer&&wp==t->wheelTimer){
  int steps=t->queuedSteps;KillTimer(h,t->wheelTimer);t->wheelTimer=0;t->queuedSteps=0;
  if(steps&&t->pressed<0&&!t->dragging)Helper(t,L"--hotbar-step "+std::to_wstring(steps));
  return 0;
 }
 if(msg==WM_LBUTTONDOWN||msg==WM_LBUTTONDBLCLK){
  POINT pt={GET_X_LPARAM(lp),GET_Y_LPARAM(lp)};int slot=t->Slot(pt);
  if(slot>=0){ClearWheel(t);if(Occupied(t,slot)){t->pressed=slot;t->origin=pt;t->dragging=false;SetCapture(h);return 0;}
   // Empty cells have no left-click action; permit Rainmeter's own move gesture.
   return DefSubclassProc(h,msg,wp,lp);
  }
 }
 if(msg==WM_MOUSEMOVE&&t->pressed>=0){
  POINT pt={GET_X_LPARAM(lp),GET_Y_LPARAM(lp)};
  if(abs(pt.x-t->origin.x)>=GetSystemMetrics(SM_CXDRAG)||abs(pt.y-t->origin.y)>=GetSystemMetrics(SM_CYDRAG))t->dragging=true;
  if(t->dragging){Highlight(t,t->Slot(pt));SetCursor(LoadCursorW(nullptr,MAKEINTRESOURCEW(32646)));}return 0;
 }
 if(msg==WM_LBUTTONUP&&t->pressed>=0){
  POINT pt={GET_X_LPARAM(lp),GET_Y_LPARAM(lp)};int from=t->pressed,to=t->Slot(pt);bool moved=t->dragging;
  t->pressed=-1;t->dragging=false;ReleaseCapture();Highlight(t,-1);
  if(moved){if(to>=0&&to!=from)Helper(t,L"--swap "+std::to_wstring(from+1)+L" "+std::to_wstring(to+1));}
  else if(to==from)Helper(t,L"--slot-click "+std::to_wstring(from+1));return 0;
 }
 if(msg==WM_CAPTURECHANGED){t->pressed=-1;t->dragging=false;Highlight(t,-1);}
 if(msg==WM_RBUTTONUP){POINT pt={GET_X_LPARAM(lp),GET_Y_LPARAM(lp)};int slot=t->Slot(pt);if(slot>=0){Helper(t,L"--context "+std::to_wstring(slot+1));return 0;}}

 if(msg==WM_NCDESTROY){ClearWheel(t);RemoveWindowSubclass(h,DropProc,id);t->registered=false;t->hwnd=nullptr;}
 return DefSubclassProc(h,msg,wp,lp);
}
extern "C" __declspec(dllexport) void Initialize(void** data,void* rm){
 // A forwarded window message can unload a skin before DefSubclassProc returns.
 // Pin callback code until Rainmeter exits; native binary updates require restart.
 GetModuleHandleExW(GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS|GET_MODULE_HANDLE_EX_FLAG_PIN,reinterpret_cast<LPCWSTR>(&Initialize),&pinnedModule);
 auto m=GetModuleHandleW(L"Rainmeter.dll");
 rs=(ReadStringT)GetProcAddress(m,"RmReadString");rf=(ReadFormulaT)GetProcAddress(m,"RmReadFormula");
 rg=(GetT)GetProcAddress(m,"RmGet");rl=(LogT)GetProcAddress(m,"RmLog");execute=(ExecuteT)GetProcAddress(m,"RmExecute");
 auto t=new Target();*data=t;t->rm=rm;if(rg){t->hwnd=(HWND)rg(rm,4);t->skin=rg(rm,1);}
 if(t->hwnd)t->previousAccept=(GetWindowLongPtrW(t->hwnd,GWL_EXSTYLE)&WS_EX_ACCEPTFILES)!=0;
}
extern "C" __declspec(dllexport) void Reload(void* data,void* rm,double* max){
 auto t=(Target*)data;*max=1;if(!pinnedModule||!rs||!rf||!IsWindow(t->hwnd))return;
 t->enableDrop=rf(rm,L"EnableDrop",1)!=0;
 t->module=rs(rm,L"ModuleName",L"",TRUE);t->config=rs(rm,L"ConfigName",L"",TRUE);t->settings=rs(rm,L"SettingsFile",L"",TRUE);
 t->helper=rs(rm,L"Helper",L"",TRUE);t->inbox=rs(rm,L"Inbox",L"",TRUE);t->state=rs(rm,L"State",L"",TRUE);
 t->left=(int)rf(rm,L"Left",12);t->top=(int)rf(rm,L"Top",12);
 t->step=std::max(1,(int)rf(rm,L"Step",48));t->width=std::max(1,(int)rf(rm,L"Width",600));
 if(!t->registered)t->registered=!!SetWindowSubclass(t->hwnd,DropProc,(UINT_PTR)t,(DWORD_PTR)t);
 if(t->registered&&t->enableDrop)DragAcceptFiles(t->hwnd,TRUE);
 if(!t->registered&&rl)rl(rm,1,L"StardewUI file-drop registration failed. Right-click slots remains available.");
}
extern "C" __declspec(dllexport) void ExecuteBang(void* data,LPCWSTR args){
 auto t=(Target*)data;std::wistringstream input(args?args:L"");std::wstring action;int edge=0;input>>action>>edge;
 if(action==L"resize")StartResize(t,edge);
}
extern "C" __declspec(dllexport) double Update(void* data){return ((Target*)data)->registered?1.0:0.0;}
extern "C" __declspec(dllexport) LPCWSTR GetString(void* data){return ((Target*)data)->registered?L"ready":L"unavailable";}
extern "C" __declspec(dllexport) void Finalize(void* data){
 auto t=(Target*)data;ClearWheel(t);
 if(t->registered&&IsWindow(t->hwnd)){DragAcceptFiles(t->hwnd,t->previousAccept);RemoveWindowSubclass(t->hwnd,DropProc,(UINT_PTR)t);}
 delete t;
}
