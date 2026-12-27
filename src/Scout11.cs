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
  static string Clean11(string name){
   return Regex.Replace(Regex.Replace((name??"").ToLowerInvariant(),@"\[[^]]{0,70}\]|\([^)]{0,70}\)",""),@"[^\p{L}\d]","");
  }
  static string Signals11(Item g,IEnumerable<Item> pool){
   var s=new List<string>();string n=Clean11(g.name);
   if(n.Length>3&&pool.Any(x=>x.Key!=g.Key&&Clean11(x.name)==n&&x.totalUpVotes>g.totalUpVotes))s.Add("similar title with more votes");
   if(Regex.IsMatch(g.name??"",@"(?i)free\s*robux|99[.,]9%|100% real|!!!+"))s.Add("promotional title");
   if(g.totalUpVotes+g.totalDownVotes>100&&g.Rating<50)s.Add("under 50% positive");
   if(g.totalUpVotes+g.totalDownVotes<15&&g.playerCount>5000)s.Add("few votes for current traffic");
   return String.Join("  /  ",s);
  }
  bool Suppressed11(Item i){return Get10("clean11")=="1"&&Signals11(i,library10)!="";}
  static string[] Traits11(Item g){
   string t=Text10(g);return new[]{"open world","cultivation","roguelike","permadeath","permanent","trading","economy","boss","co-op","pvp","pve","crafting","building","tycoon","sword","dungeon","story","quest","racing","roleplay","puzzle","obby","horror","survival","fishing","farming","strategy","parkour"}.Where(x=>Has10(t,x)).ToArray();
  }
  static string Health11(Item g){
   int votes=g.totalUpVotes+g.totalDownVotes;DateTime updated;double days;
   bool known=DateTime.TryParse(g.updated,out updated);days=known?Math.Max(0,(DateTime.Now-updated).TotalDays):0;
   string age=known?((int)days)+" days since update":"update age unknown";
   if(votes<25||!known)return "Insufficient evidence   /   "+age;
   int health=(int)Math.Round(.6*g.Rating+25*Math.Exp(-days/100)+15*Math.Min(1,Math.Log10(1+Math.Max(g.playing,g.playerCount))/4));
   return health+"/100   ·   "+g.Rating+"% positive   ·   "+age;
  }
  void Inspect11(StackPanel b,Item g){
   string id=g.Key,other=Get10("compare11");var traits=Traits11(g);
   Section85(b,"Game DNA",Wrap(String.Join("   /   ",traits)+"\n"+Health11(g)),new WrapPanel{Children={A10("Save to compare",()=>{Put10("compare11",id);Say10("Open another game to compare.");},150),A10("Compare",()=>Switch(44,id)),A10("Guides",()=>Switch(49,id)),A10("Economy",()=>Switch(50,id)),A10("Game feed",()=>Switch(43,id))}});
  }
  static double[] Print11(BitmapSource image){
   if(image.PixelWidth>8192||image.PixelHeight>8192||(long)image.PixelHeight*image.PixelWidth>24000000)throw new IOException();
   var scaled=new TransformedBitmap(image,new ScaleTransform(8d/image.PixelWidth,8d/image.PixelHeight));
   var bitmap=new FormatConvertedBitmap(scaled,PixelFormats.Bgr32,null,0);byte[] bytes=new byte[256];bitmap.CopyPixels(bytes,32,0);
   return Enumerable.Range(0,64).Select(k=>(bytes[4*k]+bytes[4*k+1]*2+bytes[4*k+2])/4.0).ToArray();
  }
  static double[] Finger11(string file){
   if(new FileInfo(file).Length>16000000)throw new IOException();
   using(var stream=File.OpenRead(file)){var bitmap=new BitmapImage();bitmap.BeginInit();bitmap.CacheOption=BitmapCacheOption.OnLoad;bitmap.DecodePixelWidth=96;bitmap.StreamSource=stream;bitmap.EndInit();return Print11(bitmap);}
  }
  static double Distance11(double[] a,double[] b){return Math.Sqrt(a.Zip(b,(x,y)=>(x-y)*(x-y)).Average());}
  void FindImage11(StackPanel b,CancellationToken ct){
   var matches=new StackPanel();
   Section85(b,"Find a game by image",Wrap("Compare a local screenshot with game icons saved by Channels. Visual similarity is approximate. No image is uploaded."),A10("Choose image",async()=>{
    string f=Pick95("Image|*.jpg;*.png;*.bmp");if(f==null)return;matches.Children.Clear();
    var folder=Path.Combine(history.folder,"Art105");
    try{var list=await Task.Run(()=>{var target=Finger11(f);var ranks=new Dictionary<string,double>();if(Directory.Exists(folder))foreach(var path in Directory.GetFiles(folder,"*.jpg").Take(96)){
     ct.ThrowIfCancellationRequested();string key=Path.GetFileName(path).Split('-')[0];if(!Id10(key))continue;try{double val=Distance11(target,Finger11(path));if(!ranks.ContainsKey(key)||val<ranks[key])ranks[key]=val;}catch{}
    }return ranks.OrderBy(x=>x.Value).Take(4).ToList();},ct);ct.ThrowIfCancellationRequested();
    if(list.Count==0)matches.Children.Add(Wrap("Open game details to build a local image index first."));
    else Shelf10(matches,list.Select(x=>Place10(x.Key)),4,ct);
    }catch{if(!ct.IsCancellationRequested)Say10("Couldn’t read this image.");}
   },145),matches);
  }
  async Task Facts11(StackPanel b,string key,CancellationToken ct){
   if(!Id10(key))return;
   var g=Place10(key);if(!preview)try{var r=await ResolveGame(key,ct);r.rootPlaceId=long.Parse(key);r.totalUpVotes=g.totalUpVotes;r.totalDownVotes=g.totalDownVotes;g=r;}catch{ct.ThrowIfCancellationRequested();}
   var price=Wrap("No public pass data.",240);
   Section85(b,g.name??key,Wrap(Health11(g)+"\n"+String.Join(" · ",Traits11(g))+"\n"+Math.Max(g.playing,g.playerCount).ToString("N0")+" playing    /    "+g.maxPlayers+" max    /    "+g.visits.ToString("N0")+" visits",155),price,A10("Open game",()=>Switch(11,key)));
   if(g.universeId<1)return;
   var r1=await Try10("https://apis.roblox.com/game-passes/v1/universes/"+g.universeId+"/game-passes?passView=Full&pageSize=10",ct);
   var passes=r1.gamePasses??new Item[0];if(passes.Length==0)return;
   price.Text=passes.Length+" listed passes   /   "+passes.Where(x=>x.price.HasValue).Sum(x=>(long)x.price.Value)+" R$ in visible prices\n"+String.Join("\n",passes.Select(x=>(Regex.IsMatch(x.name??"","boost|double|damage|xp|2x|power|speed",RegexOptions.IgnoreCase)?"Possible advantage":Regex.IsMatch(x.name??"","skin|color|outfit|emote",RegexOptions.IgnoreCase)?"Cosmetic wording":"Unclassified")+"   ·   "+Short10(x.name,29)+"    "+(x.price.HasValue?x.price+" R$":"—")));
  }
  async Task Scout11(StackPanel b,int id,string q,CancellationToken ct){
   if(id==43){VideoFeed11(b,q,ct);return;}
   var a=Entry85(Get10("compare11",opt.Recent.FirstOrDefault()??""),null,155);var z=Entry85(Id10(q)?q:Get10("other11"),null,155);
   var report=new Grid();var left=new StackPanel();var right=new StackPanel();var grid=GridOf(true,new double[]{-1,-1},Gap(left,0,0,8),right);
   Section85(b,"Compare two experiences",Wrap("Health weights votes 60%, update recency 25% and current population 15%. Pass classifications are name-based estimates from the first ten results."),Row(Field10("First place ID",a),Field10("Second place ID",z),Go("Compare",()=>{if(Id10(a.Text)&&Id10(z.Text)){Put10("compare11",a.Text);Put10("other11",z.Text);Switch(44,z.Text);}else Say10("Enter two numeric place IDs.");})),grid);
   var tags=Entry85(Get10("dna11"),null,340);var rows=new StackPanel();
   Action search=()=>{rows.Children.Clear();var list=library10.Where(x=>Tags105(tags.Text).All(t=>Has10(Text10(x),t))).ToList();
    foreach(var item in list.OrderByDescending(x=>x.playerCount).Take(50)){
     var reason=Signals11(item,library10);if(Get10("clean11")=="1"&&reason!="")continue;
     rows.Children.Add(GroupLine(Col(T(Short10(item.name,40),15,Ink,true),T(Short10(String.Join("  /  ",Traits11(item)),55),12,Ice11),T(Short10(reason,58),12,Amber11)),Row(A10("Pick",()=>z.Text=item.Key,76),A10("Open",()=>Game10(item),82))));
    }if(rows.Children.Count==0)rows.Children.Add(Wrap("No matching descriptions in the current selection."));};
   Section85(b,"Mechanics search",Wrap("Separate terms with commas. The optional filter hides weaker title duplicates, promotional wording, poor ratings and unusual vote counts in Home and Find games."),new WrapPanel{Children={tags,A10("Scan",async()=>{
    Put10("dna11",tags.Text);try{var list=await Games10("",ct);var data=await Try10("https://games.roblox.com/v1/games?universeIds="+String.Join(",",list.Take(40).Select(x=>x.universeId)),ct);ct.ThrowIfCancellationRequested();
     foreach(var x in list.Take(40)){var r=(data.data??new Item[0]).FirstOrDefault(t=>t.id==x.universeId.ToString());if(r!=null){x.description=r.description;x.updated=r.updated;x.genreL1=r.genre_l1;}}
     search();}catch{if(!ct.IsCancellationRequested)Say10("Scan unavailable.");}}),Field10("Filter flagged games",Toggle(Get10("clean11")=="1",v=>{Put10("clean11",v?"1":null);search();}))}},rows);
   FindImage11(b,ct);if(library10.Count>0)search();
   if(Id10(z.Text))await Task.WhenAll(Facts11(left,a.Text,ct),Facts11(right,z.Text,ct));
  }
 }
}
