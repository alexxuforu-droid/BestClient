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
