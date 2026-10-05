from pathlib import Path
R=Path(__file__).resolve().parents[2];f=R/'src/Native/StardewDrop.cpp';s=f.read_text(encoding='utf-8');s=s.replace('bool enableDrop=true;std::wstring module,config,settings;','bool enableDrop=true;std::wstring module,config,settings,debug;')
s=s.replace('static void Receive(Target* t,HDROP drop){','''static void Trace(Target* t,UINT msg,LPARAM lp){
 if(t->debug.empty())return;POINT point={GET_X_LPARAM(lp),GET_Y_LPARAM(lp)};RECT r={};GetClientRect(t->hwnd,&r);
 std::ofstream f(t->debug,std::ios::app);f<<msg<<" point "<<point.x<<","<<point.y<<" width "<<r.right<<" slot "<<t->Slot(point)<<" pressed "<<t->pressed<<" drop "<<t->enableDrop<<"\\n";
}
static void Receive(Target* t,HDROP drop){''')
s=s.replace(' auto t=reinterpret_cast<Target*>(ref);',' auto t=reinterpret_cast<Target*>(ref);\n if(msg==WM_LBUTTONDOWN||msg==WM_LBUTTONUP||(msg==WM_MOUSEMOVE&&t->pressed>=0))Trace(t,msg,lp);')
s=s.replace(' t->enableDrop=rf(rm,L"EnableDrop",1)!=0;',' t->enableDrop=rf(rm,L"EnableDrop",1)!=0;t->debug=rs(rm,L"DebugFile",L"",TRUE);')
f.write_text(s,encoding='utf-8')
f=R/'tests/integration/input_regression.py';s=f.read_text(encoding='utf-8');s=s.replace("if mod=='Hotbar':c[native]['State']=str(T/'data/slots.tsv');c[native]['Inbox']=str(T/'data/inbox')","if mod=='Hotbar':c[native]['State']=str(T/'data/slots.tsv');c[native]['Inbox']=str(T/'data/inbox');c[native]['DebugFile']=str(T/'native-input.log')")
s=s.replace("assert state['slots'][0] is None and state['slots'][1]['entryId']=='drag-fixture'","print('NATIVE_TRACE='+ (T/'native-input.log').read_text(),flush=True);assert state['slots'][0] is None and state['slots'][1]['entryId']=='drag-fixture'")
f.write_text(s,encoding='utf-8')
