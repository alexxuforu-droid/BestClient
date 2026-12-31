using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Input;
using System.Windows.Threading;
using System.Windows.Interop;
using Shapes=System.Windows.Shapes;
namespace Hopline {
 public sealed partial class Shell {
  const double Wide=552, Tall=158;
  double SmallWidth {get{return opt.CompactIsland?144:224;}}
  double openHeight;
  Border compactFace,rail,metricPlate,islandDivider;
  TextBlock warningClock;
  Button islandPin;
  FrameworkElement islandActionList;
  double islandActionWidth;
  bool lockedOpen;
  double openWidth;
  TextBlock lockHint,eventLabel;
  Border compactMark,eventBand;
  void LockBar(bool on){
   lockedOpen=on;
   lockHint.Text=on?"Pinned":"Pin";
   lockHint.Foreground=B(on?Fluid?"#B6F1DA":Tone:Fluid?"#B8B8C0":"#AEB9C7");
   Morph(on);
  }
  readonly List<int> visibleActions=new List<int>();
  readonly Dictionary<int,Button> islandKeys=new Dictionary<int,Button>();
  static TextBlock Label(string s,double px,string color,bool strong=false){
   var t=T(s,px,color);t.FontFamily=strong?displayFace:bodyFace;t.FontWeight=FontWeights.Normal;return t;
  }
  static FrameworkElement Pict(int key,string color){
   string[] shapes={
    "M4,5 L11,12 4,19 M13,5 L20,12 13,19",
    "M4,10 A8,8 0 1 1 6,17 M4,4 L4,10 10,10 M12,7 L12,12 15,14",
    "M4,5 H14 Q16,5 16,7 V17 Q16,19 14,19 H4 Q2,19 2,17 V7 Q2,5 4,5 Z M16,10 L22,6 V18 L16,14",
    "M5,3 L20,13 13,14 10,21 Z M14,3 L14,6 M19,5 L17,7 M22,10 H20",
    "M7,4 H17 Q20,4 20,7 V17 Q20,20 17,20 H7 Q4,20 4,17 V7 Q4,4 7,4Z",
    "M5,21 V5 Q5,3 7,3 H17 Q19,3 19,5 V21 L12,16 Z",
    "M5,10 H4 Q3,10 3,12 V20 Q3,22 5,22 H19 Q21,22 21,20 V12 Q21,10 19,10 H18 M12,15 V2 M7,7 L12,2 17,7",
    "M3,6 H7 M11,6 H21 M3,18 H13 M17,18 H21 M7,6 A2,2 0 1 0 11,6 A2,2 0 1 0 7,6 M13,18 A2,2 0 1 0 17,18 A2,2 0 1 0 13,18",
    "M17,10 A7,7 0 1 1 3,10 A7,7 0 1 1 17,10 M15,15 L21,21",
    "M4,12 h0.1 M12,12 h0.1 M20,12 h0.1",
    "M14,5 L7,12 14,19",
    "M12,4 A9,9 0 1 0 21,13 A9,9 0 0 0 12,4 M10,1 H14 M12,8 V13 L16,15",
    "M4,12 L10,18 20,6"
   };
   var ink=B(color);
   var p=new Shapes.Path{Width=24,Height=24,Data=Geometry.Parse(shapes[key]),Stroke=ink,StrokeThickness=key==9?3.7:key==0?2.7:1.9,StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round};
   if(key==4)p.Fill=ink;
   return p;
  }
  Button Round(UIElement content,string label,double width,string fill,Action click){
   var normal=KeycapBrush(fill,false);bool primary=fill==Tone||fill=="#FFAD36";
   var hot=KeycapBrush(fill==Tone?"#A9F6E8":fill=="#FFAD36"?"#FFC46B":fill=="#2A171B"?"#442029":"#35454E",true);
   var downFace=KeycapBrush(fill==Tone?"#5BC3B4":fill=="#FFAD36"?"#E59B32":fill,false);
   var rim=B(primary?"#637B7D":"#283741");
   var b=new Button{Width=width,Height=42,Content=content,Template=CurrentIslandTemplate(),Background=normal,
    BorderThickness=new Thickness(1),BorderBrush=rim,Cursor=Cursors.Hand,ToolTip=label,Focusable=keyboardIsland};
   System.Windows.Automation.AutomationProperties.SetName(b,label);
   ToolTipService.SetInitialShowDelay(b,420);
   var symbol=content as FrameworkElement;var press=new ScaleTransform(1,1);
   if(symbol!=null){symbol.RenderTransformOrigin=new Point(.5,.5);symbol.RenderTransform=press;}
   Action<bool> draw=down=>{
    if(b==quickButton&&DirectQuick(activity.Quick)){
     bool hover=!down&&(b.IsMouseOver||b.IsKeyboardFocused);string shade=down?"#5BC3B4":Tone;
     b.Background=islandStyleId=="Machined"?KeycapBrush(shade,hover):MaterialKeyBrush(shade,hover);
     b.BorderBrush=islandStyleId=="Machined"?B(b.IsKeyboardFocused?"#041D19":"#637B7D"):MaterialKeyRim(Tone,b.IsKeyboardFocused);
    }
    else if(islandStyleId=="Machined"){b.Background=down?downFace:(b.IsMouseOver||b.IsKeyboardFocused)?hot:normal;b.BorderBrush=b.IsKeyboardFocused?B(primary?"#041D19":"#BBEEE4"):rim;}
    else {
     bool bright=b.IsMouseOver||b.IsKeyboardFocused;
     string shade=down?(fill==Tone?"#5BC3B4":fill=="#FFAD36"?"#E59B32":fill):fill;
     b.Background=MaterialKeyBrush(shade,bright&&!down);b.BorderBrush=MaterialKeyRim(fill,b.IsKeyboardFocused);
     if(Complication&&b==quickButton&&mechanicalQuickContent!=null&&mechanicalLever!=null){b.Background=Brushes.Transparent;b.BorderBrush=b.IsKeyboardFocused?B("#BFA978"):Brushes.Transparent;mechanicalLever.Set(1-Unit(signalImpulse),down,bright);}
    }
    if(symbol!=null){double to=down?.90:1;
     foreach(var dp in new[]{ScaleTransform.ScaleXProperty,ScaleTransform.ScaleYProperty}){
      double from=(double)press.GetValue(dp);press.BeginAnimation(dp,null);press.SetValue(dp,to);
      if(Animate&&!opt.InstantBar&&Math.Abs(from-to)>.0001)press.BeginAnimation(dp,Ease(from,to,down?55:100));
     }
    }
   };
   b.Tag=draw;SetKeyTypography(content);if(islandStyleId!="Machined")draw(false);
   b.MouseEnter+=delegate{draw(b.IsPressed);};b.MouseLeave+=delegate{draw(false);};
   b.GotKeyboardFocus+=delegate{draw(false);};b.LostKeyboardFocus+=delegate{draw(false);};
   b.PreviewMouseLeftButtonDown+=delegate{draw(true);};b.PreviewMouseLeftButtonUp+=delegate{draw(false);};
   b.LostMouseCapture+=delegate{draw(false);};b.Click+=delegate{click();};return b;
  }
  FrameworkElement Album(double size){
   var thumb=Box("#141A20",size*.18,null,0,"#657A81");
   thumb.BorderThickness=new Thickness(.9);
   thumb.Width=thumb.Height=size;
   double part=.45*art.PixelHeight/art.PixelWidth;
   thumb.Background=new ImageBrush(art){ViewboxUnits=BrushMappingMode.RelativeToBoundingBox,Viewbox=new Rect(Math.Min(1-part,.775-part*.5),.265,part,.45),Stretch=Stretch.Fill};
   return thumb;
  }
  enum IslandActivity {Idle,Connected,Joining,Hop,Replay,Saving,Macro,Receipt}
  IslandActivity islandActivity=IslandActivity.Idle;
  struct IslandState{
   public IslandActivity Kind;
   public string Title,Subtitle,Metric,Detail,Accent,Quick,Secondary,SecondaryColor,Context,Event,DirectPlace;
   public double Progress,Width,Height;
   public bool QuickEnabled,InlineSecondary;
   public int ActiveCount;
  }
  IslandState activity;
  bool islandTray,quickGesture,contextGesture;int quickGestureEpoch,contextGestureEpoch,islandActionEpoch;
  Border islandContextual,headerMark,secondaryPill,mainSurface,satelliteSurface;RectangleGeometry mainMask;TextBlock satelliteReplay,satelliteClicks;
  IslandHull islandHull,satelliteHull;
  FrameworkElement trayPanel;
  ScaleTransform revealDivider;
  TranslateTransform revealCopy,revealActions,drawerShift,contextShift;
  FrameworkElement contextCopy,contextControls;
  Button trayBack;
  bool restoreDrawerFocus;
  TextBlock subtitleLabel,valueLabel,contextLabel,contextLine,quickLabel,contextButtonLabel,secondaryLabel,moreLabel,railHopLabel;
  Button quickButton,contextButton,moreButton;
  IslandMarkV4 activeMark;
  int[] railOrder={0,1,5,6,2,3,7,8,4};
  double compactWidth=224,compactHeight=42;
  static bool Has(string s){return !String.IsNullOrEmpty(s);}
  static bool DirectQuick(string s){return s=="Hop"||s=="Find";}
  bool HeaderQuickAllowed(string s){return !DirectQuick(s)||!islandTray||!expanded;}
  bool AllowsIslandAction(int key){return (opt.HiddenActions&(1<<key))==0;}
  // Actual session facts; no synthetic motion-as-progress or guessed network data.
  IslandState GetIslandState(){
   bool connected=live.active&&live.accepted&&live.job!=null;
   bool joining=pending!=null||armed||retrying;
   bool replaying=recorder!=null,saving=replaying&&replay.Phase==ReplayPhase.Saving;
   bool hopping=(run.On||routeOn95)&&!joining;
   string title=live.place==null&&place==null?"BestClient":NameOf(live.place??place);
   bool hasNotice=notice!=null&&Now<noticeUntil;
   var s=new IslandState{Kind=connected?IslandActivity.Connected:IslandActivity.Idle,Title=title,Subtitle=connected?"Session online":"Your session dock",Metric=connected?"LIVE":"",Accent=Tone,Width=SmallWidth,Height=42,Context="Servers",Detail=connected?"Session online":"Browse servers",Quick="",Secondary="",SecondaryColor="#A6B0B1",ActiveCount=(joining||hopping?1:0)+(replaying?1:0)+(clicking?1:0)};
   if(joining){
    s.Kind=IslandActivity.Joining;s.Title=retrying?"Retry queued":pending!=null?"Hopping…":"Finding server";
    s.Subtitle=pending!=null?"Waiting for Roblox":retrying?"Checking a new server":"Checking open seats";
    s.Metric=retrying?RetryLeft+"s":pending!=null?Math.Max(0,(Now-requestTime)/1000)+"s":"";
    if(pending!=null&&live.serial>serial&&live.job==pending)s.Subtitle="Connecting to server";
    s.Accent="#FFD08E";s.Width=338;s.Height=52;s.Context="Servers";s.Detail=retrying?retryReason:pending!=null?"Waiting for confirmation":"Selecting the next server";
    if((run.On||routeOn95)&&AllowsIslandAction(4)){s.Quick="Stop";s.QuickEnabled=true;}
   }else if(hopping&&routeOn95){
    s.Kind=IslandActivity.Hop;s.Title="Route   /   "+(orbit.leg+1)+" of "+legs95.Count;s.Subtitle=title;s.Metric=Duration(orbit.remaining);s.Accent=Tone;
    s.Progress=Unit(orbit.remaining/(double)legs95[orbit.leg].seconds);s.Width=330;s.Height=54;s.Context="Stay";
    s.Detail=orbit.leg+1<legs95.Count?"Next   ·   "+NameOf(legs95[orbit.leg+1].game):"Last stop";
    if(AllowsIslandAction(4)){s.Quick="Stop";s.QuickEnabled=true;}
   }else if(hopping){
    s.Kind=IslandActivity.Hop;s.Title=halt9?"Paused":"Next hop";s.Subtitle=title;s.Metric=Duration(run.Left(Now));s.Accent=Tone;
    s.Progress=run.Seconds>0?Unit((double)(run.Due-Now)/(run.Seconds*1000d)):0;
    s.Width=330;s.Height=54;s.Context=live.accepted&&AllowsIslandAction(5)?"Stay":"Servers";
    s.Detail=run.Count+" joined"+(run.Limit>0?" / "+run.Limit:"")+"  ·  "+run.Seconds+"s interval";
    if(AllowsIslandAction(4)){s.Quick="Stop";s.QuickEnabled=true;}
   }else if(replaying){
    s.Kind=saving?IslandActivity.Saving:IslandActivity.Replay;s.Title=saving?"Saving clip":"Instant replay";
    s.Subtitle=saving?"Writing video":buffered>0?"Rolling buffer":"Waiting for frames";
    s.Metric=Duration(buffered);s.Accent="#FF9CA9";s.Progress=opt.ClipLength>0?Unit(buffered/(double)opt.ClipLength):0;
    s.Width=354;s.Height=53;s.Context="Clips";s.Detail=buffered+" of "+opt.ClipLength+" seconds buffered";
    if(AllowsIslandAction(2)){s.Quick=saving?"Saving":"Save";s.QuickEnabled=!saving&&replay.Phase==ReplayPhase.Ready&&buffered>0;}
   }else if(clicking){
    s.Kind=IslandActivity.Macro;s.Title=focusedClicks11?"Focused clicks":playerFocused?"Clicks active":"Background clicks";s.Subtitle=opt.Sequence?"Input sequence":"Fixed point";s.Metric=delivered.ToString("N0");s.Accent="#C4B4FF";
    s.Width=Math.Min(445,306+Math.Max(0,s.Metric.Length-3)*10);s.Height=49;s.Context="Tools";s.Progress=points.Count>0?Unit((stepNo%points.Count)/(double)points.Count):0;s.Detail=delivered.ToString("N0")+" queued   /   "+StopLabel+" stops";
    if(AllowsIslandAction(4)){s.Quick="Stop";s.QuickEnabled=true;}
   }else if(hasNotice){
    s.Kind=IslandActivity.Receipt;s.Title="BestClient update";s.Subtitle=notice;s.Accent="#A4CAD7";s.Metric="";s.Width=Math.Min(432,Math.Max(318,notice.Length*5.2+92));s.Height=50;s.Detail=notice;s.Context="Dismiss";
   }
   if(replaying&&s.Kind!=IslandActivity.Replay&&s.Kind!=IslandActivity.Saving){s.Secondary=(saving?"Saving":"REC")+" "+Duration(buffered);s.SecondaryColor="#FF9CA9";}
   if(clicking&&s.Kind!=IslandActivity.Macro){s.Secondary+=(Has(s.Secondary)?"  ·  ":"")+delivered.ToString("N0")+" clicks";if(!replaying)s.SecondaryColor="#C4B4FF";}
   if(Has(s.Secondary)){s.Width=Math.Min(500,Math.Max(s.Width+103,365));s.Height=Math.Max(s.Height,53);}
   if(hasNotice&&s.ActiveCount>0&&s.Kind!=IslandActivity.Receipt){s.Event=notice;s.Height+=21;s.Width=Math.Min(500,Math.Max(s.Width,notice.Length*5.1+45));}
   if(s.Kind==IslandActivity.Idle&&view==7&&section>=42){s.Title=titles10[section];s.Subtitle="Eclipse";s.Accent=Ice11;s.Detail=lines11.ElementAtOrDefault(section-42)??"Eclipse";s.Width=190;}
   if(!opt.CompactIsland&&(s.Kind==IslandActivity.Connected||s.Kind==IslandActivity.Idle))s.Width=s.Kind==IslandActivity.Idle?180:Math.Min(300,Math.Max(238,122+s.Title.Length*8.3));
   if(opt.CompactIsland&&s.Kind==IslandActivity.Connected)s.Width=Math.Min(276,Math.Max(174,114+s.Title.Length*8.2));
   if(opt.CompactIsland&&s.ActiveCount>0)s.Width=Math.Max(238,s.Width-(s.Kind==IslandActivity.Macro?10:18));
   // The ordinary ready, connected and receipt states expose the next
   // safe manual action directly; active Stop/Save semantics retain priority.
   if((s.Kind==IslandActivity.Idle||s.Kind==IslandActivity.Connected||s.Kind==IslandActivity.Receipt)&&AllowsIslandAction(0)){
    s.DirectPlace=place;s.Quick=place==null?"Find":"Hop";s.QuickEnabled=place==null?CanDirectFind():CanDirectManualHop();
    if(!Fluid)s.Width=Math.Min(500,Math.Max(208,s.Width+58));
   }
   return SizeFluid(SizeMechanical(s));
  }
  void Perform(int key){
   switch(key){
    case 0:if(place==null)DirectFindGame();else IslandHop();break;
    case 1:if(previous==null)Flash("No previous server");else Rewind();break;
    case 2:if(recorder==null)ShowMain(5);else SaveReplay();break;
    case 3:if(!clicking&&points.Count==0)ShowMain(4);else StartClicks();break;
    case 4:Emergency();break;
    case 5:if(live.accepted){PinServer(live.place,live.job);Flash("Server saved");}else Flash("Join a server first");break;
    case 6:if(live.accepted){Share();Flash(info.Text);}else Flash("Join a server first");break;
    case 7:Studio();break;
    case 8:Commands();break;
   }
   ReadIsland();
  }
  void BuildRail(){
   islandKeys.Clear();railHopLabel=null;var row=Row();
   string[] captions={"Hop","Back","Clip","Clicks","Stop","Save ID","Share","Studio","Find"};
   foreach(int k in visibleActions){
    int id=k;
    string color=id==0?"#06231D":id==4?"#FF9B9F":"#E2E9E8";
    var icon=Pict(id,color);icon.LayoutTransform=new ScaleTransform(.79,.79);icon.HorizontalAlignment=HorizontalAlignment.Center;
    var text=Label(captions[id],10.5,color,false);text.HorizontalAlignment=HorizontalAlignment.Center;if(id==0)railHopLabel=text;
    var b=Round(Col(icon,Gap(text,0,2)),actionNames[id],56,id==0?Tone:id==4?"#2A171B":"#101315",()=>Perform(id));
    b.Height=47;islandKeys[id]=b;row.Children.Add(Gap(b,row.Children.Count>0?3:0));
   }
   row.HorizontalAlignment=HorizontalAlignment.Center;islandActionList=row;fluidNormalRail=row;fluidWrapRail=null;fluidActionEntries=null;fluidRailColumns=Math.Max(1,visibleActions.Count);fluidRailRows=1;
   islandActionWidth=Math.Max(0,visibleActions.Count*59-3);row.Width=islandActionWidth;
   var lane=new Canvas();lane.Children.Add(row);rail.Child=lane;
  }
  void ToggleIslandTray(){
   if(warning!=null||!expanded)return;
   // The two pages share a surface, not input. Never dispatch into a page that is leaving.
   restoreDrawerFocus=moreButton.IsKeyboardFocused||trayBack.IsKeyboardFocused||
    islandKeys.Values.Any(b=>b.IsKeyboardFocused);
   islandTray=!islandTray;
   if(DirectQuick(activity.Quick)){islandActionEpoch++;if(quickButton.IsMouseCaptured)quickButton.ReleaseMouseCapture();}
   moreLabel.Text="More";
   Morph(true,true);
  }
  FrameworkElement contextRow;
  FrameworkElement OpenFace(){
   visibleActions.Clear();
   foreach(int k in railOrder)if(AllowsIslandAction(k))visibleActions.Add(k);
   rail=Box(Ghost,0,null);rail.Height=47;BuildRail();
   contextLabel=Label("",12,"#EAF1F5",true);
   contextLine=Label("",10.5,"#9DAEB9");contextLine.TextTrimming=TextTrimming.CharacterEllipsis;
   contextButtonLabel=Label("Servers",11,"#D9E7E5",true);
   contextButton=Round(contextButtonLabel,"Open contextual details",76,"#1C2426",()=>{IslandContextAction();ReadIsland();});contextButton.Height=30;contextButton.PreviewMouseLeftButtonDown+=delegate{contextGesture=true;contextGestureEpoch=islandActionEpoch;};contextButton.PreviewKeyDown+=delegate(object x,KeyEventArgs e){if((e.Key==Key.Space||e.Key==Key.Enter)&&!e.IsRepeat){contextGesture=true;contextGestureEpoch=islandActionEpoch;}};
   moreLabel=Label("More",11,"#D0DCDA",true);
   moreButton=Round(moreLabel,"All island shortcuts",62,"#20262A",ToggleIslandTray);moreButton.Height=30;
   lockHint=Label("Pin",11,"#CAD2D2",true);
   islandPin=Round(lockHint,"Pin or unpin island",45,"#1C2225",()=>LockBar(!lockedOpen));islandPin.Height=27;
   contextCopy=Col(contextLabel,Gap(contextLine,0,2));contextCopy.Margin=new Thickness(4,0,0,0);
   contextControls=Row(Gap(contextButton,7),Gap(moreButton,5),Gap(islandPin,5));
   contextCopy.RenderTransform=revealCopy=new TranslateTransform();
   contextControls.RenderTransform=revealActions=new TranslateTransform();
   var rows=fluidContextGrid=GridOf(true,new double[]{-1,0},contextCopy,contextControls);
   var line=islandDivider=Box("#425563",0,null);line.Height=1;line.Margin=new Thickness(0,0,0,6);
   line.RenderTransformOrigin=new Point(0,.5);line.RenderTransform=revealDivider=new ScaleTransform(1,1);
   contextRow=Col(line,rows);
   var back=Round(Label("‹ Context",11,"#D7E4E2",true),"Return to activity",90,"#20262A",ToggleIslandTray);back.Height=22;
   shortcutTitle=Label("SHORTCUTS",10,"#A7B7B6",true);var trayTop=GridOf(true,new double[]{-1,0},shortcutTitle,back);trayTop.Height=23;
   trayPanel=Col(trayTop,Gap(rail,0,2));trayBack=back;
   // Fixed registration keeps the compact status strip in place. The incoming page is
   // laid out in its final shape rather than stretching text/buttons with the surface.
   var contextFrame=fluidContextFrame=new Border{Child=contextRow,Height=42,VerticalAlignment=VerticalAlignment.Top};
   var trayFrame=fluidTrayFrame=new Border{Child=trayPanel,Height=75,VerticalAlignment=VerticalAlignment.Top};
   contextRow.RenderTransform=contextShift=new TranslateTransform();trayPanel.RenderTransform=drawerShift=new TranslateTransform();
   var pages=new Grid{ClipToBounds=true};pages.Children.Add(contextFrame);pages.Children.Add(trayFrame);
   islandContextual=Box(Ghost,0,pages);return islandContextual;
  }
  void IslandContextAction(){
   bool stale=contextGesture&&contextGestureEpoch!=islandActionEpoch;contextGesture=false;if(stale||warning!=null)return;
   switch(activity.Kind){
    case IslandActivity.Receipt:notice=null;break;
    case IslandActivity.Hop:
     if(routeOn95){PauseRoute95();break;}
     if(activity.Context=="Stay"&&run.On&&live.accepted){Stay();break;}
     ShowMain(0);break;
    case IslandActivity.Replay:case IslandActivity.Saving:ShowMain(5);break;
    case IslandActivity.Macro:ShowMain(4);break;
    default:ShowMain(0);break;
   }
  }
  void IslandHop(){
   if(closing||Locked||retrying||warning!=null)return;
   if(!run.On&&!CanDirectManualHop()){Flash(DirectHopHint());return;}
   if(!lockedOpen&&!keyboardIsland)Morph(false);
   MainHopAction();
  }
  void IslandQuickAction(){
   bool stale=quickGesture&&quickGestureEpoch!=islandActionEpoch;quickGesture=false;if(stale||warning!=null||!activity.QuickEnabled)return;
   if(activity.Quick=="Hop"){if(HeaderQuickAllowed(activity.Quick)&&activity.DirectPlace==place)IslandHop();ReadIsland();return;}
   if(activity.Quick=="Find"){if(HeaderQuickAllowed(activity.Quick))DirectFindGame();ReadIsland();return;}
   switch(activity.Kind){
    case IslandActivity.Joining:case IslandActivity.Hop:if(routeOn95){if(Locked)Emergency();else PauseRoute95();}else if(run.On)StopButton();break;
    case IslandActivity.Macro:if(clicking)EndClicks("Clicks stopped.");break;
    case IslandActivity.Replay:if(recorder!=null&&buffered>0&&replay.Phase==ReplayPhase.Ready)SaveReplay();break;
   }
   ReadIsland();
  }
  FrameworkElement AdaptiveHeader(){
   capsule=Label("",13.5,"#F2F7FC",true);capsule.TextTrimming=TextTrimming.CharacterEllipsis;
   subtitleLabel=Label("",10.7,"#A8B9C4");subtitleLabel.TextTrimming=TextTrimming.CharacterEllipsis;
   var text=Col(capsule,Gap(subtitleLabel,0,1));text.VerticalAlignment=VerticalAlignment.Center;
   compactMark=(Border)Album(26);activeMark=new IslandMarkV4();
   var art=islandMarkLayer=new Grid();compactMark.HorizontalAlignment=HorizontalAlignment.Center;compactMark.VerticalAlignment=VerticalAlignment.Center;art.Children.Add(compactMark);art.Children.Add(activeMark);headerMark=Box(Ghost,0,art);
   headerMark.Width=29;headerMark.VerticalAlignment=VerticalAlignment.Center;
   headerMark.RenderTransformOrigin=new Point(.5,.5);headerMark.RenderTransform=new ScaleTransform(1,1);
   valueLabel=Label("",16,"#F6FAFF",true);valueLabel.FontWeight=FontWeights.SemiBold;valueLabel.TextAlignment=TextAlignment.Right;
   secondaryLabel=Label("",10.5,"#DCE5E4",true);secondaryPill=Box("#22282A",9,secondaryLabel,5);
   quickLabel=Label("",11,"#F1F6F5",true);quickButton=Round(quickLabel,"Context action",53,"#23292B",IslandQuickAction);quickButton.Height=28;ToolTipService.SetShowOnDisabled(quickButton,true);quickButton.PreviewMouseLeftButtonDown+=delegate{quickGesture=true;quickGestureEpoch=islandActionEpoch;};quickButton.PreviewKeyDown+=delegate(object sender,KeyEventArgs e){if((e.Key==Key.Space||e.Key==Key.Enter)&&!e.IsRepeat){quickGesture=true;quickGestureEpoch=islandActionEpoch;}};
   // The live action stays on the same right edge as the dock grows.
   metricPlate=Box("#090F16",3,valueLabel,0,"#293C48");metricPlate.Padding=new Thickness(4,1,4,1);
   var right=Row(Gap(metricPlate,5,0,5),Gap(quickButton,5));
   return GridOf(true,new double[]{0,-1,0},headerMark,Gap(text,7,0,6),right);
  }
  void UpdateIslandState(bool force=false){
   if(compactFace==null||pill==null)return;
   var next=GetIslandState();NoteFluidMetric(next,force);
   bool change=force||next.Kind!=activity.Kind;
   bool layout=change||next.Width!=activity.Width||next.Height!=activity.Height||next.Quick!=activity.Quick||Has(next.Secondary)!=Has(activity.Secondary);if(Fluid&&(!islandTray||!expanded)&&Math.Abs(springSatellite.Target-FluidSplitFor(next))>.1)layout=true;
   bool actionChanged=change||next.Quick!=activity.Quick||next.Context!=activity.Context||next.DirectPlace!=activity.DirectPlace||(DirectQuick(next.Quick)&&next.QuickEnabled!=activity.QuickEnabled);
   if(actionChanged){islandActionEpoch++;if(quickButton.IsMouseCaptured)quickButton.ReleaseMouseCapture();if(contextButton.IsMouseCaptured)contextButton.ReleaseMouseCapture();}
   activity=next;islandActivity=next.Kind;compactWidth=next.Width;compactHeight=next.Height;if(FluidBounded)ConfigureFluidBounds();
   bool idle=next.Kind==IslandActivity.Idle||next.Kind==IslandActivity.Connected;
   bool portrait=next.Kind==IslandActivity.Idle&&islandStyleId=="Machined";
   compactMark.Visibility=portrait?Visibility.Visible:Visibility.Collapsed;
   activeMark.Visibility=portrait?Visibility.Collapsed:Visibility.Visible;
   activeMark.Width=Fluid?(next.Kind==IslandActivity.Replay||next.Kind==IslandActivity.Saving?58:next.Kind==IslandActivity.Idle||next.Kind==IslandActivity.Connected?33:39):(next.Kind==IslandActivity.Replay||next.Kind==IslandActivity.Saving?67:next.Kind==IslandActivity.Connected?34:43);activeMark.Height=Fluid?28:30;
   headerMark.Width=portrait?26:activeMark.Width;
   activeMark.Update(next.Kind,next.Progress,next.Accent);
   capsule.Text=next.Title;subtitleLabel.Text=next.Subtitle;subtitleLabel.Visibility=idle?Visibility.Collapsed:Visibility.Visible;
   valueLabel.Text=next.Metric;valueLabel.Foreground=B(ActivityInk(next.Kind,next.Accent,true));
   metricPlate.Visibility=Has(next.Metric)?Visibility.Visible:Visibility.Collapsed;
   metricPlate.Padding=idle?new Thickness(0):new Thickness(4,1,4,1);
   ApplyMeterSkin(idle);
   
   valueLabel.FontSize=idle||next.Kind==IslandActivity.Joining?11:Fluid?17:islandStyleId=="Porcelain"?16:islandStyleId=="Orbital"?17:islandStyleId=="Prism"?15.5:16;
   quickLabel.Text=next.Quick;quickButton.Visibility=Has(next.Quick)&&HeaderQuickAllowed(next.Quick)?Visibility.Visible:Visibility.Collapsed;
   MechanicalQuick(next.Quick=="Stop");SetMechanicalReadout(next);if(Fluid)quickButton.Height=27;
   quickLabel.Foreground=B(DirectQuick(next.Quick)?"#06231D":ActivityInk(next.Kind,next.Accent,false));
   string action=next.Quick=="Hop"?"Hop to the next unseen server":next.Quick=="Find"?"Select a Roblox game":next.Kind==IslandActivity.Replay||next.Kind==IslandActivity.Saving?"Save the buffered replay":next.Kind==IslandActivity.Macro?"Stop the input sequence":"Stop auto hop";
   quickButton.ToolTip=next.Quick=="Hop"?DirectHopHint():action;System.Windows.Automation.AutomationProperties.SetName(quickButton,action);
   if(railHopLabel!=null){railHopLabel.Text=place==null?"Find":"Hop";var railHop=islandKeys[0];string railAction=place==null?"Select a Roblox game":"Hop to the next unseen server";System.Windows.Automation.AutomationProperties.SetName(railHop,railAction);railHop.ToolTip=place==null?railAction:DirectHopHint();ToolTipService.SetShowOnDisabled(railHop,true);}
   if(actionChanged){var repaint=quickButton.Tag as Action<bool>;if(repaint!=null)repaint(quickButton.IsPressed);}
   secondaryLabel.Text=next.Secondary;secondaryLabel.Foreground=B(next.SecondaryColor);
   secondaryPill.Visibility=Visibility.Collapsed;satelliteReplay.Text=recorder!=null&&next.Kind!=IslandActivity.Replay&&next.Kind!=IslandActivity.Saving?(replay.Phase==ReplayPhase.Saving?"SAVING":"REC  "+Duration(buffered)):"";satelliteClicks.Text=clicking&&next.Kind!=IslandActivity.Macro?delivered.ToString("N0")+" clicks":"";satelliteReplay.Visibility=Has(satelliteReplay.Text)?Visibility.Visible:Visibility.Collapsed;satelliteClicks.Visibility=Has(satelliteClicks.Text)?Visibility.Visible:Visibility.Collapsed;RefreshInlineData();
   eventLabel.Text=next.Event??"";eventLabel.ToolTip=next.Event;
   contextLabel.Text=next.Detail;contextLabel.ToolTip=next.Detail;
   contextLine.Text=next.Kind==IslandActivity.Receipt?"Message received":next.ActiveCount>1?"Other activities continue":next.Kind==IslandActivity.Hop?"Timer keeps running":next.Kind==IslandActivity.Replay||next.Kind==IslandActivity.Saving?"Replay buffer":"BestClient";
   contextButtonLabel.Text=next.Context;System.Windows.Automation.AutomationProperties.SetName(contextButton,next.Context);
   if(change&&!force&&Animate&&!opt.InstantBar){signalImpulse=1;StartIslandClock();}
   if(layout||force)Morph(expanded,true);else{
    // A real data refresh need not wake the frame clock or rebuild the view.
    bool quickReady=next.QuickEnabled&&HeaderQuickAllowed(next.Quick)&&quickButton.Visibility==Visibility.Visible;
    if(quickButton.IsEnabled!=quickReady&&springWidth.Rest&&springHeight.Rest){quickButton.IsEnabled=quickReady;quickButton.Opacity=next.QuickEnabled?1:.48;}
   }
  }
  // Three measured channels share one transient clock. The closed form is
  // independent of refresh rate and preserves both position and velocity on retarget.
  struct IslandSpring {
   public double Value,Velocity,Target;
   public void Snap(double x){Value=Target=x;Velocity=0;}
   public void Step(double dt,double omega,double eps){
    if(Value==Target&&Velocity==0)return;
    if(dt>.6){Snap(Target);return;}
    double x=Value-Target,v=Velocity,c=v+omega*x,e=Math.Exp(-omega*dt);
    Value=Target+(x+c*dt)*e;Velocity=(v-omega*c*dt)*e;
    if(Math.Abs(Value-Target)<eps&&Math.Abs(Velocity)<eps*omega)Snap(Target);
   }
   public void LiquidStep(double dt,double omega,double damping,double eps){
    if(Value==Target&&Velocity==0)return;
    if(dt>.6){Snap(Target);return;}
    double x=Value-Target,v=Velocity,alpha=omega*damping,f=omega*Math.Sqrt(Math.Max(.001,1-damping*damping));
    double s=Math.Sin(f*dt),c=Math.Cos(f*dt),e=Math.Exp(-alpha*dt),b=(v+alpha*x)/f;
    Value=Target+e*(x*c+b*s);
    Velocity=e*((-alpha*x+b*f)*c+(-alpha*b-x*f)*s);
    if(Math.Abs(Value-Target)<eps&&Math.Abs(Velocity)<eps*omega)Snap(Target);
   }
   public bool Rest{get{return Value==Target&&Velocity==0;}}
  }
  IslandSpring springWidth,springHeight,springFace,springSatellite,springDrawer;
  readonly System.Diagnostics.Stopwatch islandWatch=new System.Diagnostics.Stopwatch();
  RectangleGeometry islandMask;
  bool islandTicking,islandHooked,focusOnReveal,keyboardIsland;
  double signalImpulse;
  static double Unit(double value){return Math.Max(0,Math.Min(1,value));}
  static double Scurve(double value){double x=Unit(value);return x*x*(3-2*x);}
  void StopIslandClock(){
   if(islandHooked){CompositionTarget.Rendering-=IslandRendering;islandHooked=false;}
   islandTicking=false;islandWatch.Reset();
  }
  void StartIslandClock(){
   if(islandTicking)return;
   islandTicking=true;islandWatch.Restart();
   if(!preview){CompositionTarget.Rendering+=IslandRendering;islandHooked=true;}
  }
  void IslandRendering(object sender,EventArgs e){
   double dt=islandWatch.Elapsed.TotalSeconds;islandWatch.Restart();
   StepIsland(dt);
  }
  void StepIsland(double seconds){
   if(pill==null){StopIslandClock();return;}
   if(double.IsNaN(seconds)||double.IsInfinity(seconds)||seconds<=0)return;
   // The silhouette leads, the lower lip follows, then ink appears. This is reserved
   // for opening/closing: a real activity change keeps V2's original compact timing.
   bool reveal=warning==null&&(!springFace.Rest||!springDrawer.Rest);
   if(Fluid&&warning==null){
    // Retarget in place, retaining velocity; short overshoot is limited by the
    // real window/hit geometry. The case leads, content settles after it.
    springWidth.LiquidStep(seconds,expanded?38:43,.78,.045);
    springHeight.LiquidStep(seconds,expanded?33:41,.81,.035);
    springFace.LiquidStep(seconds,expanded?32:44,.84,.0005);
    springDrawer.LiquidStep(seconds,40,.84,.0005);
    springSatellite.LiquidStep(seconds,37,.76,.045);
   }else{
    springWidth.Step(seconds,reveal?(expanded?37:48):(expanded?50:52),.045);
    springHeight.Step(seconds,reveal?(expanded?27:40):(expanded?48:51),.035);
    double faceRate=warning!=null?48:expanded?28:40;
    if(warning==null&&islandStyleId!="Machined")faceRate*=islandStyleId=="Porcelain"?1.20:islandStyleId=="Prism"?1.09:.95;
    springFace.Step(seconds,faceRate,.0005);
    springDrawer.Step(seconds,32,.0005);springSatellite.Step(seconds,46,.045);
   }
   if(signalImpulse>0){signalImpulse*=Math.Exp(-(Fluid?17:19)*seconds);if(signalImpulse<.012)signalImpulse=0;}
   if(fluidValueImpulse>0){fluidValueImpulse*=Math.Exp(-24*seconds);if(fluidValueImpulse<.012)fluidValueImpulse=0;}
   if(Complication&&mechanicalMovement!=null&&mechanicalMovement.IsMoving)mechanicalMovement.Step(seconds);
   ApplyIslandFrame();
   if(springWidth.Rest&&springHeight.Rest&&springFace.Rest&&springDrawer.Rest&&springSatellite.Rest&&signalImpulse==0&&(!Fluid||fluidValueImpulse==0)&&(!Complication||mechanicalMovement==null||!mechanicalMovement.IsMoving))StopIslandClock();
  }
  void ApplyIslandFrame(){
   if(pill==null)return;
   double maxW=FluidLimitWidth,maxH=FluidLimitHeight;double w=Math.Max(Math.Min(126,maxW),Math.Min(maxW,springWidth.Value)),h=Math.Max(Math.Min(36,maxH),Math.Min(maxH,springHeight.Value)),p=Unit(springFace.Value),radius=h<48?h*.5:24;
   if(pill.Width!=w||pill.Height!=h||islandMask.Rect.IsEmpty||islandMask.Rect.Width==0){
    pill.Width=w;pill.Height=h;pill.CornerRadius=new CornerRadius(radius);
    islandMask.Rect=new Rect(0,0,w,h);islandMask.RadiusX=0;islandMask.RadiusY=0;
   }
   FluidEdgeForFrame(w,h);double inline=FluidInlineHeight(activity);double split=Math.Max(0,Math.Min(Fluid?166:111,springSatellite.Value));double mainW=Math.Max(Math.Min(126,w),w-split);mainSurface.Width=mainW;mainSurface.Height=h;mainMask.Rect=new Rect(0,0,mainW,h);mainMask.RadiusX=mainMask.RadiusY=0;double gap=Fluid?8:6,satWidth=Math.Max(0,split-gap);satelliteSurface.Width=satWidth;double satelliteBounds=Math.Min(h,(Has(activity.Event)?compactHeight-21:compactHeight)-inline);double satH=Math.Max(1,Math.Min(satelliteBounds-4,Has(satelliteReplay.Text)&&Has(satelliteClicks.Text)?44:34));satelliteSurface.Height=satH;satelliteSurface.CornerRadius=new CornerRadius(0);Canvas.SetLeft(satelliteSurface,mainW+gap);double satY=EdgePodY(Math.Max(0,(satelliteBounds-satH)*.5),h,satH);Canvas.SetTop(satelliteSurface,satY);satelliteSurface.Opacity=Fluid?1:Scurve((satWidth-65)/30);satelliteSurface.Visibility=satWidth>2?Visibility.Visible:Visibility.Collapsed;double blend=warning==null?0:FluidBounded?Scurve((Math.Min(mainW,Math.Min(476,FluidLimitWidth))-(Math.Min(476,FluidLimitWidth)-36))/33):Scurve((Math.Min(mainW,476)-440)/33);
   string edgeAccent=warning!=null?"#FFB84C":activity.Kind==IslandActivity.Idle?"#819CA8":activity.Accent??"#819CA8";
   islandHull.Update(activity.Kind,warning!=null,edgeAccent,p,compactHeight,signalImpulse);
   satelliteHull.Update(activity.Kind,false,Has(satelliteReplay.Text)?"#FF9CA9":"#C4B4FF",0,0,0);EdgeShells(split,satWidth,satY,satH,h);ApplyMechanicalFrame(p,split);
   compactFace.Opacity=1-blend;
   compactFace.Width=Math.Max(102,mainW-24);
   double baseHeight=(Has(activity.Event)?compactHeight-21:compactHeight)-inline;
   compactFace.Height=baseHeight-2;
   Canvas.SetLeft(compactFace,11);Canvas.SetTop(compactFace,0);EdgeInline(mainW,baseHeight,inline,split);
   bool quickFits=Has(activity.Quick)&&HeaderQuickAllowed(activity.Quick)&&mainW>=(DirectQuick(activity.Quick)?(FluidBounded?(Has(activity.Metric)?182:154):196):(FluidBounded?205:240));
   quickButton.Visibility=quickFits?Visibility.Visible:Visibility.Collapsed;
   
   secondaryPill.Visibility=Visibility.Collapsed;
   bool stable=warning==null&&(activity.Quick=="Hop"||Math.Abs(w-springWidth.Target)<8&&Math.Abs(h-springHeight.Target)<4&&Math.Abs(springSatellite.Value-springSatellite.Target)<6);
   if(quickButton.IsEnabled!=(activity.QuickEnabled&&stable&&quickFits))quickButton.IsEnabled=activity.QuickEnabled&&stable&&quickFits;quickButton.Opacity=activity.QuickEnabled?1:.48;
   compactFace.IsHitTestVisible=warning==null;
   eventBand.Width=Math.Max(102,mainW-24);Canvas.SetLeft(eventBand,11);Canvas.SetTop(eventBand,baseHeight+inline-2);
   eventBand.Opacity=Has(activity.Event)&&warning==null?Scurve((h-baseHeight-inline)/19):0;
   // Narrow context beneath the live strip; the generic shortcuts are deliberately a second layer.
   double drawer=Unit(springDrawer.Value);
   islandBody.Width=Math.Max(114,mainW-24);islandBody.Height=warning==null?(FluidBounded?FluidContextHeight+(FluidTrayHeight-FluidContextHeight)*drawer:42+33*drawer):FluidWarningHeight();
   normalBody.Width=Math.Max(114,mainW-24);
   Canvas.SetLeft(islandBody,warning==null?11:11);Canvas.SetTop(islandBody,warning==null?compactHeight-1:0);
   double room=Unit((h-compactHeight-3)/(FluidBounded?Math.Max(34,FluidContextHeight+(FluidTrayHeight-FluidContextHeight)*drawer-8):34+31*drawer));
   islandBody.Opacity=warning!=null?blend:Scurve(room/.74)*Scurve((p-.10)/.52);
   double copy=Scurve((p-.18)/.59),controls=Scurve((p-.40)/.53);
   revealDivider.ScaleX=Scurve((p-.06)/.65);
   revealCopy.Y=-(islandStyleId=="Orbital"?3:islandStyleId=="Porcelain"?4:7)*(1-copy);revealActions.Y=(islandStyleId=="Orbital"?3:islandStyleId=="Prism"?8:5)*(1-controls);
   contextCopy.Opacity=copy;contextControls.Opacity=controls;
   double oldPage=1-Scurve(drawer/.48),newPage=Scurve((drawer-.32)/.62);
   contextRow.Visibility=oldPage>0?Visibility.Visible:Visibility.Hidden;
   trayPanel.Visibility=newPage>0?Visibility.Visible:Visibility.Hidden;
   contextRow.Opacity=oldPage;trayPanel.Opacity=newPage;
   contextShift.X=-8*(1-oldPage);drawerShift.X=10*(1-newPage);
   bool ready=expanded&&p>.92&&Math.Abs(w-springWidth.Target)<12&&Math.Abs(h-springHeight.Target)<4;
   bool contextReady=ready&&warning==null&&!islandTray&&drawer<.08;
   bool drawerReady=ready&&warning==null&&islandTray&&drawer>.94;
   contextRow.IsEnabled=contextRow.IsHitTestVisible=contextReady;
   trayPanel.IsEnabled=trayPanel.IsHitTestVisible=drawerReady;
   if(restoreDrawerFocus&&keyboardIsland&&island.IsActive&&(contextReady||drawerReady)){restoreDrawerFocus=false;(islandTray?trayBack:moreButton).Focus();}
   if(islandBody.IsHitTestVisible!=ready)islandBody.IsHitTestVisible=ready;
   if(islandBody.IsEnabled!=ready)islandBody.IsEnabled=ready;
   if(islandTray&&rail!=null&&islandActionList!=null){
    double available=w-24,rowLeft=(available-islandActionWidth)*.5;Canvas.SetLeft(islandActionList,rowLeft);
    for(int i=0;i<visibleActions.Count;i++){double x=rowLeft+i*59,clearance=Math.Min(x,available-x-56);islandKeys[visibleActions[i]].Opacity=Scurve((clearance+5)/5);}
   }
   if(headerMark!=null){var mark=headerMark.RenderTransform as ScaleTransform;if(mark!=null){double response=islandStyleId=="Machined"?.08:islandStyleId=="Orbital"?.05:islandStyleId=="Porcelain"?.018:.025;mark.ScaleX=1+response*signalImpulse;mark.ScaleY=1+(islandStyleId=="Prism"?-.08:response)*signalImpulse;}}
   ApplyFluidPresentation(w,h,p,drawer,mainW,satWidth,gap,satY,satH,room);
   Avoid9(w,h);
   if(ready&&focusOnReveal&&keyboardIsland&&island.IsActive){focusOnReveal=false;var first=warning!=null?snooze:islandTray?islandKeys.Values.FirstOrDefault():quickButton.IsEnabled&&quickFits?quickButton:contextButton;if(first!=null)first.Focus();}
   if(!expanded&&islandTray&&p<.001&&warning==null){islandTray=false;restoreDrawerFocus=false;}
  }
  void Morph(bool open,bool force=false){
   if(pill==null||(warning!=null&&!force)||(expanded==open&&!force))return;
   expanded=open;
   double satellite=Has(activity.Secondary)&&warning==null&&(!islandTray||!open)?(Fluid?FluidSplitFor(activity):109):0;openWidth=islandTray?Math.Max(354,visibleActions.Count*59+21):Fluid?FluidOpenWidth(satellite):Math.Max(400+satellite,compactWidth);springSatellite.Target=satellite;
   openHeight=compactHeight+(Fluid?FluidOpenExtra(islandTray):islandTray?82:49);
   double w=open?(warning==null?openWidth:476):compactWidth,h=open?(warning==null?openHeight:FluidWarningHeight()):compactHeight;if(FluidBounded){w=Math.Min(w,FluidLimitWidth);h=Math.Min(h,FluidLimitHeight);}
   springWidth.Target=w;springHeight.Target=h;springFace.Target=open?1:0;springDrawer.Target=open&&islandTray&&warning==null?1:0;
   if(!Animate||opt.InstantBar){
    springWidth.Snap(w);springHeight.Snap(h);springFace.Snap(open?1:0);springDrawer.Snap(springDrawer.Target);springSatellite.Snap(satellite);signalImpulse=0;fluidValueImpulse=0;ApplyIslandFrame();StopIslandClock();return;
   }
   ApplyIslandFrame();
   if(!springWidth.Rest||!springHeight.Rest||!springFace.Rest||!springDrawer.Rest||!springSatellite.Rest||signalImpulse>0)StartIslandClock();
  }
  void SetIslandKeyboard(bool enable){
   keyboardIsland=enable;
   const int NoActivate=0x08000000;
   var hwnd=new WindowInteropHelper(island).Handle;
   if(hwnd!=IntPtr.Zero){
    int style=ExStyle(hwnd,-20);
    SetStyleBits(hwnd,-20,enable?style&~NoActivate:style|NoActivate);
   }
   foreach(var btn in islandKeys.Values)btn.Focusable=enable;
   foreach(var btn in new[]{quickButton,contextButton,moreButton,islandPin,trayBack,snooze,stayButton})
    if(btn!=null)btn.Focusable=enable;
  }
  void ManageIslandKeys(object sender,KeyEventArgs e){
   if(island==null||through)return;
   if(e.Key==Key.I&&Keyboard.Modifiers==(ModifierKeys.Control|ModifierKeys.Alt)&&island.IsVisible){
    SetIslandKeyboard(true);focusOnReveal=true;if(!island.Activate()){SetIslandKeyboard(false);focusOnReveal=false;return;}Morph(true,true);e.Handled=true;
   }else if(sender==island&&e.Key==Key.Escape&&warning==null){
    SetIslandKeyboard(false);focusOnReveal=false;LockBar(false);if(IsVisible)Activate();e.Handled=true;
   }
  }
  void Island(bool temporary=false){
   bool restore=warning!=null,keepPinned=lockedOpen&&opt.Island;
   StopIslandClock();signalImpulse=0;focusOnReveal=keyboardIsland=islandTray=restoreDrawerFocus=false;activity=new IslandState();compactWidth=SmallWidth;compactHeight=42;
   if(island!=null)island.Close();
   island=null;pill=null;expanded=false;lockedOpen=false;ClearMechanicalVisuals();DropFluid();DropFluidEdge();
   if((!opt.Island&&!temporary&&!restore)||closing)return;
   double scale=Math.Max(.75,Math.Min(1.25,opt.Zoom/100.0));
   var w=island=new Window{Title="BestClient Island",WindowStyle=WindowStyle.None,AllowsTransparency=true,Background=Brushes.Transparent,ResizeMode=ResizeMode.NoResize,Topmost=true,ShowActivated=false,ShowInTaskbar=false,Width=576*scale,Height=(Tall+14)*scale,Opacity=Math.Max(.7,Math.Min(1,opt.Alpha/100.0))};
   var work=SystemParameters.WorkArea;
   double center=opt.Center==0?work.Left+work.Width/2:opt.Center;
   w.Left=center-w.Width/2;w.Top=opt.Top==0?work.Top+9:opt.Top;
   Action clamp=delegate{
    double x=w.Left+w.Width/2,y=w.Top+20*scale;
    var device=PresentationSource.FromVisual(w);
    if(device==null)return;
    var pt=device.CompositionTarget.TransformToDevice.Transform(new Point(x,y));
    var area=System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point((int)pt.X,(int)pt.Y)).WorkingArea;
    var bounds=Rect.Transform(new Rect(area.X,area.Y,area.Width,area.Height),device.CompositionTarget.TransformFromDevice);
    w.Left=Math.Max(bounds.Left,Math.Min(w.Left,bounds.Right-w.Width));
    w.Top=Math.Max(bounds.Top,Math.Min(w.Top,bounds.Bottom-w.Height));
   };
   w.SourceInitialized+=delegate{
    SetIslandKeyboard(false);
    if(Fluid){StartFluidBounds(scale);if(FluidBounded)UpdateIslandState(true);else clamp();}else clamp();ApplyThrough();
    var source=(HwndSource)PresentationSource.FromVisual(w);
    if(source!=null)source.AddHook(delegate(IntPtr h,int msg,IntPtr wp,IntPtr lp,ref bool handled){
     if(msg==0x21){handled=true;return new IntPtr(3);}if(msg==0x02E0||msg==0x007E||msg==0x001A)QueueFluidDisplayRefresh();return IntPtr.Zero;
    });
   };
   compactFace=Box(Ghost,0,AdaptiveHeader());
   normalBody=OpenFace();islandBody=Box(Ghost,0,normalBody);
   eventLabel=Label("",10.4,"#ADD1D8");eventLabel.Margin=new Thickness(9,1,7,0);
   eventBand=Box("#1A2A36",3,eventLabel,0,"#3B5664");eventBand.Height=19;eventBand.IsHitTestVisible=false;
   var canvas=new Canvas();canvas.Children.Add(compactFace);canvas.Children.Add(eventBand);canvas.Children.Add(islandBody);BuildFluidInline(canvas);
   islandHull=new IslandHull();var mainLayer=islandMainLayer=new Grid();mainLayer.Children.Add(islandHull);mainLayer.Children.Add(canvas);
   mainSurface=Box(Ghost,0,mainLayer);mainSurface.Background=Brushes.Transparent;mainSurface.Clip=mainMask=new RectangleGeometry();
   satelliteReplay=Label("",10.2,"#FF9CA9",true);satelliteClicks=Label("",10.2,"#C4B4FF",true);
   satelliteReplay.HorizontalAlignment=satelliteClicks.HorizontalAlignment=HorizontalAlignment.Center;
   var satellites=fluidSatelliteLabels=Col(satelliteReplay,Gap(satelliteClicks,0,2));satellites.Margin=new Thickness(4,0,4,0);
   satelliteHull=new IslandHull(true);var side=islandSideLayer=new Grid();side.Children.Add(satelliteHull);side.Children.Add(satellites);
   satelliteSurface=Box(Ghost,0,side);satelliteSurface.IsHitTestVisible=false;
   var surfaces=new Canvas();fluidSurfaceLayer=surfaces;surfaces.Children.Add(mainSurface);surfaces.Children.Add(satelliteSurface);pill=new Border{Child=surfaces};pill.Width=SmallWidth;pill.Height=42;
   pill.VerticalAlignment=VerticalAlignment.Top;pill.HorizontalAlignment=HorizontalAlignment.Center;
   pill.Margin=new Thickness(0,4,0,0);pill.Clip=islandMask=new RectangleGeometry();
   islandHull.SetSkin(islandStyleId);satelliteHull.SetSkin(islandStyleId);activeMark.SetSkin(islandStyleId);EnsureMechanicalVisuals();SetupFluid();ApplyIslandInks();
   springWidth.Snap(SmallWidth);springHeight.Snap(42);springFace.Snap(0);springDrawer.Snap(0);springSatellite.Snap(0);UpdateIslandState(true);
   var host=islandHostGrid=new Grid{Width=576,Height=Tall+14,LayoutTransform=new ScaleTransform(scale,scale)};
   host.Children.Add(pill);w.Content=host;StartFluidBounds(scale);if(FluidBounded)UpdateIslandState(true);
   var leave=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(130)};
   bool pressed=false;Point start=new Point();
   leave.Tick+=delegate{leave.Stop();if(w==island&&!pressed&&!lockedOpen&&!keyboardIsland&&!pill.IsMouseOver)Morph(false);};
   pill.MouseEnter+=delegate{leave.Stop();if(!pressed&&!expanded&&!opt.HoldOnly){Morph(true);}};
   pill.MouseLeave+=delegate{leave.Start();};
   pill.MouseLeftButtonDown+=delegate(object o,MouseButtonEventArgs e){
    if(e.ClickCount==2&&warning==null&&pending==null&&!armed&&!retrying){LockBar(false);ShowMain(0);e.Handled=true;return;}
    pressed=true;start=e.GetPosition(w);if(Fluid)BeginFluidDrag(e.GetPosition(pill));pill.CaptureMouse();
    if(!expanded&&warning==null)Morph(true);
    e.Handled=true;
   };
   pill.MouseMove+=delegate(object o,MouseEventArgs e){
    if(!pressed||e.LeftButton!=MouseButtonState.Pressed)return;
    if(Fluid){
     if(!fluidDragging&&(e.GetPosition(w)-start).Length<5)return;
     MoveFluidDrag(pill.PointToScreen(e.GetPosition(pill)));e.Handled=true;return;
    }
    if((e.GetPosition(w)-start).Length<5)return;
    pressed=false;pill.ReleaseMouseCapture();
    try{w.DragMove();clamp();opt.Center=w.Left+w.Width/2;opt.Top=w.Top;Save();}catch(InvalidOperationException){}
   };
   pill.LostMouseCapture+=delegate{pressed=false;if(fluidDragging)FinishFluidDrag();};
   pill.MouseLeftButtonUp+=delegate{
    if(!pressed)return;pressed=false;if(Fluid&&fluidDragging){FinishFluidDrag();pill.ReleaseMouseCapture();if(!lockedOpen&&!pill.IsMouseOver)leave.Start();return;}pill.ReleaseMouseCapture();
    if(warning==null)LockBar(!lockedOpen);
   };
   pill.MouseRightButtonUp+=delegate{if(warning==null)Studio();};
   w.Closed+=delegate{leave.Stop();if(island==w){StopIslandClock();keyboardIsland=false;island=null;pill=null;warning=null;progress=null;snooze=stayButton=null;}};
   // Pointer actions should never transfer WPF keyboard focus out of the player.
   // Explicit keyboard navigation still works through Ctrl+Alt+I.
   w.PreviewGotKeyboardFocus+=delegate(object sender,KeyboardFocusChangedEventArgs e){if(!keyboardIsland)e.Handled=true;};
   KeyboardNavigation.SetTabNavigation(host,KeyboardNavigationMode.Cycle);
   PreviewKeyDown-=ManageIslandKeys;PreviewKeyDown+=ManageIslandKeys;w.PreviewKeyDown+=ManageIslandKeys;
   w.Deactivated+=delegate{if(keyboardIsland&&island==w){SetIslandKeyboard(false);if(!lockedOpen&&!pressed&&pill!=null&&!pill.IsMouseOver)Morph(false);}};
   ReadIsland();if(keepPinned)LockBar(true);if(!preview)w.Show();if(restore)Warn();
  }
  bool temporaryHop;
  void ReadIsland(){
   RefreshPrimaryHop();
   if(!preview&&!closing&&warning==null&&!opt.Island){
    if(island==null&&(armed||pending!=null||retrying)){temporaryHop=true;Island(true);return;}
    if(temporaryHop&&island!=null&&!armed&&pending==null&&!retrying&&Now>=noticeUntil){temporaryHop=false;island.Close();return;}
   }
   if(island==null||pill==null||warning!=null)return;
   if(notice!=null&&Now>=noticeUntil)notice=null;
   UpdateIslandState();
  }
 }
}
