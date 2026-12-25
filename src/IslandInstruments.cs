using System;
using System.Windows;
using System.Windows.Media;

namespace Hopline {
 public sealed partial class Shell {
  // Retained native WPF miniatures. The solid forms share an upper-left key;
  // only the time hand, recorded footage and sequencer step change with data.
  sealed class IslandMarkV4 : FrameworkElement {
   IslandActivity mode;
   string skinId="Machined";
   public void SetSkin(string id){if(id!=skinId){skinId=id;casting=null;token=null;InvalidateVisual();}}
   string token;
   double phase;
   Color tint;
   DrawingGroup casting;
   Brush lamp, hot, dark, needle;
   Pen hand, hair;

   public IslandMarkV4() {
    Width=64; Height=30; IsHitTestVisible=false; Focusable=false;
    Update(IslandActivity.Idle,0,"#87DFD6");
   }
   public void Update(IslandActivity next,double progress,string color) {
    double p=Double.IsNaN(progress)?0:Math.Max(0,Math.Min(1,progress));
    if(skinId=="Fluid")p=Math.Round(p*300)/300.0;
    if(skinId=="Machined"&&next==IslandActivity.Macro) p=(Math.Min(2,Math.Floor(p*3))+.5)/3.0; // same physical switch needs no paint.
    if(String.IsNullOrEmpty(color))color="#87DFD6";
    if((casting!=null||skinId!="Machined") && next==mode && token==color && p==phase) return;
    bool build=casting==null||next!=mode||token!=color;
    mode=next; phase=p; token=color;
    if(skinId!="Machined"){InvalidateVisual();return;}
    if(build) {
     try {tint=(Color)ColorConverter.ConvertFromString(color);} catch(FormatException){tint=Color.FromRgb(140,224,216);}catch(ArgumentException){tint=Color.FromRgb(140,224,216);}
     lamp=Solid(tint);hot=Solid(Mix(tint,Colors.White,.72));dark=Solid(Mix(tint,C("#06101A"),.79));needle=Solid(C("#E9F7FF"));
     hand=Stroke(hot,1.5); hair=Stroke(lamp,1);
     var group=new DrawingGroup();using(var dc=group.Open()) BasePlate(dc);
     group.Freeze();casting=group;
    }
    InvalidateVisual();
   }
   static Color C(string code){return (Color)ColorConverter.ConvertFromString(code);}
   static Color Mix(Color a,Color b,double t){
    return Color.FromArgb((byte)(a.A+(b.A-a.A)*t),(byte)(a.R+(b.R-a.R)*t),(byte)(a.G+(b.G-a.G)*t),(byte)(a.B+(b.B-a.B)*t));
   }
   static Brush Solid(Color c){var b=new SolidColorBrush(c);b.Freeze();return b;}
   static Brush Solid(string c){return Solid(C(c));}
   static Brush Ramp(Color a,Color b,Color c) {
    var g=new LinearGradientBrush{StartPoint=new Point(.16,0),EndPoint=new Point(.88,1)};
    g.GradientStops.Add(new GradientStop(a,0));g.GradientStops.Add(new GradientStop(b,.48));g.GradientStops.Add(new GradientStop(c,1));g.Freeze();return g;
   }
   static Brush Ramp(string a,string b,string c){return Ramp(C(a),C(b),C(c));}
   static Brush Dome(Color a,Color b,Color c){
    var g=new RadialGradientBrush{GradientOrigin=new Point(.29,.18),Center=new Point(.43,.39),RadiusX=.70,RadiusY=.82};
    g.GradientStops.Add(new GradientStop(a,0));g.GradientStops.Add(new GradientStop(b,.58));g.GradientStops.Add(new GradientStop(c,1));g.Freeze();return g;
   }
   static Pen Stroke(Brush b,double w){var p=new Pen(b,w){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};p.Freeze();return p;}
   static Pen P(string c,double w){return Stroke(Solid(c),w);}
   static Geometry G(string path){var g=Geometry.Parse(path);g.Freeze();return g;}
   static void Shape(DrawingContext d,Brush b,string path){d.DrawGeometry(b,null,G(path));}
   static void Edge(DrawingContext d,string c,double w,string path){d.DrawGeometry(null,P(c,w),G(path));}
   static void E(DrawingContext d,Brush b,double x,double y,double rx,double ry){d.DrawEllipse(b,null,new Point(x,y),rx,ry);}
   static void L(DrawingContext d,Pen p,double a,double b,double c,double e){d.DrawLine(p,new Point(a,b),new Point(c,e));}
   static void R(DrawingContext d,Brush b,double a,double y,double w,double h,double r){d.DrawRoundedRectangle(b,null,new Rect(a,y,w,h),r,r);}
   static readonly Brush shadow=Solid("#B003080C"),occlusion=Solid("#101822"),edge=Ramp("#DCE5EC","#768491","#28343F"),
     enamel=Ramp("#586977","#35434F","#18212A"),rim=Ramp("#D3E3ED","#455461","#1F2C39"),
     inset=Ramp("#111B23","#1E2A36","#485765"),steel=Ramp("#C0C9D0","#72818B","#34414B"),bright=Solid("#C7D6E0");
   bool WideMark {get{return mode==IslandActivity.Replay||mode==IslandActivity.Saving;}}
   void BasePlate(DrawingContext d){
    switch(mode){
     case IslandActivity.Hop: Chronograph(d);break;
     case IslandActivity.Joining: Gate(d);break;
     case IslandActivity.Replay: Tape(d,false);break;
     case IslandActivity.Saving: Tape(d,true);break;
     case IslandActivity.Macro: Keyboard(d);break;
     case IslandActivity.Receipt: Slip(d);break;
     default: PlanetMark(d,mode==IslandActivity.Connected);break;
    }
   }
   protected override void OnRender(DrawingContext d){
    if((skinId=="Machined"&&casting==null)||ActualWidth<=0||ActualHeight<=0)return;
    double w=WideMark?64.0:40.0, s=Math.Min(ActualWidth/w,ActualHeight/30.0);
    var m=new Matrix(s,0,0,s,(ActualWidth-w*s)*.5,(ActualHeight-30*s)*.5);
    d.PushTransform(new MatrixTransform(m));
    if(skinId!="Machined"){RenderMarkFor(skinId,d,mode,phase,token??"#8CE3D7");d.Pop();return;}
    d.DrawDrawing(casting);
    if(mode==IslandActivity.Hop){
     double a=phase*Math.PI*2-Math.PI/2;
     if(phase>.001){
      if(phase>=.999)d.DrawEllipse(null,hand,new Point(19.2,13.7),7.8,7.8);
      else {
       var g=new StreamGeometry();using(var p=g.Open()){p.BeginFigure(new Point(19.2,5.9),false,false);p.ArcTo(new Point(19.2+7.8*Math.Cos(a),13.7+7.8*Math.Sin(a)),new Size(7.8,7.8),0,phase>.5,SweepDirection.Clockwise,true,false);}g.Freeze();d.DrawGeometry(null,hand,g);
      }
     }
     L(d,hand,19.2-2.0*Math.Cos(a),13.7-2.0*Math.Sin(a),19.2+5.7*Math.Cos(a),13.7+5.7*Math.Sin(a));
     E(d,hot,19.2,13.7,1.65,1.65);E(d,dark,19.2,13.7,.6,.6);
    }else if(mode==IslandActivity.Replay||mode==IslandActivity.Saving){
     // The reel's capacity is the buffered footage, never invented export progress.
     double bx=7.6,by=21.1,bw=46.5;
     R(d,dark,bx,by,bw,2.4,.75);
     if(phase>0){R(d,lamp,bx,by,bw*phase,2.4,.75);L(d,hand,bx+bw*phase,by-.1,bx+bw*phase,by+2.4);}
    }else if(mode==IslandActivity.Macro){
     int k=(int)Math.Min(2,Math.Floor(phase*3));
     for(int i=0;i<3;i++)Switch(d,4.0+i*10.0,10.8+(i==k?2:0),i==k);
    }
    d.Pop();
   }
   void Chronograph(DrawingContext d) {
    // A watch movement seen a few degrees off-axis, hanging in a sprung metal yoke.
    E(d,shadow,21,26.8,13.4,1.6);
    Shape(d,enamel,"M3.3,9.5 L6.1,8.0 10.1,20.1 16,23.2 27.1,21.5 31.7,13.4 35.1,13.5 29.8,25.3 14.8,27.7 7.1,24.1 Z");
    Edge(d,"#94A8B5",.85,"M3.9,9.4 L6.1,8.5 10,20.1 15.9,23.3 M32.0,13.8 L34.0,13.8");
    E(d,occlusion,20.9,15.8,12.4,12.3); E(d,rim,19.4,13.9,12.5,12.5);
    E(d,enamel,19.4,13.9,10.7,10.7);
    E(d,Dome(Mix(tint,C("#425564"),.65),C("#22313C"),C("#0C131C")),19.2,13.7,9.5,9.5);
    var p=P("#A1B0BB",.8);
    for(int k=0;k<12;k++){double a=Math.PI*k/6;double r=k%3==0?6.6:7.15;L(d,p,19.2+r*Math.Cos(a),13.7+r*Math.Sin(a),19.2+7.8*Math.Cos(a),13.7+7.8*Math.Sin(a));}
    Edge(d,"#E2EDF3",.85,"M8.3,9.2 Q10.8,4.0 16.4,2.4");
    R(d,steel,31.1,10.4,4.0,5.6,1.0); L(d,P("#4D5965",.7),33.5,11.0,33.5,15.0);
   }
   void Gate(DrawingContext d){
    // Docking prism: bevelled amber aperture and a separate, faceted incoming shuttle.
    E(d,shadow,21.1,26.1,15,2.2);
    Shape(d,occlusion,"M17,7 L26.5,2.6 33.6,6 37,19.2 27.0,25.4 20,22 Z");
    Shape(d,Ramp(Mix(tint,Colors.White,.56),tint,Mix(tint,C("#524038"),.49)),"M14.4,6.9 L24.6,2.3 32.6,6.9 35.1,18.3 25.3,24.5 17.7,19.9 Z");
    Shape(d,Ramp(Mix(tint,C("#633D29"),.49),C("#453329"),C("#211D20")),"M17.9,8.5 L24.4,5.5 29.7,8.7 31.2,16.9 25.2,20.8 20.3,17.8 Z");
    Shape(d,occlusion,"M21.0,8.4 L24.9,6.8 28.5,9.5 29.9,16.2 25.1,19.0 22.9,17.0 Z");
    Edge(d,"#F9E5BB",1.0,"M14.7,7.2 L24.6,2.8 30.2,5.8");
    Shape(d,steel,"M2.2,18.8 L12.6,10.2 24.7,11.8 14.9,15.7 Z");
    Shape(d,enamel,"M2.2,18.8 L14.9,15.7 24.7,11.8 14,21.5 9.7,19.4 Z");
    Shape(d,hot,"M11.5,14.6 L15.6,12.4 20.8,12 L15.4,14.6 Z");
    L(d,P("#B0CAD6",.9),3.4,18,11.9,11.1);
   }
   void Tape(DrawingContext d,bool saving){
    E(d,shadow,32.4,26.9,24.4,1.6);
    Shape(d,occlusion,"M1.5,6.4 L5.3,2.6 57.8,2.6 62.4,6.5 62.4,23.3 58.2,27.4 6.0,27.4 1.5,23.2 Z");
    Shape(d,edge,"M1.4,6.9 L5.5,2.3 56.9,2.3 61.1,6.1 61.1,22.2 57.6,25.0 5.5,25 1.4,22.2 Z");
    Shape(d,enamel,"M2.4,7.1 L6.0,3.8 56.8,3.8 59.9,6.7 59.9,21.8 56.6,24.2 6.4,24.2 2.4,21.7 Z");
    Shape(d,inset,"M5,7.7 L8.6,5.3 53.8,5.3 56.7,7.5 56.7,15.8 53.9,18.6 8.0,18.6 5,16.3 Z");
    // Open reel, splice, open reel. Tape does not spin when the panel merely repaints.
    var tape=Stroke(Solid(Mix(tint,C("#36303B"),.51)),1.6);
    L(d,tape,14.7,8,47,8);L(d,tape,14.7,16.0,47,16.0);
    for(int i=0;i<2;i++) {
     double x=i==0?15.6:45.7;E(d,occlusion,x+.8,12.3,7.7,6.4);
     E(d,Ramp(Mix(tint,Colors.White,.56),Mix(tint,C("#343A45"),.55),C("#38444D")),x,11.8,7.6,6.45);
     E(d,Solid("#29313B"),x,11.8,5.25,4.1);
     for(int j=0;j<3;j++){double a=(i*.67+j*2*Math.PI/3);E(d,bright,x+3.0*Math.Cos(a),11.8+2.6*Math.Sin(a),1.25,1.03);}
     E(d,lamp,x,11.8,.92,.78);
    }
    if(saving){
     Shape(d,hot,"M28.8,7.3 L32.1,7.3 32.1,11.4 34.8,11.4 30.4,15.4 26.2,11.4 28.8,11.4 Z");
    }else{
     R(d,occlusion,27.3,8.9,6.4,5.9,.9);R(d,lamp,28.6,10.2,3.8,3.3,.5);
    }
    Edge(d,"#D8E3EB",.85,"M3.0,6.8 L6.1,3.1 35,3.1");
   }
   // The three cap tops deliberately share a broad graphics plane: clear even on a 75% island.
   void Keyboard(DrawingContext d){
    E(d,shadow,20.0,25.4,17.4,2.2);
    Shape(d,occlusion,"M0.7,15.8 L6.7,6.5 37,9.4 39,19.2 34,24.3 4.2,21.3 Z");
    Shape(d,rim,"M1.4,15.2 L6.6,6.3 37.4,8 38.8,18.8 34.1,22.3 3.8,19.9 Z");
    Shape(d,inset,"M3,15.3 L7.5,8.3 35.1,9.5 36.3,17.7 33.5,19.9 4.8,18.1 Z");
   }
   static readonly Brush keySide=Ramp("#58667B","#384251","#232B3A"), ivory=Ramp("#F5F5EF","#C6CCD1","#9CA5B0"), blackInk=Solid("#273340");
   void Switch(DrawingContext d,double x,double y,bool current){
    d.PushTransform(new TranslateTransform(x,y));
    d.DrawGeometry(current?dark:keySide,null,keyFoundation);
    d.DrawGeometry(current?lamp:ivory,null,keySurface);
    d.DrawGeometry(null,current?hand:keyEdge,keyReflect);
    L(d,current?hair:keyLegend,3.0,1.1,5.2,1.25);
    d.Pop();
   }
   static readonly Geometry keyFoundation=G("M0.2,1.7 L3.7,-3.0 10.0,-2.5 10.0,5.2 7.2,8.3 -0.5,7.4 Z"),
    keySurface=G("M0.1,1.6 L3.7,-3.0 10.0,-2.5 7.0,3.2 Z"),keyReflect=G("M0.6,1.3 L3.8,-2.6 8.8,-2.1");
   static readonly Pen keyEdge=P("#FFFFFF",.65),keyLegend=Stroke(blackInk,.95);
   void Slip(DrawingContext d){
    E(d,shadow,20.4,26,13.6,1.8);
    Shape(d,occlusion,"M3.8,18.1 L10.8,12.2 29.9,12.6 35.1,15.6 34.7,21.4 28.7,25.1 8.4,24.8 4.2,21.6 Z");
    Shape(d,steel,"M3.8,17.9 L10.8,12.2 29.9,12.6 35.1,15.6 28.7,20.3 9.2,20.5 Z");
    L(d,P("#212F3A",2.4),10.0,17.8,28.2,17.8);
    Shape(d,Ramp(C("#FFFFFF"),Mix(tint,Colors.White,.58),Mix(tint,C("#46596B"),.32)),"M11.4,17.6 L12.2,6.4 Q12.6,3.8 15.2,3.2 L28.5,3.2 26.5,5.4 26.1,17.6 Z");
    Shape(d,hot,"M25.4,3.4 L28.6,3.2 30.8,5.6 26.7,5.7 Z");
    Edge(d,"#42586B",1.2,"M15.5,7.8 L22.8,7.8 M15.1,10.7 L21.0,10.7 M14.9,13.6 L18.0,13.6");
    L(d,P("#BBCBD6",.75),6.2,18.4,9.1,19.8);
   }
   void PlanetMark(DrawingContext d,bool live){
    E(d,shadow,20,25.3,10.7,1.5);
    var c=live?tint:C("#88BEED");
    d.DrawGeometry(null,Stroke(Solid(Mix(c,C("#3A4658"),.4)),2.5),G("M3.5,19.8 C6,11.5 27,3 36.5,9.1"));
    E(d,Dome(Mix(c,Colors.White,.8),c,Mix(c,C("#142035"),.85)),20,14.1,10.4,10.4);
    Edge(d,"#B2D5EB",.7,"M10.5,10.6 Q12.1,5.9 16.7,4.7");
    d.DrawGeometry(null,Stroke(Solid(Mix(c,Colors.White,.45)),2.4),G("M3.5,19.8 C4.5,27.3 35.8,15.8 36.5,9.1"));
   }
  }
 }
}

