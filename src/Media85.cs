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
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Globalization;
using System.Security.Cryptography;
using Path=System.IO.Path;
namespace Hopline {

 internal sealed partial class ClipSession{
  public string zones85="";
  internal static bool Local85(string path) {
   if(String.IsNullOrWhiteSpace(path)||!Path.IsPathRooted(path)||path.StartsWith(@"\\")||path.IndexOf('"')>=0||!String.Equals(Path.GetExtension(path),".mp4",StringComparison.OrdinalIgnoreCase))return false;
   try{var full=Path.GetFullPath(path);return new DriveInfo(Path.GetPathRoot(full)).DriveType!=DriveType.Network&&File.Exists(full);}catch{return false;}
  }
  static Tuple<bool,double> Probe85(string path,CancellationToken cancel) {
   string encoder=FindMediaTool("ffmpeg.exe");
   string exe=encoder==null?null:Path.Combine(Path.GetDirectoryName(encoder),"ffprobe.exe");
   if(String.IsNullOrEmpty(exe)||!File.Exists(exe))throw new IOException("Reel export requires FFprobe from the same FFmpeg installation.");
   var pi=new ProcessStartInfo(exe,"-v error -protocol_whitelist file -f mp4 -show_entries stream=codec_type,duration:format=duration -of csv=p=0 \""+path+"\""){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true};
   using(var p=Process.Start(pi)){
    if(p==null)throw new IOException("FFprobe could not start.");
    try{
     var read=p.StandardOutput.ReadToEndAsync();var watch=Stopwatch.StartNew();
     while(!p.WaitForExit(100)){cancel.ThrowIfCancellationRequested();if(watch.ElapsedMilliseconds>8000)throw new IOException("Media analysis timed out.");}
     cancel.ThrowIfCancellationRequested();bool vid=false,aud=false;double stream=0,format=0,n;
     foreach(var line in read.GetAwaiter().GetResult().Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)){
      var kv=line.Trim().Split(',');
      if(kv[0]=="audio")aud=true;
      if(kv[0]=="video"&&!vid){vid=true;if(kv.Length>1&&double.TryParse(kv[1],NumberStyles.Float,CultureInfo.InvariantCulture,out n))stream=n;}
      if(kv.Length==1&&double.TryParse(kv[0],NumberStyles.Float,CultureInfo.InvariantCulture,out n))format=n;
     }
     double duration=stream>0?stream:format;
     if(p.ExitCode!=0||!vid||!(duration>0)||double.IsInfinity(duration))throw new IOException("Couldn't read the video duration. Choose a finished MP4.");
     return Tuple.Create(aud,duration);
    }finally{try{if(!p.HasExited){p.Kill();p.WaitForExit(1500);}}catch{}}
   }
  }
  internal string BufferMedia85(string root,bool gif,double ago,int length,int budget,CancellationToken cancel) {
   if(double.IsNaN(ago)||double.IsInfinity(ago)||ago<0||ago>300||length<1||length>10)throw new IOException("Use a valid replay offset and a 1–10 second GIF.");
   cancel.ThrowIfCancellationRequested();
   byte[][][] snapshot;byte[] title,meta;int frame=0;
   lock(sync){
    if(disposed||pieces.Count==0||ftyp==null||moov==null)throw new IOException("Enable replay and wait for its first second.");
    int count=pieces.Count;
    if(!gif&&ago>=count)throw new IOException("That moment has rolled out of the replay buffer.");
    var frames=pieces.ToArray();
    if(gif)snapshot=frames.Skip(Math.Max(0,count-length)).ToArray();
    else{
     // One 30-fps, keyframe-aligned fragment per second; index 0 is the latest completed frame.
     int back=(int)Math.Floor(ago*30+0.000001),index=count-1-back/30;
     if(index<0)throw new IOException("That moment has rolled out of the replay buffer.");
     snapshot=new[]{frames[index]};frame=29-back%30;
    }
    title=ftyp;meta=moov;
   }
   Directory.CreateDirectory(root);
   long used=FolderBytes(root),cap=Math.Min(budget*1073741824L-used,(long)Available(root)-5L*1073741824L);
   CheckSpace(used,Available(root),1048576,budget);
   string ext=gif?".gif":".png",stem=(gif?"Replay GIF ":"Recovered frame ")+DateTime.Now.ToString("yyyyMMdd HHmmss")+" "+Guid.NewGuid().ToString("N").Substring(0,8);
   string path=Path.Combine(root,stem+ext),tmp=Path.Combine(root,stem+".partial"+ext);
   string filter=gif?"setpts=PTS-STARTPTS,fps=12,scale='min(480,iw)':-2,split[a][b];[a]palettegen=max_colors=128[p];[b][p]paletteuse=dither=bayer":"select='lte(n,"+frame+")',reverse";
   string args="-n -filter_threads 1 -filter_complex_threads 1 -threads 2 -protocol_whitelist pipe -f mp4 -i pipe:0 -map 0:v:0 -an -vf \""+filter+"\" "+(gif?"-loop 0 ":"-frames:v 1 -update 1 ")+"-threads 2 \""+tmp+"\"";
   try{
    using(var tool=new ClipSession(5,false,false)){
     tool.SetupJob(); using(var p=tool.Launch(args,false)){
      try{p.PriorityClass=ProcessPriorityClass.BelowNormal;}catch{}
      using(cancel.Register(()=>{try{if(!p.HasExited)p.Kill();}catch{}}))
      using(var timeout=new System.Threading.Timer(delegate{try{if(!p.HasExited)p.Kill();}catch{}},null,30000,Timeout.Infinite)){
       try{using(var input=p.StandardInput.BaseStream){input.Write(title,0,title.Length);input.Write(meta,0,meta.Length);foreach(var part in snapshot)foreach(var box in part){cancel.ThrowIfCancellationRequested();input.Write(box,0,box.Length);}}}catch(IOException){cancel.ThrowIfCancellationRequested();throw;}
       while(!p.WaitForExit(100)){cancel.ThrowIfCancellationRequested();if(File.Exists(tmp)&&new FileInfo(tmp).Length>cap)throw new IOException("Not enough storage to finish.");}
       cancel.ThrowIfCancellationRequested();
       if(p.ExitCode!=0||!File.Exists(tmp)||new FileInfo(tmp).Length<100)throw new IOException("Could not decode the selected replay moment.");
       if(new FileInfo(tmp).Length>cap)throw new IOException("Export exceeds the storage budget.");
       CheckSpace(FolderBytes(root),Available(root),0,budget);File.Move(tmp,path);return path;
      }
     }
    }
   }finally{try{File.Delete(tmp);}catch{}}
  }
  internal static string Produce85(string root,string[] parts,double[] times,double length,int mode,int mb,int budget,CancellationToken cancel,bool cinema=false,int mix=0){
   cancel.ThrowIfCancellationRequested();var fmt=CultureInfo.InvariantCulture;
   if(parts==null||times==null||mode<0||mode>4||mode==3&&parts.Length!=2||((mode==0||mode==1||mode==2)&&parts.Length!=1)||parts.Length==0||length<.2||length>600||double.IsNaN(length)||parts.Length>10||times.Any(x=>x<0||x>86400||double.IsNaN(x))||parts.Length!=times.Length||mb<1||mb>500)throw new IOException("Check the range, size and clip selection.");
   Directory.CreateDirectory(root);
   long free=Math.Min((long)Available(root)-5368709120L,budget*1073741824L-FolderBytes(root));
   if(mode==2)free=Math.Min(free,mb*1048576L);
   if(free<1048576)throw new IOException("Storage limit reached.");
   string ext=mode==0?".gif":mode==1?".png":".mp4";
   string name="Studio "+DateTime.Now.ToString("yyyyMMdd HHmmss")+" "+Guid.NewGuid().ToString("N").Substring(0,6);
   string file=Path.Combine(root,name+ext),tmp=Path.Combine(root,name+".partial"+ext);
   string args="-n -filter_threads 1 -filter_complex_threads 1 ";
   for(int i=0;i<parts.Length;i++){
    if(!Local85(parts[i]))throw new IOException("Select local MP4 files.");
    args+="-protocol_whitelist file -f mp4 -threads 2 -ss "+times[i].ToString(fmt)+" -t "+length.ToString(fmt)+" -i \""+parts[i]+"\" ";
   }
   if(mode==0)args+="-vf \"fps=12,scale=480:-2,split[a][b];[a]palettegen=max_colors=128[p];[b][p]paletteuse=dither=bayer\" -loop 0 ";
   else if(mode==1)args+="-frames:v 1 -update 1 ";
   else{
    if(mode==3||mode==4){
     var sb=new StringBuilder();string inputs="";
     var stats=parts.Select(path=>Probe85(path,cancel)).ToArray();
     bool sound=mode==4&&stats.Any(s=>s.Item1);double common=length;
     for(int i=0;i<parts.Length;i++){
      double duration=Math.Min(length,stats[i].Item2-times[i]);common=Math.Min(common,duration);
      if(duration<0.035)throw new IOException("Clip "+(i+1)+" starts after its last usable frame.");
      var dur=duration.ToString("0.######",fmt);
      sb.Append("["+i+":v:0]setpts=PTS-STARTPTS,fps=30,scale=640:360:force_original_aspect_ratio=decrease,pad=640:360:(ow-iw)/2:(oh-ih)/2,setsar=1,format=yuv420p"+(cinema?",fade=t=in:st=0:d=0.15,fade=t=out:st="+Math.Max(0,duration-.15).ToString("0.###",fmt)+":d=0.15":"")+"[v"+i+"];");
      if(sound){
       if(stats[i].Item1)sb.Append("["+i+":a:0]asetpts=PTS-STARTPTS,aresample=48000,aformat=sample_fmts=fltp:channel_layouts=stereo"+(mix==1?",highpass=f=70,equalizer=f=2500:t=q:w=1:g=3,acompressor=threshold=0.2:ratio=3,loudnorm=I=-16:TP=-2:LRA=9,aresample=48000":"")+",apad,atrim=duration="+dur+"[a"+i+"];");
       else sb.Append("anullsrc=r=48000:cl=stereo,atrim=duration="+dur+",asetpts=PTS-STARTPTS[a"+i+"];");
      }
      inputs+="[v"+i+"]"+(sound?"[a"+i+"]":"");
     }
     if(mode==3)args+="-filter_complex \""+sb+inputs+"hstack=inputs=2:shortest=1[out]\" -map \"[out]\" -map 0:a:0? -t "+common.ToString("0.######",fmt)+" ";
     else args+="-filter_complex \""+sb+inputs+"concat=n="+parts.Length+":v=1:a="+(sound?"1[out][mix]":"0[out]")+"\" -map \"[out]\" "+(sound?"-map \"[mix]\" ":"-an ");
    }else args+="-map 0:v:0 -map 0:a:0? -vf \"scale=trunc(iw/2)*2:trunc(ih/2)*2\" ";
    int rate=(int)(free*7.0/1000/length)-112;
    if(mode==2&&rate<90)throw new IOException("Shorten the clip or raise the target size.");
    args+="-c:v libx264 -threads 2 -preset veryfast -pix_fmt yuv420p "+(mode==2?"-b:v "+rate+"k -maxrate "+rate+"k -bufsize "+rate+"k":"-crf 21")+" -c:a aac -b:a 96k -movflags +faststart ";
   }
   try{
    using(var tool=new ClipSession(5,false,false)){
     tool.SetupJob();cancel.ThrowIfCancellationRequested();
     using(var p=tool.Launch(args+"\""+tmp+"\"",true)){
      try{p.PriorityClass=ProcessPriorityClass.BelowNormal;}catch{}
      while(!p.WaitForExit(200)){cancel.ThrowIfCancellationRequested();if(File.Exists(tmp)&&new FileInfo(tmp).Length>free)throw new IOException("Export exceeds the limit. Try a shorter range.");}
      cancel.ThrowIfCancellationRequested();
      if(p.ExitCode!=0||!File.Exists(tmp)||new FileInfo(tmp).Length<100)throw new IOException("Check the selected MP4s and timestamps.");
      if(new FileInfo(tmp).Length>free)throw new IOException("Size target exceeded. Try a shorter range.");
      CheckSpace(FolderBytes(root),Available(root),0,budget);File.Move(tmp,file);return file;
     }
    }
   }finally{try{File.Delete(tmp);}catch{}}
  }
 }
 public sealed partial class Shell{
  string rewind85="0",recordGame85,recordFilters85;
  string VerifiedMaskGame85(){
   if(InGame)return live.place;
   if(Data85.games.Values.Any(f=>f!=null&&!String.IsNullOrWhiteSpace(f.zones)))throw new IOException("Replay privacy: wait for a confirmed Roblox experience before recording.");
   return null;
  }
  bool Scope85(){
   if(recorder==null)return false;
   try{var id=VerifiedMaskGame85();if(Zones85(id)!=recordFilters85||(id!=recordGame85&&!String.IsNullOrEmpty(recordFilters85)))throw new IOException("Replay stopped: game or privacy zones changed. Restart to use the new masks.");return true;}
   catch(Exception ex){if(job85!=null)job85.Cancel();StopReplay(ex.Message);return false;}
  }
  void InstantGif85(){BufferShot85(true);}
  async void BufferShot85(bool gif){
   if(preview||closing)return;
   if(recorder==null){Say85("Enable the Roblox replay buffer first.");return;}
   if(!Scope85())return;
   if(job85!=null||editWork!=null){Say85("An export is already running.");return;}
   double ago=0;if(!gif&&!double.TryParse(rewind85,out ago)){Say85("Enter seconds back from the latest buffered frame.");return;}
   var session=recorder;Enable85();if(!active85){Say85("Free the emergency stop shortcut before export.");return;}
   var cancel=job85=new CancellationTokenSource();
   try{
    string dir=ClipSession.Movies;int budget=opt.StorageGB;
    var file=await Task.Run(()=>session.BufferMedia85(dir,gif,ago,5,budget,cancel.Token));
    if(!closing)Say85("Saved "+Path.GetFileName(file));
   }catch(Exception e){if(!closing)Say85(cancel.IsCancellationRequested?"Export cancelled.":e.Message);}
   finally{job85=null;cancel.Dispose();}
  }
  string Zones85(string id){
   if(id==null)return "";var f=Field85(id);if(String.IsNullOrWhiteSpace(f.zones))return "";var filters="";
   foreach(var area in f.zones.Split(';')){
    int[] a=Region85(area);if(a==null||filters.Length>1800)throw new IOException("Correct the privacy areas in Sessions > Clips before recording.");
    filters+=",drawbox=x=iw*"+a[0]+"/100:y=ih*"+a[1]+"/100:w=iw*"+a[2]+"/100:h=ih*"+a[3]+"/100:color=black:t=fill";
   }return filters;
  }
  CancellationTokenSource job85;string[] parts85=new string[0];string ts85="0",len85="5",size85="10",tsB85="0";
  static string FirstMark85(string file){
   var m=ClipMeta(file);return m.Length>3&&m[3].Length>0?m[3].Split(',')[0]:"0";
  }
  void SelectMedia85(){
   var d=new Microsoft.Win32.OpenFileDialog{Multiselect=true,Filter="Local video|*.mp4"};
   if(Directory.Exists(ClipSession.Movies))d.InitialDirectory=ClipSession.Movies;
   if(d.ShowDialog(this)!=true)return;
   parts85=d.FileNames.Take(10).ToArray();ts85=FirstMark85(parts85[0]);tsB85=parts85.Length>1?FirstMark85(parts85[1]):"0";Redraw(4);
  }
  void MediaView(StackPanel b,Fields85 f){
   Section85(b,"Recover from the replay buffer",Wrap("Replay must already be on. Ctrl+Alt+G saves the latest five buffered seconds as a GIF. Recover a full-resolution PNG from seconds back (0 = latest completed frame)."),Row(Go("Last 5s GIF",InstantGif85,126),Gap(Label85("Seconds back",Entry85(rewind85,v=>rewind85=v,96)),10),Gap(Act("Recover frame",()=>BufferShot85(false),136),8)));
   Section85(b,"Export studio",GroupLine(Wrap(parts85.Length==0?"Select a recording or up to ten MP4s. The first saved marker sets the start.":String.Join("   /   ",parts85.Select(Path.GetFileName))),Act("Choose files",SelectMedia85,128)),
    Row(Label85("Start A (s)",Entry85(ts85,v=>ts85=v,118)),Gap(Label85("Start B (s)",Entry85(tsB85,v=>tsB85=v,118)),14),Gap(Label85("Length (s)",Entry85(len85,v=>len85=v,118)),14),Gap(Label85("Limit (MiB)",Entry85(size85,v=>size85=v,118)),14),Gap(Act("Folder",()=>OpenClips(false)),16)),
    Row(Go("GIF",()=>Make85(0),85),Gap(Act("PNG frame",()=>Make85(1),115),8),Gap(Act("Discord size",()=>Make85(2),124),8),Gap(Act("Side by side",()=>Make85(3),127),8),Gap(Act("Reel",()=>Make85(4),82),8),Gap(Act("Cancel",()=>{if(job85!=null)job85.Cancel();}),8)),
    Wrap("Side by side aligns two clips at A and B using the first audio track from A. Reel joins the marked ranges in order with each clip’s first audio track, or silence where a clip has none. Separate microphone tracks are not included. Start A and B control the first two segments."),
    Row(Act("Swap A / B",()=>{if(parts85.Length<2)return;var x=parts85[0];parts85[0]=parts85[1];parts85[1]=x;var t=ts85;ts85=tsB85;tsB85=t;Redraw(4);},120),Gap(Go("POV player",Play85,132),8)));
   if(place!=null)Section85(b,"Recording privacy",Wrap("Black rectangles for this game at replay startup. Separate areas with a semicolon. Replay stops if the active game’s privacy masks change."),
    Row(Label85("Mask areas (%)",Entry85(f.zones,v=>f.zones=v,385)),Gap(Go("Add area",()=>Select85(f,2)),8),Gap(Act("Clear",()=>{f.zones="";Store85();Redraw(4);}),8)));
  }
  bool Args85(out double[] times,out double len,out int size){
   times=new double[parts85.Length];len=0;size=0;
   return times.Length>0&&double.TryParse(ts85,out times[0])&&(times.Length<2||double.TryParse(tsB85,out times[1]))&&double.TryParse(len85,out len)&&int.TryParse(size85,out size);
  }
  Window povWindow;
  void Play85(){
   double[] times;double len;int size;
   if(!Args85(out times,out len,out size)||times.Length<2||!parts85.Take(2).All(ClipSession.Local85)||times.Take(2).Any(x=>x<0||x>86400||double.IsNaN(x))||double.IsNaN(len)||len<.2||len>600){Say85("Choose two local MP4s, valid offsets, and a length between 0.2 and 600 seconds.");return;}
   if(povWindow!=null)povWindow.Close();
   var w=povWindow=new Window{Title="BestClient    /    POV",Background=B(Dark),Width=880,Height=480,MinWidth=650,MinHeight=300,Owner=this};
   var a=new MediaElement{LoadedBehavior=MediaState.Manual,UnloadedBehavior=MediaState.Close,Volume=.6};var d=new MediaElement{LoadedBehavior=MediaState.Manual,UnloadedBehavior=MediaState.Close,IsMuted=true};var panel=new Grid();panel.Children.Add(a);panel.Children.Add(d);
   var status=T("Opening local perspectives...",13,Frost);bool openedA=false,openedB=false,playing=false,failed=false,ended=false;double limit=len;
   var clock=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(150)};
   Action<int> show=i=>{panel.ColumnDefinitions.Clear();foreach(double width in new[]{i==2?0:1,i==1?0:1})panel.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(width,GridUnitType.Star)});Grid.SetColumn(d,1);a.IsMuted=i==2;d.IsMuted=i!=2;};show(0);
   Action pause=()=>{playing=false;clock.Stop();a.Pause();d.Pause();};
   Action stop=()=>{pause();ended=true;status.Text="End of common range. Restart to compare again.";};
   Action begin=()=>{
    if(!openedA||!openedB||failed)return;
    if(limit<.035){pause();status.Text="The selected offsets have no overlapping video. Choose earlier start times.";return;}
    a.Position=TimeSpan.FromSeconds(times[0]);d.Position=TimeSpan.FromSeconds(times[1]);ended=false;playing=true;a.Play();d.Play();clock.Start();status.Text="Playing from selected markers.";
   };
   Action ready=()=>{
    if(!openedA||!openedB||failed)return;
    if(a.NaturalDuration.HasTimeSpan)limit=Math.Min(limit,a.NaturalDuration.TimeSpan.TotalSeconds-times[0]);
    if(d.NaturalDuration.HasTimeSpan)limit=Math.Min(limit,d.NaturalDuration.TimeSpan.TotalSeconds-times[1]);
    begin();
   };
   a.MediaOpened+=delegate{openedA=true;ready();};d.MediaOpened+=delegate{openedB=true;ready();};
   a.MediaEnded+=delegate{if(playing)stop();};d.MediaEnded+=delegate{if(playing)stop();};
   Action unavailable=()=>{failed=true;pause();status.Text="Windows could not preview this file. Side by side export is still available in Clips.";};
   a.MediaFailed+=delegate{unavailable();};d.MediaFailed+=delegate{unavailable();};
   clock.Tick+=delegate{if(!playing)return;double elapsed=Math.Max(0,a.Position.TotalSeconds-times[0]);
    if(elapsed>=limit){stop();return;}
    double expected=times[1]+elapsed;if(Math.Abs(d.Position.TotalSeconds-expected)>.18)d.Position=TimeSpan.FromSeconds(expected);
    status.Text=elapsed.ToString("0.0")+" / "+limit.ToString("0.0")+" s    |    Both perspectives use the same timeline.";
   };
   w.Content=GridOf(false,new double[]{-1,74},panel,Col(Row(Act("A",()=>show(1)),Act("Both",()=>show(0)),Act("B",()=>show(2)),Act("Restart",begin),Act("Pause",()=>{if(!playing)return;pause();status.Text="Paused.";}),Go("Play",()=>{if(!openedA||!openedB||failed||playing)return;if(ended||limit<.035){begin();return;}playing=true;a.Play();d.Play();clock.Start();})),status));
   w.Closed+=delegate{failed=true;playing=false;clock.Stop();a.Close();d.Close();povWindow=null;};w.Show();
   a.Source=new Uri(parts85[0]);d.Source=new Uri(parts85[1]);a.Pause();d.Pause();
  }
  async void Make85(int mode){
   if(job85!=null||editWork!=null||preview)return;
   double[] times;double len;int size;if(!Args85(out times,out len,out size)||mode==3&&times.Length<2){Say85("Select clips and enter valid times.");return;}
   var parts=parts85.Take(mode==3?2:mode==4?10:1).ToArray();times=times.Take(parts.Length).ToArray();
   for(int i=2;i<parts.Length;i++)double.TryParse(FirstMark85(parts[i]),out times[i]);
   Enable85();if(!active85)return;
   var c=job85=new CancellationTokenSource();Say85("Exporting a local copy…");
   try{var name=await Task.Run(()=>ClipSession.Produce85(ClipSession.Movies,parts,times,len,mode,size,opt.StorageGB,c.Token));Say85("Saved "+Path.GetFileName(name));}
   catch(Exception ex){Say85(ex.Message);}finally{job85=null;c.Dispose();}
  }

  bool black85,sampling85,pollLag85,lagBusy85;long lastSample85=-1,lastProbe85=-5000,previousLate85=-1;int diagVersion85;
  readonly Queue<Perf85> samples85=new Queue<Perf85>();
  Dictionary<int,double> cpu85=new Dictionary<int,double>();
  string report85="",latency85="off";TextBlock detail85;
  sealed class Perf85 {
   public long at,ram=-1,free=-1,late=-1;public int pid;public double player=-1,topCpu;
   public string stamp,top,gpu="n/a",net="off";
   public string Row(){return string.Format(CultureInfo.InvariantCulture,"{0}   Roblox {1} CPU / {2} MiB   ·   Free {3} MiB   ·   {4}   ·   DWM late {5}   ·   {6}   ·   Web {7}",stamp,player<0?"n/a":player.ToString("0.#")+"%",ram<0?"n/a":ram.ToString(),free<0?"n/a":free.ToString(),top==null?"other CPU n/a":top+" "+topCpu.ToString("0.#")+"%",late<0?"n/a":late.ToString(),gpu,net);}
  }
  [StructLayout(LayoutKind.Sequential)]struct Mem85{public uint size,load;public ulong total,avail,pageTotal,pageAvail,virtualTotal,virtualAvail,extended;}
  [DllImport("kernel32.dll",SetLastError=true)]static extern bool GlobalMemoryStatusEx(ref Mem85 v);
  [DllImport("dwmapi.dll")]static extern int DwmGetCompositionTimingInfo(IntPtr hwnd,[In,Out]byte[] timing);
  static long TotalLate85(){
   // Windows SDK DWM_TIMING_INFO is explicitly packed at 1 byte; cFramesLate is at offset 112.
   // cFramesMissed is per-window and is not valid for the required null hwnd on current Windows.
   try{byte[] info=new byte[292];BitConverter.GetBytes(info.Length).CopyTo(info,0);
    return DwmGetCompositionTimingInfo(IntPtr.Zero,info)==0?BitConverter.ToInt64(info,112):-1;}catch{return -1;}
  }
  static long LateDelta85(long previous,long next){return previous<0||next<previous?-1:next-previous;}
  void ResetPerf85(){diagVersion85++;samples85.Clear();cpu85=new Dictionary<int,double>();lastSample85=-1;lastProbe85=-5000;previousLate85=-1;latency85=pollLag85?"pending":"off";}
  async void Sample85(){
   if(sampling85||!black85||competitive||closing)return;long at=Now;
   if(lastSample85>=0&&at-lastSample85<950)return;
   sampling85=true;int version=diagVersion85,epoch=epoch85;long dt=at-lastSample85;
   bool baseline=lastSample85>=0&&dt>0&&dt<=4500;
   var prior=cpu85;var next=new Dictionary<int,double>();long totalLate=-1;
   try{
    var snap=await Task.Run(()=>{
     var pnt=new Perf85{at=at,stamp=DateTime.Now.ToString("HH:mm:ss")};int players=0;
     foreach(var p in Process.GetProcesses())using(p)try{
      int id=p.Id;if(id<=0)continue;double t=p.TotalProcessorTime.TotalMilliseconds,old;next[id]=t;
      double percent=baseline&&prior.TryGetValue(id,out old)&&t>=old?Math.Min(100,(t-old)*100.0/(dt*Environment.ProcessorCount)):-1;
      if(p.ProcessName.Equals("RobloxPlayerBeta",StringComparison.OrdinalIgnoreCase)){players++;pnt.pid=id;pnt.player=percent;pnt.ram=p.WorkingSet64/1048576;}
      else if(percent>0&&percent>pnt.topCpu){pnt.topCpu=percent;pnt.top=p.ProcessName;}
     }catch{}
     if(players!=1){pnt.pid=0;pnt.player=-1;pnt.ram=-1;}
     var m=new Mem85{size=(uint)Marshal.SizeOf(typeof(Mem85))};if(GlobalMemoryStatusEx(ref m))pnt.free=(long)(m.avail/1048576);
     totalLate=TotalLate85();return pnt;
    });
    if(!black85||competitive||closing||epoch!=epoch85||version!=diagVersion85)return;
    snap.late=baseline?LateDelta85(previousLate85,totalLate):-1;previousLate85=totalLate;lastSample85=at;cpu85=next;
    if(at-lastProbe85>=5000){lastProbe85=at;if(snap.pid>0)GPU(snap.pid);if(pollLag85)Latency85(version,epoch);}
    snap.gpu=snap.pid>0?gpuLabel:"GPU n/a";snap.net=latency85;samples85.Enqueue(snap);
    while(samples85.Count>32||samples85.Count>0&&samples85.Peek().at<at-30000)samples85.Dequeue();
   }catch{}finally{sampling85=false;}
  }
  static void ObserveFault85(Task task){task.ContinueWith(t=>{var ignored=t.Exception;},TaskContinuationOptions.OnlyOnFaulted);}
  async void Latency85(int version,int epoch){
   if(lagBusy85)return;lagBusy85=true;string value="unavailable";
   try{using(var c=new System.Net.Sockets.TcpClient()){
    var sw=Stopwatch.StartNew();var task=c.ConnectAsync("www.roblox.com",443);
    if(await Task.WhenAny(task,Task.Delay(2000))==task){await task;value=sw.ElapsedMilliseconds+" ms";}
    else {value="timeout";ObserveFault85(task);}
   }}catch{value="offline";}finally{lagBusy85=false;}
   if(version==diagVersion85&&epoch==epoch85&&black85&&pollLag85&&!competitive&&!closing)latency85=value;
  }
  static string DescribePerf85(Perf85[] recent){
   if(recent.Length==0)return "No samples in the preceding 30 seconds.";
   var hints=new List<string>();
   if(recent.Any(s=>s.late>0))hints.Add("desktop compositor was late (not a Roblox frame-time measurement)");
   if(recent.Any(s=>Regex.IsMatch(s.gpu,@"^3D (9\d|100)%$")))hints.Add("high Roblox 3D GPU usage");
   if(recent.Any(s=>s.free>=0&&s.free<1024))hints.Add("under 1 GiB available memory");
   if(recent.Any(s=>s.topCpu>=35))hints.Add("another process used at least 35% of total CPU");
   if(recent.Any(s=>{int ms;return s.net=="timeout"||s.net=="offline"||int.TryParse(s.net.Split(' ')[0],out ms)&&ms>=200;}))hints.Add("slow or unavailable website connection (not server ping)");
   return "Last "+((recent.Last().at-recent.First().at)/1000d).ToString("0.#")+" s   /   "+recent.Length+" samples\n"+
    (hints.Count==0?"No clear cause in available counters.":"Possible contributors, not proof: "+String.Join("; ",hints)+".")+"\n"+String.Join("\n",recent.Reverse().Select(x=>x.Row()));
  }
  void Report85(){
   var recent=samples85.Where(x=>Now-x.at<=30000).ToArray();
   if(recent.Length==0){Say85("Enable Black Box and let it sample first.");return;}
   report85=DescribePerf85(recent);if(detail85!=null)detail85.Text=report85;Notify8("Captured "+recent.Length+" samples   /   Sessions > Performance");
  }
  void System85(StackPanel b){
   b.Children.Add(Setting("Competitive mode","Suspend background checks, idle refresh, diagnostics and decorative animation.",Toggle(competitive,x=>{competitive=db.competitive85=x;UpdatePower();Save();if(x){covers.Clear();answers.Clear();if(povWindow!=null)povWindow.Close();}})));
   b.Children.Add(Setting("Black Box   /   Ctrl+Alt+B","Opt-in local performance history. No website probes until requested; paused in Competitive.",Toggle(black85,x=>{if(x)Enable85();black85=x&&active85;ResetPerf85();})));
   b.Children.Add(Setting("Include connection probe","While Black Box is active, time a TCP connection to www.roblox.com:443 every 5 s. This is not game-server ping.",Toggle(pollLag85,x=>{pollLag85=x;ResetPerf85();})));
   detail85=Wrap(report85,1300);
   Section85(b,"Performance report",Wrap("Player CPU (% of all cores), RAM and 3D GPU; free system memory, busiest other process, and desktop compositor delays. Exact Roblox frame times and game-server ping are unavailable."),
    Row(Go("Snapshot",Report85),Gap(Act("Copy report",()=>Copy(report85),125),8),Gap(Act("Clear",()=>{ResetPerf85();detail85.Text=report85="";}),8)),detail85);
   using(var p=Process.GetCurrentProcess())Section85(b,"Resource snapshot",Wrap("Working set   "+(p.WorkingSet64/1048576d).ToString("0.0")+" MiB     /     Managed   "+(GC.GetTotalMemory(false)/1048576d).ToString("0.0")+" MiB     /     Art cache   "+(CachedBytes/1048576d).ToString("0.0")+" MiB     /     Replay   "+(recorder==null?0:recorder.Memory).ToString("0.0")+" MiB     /     API cache   "+answers.Count+" entries     /     Samples   "+samples85.Count),Row(Act("Refresh",()=>Redraw(5))));
   var rows=new StackPanel();
   for(int i=0;i<keys85.Length;i++)rows.Children.Add(GroupLine(T(keys85[i],14,Ink),T(ok85[i]?"Registered":"Busy",13,ok85[i]?Green:Accent)));
   for(int i=0;i<3;i++){
    bool mine=i==0?captureKey:i==1?playKey:saveKey;int code=i==0?opt.Capture:i==1?opt.Play:opt.ClipKey;int mods=i==0?opt.CaptureMods:i==1?opt.PlayMods:opt.ClipMods;
    bool ok=mine||!preview&&RegisterHotKey(handle,88,(uint)(mods|0x4000),(uint)code);if(ok&&!mine)UnregisterHotKey(handle,88);
    rows.Children.Add(GroupLine(T(new[]{"Capture","Click","Replay"}[i]+"   "+BindName(i),14,Ink),T(mine?"Registered":ok?"Available":"Busy",13,ok?Green:Accent)));
   }
   Section85(b,"Shortcut conflicts",rows);
  }
 }
}

