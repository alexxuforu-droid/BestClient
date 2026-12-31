// Isolated hosted Windows runner only. Observe actual Windows input at a separate test window.
using System;
using System.IO;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Linq;
using Hopline;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Threading;
class Clicks11{
 [DllImport("user32.dll")]static extern bool SetCursorPos(int x,int y);
 [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr hwnd);
 [DllImport("user32.dll")]static extern void keybd_event(byte key,byte scan,uint flags,UIntPtr info);
 [StructLayout(LayoutKind.Sequential)]struct Point11{public int x,y;}
 [DllImport("user32.dll")]static extern bool GetCursorPos(out Point11 p);
 [DllImport("user32.dll")]static extern bool ScreenToClient(IntPtr h,ref Point11 p);
 [DllImport("user32.dll")]static extern void mouse_event(uint flags,uint x,uint y,uint data,UIntPtr extra);
 static string root=AppDomain.CurrentDomain.BaseDirectory;
 static string events=Path.Combine(root,"events.txt");
 static Shell w;
 static BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 static object Get(string key){return typeof(Shell).GetField(key,flags).GetValue(w);}
 static object Call(string key,params object[] args){return typeof(Shell).GetMethod(key,flags).Invoke(w,args);}
 static void Log(string text){File.AppendAllText(Path.Combine(root,"click.txt"),text+Environment.NewLine);}
 static void Check(bool ok,string msg){if(!ok)throw new Exception(msg+" / "+Get("feedback"));Log("PASS "+msg);}
 static void Key(byte key){keybd_event(key,0,0,UIntPtr.Zero);keybd_event(key,0,2,UIntPtr.Zero);}
 static bool Active{get{return (bool)Get("clicking");}}
 static async Task Wait(Func<bool> test,string name){for(int i=0;i<60&&!test();i++)await Task.Delay(50);Check(test(),name);}
 static int Receiver(){
  var r=new Window{Title="Click receiver",Left=10,Top=140,Width=370,Height=260,WindowStyle=WindowStyle.None,Background=System.Windows.Media.Brushes.SteelBlue};
  var clock=Stopwatch.StartNew();
  r.SourceInitialized+=delegate{HwndSource.FromHwnd(new WindowInteropHelper(r).Handle).AddHook(delegate(IntPtr h,int m,IntPtr wp,IntPtr lp,ref bool handled){
   if(m==513||m==514||m==519||m==520)File.AppendAllText(events,clock.ElapsedMilliseconds+" "+m+" "+lp.ToInt64()+Environment.NewLine);
   return IntPtr.Zero;
  });};
  r.ShowDialog();return 0;
 }
 static async Task Artwork(){
  var opt=(Options)Get("opt");opt.client.offline=true;
  Func<string,string> cache=s=>(string)Call("CachePath10",s);
  Directory.CreateDirectory(Path.GetDirectoryName(cache("demo")));
  File.WriteAllText(cache("https://apis.roblox.com/universes/v1/places/123456/universe"),"{\"universeId\":42}");
  string url="https://tr.rbxcdn.com/fixture";
  File.WriteAllText(cache("https://thumbnails.roblox.com/v1/games/multiget/thumbnails?universeIds=42&countPerUniverse=1&size=768x432&format=Png&isCircular=false"),"{\"data\":[{\"universeId\":42,\"thumbnails\":[{\"imageUrl\":\""+url+"\"}]}]}");
  var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(BitmapSource.Create(16,9,96,96,PixelFormats.Bgr32,null,new byte[16*9*4],64)));
  using(var s=File.Create(cache(url)))encoder.Save(s);
  var tile=new Border();var item=new Item{rootPlaceId=123456};
  await (Task)Call("LoadArt11",item,tile,768,CancellationToken.None);
  Check(item.universeId==42&&tile.Background is ImageBrush,"place only resolves to a decoded game banner");
  var wrong=new Border();await (Task)Call("LoadArt11",new Item{rootPlaceId=77777},wrong,384,CancellationToken.None);
  Check(wrong.Background==null,"missing artwork never reuses unrelated image");
  opt.client.offline=false;
 }
 static async Task Exercise(){
  ((DispatcherTimer)Get("timer")).Stop();await Artwork();
  var opt=(Options)Get("opt");opt.Interval=250;opt.WheelSeconds=5;opt.Loops=0;opt.HotTools=true;opt.Sequence=false;opt.FocusClicks11=false;
  var me=new WindowInteropHelper(w).Handle;
  SetForegroundWindow(me);await Task.Delay(200);
  Call("StartClicks",true);Check(!Active,"unrelated foreground rejected");
  using(var p=Process.Start(Path.Combine(root,"RobloxPlayerBeta.exe"),"--fixture")){
   try{
    await Wait(()=>{p.Refresh();return p.MainWindowHandle!=IntPtr.Zero;},"receiver opened");
    var game=p.MainWindowHandle;
    SetForegroundWindow(game);SetCursorPos(164,246);
    await Wait(()=>GetForegroundWindow()==game&&(bool)Get("playKey"),"real F9 registered");
    await Task.Delay(250);Key(120);await Wait(()=>Active,"F9 captures first point and starts");
    await Task.Delay(550);SetForegroundWindow(me);SetCursorPos(520,312);
    await Wait(()=>GetForegroundWindow()==me,"switch to another window");
    await Task.Delay(5100);Check(Active&&GetForegroundWindow()==me,"background clicks preserve focus");
    Key(120);await Wait(()=>!Active,"global F9 stops");
    await Task.Delay(200);
    var a=File.ReadAllLines(events).Select(x=>x.Split(' ').Select(long.Parse).ToArray()).ToArray();
    int n=a.Count(x=>x[1]==513);Check(n>=16&&n<=26&&n==a.Count(x=>x[1]==514),"paired and spaced left clicks "+n);
    Check(a.All(x=>x[2]==a[0][2]),"all messages stay at captured point");
    Check(a.Count(x=>x[1]==519)==1&&a.Count(x=>x[1]==520)==1,"one actual middle press and release");
    long wheel=a.First(x=>x[1]==519)[0]-a[0][0];Check(wheel>=4600&&wheel<5400,"middle click timing "+wheel+" ms");
    for(int j=0;j<a.Length;j+=2)Check(a[j+1][1]==a[j][1]+1&&(j==0||a[j][0]-a[j-2][0]>=55),"pair "+j/2);
    Call("ClearPoints");opt.Sequence=true;opt.Loops=2;opt.WheelSeconds=0;opt.Play=114;opt.Capture=113;
    SetForegroundWindow(game);SetCursorPos(128,230);
    await Wait(()=>GetForegroundWindow()==game&&(bool)Get("captureKey"),"capture active");
    Call("RegisterTools",false);await Task.Delay(250);
    var points=(System.Collections.IList)Get("points");
    Key(113);await Wait(()=>points.Count==1,"F2 captured first point");
    SetCursorPos(205,265);opt.Button=1;opt.Interval=170;Key(113);await Wait(()=>points.Count==2,"F2 captured middle step");
    Key(114);await Wait(()=>Active,"custom F3 starts macro");
    await Wait(()=>!Active,"macro stops after two loops");await Task.Delay(250);
    var seq=File.ReadAllLines(events).Skip(a.Length).Select(line=>line.Split(' ').Select(long.Parse).ToArray()).ToArray();
    Check(seq.Select(x=>x[1]).SequenceEqual(new long[]{513,514,519,520,513,514,519,520}),"exact two loops and releases");
    Check(seq[0][2]!=seq[2][2]&&seq[0][2]==seq[4][2]&&seq[2][2]==seq[6][2],"independent macro positions");
    Check(seq[2][0]-seq[0][0]>=240&&seq[4][0]-seq[2][0]>=160,"per-point intervals respected");
    Call("ClearPoints");opt.Button=0;opt.Interval=250;opt.Loops=0;opt.Sequence=false;opt.Capture=119;opt.Play=120;Call("RegisterTools",false);
    int baseline=File.ReadAllLines(events).Length;
    // Explicit F2 capture must survive cursor movement before F3, Alt+Tab and real clicks elsewhere.
    int desktopClicks=0;
    var desktop=new Window{Title="Other application",Left=470,Top=174,Width=310,Height=230,WindowStyle=WindowStyle.None,Background=Brushes.Goldenrod};
    desktop.PreviewMouseDown+=delegate{desktopClicks++;};
    desktop.Show();var desk=new WindowInteropHelper(desktop).Handle;
    try{
     desktop.Activate();SetForegroundWindow(desk);
     await Wait(()=>GetForegroundWindow()==desk,"second window ready before switching");
     await Task.Delay(350);
     opt.Capture=113;opt.Play=114;SetForegroundWindow(game);SetCursorPos(143,219);
     await Wait(()=>GetForegroundWindow()==game&&(bool)Get("captureKey"),"receiver active before F2");Call("RegisterTools",false);
     var point=new Point11{x=143,y=219};Check(ScreenToClient(game,ref point),"map reference point");long expected=(point.y<<16)|point.x;
     Key(113);await Wait(()=>points.Count==1,"explicit point saved");
     SetCursorPos(285,292);Key(114);await Wait(()=>Active,"F3 keeps explicit point");
     await Task.Delay(350);
     Log("Before Alt+Tab foreground "+GetForegroundWindow()+" receiver "+game+" other "+desk+" client "+me);
     keybd_event(18,0,0,UIntPtr.Zero);
     try{await Task.Delay(120);Key(9);await Task.Delay(350);}finally{keybd_event(18,0,2,UIntPtr.Zero);}
     await Task.Delay(400);Log("After Alt+Tab foreground "+GetForegroundWindow());
     await Wait(()=>GetForegroundWindow()==desk,"Alt+Tab to second app");
     for(int i=0;i<8;i++){
      int x=535+i*17,y=260+i*8;SetCursorPos(x,y);
      if(i==2||i==6){mouse_event(2,0,0,0,UIntPtr.Zero);mouse_event(4,0,0,0,UIntPtr.Zero);}
      await Task.Delay(220);Point11 actual;
      Check(GetCursorPos(out actual)&&actual.x==x&&actual.y==y&&GetForegroundWindow()==desk&&Active,"cursor and focus unchanged "+i);
     }
     Key(114);await Wait(()=>!Active,"F3 stops from another app");await Task.Delay(180);
     var logged=File.ReadAllLines(events).Skip(baseline).Select(line=>line.Split(' ').Select(long.Parse).ToArray()).ToArray();
     Check(logged.Length>=12&&logged.Length%2==0&&logged.All(e=>e[2]==expected),"all background events landed on the original F2 point");
     Check(desktopClicks==2,"second window received exactly the two user clicks");
    }finally{desktop.Close();}
    Call("ClearPoints");opt.Capture=119;opt.Play=120;Call("RegisterTools",false);baseline=File.ReadAllLines(events).Length;
    opt.FocusClicks11=true;SetForegroundWindow(game);SetCursorPos(174,240);
    await Wait(()=>GetForegroundWindow()==game&&(bool)Get("playKey"),"focused mode ready");await Task.Delay(250);
    Key(120);await Wait(()=>Active,"focused mode starts");await Task.Delay(930);
    Check(File.ReadAllLines(events).Length>=baseline+4,"receiver observed focused window messages");
    SetCursorPos(505,302);await Wait(()=>!Active,"pointer leaving stops focused mode");
    await Task.Delay(150);
    var observed=File.ReadAllLines(events).Skip(baseline).Select(line=>line.Split(' ').Select(long.Parse).ToArray()).ToArray();
    Check(observed.Length%2==0&&observed.All(entry=>entry[2]==observed[0][2]),"moving away releases the held point on the receiver");
    SetCursorPos(175,240);await Task.Delay(200);Key(120);await Wait(()=>Active,"restart focused");
    SetForegroundWindow(me);await Wait(()=>!Active,"focus loss stops focused mode");
    SetForegroundWindow(game);await Wait(()=>GetForegroundWindow()==game&&(bool)Get("playKey"),"ready for emergency stop");
    await Task.Delay(200);Key(120);await Wait(()=>Active,"restart after focus loss");
    Key(118);await Wait(()=>!Active,"F7 emergency stop");
    int count=File.ReadAllLines(events).Length;await Task.Delay(500);Check(count==File.ReadAllLines(events).Length,"nothing after stop");
   }finally{if(!p.HasExited)p.CloseMainWindow();}
  }
 }
 [STAThread]static int Main(string[] args){
  if(Environment.GetEnvironmentVariable("RUNNER_ENVIRONMENT")!="github-hosted"||Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true")return 2;
  if(args.Length==1&&args[0]=="--fixture")return Receiver();
  var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
  var folder=Path.Combine(root,"profile");Directory.CreateDirectory(folder);w=new Shell(folder,false);bool started=false;
  w.ContentRendered+=async delegate{if(started)return;started=true;try{await Exercise();app.Shutdown(0);}catch(Exception ex){Log(ex.ToString());app.Shutdown(1);}};
  return app.Run(w);
 }
}
