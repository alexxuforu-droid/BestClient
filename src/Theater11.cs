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
  static MediaElement Screen11(){return new MediaElement{LoadedBehavior=MediaState.Manual,UnloadedBehavior=MediaState.Close,IsMuted=true,Stretch=Stretch.Uniform};}
  static bool Channel11(string url){
   Uri u;return Uri.TryCreate(url,UriKind.Absolute,out u)&&u.Scheme=="https"&&u.UserInfo==""&&u.IsDefaultPort&&new[]{"youtube.com","youtu.be","www.youtube.com","twitch.tv","www.twitch.tv","clips.twitch.tv"}.Contains(u.IdnHost.ToLowerInvariant());
  }
  void VideoFeed11(StackPanel b,string q,CancellationToken ct){
   var list=person10.store.Where(x=>x.Key.StartsWith("trailer.")&&Id10(x.Key.Substring(8))&&ClipSession.Local85(x.Value)).Select(x=>x.Key.Substring(8)).ToList();
   int index=Math.Max(0,list.IndexOf(q));var game=Entry85(Id10(q)?q:Id10(Game95)?Game95:"");
   b.Children.Add(Row(Field10("Roblox place ID",game),A10("Attach MP4",()=>{if(Id10(game.Text))Attach105(game.Text);else Say10("Enter a place ID.");}),A10("Discover",()=>Switch(10)),A10("Cinema",()=>Switch(51))));
   if(list.Count>0){
    var player=Screen11();player.Height=315;var label=T("",18,Ice11,true);
    Action<int> move=delta=>{player.Close();player.Source=null;index=(index+delta+list.Count)%list.Count;game.Text=list[index];label.Text=(index+1)+" / "+list.Count+"      "+NameOf(list[index]);};
    Action play=()=>{if(player.Source==null)player.Source=new Uri(Get10("trailer."+list[index]));player.Play();};
    player.MediaFailed+=delegate{Say10("Couldn’t decode this MP4.");};
    player.PreviewMouseWheel+=(s,e)=>{e.Handled=true;move(e.Delta>0?-1:1);play();};
    move(0);pause11=()=>player.Pause();dispose11=()=>player.Close();
    Section85(b,"Gameplay   /   scroll on the video",label,Box("#050508",14,player),
     Row(A10("Previous",()=>{move(-1);play();}),A10("Preview",play),A10("Pause",()=>player.Pause()),A10("Next",()=>{move(1);play();}),A10("Play game",()=>{player.Pause();Servers(Place10(list[index]),true);})),
     Row(Field10("Sound",Toggle(false,v=>player.IsMuted=!v)),A10("Detach",()=>{Put10("trailer."+list[index],null);R10();})));
   }else Section85(b,"Build your gameplay feed",Wrap("Attach a local gameplay video to a place. Scroll through your collection and launch the game directly. No automatic downloads."));
   var url=Entry85("",null,310);var title=Entry85("Highlights");
   Action<string> share=kind=>{if(!Channel11(url.Text))Say10("Use an HTTPS YouTube or Twitch URL.");else Post11(kind,title.Text,url.Text);};
   Section85(b,"BestClient TV   /   Space channels",Wrap("List your own stream, interview, documentary or highlight. Viewers open the original channel externally. Stream availability is self-reported."),Row(Field10("Show or game",title),Field10("Channel URL",url)),Row(A10("Live listing",()=>share("broadcast")),A10("TV episode",()=>share("tv")),A10("Spaces",()=>Switch(14))));
   foreach(var p in Posts11("tv","broadcast").Where(x=>Channel11(x.body)).Take(22))b.Children.Add(GroupLine(Wrap((p.kind=="tv"?"TV":"Stream")+"    /    "+p.title+"    •    "+p.author),A10("Watch",()=>{if(Ask105("Open this channel in your browser?\n"+p.body))OpenSite10(p.body);})));
  }
  static int[] Motion11(byte[] frames){
   var result=new int[Math.Max(0,frames.Length/64-1)];
   for(int i=0;i<result.Length;i++){int sum=0;for(int j=i*64;j<i*64+64;j++)sum+=Math.Abs(frames[j]-frames[j+64]);result[i]=sum/64;}
   return result;
  }
  static double[] Cuts11(int[] scores){
   var picks=new List<double>();foreach(var i in Enumerable.Range(0,Math.Max(0,scores.Length-2)).OrderByDescending(j=>scores[j])){
    double start=Math.Max(0,i-1);if(picks.All(x=>Math.Abs(x-start)>=3))picks.Add(start);if(picks.Count>=5)break;
   }return picks.OrderBy(x=>x).ToArray();
  }
  void Theater11(StackPanel b,CancellationToken ct){
   var first=Screen11();var ghost=Screen11();ghost.Opacity=.45;
   var stage=new Grid{Height=254,Background=B("#050508"),Children={first,ghost}};
   var label=Wrap("Choose your own local MP4. Add a second take for a translucent ghost.");
   var a=Entry85("0",null,76);var d=Entry85("0",null,76);
   var blend=new Slider{Minimum=0,Maximum=1,Value=.45,Width=122};blend.ValueChanged+=delegate{ghost.Opacity=blend.Value;};
   string path=null;
   Action pause=()=>{first.Pause();ghost.Pause();};pause11=pause;dispose11=()=>{first.Close();ghost.Close();};
   Action<MediaElement> choose=video=>{var f=Pick95("Local MP4|*.mp4");if(!ClipSession.Local85(f))return;pause();video.Source=new Uri(f);if(video==first)path=f;label.Text=Path.GetFileName(f)+" loaded";};
   first.MediaFailed+=delegate{label.Text="Unsupported main recording.";};ghost.MediaFailed+=delegate{label.Text="Unsupported ghost recording.";};
   first.MediaEnded+=delegate{pause();};
   Section85(b,"Ghost   /   align two takes",stage,Row(A10("Main clip",()=>choose(first)),A10("Add ghost",()=>choose(ghost)),A10("Align + play",()=>{
    if(path==null)return;first.Position=TimeSpan.FromSeconds(Math.Min(86400,Number11(a.Text)));first.Play();
    if(ghost.Source!=null){ghost.Position=TimeSpan.FromSeconds(Math.Min(86400,Number11(d.Text)));ghost.Play();}
   }),A10("Pause",pause),A10("Clear ghost",()=>{ghost.Close();ghost.Source=null;})),Row(Field10("Main sec",a),Field10("Ghost sec",d),Field10("Blend",blend),Field10("Sound",Toggle(false,v=>first.IsMuted=!v))),label);
   var info=Wrap("Find scene changes and quiet stretches in the first 90 seconds. Montage exports up to five three-second cuts with fades. Requires FFmpeg.");
   bool mix=false;
   Action<bool> run=async export=>{
    if(render105!=null||preview||!ClipSession.Local85(path)){info.Text="Choose a main clip and finish any running export.";return;}
    ArmStop();if(!stopKey){info.Text="Emergency key unavailable.";return;}
    pause();string file=path;bool audio=mix;render105=CancellationTokenSource.CreateLinkedTokenSource(ct);var cancel=render105.Token;info.Text="Sampling frames…";
    try{
     var motion=await Task.Run(()=>Motion11(ClipSession.Analyze9(file,false,cancel)),cancel);cancel.ThrowIfCancellationRequested();
     var cuts=Cuts11(motion);if(cuts.Length==0){info.Text="Use a clip at least four seconds long.";return;}
     if(!export){
      int peak=Array.IndexOf(motion,motion.Max())+1;
      info.Text=motion.Count(x=>x<4)+" low-change seconds out of "+motion.Length+". Review "+peak+"s for the biggest change. "+(motion.Max()<6?"Try a recording with more movement.":"Compare the lead-in against another take in Ghost.");
      if(path==file)a.Text=Math.Max(0,peak-2).ToString();return;
     }
     info.Text="Rendering…";var dest=await Task.Run(()=>ClipSession.Produce85(ClipSession.Movies,Enumerable.Repeat(file,cuts.Length).ToArray(),cuts,3,4,80,opt.StorageGB,cancel,true,audio?1:0),cancel);
     info.Text="Saved "+Path.GetFileName(dest);
    }catch(Exception e){info.Text=Short10(e.Message,150);}finally{render105.Dispose();render105=null;UnregisterStop();}
   };
   Section85(b,"Replay coach   /   motion analysis",info,Row(A10("Analyze",()=>run(false)),A10("Montage",()=>run(true)),Field10("Voice EQ + compressor + loudness",Toggle(false,x=>mix=x))));
  }
 }
}
