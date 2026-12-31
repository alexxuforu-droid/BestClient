using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Media;
using System.Web.Script.Serialization;
using System.Threading;
namespace Hopline {
public class Options {
 public Client10 client=new Client10();
 public Orbit95 orbit=new Orbit95();
 public Night9 night;
 public Pref9 plus=new Pref9();
 public DeskData desk=new DeskData();
 public bool HoldOnly,InstantBar;
 public int HiddenActions;
 public bool Island=true,CompactIsland;
 public int Zoom=100,Alpha=100,Theme,Hue;
 public double Top,Center;
 public bool FluidEdgePlaced; public string FluidMonitor; public int FluidDockX,FluidDockY; public double FluidAnchorU=.5,FluidAnchorV=.02;
 public List<Pin> Pins=new List<Pin>();
 public string ResumeId,ResumeGame;
 public Dictionary<string,int> Skins=new Dictionary<string,int>();
 public List<string> Recent=new List<string>(),Fav=new List<string>();
 public Dictionary<string,string> Events=new Dictionary<string,string>(),Names=new Dictionary<string,string>();
 public Dictionary<string,int[]> Profiles=new Dictionary<string,int[]>();
 public int Shortcut,Refresh;
 public int GameGain=100,MicGain=100;
 public int StorageGB=1,ClipLength=30,Quality=1,ClipKey=121,ClipMods;
 public int Capture=119,Play=120,CaptureMods,PlayMods,Button,Interval=250,Loops,WheelSeconds,ClearIndex;
 public long LastClear;
 public string ClearReason;
 public Dictionary<string,int> MinimumLobby=new Dictionary<string,int>();
 public bool MinimizeOnHop=true;
 public bool Motion=true;
 public bool FocusClicks11,Sequence,HotTools=true,GameAudio=true;
 public int Seconds=60,MaxHops=0,JoinTimeout=15;
 // Missing in legacy JSON. Preserve a deliberate all-zero filter when explicitly saved.
 public int[] Defaults;
}
public sealed partial class Shell {
 Options opt=new Options{Defaults=new int[5]};
 int ping,cap,fps;
 readonly int[] maxPing={0,50,80,120,180,250};
 readonly int[] maxPlayers={0,2,5,10,20,50};
 readonly int[] minFps={0,30,45,50,55,59};
 readonly int[] intervals={30,60,120,0};
 int RefreshTime{get{return intervals[opt.Refresh];}}
 TextBlock smallMessage;
 string after;
 bool allHistory;
 string FileName{get{return Path.Combine(history.folder,"hopline2.json");}}
 int[] Filters(){return new[]{style,slot,ping,cap,fps};}
 void Apply(int[] f){
  if(f==null||f.Length!=5)return;
  int[] max={4,5,6,6,6};
  for(int i=0;i<5;i++)if(f[i]<0||f[i]>=max[i])return;
  style=f[0];slot=f[1];ping=f[2];cap=f[3];fps=f[4];
 }
 void Restore(){
  opt.Defaults=Filters();
  if(File.Exists(FileName))try{
   opt=LoadJson<Options>(FileName)??new Options();
   if(opt.client==null||opt.client.accounts==null||opt.client.accounts.Length!=4||opt.client.accounts.Any(p=>p==null||p.store==null))opt.client=new Client10();
   if(opt.client.active<0||opt.client.active>=4)opt.client.active=0;
   opt.client.scale=Math.Max(0,Math.Min(2,opt.client.scale));
   if(opt.Seconds<1||opt.Seconds>86400)opt.Seconds=60;
   if(opt.MaxHops<0||opt.MaxHops>9999)opt.MaxHops=0;
   if(opt.JoinTimeout<5||opt.JoinTimeout>120)opt.JoinTimeout=15;
   if(opt.GameGain<0||opt.GameGain>150)opt.GameGain=100;
   if(opt.MicGain<0||opt.MicGain>150)opt.MicGain=100;
   if(opt.StorageGB<1||opt.StorageGB>100)opt.StorageGB=1;
   if(opt.ClipLength<5||opt.ClipLength>300)opt.ClipLength=30;
   if(opt.Quality<0||opt.Quality>2)opt.Quality=1;
   if(opt.ClearIndex<0||opt.ClearIndex>=clearMinutes.Length)opt.ClearIndex=0;
   if(opt.Refresh<0||opt.Refresh>3)opt.Refresh=0;
   if(opt.Shortcut<0||opt.Shortcut>2)opt.Shortcut=0;
   foreach(var old in opt.Events)if(history.Status(old.Key)=="From player log")history.Mark(old.Key,old.Value);
   opt.Events.Clear();
   foreach(var pair in opt.Names)names[pair.Key]=pair.Value;
   Apply(opt.Defaults);
   opt.Defaults=Filters(); // fall back to validated settings.txt values if absent or invalid
  }catch{opt=new Options{Defaults=Filters()};}
  if(preferred!=null&&!opt.Recent.Contains(preferred))opt.Recent.Add(preferred);
 }
 void Persist(){
  opt.Names=names;

  var json=new JavaScriptSerializer().Serialize(opt);
  if(File.Exists(FileName)&&File.ReadAllText(FileName)==json)return;
  ProfileUpgrade.WriteSafe(FileName,json,true);
 }
 void Copy(string value){
  try{Clipboard.SetText(value);Note("Copied to the clipboard.");}catch{Note("Clipboard is busy. Try again.",true);}
 }
 void Favorite(string p){
  if(p==null)return;
  if(opt.Fav.Contains(p))opt.Fav.Remove(p);else opt.Fav.Insert(0,p);
  Save();Paint();Note(opt.Fav.Contains(p)?"Added to favorites.":"Removed from favorites.");
 }
 static readonly int[] minimumLobby={0,2,5,10,20};
 int LobbyThreshold(){
  int n;return place!=null&&opt.MinimumLobby!=null&&opt.MinimumLobby.TryGetValue(place,out n)&&n>=0&&n<minimumLobby.Length?n:0;
 }
 List<Room> EligibleRooms(IEnumerable<Room> list){
  int low=minimumLobby[LobbyThreshold()];
  var ranked=Browser.Choose(list.Where(r=>r!=null&&Browser.FitsLobby(r.playing,low,cap==0?0:maxPlayers[cap])&&(ping==0||(r.ping>0&&r.ping<=maxPing[ping]))&&
    (fps==0||r.fps>=minFps[fps])),history,live.job,seats[slot],run.On?0:style,nine.weight);
  if((run.On||style==0)&&!Off95(1)&&(orbit.high>0||feedback95!=null))return ranked.OrderBy(r=>Plan9.Cost(r,nine.weight)+Penalty95(r)).ToList();
  return ranked;
 }
 void ChangeSort(int i){
  if(run.On){Note("Auto hop balances low ping and fewer players.");return;}
  if(Locked)return;
  bool direction=(style==2)!=(i==2);style=i;page=0;SaveFilters();
  if(direction&&place!=null&&!preview){pool.Clear();Reload();}else{Render();Summary();}
 }
 void SaveFilters(){
  if(place!=null)opt.Profiles[place]=Filters();else opt.Defaults=Filters();
  Save();
 }
 async void More(){
  if(armed||busy||after==null||preview||place==null)return;
  int seq=sequence;
  busy=true;Paint();
  try{
   var data=await Browser.Load(place,run.On?0:style,after,network.Token);
   if(seq!=sequence||closing)return;
   if(pool.Count+data.data.Count>500){pool.Clear();page=0;}else page++;
   pool.AddRange(data.data);after=data.nextPageCursor;
   Note("Loaded another page of server listings.");
  }catch{if(seq==sequence)Note("Could not load more servers. Refresh to try again.",true);}
  finally{if(seq==sequence&&!closing){busy=false;Render();}}
 }
 FrameworkElement Choices(string[] labels,int active,Action<int> change){
  var bar=new System.Windows.Controls.Primitives.UniformGrid{Rows=1,Columns=labels.Length};
  for(int j=0;j<labels.Length;j++){
   int i=j;bool on=i==active;
   bar.Children.Add(Btn(T(labels[i],13,on?Ink:Muted,on),0,34,on?"#2E4975":Ghost,labels[i],delegate{change(i);},7));
  }
  var result=Box("#0A1326",9,bar,4);result.VerticalAlignment=VerticalAlignment.Center;return result;
 }
 void DrawFilters(){
  var bg=Box("#9A040507",0,null);bg.MouseLeftButtonDown+=delegate{drawer=false;Paint();};
  var grid=new Grid();grid.Children.Add(bg);
  var panel=new StackPanel();
  panel.Children.Add(Pair(T("Server filters",21,Ink,true),Small("\uE8BB","Close filters",delegate{drawer=false;Paint();})));
  panel.Children.Add(Gap(T("Changes are saved for this game.",13,Muted),0,5,0,8));
  string[] titles={"Open seats","Ping limit (ms)","Player limit","Minimum server FPS"};
  string[][] labels={new[]{"1+","2+","3+","5+","8+"},new[]{"Any","50","80","120","180","250"},new[]{"Any","2","5","10","20","50"},new[]{"Any","30","45","50","55","59"}};
  for(int j=0;j<4;j++){
   int i=j;
   panel.Children.Add(Gap(T(titles[i],14,Ink,true),0,22,0,8));
   panel.Children.Add(Choices(labels[i],Filters()[i+1],delegate(int value){
    if(Locked)return;var f=Filters();f[i+1]=value;Apply(f);if(cap>0&&maxPlayers[cap]<minimumLobby[LobbyThreshold()])opt.MinimumLobby.Remove(place);SaveFilters();page=0;Render();Summary();
   }));
  }
  panel.Children.Add(Gap(T("Minimum players already in the lobby",14,Ink,true),0,15,0,8));
  panel.Children.Add(Choices(new[]{"Any","2+","5+","10+","20+"},LobbyThreshold(),i=>{
   if(Locked||place==null)return;
   if(opt.MinimumLobby==null)opt.MinimumLobby=new Dictionary<string,int>();
   opt.MinimumLobby[place]=i;if(cap>0&&maxPlayers[cap]<minimumLobby[i])cap=0;
   page=0;SaveFilters();Render();Summary();
  }));
  var reset=Btn("Reset",87,41,Card,"Clear filters",delegate{
   if(Locked)return;if(place!=null&&opt.MinimumLobby!=null)opt.MinimumLobby.Remove(place);Apply(new[]{style,0,0,0,0});page=0;SaveFilters();Render();Summary();
  });
  var done=Btn(T("Show "+choices.Count+" servers",14,"#061C3B",true),0,41,Accent,"Close and show results",delegate{drawer=false;Paint();});
  var buttons=GridOf(true,new double[]{97,-1},Gap(reset,0,0,10),done);
  panel.Children.Add(Gap(buttons,0,28));
  if(run.On)panel.Children.Add(Gap(Btn("Stop auto hop",0,35,"#863452","Stop auto hop",StopButton),0,10));
  var wrap=Box(Side,0,new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto},22);wrap.Width=402;wrap.HorizontalAlignment=HorizontalAlignment.Right;
  grid.Children.Add(wrap);overlay.Child=grid;
 }
 FrameworkElement ScrollPage(string title,string description,StackPanel body){
  var top=Col(T(title,29,Ink,true),Gap(T(description,14,Muted),0,6,0,20));
  var scroll=new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Hidden,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
  return GridOf(false,new double[]{0,-1},top,scroll);
 }
 FrameworkElement Library(){
  var body=new StackPanel();
  var list=opt.Fav.Concat(opt.Recent).Distinct().Where(x=>x!=null&&History.Place(x)==x).ToList();
  foreach(string p in list){
   bool pinned=opt.Fav.Contains(p);
   FrameworkElement tile=body.Children.Count<6&&Animate?SpinButton((p[p.Length-1]-48)%4,"Browse "+NameOf(p),delegate{OpenGame(p);}):(FrameworkElement)Box("#233456",11,Glyph("\uE7FC",22,Gold));tile.Width=tile.Height=49;
   var label=Col(T(NameOf(p),16,Ink,true),Gap(T("Place "+p+"     ·     "+history.Count(p)+" in history"+(opt.Profiles.ContainsKey(p)?"     ·     Saved filters":""),13,Muted),0,4));
   var controls=Row(Small(pinned?"\uE735":"\uE734","Toggle favorite",delegate{Favorite(p);},pinned?Gold:Muted),
     Small("\uE8C8","Copy place ID",delegate{Copy(p);}),Gap(Btn("Browse",82,33,"#22365A","Browse servers",delegate{OpenGame(p);}),8));
   var line=GridOf(true,new double[]{65,-1,0},Gap(tile,0,0,16),label,controls);
   body.Children.Add(Gap(Box(Card,11,line,15),0,0,0,10));
  }
  if(list.Count==0)body.Children.Add(T("Load a game to add it to your library.",14,Muted));
  return ScrollPage("Game library","Favorites appear first. Use the star to pin a game in Quick access.",body);
 }
 FrameworkElement Activity(){
  var body=new StackPanel();
  string filter=allHistory?null:place; int total=filter==null?history.Total:history.Count(filter);
  body.Children.Add(DirectBar());body.Children.Add(ClearOptions());body.Children.Add(SearchHistory());
  var matches=historyQuery.Length==0?null:history.Slice(filter,0,total).Where(Matches).ToArray();
  if(matches!=null)total=matches.Length;
  int chunk=Math.Max(4,Math.Min(16,(int)((ActualHeight>100?ActualHeight:770)-458)/57));int pages=Math.Max(1,(total+chunk-1)/chunk);activityPage=Math.Min(pages-1,Math.Max(0,activityPage));
  var controls=Choices(new[]{"This game","All games"},allHistory?1:0,delegate(int i){allHistory=i==1;activityPage=0;Paint();});controls.Width=235;controls.HorizontalAlignment=HorizontalAlignment.Left;
  var prev=Small("\uE76B","Previous",delegate{activityPage--;Paint();});prev.IsEnabled=activityPage>0;
  var next=Small("\uE76C","Next",delegate{activityPage++;Paint();});next.IsEnabled=activityPage+1<pages;
  body.Children.Add(Gap(Pair(controls,Row(Act("Recover logs",Recover,116),Gap(T(total+" records",13,Muted),12,0,10),prev,T((activityPage+1)+" / "+pages,13,Muted),next,Act("Oldest",()=>{activityPage=pages-1;Paint();},78))),0,0,0,14));
  var rows=matches!=null?matches.Skip(activityPage*chunk).Take(chunk).ToArray():history.Slice(filter,activityPage*chunk,chunk).ToArray();
  string pageKey=String.Join(",",rows.Select(r=>r[1]));
  if(checkKey!=pageKey){EndChecks();checkKey=pageKey;}
  var prior=slots.ToDictionary(x=>x.id,x=>x.until);slots.Clear();
  foreach(var row in rows){
   string[] r=row;string status;long ticks;
   status=history.Status(r[1]);
   string when=r.Length>=3&&long.TryParse(r[2],out ticks)&&ticks>0&&ticks<DateTime.MaxValue.Ticks?new DateTime(ticks,DateTimeKind.Utc).ToLocalTime().ToString("MMM d, HH:mm"):"Earlier version";
   var id=T(r[1].Substring(0,8).ToUpperInvariant(),14,Ink,true);id.FontFamily=new FontFamily("Consolas");id.ToolTip=r[1];
   var action=new Border();
   long until;prior.TryGetValue(r[1],out until);
   slots.Add(new Slot{game=r[0],id=r[1],box=action,until=until});
   var entry=GridOf(true,new double[]{105,-1,136,135,36,36,36,86},id,T(NameOf(r[0]),13.5,Muted),T(status,13,status=="Connected"?Green:Ink),T(when,13,Muted),Small("\uE734","Bookmark",()=>PinServer(r[0],r[1])),Small("\uE823","Watch for a seat",()=>PinServer(r[0],r[1],true)),Small("\uE8C8","Copy server ID",delegate{Copy(r[1]);}),action);
   body.Children.Add(Gap(Box(Card,8,entry,9),0,0,0,5));
  }
  if(total==0)body.Children.Add(T("No visible activity yet.",14,Muted));
  CheckVisible();
  return ScrollPage("Hop history","Join appears for open public servers. Rejoining by choice keeps them excluded from normal hops.",body);
 }
 FrameworkElement Setting(string label,string more,FrameworkElement button){
  var text=Col(T(label,15,Ink,true),Gap(T(more,12.5,Muted),0,4));
  return Gap(Box(Card,12,Pair(text,button),13,Line),0,0,0,9);
 }
 Button Toggle(bool on,Action<bool> act){
  var knob=Box(on?"#10233E":"#D7D9E1",12,null);knob.Width=knob.Height=16;
  return Btn(Gap(knob,on?18:0,0,on?0:18),44,25,on?Accent:"#3B4D6A",on?"Turn off":"Turn on",delegate{act(!on);Save();Paint();},14);
 }
 FrameworkElement Preferences(){
  var body=new StackPanel();
  body.Children.Add(Setting("Performance","Sleep mode, memory limits and portable profiles",Act("Open",()=>Desk(5))));
  body.Children.Add(Setting("Studio","Island, watchlist, themes and diagnostics",Act("Studio",Studio)));
  body.Children.Add(Setting("Field kit","Per-game guard, sound, overlays and bookmarks",Act("Toolkit",()=>Desk(6))));
    var k=Choices(new[]{"Off","Ctrl Alt H","Ctrl Shift J","F6"},key.IsChecked==true?opt.Shortcut+1:0,delegate(int i){
   key.IsChecked=i!=0;opt.Shortcut=Math.Max(0,i-1);SetKey();Save();Paint();
  });k.Width=330;
  body.Children.Add(Setting("Hop shortcut","Works while Roblox is in front.",k));
  var rate=Choices(new[]{"30 sec","1 min","2 min","Manual"},opt.Refresh,delegate(int i){opt.Refresh=i;Save();Paint();});rate.Width=330;
  body.Children.Add(Setting("Refresh interval","Hopping still checks for stale results.",rate));
  body.Children.Add(Setting("System tray","Quick access to Discover and Stop all.",Toggle(db.tray,x=>{db.tray=x;SetupTray();})));
  body.Children.Add(Setting("Click-through island","Ctrl + Alt + T toggles. Hop warnings stay interactive.",Toggle(through,x=>ToggleThrough())));
  body.Children.Add(Setting("Interface motion","Tab transitions and hover effects follow Windows animations.",Toggle(opt.Motion,delegate(bool x){effects=opt.Motion=x;})));
  body.Children.Add(Setting("Minimize on hop","Keep the main window out of the way when joining. The island stays available.",Toggle(opt.MinimizeOnHop,x=>opt.MinimizeOnHop=x)));
  body.Children.Add(Setting("Always on top","Keep the full browser above other windows.",Toggle(keep.IsChecked==true,delegate(bool x){Topmost=x;keep.IsChecked=x;})));
  body.Children.Add(Setting("Browser join","Open the Roblox website instead of the direct app link.",Toggle(web.IsChecked==true,delegate(bool x){web.IsChecked=x;})));
  body.Children.Add(Setting("Follow active game","Switch lists when your Roblox game changes.",Toggle(follow,delegate(bool x){follow=x;if(x&&!preview)Detect();})));
  body.Children.Add(Setting("Defaults for new games","Use this game’s sort and filters as the starting point.",Btn("Save defaults",113,34,"#22365A","Save default filters",delegate{opt.Defaults=Filters();Save();Note("Saved as default for new games.");})));
  return ScrollPage("Settings","Preferences and server exclusions are saved on this computer.",body);
 }
 void Mini(){
  if(drawer||autoDialog)return;
  if(!compact){
   WindowState=WindowState.Normal;bigWidth=Width;bigHeight=Height;bigLeft=Left;bigTop=Top;
   binding=-1;compact=true;ResizeMode=ResizeMode.NoResize;MinWidth=MinHeight=0;Width=355;Height=249;Topmost=true;
   EndHub();ReleaseDeck();pageBody.Child=null;sideBody.Child=null;shell.Visibility=Visibility.Collapsed;smallBody.Visibility=Visibility.Visible;
  }else{
   smallBody.Child=null;smallBody.Visibility=Visibility.Collapsed;shell.Visibility=Visibility.Visible;
   ResizeMode=ResizeMode.CanResize;Width=bigWidth;Height=bigHeight;Left=bigLeft;Top=bigTop;
   MinWidth=Math.Min(960,bigWidth);MinHeight=Math.Min(610,bigHeight);Topmost=keep.IsChecked==true;
   compact=false;ResizeResults();
  }
  Paint();
 }
 void SmallView(){
  var t=Pair(GridOf(true,new double[]{27,-1},Gap(Mark(19,Accent),0,0,8),T(NameOf(place),14,Ink,true)),
    Row(Small("\uE740","Return to full browser",Mini),Small("\uE8BB","Close BestClient",Close)));
  t.Background=B(Dark);Draggable(t);
  smallMessage=T(info.Text,12.5,Muted);smallMessage.ToolTip=info.Text;
  var stats=Col(T(recorder!=null?"Recording":clicking?"Clicking":run.On?queue.Count+" ready":choices.Count+" servers",16,Ink,true),Gap(T(keyOn?keys[opt.Shortcut]:sorts[style],12,Muted),0,3));
  miniTime=T(run.On?RunStatus():"Timed hopping",run.On?19:14,run.On?Gold:Muted,true);
  var controls=Pair(miniTime,AutoButton(true));
  var emergency=Btn(T("Stop all"+(stopKey?"    "+StopLabel:""),13,Ink,true),0,29,"#823550","Emergency stop",Emergency);
  smallBody.Child=Gap(Col(t,Gap(Pair(stats,Hop(true)),0,8,0,8),Gap(controls,0,2,0,10),smallMessage,Gap(emergency,0,10)),17,0,17);
 }
}
}


