using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Globalization;
using System.Web.Script.Serialization;
using System.Text;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Windows.Media.Imaging;
using Path=System.IO.Path;
namespace Hopline {

 static partial class Sound85{
  [ComImport,Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface Meter95{void GetPeakValue(out float peak);}
  internal static bool Talking95(string process){
   var bag=new Stack<object>();try{
    var list=(IDevices)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")));bag.Push(list);IDevice device;
    Marshal.ThrowExceptionForHR(list.GetDefaultAudioEndpoint(0,1,out device));bag.Push(device);
    var guid=typeof(Manager).GUID;object m;Marshal.ThrowExceptionForHR(device.Activate(ref guid,23,IntPtr.Zero,out m));bag.Push(m);Sessions sessions;
    ((Manager)m).GetSessionEnumerator(out sessions);bag.Push(sessions);int n;sessions.Count(out n);
    for(int i=0;i<n;i++)try{
     object x;sessions.Get(i,out x);bag.Push(x);uint owner;((Control)x).Pid(out owner);if(owner==0)continue;
     using(var p=Process.GetProcessById((int)owner))if(!p.ProcessName.Equals(process,StringComparison.OrdinalIgnoreCase))continue;
     float peak;((Meter95)x).GetPeakValue(out peak);if(peak>.008)return true;
    }catch(ArgumentException){}
    return false;
   }finally{foreach(var o in bag)Marshal.ReleaseComObject(o);}
  }
 }
 public sealed partial class Shell{
  string duck95="";long soundAt95;int duckPid95;float original95;
  void ReleaseDuck95(){if(duckPid95==0)return;try{Sound85.Set(duckPid95,original95);}catch{}duckPid95=0;}
  void StopDuck95(){duck95="";ReleaseDuck95();UnregisterStop();}
  void DuckTick95(){
   try{
    if(!InGame||pending!=null||lowered85||muted9){ReleaseDuck95();return;}
    bool talking=Sound85.Talking95(duck95);if(talking)soundAt95=Now;
    if(!talking&&Now-soundAt95>=2300)ReleaseDuck95();
    if(talking&&duckPid95==0){
     uint pid;var h=Player85();if(h==IntPtr.Zero||GetWindowThreadProcessId(h,out pid)==0)return;
     original95=Sound85.Set((int)pid,-2);if(original95>=0)duckPid95=(int)pid;
    }
   }catch{StopDuck95();Report9("Could not read the selected audio session.");}
  }
  static bool pressure95;long lastPressure95,priorLate95=-1;int calm95;
  void Govern95(){
   if(!orbit.governor||!InGame){pressure95=false;priorLate95=-1;return;}
   if(Now-lastPressure95<5000)return;lastPressure95=Now;
   var m=new Mem85{size=(uint)Marshal.SizeOf(typeof(Mem85))};long late=TotalLate85();
   if(GlobalMemoryStatusEx(ref m)&&m.load>=88||LateDelta85(priorLate95,late)>8){
    if(!pressure95){covers.Clear();answers.Clear();}pressure95=true;calm95=0;
   }else if(++calm95>=3)pressure95=false;
   priorLate95=late;
  }
  static string Events95(string configPath){
   var rows=new List<Tuple<DateTime,string>>();
   if(File.Exists(configPath))rows.Add(Tuple.Create(File.GetLastWriteTime(configPath),"Preferences last saved"));
   try{
    using(var log=new EventLog("Application")){
     int count=log.Entries.Count;
     for(int i=count-1;i>=Math.Max(0,count-600)&&rows.Count<16;i--){
      var e=log.Entries[i];if(e.EntryType!=EventLogEntryType.Error&&e.Source!="Windows Error Reporting")continue;
      var s=String.Join(" ",e.ReplacementStrings);
      foreach(var app in new[]{"RobloxPlayerBeta.exe","BestClient.exe"})if(s.IndexOf(app,StringComparison.OrdinalIgnoreCase)>=0)rows.Add(Tuple.Create(e.TimeGenerated,app+"   ·   "+e.Source+"   /   "+e.InstanceId));
     }
    }
   }catch{rows.Add(Tuple.Create(DateTime.Now,"Windows events unavailable."));}
   return String.Join("\n",rows.OrderByDescending(x=>x.Item1).Select(x=>x.Item1.ToString("g")+"   "+x.Item2).DefaultIfEmpty("No matching events."));
  }
  void System95(StackPanel b,CancellationToken ct){
   Section85(b,"Adaptive performance   /   "+(pressure95?"Reduced":"Normal"),Wrap("During play, suppress decorative motion and idle server refresh under high memory pressure or desktop frame delays. Restore after three calm checks."),
    Row(Label85("Adaptive",Toggle(orbit.governor,x=>{orbit.governor=x;Save();Govern95();})),Do9("Memory limits",()=>Desk(5)),Do9("Snapshot",()=>Open9(5))));
   var output=new StackPanel();var bench=Do9("Benchmark",()=>{});
   bench.Click+=async(s,e)=>{
    if(film95!=null||preview)return;
    bench.IsEnabled=false;output.Children.Clear();
    using(var c=film95=CancellationTokenSource.CreateLinkedTokenSource(ct)){
     ArmStop();
     try{foreach(var encoder in new[]{"libx264","h264_nvenc","h264_qsv","h264_amf"}){
      if(c.IsCancellationRequested)break;
      try{long ms=await Task.Run(()=>ClipSession.Bench95(encoder,c.Token));output.Children.Add(GroupLine(T(encoder+"    ·    "+ms+" ms",14,Ink),Do9("Use for replay",()=>{orbit.encoder=encoder;Save();Report9("Next recording   /   "+encoder);})));}
      catch{output.Children.Add(Wrap(encoder+"   unavailable"));}
     }}finally{film95=null;UnregisterStop();bench.IsEnabled=true;}
    }
   };
   Section85(b,"Replay encoder   /   "+orbit.encoder,Wrap("Time 90 synthetic 720p frames including startup. A faster test does not guarantee lower gameplay overhead. Switch back to software if capture fails."),Row(bench,Do9("Use software",()=>{orbit.encoder="libx264";Save();Again95();})),output);
   var app=Entry85(duck95==""?"Discord":duck95);
   Section85(b,"Lower Roblox during calls",Wrap("Enter the process name without .exe. Checks the default output while playing. Returns to previous volume after silence. F7 restores volume."),Row(app,Do9(duck95==""?"Enable":"Disable",()=>{
    if(duck95!="")StopDuck95();else if(Regex.IsMatch(app.Text,@"^[a-zA-Z0-9._ -]{1,60}$")&&!app.Text.Equals("RobloxPlayerBeta",StringComparison.OrdinalIgnoreCase)){ArmStop();if(stopKey)duck95=app.Text;}Again95();
   })));
   var events=Wrap("");
   Section85(b,"Crash timeline",Wrap("Review the last 600 Windows application events locally. Compare any recurring errors with the last settings save and recent Black Box samples."),Row(Do9("Inspect",async ()=>{
    var result=await Task.Run(()=>Events95(FileName));if(ct.IsCancellationRequested)return;
    events.Text=result+"\n"+String.Join("\n",samples85.Reverse().Take(3).Select(x=>x.Row()))+"\nIf crashes repeat, try the software encoder and disable optional modules one at a time.";
   }),Do9("Black Box",()=>Open85(5))),events);
   var options=new WrapPanel();
   foreach(int i in Enumerable.Range(0,5)){
    int j=i;options.Children.Add(Gap(Label85(pages95[i],Toggle(!Off95(i),x=>{
     if(x)orbit.disabled.Remove(pages95[j]);else{
      orbit.disabled.Add(pages95[j]);
      if(j==0){EndLink95();UndoProfile95();foreach(var w in floats95.Values.ToArray())w.Close();}
      if(j==1){PauseRoute95();Ratings95();}
      if(j==2){if(room!=null)LeaveRoom();ClearParty95();}
      if(j==3){timers95.Clear();foreach(var w in floats95.Where(k=>k.Key=="Calculator"||k.Key.StartsWith("Tools ")).Select(k=>k.Value).ToArray())w.Close();}
      if(j==4)project95=new Cut95();
     }Save();
    })),0,0,35,8));
   }
   Section85(b,"Optional modules",Wrap("Pages build when opened. Leaving a page releases its visual tree and cancels its media jobs. Turning modules off may close floating panels, discard unsaved drafts or leave a party."),options);
  }
 }

}
