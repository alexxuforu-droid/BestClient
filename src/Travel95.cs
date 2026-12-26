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

 public class Leg95{
  public string game;public int seconds;
  public static List<Leg95> Parse(string s){
   var a=new List<Leg95>();
   foreach(var row in s.Split(new[]{',','\n',';'},StringSplitOptions.RemoveEmptyEntries)){
    var f=row.Trim().Split('/');int n;
    if(f.Length!=2||String.IsNullOrEmpty(f[0])||History.Place(f[0])!=f[0]||!int.TryParse(f[1],out n)||n<15||n>86400||a.Count==32)throw new FormatException("Use place ID / seconds without spaces, 15–86400 seconds, up to 32 stops.");
    a.Add(new Leg95{game=f[0],seconds=n});
   }
   if(a.Count==0)throw new FormatException("Add a stop first.");return a;
  }
  public static string Trend(int previous,int current,double seconds){
   if(seconds<2||previous<0||current<0)return "Collecting samples";
   if(previous==current)return "Steady";
   if(current>previous)return "Growing";
   return "Shrinking   ·   ~"+Math.Ceiling(current*seconds/(previous-current))+"s to empty at this rate";
  }
 }
 public sealed partial class Shell{
  List<Leg95> legs95;bool routeOn95,waiting95,routeSend95;
  long routeTime95,cool95;int strikes95;
  string routeJob95;
  int Cool95{get{return (int)Math.Max(0,(cool95-Now+999)/1000);}}
  void Strike95(){if(++strikes95>=2)cool95=Now+Math.Min(120,15*(strikes95-1))*1000;}
  bool RouteWarning95{get{return routeOn95&&!waiting95&&!Locked&&!closing&&orbit.leg+1<legs95.Count;}}
  long RouteDue95{get{return routeTime95+orbit.remaining*1000L;}}
  void ExtendRoute95(){orbit.remaining=Math.Min(86400,orbit.remaining+30);DismissWarning();Save();ReadIsland();}
  void PauseRoute95(){
   if(!routeOn95)return;routeOn95=false;waiting95=false;legs95=null;DismissWarning();Save();UnregisterStop();
  }
  void RouteStart95(string text,bool resume){
   if(Locked||run.On||followRoom||autoDialog||routeOn95||preview)return;
   try{legs95=Leg95.Parse(text);}
   catch(Exception e){Report9(e.Message);return;}
   ArmStop();if(!stopKey){Report9("Free the emergency shortcut first.");return;}
   if(!resume||orbit.route!=text||orbit.leg<0||orbit.leg>=legs95.Count){orbit.leg=0;orbit.remaining=0;}
   orbit.route=text;routeJob95=null;routeOn95=true;waiting95=false;NextLeg95();Again95();
  }
  async void NextLeg95(){
   if(orbit.leg>=legs95.Count){orbit.leg=orbit.remaining=0;PauseRoute95();Notify8("Route complete");return;}
   var leg=legs95[orbit.leg];waiting95=true;
   if(orbit.remaining<1||orbit.remaining>86400)orbit.remaining=leg.seconds;
   Save();routeTime95=Now;
   if(InGame&&live.place==leg.game&&live.job!=routeJob95){routeJob95=live.job;waiting95=false;return;}
   if(OfflineNow()||Browser.Wait>0||Cool95>0||Now-lastLaunch<3000){PauseRoute95();Notify8("Route paused. Resume when connected and ready.");return;}
   try{
    routeSend95=true;follow=false;SetPlace(leg.game,true);
    await TryJoin(null);
    if(routeOn95&&pending==null&&(!InGame||live.place!=leg.game)){PauseRoute95();Notify8("Route paused. Check server filters.");}
   }catch{PauseRoute95();}finally{routeSend95=false;}
  }
  void RouteTick95(){
   if(run.On||followRoom||Held9()||Off95(1)){PauseRoute95();return;}
   if(waiting95){
    if(Locked)return;
    if(!InGame||live.place!=legs95[orbit.leg].game){PauseRoute95();Notify8("Route paused. No confirmed arrival.");return;}
    routeJob95=live.job;waiting95=false;routeTime95=Now;return;
   }
   if(!InGame||live.job!=routeJob95||Locked||OfflineNow()||autoDialog){PauseRoute95();Notify8("Route paused after session change");return;}
   int elapsed=(int)((Now-routeTime95)/1000);if(elapsed<1)return;
   if(elapsed>12){PauseRoute95();return;}
   int before=orbit.remaining;orbit.remaining=Math.Max(0,before-elapsed);routeTime95+=elapsed*1000;
   if(before/30!=orbit.remaining/30)Save();
   if(orbit.remaining<=5&&RouteWarning95)Warn();
   if(orbit.remaining==0){DismissWarning();orbit.leg++;NextLeg95();}
  }
  async Task<Browser.FreshSelection> Race95(string g,int slots,int count,CancellationToken ct){
   using(var stop=CancellationTokenSource.CreateLinkedTokenSource(ct)){
    var tasks=new List<Task<Browser.FreshSelection>>();
    foreach(int dir in new[]{0,2}){
     int d=dir;
     tasks.Add(Browser.VerifyFresh(g,d,null,false,slots,count,rows=>d==0?EligibleRooms(rows).OrderBy(r=>r.playing).ToList():EligibleRooms(rows).OrderBy(r=>r.ping??int.MaxValue).ToList(),Allowed85,
      async (game,sort,cursor,t)=>{var page=await SeatPage(game,sort,null,t);return new Page{data=page.data};},stop.Token));
    }
    try{
     while(tasks.Count!=0){
      var task=await Task.WhenAny(tasks);tasks.Remove(task);
      try{var result=await task;if(result.Pick!=null||tasks.Count==0)return result;}
      catch{if(tasks.Count==0||ct.IsCancellationRequested||Browser.Wait>0)throw;}
     }
     throw new InvalidOperationException();
    }finally{stop.Cancel();foreach(var t in tasks)Observe95(t);}
   }
  }
  static void Observe95(Task task){task.ContinueWith(x=>{var ignored=x.Exception;},TaskContinuationOptions.OnlyOnFaulted);}
  int Penalty95(Room r){
   int score=0;if(orbit.high>0)score=10*Math.Max(0,Math.Max(orbit.low-r.playing,r.playing-orbit.high));
   if(feedback95!=null)foreach(var a in feedback95)if(Math.Abs(a[0]-r.playing)<=2&&Math.Abs(a[1]-r.ping.GetValueOrDefault())<=20)score+=12;
   return Math.Min(500,score);
  }
  List<int[]> feedback95;
  void Ratings95(){
   feedback95=null;if(Off95(1)||place==null)return;
   var raw=Read95("avoid."+place);if(raw=="")return;
   feedback95=new List<int[]>();foreach(var x in raw.Split(';')){int a,b;var p=x.Split(',');if(p.Length>=2&&int.TryParse(p[0],out a)&&int.TryParse(p[1],out b)&&a>=0&&a<100000&&b>=0&&b<100000)feedback95.Add(new[]{a,b});}
  }
  void Travel95(StackPanel b,CancellationToken ct){
   var t=Pad95(orbit.route,62);
   Section85(b,(routeOn95?"Running":"Route")+"   /   stop "+(orbit.leg+1)+"   ·   "+orbit.remaining+"s saved",
    Wrap("Place ID / seconds, one per line. Example 123456/600. Routes pause on disconnect or an unexpected change. F7 stops. Resume uses the last checkpoint."),t,
    Row(Do9("Start over",()=>RouteStart95(t.Text,false)),Do9("Resume",()=>RouteStart95(t.Text,true)),Do9("Pause",()=>{if(routeSend95||routeOn95&&waiting95)Emergency();else PauseRoute95();Again95();}),Do9("Add current",()=>{if(place!=null)t.Text+=(t.Text==""?"":"\n")+place+"/300";})));
   var lo=Entry85(orbit.low.ToString(),null,68);var hi=Entry85(orbit.high.ToString(),null,68);
   Section85(b,"Balanced ranking   /   "+Math.Max(Cool95,Browser.Wait)+"s cooldown",Wrap("Prefer a player range without ruling out alternatives. Set both to zero to reset. Race checks two opposite listing pages on manual hops and chooses the first eligible match. Uses extra requests."),
    Row(Label85("From",lo),Label85("To",hi),Do9("Apply",()=>{int l,h;if(!int.TryParse(lo.Text,out l)||!int.TryParse(hi.Text,out h)||l<0||h<l||h>1000){Report9("Enter 0–1000 in order.");return;}orbit.low=l;orbit.high=h;Save();Render();Again95();}),Do9(Read95("race")=="yes"?"Race on":"Race off",()=>{Put95("race",Read95("race")==""?"yes":null);Again95();}),Do9("Refresh",Again95)));
   var reports=new StackPanel();foreach(var r in choices.Take(5))reports.Children.Add(Wrap(r.Short+"   ·   "+r.playing+" players   /   "+(r.trend95??"Collecting samples")));
   var current=pool.FirstOrDefault(x=>InGame&&x.id==live.job&&live.place==place);
   Action<string> rate=s=>{if(current==null||current.id!=live.job||place!=live.place){Report9("Refresh with your current lobby in the public list.");return;}
    var key="avoid."+place;Put95(key,String.Join(";",(current.playing+","+current.ping.GetValueOrDefault()+","+s+";"+Read95(key)).Split(';').Where(x=>x!="").Take(12)));Ratings95();Render();Again95();};
   Section85(b,"Lobby outlook",reports,Wrap("Mark a bad connection to de-prioritize similar ping and population combinations in this game. "+Read95("avoid."+place)),Row(Do9("Laggy",()=>rate("laggy")),Do9("Crowded",()=>rate("crowded")),Do9("Broken",()=>rate("broken")),Do9("Clear ratings",()=>{Put95("avoid."+place,null);Ratings95();Render();Again95();})));
   var region=Entry85("");var ms=Entry85("",null,75);var stats=new StackPanel();
   foreach(var r in orbit.data.Where(x=>x.Key.StartsWith("region.")).Select(x=>new{name=x.Key.Substring(7),samples=x.Value.Split(',').Select(v=>{int k;return int.TryParse(v,out k)?k:0;}).ToList()}).OrderBy(x=>Plan9.Typical(x.samples)))stats.Children.Add(GroupLine(T(r.name+"   ·   "+Plan9.Typical(r.samples)+" ms   /   "+r.samples.Count+" samples",14,Ink),Do9("Remove",()=>{Put95("region."+r.name,null);Again95();})));
   Section85(b,"Personal latency",Wrap("Enter the region and ping you observed in game. Median latency ranks regions without guessing locations from public listings."),Row(Label85("Region",region),Label85("Ping (ms)",ms),Do9("Record",()=>{int n;if(!int.TryParse(ms.Text,out n)||n<1||n>5000||region.Text.Trim().Length<1||region.Text.Length>36)return;string k="region."+region.Text.Trim().ToUpperInvariant();Put95(k,String.Join(",",(n+","+Read95(k)).Split(',').Where(x=>x!="").Take(25)));Again95();})),stats);
  }
 }

}
