using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32.SafeHandles;
using Path=System.IO.Path;
namespace Hopline {
 // Bounded queue of compressed one-second fragments. Only the verified Roblox window is passed to Windows Graphics Capture.
 internal sealed partial class ClipSession:IDisposable {
  public static string Movies{get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),"BestClient");}}

  public readonly int seconds;
  public readonly Mixer audio;
  bool HasAudio{get{return audio.Game||audio.Mic;}}
  readonly string exe;
  Process encoder,exporter;
  public Process[] Processes9(){return new[]{encoder,exporter};}
  volatile bool disposed;
  readonly object sync=new object();
  SafeFileHandle job;
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern SafeFileHandle CreateJobObject(IntPtr attr,string name);
  [DllImport("kernel32.dll")]static extern bool SetInformationJobObject(SafeFileHandle h,int type,IntPtr data,uint size);
  [DllImport("kernel32.dll")]static extern bool AssignProcessToJobObject(SafeFileHandle h,IntPtr p);
  public bool Mask;
  public ClipSession(int length,bool game=true,bool mic=false,bool split=false){
   exe=FindMediaTool("ffmpeg.exe");
   if(exe==null)throw new FileNotFoundException("FFmpeg is missing. Install FFmpeg and add its bin folder to PATH.");
   audio=new Mixer(game,mic,split);
   seconds=Math.Max(5,Math.Min(300,length));

  }
  internal static string FindMediaTool(string name){
   if(name!="ffmpeg.exe"&&name!="ffprobe.exe")return null;
   string link=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Microsoft","WinGet","Links",name);
   if(File.Exists(link))return link;
   foreach(string item in (Environment.GetEnvironmentVariable("PATH")??"").Split(Path.PathSeparator)){
    try{
     string dir=Environment.ExpandEnvironmentVariables(item.Trim().Trim('"'));
     if(String.IsNullOrEmpty(dir)||dir.Length<3||!Char.IsLetter(dir[0])||dir[1]!=':'||(dir[2]!='\\'&&dir[2]!='/'))continue;
     dir=Path.GetFullPath(dir);string root=Path.GetPathRoot(dir);
     if(String.IsNullOrEmpty(root)||new DriveInfo(root).DriveType==DriveType.Network)continue;
     string found=Path.Combine(dir,name);if(File.Exists(found))return found;
    }catch{}
   }
   return null;
  }
  void SetupJob(){
   job=CreateJobObject(IntPtr.Zero,null);
   int size=IntPtr.Size==8?144:112;
   IntPtr p=Marshal.AllocHGlobal(size);
   try{
    Marshal.Copy(new byte[size],0,p,size);
    Marshal.WriteInt32(p,16,0x2000);
    if(job.IsInvalid||!SetInformationJobObject(job,9,p,(uint)size))throw new IOException("Unable to set up capture cleanup.");
   }finally{Marshal.FreeHGlobal(p);}
  }
  Process Launch(string args,bool reading){
   var start=new ProcessStartInfo(exe,"-hide_banner -loglevel error -nostdin "+args){
    UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden,RedirectStandardInput=!reading||HasAudio,RedirectStandardOutput=reading
   };
   var p=Process.Start(start);
   if(p==null)throw new IOException("Could not start FFmpeg.");
   try{
    if(!AssignProcessToJobObject(job,p.Handle)&&!p.HasExited)throw new IOException("Unable to supervise recording.");
   }catch{Kill(p);throw;}
   return p;
  }
  public void Start(IntPtr window,int quality,double ratio=1.7777778,int pid=0){
   SetupJob();
   int height=quality==0?480:quality==1?720:1080;
   string source;
#if PREVIEW
   source="testsrc2=size=480x270:rate=30:duration="+(seconds+6);
#else
   if(window==IntPtr.Zero)throw new InvalidOperationException("No Roblox window detected.");
   int width=Math.Max(2,Math.Min(2560,2*(int)Math.Round(height*ratio/2)));
   source="gfxcapture=hwnd="+window.ToInt64()+":max_framerate=30:capture_cursor=1:resize_mode=scale_aspect:width="+width+":height="+height+":output_fmt=bgra,hwdownload,format=bgra";
#endif
   int rate=Math.Min(quality==0?2500:quality==1?4500:6500,Math.Max(850,Cap*7000/seconds-(audio.Split?256:HasAudio?160:0)));
   string input=HasAudio?"-probesize 32 -analyzeduration 0 -f s16le -ar 48000 -ac 2 -i pipe:0 ":"";
   string sound=HasAudio?" -map 0:a:0 -c:a aac -b:a 160k -shortest ":" -an ";
   string channels="";
   source+=zones85;
   if(Mask)source+=",drawbox=x=0:y=0:w=iw*0.36:h=ih*0.38:color=black:t=fill";
   if(audio.Split){
    input=input.Replace("-ac 2","-ac 4 -channel_layout quad");
    channels=";[0:a]asplit=2[ga][ma];[ga]pan=stereo|c0=c0|c1=c1[game];[ma]pan=stereo|c0=c2|c1=c3[mic]";
    sound=" -map \"[game]\" -map \"[mic]\" -c:a aac -b:a 128k -metadata:s:a:0 handler_name=Roblox -metadata:s:a:1 handler_name=Microphone -shortest ";
   }
   string args=input+"-filter_complex_threads 2 -filter_complex \""+source+",setpts=PTS-STARTPTS,fps=30,format=yuv420p[v]"+channels+"\" -map \"[v]\""+sound+"-c:v libx264 -threads 3 -preset ultrafast -tune zerolatency -crf 24 -maxrate "+rate+"k -bufsize "+(rate*2)+"k -g 30 -keyint_min 30 -sc_threshold 0 -f mp4 -movflags +empty_moov+default_base_moof+frag_keyframe+skip_trailer -flush_packets 1 pipe:1";
   encoder=Launch(args,true);
   if(HasAudio)audio.Start(encoder.StandardInput.BaseStream,pid);
   var stream=encoder.StandardOutput.BaseStream;
   reader=Task.Factory.StartNew(()=>ReadVideo(stream),CancellationToken.None,TaskCreationOptions.LongRunning,TaskScheduler.Default);
  }
  Task reader;
  const int MiB=1024*1024;
  readonly System.Collections.Generic.Queue<byte[][]> pieces=new System.Collections.Generic.Queue<byte[][]>();
  byte[] ftyp,moov;
  long bytes;
  int serial;
  public bool Alive {get{return !disposed&&encoder!=null&&!encoder.HasExited&&reader!=null&&!reader.IsCompleted;}}
  public int PartNumber{get{lock(sync)return serial;}}
  public int Buffered {get{lock(sync)return pieces.Count;}}
  public double Memory {get{lock(sync)return bytes/(double)MiB;}}
  static void ReadFully(Stream stream,byte[] buf,int offset){
   while(offset<buf.Length){
    int n=stream.Read(buf,offset,buf.Length-offset);
    if(n==0)throw new EndOfStreamException();
    offset+=n;
   }
  }
  // One independent fragment per second. Never open a file to buffer video.
  void ReadVideo(Stream stream){
   var header=new byte[8];byte[] moof=null;
   try{
    while(!disposed){
     ReadFully(stream,header,0);
     int size=header[0]<<24|header[1]<<16|header[2]<<8|header[3];
     if(size<8||size>4*MiB)return;
     var box=new byte[size];Buffer.BlockCopy(header,0,box,0,8);ReadFully(stream,box,8);
     switch(Encoding.ASCII.GetString(header,4,4)){
      case "ftyp":ftyp=box;break;
      case "moov":moov=box;break;
      case "moof":moof=box;break;
      case "mdat":
       if(ftyp==null||moov==null||moof==null)return;
       lock(sync){
        if(disposed)return;
        pieces.Enqueue(new[]{moof,box});bytes+=moof.Length+box.Length;serial++;
        while(pieces.Count>seconds||bytes>Cap*1L*MiB){
         var old=pieces.Dequeue();bytes-=old[0].Length+old[1].Length;
        }
       }
       moof=null;break;
     }
    }
   }catch(IOException){}catch(ObjectDisposedException){}
  }
  [DllImport("kernel32.dll",EntryPoint="GetDiskFreeSpaceExW",ExactSpelling=true,CharSet=CharSet.Unicode,SetLastError=true)]
  [return:MarshalAs(UnmanagedType.Bool)]
  static extern bool GetDiskFreeSpaceEx(string folder,out ulong available,out ulong total,out ulong free);
  internal static ulong Available(string directory){
   ulong available,total,free;
   if(!GetDiskFreeSpaceEx(directory,out available,out total,out free)){
    int code=Marshal.GetLastWin32Error();
    throw new IOException("Cannot check free space. Windows error "+code+".",new System.ComponentModel.Win32Exception(code));
   }
   return available;
  }
  internal static void CheckSpace(long existing,ulong available,long estimate,int budget){
   if(existing>Math.Max(1,Math.Min(100,budget))*1073741824L-estimate)
    throw new IOException("Clip folder limit reached. Move clips or raise the limit.");
   if(available<(ulong)(estimate+5L*1073741824L))
    throw new IOException("Save skipped to keep 5 GB of disk space free.");
  }
  public async Task<string> Export(string directory,int budget=1,string root=null,bool merge=false,int tail=0){
   int start;lock(sync)start=serial;
   for(int i=0;tail==0&&i<17&&Alive;i++){
    await Task.Delay(100).ConfigureAwait(false);
    lock(sync)if(serial!=start)break;
   }
   if(audio.Error!=null)throw new IOException(audio.Error);
   return await Task.Run(delegate{
    string output=Path.Combine(directory,"BestClient "+DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss-fff")+".mp4");
    string temp=Path.Combine(directory,"BestClient-"+Guid.NewGuid().ToString("N")+".partial");
    Directory.CreateDirectory(directory);
    long existing=FolderBytes(root??directory);
    string combined=temp+".joined",list=temp+".list";bool extend=false;int endAt=0,startAt=0;long previousSize=0;
    ulong available=Available(directory);
    Process writer=null;
    try{
     byte[][][] snapshot;
     lock(sync){
      if(disposed)throw new OperationCanceledException();
      if(pieces.Count==0)throw new IOException("Wait for the first second of gameplay.");
      endAt=serial;startAt=endAt-(tail>0?Math.Min(tail,pieces.Count):pieces.Count);
      extend=merge&&lastOutput!=null&&Path.GetDirectoryName(lastOutput)==directory&&startAt<lastEnd&&endAt>lastEnd&&endAt-lastStart<=600&&Unchanged();
      if(extend){previousSize=lastLength;output=lastOutput;}
      snapshot=pieces.Skip(extend?lastEnd-startAt:Math.Max(0,pieces.Count-(endAt-startAt))).ToArray();
      long estimate=snapshot.Sum(pair=>(long)pair[0].Length+pair[1].Length)+MiB;
      CheckSpace(existing,available,estimate,budget);
      if(extend&&available<(ulong)(2*estimate+previousSize+5L*1073741824L))throw new IOException("Not enough workspace to extend this clip.");
      writer=exporter=Launch("-n -f mp4 -i pipe:0 -map 0:v:0 -map 0:a? -t "+snapshot.Length+" -c copy -f mp4 \""+temp+"\"",false);
     }
     using(var timeout=new System.Threading.Timer(delegate{try{if(!writer.HasExited)writer.Kill();}catch{}},null,15000,Timeout.Infinite)){
      using(Stream input=writer.StandardInput.BaseStream){
       input.Write(ftyp,0,ftyp.Length);input.Write(moov,0,moov.Length);
       foreach(var pair in snapshot)foreach(var box in pair)input.Write(box,0,box.Length);
      }
      if(!writer.WaitForExit(15000)||writer.ExitCode!=0)throw new IOException("Could not save this clip.");
     }
     if(extend){
      // Only local basenames created by this session are listed. Never interpolate user input as a filter.
      File.WriteAllText(list,"file '"+Path.GetFileName(output)+"'\nduration "+(lastEnd-lastStart)+"\nfile '"+Path.GetFileName(temp)+"'\n",new UTF8Encoding(false));
      lock(sync){
       if(disposed)throw new OperationCanceledException();
       Kill(writer);
       writer=exporter=Launch("-n -f concat -safe 0 -protocol_whitelist file -i \""+list+"\" -map 0:v:0 -map 0:a? -c copy -f mp4 \""+combined+"\"",true);
      }
      if(!writer.WaitForExit(30000)||writer.ExitCode!=0)throw new IOException("Merge failed. Previous clip is unchanged.");
     }
     lock(sync){
      if(disposed)throw new OperationCanceledException();
      long actual=new FileInfo(extend?combined:temp).Length;
      existing-=previousSize;
      if(actual<256||existing+actual>budget*1073741824L)throw new IOException("Clip exceeds folder limit.");
      if(extend){
       if(actual<=previousSize||!Unchanged())throw new IOException("Clip changed during merge. Existing file preserved.");
       File.Replace(combined,output,null);
      }else File.Move(temp,output);
      lastOutput=output;lastLength=actual;lastWrite=File.GetLastWriteTimeUtc(output);lastEnd=endAt;
      if(!extend)lastStart=startAt;
      return output;
     }
    }finally{
     lock(sync){if(exporter==writer&&writer!=null){Kill(writer);exporter=null;}}
     foreach(var leftover in new[]{temp,list,combined})try{File.Delete(leftover);}catch{}
    }
   }).ConfigureAwait(false);
  }

  static void Kill(Process p){
   if(p==null)return;
   try{if(!p.HasExited)p.Kill();p.WaitForExit(500);}catch{}try{p.Dispose();}catch{}
  }
  public void Dispose(){
   lock(sync){
    if(disposed)return;
    disposed=true;audio.Stop();if(job!=null)job.Dispose();
    Kill(encoder);Kill(exporter);
    pieces.Clear();bytes=0;
   }
  }
 }
 public sealed partial class Shell{
  ClipSession recorder;
  Process recordingPlayer;
  IntPtr recordingWindow;
  readonly ReplayControl replay;
  bool saveKey,micEnabled;
  int buffered;
  long bufferStart;
  int lastPart;
  string replayNote="Choose your sources, then enable replay while Roblox is open.";
  string lastClip;
  TextBlock clockFace,clipStatus,usage;

  void CaptureNote(string text){replayNote=text;if(clipStatus!=null){clipStatus.Text=text;clipStatus.ToolTip=text;}Note(text);if(text.StartsWith("Saved ")||text.StartsWith("Clip saved "))Flash(text);else ReadIsland();}
  void EnableReplay(){
   binding=-1;
   if(recorder!=null){StopReplay("Replay buffer disabled.");Paint();return;}
   if(closing||preview||Now<panicUntil)return;
   try{
    foreach(var proc in Process.GetProcessesByName("RobloxPlayerBeta")){
     try{
      var h=proc.MainWindowHandle;uint id;
      if(h!=IntPtr.Zero&&IsWindowVisible(h)&&!IsIconic(h)&&GetWindowThreadProcessId(h,out id)!=0&&id==(uint)proc.Id&&
       String.Equals(Path.GetFileName(proc.MainModule.FileName),"RobloxPlayerBeta.exe",StringComparison.OrdinalIgnoreCase)){
       if(recordingPlayer!=null)throw new InvalidOperationException("Open just one Roblox window first.");
       recordingPlayer=proc;recordingWindow=h;
      }
     }finally{if(recordingPlayer!=proc)proc.Dispose();}
    }
    if(recordingPlayer==null){CaptureNote("Open Roblox Player and restore its window first.");return;}
    ArmStop();if(!stopKey)throw new InvalidOperationException("Free F7 or Ctrl+Alt+S for the emergency stop.");
    recordGame85=VerifiedMaskGame85();recordFilters85=Zones85(recordGame85);
    recorder=new ClipSession(opt.ClipLength,opt.GameAudio,micEnabled,db.split){Mask=db.mask,zones85=recordFilters85,Cap=ReplayCap};
    clipRun=DateTime.Now.ToString("HHmmss-fff");highlights.Clear();
    Rect4 dims;if(!GetClientRect(recordingWindow,out dims)||dims.b<2||dims.r<2)throw new IOException("Restore Roblox before starting replay.");
    recorder.audio.GameGain=opt.GameGain;recorder.audio.MicGain=opt.MicGain;
    recorder.Start(recordingWindow,opt.Quality,dims.r/(double)dims.b,recordingPlayer.Id);bufferStart=Now;lastPart=0;buffered=0;
    replay.Start();
    saveKey=RegisterHotKey(handle,55,(uint)(opt.ClipMods|0x4000),(uint)opt.ClipKey);
    CaptureNote(saveKey?"Buffering Roblox. "+BindName(2)+" saves a clip. "+SessionHint:"Save shortcut is busy. Use Save clip.");
   }catch(Exception e){StopReplay(e.Message);}
   Paint();
  }
  void StopReplay(string reason){
   if(saveKey&&!preview)UnregisterHotKey(handle,55);saveKey=false;
   meterClock.Stop();var old=recorder;recorder=null;
   if(old!=null)old.Dispose();
   if(recordingPlayer!=null)recordingPlayer.Dispose();recordingPlayer=null;recordingWindow=IntPtr.Zero;
   buffered=0;replay.Stop();CaptureNote(reason);
   if(!clicking&&!run.On)UnregisterStop();
  }
  void RefreshReplay(){
   if(recorder==null||!Scope85())return;
   try{
    uint id;
    if(recordingPlayer==null||recordingPlayer.HasExited||recordingWindow==IntPtr.Zero||GetWindowThreadProcessId(recordingWindow,out id)==0||id!=(uint)recordingPlayer.Id){
      StopReplay("Roblox window closed. Recording stopped.");Paint();return;
    }
    if(recorder.audio.Error!=null){StopReplay(recorder.audio.Error);Paint();return;}
    if(!recorder.Alive){StopReplay("Capture stopped. Check Windows Graphics Capture and FFmpeg support.");Paint();return;}
    buffered=recorder.Buffered;if(buffered>0)replay.Segment();ReadIsland();
    int segment=recorder.PartNumber;
    if(segment!=lastPart){bufferStart=Now;lastPart=segment;}
    if(Now-bufferStart>18000){StopReplay("No frames received. Restore Roblox and try again.");Paint();return;}
    UpdateReplayText();
   }catch{StopReplay("Capture is unavailable. Replay stopped.");Paint();}
  }
  void UpdateReplayText(){
   if(usage!=null)usage.Text=StorageHint;
   if(clockFace!=null)clockFace.Text=Duration(buffered);
   if(!sleeping&&view==5&&!compact&&recorder!=null&&IsVisible&&WindowState!=WindowState.Minimized&&!meterClock.IsEnabled)meterClock.Start();

  }
  void SaveReplay(){
   if(recorder==null||closing)return;
   if(recorder.Buffered>0)replay.Segment();
   if(replay.Phase==ReplayPhase.Buffering)CaptureNote("Waiting for the first second of gameplay.");
   replay.Execute(null);
  }
  async void ExportClip(){
   int tail=tail9;tail9=0;
   var session=recorder;if(session==null||closing||!Scope85()){replay.Stop();return;}
   Cue85();CaptureNote("Saving a video clip…");
   try{
    string tag=InGame?live.place+" "+live.job:null;
    string folder=ClipSession.Destination(ClipSession.Movies,InGame?live.place:null,InGame?live.job:null,clipRun,DateTime.Now);
    string saved=await session.Export(folder,opt.StorageGB,ClipSession.Movies,tail==0&&db.merge&&editing==null,tail);
    if(session!=recorder||closing)return;
    if(!preview)try{
     File.WriteAllLines(saved+".txt",new[]{tag??"Unknown",session.audio.Split?"split":"mix",session.LengthSeconds.ToString(),String.Join(",",highlights.Where(x=>x>=session.First&&x<session.First+session.LengthSeconds).Select(x=>x-session.First))});
    }catch{CaptureNote("Clip saved without server metadata.");return;}
    lastClip=saved;CaptureNote("Saved "+session.LengthSeconds+"s   ·   "+Path.GetFileName(saved));if(InDesk(4)&&editing==null)Redraw(4);
   }catch(Exception e){if(session==recorder&&!closing)CaptureNote(e.Message);}
   finally{if(session==recorder&&!closing){replay.Finish();Paint();}}
  }
  void OpenClips(bool file){
   try{
    Directory.CreateDirectory(ClipSession.Movies);
    string destination=file&&lastClip!=null&&File.Exists(lastClip)?lastClip:ClipSession.Movies;
    using(var p=Process.Start(new ProcessStartInfo(destination){UseShellExecute=true})){}
   }catch{CaptureNote("Unable to open the clips folder.");}
  }
  string StorageHint{get{return (recorder==null?"RAM buffer":recorder.Memory.ToString("0.0")+" MB in RAM")+"   ·   "+ReplayCap+" MB max   ·   5 GB disk reserve";}}
  FrameworkElement ClipPresets(){
   int[] values={15,30,60,120};
   return Choices(new[]{"15 sec","30 sec","60 sec","2 min"},Array.IndexOf(values,opt.ClipLength),delegate(int i){
    opt.ClipLength=values[i];Save();Paint();
   });
  }
  FrameworkElement AudioOption(bool mic){
   bool enabled=mic?micEnabled:opt.GameAudio;
   string name=mic?"Microphone":"Roblox audio";
   string color=mic?Iris:Sky;
   var toggle=Toggle(enabled,delegate(bool value){if(mic)micEnabled=value;else opt.GameAudio=value;});
   System.Windows.Automation.AutomationProperties.SetName(toggle,name+(enabled?" on":" off"));
   toggle.ToolTip=mic?"Include your default input for this session":"Record only sound from Roblox Player";
   var state=T(enabled?"On":"Off",13,enabled?color:Muted,true);
   var header=Row(Glyph(mic?"\uE720":"\uE767",16,enabled?color:Muted),Gap(T(name,14,Ink,true),10));
   Border fill;var meter=SoundMeter(out fill,color);
   if(mic)voiceMeter=fill;else gameMeter=fill;
   toggle.IsEnabled=recorder==null;
   var line=Pair(header,Row(state,Gap(toggle,8)));
   var percent=T("",12,enabled?color:Muted,true);
   var gain=GainDial(mic,enabled,percent,color);
   var hint=Pair(T(mic?"Default input":"Player only",12,Muted),percent);
   return GridOf(true,new double[]{70,-1},Gap(gain,0,0,12),Col(line,Gap(meter,0,8),Gap(hint,0,5)));
  }
  FrameworkElement ReplayPage(){
   bool on=recorder!=null;
   var body=new StackPanel();
   var open=Btn(Row(Glyph("\uE8B7",15,Frost),Gap(T("Open clips",13,Ink,true),9)),122,36,Slate,"Open clips folder",delegate{OpenClips(false);});
   var recent=Btn(Row(Glyph("\uE768",14,Frost),Gap(T("Play latest",13,Ink,true),7)),109,36,Card,"Play last saved clip",delegate{OpenClips(true);});recent.IsEnabled=lastClip!=null;
   var sources=on?(micEnabled?(opt.GameAudio?"Game + mic":"Mic only"):opt.GameAudio?"Game audio":"Video only"):"";
   var head=Pair(Row(T("Instant replay",29,Ink,true),Gap(Chip(on?sources:"Mic "+(micEnabled?"on":"off"),micEnabled?Iris:Sky,Ocean),15)),Row(Go("Clip studio",()=>Desk(4),115),Gap(recent,8),Gap(open,9)));
   var top=Row(Dot(on?"#FF7899":Muted),Gap(T(on?"Recording Roblox":"Buffer off",14,Frost,true),9));
   clockFace=T(Duration(buffered),fit?35:47,Ink,true);
   var length=T("/ "+Duration(opt.ClipLength),21,Frost,true);
   var counter=Row(clockFace,Gap(length,10,14));
   var toggle=Btn(Row(Glyph(on?"\uE71A":"\uE7C8",15,on?Ink:Dark),Gap(T(on?"Stop replay":"Enable replay",14,on?Ink:Dark,true),9)),156,39,on?"#A33551":Accent,"Toggle replay recording",EnableReplay);
   var saveText=T("",14,Ink,true);
   saveText.SetBinding(TextBlock.TextProperty,new System.Windows.Data.Binding("Caption"){Source=replay,Mode=System.Windows.Data.BindingMode.OneWay});
   var save=Btn(Row(saveText,Gap(Chip(BindName(2),Frost,"#384567"),9)),BindName(2).Length>4?223:141,39,on?Ocean:"#253351","Save current replay",delegate{});
   save.Command=replay;
   var monitor=Col(top,Gap(counter,0,-1,0,8),Row(toggle,Gap(save,10)));
   var cover=Panorama(Gap(monitor,23,0,0,fit?37:49),fit?162:207,true);
   waveStrip=new WaveStrip{Height=30,Ratio=buffered/(double)opt.ClipLength};
   var bar=Box("#DB07132B",11,Gap(waveStrip,14,0,14));bar.Height=fit?31:39;bar.VerticalAlignment=VerticalAlignment.Bottom;
   var stage=new Grid();stage.Children.Add(cover);stage.Children.Add(Gap(bar,10,0,10,fit?6:10));
   body.Children.Add(stage);
   clipStatus=T(replayNote,13,Frost);clipStatus.ToolTip=replayNote;
   body.Children.Add(Gap(clipStatus,2,fit?5:10,0,fit?5:13));
   var options=new StackPanel();
   var presets=new Border();
   options.Children.Add(Gap(PanelTitle("\uE714","Video"),0,0,0,fit?7:12));
   options.Children.Add(NumberSetting("Clip length (sec)",opt.ClipLength,5,300,5,delegate(int v){opt.ClipLength=v;length.Text="/ "+Duration(v);presets.Child=ClipPresets();}));
   presets.Child=ClipPresets();options.Children.Add(Gap(presets,0,0,0,fit?7:12));
   var resolution=Choices(new[]{"480p","720p","1080p"},opt.Quality,delegate(int i){opt.Quality=i;Save();Paint();});
   options.Children.Add(Gap(Pair(T("Quality",14,Ink,true),T("30 fps",13,Muted)),0,0,0,7));
   options.Children.Add(Gap(resolution,0,0,0,fit?7:12));
   options.Children.Add(Pair(T("Save shortcut",14,Ink,true),BindButton(2)));
   var sound=new StackPanel();
   sound.Children.Add(Gap(PanelTitle("\uE9D9","Audio",Iris),0,0,0,15));
   sound.Children.Add(AudioOption(false));
   sound.Children.Add(Gap(AudioOption(true),0,fit?6:15,0,fit?6:14));
   sound.Children.Add(Gap(Rule(),0,0,0,fit?7:12));
   var quota=NumberSetting("Folder limit (GB)",opt.StorageGB,1,100,1,delegate(int v){opt.StorageGB=v;});
   quota.IsEnabled=!on;sound.Children.Add(quota);
   var settings=GridOf(true,new double[]{-1.08,14,-1},Box(Card,15,options,fit?11:18,Line),new Border(),Box(Card,15,sound,fit?11:18,Line));
   options.IsEnabled=!on;
   if(on){options.Opacity=.8;RenderMeters(recorder.audio);if(!preview)meterClock.Start();}
   body.Children.Add(settings);
   var extra=GridOf(true,new double[]{-1,24,-1},Pair(T("Cover top-left chat area",13,Muted),Toggle(db.mask,x=>db.mask=x)),new Border(),Pair(T("Separate game and mic tracks",13,Muted),Toggle(db.split,x=>db.split=x)));
   extra.IsEnabled=!on;body.Children.Add(Gap(extra,6,12,6));
   usage=T(StorageHint,12.5,Muted);
   body.Children.Add(Gap(Pair(usage,T(@"Videos\BestClient",12.5,Muted)),2,fit?5:12,2,fit?0:6));
   var scroll=new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Hidden,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
   return GridOf(false,new double[]{0,-1},Gap(head,0,0,0,fit?7:14),scroll);
  }
 }
}

