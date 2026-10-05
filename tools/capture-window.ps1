param([long]$Handle, [string]$Output)
Add-Type -AssemblyName System.Drawing
Add-Type -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
public static class StardewCapture {
 [StructLayout(LayoutKind.Sequential)] struct Rect {public int L,T,R,B;}
 [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out Rect r);
 [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h,IntPtr dc,uint flags);
 [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
 public static void Save(long handle,string path){
  SetProcessDPIAware();Rect r;if(!GetWindowRect(new IntPtr(handle),out r))throw new Exception("Window missing");
  using(var b=new Bitmap(r.R-r.L,r.B-r.T))using(var g=Graphics.FromImage(b)){
   var dc=g.GetHdc();bool ok;try{ok=PrintWindow(new IntPtr(handle),dc,2);}finally{g.ReleaseHdc(dc);}
   if(!ok)throw new Exception("PrintWindow failed");b.Save(path,ImageFormat.Png);
  }
 }
}
'@ -ReferencedAssemblies System.Drawing
[StardewCapture]::Save($Handle,$Output)
Write-Output "Captured project window to $Output"
