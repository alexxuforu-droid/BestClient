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
  FriendStatus[] snapshot10;DateTime snapshotTime10;
  Item focus10;int slide10;
  List<Item> library10=new List<Item>();
  string CachePath10(string key){
   if(key.Contains("get-sorts?"))key="home";
   using(var sha=SHA256.Create())return Path.Combine(history.folder,"Cache10",BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(key))).Replace("-","")+".cache");
  }
  static readonly object cacheGate10=new object();

  void CacheWrite10(string file,byte[] bytes){
   if(bytes.Length==0||bytes.Length>2500000)return;
   try{lock(cacheGate10){
    string folder=Path.GetDirectoryName(file);Directory.CreateDirectory(folder);
    if(File.Exists(file)&&File.GetLastWriteTimeUtc(file)>DateTime.UtcNow.AddMinutes(-20))return;
    long limit=disk11*1048576L;
    if(bytes.Length>limit)return;
    Prune11(folder,limit-bytes.Length,file);
    File.WriteAllBytes(file,bytes);
   }}catch{}
  }
  async void Remember10(string url,string raw,CancellationToken ct){
   if(preview||client10.offline||raw.Length>1600000||!new[]{"games.roblox.com/","badges.roblox.com/","thumbnails.roblox.com/","/places/","get-sorts?","catalog.roblox.com/"}.Any(url.Contains))return;
   var file=CachePath10(url);try{await Task.Run(()=>CacheWrite10(file,Encoding.UTF8.GetBytes(raw)),ct);}catch{}
  }
  async Task<Item> Cached10(string key,CancellationToken ct){
   var f=CachePath10(key);
   if(!File.Exists(f))throw new IOException("No saved copy yet.");
   return await Task.Run(()=>new JavaScriptSerializer{MaxJsonLength=6000000}.Deserialize<Item>(File.ReadAllText(f)),ct);
  }
  async Task<byte[]> ImageBytes10(string url,CancellationToken ct){
   var f=CachePath10(url);bool cached=client10.offline||preview;
   return await Task.Run(async ()=>{
    if(File.Exists(f)&&new FileInfo(f).Length<=2500000)return File.ReadAllBytes(f);
    if(cached)throw new IOException();
    using(var response=await net.GetAsync(url,ct)){response.EnsureSuccessStatusCode();var data=await response.Content.ReadAsByteArrayAsync();CacheWrite10(f,data);return data;}
   },ct);
  }
  async Task<List<Item>> Games10(string q,CancellationToken ct){
   string url=q==""?"https://apis.roblox.com/explore-api/v1/get-sorts?sessionId="+visit:"https://apis.roblox.com/search-api/omni-search?searchQuery="+Enc(q)+"&sessionId="+visit;
   if(preview)return library10.ToList();
   Item data;
   try{data=await Api(url,ct);}catch{ct.ThrowIfCancellationRequested();if(q!="")return library10.Where(x=>Has10(x.name,q)).ToList();data=null;}if(data==null)data=await Cached10(url,ct);
   ct.ThrowIfCancellationRequested();
   var games=(data.sorts??data.searchResults??new Item[0]).SelectMany(x=>x.games??x.contents??new Item[0]).Where(x=>x.rootPlaceId>0&&x.universeId>0&&!x.isSponsored&&!Hidden9(x)).GroupBy(x=>x.rootPlaceId).Select(x=>x.First()).Take(120).ToList();
   if(q==""){library10=games;Feed9(games);}
   return games;
  }
  Item Place10(string id){
   return library10.FirstOrDefault(x=>x.Key==id)??new Item{rootPlaceId=long.Parse(id),name=NameOf(id)};
  }
  void Game10(Item x){focus10=x;Switch(11,x.Key);}
  ContextMenu GameMenu10(Item item){
   var menu=Menu10("Open in new tab",()=>NewTab10(11,item.Key));
   Add10(menu,"View servers",()=>Servers(item,false));Add10(menu,"Copy invitation",()=>Copy("https://www.roblox.com/games/"+item.Key));
   Add10(menu,"Game channel",()=>Switch(35,item.Key));Add10(menu,"Attach hover clip",()=>Attach105(item.Key));Add10(menu,opt.Fav.Contains(item.Key)?"Remove favorite":"Favorite",()=>Favorite(item.Key));Add10(menu,"Windows shortcut",()=>Shortcut10(item));return menu;
  }
  void Heading10(StackPanel body,string title,string action,Action run){
   body.Children.Add(Gap(Pair(T(title,21,Ink,true),Btn(Row(T(action,13,Tint10,true),Gap(Glyph("\uE76C",11,Tint10),9)),135,32,Ghost,action,run)),0,18,0,10));
  }
  static double Gem10(Item i){
   double votes=(double)i.totalDownVotes+i.totalUpVotes;
   return (i.totalUpVotes+8)/(votes+12)*Math.Log(1+Math.Min(5000,Math.Max(0,i.playerCount)))/Math.Log(20+Math.Max(0,i.visits));
  }
  int Interest10(Item i){
   return Score9(i)+Get10("interests").Split(',').Count(x=>x!=""&&Has10((i.name??"")+" "+i.genreL1+" "+i.description,x))*4;
  }
  static readonly Brush[] skies10=new Brush[8];
  static Brush Sky10(long id){
   int style=(int)(id%8);if(style<0)style=0;
   if(skies10[style]!=null)return skies10[style];
   var colors=new[]{"#62DDFF","#FF8DAD","#F4B870","#8D82FF","#67FFE3","#A1D5FF","#EE8CFF","#FFC47F"};
   var sky=new[]{"#112966","#4A1A50","#703C4A","#201353","#0B3849","#19354A","#402471","#7F3349"};
   var rand=new Random(style+302);var group=new DrawingGroup();var hue=B(colors[style]);var dark=B(sky[style]);
   using(var d=group.Open()){
    d.PushClip(new RectangleGeometry(new Rect(0,0,320,160)));
    d.DrawRectangle(new LinearGradientBrush(dark.Color,hue.Color,72),null,new Rect(0,0,320,160));
    for(int j=0;j<33;j++){double r=rand.NextDouble()*.93;d.DrawEllipse(B("#AAFFFFFF"),null,new Point(rand.Next(320),rand.Next(93)),r,r);}
    var c=new Point(rand.Next(72,246),rand.Next(40,78));double radius=rand.Next(24,56);
    d.DrawEllipse(new RadialGradientBrush(B("#75FFFFFF").Color,B("#00FFFFFF").Color),null,c,2*radius,2*radius);
    d.DrawEllipse(new LinearGradientBrush(B("#F8FDFF").Color,hue.Color,65),null,c,radius,radius);
    if(style%2==0){d.PushTransform(new RotateTransform(-18,c.X,c.Y));d.DrawEllipse(null,new Pen(B("#CCFFFFFF"),2),c,radius*1.65,radius*.21);d.Pop();}
    for(int layer=0;layer<4;layer++){
     var path=new StreamGeometry();using(var pen=path.Open()){
      pen.BeginFigure(new Point(0,160),true,true);double y=92+layer*16;
      for(int x=0;x<320;){int span=rand.Next(26,74);double end=rand.Next(51,109)+layer*16;
       for(int dx=0;dx<span;dx+=3)pen.LineTo(new Point(x+dx,y+(end-y)*dx/span+rand.Next(5)),true,false);
       x+=span;y=end;}
      pen.LineTo(new Point(320,160),true,false);}
     d.PushOpacity(.46+layer*.17);d.DrawGeometry(layer<2?dark:B("#08122C"),null,path);d.Pop();
    }d.Pop();
   }
   var brush=new DrawingBrush(group){Stretch=Stretch.UniformToFill};brush.Freeze();return skies10[style]=brush;
  }
  void Shelf10(StackPanel body,IEnumerable<Item> entries,int count,CancellationToken ct){
   var tiles=new List<Tuple<Item,Border>>();var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=count};int n=0;
   foreach(var row in entries.Take(count*4)){
    Item g=row;var tile=Box("#1A2944",14,null);tile.Height=count==4?121:136;tile.ClipToBounds=true;
    tile.Background=Blend("#223047","#151726",32);
    tile.Child=Glyph("\uE7FC",25,Muted);tiles.Add(Tuple.Create(g,tile));
    string meta=g.playerCount+g.playing>0?Stats(g):Hours(g.Key);
    var content=Col(tile,Gap(T(g.name??NameOf(g.Key),14,Ink,true),1,9),Gap(T(meta,12,Muted),1,3));
    var btn=Btn(content,0,tile.Height+54,Ghost,g.name??g.Key,()=>Game10(g),14);Fill10(btn);btn.ContextMenu=GameMenu10(g);Preview105(btn,tile,g.Key,ct);
    grid.Children.Add(Gap(btn,0,0,14,10));n++;
   }
   if(n==0){body.Children.Add(Wrap("No matching experiences."));return;}
   body.Children.Add(Gap(grid,0,0,-14));GameArt11(tiles,384,ct);
  }
  readonly SemaphoreSlim coverSlots11=new SemaphoreSlim(3);
  static string PickArt11(Item result,long universe,bool icon){
   if(result==null||result.data==null||universe<=0)return null;
   var match=result.data.FirstOrDefault(x=>x!=null&&(icon?x.targetId:x.universeId)==universe);
   if(match==null)return null;
   if(icon)return match.imageUrl;
   var pic=(match.thumbnails??new Item[0]).FirstOrDefault(t=>t!=null&&!String.IsNullOrEmpty(t.imageUrl));
   return pic==null?null:pic.imageUrl;
  }
  async Task LoadArt11(Item game,Border tile,int width,CancellationToken ct){
   await coverSlots11.WaitAsync(ct);
   try{
    if(game.universeId<=0&&Id10(game.Key)){
     var lookup=await Api("https://apis.roblox.com/universes/v1/places/"+game.Key+"/universe",ct);
     if(lookup!=null)game.universeId=lookup.universeId;
    }
    long uid=game.universeId;if(uid<=0)return;
    for(int attempt=0;attempt<2;attempt++){
     ct.ThrowIfCancellationRequested();
     try{
      bool icon=attempt==1;
      string route=icon?"icons?universeIds="+uid+"&size=512x512":"multiget/thumbnails?universeIds="+uid+"&countPerUniverse=1&size=768x432";
      string url=PickArt11(await Api("https://thumbnails.roblox.com/v1/games/"+route+"&format=Png&isCircular=false",ct),uid,icon);
      if(String.IsNullOrEmpty(url))continue;
      await ArtFor(tile,url,width,ct);ct.ThrowIfCancellationRequested();
      if(tile.Background is ImageBrush){if(tile.Child is TextBlock)tile.Child=null;return;}
     }catch(OperationCanceledException){throw;}catch(Exception){}
    }
   }catch(Exception){}finally{coverSlots11.Release();}
  }
  async void GameArt11(List<Tuple<Item,Border>> tiles,int width,CancellationToken ct){
   if(preview||view==7&&section==0&&Get10("autocovers11")=="off")return;
   try{await Task.WhenAll(tiles.Select(p=>LoadArt11(p.Item1,p.Item2,width,ct)));}catch(OperationCanceledException){}
  }
  Border serverArt11;
  string serverArtKey11;
  CancellationTokenSource bannerToken11;
  void ForgetBanner11(){
   if(bannerToken11!=null){bannerToken11.Cancel();bannerToken11.Dispose();bannerToken11=null;}
   serverArt11=null;serverArtKey11=null;
  }
  FrameworkElement GameBanner11(FrameworkElement text){
   var key=place+"|"+client10.offline;
   if(serverArt11==null||key!=serverArtKey11){
    ForgetBanner11();serverArtKey11=key;
    serverArt11=new Border();bannerToken11=new CancellationTokenSource();
    if(!preview&&Id10(place))Covers10(serverArt11,Place10(place),bannerToken11.Token);
   }
   var img=new Border{Margin=new Thickness(335,0,0,0)};
   img.SetBinding(Border.BackgroundProperty,new System.Windows.Data.Binding("Background"){Source=serverArt11});
   var fade=new LinearGradientBrush{StartPoint=new Point(0,.5),EndPoint=new Point(1,.5)};
   fade.GradientStops.Add(new GradientStop(B("#00000000").Color,0));
   fade.GradientStops.Add(new GradientStop(B("#DD000000").Color,.35));
   fade.GradientStops.Add(new GradientStop(Colors.Black,.76));
   img.OpacityMask=fade;
   var result=new Grid{Height=216,ClipToBounds=true,Background=Blend("#081124","#1D3457",0)};
   result.Children.Add(img);
   var scrim=new Grid{Background=Blend("#AA071329","#00071329")};
   scrim.Children.Add(text);result.Children.Add(scrim);
   return result;
  }
  void Covers10(Border image,Item item,CancellationToken ct){
   if(item!=null)GameArt11(new List<Tuple<Item,Border>>{Tuple.Create(item,image)},768,ct);
  }
  FrameworkElement Feature10(Item game,int index,int total,Action<int> change,CancellationToken ct){
   bool empty=game==null;
   var image=Box(Ghost,20,null);image.Background=Blend("#121526","#2D425C",22);
   var shade=Box(Ghost,20,null);var gradient=new LinearGradientBrush{StartPoint=new Point(0,.5),EndPoint=new Point(1,.5)};
   gradient.GradientStops.Add(new GradientStop(B("#F0040E27").Color,0));gradient.GradientStops.Add(new GradientStop(B("#BE05112C").Color,.33));gradient.GradientStops.Add(new GradientStop(B("#0006122C").Color,.77));shade.Background=gradient;
   var title=T(empty?"Find your next\nworld.":game.name,empty?45:39,Ink,true);title.TextWrapping=TextWrapping.Wrap;title.MaxHeight=120;
   var play=Btn(Row(Glyph("\uE768",17,Dark),Gap(T(empty?"Explore":"Play",15,Dark,true),9)),138,44,Accent,empty?"Explore games":"Play",()=>{if(empty)Switch(25);else Servers(game,true);},11);
   var secondary=Btn(T(empty?"My library":section==11?"Servers":"View game",14,Ink,true),124,44,"#A72B416A","Details",()=>{if(empty)Switch(6);else if(section==11)Servers(game,false);else Game10(game);},11);
   var eyebrow=Row(Dot(Tint10),Gap(T(empty?"BESTCLIENT    /    11":opt.Recent.Contains(game.Key)?"CONTINUE PLAYING":"IN THE SPOTLIGHT",11,Tint10,true),10));
   var copy=Col(eyebrow,Gap(title,0,10,0,6),T(empty?"Your games, friends and servers in one place.":(game.playerCount>0?Stats(game):Hours(game.Key)),14,Frost),Gap(Row(play,Gap(secondary,10)),0,23));
   copy.VerticalAlignment=VerticalAlignment.Center;shade.Child=GridOf(true,new double[]{-6,-4},Gap(copy,37,0,0,0),new Border());
   var result=new Grid{Height=262};result.Children.Add(image);result.Children.Add(shade);
   if(total>1){var row=Row(T((index+1).ToString("00")+"    /    "+total.ToString("00"),12,Ink,true),Gap(Small("\uE76B","Previous",()=>change(-1),Ink,"#A0091429"),16),Gap(Small("\uE76C","Next",()=>change(1),Ink,"#A0091429"),6));row.HorizontalAlignment=HorizontalAlignment.Right;row.VerticalAlignment=VerticalAlignment.Bottom;result.Children.Add(Gap(row,0,0,22,20));}
   if(game!=null){result.ContextMenu=GameMenu10(game);Covers10(image,game,ct);}
   return result;
  }
  FrameworkElement ShortcutCard10(string glyph,string title,string sub,string color,Action action){
   var icon=Box("#240A1933",12,Glyph(glyph,22,color),12);
   var card=Box("#101D34",15,GridOf(true,new double[]{55,-1,21},icon,Gap(Col(T(title,15,Ink,true),T(sub,12,Muted)),8),Glyph("\uE76C",11,color)),13,"#263854");
   return Gap(Fill10(Btn(card,0,83,Ghost,title,action,15)),0,0,12);
  }
  async Task Home10(StackPanel b,CancellationToken ct){
   var top=new Border();var feed=new StackPanel();
   b.Children.Add(Gap(Pair(T("Home",29,Ink,true),Row(A10("Star map",()=>Switch(42)),Btn(Row(Glyph("\uE713",14,Muted),Gap(T("Customize",13,Muted),9)),123,36,Ghost,"Customize Home",()=>Switch(33)),Small("\uE72C","Refresh",R10))),0,0,0,14));
   b.Children.Add(top);
   if(Get10("quick")!="off")b.Children.Add(Gap(GridOf(true,new double[]{-1,-1,-1},ShortcutCard10("\uE968","Server hop",place==null?"Choose a game":choices.Count+" available",Accent,()=>Nav(0)),ShortcutCard10("\uE716","Friends",snapshot10==null?"Check activity":snapshot10.Count(x=>x.userPresenceType>=1)+" online at "+snapshotTime10.ToString("t"),Green,()=>Switch(2)),ShortcutCard10("\uE916","Sessions","Orbit & Playbook",Gold,()=>Desk(8))),0,16,-12));
   b.Children.Add(feed);
   Action render=()=>{
    var recent=opt.Recent.Where(Id10).Distinct().Take(5).Select(Place10).ToList();
    var ranked=library10.Where(x=>!Hidden9(x)&&!Suppressed11(x)).OrderByDescending(Interest10).ThenByDescending(Gem10).ToList();
    var pool=(Get10("recent")=="off"?Enumerable.Empty<Item>():recent).Concat(ranked).GroupBy(x=>x.Key).Select(x=>x.First()).Take(5).ToList();
    Action<int> show=null;show=d=>{slide10=(slide10+d+pool.Count)%Math.Max(1,pool.Count);top.Child=Feature10(pool.ElementAtOrDefault(slide10),slide10,pool.Count,show,ct);};show(0);
    feed.Children.Clear();int columns=ActualWidth>1250?5:4;
    if(recent.Count>0&&Get10("recent")!="off"){Heading10(feed,"Jump back in","Recent",()=>Switch(32));Shelf10(feed,recent.Take(columns),columns,ct);}
    Editorial105(feed,ranked,ct);
    if(Get10("friends")!="off"&&snapshot10!=null){
     Heading10(feed,"Friends playing   ·   "+snapshotTime10.ToString("t"),"Refresh",()=>Switch(2));
     foreach(var f in snapshot10.Where(x=>x.userPresenceType==2).Take(4))feed.Children.Add(GroupLine(T(f.name+"   /   "+f.Label(),14,Ink),A10("Join",()=>FollowPlayer(f.userId.ToString()))));
    }
    if(Get10("events")!="off"&&db.events.Count>0){Heading10(feed,"On your calendar","All events",()=>Switch(13));foreach(var e in db.events.Where(x=>String.CompareOrdinal(x,DateTime.Today.ToString("yyyy-MM-dd"))>=0).Take(3))feed.Children.Add(T(e,14,Ink));}
    if(Get10("picks")!="off"&&ranked.Count>0){Heading10(feed,"Picked for you","Tune picks",()=>Switch(33));Shelf10(feed,ranked.Take(columns),columns,ct);}
    if(ranked.Count==0){
     Heading10(feed,"Your collection","Library",()=>Switch(6));
     var cards=new Grid();var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=3};
     string[] names={"Avatar studio","Achievements","Creator workshop"};int[] ids={16,19,15};
     for(int i=0;i<3;i++){int j=i;var x=Box(Side,14,Gap(Col(Glyph(new[]{"\uE77B","\uE735","\uE790"}[j],32,Frost),Gap(T(names[j],16,Ink,true),0,13)),20),0,Line);
      x.Background=Blend(new[]{"#353178","#123D62","#3C254E"}[j],"#101D34",42);grid.Children.Add(Gap(Fill10(Btn(x,0,128,Ghost,names[j],()=>Switch(ids[j]),13)),0,0,12));}feed.Children.Add(grid);
    }
    if(Get10("new")!="off"&&ranked.Any(x=>x.created!=null)){Heading10(feed,"Newest in this selection","Discover",()=>Switch(25));Shelf10(feed,ranked.Where(x=>x.created!=null).OrderByDescending(x=>x.created).Take(columns),columns,ct);}
   };
   if(library10.Count==0&&!preview&&File.Exists(CachePath10("home"))){
    try{var cached=await Cached10("home",ct);ct.ThrowIfCancellationRequested();library10=(cached.sorts??new Item[0]).SelectMany(x=>x.games??x.contents??new Item[0]).Where(x=>x.rootPlaceId>0&&x.universeId>0&&!x.isSponsored).GroupBy(x=>x.Key).Select(x=>x.First()).Take(80).ToList();}catch{}}
   ct.ThrowIfCancellationRequested();render();if(preview||client10.offline||sleeping||Get10("autocovers11")=="off")return;
   try{await Games10("",ct);ct.ThrowIfCancellationRequested();render();}catch{}
  }
 }

}
