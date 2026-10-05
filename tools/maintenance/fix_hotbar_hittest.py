from pathlib import Path
R=Path(__file__).resolve().parents[2];f=R/'src/Native/StardewDrop.cpp';s=f.read_text(encoding='utf-8')
needle=' if(msg==WM_DROPFILES){Receive(t,reinterpret_cast<HDROP>(wp));return 0;}'
insert=''' // Rainmeter returns HTCAPTION for draggable areas before WM_LBUTTONDOWN.
 // Populated slots must stay client input so dragging moves the icon, not the bar.
 if(msg==WM_NCHITTEST){POINT pt={GET_X_LPARAM(lp),GET_Y_LPARAM(lp)};ScreenToClient(h,&pt);int slot=t->Slot(pt);if(slot>=0&&Occupied(t,slot))return HTCLIENT;}
 if(msg==WM_NCRBUTTONUP){POINT pt={GET_X_LPARAM(lp),GET_Y_LPARAM(lp)};ScreenToClient(h,&pt);int slot=t->Slot(pt);if(slot>=0){Helper(t,L"--context "+std::to_wstring(slot+1));return 0;}}
'''
assert s.count(needle)==1;s=s.replace(needle,insert+needle);s=s.replace('if(msg==WM_LBUTTONDOWN){','if(msg==WM_LBUTTONDOWN||msg==WM_LBUTTONDBLCLK){');f.write_text(s,encoding='utf-8')
print('Occupied slots now override HTCAPTION; empty cells still move the bar, and right-click retains entry menus.')
