using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Collections.Generic;
namespace Hopline {
 public sealed partial class Shell {
  // A small scene rendered by WPF only while this tab is visible.
  sealed class Stars:FrameworkElement {
   protected override void OnRender(DrawingContext dc){
    var w=ActualWidth;var h=ActualHeight;
    var glow=new RadialGradientBrush();
    glow.GradientStops.Add(new GradientStop(B("#364B93").Color,.02));
    glow.GradientStops.Add(new GradientStop(B("#172B5C").Color,.42));
    glow.GradientStops.Add(new GradientStop(B("#070F24").Color,1));
    dc.DrawRoundedRectangle(glow,null,new Rect(0,0,w,h),15,15);
    var r=new Random(3145);
    for(int i=0;i<420;i++){
     double x=12+r.NextDouble()*Math.Max(0,w-24),y=12+r.NextDouble()*Math.Max(0,h-24),sz=r.NextDouble()*.85+.18;
     dc.DrawEllipse(B(i%9==0?"#CCDFFF":"#627FBA"),null,new Point(x,y),sz,sz);
     if(i%52==0){var pen=new Pen(B("#92CBFF"),.7);dc.DrawLine(pen,new Point(x-2.5,y),new Point(x+2.5,y));dc.DrawLine(pen,new Point(x,y-3.5),new Point(x,y+3.5));}
    }
   }
  }
  static MeshGeometry3D Sphere(int steps){
   var mesh=new MeshGeometry3D();int n=steps*2;
   for(int j=0;j<=steps;j++){
    double phi=Math.PI*(.5-(double)j/steps),z=Math.Cos(phi);
    for(int i=0;i<=n;i++){
     double a=2*Math.PI*i/n;
     var p=new Point3D(z*Math.Sin(a),Math.Sin(phi),z*Math.Cos(a));
     mesh.Positions.Add(p);mesh.Normals.Add((Vector3D)p);
     mesh.TextureCoordinates.Add(new Point((double)i/n,(double)j/steps));
     if(j==0||i==0)continue;
     int k=j*(n+1)+i;Triangle(mesh,k-n-2,k-1,k);Triangle(mesh,k-n-2,k,k-n-1);
    }
   }
   mesh.Freeze();return mesh;
  }
  static void Triangle(MeshGeometry3D m,int x,int y,int z){m.TriangleIndices.Add(x);m.TriangleIndices.Add(y);m.TriangleIndices.Add(z);}
  static MeshGeometry3D Ring(double radius,double width){
   var m=new MeshGeometry3D();
   for(int i=0;i<=144;i++){
    double a=i*Math.PI/72;
    for(int q=0;q<2;q++){
     double d=radius+q*width;
     m.Positions.Add(new Point3D(Math.Cos(a)*d,0,Math.Sin(a)*d));
     m.Normals.Add(new Vector3D(0,1,0));m.TextureCoordinates.Add(new Point(i/144.0,q));
    }
    int k=i*2;if(i>0){Triangle(m,k-2,k-1,k);Triangle(m,k,k-1,k+1);}
   }
   m.Freeze();return m;
  }
  static Material Surface(Brush baseColor,double light,int shine){
   var g=new MaterialGroup();g.Children.Add(new DiffuseMaterial(baseColor));
   var lit=baseColor.Clone();lit.Opacity=light;g.Children.Add(new EmissiveMaterial(lit));
   if(shine>0)g.Children.Add(new SpecularMaterial(B("#6AA5DEFF"),shine));
   g.Freeze();return g;
  }
  static Material Gas(){
   const int w=640,h=320;byte[] px=new byte[w*h*4];var rnd=new Random(87);
   var colors=new[]{"#111A60","#353FAD","#5356CE","#628CFF","#80DAFF","#C4F6FF","#F1F8FF"}.Select(c=>B(c).Color).ToArray();
   for(int y=0;y<h;y++)for(int x=0;x<w;x++){
    double a=2*Math.PI*x/w,t=(y*1.0/h-.5)*Math.PI;
    double v=t+.038*Math.Sin(4*a+5*t)+.019*Math.Cos(9*a+18*t)+.006*Math.Cos(17*a+29*t);
    v+=.041*Math.Sin(7*a-26*t)*Math.Cos(3*a+9*t)*Math.Exp(-7*t*t);
    double z=2.9+1.23*Math.Sin(11*v+Math.Cos(a*2))+.64*Math.Sin(42*v)+.62*Math.Cos(86*v+Math.Sin(a*4))+.32*Math.Sin(178*v+Math.Sin(a*18))+.16*Math.Sin(513*v)+.23*rnd.NextDouble();
    z=Math.Min(5.99,Math.Max(0,z));int i=(int)z;double f=z-i;int k=(y*w+x)*4;
    var u=colors[i];var r=colors[i+1];px[k]=(byte)(u.B+(r.B-u.B)*f);px[k+1]=(byte)(u.G+(r.G-u.G)*f);px[k+2]=(byte)(u.R+(r.R-u.R)*f);px[k+3]=255;
   }
   var bitmap=BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,px,w*4);bitmap.Freeze();
   return Surface(new ImageBrush(bitmap),.13,32);
  }
  static Model3DGroup planet;
  static MeshGeometry3D satellite;
  static Model3DGroup Planet(){
   if(planet!=null)return planet;
   var result=new Model3DGroup();
   var globe=new GeometryModel3D(Sphere(36),Gas());globe.Transform=new ScaleTransform3D(.82,.795,.82);
   result.Children.Add(globe);
   Action<double,double,string> band=delegate(double radius,double width,string color){
    var m=Surface(B(color),.38,0);
    result.Children.Add(new GeometryModel3D(Ring(radius,width),m){BackMaterial=m});
   };
   band(1.03,.012,"#91DEFF");band(1.08,.04,"#6082DB");band(1.13,.058,"#89CCFF");band(1.197,.02,"#6393CA");band(1.219,.012,"#91D3EF");band(1.24,.014,"#B9DEFF");
   band(1.28,.032,"#807ADF");band(1.33,.012,"#5C7DDA");band(1.44,.014,"#395787");band(1.78,.016,"#526DA7");
   satellite=Sphere(10);
   result.Freeze();planet=result;return result;
  }
  double orbitAngle=-40,orbitTilt=36;
  string orbitId;
  int orbitIndex;
  static string PingOf(Room r){return r.ping.GetValueOrDefault()>0?r.ping+" ms":"Unknown";}
  FrameworkElement OrbitPage(){
   var rooms=Browser.Choose(choices,history,live.job,1,0).Take(12).ToArray();
   int n=rooms.Length;
   orbitIndex=Math.Max(0,Array.FindIndex(rooms,r=>r.id==orbitId));
   var scene=new Grid{Background=Brushes.Transparent,ClipToBounds=true,Focusable=true,Cursor=Cursors.Hand};
   System.Windows.Automation.AutomationProperties.SetName(scene,"3D server orbit. Drag to rotate or use the arrow keys to select.");
   var camera=new OrthographicCamera(new Point3D(0,0,6),new Vector3D(0,0,-1),new Vector3D(0,1,0),4.6);
   var viewport=new Viewport3D{Camera=camera,IsHitTestVisible=false};
   var world=new Model3DGroup();
   world.Children.Add(new AmbientLight(B("#293469").Color));
   world.Children.Add(new DirectionalLight(B("#E2FBFF").Color,new Vector3D(.7,-.85,-.55)));
   world.Children.Add(new DirectionalLight(B("#81AEFF").Color,new Vector3D(-.2,.25,1)));
   var system=new Model3DGroup();system.Children.Add(Planet());
   var turn=new AxisAngleRotation3D(new Vector3D(0,1,0),orbitAngle);
   var tilt=new AxisAngleRotation3D(new Vector3D(1,0,0),orbitTilt);
   var transform=new Transform3DGroup();
   transform.Children.Add(new RotateTransform3D(turn));transform.Children.Add(new RotateTransform3D(tilt));
   transform.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0,0,1),16)));
   system.Transform=transform;world.Children.Add(system);
   var bodies=new GeometryModel3D[n];var centers=new Point3D[n];var coords=new Point[n];
   var ordinary=rooms.Select(r=>Surface(B(!r.ping.HasValue?Muted:r.ping<90?Green:r.ping<170?"#FFB789":Error),.48,18)).ToArray();var chosen=Surface(B("#74F3FF"),.83,6);
   var hover=Surface(B("#F5C3FF"),.78,12);
   for(int i=0;i<n;i++){
    double a=2*Math.PI*i/n;
    centers[i]=new Point3D(1.78*Math.Cos(a),0,1.78*Math.Sin(a));
    var trans=new Transform3DGroup();
    double radius=.058+.063*rooms[i].playing/rooms[i].maxPlayers;trans.Children.Add(new ScaleTransform3D(radius,radius,radius));
    trans.Children.Add(new TranslateTransform3D((Vector3D)centers[i]));
    bodies[i]=new GeometryModel3D(satellite,ordinary[i]){Transform=trans};
    system.Children.Add(bodies[i]);
   }
   viewport.Children.Add(new ModelVisual3D{Content=world});
   var labels=new Canvas{IsHitTestVisible=false};
   var rings=rooms.Select(r=>opt.Pins.Find(x=>x.Id==r.id)).Select(pin=>pin==null?null:new System.Windows.Shapes.Ellipse{Width=42,Height=22,Stroke=B(pin.Color),StrokeThickness=2,RenderTransform=new RotateTransform(-28,21,11)}).ToArray();
   foreach(var ring in rings)if(ring!=null)labels.Children.Add(ring);
   var dot=new System.Windows.Shapes.Ellipse{Width=34,Height=34,Stroke=B(Sky),StrokeThickness=1.5};
   var readout=T("",13,Dark,true);
   var badge=Box(Sky,7,readout);badge.Padding=new Thickness(9,4,9,4);
   var glow=new System.Windows.Shapes.Ellipse{Width=72,Height=72,Fill=new RadialGradientBrush(B("#9970FAFF").Color,B("#0070FAFF").Color)};
   if(n>0){labels.Children.Add(glow);labels.Children.Add(dot);labels.Children.Add(badge);}
   scene.Children.Add(new Stars());scene.Children.Add(viewport);scene.Children.Add(labels);
   if(live.active&&live.accepted&&live.place==place){
    var home=Box("#E2091024",14,Row(Dot(Green),Gap(T("Here   "+live.job.Substring(0,8),12,Ink,true),8)),8);
    home.HorizontalAlignment=HorizontalAlignment.Center;home.VerticalAlignment=VerticalAlignment.Center;home.IsHitTestVisible=false;
    scene.Children.Add(home);if(Animate)Reveal(home,0,12);
   }
   var detail=new Border{VerticalAlignment=VerticalAlignment.Center};
   var pager=T("",14,Ink,true);pager.TextAlignment=TextAlignment.Center;
   int over=-1;
   Action project=delegate{
    double w=scene.ActualWidth,h=scene.ActualHeight;
    if(w<1||h<1)return;
    camera.Width=Math.Max(4.5,3.54*w/h);
    double scale=w/camera.Width;
    for(int i=0;i<n;i++){
     var p=transform.Transform(centers[i]);
     coords[i]=new Point(w/2+scale*p.X,h/2-scale*p.Y);
     if(rings[i]!=null){Canvas.SetLeft(rings[i],coords[i].X-21);Canvas.SetTop(rings[i],coords[i].Y-11);}
     bodies[i].Material=i==over?hover:ordinary[i];
    }
    if(n==0)return;
    var pt=coords[orbitIndex];Canvas.SetLeft(glow,pt.X-36);Canvas.SetTop(glow,pt.Y-36);Canvas.SetLeft(dot,pt.X-17);Canvas.SetTop(dot,pt.Y-17);
    readout.Text=PingOf(rooms[orbitIndex]);badge.Measure(new Size(120,50));
    Canvas.SetLeft(badge,Math.Max(4,Math.Min(w-badge.DesiredSize.Width-4,pt.X-badge.DesiredSize.Width/2)));
    Canvas.SetTop(badge,pt.Y>h/2?Math.Min(h-32,pt.Y+21):Math.Max(5,pt.Y-47));
   };
   Action<int> select=delegate(int selected){
    if(n==0)return;
    orbitIndex=(selected+n)%n;
    Room r=rooms[orbitIndex];orbitId=r.id;pager.Text=(orbitIndex+1)+" of "+n;
    var join=Btn(Row(Glyph("\uE768",15,Dark),Gap(T("Join server",15,Dark,true),9)),0,43,Accent,"Join selected server",delegate{
     if(view==6&&!drawer&&!autoDialog&&!Locked&&!retrying&&orbitId==r.id)Request(r);
    });
    join.IsEnabled=!Locked&&!retrying;
    var track=Box("#304369",4,null);track.Height=6;
    var fill=Box(Tint,4,null);fill.Background=Blend(Iris,Sky);
    var meter=GridOf(true,new double[]{-Math.Max(1,r.playing),-r.Space},fill,new Border());
    meter.Height=6;if(r.playing==0)meter.Opacity=0;
    var g=new Grid();g.Children.Add(track);g.Children.Add(meter);
    var code=T(r.Short,23,Ink,true);code.ToolTip=r.id;
    detail.Child=Col(T(orbitIndex==0&&r.ping.GetValueOrDefault()>0?"Lowest ping":"Selected server",13,Sky,true),
     Gap(Pair(code,Small("\uE8C8","Copy selected server ID",delegate{Copy(r.id);})),0,5,0,16),Rule(),
     Gap(Pair(T("Ping",14,Muted),T(PingOf(r),15,Green,true)),0,16,0,14),
     Pair(T("Server FPS",14,Muted),T(r.fps.HasValue?r.fps.Value.ToString("0.#"):"Unknown",15,Ink,true)),
     Gap(Pair(T("Players",14,Muted),T(r.playing+" / "+r.maxPlayers,15,Ink,true)),0,14,0,8),
     g,Gap(T(r.Space+" open seats",12,Muted),0,6,0,19),join,Gap(Act("Bookmark",()=>{PinServer(place,r.id);Paint();},115),0,6));
    project();
    if(!preview&&Animate){
     Reveal(detail.Child,8,0);
     var scale=new ScaleTransform(1,1);dot.RenderTransformOrigin=new Point(.5,.5);dot.RenderTransform=scale;
     scale.BeginAnimation(ScaleTransform.ScaleXProperty,Ease(1.7,1,260));
     scale.BeginAnimation(ScaleTransform.ScaleYProperty,Ease(1.7,1,260));
    }
   };
   var prev=Small("\uE76B","Previous satellite",()=>select(orbitIndex-1),Ink,Slate);
   var next=Small("\uE76C","Next satellite",()=>select(orbitIndex+1),Ink,Slate);
   var reset=Btn(Row(Glyph("\uE72C",14,Frost),Gap(T("Reset view",13,Ink),7)),106,34,Slate,"Reset orbit",delegate{
    turn.Angle=orbitAngle=-40;tilt.Angle=orbitTilt=36;project();
   });
   var caption=Row(Glyph("\uE7C9",15,Sky),Gap(T("Drag to rotate. Select a moon to inspect it.",13,Frost),8));
   var stage=GridOf(false,new double[]{-1,50},scene,Pair(caption,reset));
   var cycle=GridOf(true,new double[]{34,-1,34},prev,pager,next);
   if(n>0)select(orbitIndex);else{
    cycle.Visibility=Visibility.Collapsed;
    detail.Child=Col(T(place==null?"Pick a game":busy?"Searching…":"No matches",20,Ink,true),
     Gap(T(place==null?"Load a place ID above.":"Check the server list.",13,Muted),0,6,0,23),
     Btn("View servers",0,41,Slate,"Open server list",delegate{Nav(0);}));
   }
   prev.IsEnabled=next.IsEnabled=n>1;
   var panel=PanelBox(Col(detail,Gap(cycle,0,n>0?20:0)));
   // Orthographic picking uses the same scene transform, with a larger screen-space target.
   Func<Point,int> nearest=delegate(Point p){
    double best=21;int id=-1;
    for(int i=0;i<n;i++){double d=(coords[i]-p).Length;if(d<best){best=d;id=i;}}
    return id;
   };
   bool drag=false;Point start=new Point();double yaw=0,pitch=0;
   scene.SizeChanged+=delegate{project();};
   scene.MouseLeftButtonDown+=delegate(object s,MouseButtonEventArgs e){
    if(drawer||autoDialog||binding>=0)return;
    start=e.GetPosition(scene);yaw=orbitAngle;pitch=orbitTilt;
    scene.Focus();scene.CaptureMouse();drag=false;e.Handled=true;
   };
   scene.MouseMove+=delegate(object s,MouseEventArgs e){
    var pt=e.GetPosition(scene);
    if(scene.IsMouseCaptured){
     Vector delta=pt-start;if(delta.Length>4)drag=true;
     if(!drag)return;
     turn.Angle=orbitAngle=(yaw+delta.X*.48)%360;
     tilt.Angle=orbitTilt=Math.Max(31,Math.Min(55,pitch-delta.Y*.19));
     project();
    }else{
     int hit=nearest(pt);if(hit==over)return;over=hit;
     scene.Cursor=hit<0?Cursors.SizeAll:Cursors.Hand;scene.ToolTip=hit<0?null:rooms[hit].Short+"    "+PingOf(rooms[hit]);project();
    }
   };
   scene.MouseLeftButtonUp+=delegate(object s,MouseButtonEventArgs e){
    if(!scene.IsMouseCaptured)return;scene.ReleaseMouseCapture();
    var pt=e.GetPosition(scene);int hit=nearest(pt);
    if(!drag&&(pt-start).Length<=4&&hit>=0&&!drawer&&!autoDialog)select(hit);
    e.Handled=true;
   };
   scene.MouseLeave+=delegate{over=-1;project();};
   scene.MouseWheel+=delegate(object s,MouseWheelEventArgs e){select(orbitIndex+(e.Delta<0?1:-1));e.Handled=true;};
   scene.KeyDown+=delegate(object s,KeyEventArgs e){
    if(e.Key==Key.Right||e.Key==Key.Left){select(orbitIndex+(e.Key==Key.Right?1:-1));e.Handled=true;}
   };
   var title=Col(T("Server galaxy",29,Ink,true),Gap(T(place==null?"Open a game to see its available servers.":NameOf(place)+"     /     "+n+" servers    ·    Size shows population    ·    Color shows ping",14,Muted),0,5));
   var list=Btn(Row(Glyph("\uE8BC",16,Sky),Gap(T("List view",14,Ink,true),8)),112,38,Slate,"Return to list",delegate{Nav(0);});
   var head=Pair(title,Row(list,Gap(AutoButton(),10)));
   return GridOf(false,new double[]{0,-1},Gap(head,0,0,0,20),GridOf(true,new double[]{-1,16,237},stage,new Border(),panel));
  }
 }
}

