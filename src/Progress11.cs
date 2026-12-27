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
using System.Windows.Input;
using System.Net.Http;
using System.Windows.Media.Media3D;
namespace Hopline {
 public sealed partial class Shell{
  static string Season11{get{return DateTime.UtcNow.ToString("yyyyMM",CultureInfo.InvariantCulture);}}
  static string Day11{get{return DateTime.UtcNow.ToString("yyyyMMdd",CultureInfo.InvariantCulture);}}
  int Count11(string key){int n;return int.TryParse(Get10(key),out n)?Math.Max(0,n):0;}
  void Log11(string game,int sec){
   if(person10==null||person10.store==null||!Id10(game)||sec<=0)return;
   var d=person10.store;var key="day11."+game;
   if(Get10("date11")!=Day11){
    foreach(var k in d.Keys.Where(x=>x.StartsWith("day11.")).ToArray())d.Remove(k);
    d["date11"]=Day11;
   }
   if(Get10("month11")!=Season11){d["month11"]=Season11;d["season11"]="0";}
   d[key]=(Count11(key)+sec).ToString();d["season11"]=(Count11("season11")+sec).ToString();
  }
  static double Chance11(double percent,int tries){
   if(!(percent>0&&percent<=100)||tries<1||tries>10000000)return -1;
   return 1-Math.Pow(1-percent/100,tries);
  }
  static double Number11(string s){double n;return double.TryParse(s,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out n)&&n>0&&n<=1e12?n:0;}
  static double Median11(double[] values){
   var s=values.Where(x=>x>0).OrderBy(x=>x).ToArray();return s.Length==0?0:(s[(s.Length-1)/2]+s[s.Length/2])/2;
  }
  void Progress11(StackPanel b,int id,string q,CancellationToken ct){
   var game=Id10(q)?q:Game95;var input=Entry85(Id10(game)?game:"");
   b.Children.Add(Row(Field10("Roblox place ID",input),A10("Select",()=>{if(Id10(input.Text))Switch(id,input.Text);}),A10("Spaces",()=>Switch(14)),A10("Privacy",()=>Switch(45))));
   if(id==50){
    var a=Entry85("0.5");
    var n=Entry85("100");var compare=Entry85("1");var m=Entry85("50");var answer=T("",16,Ice11);
    Action calc=()=>{int x,y;int.TryParse(n.Text,out x);int.TryParse(m.Text,out y);double p=Chance11(Number11(a.Text),x),r=Chance11(Number11(compare.Text),y);
     answer.Text=p<0||r<0?"Enter a positive percentage up to 100 and 1–10,000,000 tries.":String.Format("A   {0:P2}     /     B   {1:P2}       •       {2} vs {3} tries on average",p,r,Math.Round(100/Number11(a.Text),1),Math.Round(100/Number11(compare.Text),1));};calc();
    Section85(b,"Drop explorer   /   chance of at least one",Wrap("Independent attempts with fixed odds. Pity systems change these estimates."),Row(Field10("A   ·   chance %",a),Field10("Tries",n)),Row(Field10("B   ·   chance %",compare),Field10("Tries",m),A10("Compare",calc)),answer);
    var item=Entry85("");var price=Entry85("");
    Section85(b,"Market   /   community observations",Wrap("Use a consistent unit per item. These reports are unverified."),Row(Field10("Item and unit",item),Field10("Observed price",price),A10("Report",()=>{if(Id10(game)&&Number11(price.Text)>0&&item.Text.Trim()!="")Post11("trade",game+" "+item.Text.Trim(),price.Text);else Say10("Select a game, item and positive price.");})));
    foreach(var g in Posts11("trade").Where(x=>x.title.StartsWith(game+" ")&&Number11(x.body)>0).GroupBy(x=>x.title).Take(20)){
     var rates=g.OrderByDescending(x=>x.id).Select(x=>Number11(x.body)).ToArray();
     b.Children.Add(Wrap(g.Key.Substring(game.Length)+"    /    latest "+rates[0]+"     median "+Median11(rates)+"     change "+(rates[0]-rates.Last())+"     •     "+rates.Length+" reports"));
    }return;
   }
   if(id==53){
    var test=Entry85("",null,320);
    Section85(b,"Upcoming playtests",Row(Field10("Start time, zone and requirements",test),A10("List test",()=>{if(Id10(game))Post11("playtest",game,test.Text);})));
    foreach(var t in Posts11("playtest").Take(12))b.Children.Add(GroupLine(Col(Wrap(t.title+"   /   "+t.body),T(Posts11("entry").Where(x=>x.title==t.id.ToString()).Select(x=>x.author).Distinct().Count()+" interested")),A10("Sign up",()=>Post11("entry",t.id.ToString(),"Interested"))));
    var results=new StackPanel();
    var actions=new WrapPanel();foreach(var label in new[]{"search","friend","channel","event","early exit","completed","return"})actions.Children.Add(A10(label,()=>{if(Id10(game))Post11("stat",game,label);else Say10("Select a place first.");}));
    Section85(b,"Creator insights",Wrap("Share one observation with your moderator. The admin report counts distinct members per game and answer, with at least five respondents. No passive tracking."),actions,A10("Admin report",()=>Report11(results,ct),138),results);return;
   }
   var active=Get10("date11")==Day11?person10.store.Keys.Count(x=>x.StartsWith("day11.")&&Count11(x)>=300):0;
   int minutes=Get10("month11")==Season11?Count11("season11")/60:0;
   Section85(b,"Season   /   "+DateTime.UtcNow.ToString("MMMM"),T(minutes+" min     •     "+Math.Min(active,3)+" / 3 worlds today",21,Ice11),Wrap("Play five minutes in each of three games today to claim Aurora. Two hours this month unlocks Ember. Resets at midnight UTC."),
    Row(A10("Aurora",()=>{if(active>=3||Get10("aurora11")=="1"){Put10("aurora11","1");Put10("badge11","Aurora");Switch(0);}else Say10("Complete today’s quest first.");}),A10("Ember",()=>{if(minutes>=120||Get10("ember11")=="1"){Put10("ember11","1");Put10("badge11","Ember");Switch(0);}else Say10("Reach 120 minutes first.");}),A10("Clear title",()=>Put10("badge11",null))));
   var note=Entry85(Get10("level11."+game),null,300);
   Section85(b,"Progress journal",Row(Field10("Level, currency or next objective",note),A10("Save",()=>{if(Id10(game)){Put10("level11."+game,Short10(note.Text,120));R10();}})));
   foreach(var pair in person10.store.Where(x=>x.Key.StartsWith("level11.")).Take(20)){var key=pair.Key.Substring(8);b.Children.Add(GroupLine(Wrap(NameOf(key)+"   /   "+pair.Value),A10("Open",()=>Switch(49,key))));}
   var checks=Get10("checks11."+person10.user+"."+game);
   Section85(b,"Shared badge hunt",Wrap("Check your linked account first. Sharing publishes earned and missing badge IDs to your Space. Percentages use only the latest shared checks per member."),Row(A10("Check",()=>Switch(29,game)),A10("Share checks",()=>{if(checks!="")Post11("badges",game,checks);else Say10("Check this game first.");},130)));
   var lists=Posts11("badges").Where(x=>x.title==game).GroupBy(x=>x.author).Select(x=>x.OrderByDescending(y=>y.id).First().body.Split(',')).ToArray();
   foreach(var code in lists.SelectMany(x=>x).Where(x=>x.Length>1&&Id10(x.Substring(1))).Select(x=>x.Substring(1)).Distinct().Take(40)){
    int yes=lists.Count(x=>x.Contains("+"+code)),no=lists.Count(x=>!x.Contains("+"+code)&&x.Contains("-"+code));
    if(yes+no>0)b.Children.Add(T("#"+code+"    "+(100*yes/(yes+no))+"% earned   /   "+no+" hunting"+(no>1?"   •   shared target":"")));
   }
   var version=Entry85("");var guide=Entry85("",null,290);
   Section85(b,"Field guides   /   spoilers hidden",Row(Field10("Version",version),Field10("Guide",guide)),A10("Submit",()=>{if(Id10(game)&&version.Text.Trim()!=""&&guide.Text.Trim()!="")Post11("reviewguide",game,Short10(version.Text,25)+"\n"+guide.Text);}));
   foreach(var g in Posts11("reviewguide").Where(x=>x.title==game).Take(12)){
    var body=Wrap(g.body);body.Visibility=Visibility.Collapsed;
    var row=Row(A10("Reveal",()=>body.Visibility=body.IsVisible?Visibility.Collapsed:Visibility.Visible));
    if(space10.role=="admin")row.Children.Add(A10("Verify",()=>Post11("verified",g.id.ToString(),"Reviewed")));
    Section85(b,g.author+"    /    "+Short10(g.body.Split('\n')[0],25)+(Posts11("verified").Any(x=>x.title==g.id.ToString())?"    •    verified by moderator":""),row,body);
   }
  }
  public class Stat11{public string title,body;public int players;}
  public class ReportBody11{public Stat11[] counts;}
  async void Report11(StackPanel b,CancellationToken ct){
   if(space10==null||space10.role!="admin"){Say10("Connect as administrator first.");return;}
   try{using(var r=new HttpRequestMessage(HttpMethod.Post,address10.TrimEnd('/')+"/v1/space")){
    r.Headers.Authorization=new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer",secret10);
    r.Content=new StringContent("{\"op\":\"aggregate\"}",Encoding.UTF8,"application/json");
    using(var resp=await gateway10.SendAsync(r,ct)){resp.EnsureSuccessStatusCode();var data=new JavaScriptSerializer().Deserialize<ReportBody11>(await resp.Content.ReadAsStringAsync());ct.ThrowIfCancellationRequested();
     b.Children.Clear();if(data.counts.Length==0)b.Children.Add(T("No qualifying groups yet."));
     foreach(var line in data.counts.Take(100))b.Children.Add(T(line.title+"    /    "+line.body+"    "+line.players));}
   }}catch(Exception){if(!ct.IsCancellationRequested)Say10("Report unavailable. Check your gateway.");}
  }
 }
}
