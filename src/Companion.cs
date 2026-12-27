using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using System.Threading;
using System.Threading.Tasks;
namespace Hopline {
 public class Pin {public string Game,Id,Name,Color;public bool Watch;}
 public sealed partial class Shell{
 Window island,panel,palette;
 TextBlock capsule,detail,stats;
 Border pill;
 bool expanded,watchBusy;
 long watchAt,statsAt;
 int good,bad;
 long joinMs;
 string lastId,lastGame,previous,previousGame,notice;
 long noticeUntil;
 void Flash(string text){
  if(Quiet9&&!Locked&&!retrying&&Now>=panicUntil)return;
  notice=text;noticeUntil=Now+5000;
  if(island!=null)ReadIsland();
 }
 Queue<string> journal=new Queue<string>();
 readonly string[] colors={"#81EDDC","#FFB689","#CBA6FF","#93CAFF"};
 string Tone{get{return autoTone105??colors[opt.Hue%4];}}
 void TraceJoin(string text){
  journal.Enqueue(DateTime.Now.ToString("HH:mm:ss")+"    "+text);
  if(journal.Count>30)journal.Dequeue();
  if(!preview&&!run.On&&!text.StartsWith("Requested"))Flash(text);
 }
 void Observe(){
  if(!live.active||!live.accepted||live.job==null||lastId==live.job)return;
  if(lastId!=null){previous=lastId;previousGame=lastGame;}
  else if(opt.ResumeId!=live.job){previous=opt.ResumeId;previousGame=opt.ResumeGame;}
  lastId=live.job;lastGame=live.place;Arrived105();opt.ResumeId=lastId;opt.ResumeGame=lastGame;Save();
 }
 void Rewind(){
  if(previous==null){Note("No previous connection this session.");return;}
  Exact(previousGame,previous);
 }
 void PinServer(string game,string id,bool watch=false){
  if(id==null||game==null)return;
  var item=opt.Pins.Find(x=>x.Id==id);
  if(item==null){item=new Pin{Game=game,Id=id,Color=Tone,Name=NameOf(game)+" · "+id.Substring(0,8)};opt.Pins.Insert(0,item);}
  if(watch)item.Watch=true;
  Save();Note(watch?"Watching for an open seat.":"Saved in Studio.");watchAt=0;
 }
 void Stay(){if(run.On)StopButton();if(live.accepted)PinServer(live.place,live.job);}
 void Share(){if(live.accepted)Copy(Browser.Link(live.place,live.job,true));}
 Button Act(string label,Action action,double width=94){return Btn(label,width,32,Slate,label,action,12);}
 void ShowMain(int tab){if(compact)Mini();WindowState=WindowState.Normal;Show();Activate();Nav(tab);}
 readonly string[] actionNames={"Hop","Rewind","Save clip","Clicks","Stop all","Bookmark","Share","Studio","Commands"};
 int watchIndex;
 async void Watch(){
  if(db.background==0||preview||closing||watchBusy||Now<watchAt||run.On||Browser.Wait>0||busy||Locked)return;
  var groups=opt.Pins.Where(x=>x.Watch).GroupBy(x=>x.Game).ToArray();
  watchAt=Now+(db.background==1?60000:20000);if(groups.Length==0)return;
  var group=groups[watchIndex++%groups.Length];watchBusy=true;
  try{
   string cursor=null;
   for(int page=0;page<6;page++){
    var list=await Browser.Load(group.Key,0,cursor,CancellationToken.None);
    if(closing||run.On)return;
    foreach(var pin in group.Where(x=>x.Watch&&opt.Pins.Contains(x))){
     if(list.data.Any(r=>r!=null&&r.id==pin.Id&&r.Space>=seats[slot])){
      pin.Watch=false;Flash("Seat available · "+pin.Name);Note(notice);Save();ReadIsland();
      if(island==null){var alert=new Window{Title="Server watch",Width=340,Height=94,Topmost=true,ShowActivated=false,Background=B(Dark),Content=Act(notice,Studio,290)};alert.Owner=this;alert.Show();}
     }
    }
    cursor=list.nextPageCursor;if(String.IsNullOrEmpty(cursor)||!group.Any(x=>x.Watch))break;
    await Task.Delay(750);if(closing||run.On)return;
   }
  }catch(Exception){TraceJoin("Watch unavailable · retrying later");}finally{watchBusy=false;}
 }
 void Commands(){
  if(palette!=null){palette.Activate();return;}
  var w=palette=new Window{Title="BestClient   /   Commands",Background=B(Dark),Width=460,Height=395,Topmost=true,WindowStartupLocation=WindowStartupLocation.CenterScreen,ResizeMode=ResizeMode.NoResize};
  var search=FieldText("");var list=new ListBox{Background=B(Dark),Foreground=B(Ink),FontSize=16,BorderThickness=new Thickness(0)};
  var actions=new Dictionary<string,Action>{{"Orbit   /   Dashboard",()=>Open95(0)},{"Orbit   /   Workshop",()=>Open95(3)},{"Calculator",Calc95},{"Playbook   /   Servers",()=>Open9(0)},{"Playbook   /   Discover",()=>Open9(1)},{"Playbook   /   Desktop",()=>Open9(5)},{"Mute Roblox",Mute9},{"History details",HistoryDetails},{"Restore backup",RestoreZip},{"Toolkit   /   Field kit",()=>Desk(6)},{"Reference & bookmarks",()=>Open85(1)},{"Replay recovery & export",()=>Open85(4)},{"Competitive & diagnostics",()=>Open85(5)},{"Badge, identity & private links",()=>Open85(3)},{"Clipboard launcher",Paste85},{"Diagnose lag",Report85},{"Sessions • Hunt and timers",()=>Desk(0)},{"Squad",()=>Desk(1)},{"Update radar",()=>Desk(2)},{"Explore games",()=>Desk(3)},{"Clip studio",()=>Desk(4)},{"Performance",()=>Desk(5)},{"Home",()=>Switch(0)},{"Discover",()=>Switch(1)},{"Friends",()=>Switch(2)},{"Marketplace",()=>Switch(4)},{"Server hop",()=>Request(null)},{"Studio   /   bookmarks, performance, themes",Studio},{"Rewind to previous server",Rewind},{"Bookmark current server",()=>PinServer(lastGame,lastId)},{"Stay here",Stay},{"Share server link",Share},{"Toggle auto hop",ToggleAuto},{"Stop all",Emergency},{"Save clip",SaveReplay},{"Toggle clicks",()=>StartClicks()},{"Galaxy",()=>ShowMain(6)},{"History",()=>ShowMain(2)},{"Replay",()=>ShowMain(5)},{"Tools",()=>ShowMain(4)},{"Settings",()=>ShowMain(3)},{"Toggle island",()=>{opt.Island=!opt.Island;Island();Save();}}};
  Action filter=delegate{list.ItemsSource=actions.Keys.Where(x=>x.IndexOf(search.Text,StringComparison.OrdinalIgnoreCase)>=0);list.SelectedIndex=0;};
  Action go=delegate{string key=list.SelectedItem as string;if(key!=null){w.Close();actions[key]();}};
  search.TextChanged+=delegate{filter();};filter();
  w.PreviewKeyDown+=delegate(object o,KeyEventArgs e){if(e.Key==Key.Escape)w.Close();if(e.Key==Key.Enter)go();if(e.Key==Key.Down||e.Key==Key.Up){list.SelectedIndex=Math.Max(0,Math.Min(list.Items.Count-1,list.SelectedIndex+(e.Key==Key.Down?1:-1)));list.ScrollIntoView(list.SelectedItem);e.Handled=true;}};
  list.MouseDoubleClick+=delegate{go();};
  w.Content=Gap(GridOf(false,new double[]{52,-1},search,list),16,10,16,16);
  w.Closed+=delegate{palette=null;};w.Show();search.Focus();
 }
 TextBox FieldText(string value){return new TextBox{Text=value,FontFamily=bodyFace,FontSize=14,Height=34,MaxLength=88,Padding=new Thickness(8,4,8,2),Background=B(Card),Foreground=B(Ink),CaretBrush=B(Tone),BorderBrush=B(Line)};}
 long lastCPU,measureTime;
 void Metrics(){
  if(stats==null||Now<statsAt)return;
  statsAt=Now+3000;if(preview){stats.Text="Roblox    •    Waiting for a live session";return;}
  try{
   long cpu=0,ram=0;int pid=0;
   foreach(var p in Process.GetProcessesByName("RobloxPlayerBeta"))using(p){pid=p.Id;cpu+=(long)p.TotalProcessorTime.TotalMilliseconds;ram+=p.WorkingSet64;}
   double load=measureTime==0?0:Math.Max(0,cpu-lastCPU)*100.0/Math.Max(1,Now-measureTime)/Environment.ProcessorCount;
   measureTime=Now;lastCPU=cpu;GPU(pid);
   stats.Text="Roblox    "+load.ToString("0.0")+"% CPU     "+ram/1048576+" MB RAM    "+gpuLabel+"    ·    "+Duration((int)(Now/1000))+" session";
  }catch{stats.Text="Roblox counters unavailable";}
 }
 void Studio(){
  if(island!=null&&!lockedOpen&&!island.IsMouseOver)Morph(false);notice=null;
  if(panel==null){
   panel=new Window{Title="BestClient    /    Studio",Topmost=true,Background=B(Dark),Width=675,MinWidth=615,Height=Math.Min(740,SystemParameters.WorkArea.Height-20),WindowStartupLocation=WindowStartupLocation.CenterScreen};
   panel.Closed+=delegate{panel=null;stats=null;};
  }
  var body=new StackPanel();
  Action<FrameworkElement> add=x=>body.Children.Add(Gap(x,0,0,0,11));
  Action<string> heading=s=>add(T(s,21,Ink,true));
  Action changed=delegate{Save();Island();Paint();};
  stats=T("",14,Tone,true);statsAt=0;Metrics();heading("Session");add(stats);
  add(T(good+" joined     "+bad+" unsuccessful     "+(good>0?(joinMs/1000.0/good).ToString("0.0")+"s":"—")+" average join     "+history.Total+" recorded servers",14));
  add(Row(Act("Rewind",Rewind),Gap(Act("Pin current",()=>{PinServer(lastGame,lastId);Studio();},108),8),Gap(Act("Share",Share),8),Gap(Act("Resume last",()=>Exact(opt.ResumeGame,opt.ResumeId??""),112),8),Gap(Act("Commands",Commands,106),8)));
  heading("Island");
  add(MakeIslandStylePicker());
  add(Setting("Always on top","Drag to move. Click to lock open. Double-click for servers.",Toggle(opt.Island,x=>{opt.Island=x;Island();})));
  add(Row(Act("Size "+opt.Zoom+"%",()=>{opt.Zoom=opt.Zoom>=125?75:opt.Zoom+25;changed();Studio();},118),Gap(Act("Opacity "+opt.Alpha,()=>{opt.Alpha=opt.Alpha>=100?70:opt.Alpha+10;changed();Studio();},120),8),Gap(Act("Compact",()=>{opt.CompactIsland=!opt.CompactIsland;changed();},100),8),Gap(Act("Recenter",()=>{opt.Center=opt.Top=0;if(Fluid){opt.FluidEdgePlaced=false;opt.FluidMonitor=null;opt.FluidDockX=opt.FluidDockY=0;}changed();}),8)));
  add(Setting("Click to expand only","Disable hover. Right-click for Studio.",Toggle(opt.HoldOnly,x=>{opt.HoldOnly=x;Island();})));
  add(Setting("Instant toolbar","Skip hover delay and animation for the desktop toolbar.",Toggle(opt.InstantBar,x=>{opt.InstantBar=x;Island();})));
  add(T("Island buttons",15,Ink,true));
  var buttons=new System.Windows.Controls.Primitives.UniformGrid{Columns=3};
  for(int n=0;n<actionNames.Length;n++){
   int bit=1<<n;
   var check=new CheckBox{Content=actionNames[n],IsChecked=(opt.HiddenActions&bit)==0,Foreground=B(Ink),FontSize=14,Margin=new Thickness(4,6,0,6)};
   check.Click+=delegate{if(check.IsChecked==true)opt.HiddenActions&=~bit;else opt.HiddenActions|=bit;Save();Island();};
   buttons.Children.Add(check);
  }
  add(buttons);
  add(T("Snooze and Stay always appear during the five-second warning.",13,Muted));
  heading("Atmosphere");
  add(Choices(new[]{"Orbit","Singularity","Constellation","Glass"},opt.Theme,i=>{opt.Theme=i;Studio();if(place!=null)opt.Skins[place]=i;changed();}));
  add(Row(Act("Change tint",()=>{opt.Hue=(opt.Hue+1)%4;changed();Studio();},114),Gap(T("Decorative motion",14,Tone),18),Gap(Toggle(opt.Motion,x=>{opt.Motion=effects=x;}),12)));
  var party=Choices(new[]{"1","2","3","5","8"},slot,i=>{slot=i;if(place!=null)opt.Profiles[place]=Filters();Save();Render();Studio();});party.Width=208;
  add(Setting("Party size  ·  "+seats[slot],"Open seats required for hops and alerts",party));
  heading("Bookmarks   /   watchlist");
  var target=FieldText("");target.ToolTip="Server ID for the selected game";
  add(GridOf(true,new double[]{-1,145},target,Act("Watch ID",()=>{var id=target.Text.Trim().ToLowerInvariant();if(place!=null&&History.ValidJob(id)){PinServer(place,id,true);Studio();}else target.BorderBrush=B(Error);},130)));
  foreach(var item in opt.Pins.ToArray()){
   var pin=item;var name=FieldText(pin.Name);
   name.LostFocus+=delegate{pin.Name=name.Text;Save();};
   var color=Btn(Dot(pin.Color),32,32,Card,"Cycle pin color",()=>{pin.Color=colors[(Array.IndexOf(colors,pin.Color)+1)%4];Save();Studio();});
   add(GridOf(true,new double[]{40,-1,90,90,70,40},color,name,Act(pin.Watch?"Watching":"Watch",()=>{pin.Watch=!pin.Watch;watchAt=0;Save();Studio();},84),Act("Share",()=>Copy(Browser.Link(pin.Game,pin.Id,true)),78),Act("Join",()=>Exact(pin.Game,pin.Id),66),Small("\uE711","Remove",()=>{opt.Pins.Remove(pin);Save();Studio();})));
  }
  if(opt.Pins.Count==0)add(T("Pin a server here, in History or in the galaxy.",14,Muted));
  heading("Join diagnostics");
  foreach(string line in journal.Reverse())add(T(line,13,Muted));
  add(Act("Open application folder",LocalBuilds,184));
  var priorView=panel.Content as ScrollViewer;double offset=priorView==null?0:priorView.VerticalOffset;
  panel.Content=new ScrollViewer{Content=Gap(body,24,18,24,16),VerticalScrollBarVisibility=ScrollBarVisibility.Auto};((ScrollViewer)panel.Content).ScrollToVerticalOffset(offset);if(!preview){panel.Show();panel.Activate();}
 }
 void LocalBuilds(){
  try{
   if(MessageBox.Show(panel,"Open the application folder?","BestClient",MessageBoxButton.YesNo)==MessageBoxResult.Yes)
    using(var folder=Process.Start(new ProcessStartInfo(AppDomain.CurrentDomain.BaseDirectory){UseShellExecute=true})){}
  }catch{Note("Unable to open the application folder.",true);}
 }
 }
}
