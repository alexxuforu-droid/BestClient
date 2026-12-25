using System;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
namespace Hopline {
 // 10 ms of 48 kHz stereo per block. The encoder reads the mix from a private anonymous pipe.
 internal sealed class Mixer {
  public readonly bool Game,Mic;
  public volatile string Error;
  public volatile bool Ready;
  public volatile int GameGain=100,MicGain=100;
  public volatile int GamePeak,MicPeak;
  volatile bool stopped;
  public readonly bool Split;
  readonly short[] game=new short[960],mic=new short[960],mix;
  readonly byte[] pcm;
  const int MaxPoints=3000;
  readonly byte[] envelope=new byte[MaxPoints];
  int index,points,peak;
  public Mixer(bool g,bool m,bool split=false){Game=g;Mic=m;Split=g&&m&&split;mix=new short[Split?1920:960];pcm=new byte[mix.Length*2];}
  public void Stop(){stopped=true;}
  public void Start(Stream pipe,int pid){
   var t=new Thread(()=>Run(pipe,pid)){IsBackground=true,Name="BestClient audio"};
   t.SetApartmentState(ApartmentState.MTA);t.Start();
  }
  public void Levels(byte[] target,int seconds){
   lock(envelope){
    int duration=Math.Min(MaxPoints,seconds*10),count=Math.Min(duration,points);
    int end=index;
    for(int i=0;i<target.Length;i++){
     int start=i*duration/target.Length,finish=(i+1)*duration/target.Length;
     byte v=0;
     for(int k=start;k<Math.Max(start+1,finish)&&k<count;k++)v=Math.Max(v,envelope[(end-count+k+MaxPoints)%MaxPoints]);
     target[i]=v;
    }
   }
  }
  void Combine(int n){
   int g=0,m=0,gg=GameGain,mg=MicGain;
   for(int i=0;i<game.Length;i++){
    int a=game[i]*gg/100,b=mic[i]*mg/100;g=Math.Max(g,Math.Abs(a));m=Math.Max(m,Math.Abs(b));
    if(Split){
     int k=(i/2)*4+(i%2);mix[k]=(short)Math.Max(-32768,Math.Min(32767,a));mix[k+2]=(short)Math.Max(-32768,Math.Min(32767,b));continue;
    }
    int value=Game&&Mic?(a*3/4+b):a+b;
    mix[i]=(short)Math.Max(-32768,Math.Min(32767,value));
   }
   GamePeak=Math.Max(g,GamePeak*93/100);
   MicPeak=Math.Max(m,MicPeak*93/100);
   peak=Math.Max(peak,Math.Max(g,m));
   if(n%10==9){
    lock(envelope){
     envelope[index]=(byte)Math.Min(255,Math.Sqrt(peak/32768.0)*255);
     index=(index+1)%MaxPoints;if(points<MaxPoints)points++;
    }
    peak=0;
   }
   Buffer.BlockCopy(mix,0,pcm,0,pcm.Length);
  }
  void Run(Stream output,int pid){
   string source="Roblox";
   try{
    using(var a=new AudioChannel())using(var b=new AudioChannel()){
#if !PREVIEW
     Func<bool> cancel=()=>stopped;
     if(Game)a.Open(false,pid,cancel);
     source="Microphone";
     if(Mic)b.Open(true,pid,cancel);
     if(stopped)return;
     if(Mic)b.Begin();
     source="Roblox";if(Game)a.Begin();
     var clock=Stopwatch.StartNew();
#endif
     Ready=true;
     for(int n=0;!stopped;n++){
#if PREVIEW
      if(n>=40000)break;
      for(int i=0;i<480;i++){
       double t=(n*480+i)*2.0*Math.PI/48000;
       if(Game)game[2*i]=game[2*i+1]=(short)(8800*Math.Sin(440*t));
       if(Mic)mic[2*i]=mic[2*i+1]=(short)(7500*Math.Sin(880*t));
      }
#else
      long due=35+n*10L;
      while(!stopped){
       long wait=due-clock.ElapsedMilliseconds;
       if(wait<=0)break;
       Thread.Sleep((int)Math.Min(10,wait));
      }
      if(stopped)break;
      if(clock.ElapsedMilliseconds-due>3000){
       Error="Audio fell behind. Try a lower replay resolution.";break;
      }
      source="Roblox";if(Game)a.Read(game);
      source="Microphone";if(Mic)b.Read(mic);
#endif
      Combine(n);
      source="Encoder";
      output.Write(pcm,0,pcm.Length);
     }
    }
   }catch(Exception e){
    if(!stopped&&source!="Encoder"){
     Error=source=="Microphone"?"Mic unavailable. Check your default input and Windows mic access, or switch the mic off.":
       "Roblox audio unavailable. Check the Player or switch game audio off. ("+e.GetBaseException().HResult.ToString("X8")+")";
    }
   }finally{try{output.Dispose();}catch{}}
  }
 }
}

