using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Path=System.IO.Path;
namespace Hopline {
 using System.Runtime.InteropServices;
 public class Night9 {
  public int game,mic,theme,hue,start,end,weight,alpha,zoom;
  public bool sound,island,motion;
  public int[] defaults;
  public Dictionary<string,int[]> filters;
  public Dictionary<string,int> minimum,skins;
  public static Night9 Take(Options o){
   return new Night9{game=o.GameGain,mic=o.MicGain,sound=o.GameAudio,island=o.Island,motion=o.Motion,theme=o.Theme,hue=o.Hue,alpha=o.Alpha,zoom=o.Zoom,start=o.plus.quietStart,end=o.plus.quietEnd,weight=o.plus.weight,defaults=o.Defaults,
    filters=new Dictionary<string,int[]>(o.Profiles),minimum=new Dictionary<string,int>(o.MinimumLobby),skins=new Dictionary<string,int>(o.Skins)};
  }
  public void Restore(Options o){
   o.GameGain=game;o.MicGain=mic;o.GameAudio=sound;o.Island=island;o.Motion=motion;o.Theme=theme;o.Hue=hue;o.Alpha=alpha;o.Zoom=zoom;
   o.plus.quietStart=start;o.plus.quietEnd=end;o.plus.weight=weight;o.Defaults=defaults??o.Defaults;
   o.Profiles=filters??o.Profiles;o.MinimumLobby=minimum??o.MinimumLobby;o.Skins=skins??o.Skins;o.night=null;
  }
 }
 static partial class Sound85{
  [ComImport,Guid("0BD7A1BE-7A1A-44DB-8397-C0A3D9071124"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface Devices9 {void Count(out uint n);void Item(uint index,out IDevice device);}
  static readonly List<Volume> changed9=new List<Volume>();
  internal static int Silence9(bool on){
   Guid context=Guid.Empty;
   if(!on){
    foreach(var v in changed9){try{v.SetMute(false,ref context);}catch{}finally{Marshal.ReleaseComObject(v);}}
    changed9.Clear();return 0;
   }
   var bag=new Stack<object>();int count=0;
   try{
    var list=(IDevices)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")));bag.Push(list);
    IntPtr ptr;Marshal.ThrowExceptionForHR(list.EnumAudioEndpoints(0,1,out ptr));
    object endpoints;try{endpoints=Marshal.GetObjectForIUnknown(ptr);}finally{Marshal.Release(ptr);}
    bag.Push(endpoints);uint num;((Devices9)endpoints).Count(out num);
    for(uint i=0;i<num;i++)try{
     IDevice d;((Devices9)endpoints).Item(i,out d);bag.Push(d);
     var iid=typeof(Manager).GUID;object m;Marshal.ThrowExceptionForHR(d.Activate(ref iid,23,IntPtr.Zero,out m));bag.Push(m);
     Sessions sessions;((Manager)m).GetSessionEnumerator(out sessions);bag.Push(sessions);int total;sessions.Count(out total);
     for(int k=0;k<total;k++)try{
      object obj;sessions.Get(k,out obj);bag.Push(obj);uint pid;((Control)obj).Pid(out pid);
      if(pid==0)continue;
      using(var p=Process.GetProcessById((int)pid))if(!String.Equals(p.ProcessName,"RobloxPlayerBeta",StringComparison.OrdinalIgnoreCase))continue;
      var v=(Volume)obj;bool muted;v.GetMute(out muted);count++;
      if(!muted&&changed9.Count<64){v.SetMute(true,ref context);changed9.Add(v);bag.Pop();}
     }catch(COMException){}catch(ArgumentException){}
    }catch(COMException){}
   }finally{foreach(var obj in bag)Marshal.ReleaseComObject(obj);}
   return count;
  }
 }
 public sealed partial class Shell{
  bool muted9,muteKey9,halt9;
  long checkAudio9,pauseAt9;
  string offlineGame9,activeGame9,dropGame9;
  long lost9;
  bool Quiet9{get{return Plan9.Quiet(nine.quietStart,nine.quietEnd,DateTime.Now.Hour);}}
  void Mute9(){
   if(closing||preview)return;
   try{
    muted9=!muted9;int n=Sound85.Silence9(muted9);
    if(muted9)ArmStop();else UnregisterStop();
    string s=muted9?(n>0?"Roblox muted":"Mute armed for Roblox"):"Roblox mute restored";
    Flash(s);Report9(s);if(page9==5)Refresh9();
   }catch{muted9=false;Sound85.Silence9(false);Report9("Could not reach Windows audio sessions.");}
  }
  void Tick9(int elapsed){
   Log9(elapsed);Pulse95();
   if(muted9&&Now>=checkAudio9){checkAudio9=Now+2000;try{Sound85.Silence9(true);}catch{}}
   if(meetCount9>0){
    if(Now>=meetUntil9)meetCount9=0;
    else if(!sleeping&&checkFriends9!=null&&Now>=nextMeet9){nextMeet9=Now+60000;checkFriends9();}
   }
  }
  bool Held9(){return nine.pause&&!preview&&GetAsyncKeyState(0x13)<0;}
  bool Paused9(){
   if(Held9()){
    if(!halt9){pauseAt9=Now;halt9=true;DismissWarning();}
    return true;
   }
   if(halt9){
    long dt=Math.Max(0,Now-pauseAt9);
    run.Due=Math.Max(run.Due+dt,Now+6000);if(retrying)retryAt=Math.Max(retryAt+dt,Now+1000);
    halt9=false;
   }
   return false;
  }
  void Stop9(){
   halt9=false;meetCount9=0;watching9=activeGame9=dropGame9=offlineGame9=null;
   if(muted9){muted9=false;Sound85.Silence9(false);}
   if(micCancel9!=null)micCancel9.Cancel();
  }
  void Exit9(){
   Stop9();if(muteKey9)UnregisterHotKey(handle,91);RestoreNight9();
  }
  void RestoreNight9(){
   if(opt.night==null)return;
   opt.night.Restore(opt);
   int[] f;Apply((place??preferred)!=null&&opt.Profiles.TryGetValue(place??preferred,out f)?f:opt.Defaults);
   effects=opt.Motion;
  }
  FrameworkElement rejoin9;
  void UpdateReconnect9(){
   if(rejoin9!=null)rejoin9.Visibility=dropGame9!=null&&dropGame9==place&&Now-lost9<=120000&&!InGame&&!Locked&&!run.On?Visibility.Visible:Visibility.Collapsed;
  }
  void ReconnectClick9(){
   if(dropGame9!=null&&dropGame9==place&&Now-lost9<=120000&&!run.On&&Scan()&&!InGame&&live.active&&CanDirectManualHop()){
    dropGame9=null;DirectManualHop();
   }else Note("Reconnect expired or the player is already connected.");
   UpdateReconnect9();
  }
  void Offer9(string game){
   if(game==null||game!=place||Locked||closing||Now<panicUntil||InGame||Now-lastLaunch<6000)return;
   if(run.On)StopAuto("Disconnected. Auto hop stopped.");
   dropGame9=game;lost9=Now;UpdateReconnect9();Notify8("Disconnected   ·   Hop to a fresh server");
  }
  void Drop9(){
   if(InGame){activeGame9=live.place;dropGame9=null;return;}
   if(activeGame9!=null&&!unavailable&&live.active&&live.job!=null&&!Locked)Offer9(activeGame9);
   activeGame9=null;if(Now-lost9>120000)dropGame9=null;
  }
  void Reconnect9(){
   var game=offlineGame9;offlineGame9=null;
   if(game!=null&&Scan()&&!InGame&&live.active)Offer9(game);
  }
  void Desktop9(StackPanel b,CancellationToken ct){
   Section85(b,"Focus controls",Wrap((muteKey9?"Ctrl+Alt+U":"Shortcut busy")+"   ·   Mute only Roblox audio sessions. Emergency stop restores them."),Row(Do9(muted9?"Restore audio":"Mute Roblox",Mute9),Do9(nine.pause?"Pause key on":"Pause key off",()=>{nine.pause=!nine.pause;Save();Refresh9();})),Wrap("Enable the pause key, then hold the Pause key to suspend timed hops and clicking. Release to continue. F7 stops the tools."));
   var hours=Entry85(nine.quietStart<0?"22-7":nine.quietStart+"-"+nine.quietEnd,null,105);
   Section85(b,"Quiet hours",Wrap("Routine banners are muted. Hop warnings and emergency controls remain available. Equal hours silence the whole day."),
    Row(Label85("Local hours",hours),Gap(Do9("Set hours",()=>{var a=Plan9.Hours(hours.Text);if(a==null){Report9("Use hours from 0 to 23, like 22-7.");return;}nine.quietStart=a[0];nine.quietEnd=a[1];Save();Refresh9();}),10),Do9("Turn off",()=>{nine.quietStart=-1;Save();Refresh9();}),T(nine.quietStart<0?"Off":Quiet9?"Quiet now":"Scheduled",13,Tone)));
   Section85(b,"Just for this session",Wrap("Temporarily change replay gain, game sound capture, quiet hours, server filters, tint, theme and island scale. Closing restores them. After a crash they restore on startup."),
    Do9(opt.night==null?"Start overrides":"Restore now",()=>{
     if(Locked||run.On||recorder!=null){Report9("Stop hopping and replay before switching settings.");return;}
     if(opt.night==null)opt.night=Night9.Take(opt);else{RestoreNight9();if(!preview)Island();Render();}
     Save();Refresh9();
    },155));
   if(place!=null){
    string game=place;var draw=new Canvas{Background=B(Ocean),Width=416,Height=165,ClipToBounds=true};
    int[] area;if(nine.avoid.TryGetValue(game,out area)&&ValidBox9(area))Draw9(draw,area);
    BindBox9(draw,rect=>{nine.avoid[game]=rect;Save();Report9("No-cover region saved.");});
    Section85(b,"Keep clear   /   "+NameOf(game),Wrap("Drag across the display map to protect a HUD region when the island expands. Choose a small area with room around it."),draw,Do9("Clear region",()=>{nine.avoid.Remove(game);draw.Children.Clear();Save();}));
   }
   var rows=new StackPanel();
   Section85(b,"Process snapshot",Wrap("Sample CPU and working set on demand. Only the client, its account browser and replay processes are included."),
    Row(Do9("Measure",()=>Measure9(rows,ct)),Do9("Laptop mode",()=>Desk(5)),Do9("Close browser",()=>{ReleaseAccount();Report9("Account browser closed.");}),Do9("Stop replay",()=>{if(recorder!=null)StopReplay("Replay stopped.");})),rows);
  }
  async void Measure9(StackPanel rows,CancellationToken ct){
   rows.Children.Clear();rows.Children.Add(Wrap("Sampling one second…"));
   var ids=new Dictionary<int,string>();ids[Process.GetCurrentProcess().Id]="BestClient";
   try{if(accountView!=null&&accountView.CoreWebView2!=null)foreach(var p in accountView.CoreWebView2.Environment.GetProcessInfos())ids[(int)p.ProcessId]="Browser";}catch{}
   if(recorder!=null)foreach(var p in recorder.Processes9())try{if(p!=null&&!p.HasExited)ids[p.Id]="Replay";}catch{}
   var totals=new Dictionary<string,double[]>();var start=new Dictionary<int,double>();
   foreach(int id in ids.Keys)try{using(var p=Process.GetProcessById(id))start[id]=p.TotalProcessorTime.TotalMilliseconds;}catch{}
   var clock=Stopwatch.StartNew();try{await Task.Delay(1000,ct);}catch{return;}
   foreach(int id in start.Keys)try{
    using(var p=Process.GetProcessById(id)){
     var name=ids[id];if(!totals.ContainsKey(name))totals[name]=new double[2];
     totals[name][0]+=p.WorkingSet64/1048576d;totals[name][1]+=(p.TotalProcessorTime.TotalMilliseconds-start[id])*100/clock.ElapsedMilliseconds;
    }
   }catch{}
   rows.Children.Clear();
   foreach(string key in new[]{"BestClient","Browser","Replay"})rows.Children.Add(GroupLine(T(key,14,Ink,true),T(totals.ContainsKey(key)?totals[key][0].ToString("0.0")+" MiB    /    "+totals[key][1].ToString("0.00")+"% of a core":"Inactive",14,Accent)));
  }
  static bool ValidBox9(int[] a){return a!=null&&a.Length==4&&a.All(x=>x>=0&&x<=10000)&&a[2]>0&&a[3]>0&&a[0]+a[2]<=10000&&a[1]+a[3]<=10000;}
  static void Draw9(Canvas c,int[] a){
   c.Children.Clear();var r=Box("#B6091628",0,null,0,Accent);r.Width=c.Width*a[2]/10000;r.Height=c.Height*a[3]/10000;
   Canvas.SetLeft(r,c.Width*a[0]/10000);Canvas.SetTop(r,c.Height*a[1]/10000);c.Children.Add(r);
  }
  static void BindBox9(Canvas c,Action<int[]> save){
   Point start=new Point();
   Func<Point,int[]> shape=p=>{
    int x=(int)(Math.Min(p.X,start.X)*10000/c.Width),y=(int)(Math.Min(p.Y,start.Y)*10000/c.Height);
    int endX=(int)Math.Ceiling(Math.Max(start.X,p.X)*10000/c.Width),endY=(int)Math.Ceiling(Math.Max(start.Y,p.Y)*10000/c.Height);
    return new[]{x,y,endX-x,endY-y};
   };
   c.MouseLeftButtonDown+=(s,e)=>{start=e.GetPosition(c);c.CaptureMouse();};
   c.MouseMove+=(s,e)=>{if(c.IsMouseCaptured){var a=shape(e.GetPosition(c));if(ValidBox9(a))Draw9(c,a);}};
   c.MouseLeftButtonUp+=(s,e)=>{if(!c.IsMouseCaptured)return;c.ReleaseMouseCapture();var a=shape(e.GetPosition(c));if(ValidBox9(a)){Draw9(c,a);save(a);}else c.Children.Clear();};
  }
  double? priorTop9;
  void Avoid9(double w,double h){
   if(island==null||preview||fluidDragging)return;
   string id=live.place??place;int[] a;
   if(!expanded||id==null||!nine.avoid.TryGetValue(id,out a)||!ValidBox9(a)){
    if(priorTop9.HasValue&&!FluidBounded)island.Top=priorTop9.Value;
    priorTop9=null;return;
   }
   Rect work=FluidBounded?fluidEdgeWork:SystemParameters.WorkArea;
   double scale=opt.Zoom/100.0;
   if(!priorTop9.HasValue)priorTop9=island.Top;
   var box=FluidBounded?fluidEdgeSolution.Visible:new Rect(island.Left+(island.Width-w*scale)/2,priorTop9.Value,w*scale,h*scale);
   var zone=new Rect(work.Left+work.Width*a[0]/10000,work.Top+work.Height*a[1]/10000,work.Width*a[2]/10000,work.Height*a[3]/10000);
   if(!box.IntersectsWith(zone))return;
   double dy=zone.Bottom+box.Height+10<work.Bottom?zone.Bottom+8-box.Top:zone.Top-8-box.Bottom;
   if(box.Top+dy>=work.Top)island.Top=(FluidBounded?fluidEdgeSolution.Host.Top:priorTop9.Value)+dy;
  }
 }
}
