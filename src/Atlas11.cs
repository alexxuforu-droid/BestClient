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
  static MeshGeometry3D globe11;BitmapSource atlasFrozen11;
  static MeshGeometry3D Sphere11(){
   if(globe11!=null)return globe11;var m=new MeshGeometry3D();const int n=36;
   for(int y=0;y<=18;y++)for(int x=0;x<=n;x++){
    double a=Math.PI+x*2*Math.PI/n,t=y*Math.PI/18;var v=new Vector3D(Math.Sin(a)*Math.Sin(t),Math.Cos(t),Math.Cos(a)*Math.Sin(t));
    m.Positions.Add(new Point3D(v.X,v.Y,v.Z));m.Normals.Add(v);m.TextureCoordinates.Add(new Point(x/(double)n,y/18d));
    if(y==18||x==n)continue;int j=y*(n+1)+x;foreach(int k in new[]{j,j+n+1,j+1,j+1,j+n+1,j+n+2})m.TriangleIndices.Add(k);
   }m.Freeze();return globe11=m;
  }
  static GeometryModel3D Planet11(string tint,double size,double x,double y,double z){
   var grad=new LinearGradientBrush{StartPoint=new Point(.5,0),EndPoint=new Point(.5,1)};
   var stops=new[]{0,.25,.28,.45,.5,.55,.57,.73,1};int i=0;
   foreach(var shade in new[]{Ink,tint,"#BDB0F0",tint,"#6859AE",tint,"#A695CC",tint,"#352562"})grad.GradientStops.Add(new GradientStop(B(shade).Color,stops[i++]));
   grad.Freeze();var mat=new DiffuseMaterial(grad);var move=new Transform3DGroup();move.Children.Add(new ScaleTransform3D(size,size,size));move.Children.Add(new TranslateTransform3D(x,y,z));
   return new GeometryModel3D(Sphere11(),mat){Transform=move,BackMaterial=mat};
  }
  void Atlas11(StackPanel b,CancellationToken ct){
   if(InGame&&!preview){b.Children.Add(Wrap("The 3D library rests during gameplay. Open your regular library to pick a game."));b.Children.Add(A10("Library",()=>Switch(6)));return;}
   var pages=opt.Fav.Concat(opt.Recent).Concat(library10.Select(x=>x.Key)).Where(Id10).Distinct().Take(40).ToList();
   pages.Add("People");pages.Add("Guilds");pages.Add("Training");pages.Add("Cinema");
   Action<string> open=id=>{if(Id10(id))Switch(11,id);else Switch(Array.IndexOf(titles10,id));};
   var scene=new Viewport3D{Height=402,ClipToBounds=true,IsHitTestVisible=false};
   var cam=new PerspectiveCamera(new Point3D(0,0,10),new Vector3D(0,0,-1),new Vector3D(0,1,0),52);scene.Camera=cam;
   var root=new Model3DGroup();root.Children.Add(new AmbientLight(Color.FromRgb(54,48,98)));root.Children.Add(new DirectionalLight(Colors.White,new Vector3D(.8,-.4,-.54)));
   var bodies=new Model3DGroup();root.Children.Add(bodies);scene.Children.Add(new ModelVisual3D{Content=root});
   var frozen=new Image{Height=402,Stretch=Stretch.Fill,IsHitTestVisible=false};var stage=new Grid{Height=402,ClipToBounds=true,Background=B("#0D0B1E")};
   var sky=new DrawingGroup();using(var dc=sky.Open()){
    dc.PushClip(new RectangleGeometry(new Rect(0,0,1000,402),18,18));var r=new Random(543);dc.DrawRectangle(new RadialGradientBrush(B("#322255").Color,B("#0C0D1A").Color),null,new Rect(0,0,1000,402));
    for(int k=0;k<750;k++){double a=r.NextDouble();dc.DrawEllipse(B("#96C7D6FB"),null,new Point(r.Next(1000),r.Next(402)),a,a);}
    for(int k=0;k<5;k++)dc.DrawEllipse(null,new Pen(B("#293F8AC7"),1),new Point(500,201),320+k*55,116+k*31);dc.Pop();
   }sky.Freeze();stage.Background=new DrawingBrush(sky);stage.Children.Add(scene);stage.Children.Add(frozen);
   var title=T("",25,Ink,true);var fraction=T("",12,Ice11,true);int index=0;
   var row=new WrapPanel();var colors=new[]{Ice11,Violet11,Amber11,Green,"#FB8EA2"};
   var settle=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(340)};
   Action freeze=()=>{settle.Stop();if(ct.IsCancellationRequested||stage.ActualWidth<5||stage.ActualWidth>3000||!stage.IsVisible)return;
    var pic=new RenderTargetBitmap((int)stage.ActualWidth,402,96,96,PixelFormats.Pbgra32);pic.Render(scene);pic.Freeze();frozen.Source=atlasFrozen11=pic;scene.Visibility=Visibility.Hidden;};
   settle.Tick+=delegate{freeze();};
   Action<int> show=delta=>{
    index=(index+pages.Count+delta)%pages.Count;scene.Visibility=Visibility.Visible;frozen.Source=atlasFrozen11=null;bodies.Children.Clear();
    for(int j=-2;j<=2;j++){
     int pos=(index+pages.Count+j)%pages.Count;double x=j*2.18,y=j*.39,z=-Math.Abs(j)*1.5;
     bodies.Children.Add(Planet11(colors[pos%colors.Length],j==0?1.27:.66,x,y,z));
     if(!Id10(pages[pos]))bodies.Children.Add(Block105(x,y,z, j==0?3.6:1.75,.045,.12,B(Amber11)));
    }
    string key=pages[index];title.Text=Id10(key)?Place10(key).name:key;fraction.Text=(index+1).ToString("00")+"  /  "+pages.Count.ToString("00")+"     ·     "+(Id10(key)?"EXPERIENCE":"STATION");
    if(!preview&&IsActive&&Animate&&delta!=0)cam.BeginAnimation(PerspectiveCamera.FieldOfViewProperty,Ease(62,52,Standard));
    settle.Stop();if(!preview)settle.Start();
   };
   stage.SizeChanged+=delegate{if(!ct.IsCancellationRequested)show(0);};
   stage.MouseWheel+=(s,e)=>{show(e.Delta>0?-1:1);e.Handled=true;};
   double down=0;stage.MouseLeftButtonDown+=(s,e)=>{stage.Focus();down=e.GetPosition(stage).X;stage.CaptureMouse();};stage.MouseLeftButtonUp+=(s,e)=>{stage.ReleaseMouseCapture();double x=e.GetPosition(stage).X;
    if(Math.Abs(x-down)>28)show(x>down?-1:1);else if(x<stage.ActualWidth*.37)show(-1);else if(x>stage.ActualWidth*.63)show(1);else open(pages[index]);};
   stage.Focusable=true;stage.KeyDown+=(s,e)=>{if(e.Key==Key.Left||e.Key==Key.Right){show(e.Key==Key.Left?-1:1);e.Handled=true;}else if(e.Key==Key.Enter){e.Handled=true;open(pages[index]);}};
   stage.Cursor=Cursors.Hand;show(0);b.Children.Add(stage);
   b.Children.Add(Gap(Pair(Col(fraction,Gap(title,0,5)),Row(A10("Previous",()=>show(-1)),A10("Next",()=>show(1)),Go("Open",()=>open(pages[index])))),0,15,0,14));
   b.Children.Add(Wrap("Drag, scroll or use arrow keys to fly between games. Click the center to open. Ringed stations lead to tools and communities."));
   for(int j=0;j<pages.Count;j++){int n=j;string key=pages[j];row.Children.Add(A10(Short10(Id10(key)?Place10(key).name:key,20),()=>show(n-index),156));}
   b.Children.Add(row);dispose11=()=>{settle.Stop();scene.Children.Clear();frozen.Source=atlasFrozen11=null;};
  }
 }
}
