using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Threading;
using System.Threading.Tasks;
using System.Net.Http;
using System.Diagnostics;
using System.Web.Script.Serialization;
namespace Hopline {
 public class Item {
  public long[] assetIds;public string id;public long universeId,rootPlaceId,targetId,visits;
  public long? productId,priceInRobux;public Item[] priceDataPoints;public double value;public string date;public string badgeId,obj,assetType,itemTypeName,assetId,assetName,serialNumber,thumbnailUrl;public int? recentAveragePrice;public Item awardingUniverse,statistics;public double winRatePercentage;
  public string type;public string name,displayName,description,imageUrl,genreL1,updated,created,itemType,creatorName,sortDisplayName;
  public int playerCount,playing,totalUpVotes,totalDownVotes,maxPlayers,memberCount;
  public int? price;public bool isSponsored,unavailable10;
  public Item creator,rootPlace;public string genre_l1,genre_l2,nextPageCursor;
  public Item[] gamePasses,data,sorts,games,searchResults,contents,thumbnails;
  public string Key{get{return rootPlaceId.ToString();}}
  public int Rating{get{return (int)(100L*totalUpVotes/Math.Max(1,totalUpVotes+totalDownVotes));}}
 }
 public class DeskData{
  public Dictionary<string,string> friends=new Dictionary<string,string>(),groups=new Dictionary<string,string>(),folders=new Dictionary<string,string>(),reviews=new Dictionary<string,string>();
  public List<string> hidden=new List<string>(),later=new List<string>(),archive=new List<string>(),events=new List<string>();
  public Dictionary<string,int> time=new Dictionary<string,int>(),cart=new Dictionary<string,int>();
  public Dictionary<string,List<int>> trend=new Dictionary<string,List<int>>();
  public int laptop;
  public int art=1,ram=1,background=2;
  public bool sleep=true,merge=true,competitive85;
  public Dictionary<string,int> taste=new Dictionary<string,int>();
  public Dictionary<string,string> genres=new Dictionary<string,string>();
  public bool tray;public int feed;public string muted="";
  public string user="";public bool split,mask;
 }
 public sealed partial class Shell{
  DeskData db{get{return opt.desk;}}
  static readonly HttpClient net=new HttpClient(new HttpClientHandler{UseCookies=false,AutomaticDecompression=System.Net.DecompressionMethods.GZip|System.Net.DecompressionMethods.Deflate}){Timeout=TimeSpan.FromSeconds(12),MaxResponseContentBufferSize=6000000};
  static readonly SemaphoreSlim downloads=new SemaphoreSlim(4);
  readonly Dictionary<string,BitmapSource> covers=new Dictionary<string,BitmapSource>();
  readonly Dictionary<string,Tuple<DateTime,Item>> answers=new Dictionary<string,Tuple<DateTime,Item>>();
  readonly string visit=Guid.NewGuid().ToString();
  int section,offset,stamp,sortIndex,stars;
  string term="",genreFilter="";int minimum,maximum;
  readonly string[] pages={"For you","Discover","Friends","Avatar","Marketplace","Communities","Collection","Planner"};
  Item selected,compare;
  Border stage;CancellationTokenSource screen;
  static string Enc(string text){return Uri.EscapeDataString(text);}
  async Task<Item> Api(string url,CancellationToken ct){
   ct.ThrowIfCancellationRequested();
   if(client10.offline||preview)return await Cached10(url,ct);
   Tuple<DateTime,Item> pair;
   if(answers.TryGetValue(url,out pair)&&pair.Item1>DateTime.UtcNow)return pair.Item2;
   string raw;
   using(var response=await net.GetAsync(url,ct)){response.EnsureSuccessStatusCode();raw=await response.Content.ReadAsStringAsync();}

   Remember10(url,raw,ct);
   var item=await Task.Run(()=>new JavaScriptSerializer{MaxJsonLength=6000000}.Deserialize<Item>(raw),ct);
   ct.ThrowIfCancellationRequested();if(item.sorts!=null&&item.searchResults==null)foreach(var sort in item.sorts)foreach(var game in sort.games??new Item[0])game.description=null;
   
   answers[url]=Tuple.Create(DateTime.UtcNow.AddSeconds(90),item);TrimCache();return item;
  }
  async Task ArtFor(Border tile,string url,int size,CancellationToken ct){
   if(economy&&sleeping)return;
   Uri uri;
   if(!Uri.TryCreate(url,UriKind.Absolute,out uri)||uri.Scheme!="https"||!uri.Host.EndsWith(".rbxcdn.com",StringComparison.OrdinalIgnoreCase))return;
   string key=url+size;BitmapSource got;
   if(!covers.TryGetValue(key,out got)){
    await downloads.WaitAsync(ct);
    try{
     if(economy&&sleeping)return;
     byte[] data;
     data=await ImageBytes10(url,ct);
     got=await Task.Run(()=>{using(var mem=new MemoryStream(data)){
      var img=new BitmapImage();img.BeginInit();img.CacheOption=BitmapCacheOption.OnLoad;img.DecodePixelWidth=size;img.StreamSource=mem;img.EndInit();img.Freeze();return img;}},ct);
     ct.ThrowIfCancellationRequested();if(economy&&sleeping)return;covers[key]=got;TrimCache();
    }finally{downloads.Release();}
   }
   tile.Background=new ImageBrush(got){Stretch=Stretch.UniformToFill};if(tile.Child is Image)tile.Child=null;
  }
  async void Pictures(Dictionary<long,Border> tiles,string kind,CancellationToken ct){
   if(preview||tiles.Count==0||economy&&sleeping)return;
   try{
    string route=kind=="users"?"users/avatar-headshot?userIds=":kind=="avatar"?"users/avatar?userIds=":kind=="groups"?"groups/icons?groupIds=":kind=="market"?"assets?assetIds=":"games/icons?universeIds=";
    var list=await Api("https://thumbnails.roblox.com/v1/"+route+String.Join(",",tiles.Keys)+"&size="+(kind=="avatar"?"420x420":"150x150")+"&format=Png&isCircular=false",ct);
    await Task.WhenAll(list.data.Where(x=>tiles.ContainsKey(x.targetId)).Select(x=>ArtFor(tiles[x.targetId],x.imageUrl,kind=="avatar"?420:150,ct)));
   }catch(Exception ex){if(preview)Console.WriteLine(ex.Message);}
  }
  void External(string path){if(!preview)try{Process.Start(new ProcessStartInfo("https://www.roblox.com/"+path){UseShellExecute=true});}catch{Note("Unable to open Roblox.",true);}}
  void Switch(int i,string q=""){
   if(compact)Mini();
   if(i!=2)localList=false;
   if(client10.offline&&i==2)localList=true;
   if(i!=section){genreFilter="";minimum=maximum=stars=0;}section=i;term=q;offset=0;selected=null;sortIndex=0;
   if(view!=7)Nav(7);else {if(stage==null)Paint();else RefreshHub();}
  }
  void EndHub(){ResetScene10();ResetDesk();ReleaseAccount();if(screen!=null){screen.Cancel();screen.Dispose();screen=null;}stamp++;stage=null;homeHeader=null;}
  static TextBlock Wrap(string value,int height=75){var t=T(value,13,Muted);t.TextWrapping=TextWrapping.Wrap;t.MaxHeight=height;return t;}
  Button Go(string title,Action a,int width=120){return Btn(T(title,13,Dark,true),width,36,Accent,title,a,7);}
  void ToggleList(List<string> list,string id){if(!list.Remove(id))list.Insert(0,id);Save();RefreshHub();}
  string Stats(Item i){return (i.playerCount+i.playing).ToString("N0")+" playing"+(i.totalUpVotes+i.totalDownVotes>0?"   ·   "+i.Rating+"%":"");}
  void Servers(Item i,bool play){
   if(Locked||run.On){Note("Stop auto hop or wait for the pending request.");return;}
   names[i.Key]=i.name;follow=false;
   SetPlace(i.Key);
   if(play&&!preview){Request(null);}
  }
  void SelectGame(Item i){if(i==null)return;Game10(i);}
  void PageButtons(StackPanel body,int length,int size){
   var back=Act("Previous",()=>{offset-=size;RefreshHub();});back.IsEnabled=offset>0;
   var next=Act("Next",()=>{offset+=size;RefreshHub();});next.IsEnabled=offset+size<length;
   body.Children.Add(Gap(Pair(T(length+" results",12,Muted),Row(back,Gap(T((offset/size+1).ToString()),12,0,12),next)),0,10));
  }
  string Hours(string k){return (db.time.ContainsKey(k)?db.time[k]/60:0)+" min played";}
 }
}

