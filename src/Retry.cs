using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Hopline {
 public sealed partial class Shell {
  const int BufferSize=12, LowWater=8;
  readonly List<Room> queue=new List<Room>(BufferSize);
  int failures, failureAtSend;
  long retryAt, earliestRefresh, lastRefresh=-60000;
  string retryReason, lateJob, resumeCursor;
  bool retrying,stopAlt;
  string StopLabel {get{return stopKey?(stopAlt?"Ctrl Alt S":"F7"):"Stop";}}
  int RetryLeft {get{return (int)Math.Max(0,(retryAt-Now+999)/1000);}}
  int BufferAge {get{return fetched==DateTime.MinValue?Int32.MaxValue:(int)Math.Max(0,(DateTime.UtcNow-fetched).TotalSeconds);}}
  bool HasQueue {get{return queue.Count>0 && BufferAge<60;}}
  bool SameGame {get{return !live.active||live.place==null||live.place==run.Place;}}
  string SessionHint {get{return stopKey?"Press "+StopLabel+" to stop.":"Use Stop in BestClient.";}}
  void LineUp(){
   queue.Clear();
   foreach(var item in choices){
    if(queue.Count>=BufferSize)break;
    if(Browser.HasCapacity(item,seats[slot],HopTravellers(null),true)&&Allowed85(item)&&!history.Seen(item.id)&&!String.Equals(item.id,live.job,StringComparison.OrdinalIgnoreCase)
       &&!String.Equals(item.id,pending,StringComparison.OrdinalIgnoreCase))queue.Add(item);
   }
  }
  void Prefetch(){
   if(closing||unavailable||!run.On||armed||busy||preview||place==null||Browser.Wait>0||Now<earliestRefresh)return;
   if(lastRefresh<0 || BufferAge>=24 || queue.Count<LowWater && Now-lastRefresh>=6000)Reload();
  }
  void ResetRetries(){
   failures=0;retrying=false;retryAt=0;lateJob=null;retryReason=null;
  }
  void ArmRetry(string reason,int minimum=1,string late=null){
   if(!run.On||closing)return;
   if(!SameGame||run.Place!=place){StopAuto("Auto hop stopped. Your game changed.",true);return;}
   if(++failures>=5){
    StopAuto("Auto hop stopped after 5 consecutive failures. "+reason,true);return;
   }
   int wait=Math.Max(Math.Max(minimum,HasQueue?0:Browser.Wait),Math.Min(15,1<<Math.Min(4,failures-1)));
   retryAt=Now+wait*1000L;
   retrying=true;lateJob=late;retryReason=reason;
   Note(reason+"  "+SessionHint,true);
   UpdateRun();
  }
  void FailedJoin(string state,string reason){
   string attempted=pending;
   if(attempted==null)return;
   Strike95();Result9(false);book.failures++;bad++;TraceJoin(state+"  "+attempted.Substring(0,8));history.Mark(attempted,state);
   pending=null;
   if(run.On)ArmRetry(reason,1,attempted);
   else {Note(reason,true);Flash(state);}
   Render();
  }
  bool AcceptLate(){
   if(!retrying||lateJob==null||!live.active||!live.accepted||live.serial<=serial||
      live.place!=run.Place||!String.Equals(live.job,lateJob,StringComparison.OrdinalIgnoreCase))return false;
   Complete(lateJob);
   return true;
  }
  void Complete(string expected){
   bool match=live.place==(pendingPlace??place)&&String.Equals(live.job,expected,StringComparison.OrdinalIgnoreCase);
   pending=null;
   Flash(match?"Joined in "+((Now-requestTime)/1000.0).ToString("0.0")+"s":"Roblox redirected the join");
   if(match){strikes95=0;cool95=0;}Result9(match);
   if(match){good++;joinMs+=Now-requestTime;}else bad++;TraceJoin((match?"Connected  ":"Redirect  ")+expected.Substring(0,8)+"   "+(Now-requestTime)+" ms");
   history.Mark(expected,match?"Connected":"Redirected");
   if(!match){
    bool repeated=live.job==selectedBefore||live.job==run.Anchor;
    if(!RememberLive())return;
    if(run.On)ArmRetry(repeated?"Roblox redirected to an excluded server.":"Unexpected destination. Trying a new ID.");
    else Note("Roblox redirected the join. The destination is excluded.",true);
   }else if(run.On){
    ResetRetries();
    if(!run.Confirm(expected,live,Now)){
     UnregisterStop();stopReason="Auto hop stopped. The place changed.";Note(stopReason,true);
    }else if(!run.On){
     UnregisterStop();stopReason="Hop limit reached. Joined "+run.Count+" servers.";Note(stopReason);
    }else Note("Connected. Timer restarted.  "+SessionHint);
   }else Note("Connected to "+expected.Substring(0,8).ToUpperInvariant()+".");
   Render();
  }
  bool RememberLive(){
   if(!live.active||live.job==null||live.place==null)return true;
   try{history.Reserve(live.place,live.job);return true;}
   catch{if(run.On)StopAuto("Cannot save server IDs. Auto hop stopped.",true);else Note("Unable to save server history.",true);return false;}
  }
  void SetCadence(){
   if(preview||closing)return;
   int ms=sleeping&&!run.On&&recorder==null&&room==null&&book.alarms.Count==0?(economy&&book.active==null&&!InGame?4000:2000):1000;
   if(!InGame&&!live.active&&!run.On&&!armed&&!retrying&&pending==null&&room==null&&recorder==null&&book.active==null&&book.alarms.Count==0&&!clicking&&!active85&&!Active95&&!muted9&&!checkingMic9&&!routeOn95&&deadline105==0&&!playerFocused&&timers95.Count==0&&(view==0||view==7&&section!=8)&&meetCount9==0)ms=focusHook==IntPtr.Zero?4400:sleeping?18000:6000;
   if(routeOn95)ms=1000;
   if(pending!=null)ms=400;
   else if(run.On&&!armed){
    long wait=(retrying?retryAt:run.Due)-Now;
    if(!retrying&&wait>5000)wait-=5000;
    if(wait>0)ms=(int)Math.Max(50,Math.Min(1000,wait));
   }
   if(timer.Interval.TotalMilliseconds!=ms)timer.Interval=TimeSpan.FromMilliseconds(ms);
  }
  FrameworkElement QueuePanel(){
   var list=new StackPanel();
   int visible=5;
   var heading=Pair(Section("Up next"),T(queue.Count+" candidates",11.5,Muted));
   list.Children.Add(Gap(heading,10,0,10,7));
   int n=0;
   foreach(var room in queue.Take(visible)){
    var id=T(room.Short,13,n==0?Ink:"#B9CAE6",true);id.FontFamily=new System.Windows.Media.FontFamily("Consolas");
    var row=Pair(Row(Gap(T((++n).ToString("00"),11,n==1?Accent:Muted,true),0,0,9),id),
         T(room.ping.GetValueOrDefault()>0?room.ping+" ms":"—",11,Muted));
    row.Height=fit?20:30;row.ToolTip=room.id;list.Children.Add(Gap(row,10,0,10));
   }
   if(n==0)list.Children.Add(Gap(T(busy?"Finding servers…":"Waiting for servers",12,Muted),10));
   return list;
  }
 }
}

