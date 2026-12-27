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
  string autoTone105;long deadline105;
  Window widget105;TextBlock ticker105;
  MediaElement hover105;Border host105;
  [DllImport("psapi.dll")] static extern bool EmptyWorkingSet(IntPtr process);
  void Init105(){
   StateChanged+=async delegate{
    if(WindowState!=WindowState.Minimized)return;
    StopPreview105();await Task.Delay(1700);
    if(closing||WindowState!=WindowState.Minimized||InGame||recorder!=null||run.On||Locked||room!=null||clicking||Active95||active85)return;
    SleepTick();if(!sleeping)return;SetCadence();
    // Ask Windows once when idle, never while a game, capture or automation is running.
    if(WindowState==WindowState.Minimized)using(var p=Process.GetCurrentProcess())EmptyWorkingSet(p.Handle);
   };
  }
  void Cleanup105(){
   if(render105!=null)render105.Cancel();
   StopPreview105();if(game105!=null)game105.Close();if(widget105!=null)widget105.Close();deadline105=0;autoTone105=null;StopMusic105();if(projection105!=null)projection105.Close();
  }
  void Tick105(){
   if(deadline105>0&&DateTime.UtcNow.Ticks>=deadline105){deadline105=0;Notify8("Your on-screen timer finished.");}
   if(widget105!=null&&ticker105!=null){
    string msg=(InGame?Short10(NameOf(live.place),24):"Player offline")+"\n"+choices.Count+" servers   /   "+(snapshot10==null?"Friends unknown":snapshot10.Count(x=>x.userPresenceType>=1)+" online at "+snapshotTime10.ToString("t"))+"\n"+(deadline105>0?"Timer   "+TimeSpan.FromTicks(Math.Max(0,deadline105-DateTime.UtcNow.Ticks)).ToString(@"hh\:mm\:ss"):db.events.FirstOrDefault(x=>String.CompareOrdinal(x,DateTime.Today.ToString("yyyy-MM-dd"))>=0)??"No upcoming events");
    if(ticker105.Text!=msg)ticker105.Text=msg;
   }
   if((pending!=null||armed)&&Get10("arcade")=="on"&&!sleeping&&IsActive&&game105==null&&!run.On)Arcade105();
   if(game105!=null&&(pending==null&&!armed||WindowState==WindowState.Minimized))game105.Close();
  }
  Window game105;
  void Arcade105(){
   if(game105!=null||preview)return;
   var pad=new Canvas{Width=390,Height=175,Background=Sky10(2)};var score=T("Find the star",17,Ink,true);int n=0;var r=new Random();
   Button star=null;star=Btn("★",38,38,Accent,"Catch",()=>{score.Text="Stars   "+(++n);Canvas.SetLeft(star,r.Next(345));Canvas.SetTop(star,r.Next(130));},19);pad.Children.Add(star);
   var w=game105=new Window{Owner=this,WindowStartupLocation=WindowStartupLocation.CenterOwner,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,SizeToContent=SizeToContent.WidthAndHeight,ShowActivated=false,ShowInTaskbar=false,Background=B(Side)};
   w.Content=Col(Gap(Pair(score,A10("Dismiss",()=>w.Close())),12,8),pad);w.Closed+=delegate{game105=null;};w.Show();
  }
  void Widget105(){
   if(preview)return;if(widget105!=null){widget105.Close();return;}
   var w=widget105=new Window{WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,SizeToContent=SizeToContent.WidthAndHeight,ShowInTaskbar=false,Background=Brushes.Transparent,AllowsTransparency=true};
   ticker105=T("",14,Ink);ticker105.Width=255;
   var title=T("BESTCLIENT     /     LIVE",11,Tint10,true);title.MouseLeftButtonDown+=delegate{w.DragMove();};
   w.Content=Box(Side,16,Col(title,Gap(ticker105,0,12,0,14),Row(A10("Home",()=>{ShowMain(7);Switch(0);},74),A10("Hop",DirectManualHop,72),A10("Close",()=>w.Close(),74))),18,Line);
   w.Closed+=delegate{widget105=null;ticker105=null;};w.Show();Tick105();
  }
  void StopPreview105(){
   var p=hover105;hover105=null;if(p!=null){p.Stop();p.Close();if(host105!=null&&host105.Child==p)host105.Child=null;}host105=null;
  }
  void Preview105(Button btn,Border tile,string id,CancellationToken ct){
   string path=Get10("trailer."+id);if(path==""||preview)return;
   btn.MouseEnter+=async delegate{
    try{await Task.Delay(420,ct);if(!btn.IsMouseOver||!IsActive||sleeping||reduce10||!ClipSession.Local85(path))return;
     StopPreview105();var p=hover105=new MediaElement{IsMuted=true,Stretch=Stretch.UniformToFill,LoadedBehavior=MediaState.Manual,UnloadedBehavior=MediaState.Close};host105=tile;tile.Child=p;
     p.MediaEnded+=delegate{if(p==hover105)StopPreview105();};p.MediaFailed+=delegate{if(p==hover105)StopPreview105();};p.Source=new Uri(path);p.Play();
    }catch(OperationCanceledException){}catch{StopPreview105();}
   };
   btn.MouseLeave+=delegate{if(host105==tile)StopPreview105();};btn.Unloaded+=delegate{if(host105==tile)StopPreview105();};
  }
  void Attach105(string id){var path=Pick95("Local MP4|*.mp4");if(ClipSession.Local85(path)){Put10("trailer."+id,path);R10();}}
  string ArchivePath105(string id,string day){return Path.Combine(history.folder,"Art105",id+"-"+day+".jpg");}
  async void Archive105(Item g,string day,CancellationToken ct){
   if(!Id10(g.Key)||g.universeId<1||!Regex.IsMatch(day,@"^\d{4}-\d\d-\d\d$"))return;
   var path=ArchivePath105(g.Key,day);if(File.Exists(path))return;
   try{var item=await Api("https://thumbnails.roblox.com/v1/games/icons?universeIds="+g.universeId+"&size=150x150&format=Png&isCircular=false",ct);
    var pic=Box(Side,0,null);await ArtFor(pic,item.data.First().imageUrl,150,ct);
    var bmp=(BitmapSource)((ImageBrush)pic.Background).ImageSource;if(!bmp.IsFrozen||bmp.PixelHeight>400)return;
    await Task.Run(()=>{var dir=Directory.CreateDirectory(Path.GetDirectoryName(path));
     var jpg=new JpegBitmapEncoder{QualityLevel=78};jpg.Frames.Add(BitmapFrame.Create(bmp));
     using(var f=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))jpg.Save(f);
     foreach(var old in dir.GetFiles("*.jpg").OrderByDescending(x=>x.LastWriteTimeUtc).Skip(96))old.Delete();
    },ct);
   }catch{}
  }
  void Snapshot105(Item g){
   if(preview||client10.offline||g.universeId==0||String.IsNullOrEmpty(g.name))return;
   var key="past."+g.Key;var now=DateTime.Today.ToString("yyyy-MM-dd");
   Archive105(g,now,screen.Token);if(Get10(key).StartsWith(now))return;
   var row=now+"    "+Short10(g.name,60)+"    /    "+g.playing.ToString("N0")+" playing    ·    "+g.visits.ToString("N0")+" visits    "+Short10((g.description??"").Replace("\n"," ").Replace("\r"," "),135);
   Put10(key,String.Join("\n",new[]{row}.Concat(Get10(key).Split('\n').Where(x=>x!="").Take(9))));
  }
  void Arrived105(){
   if(preview||!Id10(live.place))return;
   autoTone105=null;
   if(Get10("atmos")=="on")Tone105(live.place);
  }
  void Editorial105(StackPanel feed,List<Item> ranked,CancellationToken ct){
   if(Get10("edition")!="on"||ranked.Count<3)return;
   var week=DateTime.Today.DayOfYear/7;var pool=ranked.Where(x=>!opt.Recent.Contains(x.Key)).Take(25).ToArray();
   if(pool.Length==0)return;
   var x1=pool[week%pool.Length];Heading10(feed,"Week "+(week+1)+"    /    Outside your rotation","Channels",()=>Switch(35));
   Shelf10(feed,pool.Skip(week%pool.Length).Concat(pool).Distinct().Take(3),3,ct);
   feed.Children.Add(Wrap("Spotlight    /    "+x1.name+"    ·    "+(x1.genreL1??"Your discovery picks")));
  }
  void Beyond105(StackPanel b,int id,CancellationToken ct){
   int i=id-34;
   string[] sub={"Your games, on your terms.","Follow a world through time.","Get the group together.","Find what happened on screen.","Measure a session.","Give the client your signature.","Take your setup with you.","Share the best angle."};
   var hero=Box(Side,19,null);hero.Background=Sky10(3+i%5);
   var title=Col(T("BESTCLIENT     /     11                                     0"+(i+1)+"    —    08",11,"#ADEAFF",true),Gap(T(titles10[id],35,Ink,true),0,6),T(sub[i],15,Ink));
   hero.Child=Box(Ghost,19,title,25);((Border)hero.Child).Background=Blend("#F007122B","#12091834",4);
   b.Children.Add(hero);if(!preview&&IsActive)Reveal(hero,0,8);
   var links=new WrapPanel();if(id!=34)for(int j=34;j<=41;j++){int k=j;links.Children.Add(Gap(Btn(T(titles10[k],12,k==id?Dark:Ink,true),k==38?108:92,33,k==id?Tint10:Slate,titles10[k],()=>Switch(k),10),0,0,6,6));}b.Children.Add(Gap(links,0,15,0,id==34?0:10));
   if(id==35){Channels105(b,ct);return;}if(id==36){Gather105(b,ct);return;}if(id==37){Lens105(b,ct);return;}if(id==38){Pulse105(b,ct);return;}if(id==39){Studio105(b,ct);return;}if(id==40){Bridge105(b,ct);return;}if(id==41){Creator105(b,ct);return;}
   var g=opt.ResumeGame;var job=opt.ResumeId;
   if(Id10(g)){
    var goal=Pad95(Read95("goal"),55);
    Section85(b,"Resume    /    "+NameOf(g),Wrap("Last confirmed instance   "+job),goal,new WrapPanel{Children={A10("Save objective",()=>Put95("goal",goal.Text),130),A10("Rejoin",()=>Exact(g,job)),A10("Game tools",()=>Open95(3)),A10("Channel",()=>Switch(35,g)),A10("Last frame",()=>ShowFrame105(g))}});
   }
   var tiles=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
   string[] captions={"Subscriptions  /  archives","Parties  /  shared streams","OCR  /  inventory  /  timers","Frame pacing  /  network","Layouts  /  3D profile","Cloud  /  integrations","Reels  /  broadcast"};
   string[] glyphs={"\uE7F4","\uE716","\uE722","\uE9D9","\uE790","\uE753","\uE714"};
   for(int j=0;j<8;j++){
    int k=35+j;var glyph=j==7?"\uE81C":glyphs[j];var color=new[]{Accent,Green,Gold,"#FFBC8F"}[j%4];
    var art=Box(Side,12,Glyph(glyph,23,Ink));art.Width=78;art.Height=72;
    art.Background=Sky10((j+4)%8);art.Child=Box("#61041434",12,Glyph(glyph,24,Ink));
    var tile=GridOf(true,new double[]{78,-1,42},art,Gap(Col(T(j==7?"Recent":titles10[k],18,Ink,true),Gap(T(j==7?"Jump back into a game":captions[j],13,Muted),0,4)),18),Glyph("\uE76C",14,color));tile.VerticalAlignment=VerticalAlignment.Center;
    var action=Fill10(Btn(Gap(tile,12),0,96,"#121F38",j==7?"Recent":titles10[k],()=>Switch(k==42?32:k),14));
    tiles.Children.Add(Gap(action,0,0,13,12));
   }b.Children.Add(Gap(tiles,0,0,-13));
   Section85(b,"On this device",new WrapPanel{Children={Field10("Weekly storefront",Toggle(Get10("edition")=="on",v=>Put10("edition",v?"on":null))),Field10("Play during manual joins",Toggle(Get10("arcade")=="on",v=>Put10("arcade",v?"on":null))),A10("Desktop widget",Widget105,134),A10("New tab",()=>NewTab10(34,""))}});
  }
  void Channels105(StackPanel b,CancellationToken ct){
   var id=Id10(term)?term:Game95;var input=Entry85(Id10(id)?id:"");
   b.Children.Add(Row(Field10("Place ID",input),A10("Open",()=>{if(Id10(input.Text))Switch(35,input.Text);}),A10("Collections",()=>Switch(36)),A10("Update radar",()=>Desk(2))));
   var row=new WrapPanel();foreach(var sub in person10.store.Where(x=>x.Key.StartsWith("channel.")))row.Children.Add(A10(Short10(sub.Value,18),()=>Switch(35,sub.Key.Substring(8)),156));b.Children.Add(row);
   if(!Id10(id)){b.Children.Add(Wrap("Choose a game from a cover’s right-click menu."));return;}
   var key="channel."+id;bool follow=Get10(key)!="";
   Section85(b,NameOf(id),new WrapPanel{Children={A10(follow?"Unfollow":"Follow",()=>{Put10(key,follow?null:NameOf(id));R10();}),A10("Details",()=>Switch(11,id)),A10("Attach clip",()=>Attach105(id)),A10("Detach",()=>Put10("trailer."+id,null)),A10("Refresh",async()=>{try{var item=await ResolveGame(id,ct);ct.ThrowIfCancellationRequested();item.rootPlaceId=long.Parse(id);Snapshot105(item);names[id]=item.name;R10();}catch{if(!ct.IsCancellationRequested)Say10("Couldn’t load the game.");}})}},Wrap("Hover previews use one muted local MP4. Refresh or open details to record a daily snapshot."));
   Feed105(b,id,ct);
   if(space10!=null)foreach(var p in space10.posts.Where(x=>x.state=="live"&&x.title==id).Take(8))Section85(b,p.kind+"    /    "+p.author,Wrap(p.body));
   foreach(var p in book.radar.Where(x=>x.place==id))b.Children.Add(Wrap("Update radar    /    "+p.name));
   var past=new StackPanel();foreach(var s in Get10("past."+id,"No snapshots yet.").Split('\n')){
    var artBox=Box(Side,10,Logo(22));artBox.Width=artBox.Height=74;
    if(Regex.IsMatch(s,@"^\d{4}-\d\d-\d\d"))try{
     var path=ArchivePath105(id,s.Substring(0,10));if(File.Exists(path)){var img=new BitmapImage();img.BeginInit();img.CacheOption=BitmapCacheOption.OnLoad;img.UriSource=new Uri(path);img.DecodePixelWidth=78;img.EndInit();artBox.Background=new ImageBrush(img);artBox.Child=null;}
    }catch{}
    past.Children.Add(Gap(GridOf(true,new double[]{90,-1},artBox,Wrap(s,115)),0,5,0,6));
   }Section85(b,"Time machine",past);
  }
 }
}
