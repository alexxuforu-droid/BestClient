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
using System.Web.Script.Serialization;
using Path=System.IO.Path;
namespace Hopline {
 public class HuntRecord {
  public string goal,place,server,previous;
  public int attempts,seconds;
  public long ended;
  public bool found;
  public void Count(string game,string job){
   if(game!=place||!History.ValidJob(job)||previous==job)return;
   previous=job;attempts++;
  }
 }
 public class ServerAlarm {
  public string place,job,label;public int seconds;public long due;public bool rang;
 }
 public class Logbook {
  public List<PlaySummary> recentSessions=new List<PlaySummary>();
  public HuntRecord active;
  public List<HuntRecord> hunts=new List<HuntRecord>();
  public List<ServerAlarm> alarms=new List<ServerAlarm>();
  public Dictionary<string,long> seen=new Dictionary<string,long>();
  public Dictionary<string,int> longPlay=new Dictionary<string,int>();
  public List<RadarGame> radar=new List<RadarGame>();
  public int joins,elapsed,failures;public bool running;public string lastServer;
 }
 public sealed partial class Shell {
  Logbook book=new Logbook();bool recovered,pausedHunt,huntKey,markKey;
  int deskTab;ScrollViewer deskScroll;long lastCheckpoint,lastOps;string statsJob,playedJob;int streak;
  string goalDraft="",timerDraft="",lengthDraft="300";
  TextBlock huntReadout,sessionClock;readonly Dictionary<ServerAlarm,TextBlock> readouts=new Dictionary<ServerAlarm,TextBlock>();
  string LedgerPath{get{return Path.Combine(history.folder,"sessions8.json");}}
  static void AtomicJson(string path,object value){
   ProfileUpgrade.WriteSafe(path,new JavaScriptSerializer{MaxJsonLength=32000000}.Serialize(value),true);
  }
  static TState LoadJson<TState>(string path) where TState:class{
   foreach(string p in new[]{path,path+".bak"})try{
    if(File.Exists(p)&&new FileInfo(p).Length<32000000){
     var state=new JavaScriptSerializer{MaxJsonLength=32000000}.Deserialize<TState>(File.ReadAllText(p));
     if(state!=null)return state;
    }
   }catch{}
   return null;
  }
  void StartBook(){
   if(preview)return;
   book=LoadJson<Logbook>(LedgerPath)??new Logbook();recovered=book.running;
   pausedHunt=book.active!=null;
   if(book.recentSessions==null)book.recentSessions=new List<PlaySummary>();
   if(!recovered){book.joins=book.elapsed=book.failures=0;book.lastServer=null;}
   if(recovered)statsJob=book.lastServer;
   history.SeedDates(book.seen);
   book.running=true;Checkpoint();
  }
  void Checkpoint(){
   if(preview)return;
   try{AtomicJson(LedgerPath,book);lastCheckpoint=Now;}
   catch{Note("Session checkpoint failed. Check free space.",true);}
  }
  bool InGame{get{return live.active&&live.accepted&&History.ValidJob(live.job)&&live.place!=null;}}
  bool InDesk(int tab){return !closing&&stage!=null&&view==7&&section==8&&selected==null&&deskTab==tab;}
  void Desk(int tab){
   deskTab=tab;selected=null;homeHeader=null;Switch(8);
  }
  void Redraw(int tab){
   if(!InDesk(tab))return;double y=deskScroll==null?0:deskScroll.VerticalOffset;
   RefreshHub();var sc=deskScroll;
   if(y>0&&sc!=null&&!preview)Dispatcher.BeginInvoke(new Action(()=>{if(deskScroll==sc)sc.ScrollToVerticalOffset(y);}),System.Windows.Threading.DispatcherPriority.Loaded);
  }
  static FrameworkElement Slab(string title,FrameworkElement child){
   var content=Col(Gap(T(title,17,Ink,true),0,0,0,12),child);content.VerticalAlignment=VerticalAlignment.Top;return Box(Card,14,content,17,Line);
  }
  static FrameworkElement GroupLine(FrameworkElement left,FrameworkElement right){
   return Gap(Pair(left,right),0,5,0,7);
  }
  void DeskPage(CancellationToken ct){
   string[] labels={"Hunt & timers","Squad","Radar","Explore","Clips","Performance","Toolkit","Playbook","Orbit"};
   string[] titles={"Hunt log","Squad room","Update radar","Beyond trending","Clip studio","Performance","Field kit","Playbook","Orbit"};
   string[] subtitles={"Track attempts and server respawns","Stay together across public servers","Updates and public launches","Friends’ favorites, similar games and old favorites","Mark highlights and edit saved replays","Memory limits, recovery and portable settings","Player tools   /   "+(place==null?"Select a game":NameOf(place)),"Server planning, friends and local tools","Your workspace   /   BestClient 9.5"};
   sessionClock=T("",12,Accent,true);
   var text=Col(Row(Dot(InGame?Green:Accent),Gap(T("Sessions",13,Frost,true),8),Gap(sessionClock,17)),Gap(T(titles[deskTab],35,Ink,true),0,3),Gap(T(subtitles[deskTab],13,Frost),0,4));
   var hero=Panorama(Gap(text,34),145,deskTab==4);hero.CornerRadius=new CornerRadius(0);hero.BorderThickness=new Thickness(0);
   var tabs=Choices(labels,deskTab,i=>Desk(i));
   var body=new StackPanel();
   var scroll=deskScroll=new ScrollViewer{Content=Gap(body,26,0,26,25),VerticalScrollBarVisibility=ScrollBarVisibility.Hidden,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
   stage.Child=GridOf(false,new double[]{145,68,-1},hero,Gap(tabs,26,13,26,13),scroll);
   if(deskTab==0)HuntView(body);
   else if(deskTab==1)SquadView(body);
   else if(deskTab==2)RadarView(body,ct);
   else if(deskTab==3)ExploreView(body,ct);
   else if(deskTab==4)ClipsView(body,ct);
   else if(deskTab==5)BudgetView(body);else if(deskTab==6)Kit(body,ct);else if(deskTab==7)Playbook9(body,ct);else OrbitPage95(body,ct);
   Reach85(scroll);LiveLabels();Reveal(body,0,6);
  }
  void LiveLabels(){
   if(stage==null||section!=8||selected!=null||compact)return;
   if(sessionClock!=null)sessionClock.Text=Duration(book.elapsed)+" played    /    "+book.joins+" servers";
   if(deskTab!=0)return;
   var h=book.active;
   if(h!=null&&huntReadout!=null)huntReadout.Text=(pausedHunt?"Paused":!InGame||live.place!=h.place?"Waiting for game":"Hunting")+"    ·    "+h.attempts+" attempts    ·    "+Duration(h.seconds);
   var now=DateTime.UtcNow.Ticks;
   foreach(var pair in readouts){
    long left=(pair.Key.due-now+9999999)/10000000;
    pair.Value.Text=(InGame&&live.job==pair.Key.job?"Here   ·   ":"")+pair.Key.job.Substring(0,8).ToUpperInvariant()+"   ·   "+(left<=0?"Ready":Duration((int)left));
    pair.Value.Foreground=B(left<=0?Green:Muted);
   }
  }
  void TickBook(){
   var now=DateTime.UtcNow.Ticks;bool save=false;
   foreach(var a in book.alarms)if(!a.rang&&a.due<=now){
    a.rang=true;save=true;Notify8(a.label+" ready  ·  "+a.job.Substring(0,8));
   }
   long elapsed=(Now-lastOps)/1000;if(elapsed<1)return;lastOps+=elapsed*1000;
   if(elapsed>12)elapsed=0;
   Tick9((int)elapsed);
   var h=book.active;
   if(InGame){
    if(statsJob!=live.job){statsJob=book.lastServer=live.job;book.joins++;save=true;}
    book.elapsed+=(int)elapsed;book.seen[live.place]=now;
    if(playedJob!=live.job){playedJob=live.job;streak=0;}
    int old=streak;streak+=(int)elapsed;
    if(streak>=120){
     int current;book.longPlay.TryGetValue(live.place,out current);
     book.longPlay[live.place]=current+(old<120?streak:(int)elapsed);
    }
    if(!pausedHunt&&h!=null&&h.place==live.place&&!Locked){
     h.Count(live.place,live.job);h.seconds+=(int)elapsed;
    }
   }else{playedJob=null;streak=0;}
   if(save||InGame&&Now-lastCheckpoint>=45000)Checkpoint();
   if(!sleeping)LiveLabels();
   SquadTick();KitTick();if(!competitive)RadarTick();
  }
  long priorityUntil;
  void Notify8(string message){if(Quiet9)return;if(Defer11(message))return;priorityUntil=Now+5000;Note(message);Flash(message);if(trayIcon!=null)try{trayIcon.ShowBalloonTip(4500,"BestClient",message,System.Windows.Forms.ToolTipIcon.Info);}catch{}}
  void Found(){
   var h=book.active;if(h==null||pausedHunt)return;
   if(!InGame||live.place!=h.place||Locked){Note("Wait for a confirmed connection to the hunt game.");return;}
   h.Count(live.place,live.job);h.server=live.job;h.found=true;
   if(run.On)StopButton();StopFollowing();
   FinishHunt();Notify8("Found "+h.goal+" in "+h.attempts+" attempts");
  }
  void FinishHunt(){
   var h=book.active;if(h==null)return;
   h.ended=DateTime.UtcNow.Ticks;book.hunts.Insert(0,h);book.active=null;pausedHunt=false;
   if(book.hunts.Count>300)book.hunts.RemoveAt(300);
   Checkpoint();UnregisterStop();Redraw(0);
  }
  void HuntView(StackPanel body){
   var h=book.active;
   if(recovered){
    body.Children.Add(Gap(Box(Ocean,10,Pair(T("Recovered your last checkpoint. Automation is off.",13,Accent),Act("Dismiss",()=>{recovered=false;Redraw(0);})),9),0,0,0,10));
   }
   ComparePanel(body);
   var hunt=new StackPanel();var timers=new StackPanel();
   if(h==null){
    var field=FieldText(goalDraft);field.TextChanged+=delegate{goalDraft=field.Text;};
    hunt.Children.Add(Gap(T("Target   ·   "+(place==null?"Select a game first":NameOf(place)),13,Muted),0,0,0,8));
    hunt.Children.Add(GridOf(true,new double[]{-1,104},field,Gap(Go("Start",()=>{
     if(place==null||String.IsNullOrWhiteSpace(goalDraft)){Note("Load a game and name the target first.");return;}
     ArmStop();book.active=new HuntRecord{goal=goalDraft.Trim(),place=place};pausedHunt=false;
     if(InGame)book.active.Count(live.place,live.job);
     Checkpoint();Redraw(0);
    },94),10)));
    hunt.Children.Add(Gap(Wrap("Each confirmed server counts once per visit. Mark a find to stop hopping and save the server."),0,12));
   }else{
    huntReadout=T("",13,Accent,true);hunt.Children.Add(T(h.goal,23,Ink,true));hunt.Children.Add(Gap(huntReadout,0,6,0,12));
    hunt.Children.Add(Row(Go(pausedHunt?"Resume":huntKey?"Found   Ctrl+Alt+F":"Found",()=>{if(pausedHunt){ArmStop();pausedHunt=false;Redraw(0);}else Found();},173),Gap(Act("End hunt",FinishHunt),10)));
    hunt.Children.Add(Gap(T(NameOf(h.place),12,Muted),0,8));
   }
   var label=FieldText(timerDraft);var length=FieldText(lengthDraft);
   label.TextChanged+=delegate{timerDraft=label.Text;};length.TextChanged+=delegate{lengthDraft=length.Text;};
   timers.Children.Add(Gap(T("Event name and seconds",13,Muted),0,0,0,8));
   timers.Children.Add(GridOf(true,new double[]{-1,88,103},label,Gap(length,8),Gap(Go("Start",()=>{
    int seconds;if(!InGame||Locked){Note("Connect to a server to start a timer.");return;}
    if(!int.TryParse(lengthDraft,out seconds)||seconds<1||seconds>604800||String.IsNullOrWhiteSpace(timerDraft)){Note("Enter a name and 1 to 604800 seconds.");return;}
    if(book.alarms.Count>=64){Note("Remove an old timer first.");return;}
    book.alarms.Insert(0,new ServerAlarm{label=timerDraft.Trim(),seconds=seconds,place=live.place,job=live.job,due=DateTime.UtcNow.AddSeconds(seconds).Ticks});
    Checkpoint();Redraw(0);
   },94),8)));
   timers.Children.Add(Gap(Wrap("Timers stay with their server when you hop. A return is always manual."),0,12));
   body.Children.Add(GridOf(true,new double[]{-1,14,-1},Slab("Hunt mode",hunt),new Border(),Slab("Server timer",timers)));
   foreach(var row in book.alarms){
    var a=row;var clock=T("",13,Muted,true);readouts[a]=clock;
    body.Children.Add(Gap(Box(Side,10,GridOf(true,new double[]{-1,245,105,104,40},Col(T(a.label,14,Ink,true),T(NameOf(a.place),12,Muted)),clock,Act("Restart",()=>{a.due=DateTime.UtcNow.AddSeconds(a.seconds).Ticks;a.rang=false;Checkpoint();LiveLabels();}),Act("Return",()=>Exact(a.place,a.job)),Small("\uE711","Remove timer",()=>{book.alarms.Remove(a);Checkpoint();Redraw(0);})),11),0,10));
   }
   int total=book.hunts.Sum(x=>x.attempts),found=book.hunts.Count(x=>x.found);
   body.Children.Add(Gap(Pair(T("Results",20,Ink,true),T(total==0?"No completed attempts":found+" finds   /   "+total+" attempts     "+(100.0*found/total).ToString("0.#")+"% success",13,Tone,true)),0,20,0,10));
   if(book.hunts.Count==0)body.Children.Add(Gap(T("Completed hunts appear here with the server ID, total time and number of attempts.",13,Muted),0,3));
   foreach(var result in book.hunts.Take(30)){
    var x=result;
    body.Children.Add(GroupLine(Col(T(x.goal+"    ·    "+NameOf(x.place),14,Ink,true),T(new DateTime(x.ended,DateTimeKind.Utc).ToLocalTime().ToString("g")+"    ·    "+x.attempts+" attempts    ·    "+Duration(x.seconds),12,Muted)),
     x.found?(FrameworkElement)Act("Copy "+x.server.Substring(0,8),()=>Copy(x.server),155):T("Ended",13,Muted)));
   }
  }
 }
}

