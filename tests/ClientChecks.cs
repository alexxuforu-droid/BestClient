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
using Hopline;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Windows.Media.Imaging;
using Path=System.IO.Path;
partial class PlayChecks{
 static void ClientTests(string root){
  var opt=(Options)Get("opt");var original=opt.Fav;
  Call("Switch",24,"");Call("Profile10",1);
  Require(opt.client.active==1&&opt.Fav!=original&&opt.Fav.Count==0,"profile isolates favorites");
  opt.Fav.Add("101010");Call("Profile10",0);Require(opt.Fav==original,"profile restore");
  Call("Profile10",1);Require(opt.Fav.Contains("101010"),"guest persists");Call("Profile10",0);
  var costs=typeof(Shell).GetMethod("Costs10",BindingFlags.Static|BindingFlags.NonPublic);
  var valid=(Dictionary<string,long>)costs.Invoke(null,new object[]{"2024-02-29,hats,50\n2024-02-01,hats,65"});
  Require(valid.Values.Single()==115,"ledger group");
  foreach(string s in new[]{"2025-02-29,hats,50","2026-01-01,a,-1","a,,","2025-01-01,b,1,3"}){
   bool bad=false;try{costs.Invoke(null,new object[]{s});}catch(TargetInvocationException ex){bad=ex.InnerException is FormatException;}Require(bad,"invalid ledger");}
  string points="v 0 0 0\nv 1 0 0\nv 1 1 0\nv 0 1 0\n";
  Require(Mesh10.Read(points+"f -4 -3 -2 -1").TriangleIndices.Count==6,"OBJ quad");
  foreach(string s in new[]{points+"f 1 2 5",points+"f 0 1 2","v NaN 0 0",points}){bool bad=false;try{Mesh10.Read(s);}catch{bad=true;}Require(bad,"malformed OBJ");}
  var ui=(FrameworkElement)w.Content;
  var games=new List<Item>();for(int i=0;i<8;i++)games.Add(new Item{name=new[]{"Summit Run","Night Shift","Wild Frontier","Deep Space","Rush","Velocity","Ascent","Islands"}[i],rootPlaceId=1200+i,universeId=300+i,genreL1="Adventure",playerCount=4300+i,totalUpVotes=350,totalDownVotes=35});
  Set("library10",games);var prev=opt.Recent;opt.Recent=games.Take(4).Select(x=>x.Key).ToList();
  var party=new Post10{id=12,body="2|en",author="host"};
  var posts=new[]{new Post10{parent=12,state="live",kind="attendance",author="guest",body="In"},new Post10{parent=12,state="pending",kind="attendance",author="guest2",body="In"},new Post10{parent=12,state="live",kind="progress",body="12"},new Post10{parent=12,state="live",kind="progress",body="8"}};
  var statics=BindingFlags.Static|BindingFlags.NonPublic;
  Require((int)typeof(Shell).GetMethod("Seats10",statics).Invoke(null,new object[]{party,posts})==1,"unapproved seats excluded");
  Func<string,object[],object> fx=(key,args)=>typeof(Shell).GetMethod(key,statics).Invoke(null,args);
  var csv=new[]{"Application,MsBetweenPresents","Other.exe,888"}.Concat(Enumerable.Repeat("RobloxPlayerBeta.exe,10",99)).Concat(new[]{"RobloxPlayerBeta.exe,110"});
  var frame=(double[])fx("Frames105",new object[]{csv});
  Require(frame[5]==100&&frame[4]==1&&Math.Abs(frame[0]-1000.0/11)<.001&&Math.Abs(frame[1]-1000.0/110)<.001,"frame times exclude other processes and capture stall");
  Require((int)fx("Duration105",new object[]{"1:05:12"})==3912&&(int)fx("Duration105",new object[]{"9:99"})==0,"countdown parse and invalid seconds");
  string diff=(string)fx("Delta105",new object[]{"Coins 1,000\nGems 8","coins 1200\nBow 1"});
  Require(diff.Contains("+200")&&diff.Contains("-8")&&diff.Contains("+1"),"added, removed and changed inventory");
  Require((int)fx("MatchRate105",new object[]{"RPG,Asia","rpg,asia,casual"})==66,"compatibility normalized");
  Require(((string)fx("Plan105",new object[]{"a,b,c","123,456",20,5})).Contains("+25 min"),"game night includes breaks");
  var addon=new Shell.Addon105{version=1,name="Example",place="*",tools="count|Score|5"};
  Require((bool)fx("AddonValid105",new object[]{addon}),"valid extension");
  addon.tools="launch|bad";Require(!(bool)fx("AddonValid105",new object[]{addon}),"unknown extension action denied");
  var pack=(Shell.Pack105)Call("Capture105",false);pack.data["trailer.10"]="unwanted";
  Require(!(bool)fx("Safe105",new object[]{pack}),"transfer rejects paths");
  var px=(Shell.Pack105)Call("Capture105",false);
  Require((bool)fx("Safe105",new object[]{px}),"valid snapshot accepted");
  px.job="bad";Require(!(bool)fx("Safe105",new object[]{px}),"malformed destination rejected");
  foreach(string invalid in new[]{"unrelated","FrameTime\n0","FrameTime\nNaN","FrameTime\n1"}){
   bool rejected=false;try{fx("Frames105",new object[]{invalid.Split('\n')});}catch(TargetInvocationException ex){rejected=ex.InnerException is FormatException;}
   Require(rejected,"reject short or malformed trace");}
  Require(((string)fx("NetSummary105",new object[]{new List<long>{10,20,10},4})).Contains("1/4"),"network loss count");
  Require((double)fx("Chance11",new object[]{50d,2})==.75 && (double)fx("Chance11",new object[]{Double.NaN,7})<0,"independent chance and invalid odds");
  Require((double)fx("Median11",new object[]{new double[]{9,1,3,7,0}})==5,"ignore invalid prices and interpolate");
  Require((double)fx("Sens11",new object[]{2d,30d,40d})==1.5,"calibration direction");
  Require((int)fx("Stick11",new object[]{-32768,0,20,true})==4 && (int)fx("Stick11",new object[]{6000,0,20,false})==0,"negative endpoint and analog drift");
  foreach(string url in new[]{"https://youtube.com@evil.example","https://youtube.com.fake.com","http://twitch.tv","file:///c:/test"})Require(!(bool)fx("Channel11",new object[]{url}),"reject spoofed channels");
  Require((bool)fx("Channel11",new object[]{"https://www.youtube.com/watch?v=demo"}),"valid channel");
  var sample=new byte[128];for(int idx=64;idx<128;idx++)sample[idx]=255;
  Require(((int[])fx("Motion11",new object[]{sample}))[0]==255,"black to white motion");
  var cuts11=(double[])fx("Cuts11",new object[]{new int[]{0,0,0,200,100,99,0,90,4,0,0}});
  Require(cuts11.Contains(2d)&&cuts11.Contains(6d)&&!cuts11.Contains(3d),"cuts avoid overlapping peaks");
  var imgs=new Item{data=new[]{new Item{universeId=78,thumbnails=new[]{new Item{imageUrl="wrong"}}},new Item{universeId=42,thumbnails=new[]{new Item{imageUrl="right"}}}}};
  Require((string)fx("PickArt11",new object[]{imgs,42L,false})=="right"&&fx("PickArt11",new object[]{imgs,900L,false})==null,"game banner never uses another universe");
  Require((string)fx("PickArt11",new object[]{new Item{data=new[]{new Item{targetId=42,imageUrl="icon"}}},42L,true})=="icon","icon fallback by target ID");
  var scoring=typeof(Shell).GetMethod("Score10",statics);
  Require((long)scoring.Invoke(null,new object[]{posts,false})==20&&(long)scoring.Invoke(null,new object[]{posts,true})==12,"campaign and challenge totals");
  Set("space10",new Space10{room="Friends",role="admin",user="host",posts=posts});
  foreach(int i in new[]{0,10,11,12,13,14,15,16,17,18,19,20,21,22,23,24,25,26,27,28,29,30,31,32,33,34,35,36,37,38,39,40,41,42,43,44,45,46,47,48,49,50,51,52,53,54}){
   Call("Switch",i,(i==11||i==30||i==31)?"1200":"");int width=i==23?980:1360;
   ui.Measure(new Size(width,860));ui.Arrange(new Rect(0,0,width,860));ui.UpdateLayout();
   var scroll=((Border)Get("stage")).Child as ScrollViewer;
   Require(scroll!=null&&scroll.ExtentHeight>0&&scroll.ViewportWidth>450,"Client route "+i);
   if(new[]{0,11,23,25,26,28,34,35,36,37,38,39,40,41,42,43,44,45,46,47,48,49,50,51,52,53,54}.Contains(i)){
    var picture=new RenderTargetBitmap(width,860,96,96,PixelFormats.Pbgra32);
    picture.Render(ui);var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(picture));
    using(var output=File.Create(Path.Combine(Environment.GetEnvironmentVariable("RUNNER_TEMP"),"page9-client"+i+".png")))enc.Save(output);
   }
  }
  Call("NewTab10",20,"");Call("PickTab10",0);Require((int)Get("section")==54,"tab restore");Call("DropTab10",1);
  foreach(int classic in new[]{0,4}){
   Call("Nav",classic);
   ui.Measure(new Size(1160,815));ui.Arrange(new Rect(0,0,1160,815));ui.UpdateLayout();
   Require(((Border)Get("sideBody")).ActualHeight==46&&((Border)Get("pageBody")).ActualWidth>1000,"classic horizontal navigation "+classic);
   var frame11=new RenderTargetBitmap(1160,815,96,96,PixelFormats.Pbgra32);
   frame11.Render(ui);var png11=new PngBitmapEncoder();png11.Frames.Add(BitmapFrame.Create(frame11));
   using(var output=File.Create(Path.Combine(Environment.GetEnvironmentVariable("RUNNER_TEMP"),"page9-classic"+classic+".png")))png11.Save(output);
  }
  Set("space10",null);opt.Recent=prev;games.Clear();Call("Open95",0);
 }
}
