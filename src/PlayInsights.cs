using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Hopline {
 public sealed class PlaySummary {
  public int seconds,visits,failures;
  public long ended;
  public static PlaySummary Current(Logbook b){
   return new PlaySummary{seconds=b.elapsed,visits=b.joins,failures=b.failures};
  }
  public static void Archive(Logbook b,long now){
   if(b.elapsed<=0&&b.joins==0&&b.failures==0)return;
   var item=Current(b);item.ended=now;
   b.recentSessions.Insert(0,item);
   if(b.recentSessions.Count>60)b.recentSessions.RemoveRange(60,b.recentSessions.Count-60);
  }
  public static string Pace(int visits,int seconds){
   return seconds<=0?"—":(60.0*visits/seconds).ToString("0.##");
  }
  public static bool UseEconomy(int mode,bool battery){return mode==2||mode==1&&battery;}
 }
 public sealed partial class Shell {
  bool economy,accountResting;
  TextBlock powerStatus;
  void UpdatePower(){
   var battery=System.Windows.Forms.SystemInformation.PowerStatus.PowerLineStatus==System.Windows.Forms.PowerLineStatus.Offline;
   economy=PlaySummary.UseEconomy(db.laptop,battery);
   cutMotion=competitive||economy;
   if(economy)TrimCache();
   if(powerStatus!=null)powerStatus.Text=economy?"Saving power":"Standard";
  }
  async void ManageAccountPower(bool rest){
   if(accountView==null||accountView.CoreWebView2==null||accountResting==rest)return;
   var web=accountView;
   accountResting=rest;
   try{
    if(rest){
     web.Visibility=Visibility.Hidden;
     await web.CoreWebView2.TrySuspendAsync();
     if(web==accountView&&!accountResting)web.CoreWebView2.Resume();
    }else{
     web.CoreWebView2.Resume();
     if(web.Parent!=null)web.Visibility=Visibility.Visible;
    }
   }catch{if(web==accountView&&!accountResting&&web.Parent!=null)web.Visibility=Visibility.Visible;}
  }
  void PowerPanel(StackPanel body){
   if(db.laptop<0||db.laptop>2)db.laptop=0;
   powerStatus=T(economy?"Saving power":"Standard",12,Accent,true);
   var mode=Choices(new[]{"Off","On battery","Always"},db.laptop,i=>{
    db.laptop=i;UpdatePower();SleepTick();Save();Redraw(5);
   });
   mode.Width=268;
   body.Children.Add(Setting("Laptop mode","Limit artwork cache to 2 MB, reduce motion and pause background browsing when you switch away. Hops and capture stay active.",Col(mode,powerStatus)));
  }
  int compareMode,firstIndex,secondIndex=1;
  bool compareOpen;
  sealed class CompareRow{
   public string title,detail;
   public int seconds,visits;
  }
  void ComparePanel(StackPanel body){
   var header=Pair(Col(T("Compare sessions",17,Ink,true),T("Play time, server visits and join problems",12,Muted)),
     Act(compareOpen?"Hide":"Compare",()=>{compareOpen=!compareOpen;Redraw(0);},106));
   var content=Col(header);
   body.Children.Add(Gap(Box(Card,14,content,16,Line),0,0,0,14));
   if(!compareOpen)return;
   var picker=Choices(new[]{"Play sessions","Hunts"},compareMode,i=>{compareMode=i;firstIndex=0;secondIndex=1;Redraw(0);});
   picker.Width=260;
   content.Children.Add(Gap(Pair(picker,Act("Refresh",()=>Redraw(0),92)),0,12));
   var rows=new List<CompareRow>();
   if(compareMode==0){
    foreach(var s in new[]{PlaySummary.Current(book)}.Concat(book.recentSessions).Where(x=>x!=null)){
     if(s.ended==0&&s.seconds==0&&s.visits==0&&s.failures==0)continue;
     rows.Add(new CompareRow{title=s.ended==0?"This session":EndedLabel(s.ended),seconds=s.seconds,visits=s.visits,detail=s.failures.ToString()});
    }
   }else{
    foreach(var h in book.hunts.Where(x=>x!=null))rows.Add(new CompareRow{title=h.goal+"   ·   "+EndedLabel(h.ended),seconds=h.seconds,visits=h.attempts,detail=h.found?"Found":"Ended"});
   }
   if(rows.Count<2){
    content.Children.Add(Gap(Wrap(compareMode==0?"Play in two sessions to compare them. Closing BestClient saves a session with activity.":"Complete two hunts to compare their results."),0,10));
    return;
   }
   if(firstIndex>=rows.Count||secondIndex>=rows.Count||firstIndex==secondIndex){firstIndex=0;secondIndex=1;}
   var a=rows[firstIndex];var b=rows[secondIndex];
   var columns=new double[]{158,-1,-1};
   content.Children.Add(Gap(GridOf(true,columns,T("Snapshot",12,Muted),SelectPeriod(rows,true),SelectPeriod(rows,false)),0,14));
   Action<string,string,string> metric=(label,x,y)=>content.Children.Add(Gap(GridOf(true,columns,T(label,13,Muted),T(x,15,Accent,true),T(y,15,Ink,true)),0,9));
   metric("Time played",Duration(a.seconds),Duration(b.seconds));
   metric("Server visits",a.visits.ToString(),b.visits.ToString());
   metric("Visits / min",PlaySummary.Pace(a.visits,a.seconds),PlaySummary.Pace(b.visits,b.seconds));
   metric(compareMode==0?"Failed / unconfirmed":"Result",a.detail,b.detail);
   content.Children.Add(Gap(Wrap("Each return counts as a visit. Rates use time connected. Select Refresh for an updated snapshot."),0,10));
  }
  static string EndedLabel(long ticks){
   return ticks>0&&ticks<=DateTime.MaxValue.Ticks?new DateTime(ticks,DateTimeKind.Utc).ToLocalTime().ToString("g"):"Earlier session";
  }
  FrameworkElement SelectPeriod(List<CompareRow> rows,bool left){
   int index=left?firstIndex:secondIndex;
   Action<int> step=delta=>{
    int i=index;
    do{i=(i+delta+rows.Count)%rows.Count;}while(i==(left?secondIndex:firstIndex));
    if(left)firstIndex=i;else secondIndex=i;
    Redraw(0);
   };
   var label=T(rows[index].title,13,Ink,true);label.ToolTip=label.Text;label.TextTrimming=TextTrimming.CharacterEllipsis;
   if(rows.Count==2)return label;
   return GridOf(true,new double[]{36,-1,36},Small("\uE76B","Newer",()=>step(-1)),label,Small("\uE76C","Older",()=>step(1)));
  }
 }
}
