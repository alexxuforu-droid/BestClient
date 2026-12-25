using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
namespace Hopline {
 public sealed partial class Shell{
  bool tuning;
  static readonly Regex hype=new Regex(@"\b(brain\s*rot|brainrots|skibidi|be a cheater|troll obby|admin troll|free\s*(ugc|robux|admin)|robux|clicker|clicking|incremental|rng|afk|rebirth|escape\s+(the\s+)?(tsunami|flood)|grow\s+(a|an)|steal\s+(a|an)|snipe\s+for|spin\s+for|troll\s+tower|obby\s+for|every\s+second|tap\s+to|admin\s+abuse|99\s*%\s*fail|1\s*million|merge\s+(a|an))\b",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
  static string CleanName(string name){
   var s=Regex.Replace(name??"", @"\[[^]]{0,45}\]|\((?:update|xmas|upd|event|christmas)[^)]{0,28}\)|[\uD800-\uDBFF][\uDC00-\uDFFF]|[\u2600-\u27BF\uFE0F]", " ",RegexOptions.IgnoreCase);
   return Regex.Replace(s,@"\s+"," ").Trim(' ','!','-','|',':');
  }
  static List<Item> Curate(List<Item> list,DeskData prefs,IEnumerable<string> favorites,Dictionary<string,int> meaningful=null){
   var affinity=new Dictionary<string,double>();
   foreach(var game in list)if(!String.IsNullOrEmpty(game.genreL1)&&(prefs.taste.ContainsKey(game.Key)||meaningful!=null&&meaningful.ContainsKey(game.Key)))prefs.genres[game.Key]=game.genreL1;
   foreach(var pair in prefs.genres){
    int vote=0,played=0;prefs.taste.TryGetValue(pair.Key,out vote);if(meaningful!=null)meaningful.TryGetValue(pair.Key,out played);
    double n;affinity.TryGetValue(pair.Value,out n);affinity[pair.Value]=n+vote*4+(vote<0?0:Math.Min(4,Math.Log10(1+played/60.0)*2));
   }
   var muted=(prefs.muted??"").Split(',').Select(s=>s.Trim()).Where(s=>s.Length>0).ToArray();
   var fav=new HashSet<string>(favorites);
   var likes=new HashSet<string>(list.Where(x=>fav.Contains(x.Key)).Select(x=>x.genreL1).Where(x=>x!=null));
   var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   var candidates=new List<Tuple<Item,double>>();
   foreach(var x in list){
    if(x.isSponsored||String.IsNullOrWhiteSpace(x.name)||prefs.hidden.Contains(x.Key))continue;
    var name=CleanName(x.name);var genre=x.genreL1??"";
    if(name.Length<2||muted.Any(m=>(x.name+" "+genre).IndexOf(m,StringComparison.OrdinalIgnoreCase)>=0))continue;
    double votes=(double)x.totalDownVotes+x.totalUpVotes;
    if(prefs.feed==2){if(seen.Add(name))candidates.Add(Tuple.Create(x,0d));continue;}
    int opinion;if(prefs.taste.TryGetValue(x.Key,out opinion)&&opinion<0)continue;
    if(votes<(prefs.feed==1?150:500)||x.Rating<(prefs.feed==1?88:82)||x.playerCount<15||hype.IsMatch(name))continue;
    if(genre=="Shopping"||genre=="Entertainment"||genre=="Roleplay & Avatar Sim")continue;
    double score=100*(x.totalUpVotes+400)/(votes+500)+Math.Min(6,Math.Log10(votes))+(likes.Contains(genre)?5:0);
    if(genre=="RPG"||genre=="Adventure"||genre=="Strategy"||genre=="Action"||genre=="Shooter")score+=4;
    if(genre=="Simulation"||genre=="Obby & Platformer")score-=9;
    if(prefs.feed==1)score-=Math.Log10(1+x.playerCount)*3;
    double match;if(affinity.TryGetValue(genre,out match))score+=Math.Max(-9,Math.Min(9,match));
    if(fav.Contains(x.Key)||meaningful!=null&&meaningful.ContainsKey(x.Key))score-=6;
    candidates.Add(Tuple.Create(x,score));
   }
   if(prefs.feed==2)return candidates.Select(x=>x.Item1).ToList();
   var ordered=candidates.OrderByDescending(x=>x.Item2).Select(x=>x.Item1).Where(x=>seen.Add(CleanName(x.name))).ToList();
   var result=new List<Item>();
   while(ordered.Count>0){
    var counts=new Dictionary<string,int>();int start=result.Count;
    for(int pass=1;pass<=2&&result.Count-start<10;pass++){
     for(int n=0;n<ordered.Count&&result.Count-start<10;){
      var x=ordered[n];string g=x.genreL1??"Other";int count;counts.TryGetValue(g,out count);
      if(count>=pass){n++;continue;}
      result.Add(x);counts[g]=count+1;ordered.RemoveAt(n);
     }
    }
    if(result.Count-start<10&&ordered.Count>0)break;
   }
   return result;
  }
  FrameworkElement FeedControls(){
   var words=FieldText(db.muted??"");words.MaxLength=250;
   var modes=Choices(new[]{"Curated","Hidden gems","All trends"},db.feed,i=>{db.feed=i;offset=0;Save();RefreshHub();});
   var save=Go("Apply",()=>{db.muted=words.Text.Trim();tuning=false;offset=0;Save();RefreshHub();},84);
   var line=GridOf(true,new double[]{168,-1,96},T("Mute titles or genres",13,Ink,true),words,save);
   return Gap(Box(Card,12,Col(modes,Gap(line,0,10),GroupLine(T("Use commas. Learning ignores visits under two minutes.",12,Muted),Act("Reset votes",()=>{db.taste.Clear();Save();RefreshHub();},120))),12),0,0,0,12);
  }
  void HidePick(Item x){
   if(!db.hidden.Contains(x.Key))db.hidden.Add(x.Key);Save();RefreshHub();
   Note("Hidden. Restore hidden titles from Collection.");
  }
 }
}
