using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Windows.Shapes;
using System.Windows.Shell;
namespace Hopline {
public sealed partial class Shell {
 const string Dark="#090F1E",Side="#0C1426",Card="#121E34",Line="#22324E",Ink="#F3F7FF",Muted="#A9BAD3",Accent="#8DDFFF",Gold="#AFBCFF",Error="#FF9DB6",Green="#5DE6BB",Ghost="#00000000";
 static readonly Dictionary<string,SolidColorBrush> brushes=new Dictionary<string,SolidColorBrush>();
 static SolidColorBrush B(string s){
  SolidColorBrush b;if(brushes.TryGetValue(s,out b))return b;
  b=(SolidColorBrush)new BrushConverter().ConvertFromString(s);b.Freeze();brushes.Add(s,b);return b;
 }
 static Thickness M(double top,double bottom){return new Thickness(0,top,0,bottom);}
 static T Gap<T>(T el,double l=0,double t=0,double r=0,double b=0) where T:FrameworkElement {el.Margin=new Thickness(l,t,r,b);return el;}
 static TextBlock T(string s,double size=14,string color=Ink,bool bold=false){
  return new TextBlock{Text=s,FontFamily=bold?displayFace:bodyFace,FontSize=size,Foreground=B(color),VerticalAlignment=VerticalAlignment.Center,FontWeight=FontWeights.Normal,TextTrimming=TextTrimming.CharacterEllipsis};
 }
 static Border Box(string fill,double radius,UIElement child,double pad=0,string edge=null){
  var box=new Border{Child=child,CornerRadius=new CornerRadius(radius),Background=B(fill),Padding=new Thickness(pad)};
  if(edge!=null){box.BorderThickness=new Thickness(1);box.BorderBrush=B(edge);}
  return box;
 }
 static StackPanel Row(params UIElement[] list){
  var row=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
  foreach(var c in list)row.Children.Add(c);return row;
 }
 static StackPanel Col(params UIElement[] list){
  var col=new StackPanel{VerticalAlignment=VerticalAlignment.Center};foreach(var c in list)col.Children.Add(c);return col;
 }
 static Grid GridOf(bool horizontal,double[] widths,params FrameworkElement[] list){
  var g=new Grid();for(int i=0;i<widths.Length;i++){
   GridLength w=widths[i]<0?new GridLength(-widths[i],GridUnitType.Star):widths[i]==0?GridLength.Auto:new GridLength(widths[i]);
   if(horizontal){g.ColumnDefinitions.Add(new ColumnDefinition{Width=w});Grid.SetColumn(list[i],i);}
   else{g.RowDefinitions.Add(new RowDefinition{Height=w});Grid.SetRow(list[i],i);}
   g.Children.Add(list[i]);
  }
  return g;
 }
 static Grid Pair(FrameworkElement a,FrameworkElement b){return GridOf(true,new double[]{-1,0},a,b);}
 static Grid Vertical(FrameworkElement a,FrameworkElement b,FrameworkElement c){return GridOf(false,new double[]{0,-1,0},a,b,c);}
 static TextBlock Glyph(string name,double size=16,string color=Muted){
  var t=T(name,size,color);t.FontFamily=new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");t.TextAlignment=TextAlignment.Center;t.TextTrimming=TextTrimming.None;return t;
 }
 static FrameworkElement Mark(double size,string color){
  var p=new System.Windows.Shapes.Path{Data=Geometry.Parse("M0,0 L9,0 L20,15 L9,30 L0,30 L11,15 Z M14,0 L23,0 L34,15 L23,30 L14,30 L25,15 Z"),Fill=B(color),Stretch=Stretch.Uniform,Width=size,Height=size,VerticalAlignment=VerticalAlignment.Center};
  return p;
 }
 static Button Btn(object content,double width,double height,string color,string name,Action act,int radius=8,bool left=false){
  if(content is string)content=T((string)content,13,Ink,true);
  var b=new Button{Content=content,Height=height,Background=B(color),Foreground=B(Ink),Cursor=Cursors.Hand,BorderThickness=new Thickness(0)};
  if(width>0)b.Width=width;
  System.Windows.Automation.AutomationProperties.SetName(b,name);b.ToolTip=name;ToolTipService.SetInitialShowDelay(b,480);
  b.Template=ButtonStyle(radius,left);
  Brush fill=color==Accent?(Brush)Blend("#9DECFF","#78C6FF",20):B(color);
  if(color==Slate||color==Card||color=="#182D50"||color=="#291A2D"){
   b.BorderThickness=new Thickness(1);b.BorderBrush=B(color=="#291A2D"?"#69354A":color=="#182D50"?"#2D5583":"#304364");
  }
  b.Background=fill;
  var hover=B(color==Accent?"#BCEBFF":color==Ghost?"#192845":color=="#291A2D"?"#57263A":"#31466C");
  b.GotKeyboardFocus+=delegate{b.BorderBrush=B(Sky);b.BorderThickness=new Thickness(1);};
  var regular=b.BorderBrush;var stroke=b.BorderThickness;
  b.LostKeyboardFocus+=delegate{b.BorderBrush=regular;b.BorderThickness=stroke;};
  ButtonMotion(b,fill,hover,left);
  b.Click+=delegate{act();};
  return b;
 }
 static Button Small(string glyph,string hint,Action run,string color=Muted,string fill=Ghost){
  return Btn(Glyph(glyph,15,color),34,34,fill,hint,run);
 }
 static Border Dot(string color){var d=Box(color,6,null);d.Width=d.Height=7;d.VerticalAlignment=VerticalAlignment.Center;return d;}
 static Border Rule(){return new Border{Background=B(Line),Height=1};}
 static TextBlock Section(string s){return T(s,13,Muted,true);}
 static Border Chip(string label,string fg,string bg){var c=Box(bg,6,T(label,12,fg,true));c.Padding=new Thickness(8,3,8,3);c.VerticalAlignment=VerticalAlignment.Center;return c;}
 Grid shell;Border pageBody,sideBody,overlay,smallBody;BitmapImage art;
 Button hop,globalHopButton;TextBlock clockLabel;
  FrameworkElement globalHopStatus;Grid globalHopSlot,globalHopBar;
  readonly List<Button> globalNavTabs=new List<Button>();
  static readonly double[] GlobalNavWidths={88,100,103,84,94,93,97,103};
  // Explicit observers are for detached preview verification only. The real
  // action still uses the canonical request and its final server checks.
  Action directHopFixture=null,directFindFixture=null;
  bool InputMatchesSelectedGame(){return input==null||input.Text.Trim().Length==0||input.Text.Trim()==place;}
  bool FollowMatchesSelectedGame(){return !follow||!live.active||!live.accepted||live.place==null||place==live.place;}
  bool CanDirectManualHop(){
   return place!=null&&!run.On&&!closing&&!Locked&&!retrying&&!autoDialog&&!drawer&&!followRoom&&!unavailable&&
    Now>=panicUntil&&Now-lastLaunch>=3000&&InputMatchesSelectedGame()&&FollowMatchesSelectedGame();
  }
  bool CanDirectFind(){return place==null&&!closing&&!Locked&&!run.On&&!autoDialog&&!drawer;}
  string DirectHopHint(){
   if(place==null)return "Select a Roblox game";
   if(followRoom)return "Turn off squad following before hopping.";
   if(!InputMatchesSelectedGame())return "Load the game you entered before hopping.";
   if(!FollowMatchesSelectedGame())return "The active game changed. Wait for its server list before hopping.";
   if(unavailable)return "Waiting for Roblox to reconnect.";
   // A manual hop supersedes a background refresh via the request sequence.
   if(Locked||retrying)return "Waiting for the current server request.";
   if(run.On)return "Stop auto hop before requesting a manual hop.";
   if(autoDialog||drawer)return "Close the open settings panel before hopping.";
   if(Now<panicUntil||Now-lastLaunch<3000)return "Please wait a moment before hopping again.";
   return live.active&&live.accepted&&live.place!=null&&live.place!=place?"Hop to the selected game ("+NameOf(place)+")":"Hop to the next unseen server";
  }
  void DirectManualHop(){
   if(!CanDirectManualHop()){ReadIsland();return;}
   if(preview&&directHopFixture!=null){directHopFixture();return;}
   Request(null);
  }
  void DirectFindGame(){
   if(!CanDirectFind())return;
   if(preview){if(directFindFixture!=null)directFindFixture();return;}
   ShowMain(0);
  }
  void MainHopAction(){if(run.On)Request(null);else DirectManualHop();}
  void RefreshPrimaryHop(){
   if(hop!=null){
    bool enabled=run.On?place!=null&&!Locked&&!retrying:CanDirectManualHop();
    if(hop.IsEnabled!=enabled)hop.IsEnabled=enabled;
    hop.ToolTip=run.On?"Join the next unseen server":DirectHopHint();
   }
   if(globalHopButton==null||globalHopSlot==null||globalHopBar==null||globalHopStatus==null)return;
   bool show=!compact&&view!=0&&place!=null&&!run.On;
   // At the minimum supported window size, reclaim only the small amount
   // of tab width needed by the existing status slot; no tab is duplicated
   // or removed. Ordinary Servers layout retains the original tab widths.
   double barWidth=globalHopBar.ActualWidth;
   double reduction=show&&barWidth>0?Math.Max(0,960-barWidth)/Math.Max(1,globalNavTabs.Count):0;
   for(int i=0;i<globalNavTabs.Count&&i<GlobalNavWidths.Length;i++){
    double tabWidth=Math.Max(58,GlobalNavWidths[i]-reduction);
    if(Math.Abs(globalNavTabs[i].Width-tabWidth)>.1)globalNavTabs[i].Width=tabWidth;
   }
   globalHopButton.Visibility=show?Visibility.Visible:Visibility.Collapsed;
   globalHopButton.IsEnabled=show&&CanDirectManualHop();globalHopButton.ToolTip=DirectHopHint();
   double available=globalHopSlot.ActualWidth>0?globalHopSlot.ActualWidth:74;
   double bw=Math.Max(46,Math.Min(74,available-4));if(Math.Abs(globalHopButton.Width-bw)>.1)globalHopButton.Width=bw;
   bool statusVisible=show?available>=210:globalHopBar.ActualWidth>=1040;
   globalHopStatus.Visibility=statusVisible?Visibility.Visible:Visibility.Collapsed;
   globalHopStatus.HorizontalAlignment=show?HorizontalAlignment.Left:HorizontalAlignment.Center;
   globalHopStatus.Margin=show?new Thickness(9,0,bw+5,0):new Thickness(0);
  }
 int lastNav=-1;
 int view,page,activityPage,perPage=5;
 bool compact,drawer,fit;
 DateTime nextWheel;
 double bigWidth,bigHeight,bigLeft,bigTop;

