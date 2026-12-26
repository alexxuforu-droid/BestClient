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
 public class Search9 {
  public string name,game;
  public int[] filters;
  public int min,weight;
 }
 public class Visit9 {
  public string game,note="";
  public long end;
  public int seconds;
 }
 public class Pref9 {
  public int weight=3,quietStart=-1,quietEnd=-1;
  public bool pause,offer;
  public List<Search9> searches=new List<Search9>();
  public List<Visit9> log=new List<Visit9>();
  public Dictionary<string,List<int>> loads=new Dictionary<string,List<int>>();
  public Dictionary<string,int> misses=new Dictionary<string,int>();
  public Dictionary<string,string> aliases=new Dictionary<string,string>();
  public Dictionary<string,string> creators=new Dictionary<string,string>();
  public Dictionary<string,string> changed=new Dictionary<string,string>();
  public Dictionary<string,long> trendTime=new Dictionary<string,long>();
  public Dictionary<string,long> snooze=new Dictionary<string,long>();
  public List<string> hiddenCreators=new List<string>(),series=new List<string>(),protectedClips=new List<string>();
  public Dictionary<string,int[]> avoid=new Dictionary<string,int[]>();
 }
 public static class Plan9 {
  public static bool Quiet(int a,int b,int hour){return a>=0&&b>=0&&(a==b|| (a<b?hour>=a&&hour<b:hour>=a||hour<b));}
  public static int Typical(IEnumerable<int> source){
   var a=source.Where(x=>x>=0).OrderBy(x=>x).ToArray();
   if(a.Length==0)return 0;
   return (int)(((long)a[(a.Length-1)/2]+a[a.Length/2])/2);
  }
  public static int Arrival(int free,int growth,double interval,int travel){
   if(growth<=0||travel<=0||interval<1)return free;
   return Math.Max(0,free-(int)Math.Min(free,Math.Ceiling(growth*(double)travel/interval)));
  }
  public static bool Fits(Room r,int low,int high,int ping,int fps){
   return Browser.FitsLobby(r.playing,low,high)&&(ping==0||r.ping>0&&r.ping<=ping)&&(fps==0||r.fps>=fps);
  }
  public static long Cost(Room r,int weight){
   int p=r.ping.GetValueOrDefault();
   return (p>0?(long)p:3000000000L)+Math.Min(120L,Math.Max(0,weight)*Math.Min(20L,r.playing))+Math.Max(0,r.penalty9);
  }
  public static bool Stable(List<int> counts){
   if(counts==null||counts.Count<3)return false;
   int t=Typical(counts);return t>=5&&t<=1500&&counts.Min()>=t*.55&&counts.Max()<=t*2;
  }
  public static int[] Hours(string value){
   var p=value.Split('-');int a,b;
   if(p.Length!=2||!int.TryParse(p[0],out a)||!int.TryParse(p[1],out b)||a<0||b<0||a>23||b>23)return null;
   return new[]{a,b};
  }
 }
 public sealed partial class Shell{
  Pref9 nine{get{return opt.plus??(opt.plus=new Pref9());}}
  int page9;
  string msg9="";
  TextBlock banner9;
  void Report9(string s){msg9=s;if(banner9!=null){banner9.Text=s;banner9.Visibility=Visibility.Visible;}Note(s);}
  void Open9(int i){page9=i;msg9="";Desk(7);}
  void Refresh9(){if(InDesk(7))Redraw(7);}
  Button Do9(string title,Action a,int width=126){return Gap(Act(title,a,width),0,0,7);}
  void Playbook9(StackPanel b,CancellationToken ct){
   b.Children.Add(Gap(Choices(new[]{"Servers","Discover","Friends","Squad","Studio","Desktop"},page9,Open9),0,0,0,12));
   banner9=Wrap(msg9);banner9.Foreground=B(Accent);if(msg9=="")banner9.Visibility=Visibility.Collapsed;
   b.Children.Add(Gap(banner9,0,0,0,10));
   if(page9==0)Servers9(b);
   if(page9==1)Discover9(b,ct);
   if(page9==2)Friends9(b,ct);
   if(page9==3)Squad9(b,ct);
   if(page9==4)Studio9(b,ct);
   if(page9==5)Desktop9(b,ct);
  }
  int Travel9(string game){
   List<int> a;return game!=null&&nine.loads.TryGetValue(game,out a)&&a!=null?Plan9.Typical(a):0;
  }
  void Result9(bool ok){
   string g=pendingPlace??place;if(g==null)return;
   if(!ok){int n;nine.misses.TryGetValue(g,out n);nine.misses[g]=n+1;return;}
   List<int> a;if(!nine.loads.TryGetValue(g,out a))nine.loads[g]=a=new List<int>();
   a.Add(Math.Max(1,(int)Math.Min(600,(Now-requestTime+500)/1000)));if(a.Count>15)a.RemoveAt(0);
  }
  class Observation9 {public int p,count;public long time;}
  Dictionary<string,Observation9> samples9=new Dictionary<string,Observation9>();
  int threshold9;
  string watching9,watchJob9;
  void ObserveRooms9(List<Room> batch){
   var next=new Dictionary<string,Observation9>(StringComparer.OrdinalIgnoreCase);
   foreach(var r in batch.Where(x=>x!=null&&History.ValidJob(x.id))){
    Observation9 old;int p=r.ping.GetValueOrDefault();
    if(samples9.TryGetValue(r.id,out old)&&Now-old.time<180000){
     if(old.p>0&&p>0&&Math.Abs(old.p-p)>40)r.penalty9=Math.Min(70,Math.Abs(old.p-p)/2);
     r.trend95=Leg95.Trend(old.count,r.playing,(Now-old.time)/1000d);
     r.arrive9=Plan9.Arrival(r.Space,r.playing-old.count,(Now-old.time)/1000d,Travel9(place));
    }
    if(next.Count<1500)next[r.id]=new Observation9{time=Now,p=p,count=r.playing};
   }
   samples9=next;
   if(watching9==place&&place!=null&&!Locked&&InGame&&live.job==watchJob9){
    var better=EligibleRooms(batch).FirstOrDefault(x=>x.ping>0&&x.ping+x.penalty9<=threshold9&&Allowed85(x)&&Browser.HasCapacity(x,seats[slot],HopTravellers(null),true));
    if(better!=null){watching9=null;Notify8("Better lobby   "+better.ping+" ms   ·   "+better.playing+" players");}
   }
  }
  string RoomLine9(Room r){
   if(r==null)return "No listed data";
   int age=(int)Math.Max(0,Math.Min(86400,(DateTime.UtcNow-r.ObservedUtc).TotalSeconds));
   return r.playing+"/"+r.maxPlayers+" players    ·    "+(r.ping>0?r.ping+" ms":"No ping")+(r.penalty9>0?"   unstable":"")+"    ·    "+age+"s ago"+(age>30?"   stale":"")+
    (r.arrive9>=0&&Travel9(place)>0?"    ·    ~"+r.arrive9+" seats on arrival"+(r.arrive9<Math.Max(seats[slot],HopTravellers(null))?"   at risk":""):"");
  }
  List<Room> Picks9(int weight){
   return EligibleRooms(pool).Where(x=>Allowed85(x)&&Browser.HasCapacity(x,seats[slot],HopTravellers(null),true)).OrderBy(x=>Plan9.Cost(x,weight)+(Off95(1)?0:Penalty95(x))).ThenBy(x=>x.playing).ToList();
  }
  string Describe9(Search9 s){
   var f=s.filters;return sorts[f[0]]+"  ·  "+seats[f[1]]+" seats  ·  "+(f[2]==0?"any ping":maxPing[f[2]]+" ms")+"  ·  "+minimumLobby[s.min]+"–"+(f[3]==0?"any":maxPlayers[f[3]].ToString())+" players  ·  "+minFps[f[4]]+" FPS  ·  weight "+s.weight;
  }
  void SetSearch9(Search9 s){
   if(s.game!=place||Locked||run.On||place==null){Report9("Stop hopping and select the saved game first.");return;}
   Apply(s.filters);nine.weight=s.weight;opt.MinimumLobby[place]=s.min;SaveFilters();Render();Refresh9();
  }
  bool ValidSearch9(Search9 s){
   int[] sizes={4,5,6,6,6};
   return s!=null&&s.filters!=null&&s.filters.Length==5&&s.min>=0&&s.min<5&&s.filters.Select((v,i)=>v>=0&&v<sizes[i]).All(x=>x)&&s.weight>=0&&s.weight<=10;
  }
  void Repair9(StackPanel b,Search9 current){
   var source=Browser.Choose(pool,history,live.job,seats[slot],0).Where(x=>Allowed85(x)&&Browser.HasCapacity(x,seats[slot],HopTravellers(null),true)).ToList();
   if(source.Count==0){b.Children.Add(Wrap("No unseen servers with the required seats. Refresh the list or load more servers."));return;}
   int best=99,num=0;Search9 change=null;
   foreach(int low in Enumerable.Range(0,current.min+1))
   foreach(int p in Enumerable.Range(0,7).Where(i=>i==0||ping>0&&i>=ping&&i<6))
   foreach(int c in Enumerable.Range(0,6).Where(i=>i==0||cap>0&&i>=cap))
   foreach(int f in Enumerable.Range(0,fps+1)){
    int cost=current.min-low+fps-f+(p==ping?0:(p==0?6:p)-ping)+(c==cap?0:(c==0?6:c)-cap);
    if(cost==0||cost>best)continue;
    int count=source.Count(r=>Plan9.Fits(r,minimumLobby[low],maxPlayers[c],maxPing[p],minFps[f]));
    if(count==0||cost==best&&count<=num)continue;
    best=cost;num=count;change=new Search9{game=place,filters=new[]{style,slot,p,c,f},min=low,weight=current.weight};
   }
   if(change!=null)Section85(b,"Unlock "+num+" servers",Wrap("Smallest change in filter steps. Exclusions and seat requirements stay in force."),Wrap(Describe9(change)),Go("Apply changes",()=>SetSearch9(change),152));
  }
  void Servers9(StackPanel b){
   if(place==null){b.Children.Add(Go("Choose game",()=>Nav(0)));return;}
   string game=place;
   var current=new Search9{game=game,filters=Filters(),min=LobbyThreshold(),weight=nine.weight};
   int bad;List<int> times;nine.misses.TryGetValue(game,out bad);nine.loads.TryGetValue(game,out times);
   var picks=Picks9(nine.weight);var top=new StackPanel();
   var blend=new Slider{Minimum=0,Maximum=10,TickFrequency=1,IsSnapToTickEnabled=true,Value=nine.weight,Height=30};
   Action previewList=()=>{
    top.Children.Clear();int n=0;
    foreach(var r in Picks9((int)blend.Value).Take(3))top.Children.Add(GroupLine(T(++n+"     "+RoomLine9(r),13,n==1?Accent:Muted),Row(groupPlace9==game?(FrameworkElement)Do9("Invite",()=>Invite9(r),80):new Border(),Act("Join",()=>{if(game==place)Request(r);},80))));
   };
   blend.ValueChanged+=delegate{previewList();};previewList();
   Section85(b,NameOf(game),Wrap("Current    "+RoomLine9(pool.FirstOrDefault(x=>x.id==live.job))),Wrap((times==null?"Awaiting confirmed joins":Travel9(game)+"s typical load over "+times.Count+" joins")+"   ·   "+bad+" unsuccessful   ·   "+picks.Count+" candidates   ·   "+(after!=null?"at least ":"")+Duration((int)Math.Min(int.MaxValue,(long)picks.Count*opt.Seconds))+" of listed intervals if seats hold"),
    Pair(T("Lower ping",12,Tone),T("Fewer players",12,Tone)),blend,top,
    Row(Do9("Use balance",()=>{if(game!=place||Locked||run.On)return;style=0;nine.weight=(int)blend.Value;SaveFilters();Render();Refresh9();}),Do9("Recheck",()=>{if(game==place&&!Locked&&!run.On)Reload();}),Do9("Stay",()=>{if(run.On)Stay();watching9=null;Report9("Staying here.");}),Do9("Hop",DirectManualHop)));
   if(groupPlace9==game)Section85(b,"Group search",Wrap(party9+" seats required. Use Hop to fall back to another fresh match."),Do9("Search solo",()=>{if(Locked||run.On)return;party9=1;groupPlace9=null;Refresh9();}));
   if(picks.Count==0)Repair9(b,current);
   var capBox=Entry85("50",null,70);var label=Entry85("",null,170);label.MaxLength=40;
   Section85(b,"One-time ping alert",Wrap("Checked on normal server refreshes while you remain in this session."),Row(Label85("Target ms",capBox),Gap(Do9(watching9==game?"Cancel alert":"Notify me",()=>{
    if(watching9==game){watching9=null;Refresh9();return;}
    int n;if(game!=place||!InGame||live.place!=game||!int.TryParse(capBox.Text,out n)||n<1||n>999){Report9("Connect to the selected game and enter 1–999 ms.");return;}
    watching9=place;watchJob9=live.job;threshold9=n;Refresh9();
   }),10)));
   Section85(b,"Saved searches",Wrap("Now   "+Describe9(current)),Row(Label85("Name",label),Gap(Do9("Save search",()=>{
    if(game!=place||String.IsNullOrWhiteSpace(label.Text))return;current.name=label.Text.Trim();nine.searches.RemoveAll(x=>x.game==game&&x.name==current.name);
    if(nine.searches.Count>=100){Report9("Remove a search first.");return;}nine.searches.Add(current);Save();Refresh9();
   }),10)));
   foreach(var s in nine.searches.Where(x=>ValidSearch9(x)&&x.game==game))b.Children.Add(GroupLine(Col(T(s.name,14,Ink,true),T(Describe9(s),12,Muted)),Row(Do9("Apply",()=>SetSearch9(s),85),Do9("Remove",()=>{nine.searches.Remove(s);Save();Refresh9();},85))));
  }
 }
}
