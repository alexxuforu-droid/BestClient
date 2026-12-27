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
  const string Ice11="#77EAFF",Violet11="#B6A1FF",Amber11="#FFC998";
  static FrameworkElement Seal11(){
   var root=new Grid{Width=34,Height=34};root.Children.Add(Box(Ice11,17,null));
   root.Children.Add(Gap(Box("#161526",15,null),5,0,0,4));root.Children.Add(Gap(Box(Violet11,4,null),25,21,2,6));return root;
  }
  static Brush glow11;
  static Brush Corona11(){
   if(glow11!=null)return glow11;
   var d=new DrawingGroup();var rng=new Random(1729);
   using(var g=d.Open()){
    g.PushClip(new RectangleGeometry(new Rect(0,0,1100,335)));
    g.DrawRectangle(Blend("#151329","#110D22",12),null,new Rect(0,0,1100,335));
    var p=new Point(809,186);
    var aura=new RadialGradientBrush();double[] stops={0,.36,.41,.46,.55,.72,1};string[] colors={"#FF9B71","#FFC792","#FF856B","#B34C84","#5A337B","#2B2155","#001E2351"};
    for(int i=0;i<stops.Length;i++)aura.GradientStops.Add(new GradientStop(B(colors[i]).Color,stops[i]));
    g.DrawEllipse(aura,null,p,315,315);
    g.DrawEllipse(new RadialGradientBrush(B("#665642C3").Color,Colors.Transparent),null,new Point(535,310),385,170);
    for(int i=0;i<480;i++){
     double r=rng.NextDouble();g.DrawEllipse(B(i%4==0?"#97ECE6FF":"#57CEC5F9"),null,new Point(rng.Next(1100),rng.Next(335)),r,r);
    }
    g.PushTransform(new RotateTransform(-17,p.X,p.Y));
    for(int i=0;i<4;i++)g.DrawEllipse(null,new Pen(B(i==2?"#7EFFE3C0":"#3DAB98EC"),.85),p,247+i*52,115+i*23);
    g.DrawEllipse(B(Ice11),null,new Point(510,186),4,4);
    g.Pop();
    g.DrawEllipse(Blend("#67395B","#151329",90),new Pen(B("#FFEDC0"),3.5),p,127,127);
    var eclipse=new RadialGradientBrush{GradientOrigin=new Point(.38,.62),Center=new Point(.43,.64),RadiusX=.76,RadiusY=.8};
    eclipse.GradientStops.Add(new GradientStop(B("#080914").Color,0));eclipse.GradientStops.Add(new GradientStop(B("#100F26").Color,.66));eclipse.GradientStops.Add(new GradientStop(B("#56325D").Color,1));
    g.DrawEllipse(eclipse,null,new Point(806,189),127,127);
    var flare=new RadialGradientBrush(B("#FFFFDF").Color,B("#00FC9762").Color);
    g.DrawEllipse(flare,null,new Point(899,94),126,4);g.DrawEllipse(flare,null,new Point(899,94),22,22);
    g.DrawEllipse(Brushes.White,null,new Point(899,94),4,4);
    for(int layer=0;layer<5;layer++){
     var mesh=new StreamGeometry();using(var f=mesh.Open()){
      f.BeginFigure(new Point(0,335),true,true);for(int x=0;x<=1100;x+=5){
       double y=254+layer*18+Math.Sin(x*.013+layer)*18+Math.Sin(x*.036+layer*4)*6+Math.Cos(x*.069+layer)*2+rng.Next(4)-Math.Max(0,x-925)*.45;
       f.LineTo(new Point(x,y),true,false);
      }f.LineTo(new Point(1100,335),true,false);
     }g.DrawGeometry(B(new[]{"#755272AA","#8358397E","#BA321F58","#E0211643","#FF110F26"}[layer]),null,mesh);
    }
    var shade=new LinearGradientBrush{StartPoint=new Point(0,.5),EndPoint=new Point(1,.5)};shade.GradientStops.Add(new GradientStop(B("#FE10101F").Color,0));shade.GradientStops.Add(new GradientStop(B("#DA14132B").Color,.31));shade.GradientStops.Add(new GradientStop(Colors.Transparent,.65));
    g.DrawRectangle(shade,null,new Rect(0,0,1100,335));g.Pop();
   }
   var brush=new DrawingBrush(d){Stretch=Stretch.UniformToFill,AlignmentX=AlignmentX.Right};brush.Freeze();return glow11=brush;
  }
  void Home11(StackPanel b,CancellationToken ct){
   var recent=opt.Recent.Where(Id10).Distinct().Take(8).Select(Place10).ToArray();
   var top=Get10("recent")=="off"?null:recent.FirstOrDefault();var text=top==null?"Discover your orbit.":Short10(top.name,26);
   var eyebrow=Row(Dot(Ice11),Gap(T(top==null?"E C L I P S E      /      1 1":"C O N T I N U E     P L A Y I N G",11,Ice11,true),10));
   var big=T(text,42,Ink,true);big.TextWrapping=TextWrapping.Wrap;big.MaxHeight=114;
   var title11=Get10("badge11");if(title11!="")eyebrow.Children.Add(Gap(T(title11,12,title11=="Aurora"?Ice11:Amber11,true),16));
   var copy=Col(eyebrow,Gap(big,0,9),Gap(T(top==null?"Find a world through its gameplay.":Hours(top.Key)+"     /     "+(top.genreL1??"Recent experience"),14,"#D2D1EB"),0,6),
    Gap(Row(Btn(Row(Glyph("\uE768",15,Dark),Gap(T(top==null?"Watch feed":"Play now",14,Dark,true),9)),137,43,Ice11,"Play",()=>{if(top==null)Switch(43);else Servers(top,true);},22),
     Gap(Btn(Row(Glyph("\uE909",16,Ink),Gap(T("Star map",14,Ink,true),8)),127,43,"#453965","Explore in 3D",()=>Switch(42),22),10)),0,22));
   copy.VerticalAlignment=VerticalAlignment.Center;
   var hero=Box(Side,22,GridOf(true,new double[]{-54,-46},Gap(copy,36,0,5),new Border()));hero.Height=ActualWidth>1250?321:291;hero.Background=Corona11();
   var mode=Btn(Row(Glyph("\uE7C1",16,Violet11),Gap(T("Eclipse",13,Ink,true),8)),110,34,"#232039","Open Eclipse",()=>Switch(54),17);
   b.Children.Add(Gap(Pair(Row(T("Home",29,Ink,true),Gap(T(" /   "+DateTime.Today.ToString("ddd, MMM d"),14,Muted),10)),Row(mode,Gap(Small("\uE713","Personalize",()=>Switch(33)),9))),0,2,0,15));
   b.Children.Add(hero);
   var nav=new System.Windows.Controls.Primitives.UniformGrid{Columns=4};
   int[] dest={43,44,45,49};string[] icons={"\uE714","\uE721","\uE716","\uE735"};string[] titles={"Gameplay","Find a game","People","Journey"};
   for(int i=0;i<4;i++){int j=i;var line=GridOf(true,new double[]{46,-1,25},Glyph(icons[i],19,new[]{Ice11,Violet11,Green,Amber11}[i]),T(titles[i],14,Ink,true),Glyph("\uE76C",11,Muted));
    nav.Children.Add(Gap(Fill10(Btn(line,0,57,"#181A28",titles[j],()=>Switch(dest[j]),13)),0,0,12));}
   b.Children.Add(Gap(nav,0,15,-12));
   if(recent.Length>0&&Get10("recent")!="off"){Heading10(b,"Jump back in","All recent",()=>Switch(32));Shelf10(b,recent.Take(4),4,ct);}
   else{Heading10(b,"Start exploring","All tools",()=>Switch(54));FeatureTiles11(b,new[]{46,48,51,52});}
   if(Get10("quick")!="off")b.Children.Add(Gap(new WrapPanel{Children={A10("Servers",()=>Nav(0)),A10("Sessions",()=>Desk(8)),A10("Game night",()=>Switch(36)),A10("Watch together",LaunchVoice95,139),A10("Desktop widget",Widget105,145)}},0,12));
   if(Get10("friends")!="off"&&snapshot10!=null)foreach(var f in snapshot10.Where(x=>x.userPresenceType==2).Take(4))b.Children.Add(GroupLine(T(f.name+"   /   "+f.Label()),A10("Join",()=>FollowPlayer(f.userId.ToString()))));
   if(Get10("events")!="off")foreach(var ev in db.events.Where(x=>String.CompareOrdinal(x,DateTime.Today.ToString("yyyy-MM-dd"))>=0).Take(3))b.Children.Add(GroupLine(T(ev),A10("Calendar",()=>Switch(13))));
    if(Get10("friends")!="off"&&snapshot10!=null){
     Heading10(b,"Friends playing   ·   "+snapshotTime10.ToString("t"),"Refresh",()=>Switch(2));
     foreach(var f in snapshot10.Where(x=>x.userPresenceType==2).Take(4))b.Children.Add(GroupLine(T(f.name+"   /   "+f.Label(),14,Ink),A10("Join",()=>FollowPlayer(f.userId.ToString()))));
    }
    if(Get10("events")!="off"&&db.events.Count>0){Heading10(b,"On your calendar","All events",()=>Switch(13));foreach(var e in db.events.Where(x=>String.CompareOrdinal(x,DateTime.Today.ToString("yyyy-MM-dd"))>=0).Take(3))b.Children.Add(T(e,14,Ink));}
   if(library10.Count>0)RenderPicks11(b,ct);else if(!preview&&File.Exists(CachePath10("home")))CachedHome11(b,ct);
   b.Children.Add(Gap(A10("Refresh discovery",async()=>{try{await Games10("",ct);ct.ThrowIfCancellationRequested();R10();}catch{if(!ct.IsCancellationRequested)Say10("Discovery unavailable.");}},175),0,16));
  }
  async void CachedHome11(StackPanel b,CancellationToken ct){
   try{var item=await Cached10("home",ct);ct.ThrowIfCancellationRequested();if(library10.Count!=0)return;
    library10=(item.sorts??new Item[0]).SelectMany(x=>x.games??x.contents??new Item[0]).Where(x=>x.rootPlaceId>0&&x.universeId>0&&!x.isSponsored).GroupBy(x=>x.Key).Select(x=>x.First()).Take(80).ToList();RenderPicks11(b,ct);
   }catch{}
  }
  void RenderPicks11(StackPanel b,CancellationToken ct){
   var games=library10.Where(x=>!Hidden9(x)&&!Suppressed11(x)).OrderByDescending(Interest10).ToList();Editorial105(b,games,ct);
   if(Get10("picks")!="off"){Heading10(b,"For you","Tune picks",()=>Switch(33));Shelf10(b,games.Take(4),4,ct);}
   if(Get10("new")!="off"&&games.Any(x=>x.created!=null)){Heading10(b,"New arrivals","Discover",()=>Switch(25));Shelf10(b,games.OrderByDescending(x=>x.created).Take(4),4,ct);}
  }
  static readonly string[] lines11={"Travel through your library","Watch before you join","Mechanics, value and comparison","Messages and matchmaking","Join a team or start one","Input, display and sound","Reaction and precision","Progress and challenges","Drops and trade reports","Reels and replay analysis","Games and apps","Playtests and trends"};
  void FeatureTiles11(StackPanel b,int[] ids){
   var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=ids.Length==4?4:3};
   foreach(int n in ids){
    int id=n;var art=Box(Side,16,null);art.Background=Sky10((n+1)%8);
    var strip=Box("#E10A0B1A",12,Col(T(titles10[n],17,Ink,true),Gap(T(lines11[n-42],12,"#CECAE9"),0,3)),12);strip.VerticalAlignment=VerticalAlignment.Bottom;art.Child=Gap(strip,7,0,7,7);
    grid.Children.Add(Gap(Fill10(Btn(art,0,141,Ghost,titles10[n],()=>Switch(id),16)),0,0,13,13));
   }b.Children.Add(Gap(grid,0,0,-13));
  }
  async Task Page11(StackPanel b,int id,string q,CancellationToken ct){
   var top=Pair(Col(T("E C L I P S E     /     "+(id==54?"11":(id-41).ToString("00")),11,Ice11,true),Gap(T(titles10[id],32,Ink,true),0,4)),Row(A10(id==54?"Home":"All tools",()=>Switch(id==54?0:54)),A10("New tab",()=>NewTab10(id,q)),Small("\uE72C","Refresh",R10)));
   b.Children.Add(Gap(top,0,1,0,17));if(!preview&&IsActive)Reveal(top,0,6);
   if(id==54){FeatureTiles11(b,Enumerable.Range(42,12).ToArray());return;}
   if(id==42)Atlas11(b,ct);else if(id==43||id==44)await Scout11(b,id,q,ct);
   else if(id==45||id==46)Network11(b,id,ct);else if(id==47||id==48)Lab11(b,id,ct);
   else if(id==49||id==50||id==53)Progress11(b,id,q,ct);else if(id==51)Theater11(b,ct);else Console11(b,ct);
  }
  Action dispose11;
  void Release11(){pause11=null;var act=dispose11;dispose11=null;if(act!=null)act();}
  volatile int disk11=32;
  void Init11(){Loaded+=delegate{disk11=(int)(CacheLimit11()/1048576);if(preview||WindowState==WindowState.Minimized)return;if(Get10("tvboot11")=="1"&&!big10)Big10();if(Get10("intro11")=="1")Reveal(shell,0,22);};Deactivated+=delegate{if(pause11!=null)pause11();};}
  Action pause11;
  void Tick11(){
   if(InGame&&view==7&&section==42&&dispose11!=null)R10();
   if(!playerFocused&&queued11.Count>0){string text=queued11.Count+" while playing   /   "+Short10(queued11.Last(),62);queued11.Clear();Notify8(text);}
  }
  readonly List<string> queued11=new List<string>();
  bool Defer11(string message){
   if(!playerFocused||Get10("digest")!="on"||Regex.IsMatch(message,@"stop|error|fail|warn|timer|ready|full|disconnect|crash|private|mute",RegexOptions.IgnoreCase))return false;
   if(queued11.Count==12)queued11.RemoveAt(0);queued11.Add(message);return true;
  }
  long CacheLimit11(){int n;return (int.TryParse(Get10("disk","32"),out n)?Math.Min(256,Math.Max(0,n)):32)*1048576L;}
  static void Prune11(string dir,long limit,string except){
   if(!Directory.Exists(dir))return;long total=0;foreach(var f in new DirectoryInfo(dir).GetFiles("*.cache").Where(x=>x.FullName!=except).OrderByDescending(x=>x.LastWriteTimeUtc)){
    if(total+f.Length>limit)f.Delete();else total+=f.Length;
   }
  }
 }
}