 readonly string[] symbols={"\uE964","\uE8F1","\uE81C","\uE713","\uE90F","\uE714","\uE909","\uE80F"};
 readonly string[] sorts={"Balanced","Quiet","Busy","Shuffle"};
 readonly string[] keys={"Ctrl + Alt + H","Ctrl + Shift + J","F6"};
 readonly string[] actionIcons={"\uE9D9","\uE716","\uE902","\uE8B1"};
 bool Locked{get{return armed||pending!=null;}}
 string NameOf(string id){return id==null?"Select a game":names.ContainsKey(id)?names[id]:"Place "+id;}
 void Layout(){
  Title="BestClient";Background=B(Dark);WindowStartupLocation=WindowStartupLocation.CenterScreen;WindowStyle=WindowStyle.None;
  using(var icon=Assembly.GetExecutingAssembly().GetManifestResourceStream("BestClient.ico")){if(icon!=null)Icon=BitmapFrame.Create(icon,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);}
  ResizeMode=ResizeMode.CanResize;
  WindowChrome.SetWindowChrome(this,new WindowChrome{CaptionHeight=0,GlassFrameThickness=new Thickness(0),CornerRadius=new CornerRadius(0),ResizeBorderThickness=new Thickness(5)});
  UseLayoutRounding=true;TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
  var avail=SystemParameters.WorkArea;
  Width=Math.Min(1160,avail.Width-20);Height=Math.Min(815,avail.Height-22);MinWidth=Math.Min(960,Width);MinHeight=Math.Min(610,Height);
  art=new BitmapImage();art.BeginInit();art.DecodePixelWidth=1280;art.CacheOption=BitmapCacheOption.OnLoad;
  art.StreamSource=Assembly.GetExecutingAssembly().GetManifestResourceStream("Orbit.png");art.EndInit();art.Freeze();
  web=new CheckBox{IsChecked=false};keep=new CheckBox{IsChecked=false};key=new CheckBox{IsChecked=true};
  input=new TextBox{FontFamily=displayFace,VerticalContentAlignment=VerticalAlignment.Center,FontSize=13.5,MaxLength=500,Background=Brushes.Transparent,Foreground=B(Ink),CaretBrush=B(Accent),BorderThickness=new Thickness(0)};
  var prompt=T("Game link, place ID or server ID",13,Muted);
  input.TextChanged+=delegate{prompt.Visibility=input.Text.Length==0?Visibility.Visible:Visibility.Hidden;};
  input.KeyDown+=delegate(object s,KeyEventArgs e){if(e.Key==Key.Enter){Manual();e.Handled=true;}};
  input.GotKeyboardFocus+=delegate{input.SelectAll();};
  var field=new Grid();field.Children.Add(prompt);field.Children.Add(input);
  var go=Small("\uE72A","Load game or join server ID",Manual,Ink);
  var search=Box(Card,11,GridOf(true,new double[]{37,-1,35},Glyph("\uE721",14),field,go),0,Line);
  search.Height=39;search.HorizontalAlignment=HorizontalAlignment.Stretch;
  var detect=Btn(Row(Glyph("\uE707",16,Sky),Gap(T("Detect game",13,Ink,true),8)),124,39,Card,"Follow the Roblox Player log",Detect);
  var mini=Small("\uE921","Minimize",delegate{WindowState=WindowState.Minimized;});
  var max=Small("\uE922","Maximize or restore",Maximize);
  var close=Small("\uE8BB","Close",Close);
  var stop=Btn(Row(Glyph("\uE71A",13,"#FF829F"),Gap(T("Stop all",13,"#FFABC0",true),7)),103,39,"#291A2D","Emergency stop all automation",Emergency);
  var title=GridOf(true,new double[]{210,-1,136,127,112},Row(SpinButton(-1,"Server orbit",delegate{Nav(6);}),Gap(T("BestClient",21,Ink,true),7)),search,Gap(detect,10),stop,Row(mini,max,close));
  title.Height=61;title.Background=B(Dark);title.Margin=new Thickness(26,0,10,0);Draggable(title);
  sideBody=new Border{Height=46};Closed+=delegate{ReleaseDeck();};
  pageBody=new Border{Margin=new Thickness(26,0,26,0)};
  info=T("",12.5,Muted);
  System.Windows.Automation.AutomationProperties.SetName(input,"Roblox game link or place ID");
  var bottom=Pair(info,Gap(Row(Btn(T("Sessions",13,Dark,true),100,31,Accent,"Sessions",()=>Desk(deskTab)),Gap(Act("Studio",Studio),6),Gap(Act("Ctrl + Space",Commands,110),6)),14));
  bottom.Height=32;bottom.Margin=new Thickness(27,0,28,0);
  shell=GridOf(false,new double[]{0,0,-1,0},title,sideBody,pageBody,bottom);
  overlay=new Border{Visibility=Visibility.Collapsed};smallBody=new Border{Visibility=Visibility.Collapsed};
  var root=new Grid();root.Children.Add(shell);root.Children.Add(overlay);root.Children.Add(smallBody);modal=new Border{Visibility=Visibility.Collapsed};root.Children.Add(modal);Content=Box(Dark,0,root,0,Line);
  SizeChanged+=delegate{ResizeResults();};
  PreviewKeyDown+=delegate(object s,KeyEventArgs e){
   if(e.Key==Key.Space&&Keyboard.Modifiers==ModifierKeys.Control){Commands();e.Handled=true;return;}
   if(e.Key==Key.Escape&&(clicking||run.On||armed||recorder!=null||pending!=null)){Emergency();e.Handled=true;return;}
   if(binding>=0){Rebind(e);return;}
   if(autoDialog){if(e.Key==Key.Escape){CloseAuto();e.Handled=true;}return;}

   if(e.Key==Key.Escape){if(drawer){drawer=false;Paint();}else if(compact)Mini();}
   if(!compact&&!drawer&&Keyboard.Modifiers==ModifierKeys.Control&&e.Key>=Key.D1&&e.Key<=Key.D7){
    Nav(new[]{0,6,4,5,1,2,3}[(int)e.Key-(int)Key.D1]);e.Handled=true;return;
   }
   if(Keyboard.Modifiers==ModifierKeys.Control&&e.Key==Key.L&&!compact){input.Focus();input.SelectAll();e.Handled=true;}
   if(e.Key==Key.F5&&!Locked&&!busy&&!preview){Reload();e.Handled=true;}
  };
 }
 void Maximize(){WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;}
 void Draggable(FrameworkElement el){
  el.MouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e){
   if(e.LeftButton!=MouseButtonState.Pressed||e.Handled)return;
   if(e.ClickCount==2&&!compact)Maximize();else DragMove();
  };
 }
 void ResizeResults(){
  if(compact||pageBody==null)return;
  int n=Math.Max(2,Math.Min(28,(int)(((ActualHeight>0?ActualHeight:Height)-499)/47)));
  bool small=(ActualHeight>0?ActualHeight:Height)<729;
  if(n!=perPage||small!=fit){fit=small;perPage=n;page=0;Paint();}

 }
 void Nav(int i){
  if(i==view&&!drawer&&binding<0)return;
  int[] order={1,5,6,7,3,4,2,0};
  int dir=order[i]>=order[view]?1:-1;
  binding=-1;confirmClear=false;drawer=false;view=i;Paint();
  if(!preview&&view!=0)Reveal(pageBody.Child,0,dir*12);
 }
 Button Hop(bool tiny=false){
  var label=T(pending!=null?"Joining…":armed?"Searching…":"Server hop",tiny?14:15,"#061C3B",true);
  var row=Row(Mark(17,"#061C3B"),Gap(label,9));
  if(keyOn&&!tiny)row.Children.Add(Gap(Chip(keys[opt.Shortcut],"#06224C","#21000000"),14));
  var b=Btn(row,tiny?145:keyOn?245:160,tiny?37:43,Accent,"Hop to the next unseen server",MainHopAction,9);
  b.IsEnabled=run.On?place!=null&&!Locked&&!retrying:CanDirectManualHop();hop=b;b.ToolTip=run.On?"Join the next unseen server":DirectHopHint();ToolTipService.SetShowOnDisabled(b,true);return b;
 }
 FrameworkElement Hero(){
  bool active=live.active&&live.accepted&&place!=null&&live.place==place&&live.job!=null;
  var name=T(place==null?"Find your next server":NameOf(place),40,Ink,true);name.MaxWidth=530;name.HorizontalAlignment=HorizontalAlignment.Left;name.ToolTip=name.Text;
  var meta=Row(Dot(active?Green:Gold),Gap(T(active?"Playing now":place==null?"Servers":"Selected game",13,Frost,true),8));
  var detail=T(place==null?"Paste a Roblox link above or detect your game.":(active?"Server "+live.job.Substring(0,8).ToUpperInvariant()+"     ·     ":"")+"Place "+place,13,"#CDCDD2");
  var fav=Small(opt.Fav.Contains(place)?"\uE735":"\uE734","Favorite this game",delegate{Favorite(place);},opt.Fav.Contains(place)?Gold:Ink,"#AB1C3157");
  fav.Width=fav.Height=43;fav.IsEnabled=place!=null;
  var actions=place==null?Row(Btn(Row(Glyph("\uE707",15,Dark),Gap(T("Detect game",14,Dark,true),9)),156,42,Accent,"Find active game",Detect),Gap(Btn("Explore in 3D",135,42,Slate,"Open orbit",delegate{Nav(6);}),10)):Row(Hop(),Gap(AutoButton(),9),Gap(Btn("Join by ID",105,43,Slate,"Enter a server ID",FocusServer),9),Gap(fav,9));
  var text=Gap(Col(meta,Gap(name,0,4,0,3),detail,Gap(actions,0,19)),36);
  if(opt.Theme!=0)return SkyScene(text);
  var scene=Panorama(text,216);scene.CornerRadius=new CornerRadius(0);scene.BorderThickness=new Thickness(0);return scene;
 }

