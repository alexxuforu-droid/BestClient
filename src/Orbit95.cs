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

 public class Orbit95 {
  public Dictionary<string,string> data=new Dictionary<string,string>();
  public List<string> disabled=new List<string>();
  public string route="",encoder="libx264";
  public int leg,remaining,low,high;
  public bool governor=true;
  public Preset95 restore;
  public Dictionary<string,Preset95> presets=new Dictionary<string,Preset95>();
 }
 public class Preset95 {
  public int gain,quality,seconds,zoom,alpha,buttons,interval,wheel;
  public bool audio,split,compact,dash;
  public static Preset95 Take(Options o,bool d){return new Preset95{gain=o.GameGain,quality=o.Quality,seconds=o.ClipLength,zoom=o.Zoom,alpha=o.Alpha,buttons=o.HiddenActions,interval=o.Interval,wheel=o.WheelSeconds,audio=o.GameAudio,split=o.desk.split,compact=o.CompactIsland,dash=d};}
  public void Apply(Options o){
   o.GameGain=gain;o.Quality=quality;o.ClipLength=seconds;o.Zoom=zoom;o.Alpha=alpha;o.HiddenActions=buttons;o.Interval=interval;o.WheelSeconds=wheel;o.GameAudio=audio;o.desk.split=split;o.CompactIsland=compact;
  }
 }
 public sealed partial class Shell {
  Orbit95 orbit{get{return opt.orbit??(opt.orbit=new Orbit95());}}
  string Game95{get{return InGame?live.place:place??"general";}}
  int page95;
  static readonly string[] pages95={"Workspace","Travel","Together","Workshop","Director","System"};
  bool Off95(int i){return orbit.disabled.Contains(pages95[i]);}
  string Read95(string key,string alt=""){string v;return orbit.data.TryGetValue(key,out v)?v:alt;}
  void Put95(string key,string value){
   if(value==null)orbit.data.Remove(key);
   else if(value.Length>32000||orbit.data.Where(x=>x.Key!=key).Sum(x=>x.Key.Length+x.Value.Length)+value.Length>400000){Report9("Workspace is full. Remove unused entries first.");return;}
   else orbit.data[key]=value;
   Save();
  }
  void Open95(int i){page95=i;msg9="";Desk(8);}
  void Again95(){if(InDesk(8))Redraw(8);}
  TextBox Pad95(string text,int h=86){
   var t=Entry85(text);t.Width=double.NaN;t.HorizontalAlignment=HorizontalAlignment.Stretch;t.Height=h;t.VerticalContentAlignment=VerticalAlignment.Top;t.AcceptsReturn=true;t.TextWrapping=TextWrapping.Wrap;t.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;t.MaxLength=16000;return t;
  }
  void OrbitPage95(StackPanel b,CancellationToken ct){
   b.Children.Add(Gap(Choices(pages95,page95,Open95),0,0,0,12));
   banner9=Wrap(msg9);banner9.Foreground=B(Accent);if(msg9=="")banner9.Visibility=Visibility.Collapsed;b.Children.Add(Gap(banner9,0,0,0,9));
   if(Off95(page95)){Section85(b,"Module paused",Do9("Modules",()=>Open95(5)));return;}
   switch(page95){
    case 0:Home95(b);break;
    case 1:Travel95(b,ct);break;
    case 2:Party95(b);break;
    case 3:Workshop95(b,ct);break;
    case 4:Director95(b,ct);break;
    case 5:System95(b,ct);break;
   }
  }
  readonly Dictionary<string,Window> floats95=new Dictionary<string,Window>();
  Window Float95(string name,FrameworkElement child,int w,int h){
   Window old;if(floats95.TryGetValue(name,out old))old.Close();
   var win=new Window{Title="BestClient   /   "+name,Width=w,Height=h,MinWidth=240,MinHeight=140,Background=B(Side),Foreground=B(Ink),ShowActivated=false,Content=new ScrollViewer{Content=Gap(child,16,16,16,16),VerticalScrollBarVisibility=ScrollBarVisibility.Auto}};
   win.Closed+=delegate{floats95.Remove(name);};floats95[name]=win;
   if(!preview)win.Show();return win;
  }
  TextBlock dashText95;
  void Dash95(){
   if(Off95(0))return;
   var d=dashText95=Wrap("");d.FontSize=18;d.Foreground=B(Tone);
   var stack=Col(Gap(T("MISSION CONTROL",12,Accent,true),0,0,0,14),d);
   var blocks=new StackPanel();
   string[] ids={"Session","Tools","Objectives","Next servers"};
   var order=Read95("order","0,1,2,3").Split(',').Where(x=>new[]{"0","1","2","3"}.Contains(x)).Distinct().Select(int.Parse).ToList();
   Action draw=null;draw=()=>{
    blocks.Children.Clear();
    foreach(int i in order){
     var c=new StackPanel();
     if(i==0)c.Children.Add(Wrap("Visited   "+history.Total+"    /    "+(place==null?"Select a game":NameOf(place))));
     if(i==1)c.Children.Add(new WrapPanel{Children={Do9("Hop",DirectManualHop,85),Do9("Clip",SaveReplay,85),Do9("Stop",Emergency,85)}});
     if(i==2){var pad=Pad95(Read95("goal"),64);c.Children.Add(pad);c.Children.Add(Do9("Save objectives",()=>Put95("goal",pad.Text),140));}
     if(i==3)c.Children.Add(Wrap(String.Join("\n",queue.Take(5).Select(RoomLine9).DefaultIfEmpty("No queued servers"))));
     var bar=Pair(T(ids[i],16,Ink,true),Row(Do9("↑",()=>{int k=order.IndexOf(i);if(k>0){order.RemoveAt(k);order.Insert(k-1,i);Put95("order",String.Join(",",order));draw();}},42),Do9("Detach",()=>{var p=c.Parent as Panel;if(p!=null)p.Children.Remove(c);Float95(ids[i],c,400,245);},82)));
     bar.ToolTip="Drag the header onto another panel to reorder";bar.AllowDrop=true;
     bar.MouseMove+=(sender,e)=>{if(e.LeftButton==System.Windows.Input.MouseButtonState.Pressed)DragDrop.DoDragDrop(bar,new DataObject("BestClient.Card",i.ToString()),DragDropEffects.Move);};
     bar.Drop+=(sender,e)=>{int source;if(!int.TryParse(e.Data.GetData("BestClient.Card") as string,out source)||source==i||!order.Contains(source))return;
      int k=order.IndexOf(i);order.Remove(source);order.Insert(k,source);Put95("order",String.Join(",",order));draw();};
     blocks.Children.Add(Gap(Box(Card,12,Col(bar,c),12,Line),0,10));
    }
   };draw();stack.Children.Add(Do9("Refresh panels",draw,150));stack.Children.Add(blocks);
   Float95("Dashboard",stack,480,750).Closed+=delegate{if(dashText95==d)dashText95=null;};UpdateDash95();
  }
  void UpdateDash95(){
   if(dashText95!=null)dashText95.Text=(InGame?NameOf(live.place):"Standby")+"    /    "+Duration((int)Math.Min(int.MaxValue,book.elapsed))+"\n"+(pending!=null?"Joining":run.On?RunStatus():routeOn95?"Route "+Duration(orbit.remaining):"Manual")+"    ·    "+(recorder==null?"Replay off":buffered+"s buffered")+"    ·    "+queue.Count+" ready";
  }
  void Home95(StackPanel b){
   string g=Game95;
   Section85(b,"Mission control",Wrap("Move the dashboard to another screen. Drag card headers to reorder or detach them into resizable windows."),Row(Go("Dashboard",Dash95),Do9("Calculator",Calc95),Do9("Save layout",()=>Layout95(false)),Do9("Recall layout",()=>Layout95(true))));
   if(g!="general")Section85(b,NameOf(g)+"   /   "+(orbit.presets.ContainsKey(g)?"Profile ready":"Use current setup"),Wrap("Remember replay defaults, audio gain, click intervals, island controls and whether the dashboard is open. Applies on connection. Recording and clicking never start automatically."),
    Row(Do9("Capture setup",()=>{orbit.presets[g]=Preset95.Take(opt,dashText95!=null);Save();Again95();}),Do9("Forget",()=>{orbit.presets.Remove(g);if(profile95==g)UndoProfile95();Save();Again95();}),Do9("Settings",()=>Nav(3))));
   LinkPanel95(b);PassportPanel95(b);
  }
  string profile95;
  void UndoProfile95(){
   var p=orbit.restore;profile95=null;if(p==null)return;
   p.Apply(opt);orbit.restore=null;
   if(!closing){if(!p.dash&&dashText95!=null)floats95["Dashboard"].Close();Island();Save();}
  }
  void Profile95(){
   string id=InGame?live.place:null;
   if(profile95==id||clicking||pending!=null||armed)return;
   UndoProfile95();profile95=id;Preset95 p;
   if(id==null||Off95(0)||!orbit.presets.TryGetValue(id,out p))return;
   orbit.restore=Preset95.Take(opt,dashText95!=null);p.Apply(opt);Save();Island();if(p.dash&&dashText95==null)Dash95();
  }
  string Bounds95(IntPtr h){Rect4 v;if(h==IntPtr.Zero||!GetWindowRect(h,out v))return "";return String.Join(",",v.l,v.t,v.r-v.l,v.b-v.t);}
  void Layout95(bool restore){
   var screens=System.Windows.Forms.Screen.AllScreens.OrderByDescending(x=>x.Primary).Select(x=>x.WorkingArea).ToArray();
   string key="layout."+String.Join("_",screens.Select(r=>r.Width+"x"+r.Height))+".";
   if(restore&&Read95(key+"Dashboard")!=""&&dashText95==null)Dash95();
   var list=floats95.ToDictionary(x=>x.Key,x=>new System.Windows.Interop.WindowInteropHelper(x.Value).Handle);list["Roblox"]=Player85();list["BestClient"]=handle;
   foreach(var kv in list.Where(x=>x.Value!=IntPtr.Zero)){
    if(!restore){orbit.data[key+kv.Key]=Bounds95(kv.Value);continue;}
    var area=FitWindow85(Read95(key+kv.Key),screens);if(!area.IsEmpty)MoveWindow(kv.Value,area.X,area.Y,area.Width,area.Height,true);
   }
   if(!restore)Save();Report9(restore?"Applied matching saved positions to open windows.":"Saved positions for this display setup.");
  }
  bool Active95{get{return routeOn95||link95!=null||duck95!=""||film95!=null;}}
  void Pulse95(){
   if(preview||closing)return;
   if(orbit.restore!=null||orbit.presets.Count!=0||profile95!=null)Profile95();
   Remind95();if(guestUntil95!=0&&Now>=guestUntil95)LeaveRoom();
   if(routeOn95)RouteTick95();
   if(dashText95!=null)UpdateDash95();
   if(link95!=null&&Now>linkEnd95){EndLink95();if(page95==0)Again95();}
   if(duck95!="")DuckTick95();
   Govern95();
  }
  void Stop95(bool exit){
   timers95.Clear();EndLink95();PauseRoute95();StopDuck95();if(film95!=null)film95.Cancel();UndoProfile95();
   if(!exit){profile95=InGame?live.place:null;if(page95==0||page95==1)Again95();}
   if(exit)foreach(var w in floats95.Values.ToArray())w.Close();
  }
 }

}
