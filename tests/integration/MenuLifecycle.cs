// Isolated regression: exercise the actual editor control without global input.
using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Drawing;
using System.Reflection;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;
class MenuLifecycleRegression {
 const BindingFlags Hidden=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
 static Assembly app;static string root;static List<string> errors=new List<string>();static int cycles;
 delegate bool EnumWindow(IntPtr hwnd,IntPtr value);
 [DllImport("user32.dll")]static extern bool EnumThreadWindows(uint thread,EnumWindow callback,IntPtr data);
 [DllImport("kernel32.dll")]static extern uint GetCurrentThreadId();
 [DllImport("user32.dll")]static extern bool SetProcessDPIAware();
 static Exception Unwrap(Exception e){while(e is TargetInvocationException&&e.InnerException!=null)e=e.InnerException;return e;}
 static void Call(object target,string method,params object[] args){target.GetType().GetMethod(method,Hidden).Invoke(target,args);}
 static void Log(string text){File.AppendAllText(Path.Combine(root,"result.txt"),text+Environment.NewLine,Encoding.UTF8);Console.WriteLine(text);}
 static ContextMenuStrip Menu(){ContextMenuStrip found=null;EnumThreadWindows(GetCurrentThreadId(),(h,d)=>{var m=Control.FromHandle(h) as ContextMenuStrip;if(m!=null&&!m.IsDisposed&&m.Visible)found=m;return true;},IntPtr.Zero);if(found==null)throw new Exception("No visible menu from this test thread.");return found;}
 static System.Collections.Generic.IEnumerable<Control> Descendants(Control p){foreach(Control c in p.Controls){yield return c;foreach(var n in Descendants(c))yield return n;}}
 static Control Choice(Form f){var all=Descendants(f).Where(c=>c.GetType().Name=="WoodChoice").ToArray();return all.FirstOrDefault(c=>c.Name=="TimingMode")??all.Single();}
 static void Open(Control c){c.FindForm().Activate();c.Focus();Application.DoEvents();Call(c,"OnMouseUp",new MouseEventArgs(MouseButtons.Left,1,20,20,0));Application.DoEvents();}
 static object Item(){var item=Activator.CreateInstance(app.GetType("TaskItem"));item.GetType().GetField("text").SetValue(item,"隔离菜单测试：不会修改真实任务");return item;}
 static Form Editor(){return (Form)Activator.CreateInstance(app.GetType("TaskEditor"),new object[]{Item()});}
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
 [STAThread]static int Main(string[] args){
  root=args[1];Directory.CreateDirectory(root);File.WriteAllText(Path.Combine(root,"result.txt"),"");bool baseline=args.Length>2&&args[2]=="baseline";
  SetProcessDPIAware();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
  Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);Application.ThreadException+=(s,e)=>{errors.Add(e.Exception.ToString());};
  try{
   app=Assembly.LoadFrom(args[0]);var store=app.GetType("Store");store.GetMethod("Init").Invoke(null,new object[]{root});
   store.GetField("Images").SetValue(null,Path.GetFullPath(Path.Combine(Path.GetDirectoryName(args[0]),"..","Images")));
   app.GetType("PixelFont").GetMethod("Load").Invoke(null,null);
   if(baseline){using(var f=Editor()){f.Show();Application.DoEvents();Open(Choice(f));var menu=Menu();try{menu.Close(ToolStripDropDownCloseReason.AppClicked);Application.DoEvents();}catch(Exception e){errors.Add(Unwrap(e).ToString());}}Check(errors.Count>0,"Baseline did not reproduce; do not report it reproduced.");Log("BASELINE REPRODUCED\n"+String.Join("\n",errors));return 0;}
   ExerciseEditor();ExerciseWeather();Check(errors.Count==0,"UI exception(s): "+String.Join("\n",errors));
   Log("PASS: "+cycles+" open/close/select cycles, all four modes, weather selector, owner disposal and saved values; no UI exceptions. Isolated data only.");return 0;
  }catch(Exception e){Log("FAIL: "+Unwrap(e));return 1;}
 }
 static void ExerciseEditor(){
  ContextMenuStrip last=null;
  using(var f=Editor()){
   f.Show();Application.DoEvents();var c=Choice(f);
   var reasons=new[]{ToolStripDropDownCloseReason.AppClicked,ToolStripDropDownCloseReason.AppFocusChange,ToolStripDropDownCloseReason.Keyboard,ToolStripDropDownCloseReason.CloseCalled};
   for(int i=0;i<40;i++){Log("editor cycle "+i);
    Open(c);var menu=Menu();if(last!=null)Check(Object.ReferenceEquals(last,menu),"Menu should be reused by its owner.");last=menu;
    if(i%2==0){int selected=(i/2)%4;menu.Items[selected].PerformClick();Check((int)c.GetType().GetProperty("SelectedIndex").GetValue(c)==selected,"Wrong timing mode selected.");}
    if(menu.Visible)menu.Close(reasons[i%reasons.Length]);Application.DoEvents();
    Check(!menu.IsDisposed,"Menu was disposed while its owner was alive.");cycles++;
   }
   using(var bitmap=new Bitmap(f.Width,f.Height)){f.DrawToBitmap(bitmap,new Rectangle(0,0,bitmap.Width,bitmap.Height));bitmap.Save(Path.Combine(root,"editor-after-cycles.png"));}
   Open(c);last=Menu();f.Close();Application.DoEvents();
  }
  Check(last.IsDisposed,"Owner disposal should release its menu.");Log("PASS: editor menu reuses safely and owner disposal releases resources.");
  foreach(string mode in new[]{"none","countdown","pomodoro","deadline"}){
   using(var f=Editor()){
    f.Show();Application.DoEvents();var c=Choice(f);Open(c);var menu=Menu();int index=Array.IndexOf(new[]{"none","countdown","pomodoro","deadline"},mode);
    menu.Items[index].PerformClick();if(menu.Visible)menu.Close(ToolStripDropDownCloseReason.ItemClicked);Application.DoEvents();Call(f,"Save");
    var value=f.GetType().GetField("Value").GetValue(f);Check(value!=null,"Editor did not save.");Check((string)value.GetType().GetField("mode").GetValue(value)==mode,"Saved mode differs from selection.");
    Check((string)value.GetType().GetField("text").GetValue(value)=="隔离菜单测试：不会修改真实任务","Draft text changed unexpectedly.");cycles++;
   }
  }
  Log("PASS: all four mode selections save correct values and preserve draft text.");
 }
 static void ExerciseWeather(){
  ContextMenuStrip last=null;
  using(var f=(Form)Activator.CreateInstance(app.GetType("WeatherDialog"))){
   f.Show();Application.DoEvents();var c=Choice(f);
   for(int i=0;i<20;i++){
    Open(c);last=Menu();last.Items[i%3].PerformClick();if(last.Visible)last.Close(ToolStripDropDownCloseReason.ItemClicked);Application.DoEvents();
    Check(!last.IsDisposed,"Weather selector disposed its menu during close.");cycles++;
   }
   f.Close();Application.DoEvents();
  }
  Check(last.IsDisposed,"Weather owner failed to release its menu.");Log("PASS: shared weather selector closes/reopens and releases on form disposal.");
 }
}
