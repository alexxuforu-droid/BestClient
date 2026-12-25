using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Automation;
namespace Hopline {
 public sealed partial class Shell {
  static Model3DGroup dialPart;
  // Turned metal cylinder with a dark cap, two bevels and a knurled outer grip.
  static Model3DGroup DialBody(){
   if(dialPart!=null)return dialPart;
   var result=new Model3DGroup();
   Action<double,double,double,double,string,int> bevel=delegate(double r1,double z1,double r2,double z2,string color,int shininess){
    var geo=new MeshGeometry3D();
    for(int i=0;i<=96;i++){
     double a=i*Math.PI/48,x=Math.Cos(a),y=Math.Sin(a);
     double ridge=shininess==3&&i%2==0?.035:0;
     geo.Positions.Add(new Point3D(x*(r1-ridge),y*(r1-ridge),z1));
     geo.Positions.Add(new Point3D(x*(r2-ridge),y*(r2-ridge),z2));
     if(i>0){int k=i*2;Triangle(geo,k-2,k,k-1);Triangle(geo,k-1,k,k+1);}
    }
    var mat=Surface(B(color),.07,shininess);
    result.Children.Add(new GeometryModel3D(geo,mat){BackMaterial=mat});
   };
   bevel(1,-.38,1,-.08,"#465677",3);
   bevel(1,-.08,.88,.04,"#93A8DA",13);
   bevel(.88,.04,.81,.045,"#334B6C",5);
   bevel(.81,.045,.70,.12,"#577092",12);
   bevel(.7,.12,0,.24,"#354972",45);
   result.Freeze();dialPart=result;return result;
  }
  sealed class ScaleMarks:FrameworkElement {
   public string Color;
   public int Value;
   protected override void OnRender(DrawingContext dc){
    double x=ActualWidth/2,y=ActualHeight/2;
    var active=new Pen(B(Color),2.3);var idle=new Pen(B("#526383"),1.7);
    for(int i=0;i<=30;i++){
     double t=(i*9-135)*Math.PI/180,dx=Math.Sin(t),dy=-Math.Cos(t);
     dc.DrawLine(i*5<=Value?active:idle,new Point(x+dx*24,y+dy*24),new Point(x+dx*27,y+dy*27));
    }
    double a=(Value*1.8-135)*Math.PI/180;
    var pen=new Pen(B(Color),2.7){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
    dc.DrawLine(pen,new Point(x+Math.Sin(a)*8,y+Math.Cos(a)*-8-1),new Point(x+Math.Sin(a)*16,y+Math.Cos(a)*-16-1));
    if(IsKeyboardFocusWithin)dc.DrawEllipse(null,new Pen(B(Ink),1),new Point(x,y),28,28);
   }
  }
  FrameworkElement GainDial(bool mic,bool enabled,TextBlock output,string color){
   var dial=new Grid{Width=58,Height=58,Cursor=Cursors.SizeNS,Background=Brushes.Transparent,Focusable=enabled,IsEnabled=enabled,Opacity=enabled?1:.5};
   var v=new Viewport3D{Camera=new OrthographicCamera(new Point3D(0,0,5),new Vector3D(0,0,-1),new Vector3D(0,1,0),2.85),IsHitTestVisible=false};
   var z=new AxisAngleRotation3D(new Vector3D(0,0,1),0);
   var trans=new Transform3DGroup();trans.Children.Add(new RotateTransform3D(z));trans.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(1,0,0),-17)));
   var unit=new Model3DGroup{Transform=trans};unit.Children.Add(DialBody());
   var nodes=new Model3DGroup();
   nodes.Children.Add(new AmbientLight(B("#525D87").Color));
   nodes.Children.Add(new DirectionalLight(B("#C5E4FF").Color,new Vector3D(.9,-1,-.55)));
   nodes.Children.Add(new DirectionalLight(B("#7993F6").Color,new Vector3D(-1,.4,-.23)));
   nodes.Children.Add(unit);v.Children.Add(new ModelVisual3D{Content=nodes});
   var marks=new ScaleMarks{Color=color,IsHitTestVisible=false};
   dial.Children.Add(v);dial.Children.Add(marks);
   int level=mic?opt.MicGain:opt.GameGain;
   Action<int> set=delegate(int value){
    level=Math.Max(0,Math.Min(150,value));
    if(mic)opt.MicGain=level;else opt.GameGain=level;
    if(recorder!=null){if(mic)recorder.audio.MicGain=level;else recorder.audio.GameGain=level;}
    output.Text=level+"%";
    marks.Value=level;marks.InvalidateVisual();z.Angle=135-level*1.8;
    AutomationProperties.SetName(dial,(mic?"Microphone":"Roblox")+" volume "+level+" percent");
   };
   set(level);
   dial.ToolTip="Drag up or down, scroll or use arrow keys. Double-click to reset.";
   int initial=0;double y=0;
   dial.MouseLeftButtonDown+=delegate(object s,MouseButtonEventArgs e){
    dial.Focus();
    if(e.ClickCount==2){set(100);Save();}
    else{initial=level;y=e.GetPosition(dial).Y;dial.CaptureMouse();}
    e.Handled=true;
   };
   dial.MouseMove+=delegate(object s,MouseEventArgs e){if(dial.IsMouseCaptured)set(initial+(int)Math.Round(y-e.GetPosition(dial).Y));};
   dial.MouseLeftButtonUp+=delegate{if(dial.IsMouseCaptured)dial.ReleaseMouseCapture();};
   dial.LostMouseCapture+=delegate{Save();};
   dial.PreviewMouseWheel+=delegate(object s,MouseWheelEventArgs e){set(level+(e.Delta>0?5:-5));e.Handled=true;};
   dial.KeyDown+=delegate(object s,KeyEventArgs e){
    if(e.Key==Key.Up||e.Key==Key.Right)set(level+5);
    else if(e.Key==Key.Down||e.Key==Key.Left)set(level-5);
    else if(e.Key==Key.Home)set(100);else return;e.Handled=true;
   };
   dial.LostKeyboardFocus+=delegate{Save();};
   return dial;
  }
 }
}

