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
 using System.Globalization;
 internal sealed partial class ClipSession{
  public int Cap=96;
  string lastOutput;int lastStart,lastEnd;long lastLength;DateTime lastWrite;
  public int LengthSeconds{get{return lastEnd-lastStart;}}
  public int First{get{return lastStart;}}
  bool Unchanged(){
   var file=new FileInfo(lastOutput);
   return file.Exists&&file.Length==lastLength&&file.LastWriteTimeUtc==lastWrite&&(file.Attributes&FileAttributes.ReparsePoint)==0;
  }
  internal static string Destination(string root,string place,string job,string session,DateTime stamp){
   return Path.Combine(root,History.Place(place)==place&&place!=null?"Place "+place:"Unassigned",stamp.ToString("yyyy-MM-dd"),session+" "+(History.ValidJob(job)?job.Substring(0,8):"Lobby"));
  }
  internal static IEnumerable<FileInfo> Tree(string root){
   var pending=new Stack<DirectoryInfo>();var first=new DirectoryInfo(root);if(!first.Exists)yield break;
   pending.Push(first);
   while(pending.Count>0){
    var d=pending.Pop();
    foreach(var item in d.EnumerateFileSystemInfos()){
     if((item.Attributes&FileAttributes.ReparsePoint)!=0)continue;
     if(item is DirectoryInfo)pending.Push((DirectoryInfo)item);else yield return (FileInfo)item;
    }
   }
  }
  internal static long FolderBytes(string root){return Tree(root).Sum(f=>f.Length);}
  internal static string Edit(string src,string root,double begin,double finish,int crop,int x,int y,int game,int mic,bool split,int budget,CancellationToken cancel,int[] mask=null,int size=0){
   if(double.IsNaN(begin)||double.IsNaN(finish)||begin<0||finish-begin<.1||finish>86400||crop<0||crop>3||game<0||game>200||mic<0||mic>200||x<0||x>100||y<0||y>100)throw new IOException("Check trim times, volume and crop.");
   var dir=Path.GetDirectoryName(src);
   var key=Guid.NewGuid().ToString("N");var temp=Path.Combine(dir,key+".partial");
   string output=Path.Combine(dir,"Edit "+DateTime.Now.ToString("HHmmss-fff")+"-"+key.Substring(0,6)+".mp4");
   var fmt=CultureInfo.InvariantCulture;
   var used=FolderBytes(root);long available=Math.Min(budget*1073741824L-used,(long)Available(root)-5L*1073741824L);
   CheckSpace(used,Available(root),1048576,budget);
   string filter=" -vf \"setpts=PTS-STARTPTS,fps=30\"";
   if(crop!=0){
    string ratio=new[]{"","1","9/16","16/9"}[crop];
    filter=" -vf \"setpts=PTS-STARTPTS,fps=30,crop=w='trunc(min(iw,ih*("+ratio+"))/2)*2':h='trunc(min(ih,iw/("+ratio+"))/2)*2':x=(iw-ow)*"+x+"/100:y=(ih-oh)*"+y+"/100\"";
   }
   if(size<0||size>500)throw new IOException("Use 0–500 MiB.");
   string encoding="-crf 20";
   if(mask!=null){
    if(mask.Length!=4||mask.Any(v=>v<0||v>10000)||mask[0]+mask[2]>10000||mask[1]+mask[3]>10000||mask[2]==0||mask[3]==0||crop!=0)throw new IOException("Select Original and redraw the privacy mask.");
    filter=filter.TrimEnd('"')+",drawbox=x=iw*"+mask[0]+"/10000:y=ih*"+mask[1]+"/10000:w=iw*"+mask[2]+"/10000+2:h=ih*"+mask[3]+"/10000+2:color=black:t=fill\"";
   }
   if(size>0){
    int rate=MediaPlan9.Rate(size,finish-begin,split);if(rate<100)throw new IOException("Increase the size or shorten the clip.");
    available=Math.Min(available,size*1048576L);
    filter=filter.TrimEnd('"')+",scale=-2:'trunc(min(ih,"+MediaPlan9.Height(rate)+")/2)*2'\"";
    encoding="-b:v "+rate+"k -maxrate "+rate+"k -bufsize "+rate+"k";
   }
   string gains=" -filter:a:0 volume="+(game/100d).ToString(fmt)+(split?" -filter:a:1 volume="+(mic/100d).ToString(fmt):"");
   string args="-n -protocol_whitelist file -f mp4 -ss "+begin.ToString(fmt)+" -i \""+src+"\" -t "+(finish-begin).ToString(fmt)+" -map 0:v:0 -map 0:a?"+filter+gains+" -c:v libx264 -threads 2 -preset veryfast "+encoding+" -c:a aac -b:a 160k -f mp4 \""+temp+"\"";
   try{
    using(var tool=new ClipSession(5,false,false)){
     tool.SetupJob();cancel.ThrowIfCancellationRequested();
     using(var p=tool.Launch(args,true)){
      try{p.PriorityClass=ProcessPriorityClass.BelowNormal;}catch{}
      while(!p.WaitForExit(250)){
       cancel.ThrowIfCancellationRequested();
       if(File.Exists(temp)&&new FileInfo(temp).Length>=available)throw new IOException("Export stopped at the storage limit.");
      }
      cancel.ThrowIfCancellationRequested();
      if(p.ExitCode!=0||!File.Exists(temp)||new FileInfo(temp).Length<512)throw new IOException("Could not export. Check the trim range and source file.");
      if(new FileInfo(temp).Length>available)throw new IOException("Size limit exceeded. Original retained.");
      CheckSpace(FolderBytes(root),Available(root),0,budget);
      File.Move(temp,output);
     }
    }
    return output;
   }finally{try{File.Delete(temp);}catch{}}
  }
 }
 public sealed partial class Shell{
  string clipRun,editing;readonly List<int> highlights=new List<int>();
  MediaElement player8;CancellationTokenSource editWork;
  void CancelEdit(){if(editWork!=null)editWork.Cancel();}
  System.Windows.Threading.DispatcherTimer previewClock;
  void ReleaseEditor(){if(previewClock!=null){previewClock.Stop();previewClock=null;}if(player8!=null){player8.Close();player8=null;}}
  void Highlight(){
   if(recorder==null||!recorder.Alive){Note("Enable replay before marking a highlight.");return;}
   int pos=recorder.PartNumber;
   if(highlights.Count==0||highlights.Last()!=pos)highlights.Add(pos);
   if(highlights.Count>1000)highlights.RemoveAt(0);
   Notify8("Highlight marked at "+Duration(pos)+"   ·   Save before it rolls out");
  }
  void ClipsView(StackPanel body,CancellationToken ct){
   if(editing!=null&&File.Exists(editing)){Editor(body,editing);return;}editing=null;
   var merge=Toggle(db.merge,v=>{db.merge=v;Redraw(4);});
   body.Children.Add(Pair(Row(Go("Replay setup",()=>Nav(5),132),Gap(Act(markKey?"Mark   Ctrl+Alt+M":"Mark highlight",Highlight,172),9),Gap(Act("More tools",()=>Open9(4)),9)),Row(T("Merge overlaps",13,Muted,true),Gap(merge,10))));
   body.Children.Add(Gap(Wrap("Overlapping saves from the same server and recording are extended up to 10 minutes. Highlight markers travel with saved footage."),0,11,0,14));
   Inline85(body,4,"Replay recovery & export","Recover GIFs and frames, combine highlights, set recording privacy.",panel=>MediaView(panel,Field85(place)));
   if(editWork!=null)body.Children.Add(GroupLine(T("Exporting an edited copy…"),Act("Cancel",CancelEdit)));
   ClipsList(body,ct);
  }
  async void ClipsList(StackPanel body,CancellationToken ct){
   try{
    string root=ClipSession.Movies;
    if(preview){body.Children.Add(T("Preview   ·   Local library disabled",13,Muted));return;}
    var clips=await Task.Run(()=>ClipSession.Tree(root).Where(f=>f.Extension.Equals(".mp4",StringComparison.OrdinalIgnoreCase)).OrderByDescending(f=>f.LastWriteTimeUtc).Take(1000).ToArray(),ct);
    ct.ThrowIfCancellationRequested();
    if(offset>=clips.Length)offset=0;
    if(clips.Length==0){body.Children.Add(Gap(Slab("Your first clip",Wrap("Enable replay in Roblox, mark a moment and save a clip. Select it here to trim, reframe or adjust audio.")),0,10));return;}
    foreach(var entry in clips.Skip(offset).Take(10)){
     var f=entry;var meta=ClipMeta(f.FullName);var parts=meta.FirstOrDefault()==null?new string[0]:meta[0].Split(' ');
     string placeId=parts.Length==2?History.Place(parts[0]):null;
     string name=placeId==null?f.Name:NameOf(placeId)+"   /   "+parts[1].Substring(0,Math.Min(8,parts[1].Length));
     var line=Col(T(name,15,Ink,true),T(f.LastWriteTime.ToString("MMM d   HH:mm:ss")+"   ·   "+(f.Length/1048576d).ToString("0.0")+" MiB   ·   "+f.Directory.Name+(meta.Length>3&&meta[3]!=""?"   ·   Marked":""),12,Muted));
     line.ToolTip=f.FullName;
     body.Children.Add(Gap(Box(Card,11,Pair(line,Go("Edit",()=>{editing=f.FullName;Redraw(4);},90)),14),0,0,0,8));
    }
    if(clips.Length>10)PageButtons(body,clips.Length,10);
   }catch{if(!ct.IsCancellationRequested)body.Children.Add(T("Could not read the clips folder.",13,Error));}
  }
  static string[] ClipMeta(string file){
   try{var meta=new FileInfo(file+".txt");if(meta.Exists&&meta.Length<65536)return File.ReadAllLines(meta.FullName);}catch{}return new string[0];
  }
  void Editor(StackPanel body,string path){
   var meta=ClipMeta(path);bool split=meta.Length>1&&meta[1]=="split";
   var video=player8=new MediaElement{LoadedBehavior=MediaState.Manual,UnloadedBehavior=MediaState.Close,Stretch=Stretch.Uniform,Height=232};
   var status=T(editWork==null?"Enter trim times in seconds. Export creates a new file.":"Exporting…",12,Muted);
   var begin=FieldText("0");var finish=FieldText(meta.Length>2?meta[2]:"");
   var seek=new Slider{Minimum=0,Maximum=600,VerticalAlignment=VerticalAlignment.Center};
   video.MediaOpened+=delegate{
    if(video.NaturalDuration.HasTimeSpan){seek.Maximum=video.NaturalDuration.TimeSpan.TotalSeconds;finish.Text=seek.Maximum.ToString("0.##");}
   };
   video.MediaFailed+=delegate{status.Text="Windows preview unavailable. You can still enter trim times.";};
   bool updating=false;
   var clock=previewClock=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(180)};
   clock.Tick+=delegate{if(video!=player8){clock.Stop();return;}updating=true;seek.Value=video.Position.TotalSeconds;updating=false;};
   video.MediaEnded+=delegate{clock.Stop();video.Stop();seek.Value=0;};
   video.MediaFailed+=delegate{clock.Stop();};
   seek.ValueChanged+=delegate{if(video==player8&&!updating){video.Position=TimeSpan.FromSeconds(seek.Value);status.Text="Position    "+seek.Value.ToString("0.0")+" s";}};
   video.Source=new Uri(path);video.Pause();
   int[] mask=null;
   var overlay9=new Canvas{Background=Brushes.Transparent,Width=1,Height=1};
   var layer=new Grid{Height=232,ClipToBounds=true};layer.Children.Add(video);layer.Children.Add(overlay9);
   Action fit=()=>{
    if(video.NaturalVideoWidth<1||layer.ActualWidth<1)return;
    double k=Math.Min(layer.ActualWidth/video.NaturalVideoWidth,232d/video.NaturalVideoHeight);
    overlay9.Width=video.NaturalVideoWidth*k;overlay9.Height=video.NaturalVideoHeight*k;
    if(mask!=null)Draw9(overlay9,mask);
   };
   video.MediaOpened+=delegate{fit();};layer.SizeChanged+=delegate{fit();};
   BindBox9(overlay9,r=>{mask=r;status.Text="One privacy mask applied to the full clip. Export with Original framing.";});
   var left=Col(Box("#050A15",11,layer),Gap(GridOf(true,new double[]{72,72,-1},Act("Play",()=>{video.Play();clock.Start();},67),Act("Pause",()=>{clock.Stop();video.Pause();},67),Gap(seek,8)),0,10));
   var marks=new WrapPanel();
   if(meta.Length>3)foreach(string m in meta[3].Split(',')){
    int at;if(!int.TryParse(m,out at)||at<0||at>600)continue;int n=at;
    marks.Children.Add(Gap(Act("◆ "+Duration(n),()=>{clock.Stop();seek.Value=n;video.Pause();},95),0,8,7));
   }
   left.Children.Add(marks);
   var right=new StackPanel();
   right.Children.Add(GroupLine(T("Trim range",15,Ink,true),Act("Back to clips",()=>{editing=null;Redraw(4);},127)));
   right.Children.Add(GridOf(true,new double[]{60,-1,60,-1},Act("In",()=>begin.Text=video.Position.TotalSeconds.ToString("0.##"),55),begin,Act("Out",()=>finish.Text=video.Position.TotalSeconds.ToString("0.##"),55),finish));
   int crop=0;var choice=new Border();Action draw=null;draw=()=>choice.Child=Choices(new[]{"Original","Square","9:16","16:9"},crop,n=>{crop=n;draw();});
   draw();right.Children.Add(Gap(choice,0,14,0,8));
   var x=FieldText("50");var y=FieldText("50");var game=FieldText("100");var mic=FieldText("100");mic.IsEnabled=split;
   right.Children.Add(GridOf(true,new double[]{-1,69,32,69},T("Crop position X / Y (%)",12,Muted),x,Gap(T("/",13,Muted),12),y));
   right.Children.Add(Gap(GridOf(true,new double[]{-1,69,32,69},T(split?"Game / mic gain (%)":"Track gain (%)",12,Muted),game,Gap(T("/",13,Muted),12),mic),0,8));
   var size=Entry85("0",null,70);var estimate=Wrap("0 keeps original quality settings.");
   Action predict=()=>{double a,b;int n;if(double.TryParse(begin.Text,out a)&&double.TryParse(finish.Text,out b)&&int.TryParse(size.Text,out n)){
    int rate=MediaPlan9.Rate(n,b-a,split);estimate.Text=n==0?"No size cap":rate<100?"Increase size or reduce duration.":rate+" kbps   ·   up to "+MediaPlan9.Height(rate)+"p";
   }else estimate.Text="Enter valid times and size.";};
   size.TextChanged+=delegate{predict();};begin.TextChanged+=delegate{predict();};finish.TextChanged+=delegate{predict();};
   right.Children.Add(GroupLine(T("Target MiB   /   0 = off",13,Ink),size));right.Children.Add(estimate);
   var wave=new Border();left.Children.Add(Gap(Row(Do9("Waveform",()=>Wave9(path,wave,seek,screen.Token)),Do9("Clear mask",()=>{mask=null;overlay9.Children.Clear();status.Text="Mask cleared."; })),0,10));
   left.Children.Add(wave);left.Children.Add(Wrap("Drag over the video to mask one region. Click a waveform peak to seek."));
   var export=Go("Export copy",async delegate{
    if(editWork!=null){status.Text="Wait for the current export or cancel it.";return;}
    double start,end;int gx,gy,g,m;
    if(!double.TryParse(begin.Text,out start)||!double.TryParse(finish.Text,out end)||!int.TryParse(x.Text,out gx)||!int.TryParse(y.Text,out gy)||!int.TryParse(game.Text,out g)||!int.TryParse(mic.Text,out m)){status.Text="Use numeric seconds and percentages.";return;}
    int limit;if(!int.TryParse(size.Text,out limit)||limit<0||limit>500){status.Text="Choose 0–500 MiB.";return;}var box9=mask;int format9=crop;
    ArmStop();var cancel=editWork=new CancellationTokenSource();status.Text="Exporting a copy…";clock.Stop();video.Pause();
    try{
     var target=await Task.Run(()=>ClipSession.Edit(path,ClipSession.Movies,start,end,format9,gx,gy,g,m,split,opt.StorageGB,cancel.Token,box9,limit));
     if(meta.Length>0)try{
      var marksOut=meta.Length>3?meta[3].Split(',').Select(v=>{int a;return int.TryParse(v,out a)?a:-1;}).Where(v=>v>=start&&v<end).Select(v=>(int)(v-start)):Enumerable.Empty<int>();
      File.WriteAllLines(target+".txt",new[]{meta[0],split?"split":"mix",(end-start).ToString("0.##"),String.Join(",",marksOut)});
     }catch{}
     lastClip=target;status.Text="Exported "+Path.GetFileName(target);Note(status.Text);
    }catch(Exception e){status.Text=cancel.IsCancellationRequested?"Export cancelled.":e.Message;Note(status.Text,true);}
    finally{editWork=null;UnregisterStop();cancel.Dispose();if(editing==null)Redraw(4);}
   },136);
   right.Children.Add(Gap(Row(export,Gap(Act("Cancel",CancelEdit),8)),0,13));
   body.Children.Add(GridOf(true,new double[]{-1.2,22,-1},left,new Border(),right));body.Children.Add(Gap(status,0,10));
  }
 }
}

