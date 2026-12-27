using System;
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
namespace Hopline {
 // Deadlines use elapsed time. The server timer starts only after the selected job is confirmed.
 public sealed class RunClock {
  public bool On {get;private set;}
  public string Place,Anchor;
  public int Seconds,Limit,Count,Generation;
  public long Due;
  public void Start(string target,int seconds,int limit,string current,long now){
   if(seconds<1||seconds>86400||limit<0||limit>9999||History.Place(target)!=target||target==null)throw new ArgumentException();
   On=true;Generation++;Count=0;Limit=limit;Seconds=seconds;Place=target;Anchor=current;
   Due=now+(current==null?0:1000L*Seconds);
  }
  public void End(){On=false;Generation++;Anchor=null;}
  public int Left(long now){return (int)Math.Max(0,(Due-now+999)/1000);}
  public bool Valid(Session s){
   return On&&(Anchor==null?!s.active:(s.active&&s.accepted&&s.job==Anchor&&s.place==Place));
  }
  public bool Confirm(string requested,Session s,long now){
   if(!On || !s.accepted || !s.active || s.place!=Place || requested==null || s.job!=requested || Anchor==requested){
    End();return false;
   }
   Count++;Anchor=requested;Due=now+1000L*Seconds;
   if(Limit!=0&&Count>=Limit)End();
   return true;
  }
 }
 public sealed partial class Shell {
  readonly RunClock run=new RunClock();
  readonly Stopwatch monotonic=Stopwatch.StartNew();
#if PREVIEW
  long testTime=100000;
  long Now{get{return testTime;}}
#else
  long Now{get{return monotonic.ElapsedMilliseconds;}}
#endif
  long requestTime;
  bool stopKey,autoDialog;
  Border modal;
  TextBlock autoTime,autoCount,miniTime;
  TextBox secondsField,maxField,timeoutField;
  string stopReason;
  static string Duration(int seconds){
   return seconds>=3600?(seconds/3600)+":"+((seconds/60)%60).ToString("00")+":"+(seconds%60).ToString("00"):(seconds/60).ToString("00")+":"+(seconds%60).ToString("00");
  }
  string RunStatus(){
   if(pending!=null)return Now-requestTime>=1000L*opt.JoinTimeout?"Checking…":"Joining…";
   if(armed)return "Finding…";
   if(retrying)return "Retry "+RetryLeft+"s";
   return Duration(run.Left(Now));
  }
  Border warning, islandBody, progress;
  FrameworkElement normalBody;
  Button snooze,stayButton;
  int shownSeconds;
  void DismissWarning(){
   if(warning==null)return;
   warning=null;snooze=stayButton=null;progress=null;ClearEdgeWarning();
   if(island==null)return;
   if(!opt.Island){island.Close();return;}
   islandBody.Child=normalBody;ApplyThrough();
   ReadIsland();Morph(lockedOpen,true);
  }
  bool ScheduledHop {get{return !halt9&&!unavailable&&run.On&&run.Anchor!=null&&!armed&&pending==null&&!retrying&&!closing;}}
  void Warn(){
   bool touring=RouteWarning95;int left=touring?orbit.remaining:run.Left(Now);
   if(!(touring||ScheduledHop)||left<1||left>5){DismissWarning();return;}
   if(warning==null){
    if(island==null)Island(true);
    if(island==null)return;
    notice=null;
    int generation=run.Generation;long deadline=touring?RouteDue95:run.Due;
    var active=warning=Box(Ghost,0,null);
    Func<bool> valid=()=>warning==active&&generation==run.Generation&&(touring?RouteWarning95&&deadline==RouteDue95:deadline==run.Due&&ScheduledHop)&&Now<deadline;
    const string amber="#FFAD36";
    snooze=Round(Row(Pict(11,"#201204"),Gap(Label("Snooze +30s",14,"#201204",true),6)),"Snooze this hop by 30 seconds",166,amber,delegate{
     if(!valid())return;
     if(touring){ExtendRoute95();return;}
     run.Due+=30000;
     DismissWarning();UpdateRun();SetCadence();Note("Hop postponed by 30 seconds.  "+SessionHint);
    });
    stayButton=Round(Row(Pict(12,Ink),Gap(Label("Stay",14,Ink,true),5)),"Stop auto hop and bookmark this server",112,"#28282A",delegate{if(valid()){if(touring)PauseRoute95();else Stay();}});
    progress=Box(amber,2,null);progress.Height=4;progress.HorizontalAlignment=HorizontalAlignment.Left;
    var track=Box("#382817",2,progress);track.Width=154;
    var actions=Row(snooze,Gap(stayButton,10));actions.HorizontalAlignment=HorizontalAlignment.Center;
    warningClock=Label("",18,amber,true);
    var top=Pair(Row(Pict(11,amber),Gap(Label(touring?"Next game":"Next hop",13,Ink,true),5)),warningClock);top.Width=154;
    var timer=Col(top,Gap(track,0,5));var line=Row(timer,Gap(actions,10));line.HorizontalAlignment=HorizontalAlignment.Center;active.Child=line;RegisterEdgeWarning(line,timer,actions);
    islandBody.Child=active;Transparent(island,false);shownSeconds=0;Morph(true,true);

   }
   if(left!=shownSeconds){
    shownSeconds=left;warningClock.Text=Duration(left);
    double start=154*Math.Min(1,((touring?RouteDue95:run.Due)-Now)/5000.0);
    progress.Width=start;
    if(Animate)progress.BeginAnimation(WidthProperty,new System.Windows.Media.Animation.DoubleAnimation(start,0,TimeSpan.FromMilliseconds(Math.Max(1,(touring?RouteDue95:run.Due)-Now))));
   }
  }
  void UpdateRun(){
   if(!run.On)return;
   Warn();ReadIsland();
   string time=unavailable?"Offline":RunStatus();
   if(autoTime!=null)autoTime.Text=time;
   if(countdown!=null)countdown.Set(pending!=null||armed||retrying?0:run.Left(Now)/(double)run.Seconds);
   if(autoCount!=null)autoCount.Text=run.Count+" joined"+(run.Limit==0?"":" / "+run.Limit);
   if(miniTime!=null)miniTime.Text=time;
  }
  void UnregisterStop(){
   if((render105!=null||Active95||muted9||checkingMic9||active85||clicking||run.On||recorder!=null||room!=null||editWork!=null||book.active!=null&&!pausedHunt)&&!closing)return;
   if(stopKey&&!preview)UnregisterHotKey(handle,52);
   stopKey=false;
  }
  void StopAuto(string why,bool warn=false){
   halt9=false;
   if(!run.On)return;
   DismissWarning();run.End();UnregisterStop();ResetRetries();
   if(pending!=null){history.Mark(pending,"Stopped");pending=null;}
   if(busy){sequence++;network.Cancel();busy=false;}
   stopReason=why;
   if(!closing){Note(why,warn);Render();SetCadence();}
  }
  void StopButton(){StopAuto(pending==null?"Auto hop stopped.":"Auto hop stopped. The current join was already sent.");}
  void ToggleAuto(){
   if(run.On){StopButton();return;}
   if(Locked)return;
   if(compact)Mini();
   OpenAuto();
  }
  void OpenAuto(){
   if(routeOn95){Note("Pause your route before starting auto hop.");return;}
   if(armed||pending!=null||run.On)return;
   if(place==null){Note("Choose a game before starting auto hop.",true);return;}
   if(input.Text.Trim().Length!=0&&input.Text.Trim()!=place){Note("Load your edited game first.",true);return;}
   drawer=false;autoDialog=true;Paint();DrawAuto();
  }
  void CloseAuto(){
   autoDialog=false;modal.Visibility=Visibility.Collapsed;modal.Child=null;Paint();
  }
  void BeginAuto(int seconds,int limit){
   if(followRoom){Note("Turn off squad following first.");return;}
   if(run.On||Locked||place==null||closing||Now<panicUntil)return;
   if(!preview&&!Scan())return;
   if(live.active&&live.place!=null&&live.place!=place){
    Note("Join the selected game or close the Roblox window first.",true);return;
   }
   if(live.active&&live.job!=null){
    try{history.Reserve(place,live.job);}catch{Note("Cannot save this server. Auto hop is off.",true);return;}
   }
   opt.Seconds=seconds;opt.MaxHops=limit;Save();
   ArmStop();
   if(!stopKey){Note("Free F7 or Ctrl+Alt+S before starting auto hop.",true);return;}
   bool connected=live.active&&live.accepted&&live.job!=null&&live.place==place;
   ResetRetries();
   if(busy){sequence++;network.Cancel();busy=false;}
   resumeCursor=null;lastRefresh=-60000;earliestRefresh=0;
   failureAtSend=live.failures;run.Start(place,seconds,limit,connected?live.job:null,Now);
   stopReason=null;page=0;Render();Note("Low ping + fewer players.  "+SessionHint,!stopKey);
   if(!connected)Request(null);
   if(run.On){Prefetch();SetCadence();}
  }
  void Advance(){
   if(Paused9())return;
   if(!run.On||armed||pending!=null||OfflineNow())return;
   if(run.Place!=place||!SameGame){StopAuto("Auto hop stopped. You switched games.",true);return;}
   if(retrying){
    if(AcceptLate())return;
    UpdateRun();
    if(Now>=retryAt&&(!busy||HasQueue))Request(null);
    return;
   }
   if(!run.Valid(live)){
    if(live.active&&live.job==run.Anchor&&!live.accepted&&live.failures>failureAtSend){
     ArmRetry("Connection failed. Skipping this server.");Render();return;
    }
    if(live.active&&live.job!=null&&live.job!=run.Anchor&&live.accepted&&history.Seen(live.job)){
     ArmRetry("Server changed. Skipping this ID.");Render();return;
    }
    StopAuto("Auto hop stopped. You disconnected.",true);return;
   }
   UpdateRun();
   if(Now>=run.Due&&(!busy||HasQueue)&&!Hold85())Request(null);
  }
  Button AutoButton(bool mini=false){
   string title=run.On?(stopKey&&!stopAlt?"Stop  ·  F7":"Stop"):"Auto hop";
   var row=Row(Glyph(run.On?"\uE71A":"\uE916",14,Ink),Gap(T(title,mini?13:14,Ink,true),8));
   var b=Btn(row,mini?118:124,mini?34:43,run.On?"#A53A55":"#E6283C63",run.On?"Stop auto hop":"Auto hop settings",ToggleAuto,9);
   b.IsEnabled=run.On||(!Locked&&place!=null);return b;
  }
  static TextBox Field(int initial,int digits){
   var f=new TextBox{Text=initial.ToString(),Foreground=B(Ink),Background=Brushes.Transparent,CaretBrush=B(Accent),
       Padding=new Thickness(0),BorderThickness=new Thickness(0),VerticalContentAlignment=VerticalAlignment.Center,
       TextAlignment=TextAlignment.Center,MaxLength=digits,FontSize=18,FontWeight=FontWeights.SemiBold};
   f.PreviewTextInput+=delegate(object s,TextCompositionEventArgs e){foreach(char ch in e.Text)if(ch<'0'||ch>'9')e.Handled=true;};
   f.GotKeyboardFocus+=delegate{f.SelectAll();};
   return f;
  }
  FrameworkElement Step(TextBox field,int low,int high){
   Action<int> add=delegate(int direction){int n;if(!Int32.TryParse(field.Text,out n)||n<low||n>high)n=low;field.Text=Math.Max(low,Math.Min(high,n+direction)).ToString();};
   var dec=Btn(T("−",19,Ink),33,34,"#22375B","Decrease",delegate{add(-1);});
   var inc=Btn(T("+",19,Ink),33,34,"#22375B","Increase",delegate{add(1);});
   field.PreviewKeyDown+=delegate(object s,KeyEventArgs e){if(e.Key==Key.Up||e.Key==Key.Down){e.Handled=true;add(e.Key==Key.Up?1:-1);}};
   var box=Box(Dark,9,GridOf(true,new double[]{33,-1,33},dec,field,inc),4,Line);box.Width=165;return box;
  }
  void DrawAuto(){
   var root=new Grid();var shade=Box("#B807090C",0,null);shade.MouseLeftButtonDown+=delegate{CloseAuto();};root.Children.Add(shade);
   var body=new StackPanel();
   body.Children.Add(Pair(Row(Glyph("\uE916",22,Accent),Gap(T("Auto hop",22,Ink,true),12)),Small("\uE8BB","Close auto hop",CloseAuto)));
   body.Children.Add(Gap(T(NameOf(place),14,Muted),0,6,0,19));
   body.Children.Add(Rule());
   secondsField=Field(opt.Seconds,5);maxField=Field(opt.MaxHops,4);
   body.Children.Add(Gap(Pair(Col(T("Time per server",15,Ink,true),Gap(T("Seconds after connecting",13,Muted),0,3)),Step(secondsField,1,86400)),0,20,0,12));
   var presets=new System.Windows.Controls.Primitives.UniformGrid{Rows=1,Columns=5};
   foreach(int sec in new[]{10,30,60,120,300}){
    int n=sec;
    presets.Children.Add(Gap(Btn(T(n<60?n+" sec":(n/60)+" min",13,Ink),0,32,"#213253","Set "+n+" seconds",delegate{secondsField.Text=n.ToString();}),3,0,3));
   }
   body.Children.Add(presets);
   body.Children.Add(Gap(Pair(Col(T("Hop limit",15,Ink,true),Gap(T("0 keeps hopping until stopped",13,Muted),0,3)),Step(maxField,0,9999)),0,22,0,20));
   timeoutField=Field(opt.JoinTimeout,3);
   body.Children.Add(Gap(Pair(Col(T("Join timeout",15,Ink,true),Gap(T("5–120s + 10s grace, then stop",13,Muted),0,3)),Step(timeoutField,5,120)),0,0,0,18));
   var details=T(live.active&&live.accepted?"The first timer starts here. Each new timer starts when Roblox confirms the server.":"The first join starts immediately. The timer starts when Roblox confirms the server.",13,Muted);
   details.TextWrapping=TextWrapping.Wrap;details.TextTrimming=TextTrimming.None;
   body.Children.Add(details);
   var hint=Gap(T("Low ping + fewer players. Failed joins retry with a fresh ID.",13,Gold),0,8,0,21);
   body.Children.Add(hint);
   var start=Btn(Row(Mark(16,"#061C3B"),Gap(T("Start auto hop",15,"#061C3B",true),10)),0,43,Accent,"Start auto hop",delegate{
    int seconds,limit;
    if(!int.TryParse(secondsField.Text,out seconds)||seconds<1||seconds>86400){hint.Text="Enter 1 to 86,400 seconds.";return;}
    if(!int.TryParse(maxField.Text,out limit)||limit<0||limit>9999){hint.Text="Enter 0 to 9,999 hops.";return;}
    int timeout;
    if(!int.TryParse(timeoutField.Text,out timeout)||timeout<5||timeout>120){hint.Text="Enter a join timeout of 5 to 120 seconds.";return;}
    opt.JoinTimeout=timeout;CloseAuto();BeginAuto(seconds,limit);
   });
   body.Children.Add(GridOf(true,new double[]{114,-1},Gap(Btn("Cancel",0,43,Line,"Cancel",CloseAuto),0,0,10),start));
   var dialog=Box(Card,15,body,25,"#354C71");dialog.Width=462;dialog.VerticalAlignment=VerticalAlignment.Center;
   root.Children.Add(dialog);modal.Child=root;modal.Visibility=Visibility.Visible;if(!preview)Reveal(dialog,0,18);secondsField.Focus();
  }
 }
}