 FrameworkElement SortBar(){
  var bar=Row();
  for(int j=0;j<4;j++){
   int i=j;bool on=i==(run.On?0:style);
   var text=Row(Glyph(actionIcons[i],13,on?Ink:Muted),Gap(T(sorts[i],12.5,on?Ink:Muted,true),6));
   var pick=Btn(text,i==0?92:76,31,on?"#2C4067":Ghost,sorts[i],delegate{ChangeSort(i);},6);
   pick.IsEnabled=!run.On||i==0;bar.Children.Add(pick);
  }
  var chip=Box(Card,8,bar,3);chip.VerticalAlignment=VerticalAlignment.Center;
  int count=(slot>0?1:0)+(ping>0?1:0)+(fps>0?1:0)+(cap>0?1:0);
  var filters=Btn(Row(Glyph("\uE71C",14,count>0?Gold:Ink),Gap(T(count>0?"Filters · "+count:"Filters",13,count>0?Gold:Ink,true),8)),94,37,Card,"Set server filters",delegate{drawer=true;Paint();if(!preview)Reveal(overlay.Child,24,0);});
  var refresh=Small("\uE72C","Refresh servers (F5)",delegate{if(!Locked&&!busy)Reload();},Ink,Card);
  refresh.Width=refresh.Height=37;refresh.IsEnabled=!Locked&&!busy&&place!=null;
  var right=Row(chip,Gap(filters,10),Gap(refresh,8));
  var left=Row(T("Public servers",19,Ink,true),Gap(Chip(choices.Count.ToString(),Sky,Ocean),8));
  var g=Pair(left,right);g.Height=65;g.SizeChanged+=delegate{left.Children[1].Visibility=g.ActualWidth<706?Visibility.Collapsed:Visibility.Visible;};return g;
 }
 FrameworkElement Table(){
  int pages=Math.Max(1,(choices.Count+perPage-1)/perPage);
  page=Math.Max(0,Math.Min(page,pages-1));
  var rows=new StackPanel();
  if(choices.Count==0&&place==null){
   var setup=Col(Logo(52),Gap(T("Connect to Roblox",20,Ink,true),0,10,0,5),T("Open a game, then select Detect game to load its servers.",14,Muted),Gap(Btn("Paste game link",145,40,Slate,"Focus game link field",delegate{input.Focus();}),0,20));
   foreach(FrameworkElement el in setup.Children)el.HorizontalAlignment=HorizontalAlignment.Center;
   setup.Margin=M(28,0);rows.Children.Add(setup);
  }else if(choices.Count==0){
   var empty=Col(T(busy?"Finding servers…":place==null?"Which game are you playing?":"No matching public servers",18,Ink,true),
       Gap(T(busy?"Checking join history and open seats.":place==null?"Paste its Roblox link or use Detect game.":FilterHint(),13,Muted),0,6));
   empty.HorizontalAlignment=HorizontalAlignment.Center;empty.Margin=M(28,0);rows.Children.Add(empty);
  }
  clockLabel=T("",12,Muted);ClockText();
  var prev=Small("\uE76B","Previous page",delegate{page--;Paint();},Ink,Card);prev.IsEnabled=page>0;
  bool more=page+1>=pages&&after!=null&&!busy;
  var next=Small("\uE76C",more?"Load more servers":"Next page",delegate{if(more)More();else{page++;Paint();}},Ink,Card);
  next.IsEnabled=page+1<pages||more;
  var foot=Pair(Row(clockLabel,Gap(T("·    "+history.Count(place)+" excluded",12,Muted),12)),
    Row(prev,Gap(T("Page "+(page+1)+" of "+pages,13,Ink),13,0,13),next));
  foot.Height=45;
  if(choices.Count>0)return GridOf(false,new double[]{-1,45},Native(choices.Skip(page*perPage).Take(perPage).ToArray()),foot);
  return GridOf(false,new double[]{-1,45},new ScrollViewer{Content=rows,VerticalScrollBarVisibility=ScrollBarVisibility.Auto},foot);
 }
 void ClockText(){
  if(clockLabel==null)return;
  clockLabel.Text=busy?"Refreshing…":fetched==DateTime.MinValue?"No data":(DateTime.UtcNow-fetched).TotalSeconds<3?"Updated just now":"Updated "+(int)(DateTime.UtcNow-fetched).TotalSeconds+"s ago";
 }
 void Paint(){
  if(pageBody==null||closing)return;ReadIsland();
  if(view!=2||compact||Locked||run.On)EndChecks();
  input.IsReadOnly=Locked||run.On;
  if(run.On)UpdateRun();
  if(compact){SmallView();return;}
  countdown=null;autoTime=autoCount=null;ReleaseDeck();
  int navState=view|(recorder!=null?16:0)|(clicking?32:0)|(live.active?64:0);
  if(sideBody.Child==null||lastNav!=navState){sideBody.Child=Navigation();lastNav=navState;}
  pageBody.Margin=view==0||view==7?new Thickness(0):new Thickness(32,12,32,0);
  if(view!=5){waveStrip=null;gameMeter=voiceMeter=null;clockFace=clipStatus=usage=null;meterClock.Stop();}
  if(view!=4){mouseStatus=countDisplay=null;}
  if(view!=0){clockLabel=null;hop=null;}
  if(view!=7)EndHub();
  if(view==7){if(stage==null&&(!sleeping||!pausedArt))pageBody.Child=Hub();}
  else if(view==0)pageBody.Child=GridOf(false,new double[]{216,-1},Hero(),GridOf(true,new double[]{-1,238},Gap(GridOf(false,new double[]{65,-1},SortBar(),Table()),26,0,22),Flight()));
  else if(view==1)pageBody.Child=Library();
  else if(view==2)pageBody.Child=Activity();
  else if(view==4)pageBody.Child=MousePanel();
  else if(view==5)pageBody.Child=ReplayPage();
  else if(view==6)pageBody.Child=OrbitPage();
  else pageBody.Child=Preferences();
  overlay.Visibility=drawer?Visibility.Visible:Visibility.Collapsed;
  if(drawer)DrawFilters();else if(overlay.Child!=null)overlay.Child=null;
 }
 void Note(string text,bool warning=false){
  info.Text=text;info.ToolTip=text;info.Foreground=B(warning?Error:Muted);
  if(compact&&smallMessage!=null){smallMessage.Text=text;smallMessage.ToolTip=text;}
 }
 void Summary(){
  if(clicking&&view==4){Note(feedback);return;}
  if(run.On){if(retrying)Note(retryReason+"  "+SessionHint,true);else if(pending==null)Note("Low ping + fewer players.  "+SessionHint);return;}
  if(stopReason!=null){Note(stopReason);return;}
  if(place==null)Note("Enter a game link or place ID, or use Detect game.");
  else if(choices.Count==0)Note("No unseen matches. Try different filters or refresh.",true);
  else Note("Next up   "+choices[0].Short+"    ·    "+choices[0].Space+" open seats    ·    "+sorts[style]);
 }
 void UpdateButton(){if(run.On)UpdateRun();else Paint();}
 void Render(){choices=EligibleRooms(pool);LineUp();Paint();}
 void OpenGame(string p){if(Locked||run.On)return;follow=false;SetPlace(p);}
}
}

