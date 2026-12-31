using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Linq;
namespace Hopline {
 public sealed partial class Shell {
  static int Clamp(int n,int min,int max){return Math.Max(min,Math.Min(max,n));}
  FrameworkElement NumberSetting(string label,int current,int min,int max,int delta,Action<int> change){
   var f=Field(current,max.ToString().Length);f.FontSize=14;
   System.Windows.Automation.AutomationProperties.SetName(f,label);
   f.ToolTip=min+" – "+max;
   Func<int> read=delegate{int n;return Int32.TryParse(f.Text,out n)?Clamp(n,min,max):current;};
   Action apply=delegate{
    int n=read();current=n;f.Text=n.ToString();change(n);Save();
   };
   f.TextChanged+=delegate{int n;if(Int32.TryParse(f.Text,out n)&&n>=min&&n<=max){current=n;change(n);}};
   f.LostKeyboardFocus+=delegate{apply();};
   f.KeyDown+=delegate(object sender,KeyEventArgs e){if(e.Key==Key.Enter){apply();Keyboard.ClearFocus();e.Handled=true;}};
   var minus=Btn("−",26,28,"#22365A","Decrease "+label,delegate{f.Text=Clamp(read()-delta,min,max).ToString();apply();},6);
   var plus=Btn("+",26,28,"#22365A","Increase "+label,delegate{f.Text=Clamp(read()+delta,min,max).ToString();apply();},6);
   var widget=Box(Dark,8,GridOf(true,new double[]{26,-1,26},minus,f,plus),4);widget.Width=137;
   return Gap(Pair(T(label,13,Ink),widget),0,0,0,8);
  }
  Button BindButton(int n){
   var b=Btn(T(binding==n?"Press keys…":BindName(n),13,binding==n?Gold:Ink,true),127,32,"#24395D","Rebind "+(n==0?"capture":n==1?"start and stop":"save replay"),delegate{
    binding=n;Paint();Feedback("Press a new shortcut. Esc cancels.");
   });
   b.IsEnabled=n==2?recorder==null:!clicking&&opt.HotTools;return b;
  }
  FrameworkElement MousePanel(){
   var content=new StackPanel();
   var left=new StackPanel();var right=new StackPanel();
   var topLabel=Row(Glyph("\uE962",17,Accent),Gap(T("Click setup",16,Ink,true),9));
   left.Children.Add(Gap(topLabel,0,0,0,14));
   left.Children.Add(Choices(new[]{"Background","Focused","Sequence"},opt.Sequence?2:opt.FocusClicks11?1:0,delegate(int i){
    if(i!=2&&points.Count>1&&!Ask105("Keep the first point and remove the remaining sequence steps?")){Paint();return;}
    opt.Sequence=i==2;opt.FocusClicks11=i==1;
    if(!opt.Sequence&&points.Count>1)points.RemoveRange(1,points.Count-1);
    if(!opt.Sequence&&points.Count==1){points[0].Button=opt.Button;points[0].Wait=opt.Interval;}
    actionPage=0;Save();Paint();
   }));
   var preset=Btn("Left every 250 ms   +   middle every 5 s",0,34,"#24395D","Apply repeating left and middle clicks",()=>{
    if(opt.Sequence&&points.Count>1&&!Ask105("Replace the sequence with one repeating point?"))return;
    if(points.Count>1)points.RemoveRange(1,points.Count-1);
    actionPage=0;opt.Sequence=false;opt.Button=0;opt.Interval=250;opt.WheelSeconds=5;opt.Loops=0;opt.HotTools=true;
    if(points.Count>0){points[0].Button=0;points[0].Wait=250;}
    RegisterTools();Save();Paint();Feedback("Preset ready. Hover in Roblox and press "+BindName(1)+".");
   });
   left.Children.Add(Gap(Fill10(preset),0,10));
   left.Children.Add(Gap(Section(opt.Sequence?"Next capture":"Mouse button"),0,16,0,7));
   left.Children.Add(Gap(Choices(buttonNames,opt.Button,delegate(int i){
    opt.Button=i;if(!opt.Sequence&&points.Count>0)points[0].Button=i;Save();Paint();
   }),0,0,0,14));
   left.Children.Add(NumberSetting("Interval (ms)",opt.Interval,70,60000,25,delegate(int v){
    opt.Interval=v;if(!opt.Sequence&&points.Count>0)points[0].Wait=v;
   }));
   left.Children.Add(NumberSetting("Loop limit",opt.Loops,0,9999,1,delegate(int v){opt.Loops=v;}));
   left.Children.Add(NumberSetting("Extra middle click (sec)",opt.WheelSeconds,0,3600,1,delegate(int v){opt.WheelSeconds=v;}));
   left.Children.Add(Gap(T("0 loops = unlimited   ·   0 seconds = off",12,Muted),0,0,0,13));
   left.Children.Add(Rule());
   var keyswitch=Toggle(opt.HotTools,delegate(bool x){opt.HotTools=x;RegisterTools();});
   left.Children.Add(Gap(Pair(T("Shortcuts",15,Ink,true),keyswitch),0,13,0,7));
   left.Children.Add(Gap(Pair(T("Capture point",13,Muted),BindButton(0)),0,0,0,6));
   left.Children.Add(Pair(T("Start / stop",13,Muted),BindButton(1)));
   left.IsEnabled=!clicking;
   if(clicking)left.Opacity=.65;
   right.Children.Add(Pair(T(opt.Sequence?"Drag steps · Ctrl + wheel":"Target point",16,Ink,true),Chip(points.Count+" / "+(opt.Sequence?32:1),Gold,"#203256")));
   bool focus=opt.FocusClicks11&&!opt.Sequence;
   string how=!opt.HotTools?"Enable shortcuts to capture a Roblox target.":opt.Sequence?"Press "+BindName(0)+" for each step, then "+BindName(1)+" to start or stop.":focus?"Hover inside Roblox and press "+BindName(1)+". Keep the pointer still. Moving away or switching apps stops clicks.":points.Count==0?"Hover in Roblox and press "+BindName(1)+". Alt+Tab freely. Keep Roblox unminimized. Press again to stop.":"Press "+BindName(1)+" in Roblox to start, then Alt+Tab. Keep Roblox unminimized. "+BindName(0)+" changes the point.";
   var explain=T(how,13,Muted);
   explain.TextWrapping=TextWrapping.Wrap;explain.TextTrimming=TextTrimming.None;
   right.Children.Add(Gap(explain,0,9,0,10));
   if(points.Count==0||focus){
    var center=Col(T(opt.Sequence&&points.Count==0?BindName(0):BindName(1),32,Ice11,true),Gap(T(clicking?"Press to stop":opt.Sequence?"Capture a point in Roblox":"Press in Roblox to start",14,Ink,true),0,9),Gap(T("Emergency stop   /   "+(clicking?StopLabel:"F7 or Ctrl+Alt+S"),12,Muted),0,6));center.HorizontalAlignment=HorizontalAlignment.Center;
    var box=Box("#0C172A",10,center,0,Line);box.Height=155;right.Children.Add(box);
   }else{
    actionPage=Clamp(actionPage,0,(points.Count-1)/5);
    int index=actionPage*5;
    foreach(var item in points.Skip(index).Take(5)){
     int step=index++;var pt=item;
     var order=T((step+1).ToString("00"),12,Gold,true);
     var pointText=T(pt.X+", "+pt.Y,13,Ink,true);
     var duration=Box(Tone,2,null);duration.Height=3;duration.Width=Math.Min(125,10+pt.Wait*.08);duration.HorizontalAlignment=HorizontalAlignment.Left;
     var label=Col(pointText,T(buttonNames[pt.Button]+"   ·   "+pt.Wait+" ms",12,Muted),Gap(duration,0,3));
     var remove=Small("\uE711","Remove step",delegate{points.RemoveAt(step);Paint();});
     var move=Small("\uE74A","Move earlier",delegate{points.RemoveAt(step);points.Insert(step-1,pt);actionPage=(step-1)/5;Paint();});
     move.IsEnabled=step>0;
     var change=Small("\uE70F","Apply current button and interval",delegate{pt.Button=opt.Button;pt.Wait=opt.Interval;Paint();});
     var buttons=Row(move,change,remove);buttons.IsEnabled=!clicking;
     var line=GridOf(true,new double[]{29,-1,0},order,label,buttons);
     var tile=Gap(Box("#0A1326",8,line,7),0,0,0,4);
     tile.AllowDrop=!clicking;label.Cursor=Cursors.SizeNS;
     label.MouseMove+=delegate(object o,MouseEventArgs ev){if(!clicking&&ev.LeftButton==MouseButtonState.Pressed)DragDrop.DoDragDrop(label,pt,DragDropEffects.Move);};
     tile.Drop+=delegate(object o,DragEventArgs ev){var src=ev.Data.GetData(typeof(ActionPoint)) as ActionPoint;if(!clicking&&src!=null&&points.Remove(src)){points.Insert(step,src);Paint();}};
     tile.MouseWheel+=delegate(object o,MouseWheelEventArgs ev){if(!clicking&&Keyboard.Modifiers==ModifierKeys.Control){pt.Wait=Clamp(pt.Wait+Math.Sign(ev.Delta)*10,70,60000);ev.Handled=true;Paint();}};
     right.Children.Add(tile);
    }
   }
   var prev=Small("\uE76B","Earlier steps",delegate{actionPage--;Paint();});prev.IsEnabled=actionPage>0;
   var next=Small("\uE76C","Later steps",delegate{actionPage++;Paint();});next.IsEnabled=(actionPage+1)*5<points.Count;
   var clear=Btn("Clear points",96,29,"#22375B","Clear points",ClearPoints);clear.IsEnabled=!clicking&&points.Count>0;
   right.Children.Add(Gap(Pair(Row(clear,Gap(Act("Preview",PreviewPoints),8)),Row(prev,next)),0,8,0,12));
   countDisplay=T(delivered+" queued",13,Muted);
   right.Children.Add(Pair(Row(Dot(clicking?Green:Muted),Gap(T(clicking?"Running":"Idle",14,Ink,true),7)),countDisplay));
   var start=Btn(T(clicking?"Stop clicks":focus||points.Count==0?"Use "+BindName(1)+" in Roblox":"Start clicks",15,clicking?Ink:Dark,true),0,40,clicking?"#A33855":Accent,"Toggle clicks",delegate{StartClicks();});
   start.IsEnabled=clicking||(!focus&&points.Count!=0);
   right.Children.Add(Gap(start,0,12,0,0));
   var grid=GridOf(true,new double[]{-1,16,-1.08},PanelBox(left),new Border(),PanelBox(right));
   content.Children.Add(grid);
   mouseStatus=T(feedback,13,Gold);mouseStatus.TextWrapping=TextWrapping.Wrap;content.Children.Add(Gap(mouseStatus,0,12));
   return ScrollPage("Autoclicker","Clicks only target Roblox. Some games ignore window messages, even while focused.",content);
  }
  void ClearActivity(bool automatic=false){
   try{
    int amount=history.Total;
    history.ClearVisible();
    opt.ClearReason=DateTime.Now.ToString("g")+"   /   "+(automatic?"Scheduled":"Manual")+"   /   "+amount+" visits";
    opt.LastClear=DateTime.UtcNow.Ticks;activityPage=0;confirmClear=false;Save();
    Note("Activity cleared. Previous IDs stay blocked.");if(view==2)Paint();
   }catch{Note("History could not be cleared safely. Your exclusions remain in place.",true);}
  }
  bool confirmClear;
  readonly int[] clearMinutes={0,5,15,60,360,1440};
  void CheckClear(){
   if(opt.ClearIndex<=0||opt.ClearIndex>=clearMinutes.Length)return;
   long now=DateTime.UtcNow.Ticks;
   if(opt.LastClear<=0||opt.LastClear>now)opt.LastClear=now;
   if(now-opt.LastClear>=TimeSpan.FromMinutes(clearMinutes[opt.ClearIndex]).Ticks){
    opt.LastClear=now;if(history.Total>0)ClearActivity(true);
   }
  }
  FrameworkElement ClearOptions(){
   var intervals=Choices(new[]{"Off","5m","15m","1h","6h","24h"},opt.ClearIndex,delegate(int i){
    opt.ClearIndex=i;opt.LastClear=DateTime.UtcNow.Ticks;Save();Paint();
   });intervals.Width=315;
   var clear=Btn(confirmClear?"Clear all now":"Clear history",114,34,confirmClear?"#A33855":"#263755","Clear all visible activity",delegate{
    if(!confirmClear){confirmClear=true;Paint();return;}ClearActivity();
   });
   var cancel=Small("\uE711","Cancel clear",delegate{confirmClear=false;Paint();});cancel.Visibility=confirmClear?Visibility.Visible:Visibility.Hidden;
   var area=Pair(Row(T("Auto-clear",14,Ink,true),Gap(intervals,14)),Row(Act("Details",HistoryDetails,86),cancel,clear));
   return Gap(Box(Card,10,area,12),0,0,0,12);
  }
 }
}

