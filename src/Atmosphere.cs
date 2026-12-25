using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Text.RegularExpressions;
using System.Diagnostics;
namespace Hopline {
 public sealed partial class Shell{
 sealed class Cosmos:FrameworkElement{
  public int mode;
  public string tone;
  protected override void OnRender(DrawingContext dc){
   var c=new Point(ActualWidth*.76,ActualHeight*.5);
   dc.PushTransform(new TranslateTransform(c.X,c.Y));
   var r=new Random(21);
   var thread=new Pen(B(tone),.7);
   if(mode==1){
    dc.DrawEllipse(new RadialGradientBrush(B(tone).Color,Colors.Transparent),null,new Point(),228,145);
    dc.PushTransform(new RotateTransform(-16));
    for(int k=0;k<52;k++){
     dc.PushOpacity(.12+r.NextDouble()*.45);
     dc.DrawEllipse(null,new Pen(B(k%3==0?Ink:tone),.4+r.NextDouble()),new Point(),65+k*3,9+k*.47);
     dc.Pop();
    }
    dc.DrawEllipse(B("#020309"),new Pen(B(tone),3),new Point(),68,68);
    dc.DrawEllipse(null,new Pen(B(Ink),1.2),new Point(),64,64);
    for(int k=0;k<9;k++)dc.DrawEllipse(null,new Pen(B(k%2==0?Ink:tone),1),new Point(),167+k*3,2+k*.8);
    dc.Pop();
   }else if(mode==2){
    var pts=Enumerable.Range(0,39).Select(i=>new Point(r.Next(-245,235),r.Next(-100,100))).ToList();
    foreach(var p in pts){
     foreach(var q in pts.OrderBy(q=>(q-p).Length).Skip(1).Take(2)){dc.PushOpacity(.4);dc.DrawLine(thread,p,q);dc.Pop();}
     dc.DrawEllipse(B(tone),null,p,2,2);
     dc.DrawEllipse(new RadialGradientBrush(B(tone).Color,Colors.Transparent),null,p,8,8);
    }
   }else{
    dc.PushTransform(new RotateTransform(-24));
    for(int i=0;i<11;i++){
     dc.PushOpacity(.7);
     dc.DrawRoundedRectangle(Blend("#1288DDEA","#855477CA",30+i*12),thread,new Rect(-175+i*20,-69+i*3,169,123),22,22);
     dc.Pop();
    }
    dc.Pop();
   }
   dc.Pop();
  }
 }
 FrameworkElement SkyScene(FrameworkElement text){
  var g=new Grid{Height=216,ClipToBounds=true};
  var move=new TranslateTransform();
  var artLayer=new Cosmos{mode=opt.Theme,tone=Tone,RenderTransform=move,IsHitTestVisible=false};
  g.Children.Add(new Stars());g.Children.Add(artLayer);
  g.Children.Add(Box(Ghost,0,text));((Border)g.Children[2]).Background=Blend("#FF060B19","#00060712");
  g.MouseMove+=delegate(object o,System.Windows.Input.MouseEventArgs e){if(!Animate)return;var p=e.GetPosition(g);move.X=(p.X-g.ActualWidth*.6)*.06;move.Y=(p.Y-108)*.12;};
  g.MouseLeave+=delegate{Glide(move,TranslateTransform.XProperty,0,350);Glide(move,TranslateTransform.YProperty,0,350);};
  if(Animate)Reveal(artLayer,32,8);return g;
 }
 static List<string[]> Archive(string dir){
  var rows=new List<string[]>();
  var expression=new Regex(@"^(\S+?),.*Joining game '([a-fA-F0-9-]{36})' place (\d+)");
  foreach(var file in Directory.GetFiles(dir,"*_Player_*.log"))try{
   using(var reader=new StreamReader(File.Open(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))){
    string line;while((line=reader.ReadLine())!=null){
     if(!line.Contains("Joining game '"))continue;
     var m=expression.Match(line);DateTimeOffset stamp;
     if(m.Success&&DateTimeOffset.TryParse(m.Groups[1].Value,out stamp)&&History.ValidJob(m.Groups[2].Value))
      rows.Add(new[]{stamp.LocalDateTime.ToString("yyyy-MM-dd HH:mm:ss"),m.Groups[3].Value,m.Groups[2].Value});
    }
   }
  }catch(IOException){}
  return rows.OrderByDescending(x=>x[0]).ToList();
 }
 async void Recover(){
  try{
   var rows=await Task.Run(()=>Archive(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Roblox","logs")));
   if(closing)return;
   var w=new Window{Owner=this,Title="Recovered join attempts   /   Roblox logs",Background=B(Dark),Width=720,Height=510,WindowStartupLocation=WindowStartupLocation.CenterOwner};
   var items=new ListBox{Background=B(Dark),Foreground=B(Ink),BorderThickness=new Thickness(0),FontFamily=new FontFamily("Consolas"),FontSize=14,ItemsSource=rows.Select(x=>String.Join("   ",x)).ToArray()};
   Action<bool> use=join=>{int i=items.SelectedIndex;if(i<0)return;var r=rows[i];if(join)Exact(r[1],r[2]);else PinServer(r[1],r[2]);w.Close();};
   w.Content=Gap(GridOf(false,new double[]{48,-1,50},T("Local log timestamps   /   Place ID   /   Server ID     •     Attempts only",14,Tone),items,Row(Act("Bookmark",()=>use(false)),Gap(Act("Join by ID",()=>use(true)),10))),18,0,18,8);w.Show();
  }catch{Note("No readable Roblox logs.",true);}
 }
 bool gpuBusy;
 string gpuLabel="GPU —";
 async void GPU(int pid){
  if(gpuBusy||pid==0||preview)return;
  gpuBusy=true;
  try{
   gpuLabel=await Task.Run(()=>{
    var names=new PerformanceCounterCategory("GPU Engine").GetInstanceNames().Where(x=>x.StartsWith("pid_"+pid+"_")&&x.Contains("engtype_3D")).Take(16).ToArray();
    var counters=new List<PerformanceCounter>();
    try{
     foreach(var name in names){var c=new PerformanceCounter("GPU Engine","Utilization Percentage",name,true);counters.Add(c);c.NextValue();}
     if(counters.Count==0)return "GPU —";
     System.Threading.Thread.Sleep(400);
     return "3D "+Math.Min(100,counters.Sum(x=>x.NextValue())).ToString("0")+"%";
    }finally{foreach(var c in counters)c.Dispose();}
   });
  }catch{gpuLabel="GPU —";}finally{gpuBusy=false;}
 }
 }
}
