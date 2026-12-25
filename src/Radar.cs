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
using System.Web.Script.Serialization;
using Path=System.IO.Path;
namespace Hopline {
 public class RadarGame{
  public string place,name;public long universe,updated,baseline,checkedAt;public bool publicServer,release,changed,waiting;
 }
 public sealed partial class Shell{
  long radarDue;bool checkingRadar;string radarNote="",radarDraft="",userDraft="",friendCursor="",nextFriend="";
  int exploreMode;Item sample;
  readonly Stack<string> friendBack=new Stack<string>();
  static long Stamp(string text){
   DateTime value;return DateTime.TryParse(text,null,System.Globalization.DateTimeStyles.RoundtripKind,out value)?value.ToUniversalTime().Ticks:0;
  }
  static string Calendar(long ticks){return ticks>0?new DateTime(ticks,DateTimeKind.Utc).ToLocalTime().ToString("MMM d, yyyy"): "Unknown";}
  void Track(string id,long universe=0,string title=null){
   if(id==null||History.Place(id)!=id){Note("Enter a Roblox game link or place ID.");return;}
   if(book.radar.All(x=>x.place!=id)){
    if(book.radar.Count>=40){Note("Radar holds up to 40 games.");return;}
    book.radar.Insert(0,new RadarGame{place=id,universe=universe,name=title??NameOf(id)});
    Checkpoint();radarDue=0;
   }
   radarDraft="";Desk(2);
  }
  void RadarTick(){
   if(db.background!=0&&!sleeping&&!preview&&book.radar.Count>0&&Now>=radarDue&&!checkingRadar&&!run.On&&!Locked&&!unavailable)CheckRadar();
  }
  async Task<Item> ResolveGame(string p,CancellationToken ct){
   var info=await Api("https://apis.roblox.com/universes/v1/places/"+p+"/universe",ct);
   var data=await Api("https://games.roblox.com/v1/games?universeIds="+info.universeId,ct);
   var game=data.data.First();game.universeId=info.universeId;game.genreL1=game.genre_l1;return game;
  }
  static bool ApplyRadar(RadarGame entry,Item data,long lastPlayed){
   bool was=entry.checkedAt!=0;bool pendingRelease=entry.waiting;
   long updated=Stamp(data.updated);bool active=data.playing>0;
   bool alert=((was||pendingRelease)&&!entry.publicServer&&active&&!entry.release)||(was&&updated>entry.updated&&updated>lastPlayed);
   if(!was)entry.baseline=lastPlayed>0?lastPlayed:updated;
   if((was||pendingRelease)&&!entry.publicServer&&active)entry.release=true;
   entry.waiting=!active;
   entry.name=data.name;entry.updated=updated;entry.checkedAt=DateTime.UtcNow.Ticks;entry.publicServer=active;
   entry.changed=updated>Math.Max(lastPlayed,entry.baseline);return alert;
  }
  async void CheckRadar(){
   if(checkingRadar||book.radar.Count==0||closing)return;
   checkingRadar=true;radarDue=Now+(db.background==1?1200000:600000);radarNote="Checking Roblox…";Redraw(2);
   try{
    int failures=0,alerts=0,checkedGames=0;string message="";
    foreach(var entry in book.radar.Where(x=>x.universe==0).ToArray()){
     if(closing||sleeping)return;
     try{entry.universe=(await Api("https://apis.roblox.com/universes/v1/places/"+entry.place+"/universe",CancellationToken.None)).universeId;}catch{failures++;entry.waiting=true;}
     await Task.Delay(250);
    }
    if(closing||sleeping)return;
    var watch=book.radar.Where(x=>x.universe>0).ToArray();
    if(watch.Length>0){
     var url="https://games.roblox.com/v1/games?universeIds="+String.Join(",",watch.Select(x=>x.universe).Distinct());
     answers.Remove(url);var all=await Api(url,CancellationToken.None);if(closing)return;
     foreach(var entry in watch){
      var data=all.data.FirstOrDefault(x=>x.id==entry.universe.ToString());
      if(data==null){failures++;entry.waiting=true;continue;}
      long last;book.seen.TryGetValue(entry.place,out last);
      if(data.playing>0&&!entry.publicServer){
       try{
        string key="https://games.roblox.com/v1/games/"+entry.place+"/servers/Public?sortOrder=Asc&limit=10&excludeFullGames=false";
        answers.Remove(key);var servers=await Api(key,CancellationToken.None);
        if(servers.data==null||!servers.data.Any(s=>History.ValidJob(s.id)))data.playing=0;
        await Task.Delay(150);
       }catch{failures++;data.playing=0;}
       if(closing||sleeping)return;
      }
      if(ApplyRadar(entry,data,last)){alerts++;message=data.name+(entry.release?" has public servers":" updated");}
      names[entry.place]=data.name;checkedGames++;
     }
    }
    if(alerts>0)Notify8(alerts>1?alerts+" radar alerts":message);
    radarNote="Checked "+checkedGames+" at "+DateTime.Now.ToString("HH:mm")+(failures>0?"   ·   "+failures+" unavailable":"");
    Checkpoint();
   }catch{radarNote="Roblox unavailable. Last known results kept.";}
   finally{checkingRadar=false;if(!closing&&!sleeping)Redraw(2);}
  }
  void RadarView(StackPanel body,CancellationToken ct){
   var input=FieldText(radarDraft);input.MaxLength=250;input.TextChanged+=delegate{radarDraft=input.Text;};
   var refresh=Act(checkingRadar?"Checking…":"Check now",CheckRadar,116);refresh.IsEnabled=!checkingRadar&&book.radar.Count>0;
   body.Children.Add(GridOf(true,new double[]{-1,132,142,120},input,Go("Watch ID",()=>Track(History.Place(input.Text)),114),Act("Watch current",()=>Track(place),130),refresh));
   body.Children.Add(Gap(Wrap("Paste a place ID or link. "+(db.background==0?"Manual checks only.":"Checks every "+(db.background==1?"20":"10")+" minutes while awake.")+" Release alerts look for public servers. Access can vary by account."),0,10,0,10));
   if(radarNote!="")body.Children.Add(Gap(T(radarNote,12,Tone),0,0,0,8));
   var tiles=new Dictionary<long,Border>();
   foreach(var row in book.radar.OrderByDescending(x=>x.changed||x.release).ToArray()){
    var a=row;var tile=Box(Ocean,10,Logo(22));tile.Height=tile.Width=54;
    if(a.universe>0)tiles[a.universe]=tile;
    long seen;book.seen.TryGetValue(a.place,out seen);
    bool changed=a.changed&&seen<a.updated;
    string tag=a.checkedAt==0?"Awaiting check":a.release?"Public servers":changed?"Updated":a.publicServer?"Active":"Watching";
    var ack=Act("Mark read",()=>{a.baseline=a.updated;a.release=a.changed=false;Checkpoint();Redraw(2);},105);ack.IsEnabled=changed||a.release;
    var line=GridOf(true,new double[]{68,-1,142,118,101,38},tile,Col(T(a.name,15,Ink,true),T("Updated "+Calendar(a.updated)+(seen>0?"   ·   Played "+Calendar(seen):""),12,Muted)),T(tag,13,changed||a.release?Green:Muted,true),ack,Act("Servers",()=>OpenGame(a.place)),Small("\uE711","Stop watching",()=>{book.radar.Remove(a);Checkpoint();Redraw(2);}));
    body.Children.Add(Gap(Box(Card,12,line,12),0,0,0,8));
   }
   Pictures(tiles,"games",ct);
   if(book.radar.Count==0)body.Children.Add(Gap(T("Watch a game here or from its details page.",18,Muted,true),0,20));
  }
  void RememberTaste(Item i,int value){
   if(value==0)db.taste.Remove(i.Key);else db.taste[i.Key]=value;
   if(!String.IsNullOrEmpty(i.genreL1))db.genres[i.Key]=i.genreL1;
   Save();RefreshHub();
  }
  void MoreLike(Item i){sample=i;exploreMode=1;Desk(3);}
  void FriendsPicks(string id){userDraft=id;friendCursor="";friendBack.Clear();exploreMode=0;Desk(3);}
  static readonly string[] traits={"cultivation","martial arts","open world","dungeon","tower defense","crafting","strategy","parkour","roleplay","tycoon","adventure","survival","horror","puzzle","sword","racing","shooter","fishing","boss","pvp","pve","quest","battle","building","exploration","upgrade","combat","collect","training"};
  static readonly HashSet<string> filler=new HashSet<string>("the and or for game sim simulator new with only update beta alpha release event season this that from free your play like experience games join group support code codes more roblox social follow discord players updates their have will into when where world tale welcome collect click become using about earn find build explore fight different other available through friends".Split(' '));
  static string[] Terms(string text){
   return System.Text.RegularExpressions.Regex.Matches((text??"").ToLowerInvariant(),@"[\p{L}0-9]{3,}").Cast<System.Text.RegularExpressions.Match>().Select(x=>x.Value).Where(x=>!filler.Contains(x)&&!char.IsDigit(x[0])).Distinct().Take(80).ToArray();
  }
  static string[] Traits(Item game){
   string source=((game.description??"")+" "+game.name).ToLowerInvariant();
   if(source.Contains("cultivat"))source+=" cultivation";
   if(source.Contains("martial"))source+=" martial arts";
   if(source.Contains("survive"))source+=" survival";
   return traits.Where(source.Contains).ToArray();
  }
  static string DnaHint(Item seed){
   var title=CleanName(seed.name);var titleTerms=Terms(title);
   var subject=Traits(seed).FirstOrDefault(t=>title.IndexOf(t,StringComparison.OrdinalIgnoreCase)>=0);
   if(subject!=null)return subject;
   return titleTerms.OrderByDescending(x=>x.Length).FirstOrDefault()??Traits(seed).FirstOrDefault()??(String.IsNullOrWhiteSpace(seed.genre_l2)?title:seed.genre_l2);
  }
  static int Similarity(Item seed,Item other){
   int score=0;if(!String.IsNullOrEmpty(seed.genre_l1)&&seed.genre_l1==other.genre_l1)score+=5;
   if(!String.IsNullOrEmpty(seed.genre_l2)&&seed.genre_l2==other.genre_l2)score+=5;
   if(seed.maxPlayers>0&&other.maxPlayers>0&&Math.Abs(seed.maxPlayers-other.maxPlayers)<=Math.Max(3,seed.maxPlayers/3))score+=2;
   score+=Math.Min(12,Terms(seed.description).Intersect(Terms(other.description)).Count()*2);
   score+=Terms(CleanName(seed.name)).Intersect(Terms(CleanName(other.name))).Count()*6;
   return score+3*Traits(seed).Intersect(Traits(other)).Count();
  }
  void ExploreView(StackPanel body,CancellationToken ct){
   body.Children.Add(Gap(Choices(new[]{"Friends’ favorites","Game DNA","Forgotten gems"},exploreMode,i=>{exploreMode=i;offset=0;Redraw(3);}),0,0,0,13));
   Inline85(body,3,"Identity, badges & private links","Compare public badges, verify a creator, save a private alias or server link.",panel=>Discover85(panel,ct));
   if(exploreMode==2){
    var old=book.seen.Where(x=>x.Value<DateTime.UtcNow.AddDays(-30).Ticks).OrderByDescending(x=>x.Value).Select(x=>x.Key);
    var list=old.Concat(opt.Recent.AsEnumerable().Reverse().Where(x=>!book.seen.ContainsKey(x))).Distinct().Where(x=>!db.hidden.Contains(x)).ToList();
    body.Children.Add(Gap(T("Last played 30+ days ago or from an older library without dates",13,Muted),0,0,0,12));
    foreach(var key in list.Skip(offset).Take(12)){
     var id=key;long last;book.seen.TryGetValue(id,out last);
     body.Children.Add(Gap(Box(Card,10,Pair(Col(T(NameOf(id),15,Ink,true),T((last==0?"Legacy entry":Calendar(last))+"    ·    "+Hours(id),12,Muted)),Row(Act("Game DNA",()=>{sample=null;seedId=id;exploreMode=1;Redraw(3);},113),Gap(Act("Servers",()=>OpenGame(id)),7))),12),0,0,0,7));
    }
    if(list.Count==0)body.Children.Add(T("No older games yet.",15,Ink));else PageButtons(body,list.Count,12);return;
   }
   if(exploreMode==0){
    var player=FieldText(userDraft);var pins=new WrapPanel();
    foreach(var pair in db.friends.Take(10)){var k=pair.Key;pins.Children.Add(Gap(Act(pair.Value,()=>FriendsPicks(k),146),0,7,6));}
    body.Children.Add(GridOf(true,new double[]{150,-1,146},T("Roblox user ID",13,Muted),player,Go("Load favorites",()=>FriendsPicks(player.Text.Trim()),134)));
    body.Children.Add(pins);long uid;
    if(!long.TryParse(userDraft,out uid)||uid<=0){body.Children.Add(Gap(Wrap("Choose a saved player, paste a Roblox user ID or use Public favorites on an avatar. Only public games are returned."),0,14));return;}
   }else{
    body.Children.Add(GroupLine(T(sample==null?"Use a selected game to find similar titles":sample.name,17,Ink,true),Act("Use current",()=>{sample=null;seedId=place;Redraw(3);},135)));
    if(sample==null&&seedId==null)seedId=place;
    if(sample==null&&seedId==null){body.Children.Add(Wrap("Choose Game DNA on a game’s details page first."));return;}
   }
   LoadExplore(body,ct);
  }
  string seedId;
  async void LoadExplore(StackPanel body,CancellationToken ct){
   var status=T("Loading…",13,Tone);body.Children.Add(Gap(status,0,10,0,12));
   try{
    Item[] games;
    if(exploreMode==0){
     long uid=long.Parse(userDraft);
     var page=await Api("https://games.roblox.com/v2/users/"+uid+"/favorite/games?accessFilter=Public&limit=10&sortOrder=Desc&cursor="+Enc(friendCursor),ct);ct.ThrowIfCancellationRequested();
     games=page.data??new Item[0];nextFriend=page.nextPageCursor;
     status.Text=games.Length==0?"No public favorites available.":"Public favorites   ·   "+uid;
     if(friendBack.Count>0||!String.IsNullOrEmpty(nextFriend)){
      var prev=Act("Previous",()=>{friendCursor=friendBack.Pop();Redraw(3);});prev.IsEnabled=friendBack.Count>0;
      var next=Act("Next",()=>{friendBack.Push(friendCursor);friendCursor=nextFriend;Redraw(3);});next.IsEnabled=!String.IsNullOrEmpty(nextFriend);
      body.Children.Add(Gap(Row(prev,Gap(next,7)),0,0,0,10));
     }
    }else{
     Item seed=await ResolveGame(sample!=null?sample.Key:seedId,ct);ct.ThrowIfCancellationRequested();
     string hint=DnaHint(seed);
     var data=await Api("https://apis.roblox.com/search-api/omni-search?searchQuery="+Enc(hint)+"&sessionId="+visit,ct);
     var ids=data.searchResults.SelectMany(x=>x.contents??new Item[0]).Where(x=>x.universeId>0&&x.universeId!=seed.universeId&&!x.isSponsored&&!db.hidden.Contains(x.Key)).Select(x=>x.universeId).Distinct().Take(32).ToArray();
     if(ids.Length==0){status.Text="No similar titles found.";return;}
     var page=await Api("https://games.roblox.com/v1/games?universeIds="+String.Join(",",ids),ct);
     games=page.data.Where(x=>!db.hidden.Contains(x.Key)&&!hype.IsMatch(x.name??"")&&(!db.taste.ContainsKey(x.Key)||db.taste[x.Key]>=0))
      .OrderByDescending(x=>Similarity(seed,x)).ThenByDescending(x=>x.playing).Take(12).ToArray();
     status.Text=CleanName(seed.name)+"    ·    "+seed.genre_l1+"   /   "+String.Join(" · ",Traits(seed).Take(4))+"   /   "+seed.maxPlayers+" seats";
    }
    ct.ThrowIfCancellationRequested();
    var tiles=new Dictionary<long,Border>();
    foreach(var x in games){
     long universe,p=x.rootPlaceId;
     if(!long.TryParse(x.id,out universe)||universe<=0)continue;
     if(p<=0&&x.rootPlace!=null)long.TryParse(x.rootPlace.id,out p);
     if(p<=0)continue;
     var game=new Item{name=x.name,universeId=universe,rootPlaceId=p,playerCount=x.playing,genreL1=x.genre_l1};
     var tile=Box(Ocean,10,Logo(22));tile.Width=tile.Height=60;tiles[universe]=tile;
     string meta=exploreMode==0?"Updated "+Calendar(Stamp(x.updated)):x.genre_l1+"  ·  "+x.maxPlayers+" seats  ·  "+String.Join(" / ",Traits(x).Take(3));
     body.Children.Add(Gap(Box(Card,11,GridOf(true,new double[]{73,-1,108,100},tile,Col(T(game.name,15,Ink,true),T(meta,12,Muted)),Act("Details",()=>SelectGame(game)),Go("Servers",()=>Servers(game,false),96)),10),0,0,0,7));
    }
    Pictures(tiles,"games",ct);
   }catch{if(!ct.IsCancellationRequested)status.Text="Could not load public results. Check the ID, privacy and connection.";}
  }
 }
}

