using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Media.Animation;
namespace Hopline {
 public sealed partial class Shell {
  const int Quick=125,Standard=200,Drift=340;
  static bool effects=true;
  static bool Animate{get{return !reduce10&&!pressure95&&!cutMotion&&effects&&SystemParameters.ClientAreaAnimation;}}
  // Only short, finite clocks. No permanent frame callback or polling loop.
  static DoubleAnimation Ease(double from,double to,int ms){
   return new DoubleAnimation(from,to,TimeSpan.FromMilliseconds(ms)){
    EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop
   };
  }
  static void Glide(Animatable target,DependencyProperty prop,double value,int ms){
   double from=(double)target.GetValue(prop);
   target.SetValue(prop,value);
   target.BeginAnimation(prop,Animate&&Math.Abs(from-value)>.001?Ease(from,value,ms):null);
  }
  static void Reveal(UIElement target,double x,double y){
   if(!Animate||target==null)return;
   var slide=new TranslateTransform();
   target.RenderTransform=slide;
   if(x!=0)slide.BeginAnimation(TranslateTransform.XProperty,Ease(x,0,Standard));
   if(y!=0)slide.BeginAnimation(TranslateTransform.YProperty,Ease(y,0,Standard));
   target.BeginAnimation(OpacityProperty,Ease(.35,1,Quick));
  }
  static readonly Dictionary<int,ControlTemplate> templates=new Dictionary<int,ControlTemplate>();
  static ControlTemplate ButtonStyle(int radius,bool left,bool fill10=false){
   int id=2*radius+(left?1:0)+(fill10?1000000:0);ControlTemplate style;
   if(templates.TryGetValue(id,out style))return style;
   var border=new FrameworkElementFactory(typeof(Border));
   border.SetValue(Border.CornerRadiusProperty,new CornerRadius(radius));
   border.SetValue(Border.BorderBrushProperty,new TemplateBindingExtension(Control.BorderBrushProperty));
   border.SetValue(Border.BorderThicknessProperty,new TemplateBindingExtension(Control.BorderThicknessProperty));
   border.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));
   var host=new FrameworkElementFactory(typeof(ContentPresenter));
   host.SetValue(FrameworkElement.HorizontalAlignmentProperty,fill10?HorizontalAlignment.Stretch:left?HorizontalAlignment.Left:HorizontalAlignment.Center);
   host.SetValue(FrameworkElement.VerticalAlignmentProperty,fill10?VerticalAlignment.Stretch:VerticalAlignment.Center);
   border.AppendChild(host);style=new ControlTemplate(typeof(Button)){VisualTree=border};
   templates.Add(id,style);return style;
  }
  static void ButtonMotion(Button b,Brush normal,SolidColorBrush hot,bool menu){
   b.RenderTransformOrigin=new Point(.5,.5);
   Action<bool,bool> update=delegate(bool inside,bool down){
    if(!b.IsEnabled)inside=down=false;
    Brush next=inside?hot:normal;
    if(Animate&&normal is SolidColorBrush){
     var old=(SolidColorBrush)b.Background;
     var diff=((SolidColorBrush)next).Color;
     var tint=new SolidColorBrush(diff);
     tint.BeginAnimation(SolidColorBrush.ColorProperty,new ColorAnimation(old.Color,diff,TimeSpan.FromMilliseconds(inside?Quick:Standard)){FillBehavior=FillBehavior.Stop});
     b.Background=tint;
    }else b.Background=next;
    var inner=(UIElement)b.Content;
    var shift=inner.RenderTransform as TranslateTransform;
    if(shift==null&&Animate){shift=new TranslateTransform();inner.RenderTransform=shift;}
    if(shift!=null){
     Glide(shift,TranslateTransform.XProperty,menu&&inside&&Animate?3:0,Standard);
     Glide(shift,TranslateTransform.YProperty,Animate?(down?1:inside&&!menu?-1:0):0,down?75:Quick);
    }
    b.Opacity=!b.IsEnabled?.52:down?.77:1;
   };
   b.MouseEnter+=delegate{if(b.IsEnabled)update(true,b.IsPressed);};
   b.MouseLeave+=delegate{update(false,false);};
   b.PreviewMouseLeftButtonDown+=delegate{update(true,true);};
   b.PreviewMouseLeftButtonUp+=delegate{update(b.IsMouseOver,false);};
   b.LostMouseCapture+=delegate{if(b.Opacity==.77)update(b.IsMouseOver,false);};
   b.IsEnabledChanged+=delegate{b.Opacity=b.IsEnabled?1:.52;if(!b.IsEnabled)b.Background=normal;};
  }
  static void TintRow(Border row,bool active){
   var color=B(active?"#192C4A":"#00192C4A").Color;
   if(!Animate){row.Background=B(active?"#192C4A":Ghost);return;}
   var from=((SolidColorBrush)row.Background).Color;
   var brush=new SolidColorBrush(color);
   brush.BeginAnimation(SolidColorBrush.ColorProperty,new ColorAnimation(from,color,TimeSpan.FromMilliseconds(140)){FillBehavior=FillBehavior.Stop});
   row.Background=brush;
  }
  // Shared meshes keep the sidebar and library independent of the full orbit scene.
  static Model3DGroup badgePlanet;
  static readonly Model3DGroup[] jewels=new Model3DGroup[4];
  static Model3DGroup Token(int kind){
   if(kind<0&&badgePlanet!=null)return badgePlanet;
   if(kind>=0&&jewels[kind]!=null)return jewels[kind];
   var model=new Model3DGroup();
   if(kind<0){
    var mat=Surface(B("#7CAFFF"),.28,24);
    model.Children.Add(new GeometryModel3D(Sphere(12),mat));
    var ring=Surface(B("#92F7FF"),.65,10);
    model.Children.Add(new GeometryModel3D(Ring(1.34,.19),ring){BackMaterial=ring});
    badgePlanet=model;
   }else{
    var gem=new MeshGeometry3D();
    int facets=5+kind;
    for(int k=0;k<facets;k++){
     double a=k*Math.PI*2/facets,b=(k+1)*Math.PI*2/facets;
     var p=new Point3D(Math.Cos(a),.18,Math.Sin(a));
     var q=new Point3D(Math.Cos(b),.18,Math.Sin(b));
     int j=gem.Positions.Count;
     foreach(var pt in new[]{p,new Point3D(0,1.22,0),q,p,q,new Point3D(0,-1.23,0)})gem.Positions.Add(pt);
     Triangle(gem,j,j+1,j+2);Triangle(gem,j+3,j+4,j+5);
    }
    var mat=Surface(B(new[]{"#8DE8FF","#AF93FF","#6DEBB6","#FF9DBB"}[kind]),.12,12);
    model.Children.Add(new GeometryModel3D(gem,mat){BackMaterial=mat});jewels[kind]=model;
   }
   model.Freeze();return model;
  }
  static FrameworkElement SpinButton(int kind,string name,Action action){
   bool logo=kind<0;double size=logo?42:49;
   var vp=new Viewport3D{Width=size,Height=size,IsHitTestVisible=false,
    Camera=new OrthographicCamera(new Point3D(0,0,5),new Vector3D(0,0,-1),new Vector3D(0,1,0),3.35)};
   var yaw=new AxisAngleRotation3D(new Vector3D(0,1,0),15);
   double rest=logo?21:10;
   var pitch=new AxisAngleRotation3D(new Vector3D(1,0,0),rest);
   var roll=new AxisAngleRotation3D(new Vector3D(0,0,1),logo?27:10);
   var tx=new Transform3DGroup();
   foreach(var axis in new[]{yaw,pitch,roll})tx.Children.Add(new RotateTransform3D(axis));
   var body=new Model3DGroup{Transform=tx};body.Children.Add(Token(kind));
   var world=new Model3DGroup();
   world.Children.Add(new AmbientLight(B("#343C75").Color));
   world.Children.Add(new DirectionalLight(B("#DAF6FF").Color,new Vector3D(.8,-.9,-.6)));
   world.Children.Add(new DirectionalLight(B("#695DEB").Color,new Vector3D(-.6,.2,.3)));
   world.Children.Add(body);vp.Children.Add(new ModelVisual3D{Content=world});
   var b=Btn(vp,size,size,logo?Ghost:Ocean,name,action,12);
   Action<bool> tip=delegate(bool on){
    if(!Animate&&!on){yaw.Angle=15;pitch.Angle=rest;return;}
    if(!Animate)return;
    Glide(yaw,AxisAngleRotation3D.AngleProperty,on?143:15,on?Drift:Standard);
    Glide(pitch,AxisAngleRotation3D.AngleProperty,on?rest+26:rest,Drift);
    Glide(roll,AxisAngleRotation3D.AngleProperty,on?-12:logo?27:10,Drift);
   };
   b.MouseEnter+=delegate{tip(true);};b.MouseLeave+=delegate{tip(false);};
   return b;
  }
 }
}
