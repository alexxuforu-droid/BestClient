using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Path=System.IO.Path;
namespace Hopline {
 public sealed partial class Shell{
  readonly List<Item> shelf9=new List<Item>();
  readonly List<Item> queue9=new List<Item>();
  int minutes9=15;
  string find9="",lastVisitJob9;
  Visit9 playing9;
  void Log9(int seconds){
   if(!InGame){lastVisitJob9=null;playing9=null;return;}
   if(lastVisitJob9!=live.job){
    playing9=new Visit9{game=live.place};lastVisitJob9=live.job;
    nine.log.Insert(0,playing9);if(nine.log.Count>300)nine.log.RemoveRange(300,nine.log.Count-300);
   }
   playing9.end=DateTime.UtcNow.Ticks;playing9.seconds+=seconds;
  }
  static string Family9(string name){
   var clean=System.Text.RegularExpressions.Regex.Replace((name??"").ToLowerInvariant(),@"\[[^\]]*\]|\([^)]*\)|[^\p{L}\s]"," ");
   return string.Join(" ",clean.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries).Take(3));
  }
  static string Maker9(Item x){
   return x.creator!=null?(x.creator.type??"")+":"+(x.creator.id??x.creator.name):x.creatorName;
  }
  bool Hidden9(Item x){
   if(x==null||x.rootPlaceId<=0||db.hidden.Contains(x.Key))return true;
   string maker;if(!nine.creators.TryGetValue(x.Key,out maker))maker=Maker9(x);
   string alias;if(maker!=null&&(nine.hiddenCreators.Contains(maker)||nine.aliases.TryGetValue(maker,out alias)&&nine.hiddenCreators.Contains(alias))||nine.series.Contains(Family9(x.name)))return true;
   long until;if(!nine.snooze.TryGetValue(x.Key,out until))return false;
   if(until>0)return until>DateTime.UtcNow.Ticks;
   string was;
   return string.IsNullOrEmpty(x.updated)||!nine.changed.TryGetValue(x.Key,out was)||was==x.updated;
  }
  int Score9(Item x){
   if(string.IsNullOrEmpty(x.genreL1))return 0;
   return db.taste.Where(k=>k.Value>0&&k.Key!=x.Key).Take(200).Count(k=>db.genres.ContainsKey(k.Key)&&db.genres[k.Key]==x.genreL1);
  }
  List<Item> Feed9(List<Item> list){
   shelf9.Clear();
   foreach(var x in list.Take(120)){
    shelf9.Add(new Item{rootPlaceId=x.rootPlaceId,name=x.name,universeId=x.universeId,genreL1=x.genreL1,updated=x.updated,creatorName=Maker9(x),playerCount=x.playerCount});
   }
   return list.Where(x=>!Hidden9(x)).ToList();
  }
  void Detail9(StackPanel b,Item x,Item detail){
   string id=x.Key,maker=Maker9(detail),family=Family9(x.name);
   if(!string.IsNullOrEmpty(maker))nine.creators[id]=maker;
   if(!String.IsNullOrEmpty(detail.updated))nine.changed[id]=detail.updated;
   var actions=Row();
   Action<string,Action> option=(title,run)=>actions.Children.Add(Do9(title,()=>{run();Save();selected=null;RefreshHub();},136));
   if(!string.IsNullOrEmpty(maker))option("Hide creator",()=>{if(!nine.hiddenCreators.Contains(maker))nine.hiddenCreators.Add(maker);if(detail.creator!=null&&!String.IsNullOrWhiteSpace(detail.creator.name))nine.aliases[detail.creator.name]=maker;});
   if(family.Length>=4)option("Hide series",()=>{if(!nine.series.Contains(family))nine.series.Add(family);});
   option("Hide for a week",()=>nine.snooze[id]=DateTime.UtcNow.AddDays(7).Ticks);
   if(!string.IsNullOrEmpty(detail.updated))option("Until update",()=>nine.snooze[id]=-1);
   actions.Children.Add(Do9("Manage rules",()=>Open9(1)));
   b.Children.Add(Gap(actions,0,9));
  }
  void Discover9(StackPanel b,CancellationToken ct){
   var m=Entry85(minutes9.ToString(),null,78);
   var plan=new StackPanel();
   foreach(var g in nine.log.Where(x=>x!=null&&x.game!=null&&x.seconds>=30).GroupBy(x=>x.game)
    .Select(x=>new{game=x.Key,count=x.Count(),duration=Plan9.Typical(x.Select(v=>v.seconds))+Travel9(x.Key)})
    .Where(x=>x.duration<=minutes9*60).OrderByDescending(x=>x.count).Take(5)){
     var id=g.game;plan.Children.Add(GroupLine(Col(T(NameOf(id),14,Ink,true),T(Duration(g.duration)+" per visit   ·   "+g.count+" samples"+(g.count<3?"   limited data":"")+(Travel9(id)==0?"   load unknown":""),12,Muted)),Act("Servers",()=>OpenGame(id))));
   }
   if(plan.Children.Count==0)plan.Children.Add(Wrap("No matching visits yet. Sessions over 30 seconds in this version build this list."));
   Section85(b,"What fits today?",Row(Label85("Minutes",m),Gap(Go("Find games",()=>{int n;if(int.TryParse(m.Text,out n)&&n>=1&&n<=720){minutes9=n;Refresh9();}else Report9("Enter 1 to 720 minutes.");}),10)),plan);
   var deck=new StackPanel();
   foreach(var g in queue9.ToArray())deck.Children.Add(GroupLine(T(g.name,14,Ink,true),Row(Do9("Play",()=>Servers(g,true),80),Do9("Keep",()=>{if(!opt.Fav.Contains(g.Key))Favorite(g.Key);queue9.Remove(g);Refresh9();},75),Do9("Skip",()=>{queue9.Remove(g);Refresh9();},75),Do9("Hide similar",()=>{
    string f=Family9(g.name);if(f.Length<4){Report9("This title is too short to match safely.");return;}if(!nine.series.Contains(f))nine.series.Add(f);queue9.RemoveAll(x=>Family9(x.name)==f);Save();Refresh9();
   }))));
   Section85(b,"Try three",Wrap("Uses the latest discovery results. Explicit likes boost other games in the same genre."),Row(Do9("Build queue",()=>{
    queue9.Clear();queue9.AddRange(shelf9.Where(x=>!Hidden9(x)&&!book.seen.ContainsKey(x.Key)&&!opt.Fav.Contains(x.Key)&&!db.taste.ContainsKey(x.Key)).OrderByDescending(Score9).ThenBy(x=>Guid.NewGuid()).Take(3));if(queue9.Count==0)Report9("Browse Discover to load unfamiliar games.");Refresh9();
   }),Do9("Browse",()=>Switch(1))),deck);
   var stable=new StackPanel();
   foreach(var entry in db.trend.Where(x=>Plan9.Stable(x.Value)).Take(6)){
    string id=entry.Key;stable.Children.Add(GroupLine(T(NameOf(id)+"   ·   "+Plan9.Typical(entry.Value)+" typical players",14,Ink),Act("Open",()=>OpenGame(id))));
   }
   if(stable.Children.Count==0)stable.Children.Add(Wrap("Check game details on three or more visits to find games with steady activity."));
   var changes=new StackPanel();Section85(b,"Small and steady",stable);
   Section85(b,"Since your last visit",Wrap("Check up to 12 recently played or snoozed games. The experience page may have developer notes."),Do9("Check updates",()=>CatchUp9(changes,ct),148),changes);
   var query=Entry85(find9,null,270);var matchList=new StackPanel();
   foreach(var v in nine.log.Where(x=>x!=null&&x.game!=null&&x.end>0&&x.end<DateTime.MaxValue.Ticks)){
    string date=new DateTime(v.end,DateTimeKind.Utc).ToLocalTime().ToString("yyyy-MM-dd MMM d HH:mm");
    if((date+" "+v.note+" "+NameOf(v.game)).IndexOf(find9,StringComparison.OrdinalIgnoreCase)<0)continue;
    var memo=Entry85(v.note,null,225);memo.MaxLength=160;
    matchList.Children.Add(GroupLine(Col(T(NameOf(v.game),14,Ink,true),T(date+"   ·   "+Duration(v.seconds),12,Muted)),Row(memo,Gap(Do9("Save note",()=>{v.note=memo.Text;Save();Report9("Note saved.");},100),8),Do9("Open",()=>OpenGame(v.game),72))));
    if(matchList.Children.Count==10)break;
   }
   Section85(b,"Play diary",Row(Label85("Game, date, friend or note",query),Gap(Do9("Search",()=>{find9=query.Text.Trim();Refresh9();}),10)),Wrap("Record who you played with in the note field. Showing the ten newest matches."),matchList);
   var rules=new StackPanel();
   foreach(var rule in nine.series.Concat(nine.hiddenCreators).ToList())rules.Children.Add(GroupLine(T(rule,14,Ink),Act("Unhide",()=>{nine.series.Remove(rule);nine.hiddenCreators.Remove(rule);foreach(var key in nine.aliases.Where(x=>x.Value==rule).Select(x=>x.Key).ToList())nine.aliases.Remove(key);Save();Refresh9();})));
   foreach(string id in nine.snooze.Keys.ToList())rules.Children.Add(GroupLine(T(NameOf(id)+(nine.snooze[id]<0?"    ·   until update":"    ·   snoozed"),14,Ink),Act("Wake",()=>{nine.snooze.Remove(id);Save();Refresh9();})));
   Section85(b,"Hidden creators, series and games",Wrap("Series use the first three normalized title words. You can reverse a rule here."),rules);
  }
  async void CatchUp9(StackPanel output,CancellationToken ct){
   output.Children.Clear();var state=Wrap("Checking…");output.Children.Add(state);
   int failures=0,checkedCount=0;
   foreach(string id in nine.snooze.Keys.Concat(book.seen.OrderByDescending(x=>x.Value).Select(x=>x.Key)).Distinct().Where(x=>History.Place(x)==x).Take(12).ToArray()){
    try{
     var u=await Api("https://apis.roblox.com/universes/v1/places/"+id+"/universe",ct);
     var x=(await Api("https://games.roblox.com/v1/games?universeIds="+u.universeId,ct)).data.First();
     ct.ThrowIfCancellationRequested();DateTimeOffset stamp;string old;long last,until;
     if(!DateTimeOffset.TryParse(x.updated,out stamp)){failures++;continue;}
     checkedCount++;
     bool wake=nine.snooze.TryGetValue(id,out until)&&((until<0&&nine.changed.TryGetValue(id,out old)&&old!=x.updated)||(until>0&&until<DateTime.UtcNow.Ticks));
     if(wake)nine.snooze.Remove(id);
     if(wake||book.seen.TryGetValue(id,out last)&&stamp.UtcTicks>last)output.Children.Add(GroupLine(T(x.name+"   ·   "+stamp.LocalDateTime.ToString("d"),14,Ink),Act("Game page",()=>External("games/"+id))));
    }catch(OperationCanceledException){return;}catch{failures++;}
   }
   if(ct.IsCancellationRequested)return;
   state.Text=checkedCount+" checked   ·   "+(output.Children.Count-1)+" changed or awake   ·   "+failures+" unavailable";Save();
  }
 }
}
