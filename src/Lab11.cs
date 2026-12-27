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
  static int Stick11(int x,int y,int dead,bool curve){
   int v=Math.Max(Math.Abs(x),Math.Abs(y));double threshold=Math.Max(5,Math.Min(90,dead))*327.68;
   double power=Math.Max(0,(v-threshold)/(32768-threshold));
   if((curve?power*power:power)<.15)return 0;
   return Math.Abs(x)>Math.Abs(y)?(x<0?4:8):(y<0?2:1);
  }
  static double Sens11(double setting,double measured,double target){return setting<=0||measured<=0||target<=0?0:setting*measured/target;}
  void Lab11(StackPanel b,int id,CancellationToken ct){
   if(id==48){Practice11(b,ct);return;}
   var dead=Entry85(Get10("dead11","20"),null,80);
   Section85(b,"Gamepad   /   fullscreen launcher",Wrap("Left stick or D-pad navigates. A selects, B returns home and Start exits fullscreen. Changes affect BestClient only."),
    Row(Field10("Dead zone %",dead),Field10("Quadratic",Toggle(Get10("curve11")=="1",x=>Put10("curve11",x?"1":null))),Field10("Swap A / B",Toggle(Get10("swap11")=="1",x=>Put10("swap11",x?"1":null))),A10("Apply",()=>{int n;if(int.TryParse(dead.Text,out n)&&n>=5&&n<=90){Put10("dead11",n.ToString());Say10("Saved.");}else Say10("Use 5–90%.");}),A10("Fullscreen",Big10)));
   var setting=Entry85("1",null,100);var cm=Entry85("30",null,100);var desired=Entry85("40",null,100);var result=T("Measure one full turn in each game at the same DPI.",14,Ice11);
   Section85(b,"Match mouse sensitivity",Row(Field10("Target setting",setting),Field10("Actual cm / 360°",cm),Field10("Goal cm / 360°",desired),A10("Convert",()=>{var val=Sens11(Number11(setting.Text),Number11(cm.Text),Number11(desired.Text));result.Text=val==0?"Enter positive values.":"Try "+val.ToString("0.#####")+" in the target game. Assumes linear sensitivity.";})),result);
   Section85(b,"Focus lens",Wrap("Choose a filter and switch to Roblox within five seconds. A magnified center view opens for up to 60 seconds. Leave Roblox to stop. No frames saved."),Row(A10("Natural",()=>LensView11(0,ct)),A10("Grayscale",()=>LensView11(1,ct)),A10("Contrast",()=>LensView11(2,ct)),A10("Invert",()=>LensView11(3,ct))));
   Section85(b,"Sound",Wrap("Use Windows for live audio settings or apply EQ, compression and normalization to a highlight export."),Row(A10("Windows",()=>OpenSite10("ms-settings:sound")),A10("Cinema",()=>Switch(51))));
  }
  int lensRun11;
  static BitmapSource Zoom11(int mode){
   using(var shot=Grab85("45,45,10,10")){
    int w=shot.Width,h=shot.Height;var pixels=new byte[w*h*4];
    var data=shot.LockBits(new System.Drawing.Rectangle(0,0,w,h),System.Drawing.Imaging.ImageLockMode.ReadOnly,shot.PixelFormat);
    try{Marshal.Copy(data.Scan0,pixels,0,pixels.Length);}finally{shot.UnlockBits(data);}
    for(int i=0;mode>0&&i<pixels.Length;i+=4){
     int l=(pixels[i]*29+pixels[i+1]*150+pixels[i+2]*77)>>8;
     for(int j=i;j<i+3;j++)pixels[j]=(byte)(mode==1?l:mode==2?Math.Min(255,Math.Max(0,2*pixels[j]-128)):255-pixels[j]);
    }
    var img=BitmapSource.Create(w,h,96,96,PixelFormats.Bgr32,null,pixels,w*4);img.Freeze();return img;
   }
  }
  async void LensView11(int mode,CancellationToken ct){
   if(preview)return;var token=++lensRun11;Say10("Switch to Roblox now. Lens starts in five seconds.");
   var pic=new Image();var win=new Window{Topmost=true,ShowActivated=false,ShowInTaskbar=false,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,Width=320,Height=180,Left=SystemParameters.WorkArea.Left+8,Top=SystemParameters.WorkArea.Top+8,Content=pic};
   win.Closed+=delegate{if(token==lensRun11)lensRun11++;};
   try{await Task.Delay(5000,ct);var clock=Stopwatch.StartNew();
    while(token==lensRun11&&clock.Elapsed.TotalSeconds<60){
     var image=await Task.Run(()=>Zoom11(mode),ct);if(token!=lensRun11||ct.IsCancellationRequested)return;
     pic.Source=image;if(!win.IsVisible)win.Show();await Task.Delay(200,ct);
    }
   }catch(Exception){if(!ct.IsCancellationRequested)Say10("Lens stopped. Keep Roblox visible and in front.");}finally{if(win.IsVisible)win.Close();}
  }
  void Practice11(StackPanel b,CancellationToken ct){
   var field=new Canvas{Background=B("#100F20"),Height=278,ClipToBounds=true,Focusable=true};
   var dot=Box(Ice11,24,null);var runner=Box(Amber11,10,null);runner.Width=runner.Height=20;field.Children.Add(dot);field.Children.Add(runner);
   var info=T("Choose a drill. Each round lasts 20 seconds.",16,Ice11);
   var time=Stopwatch.StartNew();var random=new Random();int mode=-1,score=0;double x=0,y=0,u=0,v=0,next=0,last=0;
   var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(16)};
   Action spawn=()=>{x=30+random.NextDouble()*Math.Max(1,field.ActualWidth-60);y=30+random.NextDouble()*210;Canvas.SetLeft(dot,x-14);Canvas.SetTop(dot,y-14);};
   Action stop=()=>{timer.Stop();mode=-1;runner.Visibility=dot.Visibility=Visibility.Hidden;};stop();
   string[] labels={"Precision","Tracking","Reaction","Movement"};
   Action<int> start=k=>{stop();mode=k;score=0;field.Focus();u=v=60;next=1+random.NextDouble()*2;last=0;time.Restart();spawn();
    runner.Visibility=k==3?Visibility.Visible:Visibility.Hidden;dot.Width=dot.Height=k==0?18:28;dot.Visibility=k==2?Visibility.Hidden:Visibility.Visible;timer.Start();};
   field.MouseLeftButtonDown+=(s,e)=>{if(mode==0&&dot.IsMouseOver){score++;spawn();}else if(mode==2){if(dot.IsVisible)score+=Math.Max(0,1000-(int)((time.Elapsed.TotalSeconds-next)*1000));else score=Math.Max(0,score-250);dot.Visibility=Visibility.Hidden;next=time.Elapsed.TotalSeconds+1+random.NextDouble()*2;spawn();}};
   timer.Tick+=delegate{
    double t=time.Elapsed.TotalSeconds,dt=Math.Min(.05,t-last);last=t;
    if(mode<0||!IsActive||ct.IsCancellationRequested){stop();return;}
    if(t>=20){var key="drill11."+mode;stop();int best=Math.Max(score,Count11(key));Put10(key,best.ToString());info.Text="Score   "+score+"      /      Personal best   "+best;return;}
    if(mode==1){Canvas.SetLeft(dot,(field.ActualWidth-32)*(.5+.47*Math.Sin(t*2)));Canvas.SetTop(dot,120+105*Math.Cos(t*3));if(dot.IsMouseOver)score+=(int)(dt*1000);}
    if(mode==2&&t>=next)dot.Visibility=Visibility.Visible;
    if(mode==3){u=Math.Max(10,Math.Min(field.ActualWidth-10,u+dt*320*((Keyboard.IsKeyDown(Key.D)?1:0)-(Keyboard.IsKeyDown(Key.A)?1:0))));v=Math.Max(10,Math.Min(265,v+dt*320*((Keyboard.IsKeyDown(Key.S)?1:0)-(Keyboard.IsKeyDown(Key.W)?1:0))));Canvas.SetLeft(runner,u-10);Canvas.SetTop(runner,v-10);if(Math.Abs(x-u)<22&&Math.Abs(y-v)<22){score++;spawn();}}
    var display=labels[mode]+"    /    "+(20-(int)t)+"s     •     "+score;if(info.Text!=display)info.Text=display;
   };
   pause11=dispose11=stop;
   Section85(b,"Practice range",Wrap("Click small targets, hover the moving orb, click anywhere when cyan appears, or use WASD to collect orbs. Switching away ends the round."),Row(labels.Select((s,i)=>A10(s,()=>start(i))).ToArray()),field,info);
  }
 }
}
