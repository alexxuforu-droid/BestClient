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
  static string[] Tags105(string s){return (s??"").ToLowerInvariant().Split(',').Select(x=>x.Trim()).Where(x=>x.Length>0).Distinct().Take(32).ToArray();}
  static int MatchRate105(string a,string b){
   var x=Tags105(a);var y=Tags105(b);return 100*x.Intersect(y).Count()/Math.Max(1,x.Union(y).Count());
  }
  static string Plan105(string names,string games,int minutes,int pause){
   var list=names.Split(',').Select(x=>x.Trim()).Where(x=>x!="").Distinct().Take(32).ToArray();var ids=Ids10(games).Take(12).ToArray();
   if(list.Length<2||ids.Length==0||minutes<1||minutes>180||pause<0||pause>60)return "";
   var sb=new StringBuilder();for(int i=0;i<ids.Length;i++){
    var people=list.Skip(i%list.Length).Concat(list.Take(i%list.Length)).ToArray();
    sb.AppendLine("+"+(minutes+pause)*i+" min    /    "+ids[i]+"    ·    "+minutes+" min\n"+String.Join(", ",people.Where((p,n)=>n%2==0))+"    vs    "+String.Join(", ",people.Where((p,n)=>n%2!=0)));
    if(i<ids.Length-1&&pause>0)sb.AppendLine("Break    "+pause+" min");
   }return sb.ToString();
  }
  void Gather105(StackPanel b,CancellationToken ct){
   Section85(b,"Watch together",Wrap("For consenting adults. Start a private direct call, exchange the offer and answer privately, then share a single window. Choose picture in picture on a received feed. Calls reveal network addresses. Stop sharing in the browser. F7 does not close the call."),Row(A10("Open call",LaunchVoice95),A10("Create reel",()=>Switch(41)),A10("Rooms",()=>Switch(39))));
   var people=Entry85(Get10("night.people"),null,220);var games=Entry85(Get10("night.games",String.Join(",",opt.Fav.Take(4))),null,255);var length=Entry85("20",null,70);var pause=Entry85("5",null,70);var plan=Wrap(Get10("night.plan"),510);
   var votes=Pad95(Get10("night.scores"),60);var result=Wrap("",200);
   Section85(b,"Game night",new WrapPanel{Children={Field10("Players, comma separated",people),Field10("Place IDs",games),Field10("Minutes",length),Field10("Break",pause)}},
    Row(A10("Build night",()=>{int len,gap;if(!int.TryParse(length.Text,out len)||!int.TryParse(pause.Text,out gap))return;string s=Plan105(people.Text,games.Text,len,gap);if(s==""){Say10("Enter two players and a place ID. Rounds 1–180 min, breaks 0–60.");return;}Put10("night.people",people.Text);Put10("night.games",games.Text);Put10("night.plan",s);R10();}),A10("Copy plan",()=>Copy(plan.Text)),A10("Share plan",()=>Share105("night","Game night",plan.Text))),plan,
    Wrap("Log points as name = score, one player per line."),votes,A10("Standings",()=>{Put10("night.scores",votes.Text);result.Text=String.Join("\n",Stock105(votes.Text).OrderByDescending(x=>x.Value).Select((p,i)=>(i+1)+"    "+p.Key+"    "+p.Value));}),result);
   var rounds=new WrapPanel();foreach(var id in Ids10(games.Text).Take(12))rounds.Children.Add(A10(Short10(NameOf(id),16),()=>Switch(11,id),155));b.Children.Add(rounds);
   var tags=Entry85(Get10("hours",Get10("interests")),null,320);
   Section85(b,"Drop in",Wrap("Share availability and comma-separated interests, time slots or play styles with your Space for 30 minutes. Match percentages use overlapping tags. Delete the post in Spaces to withdraw."),Row(tags,A10("Available",()=>{Put10("hours",tags.Text);Share105("availability","Open to play",tags.Text);}),A10("Refresh",RefreshSpace105)));
   long now=DateTimeOffset.UtcNow.ToUnixTimeSeconds();var posts=space10==null?new Post10[0]:space10.posts.Where(x=>x.state=="live").ToArray();
   foreach(var p in posts.Where(x=>x.kind=="availability"&&x.stamp>now-1800).GroupBy(x=>x.author).Select(x=>x.First()).OrderByDescending(x=>MatchRate105(tags.Text,x.body)).Take(12))b.Children.Add(Wrap(p.author+"    /    "+MatchRate105(tags.Text,p.body)+"% overlap     "+p.body));
   var locations=posts.Where(x=>x.kind=="presence"&&x.stamp>now-600&&x.title==Game95&&History.ValidJob(x.body)).GroupBy(x=>x.author).Select(x=>x.First()).ToList();
   bool split=locations.Select(x=>x.body).Distinct().Count()>1;
   Section85(b,split?"Party split detected":"Party check-in",Wrap("Last ten minutes for "+Game95+"   ·   "+locations.Count+" players checked in. Share your public instance ID only with trusted members. Check in again after moving."),Row(A10("Check in",()=>{if(InGame&&History.ValidJob(live.job))Share105("presence",live.place,live.job);else Say10("Join a public game first.");}),A10("Regroup",()=>{
    if(!Id10(Game95)||Locked||run.On||locations.Count<2){Say10("Wait for two confirmed check-ins and stop hopping.");return;}
    party9=Math.Min(100,locations.Count+(locations.Any(x=>x.author==space10.user)?0:1));groupGame9=groupPlace9=Game95;OpenGame(groupGame9);Open9(0);
   }),A10("Invite",()=>Switch(28)),A10("Refresh",RefreshSpace105)));
   foreach(var p in locations)b.Children.Add(GroupLine(T(p.author+"    /    "+p.body.Substring(0,8)),A10("Join",()=>Exact(p.title,p.body))));
   var title=Entry85("",null,200);var ids=Entry85(String.Join(",",opt.Fav.Take(20)),null,310);
   Section85(b,"Community collections",Wrap("Repost under the same name to update subscribers on refresh. Only the latest visible version is used."),new WrapPanel{Children={Field10("Collection name",title),Field10("Place IDs",ids),A10("Publish",()=>Share105("collection",title.Text,String.Join(",",Ids10(ids.Text)))),A10("Spaces",()=>Switch(14))}});
   var tracked=new HashSet<string>();
   foreach(var p in posts.Where(x=>x.kind=="collection").GroupBy(x=>x.author+"/"+x.title).Select(x=>x.First()).Take(20)){
    var key="shelf."+p.author+"/"+p.title;tracked.Add(key);bool on=Get10(key)!="";
    b.Children.Add(GroupLine(T(Short10(p.title+"   /   "+p.author)),A10(on?"Unsubscribe":"Subscribe",()=>{Put10(key,on?null:String.Join(",",Ids10(p.body)));R10();})));
    if(on)Shelf10(b,Ids10(p.body).Take(8).Select(Place10),4,ct);
   }
   foreach(var item in person10.store.Where(x=>x.Key.StartsWith("shelf.")&&!tracked.Contains(x.Key))){b.Children.Add(GroupLine(T(Short10(item.Key.Substring(6))),A10("Remove",()=>{Put10(item.Key,null);R10();})));Shelf10(b,Ids10(item.Value).Take(8).Select(Place10),4,ct);}
  }
  void Share105(string kind,string title,string text){
   if(space10==null){Say10("Connect to a private Space first.");return;}if(String.IsNullOrWhiteSpace(text)){Say10("Add content before sharing.");return;}
   PostSpace10(new Post10{kind=kind,title=title,body=text});
  }
  void RefreshSpace105(){if(space10!=null)_Send10("list",new Post10(),screen.Token);else Switch(14);}
 }
}
