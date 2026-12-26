using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Path=System.IO.Path;
namespace Hopline {
 using System.Runtime.InteropServices;
 public static class MediaPlan9 {
  public static int Rate(int mb,double seconds,bool split){
   if(mb<=0||mb>500||!(seconds>=.1)||seconds>86400)return 0;
   return (int)Math.Min(16000,mb*1048576d*7/1000/seconds)-(split?320:160);
  }
  public static int Height(int rate){return rate<450?360:rate<1000?540:rate<2300?720:1080;}
  public static int[] Peaks(byte[] raw){
   var peaks=new int[128];
   for(int i=0;i+1<raw.Length;i+=2){
    int bin=(int)(128L*i/raw.Length);
    peaks[bin]=Math.Max(peaks[bin],Math.Abs((int)BitConverter.ToInt16(raw,i)));
   }
   return peaks;
  }
  public static bool Similar(byte[] a,byte[] b){
   if(a.Length<64||a.Length!=b.Length)return false;
   int diff=0;for(int i=0;i<a.Length;i++)diff+=Math.Abs(a[i]-b[i]);return diff<=a.Length*5;
  }
 }
 internal sealed partial class ClipSession{
  internal static byte[] Analyze9(string path,bool sound,CancellationToken cancel){
   var exe=FindMediaTool("ffmpeg.exe");if(exe==null||!Local85(path))throw new IOException("Choose a finished local MP4 and install FFmpeg.");
   string args="-v error -nostdin -threads 1 -filter_threads 1 -protocol_whitelist file -f mp4 -i \""+path+"\" -t 600 "+
    (sound?"-map 0:a:0 -vn -ac 1 -ar 1000 -f s16le":"-an -vf fps=1,scale=8:8 -pix_fmt gray -frames:v 90 -f rawvideo")+" pipe:1";
   using(var p=Process.Start(new ProcessStartInfo(exe,args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true}))
   using(var timeout=CancellationTokenSource.CreateLinkedTokenSource(cancel)){
    timeout.CancelAfter(30000);
    using(timeout.Token.Register(()=>{try{if(!p.HasExited)p.Kill();}catch{}}))
    using(var data=new MemoryStream()){
     var buf=new byte[8192];int n;
     while((n=p.StandardOutput.BaseStream.Read(buf,0,buf.Length))>0){if(data.Length+n>1300000){p.Kill();throw new IOException("Analysis limit reached.");}data.Write(buf,0,n);}
     p.WaitForExit();timeout.Token.ThrowIfCancellationRequested();
     if(p.ExitCode!=0||data.Length==0)throw new IOException("No usable track found.");return data.ToArray();
    }
   }
  }
 }
 public sealed partial class Shell{
  int tail9;
  void Tail9(){
   if(recorder==null||replay.Phase!=ReplayPhase.Ready||recorder.Buffered<1){Report9("Enable replay and wait for buffered video.");return;}
   tail9=15;SaveReplay();
  }
  async void Wave9(string path,Border host,Slider seek,CancellationToken ct){
   if(host.Tag!=null)return;host.Tag=true;host.Child=Wrap("Reading audio…");
   try{
    int[] peaks=await Task.Run(()=>MediaPlan9.Peaks(ClipSession.Analyze9(path,true,ct)),ct);
    if(ct.IsCancellationRequested)return;
    var bars=new System.Windows.Controls.Primitives.UniformGrid{Rows=1,Columns=128,Height=54,Background=B(Side),Cursor=System.Windows.Input.Cursors.Hand};
    foreach(int n in peaks){var bar=Box(n>30900?Gold:Tone,1,null);bar.Margin=new Thickness(.4,0,.4,0);bar.Height=Math.Max(1,52*n/32768d);bar.VerticalAlignment=VerticalAlignment.Center;bars.Children.Add(bar);}
    bars.MouseLeftButtonDown+=(s,e)=>seek.Value=e.GetPosition(bars).X/Math.Max(1,bars.ActualWidth)*Math.Min(600,seek.Maximum);host.Child=bars;
   }catch(Exception e){host.Child=Wrap(e.Message);}finally{host.Tag=null;}
  }
  [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
  struct Caps9{public ushort maker,product;public uint version;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)]public string name;public uint formats;public ushort channels,reserved;}
  [DllImport("winmm.dll",CharSet=CharSet.Unicode)]static extern int waveInGetDevCapsW(UIntPtr id,out Caps9 caps,int size);
  bool checkingMic9;CancellationTokenSource micCancel9;
  async void Mic9(TextBlock status,CancellationToken ct){
   if(preview||checkingMic9||recorder!=null){status.Text="Stop replay before testing the microphone.";return;}
   checkingMic9=true;ArmStop();var cancel=micCancel9=CancellationTokenSource.CreateLinkedTokenSource(ct);
   status.Text="Recording three seconds locally…";
   try{
    var data=await Task.Run(()=>{
     using(var stream=new MemoryStream())using(var writer=new BinaryWriter(stream))using(var audio=new AudioChannel()){
      audio.Open(true,0,()=>cancel.IsCancellationRequested);
      writer.Write(0x46464952);writer.Write(576036);writer.Write(0x45564157);writer.Write(0x20746d66);writer.Write(16);writer.Write((short)1);writer.Write((short)2);writer.Write(48000);writer.Write(192000);writer.Write((short)4);writer.Write((short)16);writer.Write(0x61746164);writer.Write(576000);
      audio.Begin();var sample=new short[1920];byte[] pcm=new byte[3840];
      for(int i=0;i<150;i++){Thread.Sleep(20);cancel.Token.ThrowIfCancellationRequested();audio.Read(sample);Buffer.BlockCopy(sample,0,pcm,0,3840);writer.Write(pcm);}
      return stream.ToArray();
     }
    },cancel.Token);
    cancel.Token.ThrowIfCancellationRequested();
    int peak=MediaPlan9.Peaks(data.Skip(44).ToArray()).Max();
    status.Text="Playing back   ·   "+(peak>32500?"Clipping detected":peak<100?"No signal":"Peak "+(100*peak/32768)+"%");
    using(var player=new System.Media.SoundPlayer(new MemoryStream(data))){player.Play();try{await Task.Delay(3200,cancel.Token);}finally{player.Stop();}}
    status.Text=status.Text.Replace("Playing back","Complete");
   }catch(OperationCanceledException){status.Text="Cancelled.";}catch{status.Text="Check Windows microphone access and the default audio device.";}
   finally{checkingMic9=false;micCancel9=null;cancel.Dispose();UnregisterStop();}
  }
  void Studio9(StackPanel b,CancellationToken ct){
   Caps9 caps;string input="Windows default input";
   if(!preview&&waveInGetDevCapsW(new UIntPtr(uint.MaxValue),out caps,Marshal.SizeOf(typeof(Caps9)))==0)input+="   ·   "+caps.name;
   var result=Wrap("The sample stays in memory. Use headphones for playback.");
   Section85(b,"Mic check",Wrap(input),Row(Do9("Test 3 seconds",()=>Mic9(result,ct),150),Do9("Cancel",()=>{if(micCancel9!=null)micCancel9.Cancel();})),result);
   Section85(b,"Before leaving",Wrap("Save up to 15 seconds from the current buffer. Auto-save applies to BestClient launches into another game. The storage cap still applies."),
    Row(Do9("Save last 15s",Tail9),Do9(nine.offer?"Auto-save on":"Auto-save off",()=>{nine.offer=!nine.offer;Save();Refresh9();}),Do9("Replay setup",()=>Nav(5)),Do9("Open folder",()=>OpenClips(false))));
   Section85(b,"Share a copy",Wrap("Open a clip in the editor for waveform seeking, target size and a privacy mask. Original files stay intact."),Do9("Edit clips",()=>Desk(4)));
   var found=new StackPanel();
   Section85(b,"Similar clips",Wrap("Compare the newest 24 finished recordings by sampled frames. Clips can differ in sound or endings. Review before recycling."),Do9("Scan clips",()=>Duplicates9(found,ct)),found);
  }
  async void Duplicates9(StackPanel result,CancellationToken ct){
   if(preview||result.Tag!=null)return;result.Tag=true;result.Children.Clear();var status=Wrap("Sampling frames…");result.Children.Add(status);
   try{
    string root=ClipSession.Movies;int skipped=0;
    var groups=await Task.Run(()=>{
     var list=new List<Tuple<byte[],List<FileInfo>>>();
     foreach(var f in ClipSession.Tree(root).Where(x=>x.Extension.Equals(".mp4",StringComparison.OrdinalIgnoreCase)&&!x.Name.Contains(".partial")).OrderByDescending(x=>x.LastWriteTimeUtc).Take(24)){
      ct.ThrowIfCancellationRequested();byte[] image;
      try{image=ClipSession.Analyze9(f.FullName,false,ct);}catch(OperationCanceledException){throw;}catch{skipped++;continue;}
      var group=list.FirstOrDefault(x=>MediaPlan9.Similar(x.Item1,image));
      if(group==null){group=Tuple.Create(image,new List<FileInfo>());list.Add(group);}group.Item2.Add(f);
     }
     return list.Where(x=>x.Item2.Count>1).Select(x=>x.Item2).ToList();
    },ct);
    ct.ThrowIfCancellationRequested();
    status.Text=groups.Count+" groups   ·   "+skipped+" unavailable";
    foreach(var group in groups){
     result.Children.Add(T("Potential savings   "+(group.Sum(x=>x.Length)-group.Max(x=>x.Length)).ToString("N0")+" bytes keeping the largest",14,Tone));
     foreach(var f in group){
      string path=f.FullName;long size=f.Length;var stamp=f.LastWriteTimeUtc;bool keep=nine.protectedClips.Contains(path);
      var remove=Do9("Recycle",()=>{
       if(nine.protectedClips.Contains(path)||recorder!=null||editWork!=null||job85!=null){Report9("Finish recording or editing and unprotect this clip first.");return;}
       if(MessageBox.Show(this,path+"\n"+size.ToString("N0")+" bytes\nMove this file to the Recycle Bin?","Review clip",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
       try{
        var check=new FileInfo(path);
        if(!check.Exists||check.Length!=size||check.LastWriteTimeUtc!=stamp||(check.Attributes&FileAttributes.ReparsePoint)!=0||group.Count(x=>File.Exists(x.FullName))<2)throw new IOException("Keep one copy. Rescan changed clips.");
        Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(path,Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs,Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin,Microsoft.VisualBasic.FileIO.UICancelOption.ThrowException);
        Refresh9();
       }catch(Exception ex){Report9(ex.Message);}
      },85);
      remove.IsEnabled=!keep;
      result.Children.Add(GroupLine(T(f.Name+"   ·   "+size.ToString("N0")+" bytes",12,Ink),Row(Do9("Review",()=>{editing=path;Desk(4);},80),Do9(keep?"Unprotect":"Protect",()=>{if(!nine.protectedClips.Remove(path))nine.protectedClips.Add(path);Save();Refresh9();},98),remove)));
     }
    }
   }catch(Exception e){status.Text=e.Message;}finally{result.Tag=null;}
  }
 }
}
