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
using System.Windows.Input;
using System.Net.Http;
using System.Windows.Media.Media3D;
namespace Hopline {
 public sealed partial class Shell{
  static double[] Frames105(IEnumerable<string> lines){
   var times=new List<double>();int col=-1,app=-1;bool first=true;
   foreach(var line in lines){
    var a=line.Split(',');
    if(first){first=false;col=Array.FindIndex(a,x=>new[]{"msbetweenpresents","frametime","msbetweendisplaychange","frametime (ms)"}.Contains(x.Trim(' ','"','\uFEFF').ToLowerInvariant()));app=Array.FindIndex(a,x=>x.Trim('"').ToLowerInvariant()=="application");if(col<0)throw new FormatException();continue;}
    if(col>=a.Length||app>=0&&(app>=a.Length||!a[app].Trim('"').Equals("RobloxPlayerBeta.exe",StringComparison.OrdinalIgnoreCase)))continue;
    double n;if(double.TryParse(a[col].Trim('"'),NumberStyles.Float,CultureInfo.InvariantCulture,out n)&&n>0&&n<=60000)times.Add(n);
    if(times.Count==120000)break;
   }
   if(times.Count<100)throw new FormatException();
   times.Sort();var median=times[times.Count/2];return new[]{1000/times.Average(),1000/times.Skip(times.Count-(int)Math.Ceiling(times.Count*.01)).Average(),median,times[(int)Math.Ceiling(times.Count*.99)-1],(double)times.Count(t=>t>Math.Max(33.33,median*2)),times.Count};
  }
  static string FrameText105(double[] a){return String.Format(CultureInfo.InvariantCulture,"{0:0.#} FPS     /     {1:0.#} low 1%     /     p99 {3:0.#} ms     /     {4} spikes in {5} frames",a[0],a[1],a[2],a[3],a[4],a[5]);}
  static string NetSummary105(List<long> ok,int count){
   if(ok.Count==0)return "No replies. ICMP may be blocked.";
   return String.Format("Mean {0:0.#} ms   ·   max {1} ms   ·   jitter {2:0.#} ms   ·   {3}/{4} missed",ok.Average(),ok.Max(),ok.Zip(ok.Skip(1),(a,b)=>Math.Abs(a-b)).DefaultIfEmpty().Average(),count-ok.Count,count);
  }
  static async Task<string> Probe105(System.Net.IPAddress host,CancellationToken ct){
   var list=new List<long>();using(var ping=new System.Net.NetworkInformation.Ping()){
    for(int i=0;i<8;i++){ct.ThrowIfCancellationRequested();try{var r=await ping.SendPingAsync(host,850);if(r.Status==System.Net.NetworkInformation.IPStatus.Success)list.Add(r.RoundtripTime);}catch(System.Net.NetworkInformation.PingException){}await Task.Delay(240,ct);}
   }return NetSummary105(list,8);
  }
  static string Power105(){
   var p=System.Windows.Forms.SystemInformation.PowerStatus;
   if(p.PowerLineStatus==System.Windows.Forms.PowerLineStatus.Online)return "Plugged in";
   if(p.BatteryLifePercent<0||p.BatteryLifePercent>1)return "No battery reading";
   return (p.BatteryLifePercent*100).ToString("0")+"% battery   /   "+(p.BatteryLifeRemaining<0?"Windows estimate unavailable":(p.BatteryLifeRemaining/60)+" min at current load");
  }
  void Pulse105(StackPanel b,CancellationToken ct){
   var game=Id10(term)?term:Game95;var key="bench."+game;var js=new JavaScriptSerializer();var output=Wrap("",200);var previous=Get10(key);var label=Entry85(Get10("rig","Desktop"),null,185);
   var dates=Get10("runs."+game);var src=Entry85(game,null,150);
   Section85(b,"Frame lab    /    "+(Id10(game)?NameOf(game):"Choose a game"),Wrap("Open a PresentMon CSV for this experience with at least 100 frame intervals. Use the same route, resolution and session length for comparisons. A spike exceeds 33.3 ms and twice the median."),Row(Field10("Place ID",src),A10("Select",()=>{if(Id10(src.Text))Switch(38,src.Text);}),Field10("Hardware label",label),A10("Analyze CSV",async()=>{
    string file=Pick95("Frame times|*.csv");if(file==null)return;
    try{if(new FileInfo(file).Length>64000000)throw new IOException();
     var frame=await Task.Run(()=>Frames105(File.ReadLines(file)),ct);ct.ThrowIfCancellationRequested();string result=FrameText105(frame);
     if(previous!=""){var old=js.Deserialize<double[]>(previous);double delta=100*(frame[1]/old[1]-1);result+="\n1% low   "+delta.ToString("+0.#;-0.#;0")+"% from last run";if(delta<=-10)Notify8("Frame regression   /   "+Short10(NameOf(game),30)+"   "+delta.ToString("0")+"% on 1% lows");}
     var tag=Short10(label.Text.Replace("\n"," "),48);Put10("rig",tag);Put10(key,js.Serialize(frame));Put10("runs."+game,String.Join("\n",new[]{DateTime.Now.ToString("g")+"   "+tag+"    "+FrameText105(frame)}.Concat(dates.Split('\n').Where(x=>x!="").Take(7))));
     R10();Say10(result);
    }catch{if(!ct.IsCancellationRequested)Say10("Check for a FrameTime or MsBetweenPresents column in milliseconds, at least 100 samples and a file under 64 MB.");}
   })),Wrap(dates==""?"No runs yet.":dates,320));
   var report=Wrap("",390);bool running=false;
   Section85(b,"Resource conflicts",Wrap("Sample the next 15 seconds while playing. Black Box also records the highest competing CPU user. GPU engine counters depend on Windows support."),Row(A10("Start sample",async()=>{
    if(preview||competitive||!InGame){Say10("Join a game and disable Competitive mode to sample.");return;}
    if(running)return;bool wasActive=active85;bool auto=!black85;if(!black85){Enable85();if(!active85)return;black85=true;ResetPerf85();}
    running=true;try{for(int j=15;j>0;j--){report.Text="Measuring   /   "+j+" s";await Task.Delay(1000,ct);if(!black85)return;}
     report.Text=DescribePerf85(samples85.Where(x=>Now-x.at<=15000).ToArray())+"\nClose unnecessary busy apps manually. For high GPU usage try reducing graphics quality.";
    }catch(OperationCanceledException){}finally{running=false;if(auto){black85=false;if(!wasActive&&!armed85&&farm85==null&&job85==null){active85=false;UnregisterStop();}}}}),A10("System",()=>Desk(5))),report);
   Section85(b,"Network doctor",Wrap("Compare eight ICMP echoes to your gateway and the Roblox website. Missing replies alone do not prove packet loss in the game."),A10("Run test",async()=>{
    if(client10.offline||preview)return;output.Text="Measuring…";
    try{
     var router=System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces().Where(x=>x.OperationalStatus==System.Net.NetworkInformation.OperationalStatus.Up).SelectMany(x=>x.GetIPProperties().GatewayAddresses).Select(x=>x.Address).FirstOrDefault(x=>x.AddressFamily==System.Net.Sockets.AddressFamily.InterNetwork&&!x.Equals(System.Net.IPAddress.Any));
     var remote=(await System.Net.Dns.GetHostAddressesAsync("www.roblox.com")).First(x=>x.AddressFamily==System.Net.Sockets.AddressFamily.InterNetwork);
     var result=await Task.WhenAll(router==null?Task.FromResult("No IPv4 gateway."):Probe105(router,ct),Probe105(remote,ct));
     output.Text="Gateway    "+result[0]+"\nRoblox web    "+result[1]+"\nIf both fluctuate, check Wi-Fi first. If only web varies, compare another route.";
    }catch{output.Text="Probe unavailable.";}
   }),output);
   Section85(b,"Battery",Wrap(Power105()+"\nFor longer play, stop background recording and reduce display brightness."),Row(A10("Refresh",R10),A10("Power settings",()=>OpenSite10("ms-settings:powersleep"),144)));
   Section85(b,"Community benchmarks",Wrap("Opt in to share a hardware label, place ID and aggregate numbers with your private Space. Use a generic hardware description. No process names or raw traces."),Row(A10("Connect",()=>Switch(14)),A10("Publish run",()=>{if(space10!=null&&Id10(game)&&previous!="")PostSpace10(new Post10{kind="benchmark",title=game,body=Short10(label.Text,48)+"   /   "+FrameText105(js.Deserialize<double[]>(previous))});else Say10("Connect to a Space, choose a game and analyze a run first.");})));
   if(space10!=null)foreach(var p in space10.posts.Where(x=>x.kind=="benchmark"&&x.title==game&&x.state=="live").Take(30))b.Children.Add(Wrap(p.body));
  }
 }
}
