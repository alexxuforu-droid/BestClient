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
namespace Hopline {

 public class Cut95{
  public string file="",timeline="",captions="";
  public int mode,audio,game=100,mic=100;
  public bool fade;
  static string F(double x){return x.ToString("0.######",CultureInfo.InvariantCulture);}
  public static string Silence(string log,double duration){
   double start=0;var cuts=new List<string>();
   foreach(Match m in Regex.Matches(log,@"silence_(start|end): ([\d.]+)")){
    double t;if(!double.TryParse(m.Groups[2].Value,NumberStyles.Float,CultureInfo.InvariantCulture,out t))continue;
    if(m.Groups[1].Value=="end")start=Math.Max(0,t-.12);else if(t-start>.15)cuts.Add(F(start)+","+F(Math.Min(duration,t+.12))+",1");
   }
   if(duration-start>.15)cuts.Add(F(start)+","+F(duration)+",1");
   if(cuts.Count>20)throw new IOException("More than 20 cuts. Try a shorter clip.");
   return String.Join("\n",cuts);
  }
  public string Graph(double duration,bool has,out double length){
   if(mode<0||mode>3||audio<0||audio>3||game<0||game>200||mic<0||mic>200||duration<=0||duration>600)throw new IOException("Check audio, format and length (10 minutes maximum).");
   bool sound=has&&audio!=3;string script="",inputs="";int n=0;length=0;
   string rows=String.IsNullOrWhiteSpace(timeline)?"0,"+F(duration)+",1":timeline;
   foreach(string row in rows.Split(new[]{'\n',';'},StringSplitOptions.RemoveEmptyEntries)){
    var a=row.Trim().Split(',').Select(x=>double.Parse(x,CultureInfo.InvariantCulture)).ToArray();
    if(a.Length<3||a.Length>4||a.Any(x=>double.IsNaN(x)||double.IsInfinity(x))||a[0]<0||a[1]>duration+.01||a[1]-a[0]<.07||a[2]<.25||a[2]>4||a.Length==4&&(a[3]<0||a[3]>15)||n>=20)throw new FormatException("Check cuts, speed and freeze length.");
    double hold=a.Length==4?a[3]:0,len=(a[1]-a[0])/a[2]+hold;length+=len;
    string range="start="+F(a[0])+":end="+F(a[1]),speed=F(a[2]);
    script+="[0:v:0]trim="+range+",setpts=(PTS-STARTPTS)/"+speed+",fps=30";
    if(mode>0)script+=",scale=720:1280:force_original_aspect_ratio=increase,crop=720:1280:(iw-ow)*"+(mode==1?"0.5":mode==2?"0":"1")+":(ih-oh)/2,setsar=1";
    if(hold>0)script+=",tpad=stop_mode=clone:stop_duration="+F(hold);
    if(fade&&len>.4)script+=",fade=in:d=0.15,fade=out:st="+F(len-.15)+":d=0.15";
    script+="[v"+n+"];";inputs+="[v"+n+"]";
    if(sound){
     string processing="atrim="+range+",asetpts=PTS-STARTPTS,atempo="+F(Math.Sqrt(a[2]))+",atempo="+F(Math.Sqrt(a[2]))+",apad,atrim=duration="+F(len)+",volume=";
     if(audio==2)script+="[0:a:0]"+processing+F(game/100d)+"[g"+n+"];[0:a:1]"+processing+F(mic/100d)+"[m"+n+"];[g"+n+"][m"+n+"]amix=inputs=2:normalize=0";
     else script+="[0:a:"+audio+"]"+processing+F((audio==0?game:mic)/100d);
     script+="[a"+n+"];";inputs+="[a"+n+"]";
    }n++;
   }
   if(length>600||n==0)throw new IOException("Use 1–20 cuts totaling up to ten minutes.");
   return script+inputs+"concat=n="+n+":v=1:a="+(sound?"1[v][a]":"0[v]");
  }
 }
 internal sealed partial class ClipSession{
  public string codec95="libx264";
  public static string Codec95(string id){
   return new[]{"h264_nvenc","h264_qsv","h264_amf"}.Contains(id)?id+" -b:v 3500k":"libx264 -threads 3 -preset ultrafast -tune zerolatency -crf 24";
  }
  static string Command95(string exe,string args,CancellationToken ct,int seconds){
   if(String.IsNullOrEmpty(exe))throw new IOException("Install FFmpeg and FFprobe on PATH.");
   using(var p=Process.Start(new ProcessStartInfo(exe,args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true,RedirectStandardOutput=true})){
    var read=p.StandardError.ReadToEndAsync();var stdout=p.StandardOutput.ReadToEndAsync();var w=Stopwatch.StartNew();
    try{
     while(!p.WaitForExit(100)){ct.ThrowIfCancellationRequested();if(w.Elapsed.TotalSeconds>seconds)throw new IOException("Processing timed out.");}
     ct.ThrowIfCancellationRequested();var s=read.GetAwaiter().GetResult();stdout.GetAwaiter().GetResult();
     if(p.ExitCode!=0)throw new IOException("Encoder unavailable or stream missing. Check tools, model and selected tracks.");return s;
    }finally{if(!p.HasExited){p.Kill();p.WaitForExit(2000);}}
   }
  }
  public static long Bench95(string codec,CancellationToken ct){
   var w=Stopwatch.StartNew();Command95(FindMediaTool("ffmpeg.exe"),"-nostdin -v error -f lavfi -i testsrc2=size=1280x720:rate=30 -frames:v 90 -c:v "+Codec95(codec)+" -f null -",ct,20);return w.ElapsedMilliseconds;
  }
  public static string Film95(Cut95 cut,string root,int budget,int op,CancellationToken ct,string whisper=null,string model=null){
   if(!Local85(cut.file))throw new IOException("Choose a local MP4.");
   var data=Probe85(cut.file,ct);string ff=FindMediaTool("ffmpeg.exe");if(data.Item2>600)throw new IOException("Choose up to 10 minutes.");
   string input="-nostdin -hide_banner -nostats -protocol_whitelist file -f mp4 -i \""+cut.file+"\" ";
   if(op==1)return Cut95.Silence(Command95(ff,input+"-vn -af silencedetect=n=-40dB:d=0.8 -f null -",ct,100),data.Item2);
   Directory.CreateDirectory(root);var name=Path.Combine(root,"Orbit "+Guid.NewGuid().ToString("N").Substring(0,12));
   string temp=name+".partial.mp4",wav=name+".wav",sub=name+".partial.srt";
   long cap=Math.Min(budget*1073741824L-FolderBytes(root),(long)Available(root)-5368709120L);
   CheckSpace(FolderBytes(root),Available(root),op==2?22000000:4000000,budget);
   try{
    if(op==2){
     if(!File.Exists(whisper)||!File.Exists(model)||!String.Equals(Path.GetFileName(whisper),"whisper-cli.exe",StringComparison.OrdinalIgnoreCase))throw new IOException("Choose a trusted local whisper-cli.exe and model.");
     Command95(ff,input+"-vn -ar 16000 -ac 1 -c:a pcm_s16le \""+wav+"\"",ct,90);
     Command95(whisper,"-m \""+model+"\" -f \""+wav+"\" -t 2 -osrt -of \""+name+".partial\"",ct,600);
     return File.ReadAllText(sub);
    }
    double length;string graph=cut.Graph(data.Item2,data.Item1,out length);
    string args=input+"-v error -filter_complex_threads 2 -filter_complex \""+graph+"\" -map \"[v]\" "+(data.Item1&&cut.audio!=3?"-map \"[a]\" -c:a aac ":"")+"-c:v libx264 -threads 3 -preset veryfast -pix_fmt yuv420p -fs "+(cap-1000000)+" \""+temp+"\"";
    Command95(ff,args,ct,900);
    if(Probe85(temp,ct).Item2<length-.15)throw new IOException("Export incomplete. Check free space and cuts.");
    CheckSpace(FolderBytes(root),Available(root),100000,budget);ct.ThrowIfCancellationRequested();
    File.Move(temp,name+".mp4");if(!String.IsNullOrWhiteSpace(cut.captions))File.WriteAllText(name+".srt",cut.captions);return name+".mp4";
   }finally{foreach(string x in new[]{temp,wav,sub})try{File.Delete(x);}catch{}}
  }
 }
 public sealed partial class Shell{
  Cut95 project95=new Cut95();CancellationTokenSource film95;
  void Director95(StackPanel b,CancellationToken ct){
   var p=project95;
   var name=Entry85(Read95("lastfilm","First cut"));
   var mode=new ComboBox{ItemsSource=new[]{"Original","9 × 16 center","9 × 16 left","9 × 16 right"},SelectedIndex=p.mode,Width=146};
   var audio=new ComboBox{ItemsSource=new[]{"First track","Mic (track 2)","Mix both","Silent"},SelectedIndex=p.audio,Width=142};
   var cuts=Pad95(p.timeline,110);var captions=Pad95(p.captions,128);captions.MaxLength=31000;
   var game=Entry85(p.game.ToString(),null,65);var mic=Entry85(p.mic.ToString(),null,65);
   var fade=Toggle(p.fade,x=>p.fade=x);
   var file=Wrap(p.file==""?"Choose a local MP4 to begin.":p.file);
   Action sync=()=>{p.timeline=cuts.Text;p.captions=captions.Text;p.mode=mode.SelectedIndex;p.audio=audio.SelectedIndex;if(!int.TryParse(game.Text,out p.game)||!int.TryParse(mic.Text,out p.mic))throw new FormatException("Enter audio percentages.");};
   var list=new WrapPanel();
   foreach(string k in orbit.data.Keys.Where(x=>x.StartsWith("film.")))list.Children.Add(Do9(k.Substring(5),()=>{try{project95=new JavaScriptSerializer().Deserialize<Cut95>(Read95(k));Put95("lastfilm",k.Substring(5));Again95();}catch{Report9("Could not read project.");}},162));
   Section85(b,"Director   /   local projects",file,Row(Go("Choose MP4",()=>{var f=Pick95("Video|*.mp4");if(f!=null)file.Text=p.file=f;}),name,Do9("Save project",()=>{try{sync();if(name.Text.Trim()=="")return;Put95("film."+name.Text,new JavaScriptSerializer().Serialize(p));Put95("lastfilm",name.Text);Again95();}catch{Report9("Check project fields.");}}),Do9("Remove project",()=>{Put95("film."+name.Text,null);Again95();},148)),list);
   Action<int> process=async op=>{
    if(film95!=null||preview)return;
    try{
     sync();string exe=null,model=null;
     if(op==2){if(MessageBox.Show(this,"Select a trusted local whisper-cli.exe to run and its model. Audio stays local.","Transcribe",MessageBoxButton.OKCancel)!=MessageBoxResult.OK)return;exe=Pick95("Whisper|whisper-cli.exe");if(exe==null)return;model=Pick95("Model|*.bin");if(model==null)return;}
     ArmStop();if(!stopKey){Report9("Free the stop shortcut first.");return;}
     var snapshot=new JavaScriptSerializer().Deserialize<Cut95>(new JavaScriptSerializer().Serialize(p));
     using(var cancel=film95=CancellationTokenSource.CreateLinkedTokenSource(ct)){
      Report9("Processing… stay on this page or leave to cancel.");
      var result=await Task.Run(()=>ClipSession.Film95(snapshot,ClipSession.Movies,opt.StorageGB,op,cancel.Token,exe,model));
      if(op==1){cuts.Text=result;Report9("Proposed cuts loaded. Review before export.");}
      else if(op==2){captions.Text=result;Report9("Edit the SRT timings to match the final cut.");}
      else Report9("Saved "+result);
     }
    }catch(Exception e){if(!ct.IsCancellationRequested)Report9(e.Message);}finally{film95=null;UnregisterStop();}
   };
   Section85(b,"Timeline",Wrap("One line per segment — start, end, speed, optional freeze in seconds. Example 0,3,0.5,1. Chain speeds from 0.25 to 4. Blank keeps the full clip. Silence analysis replaces this draft only."),cuts,Row(mode,Label85("Fade cuts",fade),Do9("Suggest cuts",()=>process(1))));
   Section85(b,"Track mixer",Wrap("Split capture requires game and mic enabled in Replay. Start a new recording for the change to take effect."),Row(audio,Label85("Game %",game),Label85("Mic %",mic),Label85("Split capture",Toggle(db.split,x=>{db.split=x;Save();})),Do9("Replay",()=>Nav(5))));
   Section85(b,"Captions",Wrap("Optional local Whisper transcription uses source timing and the default audio track. SRT is saved next to the exported MP4."),captions,Row(Do9("Transcribe",()=>process(2)),Go("Export copy",()=>process(0)),Do9("Cancel",()=>{if(film95!=null)film95.Cancel();}),Do9("Folder",()=>OpenClips(false))));
  }
 }

}
