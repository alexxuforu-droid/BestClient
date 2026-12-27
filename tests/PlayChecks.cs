using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using Hopline;
using Page=Hopline.Page;
partial class PlayChecks {
 static Shell w;
 static BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 static object Get(string key){return typeof(Shell).GetField(key,flags).GetValue(w);}
 static void Set(string key,object val){typeof(Shell).GetField(key,flags).SetValue(w,val);}
 static object Call(string key,params object[] args){return typeof(Shell).GetMethod(key,flags).Invoke(w,args);}
 static void Require(bool yes,string msg){if(!yes)throw new Exception(msg);Console.WriteLine("PASS "+msg);}
 static Room Make(int count,int? ping){return new Room{id=Guid.NewGuid().ToString(),maxPlayers=50,playing=count,ping=ping};}
 [STAThread] static void Main(){
  var root=Path.Combine(Path.GetTempPath(),"BC-play-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(root);
  var app=new Application();
  var h=new History(root);
  Room quiet=Make(3,47),busy=Make(22,25),lag=Make(1,182),unknown=Make(0,null),repeat=Make(1,1);
  h.Reserve("123",repeat.id);
  var ranked=Browser.Choose(new[]{busy,quiet,lag,unknown,repeat},h,null,1,0);
  Require(ranked.SequenceEqual(new[]{quiet,busy,lag,unknown}),"balance population and latency, reject repeats");
  Require(Browser.Choose(new[]{quiet,busy},h,quiet.id,1,0).Single()==busy,"skip current server");
  var status=new FriendStatus{userPresenceType=2,userId=7,placeId=123,gameId=quiet.id};
  Require(status.Availability(quiet)=="Open"&&status.Availability(busy)=="Unknown","friend capacity only for matching job");
  quiet.playing=50;Require(status.Availability(quiet)=="Full","full friend lobby");
  status.isPrivateServer=true;Require(!status.HasServer&&status.Label()=="Private server","no direct join for explicitly private servers");
  status.isPrivateServer=false;
  status.gameId=null;Require(!status.HasServer&&status.Availability(quiet)=="Unknown","hidden server has no inferred access");
  var book=new Logbook();
  PlaySummary.Archive(book,1);Require(book.recentSessions.Count==0,"ignore idle opens");
  for(int i=1;i<=80;i++){book.elapsed=i;book.joins=i;PlaySummary.Archive(book,i);}
  Require(book.recentSessions.Count==60&&book.recentSessions[59].seconds==21&&PlaySummary.Pace(1,0)=="—","bounded snapshots and zero-time rate");
  Require(!PlaySummary.UseEconomy(0,true)&&!PlaySummary.UseEconomy(1,false)&&PlaySummary.UseEconomy(1,true)&&PlaySummary.UseEconomy(2,false),"power mode policy");
  w=new Shell(root,true);
  Call("SetPlace","123",false);
  Call("Island",false);
  Nine(root);OrbitTests(root);ClientTests(root);
  Set("book",book);Set("compareOpen",true);
  foreach(int i in new[]{0,1,2,3,4,5,6,7,8,9}){
   if(i<7)Call("Nav",i);
   else if(i==7)Call("Desk",0);
   else if(i==8)Call("Desk",5);
   else Call("Switch",2,"");
   var tab=Get("view");var section=Get("section");
   Set("lastLaunch",-30000L);Set("busy",true);
   var pick=Make(3,30);
   Func<string,int,string,CancellationToken,Task<Page>> load=(p,s,c,t)=>Task.FromResult(new Page{data=new List<Room>{pick}});
   Set("PreviewFreshPage",load);
   Call("ReadIsland");
   for(int frame=0;frame<90;frame++)Call("StepIsland",1.0/60);
   var button=(Button)Get("quickButton");
   Require(button.IsEnabled&&button.Visibility==Visibility.Visible&&button.IsHitTestVisible,"island button usable "+i);
   Call("Morph",true,true);Call("StepIsland",0.035);
   Require(button.IsEnabled&&button.Visibility==Visibility.Visible&&button.IsHitTestVisible,"hop while expanding "+i);
   button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   Require((string)Get("pending")==pick.id&&((string)Get("PreviewJoinLink")).Contains(pick.id)&&tab.Equals(Get("view"))&&section.Equals(Get("section"))&&!w.IsVisible,"island verified hop without opening or changing view "+i);
   Require(((TextBlock)Get("capsule")).Text.StartsWith("Hopping"),"island progress "+i);
   Call("IslandHop");
   Require((string)Get("pending")==pick.id,"ignore second click during join "+i);
   Set("pending",null);
  }
  Call("SetPlace","234",true);
  Require((int)Get("view")==7&&(int)Get("section")==2,"detected place change keeps Friends open");
  Set("lastLaunch",-30000L);Set("unavailable",true);Call("ReadIsland");
  Call("IslandHop");Require(Get("pending")==null,"offline guard");
 }
}
