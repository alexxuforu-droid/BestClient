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
 public static class GroupPlan9 {
  public static string[] Common(string input){
   var lines=input.Split(new[]{';','\n'},StringSplitOptions.RemoveEmptyEntries).Take(31).ToArray();
   if(lines.Length<2||lines.Length>30)return new string[0];
   return lines.Select(x=>x.Split(new[]{',',' ','\r'},StringSplitOptions.RemoveEmptyEntries).Where(v=>History.Place(v)==v).Distinct().Take(40)).Aggregate((a,b)=>a.Intersect(b)).Take(3).ToArray();
  }
  public static string Local(DateTime when,TimeZoneInfo origin,TimeZoneInfo target){
   if(origin.IsInvalidTime(when)||origin.IsAmbiguousTime(when))return "Choose a time outside the DST change";
   return TimeZoneInfo.ConvertTime(when,origin,target).ToString("ddd, MMM d   HH:mm");
  }
  public static bool Fresh(long ticks,long now){return ticks>0&&ticks<=now&&now-ticks<=450000000L;}
  public static int Worst(IEnumerable<int> ratings){return ratings.Where(x=>x>=1&&x<=5).DefaultIfEmpty(0).Min();}
 }
 public sealed partial class Shell{
  readonly Dictionary<long,string> team9=new Dictionary<long,string>();
  int party9=1,meetCount9;long meetUntil9,nextMeet9;
  Action checkFriends9;
  string groupPlace9,shortlist9="",groupGame9="";
  readonly Dictionary<string,string> zones9=new Dictionary<string,string>();
  string when9="";
  void Friends9(StackPanel b,CancellationToken ct){
   var names9=team9.Values.ToList();var game=Entry85(groupGame9==""?place:groupGame9,null,172);
   var size=Entry85(Math.Max(1,team9.Count).ToString(),null,72);
   var minutes=Entry85("30",null,72);
   Section85(b,"Play together   /   "+(names9.Count+1)+" players",Wrap(names9.Count==0?"Select + Group under Friends → Playing now, or add saved friends below.":String.Join("   /   ",names9)),
    Row(Do9("Open friends",()=>{localList=false;Switch(2);}),Label85("Place ID",game),Gap(Go("Find seats",()=>{
     string id=History.Place(game.Text);if(id==null||Locked||run.On){Report9("Enter a game and stop any current hop.");return;}
     groupGame9=groupPlace9=id;party9=team9.Count+1;OpenGame(id);Open9(0);
    }),10),Gap(Do9("Clear group",()=>{if(Locked||run.On)return;party9=1;team9.Clear();meetCount9=0;groupPlace9=null;Refresh9();}),10)),
    Wrap("Choose a lobby in Servers. Hop rechecks seats and can pick another lobby. Review the invitation before copying it. Nothing is sent automatically."));
   var saved=new WrapPanel();
   foreach(var f in db.friends.Take(24)){
    long id;if(!long.TryParse(f.Key,out id)||id<=0)continue;
    saved.Children.Add(Gap(Act((team9.ContainsKey(id)?"− ":"+ ")+f.Value,()=>{if(!team9.Remove(id)&&team9.Count<29)team9[id]=f.Value;meetCount9=0;Refresh9();},145),0,3,7,3));
   }
   if(saved.Children.Count>0)b.Children.Add(Gap(saved,0,0,0,14));
   Section85(b,"Meetup alert",Wrap("Checks visible presence once a minute while Friends → Playing now is open. Stops after the first match or deadline."),Row(Label85("Online",size),Gap(Label85("Minutes",minutes),9),Gap(Do9(meetCount9>0?"Cancel":"Set and open",()=>{
    if(meetCount9>0){meetCount9=0;Refresh9();return;}
    int n,m;if(!int.TryParse(size.Text,out n)||n<1||n>team9.Count||!int.TryParse(minutes.Text,out m)||m<1||m>180){Report9("Choose a group first. Set a valid count and 1–180 minutes.");return;}
    meetCount9=n;meetUntil9=Now+60000L*m;localList=false;Switch(2);
   }),10)));
   var lists=Entry85(shortlist9,null,380);var result=new StackPanel();
   Section85(b,"Pick for us",Wrap("Enter one list per person. Separate IDs with commas and lists with semicolons. Only shared games qualify."),Row(lists,Gap(Do9("Match lists",()=>{shortlist9=lists.Text;result.Children.Clear();var common=GroupPlan9.Common(lists.Text);if(common.Length==0)result.Children.Add(Wrap("No shared place IDs."));foreach(string id in common)result.Children.Add(GroupLine(T(NameOf(id)+"   ·   on every list",14,Ink),Act("Check seats",()=>{game.Text=id;Report9("Place selected. Use Find seats for your group.");})));}),10)),result);
   var time=Entry85(when9==""?DateTime.Now.AddHours(1).ToString("yyyy-MM-dd HH:mm"):when9,null,185);
   var rows=new StackPanel();var clocks=new List<Action<DateTime>>();
   foreach(string who in team9.Select(x=>x.Value+" #"+x.Key).DefaultIfEmpty("Guest")){
    var zone=new ComboBox{Width=320,ItemsSource=TimeZoneInfo.GetSystemTimeZones(),DisplayMemberPath="DisplayName",SelectedValuePath="Id",SelectedValue=zones9.ContainsKey(who)?zones9[who]:TimeZoneInfo.Local.Id};
    var value=T("",13,Accent,true);
    clocks.Add(dt=>{var tz=zone.SelectedItem as TimeZoneInfo;if(tz!=null){zones9[who]=tz.Id;value.Text=GroupPlan9.Local(dt,TimeZoneInfo.Local,tz);}});
    rows.Children.Add(GroupLine(T(who,13,Ink),Row(zone,Gap(value,10))));
   }
   Section85(b,"Meetup times",Row(Label85("Your local time   /   yyyy-MM-dd HH:mm",time),Gap(Do9("Convert",()=>{
    DateTime dt;if(!DateTime.TryParseExact(time.Text,"yyyy-MM-dd HH:mm",CultureInfo.InvariantCulture,DateTimeStyles.None,out dt)){Report9("Use yyyy-MM-dd HH:mm.");return;}when9=time.Text;foreach(var fn in clocks)fn(dt);
   }),10)),rows);
  }
  void Invite9(Room r){
   if(groupPlace9!=place||!Browser.Fresh(r,DateTime.UtcNow)||r.Space<party9||!Allowed85(r)||history.Seen(r.id)){Report9("Refresh for a current lobby with room for everyone.");return;}
   var link=Browser.Link(place,r.id,true);
   if(MessageBox.Show(this,NameOf(place)+"   ·   "+r.Space+" available seats\n"+String.Join(", ",team9.Values)+"\n\n"+link+"\n\nCopy this public link?","Review invitation",MessageBoxButton.OKCancel)==MessageBoxResult.OK)Copy(link);
  }
  class Peer9 {public string answer,pick;public int rating;public bool skip;public long time;}
  readonly Dictionary<string,Peer9> peer9=new Dictionary<string,Peer9>();
  string round9;long roundStart9;
  void ClearGroup9(){peer9.Clear();round9=null;roundStart9=0;}
  bool Receive9(Signal8 s){
   if(s.payload==null||!s.payload.StartsWith("p9|",StringComparison.Ordinal))return false;
   if(room==null||!room.votes.ContainsKey(s.sender))return true;
   string[] p=s.payload.Split('|');Guid id;int rating;
   if(p.Length!=7||!Guid.TryParseExact(p[1],"N",out id)||!int.TryParse(p[4],out rating)||rating<0||rating>5||p[3]!=""&&History.Place(p[3])!=p[3]||!new[]{"","yes","no"}.Contains(p[2]))return true;
   if(p[6]=="start"&&s.time>roundStart9){ClearGroup9();round9=p[1];roundStart9=s.time;}
   Peer9 old;
   if(p[1]!=round9||s.time<roundStart9||s.time>roundStart9+TimeSpan.TicksPerMinute*10||peer9.TryGetValue(s.sender,out old)&&s.time<=old.time)return true;
   peer9[s.sender]=new Peer9{answer=p[2],pick=p[3],rating=rating,skip=p[5]=="1",time=s.time};
   if(page9==3)Refresh9();return true;
  }
  void Post9(string action,string value){
   if(room==null||!room.connected){Report9("Connect to a squad first.");return;}
   if(action=="start"){ClearGroup9();round9=Guid.NewGuid().ToString("N");roundStart9=DateTime.UtcNow.Ticks;}
   if(round9==null||DateTime.UtcNow.Ticks-roundStart9>TimeSpan.TicksPerMinute*10){Report9("Start a new round.");return;}
   Peer9 p;if(!peer9.TryGetValue(room.Self,out p))p=new Peer9();
   string pick=action=="pick"?value:p.pick;string ready=action=="ready"?value:p.answer;
   string payload=String.Join("|","p9",round9,ready??"",pick??"",action=="rate"?value:p.rating.ToString(),action=="pick"?"0":action=="skip"?!p.skip?"1":"0":p.skip?"1":"0",action=="start"?"start":"update");
   Publish(new Signal8{type="kit",payload=payload});
  }
  void Squad9(StackPanel b,CancellationToken ct){
   var r=room;
   if(r==null){Section85(b,"Shared rounds",Wrap("Open a squad to run a ready check, rate the connection and rotate game picks."),Go("Open squad",()=>Desk(1)));return;}
   var roster=r.votes.Keys.OrderBy(x=>x,StringComparer.Ordinal).ToList();
   var members=roster.Where(peer9.ContainsKey).Select(id=>peer9[id]).ToList();
   var picks=members.Where(p=>!string.IsNullOrEmpty(p.pick)).ToList();int skips=members.Count(p=>p.skip&&picks.Count>0&&p.time>=picks[0].time);
   var lineup=new StackPanel();
   foreach(string id in roster){
    Peer9 p;if(!peer9.TryGetValue(id,out p))p=new Peer9();
    lineup.Children.Add(GroupLine(T((id==r.Self?"You":id.Substring(0,6))+"    ·    "+(p.answer=="yes"?"Ready":p.answer=="no"?"Declined":"Waiting")+"    ·    "+(p.rating==0?"Unrated":p.rating+"/5"),14,Ink),T(String.IsNullOrEmpty(p.pick)?"No pick":NameOf(p.pick),13,Tone)));
   }
   Section85(b,"Ready check",Wrap("Ten-minute rounds. Starting a new round clears the group’s votes. Your replies are sent to this squad."),Row(Do9("New round",()=>Post9("start","")),Do9("Ready",()=>Post9("ready","yes")),Do9("Decline",()=>Post9("ready","no")),Do9("Refresh",Refresh9)),lineup);
   int worst=GroupPlan9.Worst(members.Select(x=>x.rating));
   Section85(b,"Rate this connection",Wrap(worst==0?"Rate 1 for poor, 5 for excellent.":worst<=2?"Lowest rating "+worst+"/5. Look for another lobby before moving the group.":"Lowest rating "+worst+"/5. Stay if everyone is ready."),Row(Enumerable.Range(1,5).Select(x=>Do9(x.ToString(),()=>Post9("rate",x.ToString()),60)).ToArray()));
   var pick=Entry85(place,null,154);var next=picks.Skip(skips*2>roster.Count?1:0).FirstOrDefault();
   Section85(b,"Shared rotation",Wrap("One pick per member in roster order. A majority skips the first choice. Clear your pick after playing to pass the turn. "+skips+" skip votes."),Row(pick,Gap(Do9("Submit pick",()=>{var id=History.Place(pick.Text);if(id!=null)Post9("pick",id);}),8),Do9("Toggle skip",()=>Post9("skip","")),Do9("Clear my pick",()=>Post9("pick",""))),
    next==null?Wrap("Waiting for picks."):(FrameworkElement)GroupLine(T(NameOf(next.pick),15,Accent,true),Act("Open",()=>OpenGame(next.pick))));
   var info=Wrap("Latest host destinations expire after 45 seconds.");var job=r.latest;long sent=r.latestAt;
   Section85(b,"Catch up",info,Do9("Check seats",async ()=>{
    if(room!=r||!History.ValidJob(job)||!GroupPlan9.Fresh(sent,DateTime.UtcNow.Ticks)){info.Text="No fresh destination. Request a new one from the host.";return;}
    try{
     var page=await Browser.LoadFresh(r.Target,0,null,ct);if(room!=r||ct.IsCancellationRequested||job!=r.latest||!GroupPlan9.Fresh(sent,DateTime.UtcNow.Ticks)){info.Text="Destination expired.";return;}
     var target=page.data.FirstOrDefault(x=>x.id==job);info.Text=NameOf(r.Target)+"   ·   "+job.Substring(0,8)+"   ·   "+(target==null?"Seat status unknown":target.Space+" seats at "+DateTime.Now.ToString("T"));
    }catch{info.Text="Could not confirm seats.";}
   }));
  }
 }
}
