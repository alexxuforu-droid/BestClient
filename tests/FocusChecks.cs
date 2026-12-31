// Disposable hosted Windows VM only. No Roblox installation or credentials.
using System;
using System.IO;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;
using Hopline;
using System.Threading;
class FocusChecks {
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hwnd);
 [DllImport("user32.dll")] static extern bool SetCursorPos(int x,int y);
 [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(long xy);
 [DllImport("user32.dll")] static extern void mouse_event(uint flags,uint x,uint y,uint data,UIntPtr extra);
 [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hwnd,int message,IntPtr wp,IntPtr lp);
 [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint first,uint last,IntPtr module,Hook cb,uint process,uint thread,uint flags);
 [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr hook);
 delegate void Hook(IntPtr hook,uint evt,IntPtr hwnd,int obj,int child,uint tid,uint time);
 static Shell w;
 static Window island;
 static Process other;
 static bool started;
 static int steals,changes,observations;
 static bool measuring;
 static string root=AppDomain.CurrentDomain.BaseDirectory;
 static IntPtr otherHandle;
 static Hook watch=OnChange;
 static void OnChange(IntPtr hook,uint evt,IntPtr hwnd,int obj,int child,uint tid,uint time){
  if(measuring&&hwnd!=otherHandle){changes++;Log("Foreground changed to "+hwnd);}
 }
 static void Log(string text){File.AppendAllText(Path.Combine(root,"focus.txt"),text+Environment.NewLine);}
 static BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 static object Get(string key){return typeof(Shell).GetField(key,flags).GetValue(w);}
 static void Set(string key,object val){typeof(Shell).GetField(key,flags).SetValue(w,val);}
 static object Call(string key,params object[] args){return typeof(Shell).GetMethod(key,flags).Invoke(w,args);}
 static void Check(bool ok,string msg){if(!ok)throw new Exception(msg);Log("PASS "+msg);}
 static async Task Observe(int ms){
  var sw=Stopwatch.StartNew();
  do{
   if(GetForegroundWindow()!=otherHandle)throw new Exception("Foreground lost at "+sw.ElapsedMilliseconds+" ms to "+GetForegroundWindow()+" island "+new WindowInteropHelper(island).Handle+" main "+new WindowInteropHelper(w).Handle);
   observations++;
   await Task.Delay(12);
  }while(sw.ElapsedMilliseconds<ms);
 }
 static async Task Budget105(string mode,int n){
  await Task.Delay(6000);using(var p=Process.GetCurrentProcess()){
   var watch=Stopwatch.StartNew();var start=p.TotalProcessorTime;double peak=0,sum=0;
   for(int i=0;i<n;i++){await Task.Delay(1000);p.Refresh();double size=p.WorkingSet64/1048576d;sum+=size;peak=Math.Max(peak,size);}
   Log(String.Format("BUDGET {0} mean {1:F2} MiB peak {2:F2} private {3:F2} CPU {4:F3}% one core",mode,sum/n,peak,p.PrivateMemorySize64/1048576d,100*(p.TotalProcessorTime-start).TotalMilliseconds/watch.Elapsed.TotalMilliseconds));
  }
 }
 static async Task Exercise(){
  Check((int)Get("view")==0,"classic server startup");await Budget105("Servers",30);
  w.WindowState=WindowState.Minimized;await Budget105("Minimized",15);
  Check(w.WindowState==WindowState.Minimized,"stayed minimized");
  w.WindowState=WindowState.Normal;w.Activate();
  await Task.Delay(1200);
  ((DispatcherTimer)Get("timer")).Stop();
   Call("Switch",42,"");await Task.Delay(950);
   Check(Get("dispose11")!=null&&Get("atlasFrozen11")!=null,"real 3D atlas becomes a static image");
   Call("Switch",0,"");await Task.Delay(200);
   Check(Get("dispose11")==null&&Get("atlasFrozen11")==null,"atlas scene released on navigation");
   Call("Widget105");Check(((Window)Get("widget105")).IsVisible,"desktop widget visible");
   Call("Widget105");Check(Get("widget105")==null,"desktop widget releases");
   Call("Arcade105");Check(((Window)Get("game105")).IsVisible,"loading game opens on request");
   Call("Tick105");Check(Get("game105")==null,"loading game clears without active join");
   Call("Overlay10");Check(Get("overlay10")==null,"overlay ignores non-game foreground");
   Call("PresentOverlay10","Test experience");
   var overlay=(Window)Get("overlay10");Check(overlay!=null&&overlay.IsVisible&&overlay.Topmost&&overlay.ActualWidth>300,"game overlay layout");
   Call("Overlay10");Check(Get("overlay10")==null,"overlay dismisses and releases");
   Call("Big10");Check((bool)Get("big10")&&w.WindowState==WindowState.Maximized,"Big Picture enters");
   Call("Big10");Check(!(bool)Get("big10")&&!((DispatcherTimer)Get("pad10")).IsEnabled,"controller timer stops on exit");
  island=(Window)Get("island");
  Check(island!=null&&island.IsVisible,"visible island");
  w.Activated+=delegate{if(measuring)steals++;};
  island.Activated+=delegate{if(measuring)steals++;};
  other=Process.Start(new ProcessStartInfo(Assembly.GetExecutingAssembly().Location,"--control"){UseShellExecute=false});
  for(int n=0;n<60&&otherHandle==IntPtr.Zero;n++){
   await Task.Delay(100);other.Refresh();otherHandle=other.MainWindowHandle;
  }
  var hook=SetWinEventHook(3,3,IntPtr.Zero,watch,0,0,0);
  Check(hook!=IntPtr.Zero,"foreground hook installed");
  try{
   SetForegroundWindow(otherHandle);await Task.Delay(400);
   Log("control="+otherHandle+" foreground="+GetForegroundWindow());
   Check(otherHandle!=IntPtr.Zero&&GetForegroundWindow()==otherHandle,"control owns foreground");
   var ih=new WindowInteropHelper(island).Handle;
   measuring=true;
   Check(SendMessage(ih,0x21,ih,(IntPtr)0x02010001)==(IntPtr)3,"island declines mouse activation");
   Set("place","123");
   ((TextBox)Get("input")).Text="123";
   Call("ReadIsland");
   Call("Morph",true,true);await Observe(500);
   Call("Morph",false,true);await Observe(500);
   // Drive the displayed island using the detached server source only for this click.
   var button=(Button)Get("quickButton");
   var testRoom=new Room{id=Guid.NewGuid().ToString(),maxPlayers=25,playing=3,ping=30};
   Func<string,int,string,CancellationToken,Task<Hopline.Page>> fake=(game,sort,cursor,ct)=>Task.FromResult(new Hopline.Page{data=new System.Collections.Generic.List<Room>{testRoom}});
   Set("PreviewFreshPage",fake);
   Set("preview",true);
   Check(button.IsVisible&&button.IsEnabled&&button.ActualWidth>0,"visible enabled island button");
   var point=button.PointToScreen(new Point(button.ActualWidth/2,button.ActualHeight/2));
   int x=(int)point.X,y=(int)point.Y;
   if(SetCursorPos(x,y)&&WindowFromPoint(((long)y<<32)|(uint)x)==ih){
    mouse_event(2,0,0,0,UIntPtr.Zero);mouse_event(4,0,0,0,UIntPtr.Zero);
    Log("Native pointer input");
   }else{
    throw new Exception("Desktop pointer unavailable");

   }
   await Observe(600);
   Check((string)Get("pending")==testRoom.id,"island click selected the fixture server without activation");
   Set("preview",false);Set("pending",null);Set("PreviewFreshPage",null);Set("lastLaunch",-30000L);
   Call("ReadIsland");await Observe(500);
   var sw=Stopwatch.StartNew();
   using(var process=Process.GetCurrentProcess()){
    var start=process.TotalProcessorTime;
    long peak=0;
    for(int n=0;n<6;n++){
     string id=Guid.NewGuid().ToString();
     bool timed=n%2==1;
     var pick=new Room{id=id,playing=3,maxPlayers=20,ping=30};
     ((History)Get("history")).Reserve("123",id);
     Call("Launch","123",pick,timed,true);
     Check((string)Get("pending")==id&&((TextBlock)Get("capsule")).Text.StartsWith("Hopping"),"pending state "+n);
     await Observe(950);
     var proof=Path.Combine(root,id+".received");
     for(int tries=0;tries<40&&!File.Exists(proof);tries++)await Observe(100);
     Log("Expected "+Browser.Link("123",id,false));
     Check(File.Exists(proof)&&String.Equals(File.ReadAllText(proof).TrimEnd('/'),Browser.Link("123",id,false),StringComparison.OrdinalIgnoreCase),"test player received exact "+(timed?"timed":"manual")+" URI");
     Check(w.WindowState==WindowState.Minimized,"main window stays minimized");
     var live=(Session)typeof(Shell).GetProperty("live",flags).GetValue(w,null);
     live.active=live.accepted=true;live.place="123";live.job=id;live.serial++;
     Call("Complete",id);
     await Observe(750);
     process.Refresh();peak=Math.Max(peak,process.WorkingSet64);
    }
    Log(String.Format("BURST {0:F1}s six handoffs, one-core CPU {1:F3}%, peak sampled working set {2:F1} MiB",sw.Elapsed.TotalSeconds,100*(process.TotalProcessorTime-start).TotalMilliseconds/sw.Elapsed.TotalMilliseconds,peak/1048576.0));
   }
   Check(steals==0&&changes==0,"zero app activations or foreground changes across "+observations+" foreground observations");
   // Negative control proves both observers can detect an activation.
   w.WindowState=WindowState.Normal;SetForegroundWindow(new WindowInteropHelper(w).Handle);w.Activate();await Task.Delay(400);
   Check(steals>0&&changes>0,"deliberate activation detected by both observers");
  }finally{measuring=false;UnhookWinEvent(hook);}
 }
 [STAThread] static int Main(string[] args){
  if(Environment.GetEnvironmentVariable("RUNNER_ENVIRONMENT")!="github-hosted"||Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true")return 2;
  if(args.Length==1&&args[0]=="--control"){
   var control=new Window{Title="Foreground control",Width=350,Height=230,Top=260,Left=10,Content=new TextBox{Text="Keep input here"}};
   control.ShowDialog();return 0;
  }
  if(args.Length==1){
   Log("Stub received "+args[0]);
   Guid job;var parts=args[0].TrimEnd('/').Split('=');
   if(parts.Length!=3||!Guid.TryParseExact(parts[2],"D",out job))return 3;
   File.WriteAllText(Path.Combine(root,job+".received"),args[0]);return 0;
  }
  var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
  var folder=Path.Combine(root,"profile");Directory.CreateDirectory(folder);
  w=new Shell(folder,false);
  w.ContentRendered+=async delegate{
   if(started)return;started=true;
   try{await Exercise();app.Shutdown(0);}
   catch(Exception ex){Log(ex.ToString());app.Shutdown(1);}
  };
  try{return app.Run(w);}finally{if(other!=null&&!other.HasExited)other.CloseMainWindow();}
 }
}
