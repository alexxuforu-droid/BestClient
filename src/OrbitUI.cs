using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Windows.Threading;
using Shapes=System.Windows.Shapes;
namespace Hopline {
 public sealed partial class Shell {
  const string Sky="#85DFFF",Iris="#B7AEFF",Frost="#D9E7FF",Ocean="#142342",Slate="#1B2845",Edge="#253450",Tint="#739AF9";
  static FontFamily face;
  static FontFamily bodyFont;static FontFamily bodyFace{get{return bodyFont??(bodyFont=new FontFamily(new Uri("pack://application:,,,/"),"./#Sora Text, Segoe UI"));}}
  static FontFamily displayFace{get{return face??(face=new FontFamily(new Uri("pack://application:,,,/"),"./#Sora Display, Segoe UI"));}}
  BitmapImage echo;
  BitmapImage Echo{
   get{
    if(echo==null){
     var image=new BitmapImage();image.BeginInit();image.DecodePixelWidth=936;image.CacheOption=BitmapCacheOption.OnLoad;
     using(var stream=typeof(Shell).Assembly.GetManifestResourceStream("Echo.png")){image.StreamSource=stream;image.EndInit();}
     image.Freeze();echo=image;
    }
    return echo;
   }
  }
  static LinearGradientBrush Blend(string a,string b,double angle=0){
   var g=new LinearGradientBrush(B(a).Color,B(b).Color,angle);g.Freeze();return g;
  }
  static DrawingImage Emblem(){
   var group=new DrawingGroup();
   using(var dc=group.Open()){
    var c=new Point(24,24);
    dc.PushTransform(new RotateTransform(-27,24,24));
    dc.DrawEllipse(Blend("#B2FAFF","#697CFF",80),null,c,15,15);
    dc.DrawEllipse(null,new Pen(B("#0D162C"),4.7),c,23,5.6);
    dc.DrawEllipse(null,new Pen(Blend("#86C9FF","#85FBFF",15),2.6),c,23,5.6);
    dc.DrawEllipse(Blend("#A7F3FF","#87C6FF",80),null,new Point(24,18.3),12.8,9.25);
    dc.Pop();
    dc.DrawGeometry(B("#D1F8FF"),null,Geometry.Parse("M36,1 Q36.5,6 41,6 Q36.5,6.6 36,11 Q35.5,6.6 31,6 Q35.5,6 36,1 Z"));
   }
   var img=new DrawingImage(group);img.Freeze();return img;
  }
  static FrameworkElement Logo(double n){return new Image{Source=Emblem(),Width=n,Height=n,Stretch=Stretch.Uniform};}
#if PREVIEW
  public static void CreateIcon(){
   var vis=new DrawingVisual();
   using(var c=vis.RenderOpen()){
    c.DrawRoundedRectangle(Blend("#14274B","#09102A",70),null,new Rect(0,0,256,256),52,52);
    c.DrawImage(Emblem(),new Rect(17,19,222,210));
   }
   var b=new RenderTargetBitmap(256,256,96,96,PixelFormats.Pbgra32);b.Render(vis);
   var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(b));
   using(var mem=new MemoryStream())using(var w=new BinaryWriter(File.Create("work/orbit/BestClient.ico"))){
    png.Save(mem);w.Write((short)0);w.Write((short)1);w.Write((short)1);w.Write(0);w.Write((short)1);w.Write((short)32);w.Write((int)mem.Length);w.Write(22);w.Write(mem.ToArray());
   }
  }
#endif
  Border Panorama(FrameworkElement content,double height,bool dim=false){
   var frame=Box(Dark,17,null,0,"#354D7B");
   frame.Background=new ImageBrush(dim?Echo:art){Stretch=dim?Stretch.Uniform:Stretch.UniformToFill,AlignmentX=dim?AlignmentX.Right:AlignmentX.Center,AlignmentY=AlignmentY.Center};
   var shade=Box(Ghost,16,content);
   var paint=new LinearGradientBrush{StartPoint=new Point(0,.5),EndPoint=new Point(1,.5)};
   paint.GradientStops.Add(new GradientStop(B(dim?"#FF040C28":"#B0051029").Color,0));
   paint.GradientStops.Add(new GradientStop(B(dim?"#A30A1530":"#7A050E30").Color,.41));
   paint.GradientStops.Add(new GradientStop(B("#00051328").Color,.73));
   shade.Background=paint;frame.Child=shade;frame.Height=height;
   if(Animate){
    var scale=new ScaleTransform(1,1,.75,.49);
    frame.Background.RelativeTransform=scale;
    frame.MouseEnter+=delegate{
     Glide(scale,ScaleTransform.ScaleXProperty,1.035,Drift);
     Glide(scale,ScaleTransform.ScaleYProperty,1.035,Drift);
    };
    frame.MouseLeave+=delegate{
     Glide(scale,ScaleTransform.ScaleXProperty,1,Standard);
     Glide(scale,ScaleTransform.ScaleYProperty,1,Standard);
    };
   }
   return frame;
  }
  static Border PanelBox(FrameworkElement item){return Box(Card,15,item,18,Line);}
  static FrameworkElement PanelTitle(string glyph,string label,string color=Sky){
   return Row(Glyph(glyph,17,color),Gap(T(label,18,Ink,true),10));
  }
  static FrameworkElement SoundMeter(out Border value,string color){
   var line=Box("#303E59",4,null);line.Height=5;
   value=Box(color,4,null);value.HorizontalAlignment=HorizontalAlignment.Left;value.Width=0;
   var g=new Grid{Height=5};g.Children.Add(line);g.Children.Add(value);return g;
  }
  sealed class WaveStrip:FrameworkElement {
   public double Ratio;
   public readonly byte[] levels=new byte[124];
   protected override void OnRender(DrawingContext dc){
    double h=ActualHeight,w=ActualWidth;
    int n=levels.Length;
    for(int i=0;i<n;i++){
     double x=i*w/n;
     bool passed=(double)i/n<Ratio;
     double size=passed?Math.Max(3,levels[i]*(h-2)/255.0):i%10==0?10:4;
     dc.DrawRoundedRectangle(B(passed?(i%10==0?Ink:Sky):"#8091B1"),null,new Rect(x,(h-size)/2,Math.Max(2,w/n*.5),size),1.6,1.6);
    }
    if(Ratio>0){
     double x=Math.Min(w-1,w*Ratio);
     dc.DrawRoundedRectangle(B(Ink),null,new Rect(x-1,0,2,h),1,1);
    }
   }
  }
  WaveStrip waveStrip;
  Border gameMeter,voiceMeter;
  readonly DispatcherTimer meterClock=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(100)};
  void RefreshMeters(){
   if(closing||view!=5||compact||recorder==null||WindowState==WindowState.Minimized||!IsVisible){meterClock.Stop();return;}
   RenderMeters(recorder.audio);
  }
  void RenderMeters(Mixer source){
   FillLevel(gameMeter,source.GamePeak);FillLevel(voiceMeter,source.MicPeak);
   if(waveStrip!=null){
    source.Levels(waveStrip.levels,opt.ClipLength);
    waveStrip.Ratio=buffered/(double)opt.ClipLength;waveStrip.InvalidateVisual();
   }
  }
  static void FillLevel(Border value,int peak){
   if(value!=null&&value.Parent is Grid)value.Width=((Grid)value.Parent).ActualWidth*Math.Sqrt(Math.Min(1,peak/32768.0));
  }
 }
}

