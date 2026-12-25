using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Hopline {
 public sealed partial class Shell {
  static class FluidStyle {
   static Color C(string code){return (Color)ColorConverter.ConvertFromString(code);}
   static SolidColorBrush Ink(string code){var b=new SolidColorBrush(C(code));b.Freeze();return b;}
   static Pen Stroke(Brush b,double width){
    var p=new Pen(b,width){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};p.Freeze();return p;
   }
   static Geometry G(string path){var g=Geometry.Parse(path);g.Freeze();return g;}
   public static readonly Brush Body=Ink("#08090A");
   static readonly Brush edge=Ink("#0D0E10"),depth=Ink("#44000000"),
    track=Ink("#252629"),bed=Ink("#17181B"),nearWhite=Ink("#F3F4F5"),soft=Ink("#9EA1A7"),
    dim=Ink("#666A73"),lime=Ink("#7AE6BB"),amber=Ink("#FFC36E"),rose=Ink("#FF7184"),
    violet=Ink("#C4B7FF"),blue=Ink("#A7D7F5");
   static readonly Pen hair=Stroke(Ink("#242629"),.50),grip=Stroke(Ink("#616369"),1.35),
    white=Stroke(nearWhite,1.55),muted=Stroke(soft,1.35),green=Stroke(lime,1.65),orange=Stroke(amber,1.65),
    film=Stroke(rose,1.50),subtle=Stroke(dim,1.2);
   static Brush PlanetPaint(){
    var g=new LinearGradientBrush{StartPoint=new Point(.18,.05),EndPoint=new Point(.78,1)};
    g.GradientStops.Add(new GradientStop(C("#B1E8FA"),0));g.GradientStops.Add(new GradientStop(C("#86C8F6"),.45));g.GradientStops.Add(new GradientStop(C("#7C82E8"),1));g.Freeze();return g;
   }
   static readonly Brush appTile=Ink("#111E38"),planet=PlanetPaint(),orbit=Ink("#9DECF7");
   static readonly Pen orbitLine=Stroke(orbit,1.45);
   static readonly Geometry star=G("M26.4,3.8 Q26.9,6.2 29.4,6.8 Q26.9,7.4 26.4,9.8 Q25.9,7.4 23.4,6.8 Q25.9,6.2 26.4,3.8 Z"),
    frontOrbit=G("M12.34,22.43 C13.69,24.04 18.21,22.46 22.44,18.91 C26.67,15.36 29.01,11.18 27.66,9.57"),
    connectedGlyph=G("M16.5,17.4 L14.5,19.5 C12.8,21.2 9.9,21.1 8.3,19.4 C6.6,17.8 6.7,15 8.4,13.3 L12.4,9.3 C14.1,7.6 16.8,7.5 18.5,9.2 L20,10.7 M23.5,12.6 L25.5,10.5 C27.2,8.8 30.1,8.9 31.7,10.6 C33.4,12.2 33.3,15 31.6,16.7 L27.6,20.7 C25.9,22.4 23.2,22.5 21.5,20.8 L20,19.3 M15.7,19.3 L24.3,10.7"),
    waitingGlyph=G("M5,15 H14 M8,11 L14,15 8,19 M26,15 H35 M32,11 L26,15 32,19 M18,12.4 H22 M18,17.6 H22"),
    videoGlyph=G("M7.5,9.4 H20.2 C21.6,9.4 22.5,10.4 22.5,11.8 V18.2 C22.5,19.6 21.6,20.6 20.2,20.6 H7.5 C6,20.6 5.2,19.6 5.2,18.2 V11.8 C5.2,10.4 6,9.4 7.5,9.4 Z M22.5,13.4 L28.3,10.6 V19.4 L22.5,16.6"),
    saveGlyph=G("M32,5.5 V17.6 M27.2,12.8 L32,17.6 36.8,12.8 M21.5,16.8 V21 Q21.5,23.5 24,23.5 H40 Q42.5,23.5 42.5,21 V16.8"),
    noticeGlyph=G("M13.5,5.5 H23 L27.5,10 V23 Q27.5,24.5 26,24.5 H13.5 Q12,24.5 12,23 V7 Q12,5.5 13.5,5.5 Z M23,5.8 V10 H27.2 M16,14 H23.7 M16,18.3 H22.7");
   static readonly Dictionary<string,Brush> customInks=new Dictionary<string,Brush>(StringComparer.OrdinalIgnoreCase);
   static readonly Dictionary<string,Pen> customProgress=new Dictionary<string,Pen>(StringComparer.OrdinalIgnoreCase);
   static Brush Accent(string color,Brush fallback){
    if(String.IsNullOrWhiteSpace(color))return fallback;
    Brush b;if(customInks.TryGetValue(color,out b))return b;
    try{b=Ink(color);}catch(FormatException){return fallback;}catch(ArgumentException){return fallback;}
    // Bounded palette: state colors are fixed; never accumulate unbounded keys.
    if(customInks.Count<16)customInks[color]=b;return b;
   }
   static Pen ArcPen(string color,Brush b){
    Pen p;if(!String.IsNullOrEmpty(color)&&customProgress.TryGetValue(color,out p))return p;
    p=Stroke(b,2.1);if(!String.IsNullOrEmpty(color)&&customProgress.Count<16)customProgress[color]=p;return p;
   }
   static double U(double x){return Double.IsNaN(x)||Double.IsInfinity(x)?0:Math.Max(0,Math.Min(1,x));}
   static double E(double x){x=U(x);return x*x*(3-2*x);}
   static double Mix(double a,double b,double t){return a+(b-a)*t;}
   static Point At(Point o,Vector a,Vector b,double x,double y){return o+a*x+b*y;}
   // Curvature-continuous two-cubic corner. Tangents join the straight edges
   // and each other; no polyline, thick outline or scaling a corner bitmap.
   static void Turn(StreamGeometryContext c,Point o,Vector a,Vector b,double m){
    double d=Math.Min(.158,(1-m)*.67),reach=.55*m;
    c.BezierTo(At(o,a,b,reach,0),At(o,a,b,m-d,1-m-d),At(o,a,b,m,1-m),true,false);
    c.BezierTo(At(o,a,b,m+d,1-m+d),At(o,a,b,1,1-reach),At(o,a,b,1,1),true,false);
   }
   static readonly double[][] Forms={
    new[]{1.0,1.0,1.0,1.0},new[]{1.0,1.0,1.0,1.0},
    new[]{.94,1.09,1.08,.96},new[]{1.06,.94,.96,1.04},
    new[]{1.08,.94,.98,1.07},new[]{1.06,.96,.98,1.06},
    new[]{.96,1.04,1.06,.98},new[]{.94,1.08,1.06,.97}
   };
   static readonly double[] PodForm={1.0,1.0,1.0,1.0};
   public static double[] Form(IslandActivity kind,bool satellite,bool danger){return satellite||danger?PodForm:Forms[(int)kind];}
   static Geometry Silhouette(double x,double y,double w,double h,double header,IslandActivity kind,bool pod,bool danger,double open,double impulse,double[] contour){
    double p=E(open),move=U(impulse);double baseHeight=header>65?header-21:header;
    if(baseHeight<=0||pod||danger)baseHeight=h;
    double r=Math.Min(h*.5,Math.Min(27,baseHeight*.50));
    double top=Mix(r,Math.Min(28,Math.Max(18,baseHeight*.51)),p);
    double bottom=Mix(r,Math.Min(28,Math.Max(21,h*.28)),p);
    if(pod){top=bottom=h*.5;p=0;}
    if(danger){top=bottom=Math.Min(23,h*.40);p=0;}
    // Leave the header readable; the real state chooses its material shoulder.
    // The transition impulse only slightly relaxes that shoulder as a new
    // activity arrives, while the central sheet reveals from its spring.
    if(contour==null||contour.Length<4)contour=Form(kind,pod,danger);
    double leftTop=Mix(contour[0],1,p),rightTop=Mix(contour[1],1,p),
      rightBottom=Mix(contour[2],1,p),leftBottom=Mix(contour[3],1,p);
    if(!pod&&!danger){leftTop+=.045*move;rightTop+=.027*move;rightBottom+=.018*move;leftBottom+=.026*move;}
    double tY=Math.Min(top,h*.48),bY=Math.Min(bottom,h*.48);
    if(pod||p<.001&&!danger){tY=Math.Min(top,h*.50);bY=Math.Min(bottom,h-tY);}
    double tl=Math.Min(w*.42,top*leftTop),tr=Math.Min(w*.42,top*rightTop),
     br=Math.Min(w*.42,bottom*rightBottom),bl=Math.Min(w*.42,bottom*leftBottom);
    double m=Mix(.710,.802,p); // capsule at rest, smooth squircle as the sheet opens
    var g=new StreamGeometry();using(var c=g.Open()){
     double rX=x+w,bYPos=y+h;
     c.BeginFigure(new Point(x+tl,y),true,true);c.LineTo(new Point(rX-tr,y),true,false);
     Turn(c,new Point(rX-tr,y),new Vector(tr,0),new Vector(0,tY),m);
     c.LineTo(new Point(rX,bYPos-bY),true,false);
     Turn(c,new Point(rX,bYPos-bY),new Vector(0,bY),new Vector(-br,0),m);
     c.LineTo(new Point(x+bl,bYPos),true,false);
     Turn(c,new Point(x+bl,bYPos),new Vector(-bl,0),new Vector(0,-bY),m);
     c.LineTo(new Point(x,y+tY),true,false);
     Turn(c,new Point(x,y+tY),new Vector(0,-tY),new Vector(tl,0),m);
    }g.Freeze();return g;
   }
   public static void Hull(DrawingContext dc,double w,double h,IslandActivity kind,bool satellite,bool danger,string accent,double open,double head,double impulse){Hull(dc,w,h,kind,satellite,danger,accent,open,head,impulse,Form(kind,satellite,danger));}
   public static void Hull(DrawingContext dc,double w,double h,IslandActivity kind,bool satellite,bool danger,string accent,double open,double head,double impulse,double[] contour){
    if(w<8||h<7)return;
    // Black optical surface floats on a nearly invisible lower edge. This
    // is a single uninterrupted physical silhouette; the lead's fluid neck
    // uses exactly #08090A to join it when an activity pod separates.
    dc.DrawGeometry(depth,null,Silhouette(.83,1.55,w-1.66,h-1.87,head,kind,satellite,danger,open,impulse,contour));
    dc.DrawGeometry(edge,null,Silhouette(.35,.25,w-.7,h-1.08,head,kind,satellite,danger,open,impulse,contour));
    var front=Silhouette(.93,.71,w-1.86,h-2.0,head,kind,satellite,danger,open,impulse,contour);
    dc.DrawGeometry(Body,null,front);
    // Extremely restrained reflection on the material rim, never a glowing
    // seam around status. The app remains neutral on both light/dark desktop.
    if(!satellite&&w>112){
     double inset=Math.Min(31,h*.48)+3;
     if(w>2*inset+14)dc.DrawLine(hair,new Point(inset,.84),new Point(w-inset,.84));
    }
    // A tiny pull affordance points to the actual reveal action. It disappears
    // before the control sheet is ready; nothing falsely signals interaction.
    if(!satellite&&!danger&&kind==IslandActivity.Idle&&w>136&&open<.99){
     double y=Math.Min(h-4,head>0?head:h)*.48,x=w-20;
     dc.PushOpacity(1-E(open));
     dc.DrawLine(grip,new Point(x-3.1,y-1.15),new Point(x,y+1.6));
     dc.DrawLine(grip,new Point(x,y+1.6),new Point(x+3.1,y-1.15));dc.Pop();
    }
   }
   // A screen boundary is a physical contact, not a crop. Each corner has
   // four stable regimes: free, incoming edge wet, outgoing edge wet and
   // both edges wet. Interpolate their actual Bezier control points; no
   // geometry replacement or boolean-mask jump as a corner is approached.
   struct WetCorner {
    public Point A,B,C,D,E,F,G;
    public WetCorner(Point a,Point b,Point c,Point d,Point e,Point f,Point g){A=a;B=b;C=c;D=d;E=e;F=f;G=g;}
   }
   static Point BlendPoint(Point a,Point b,double t){return new Point(Mix(a.X,b.X,t),Mix(a.Y,b.Y,t));}
   static WetCorner BlendCorner(WetCorner a,WetCorner b,double t){
    return new WetCorner(BlendPoint(a.A,b.A,t),BlendPoint(a.B,b.B,t),BlendPoint(a.C,b.C,t),
     BlendPoint(a.D,b.D,t),BlendPoint(a.E,b.E,t),BlendPoint(a.F,b.F,t),BlendPoint(a.G,b.G,t));
   }
   static Point ReversePoint(Point a){return new Point(1-a.Y,1-a.X);}
   static WetCorner ReverseCorner(WetCorner a){
    return new WetCorner(ReversePoint(a.G),ReversePoint(a.F),ReversePoint(a.E),ReversePoint(a.D),
     ReversePoint(a.C),ReversePoint(a.B),ReversePoint(a.A));
   }
   static WetCorner WetIncoming(double radius){
    // Full wetting takes the shoulder nearly to its physical corner, then
    // curls inward and out again into the unsupported face. Limit the
    // recessed neck in DIP, so nearby readable content never has to move.
    double bend=1-Math.Min(.34,6.2/Math.Max(1,radius));
    return new WetCorner(new Point(.984,0),new Point(1,0),new Point(bend,.10),
     new Point(bend,.43),new Point(bend,.76),new Point(1,.84),new Point(1,1));
   }
   static WetCorner WetTurn(Point origin,Vector a,Vector b,double m,double incoming,double outgoing){
    double d=Math.Min(.158,(1-m)*.67),reach=.55*m;
    var dry=new WetCorner(new Point(0,0),new Point(reach,0),new Point(m-d,1-m-d),
     new Point(m,1-m),new Point(m+d,1-m+d),new Point(1,1-reach),new Point(1,1));
    var attachedA=WetIncoming(a.Length);
    var attachedB=ReverseCorner(WetIncoming(b.Length));
    Point contact=new Point(1,0);var corner=new WetCorner(contact,contact,contact,contact,contact,contact,contact);
    var v=BlendCorner(BlendCorner(dry,attachedA,incoming),BlendCorner(attachedB,corner,incoming),outgoing);
    return new WetCorner(At(origin,a,b,v.A.X,v.A.Y),At(origin,a,b,v.B.X,v.B.Y),
     At(origin,a,b,v.C.X,v.C.Y),At(origin,a,b,v.D.X,v.D.Y),At(origin,a,b,v.E.X,v.E.Y),
     At(origin,a,b,v.F.X,v.F.Y),At(origin,a,b,v.G.X,v.G.Y));
   }
   static void WetPath(StreamGeometryContext c,WetCorner turn){
    c.LineTo(turn.A,true,false);
    c.BezierTo(turn.B,turn.C,turn.D,true,false);
    c.BezierTo(turn.E,turn.F,turn.G,true,false);
   }
   static Geometry WetSilhouette(double x,double y,double w,double h,double header,IslandActivity kind,bool pod,bool danger,double open,double impulse,double[] contour,double left,double topEdge,double right,double bottomEdge){
    double p=E(open),move=U(impulse);double baseHeight=header>65?header-21:header;
    if(baseHeight<=0||pod||danger)baseHeight=h;
    double r=Math.Min(h*.5,Math.Min(27,baseHeight*.50));
    double top=Mix(r,Math.Min(28,Math.Max(18,baseHeight*.51)),p);
    double bottom=Mix(r,Math.Min(28,Math.Max(21,h*.28)),p);
    if(pod){top=bottom=h*.5;p=0;}
    if(danger){top=bottom=Math.Min(23,h*.40);p=0;}
    if(contour==null||contour.Length<4)contour=Form(kind,pod,danger);
    double leftTop=Mix(contour[0],1,p),rightTop=Mix(contour[1],1,p),
      rightBottom=Mix(contour[2],1,p),leftBottom=Mix(contour[3],1,p);
    if(!pod&&!danger){leftTop+=.045*move;rightTop+=.027*move;rightBottom+=.018*move;leftBottom+=.026*move;}
    double tY=Math.Min(top,h*.48),bY=Math.Min(bottom,h*.48);
    if(pod||p<.001&&!danger){tY=Math.Min(top,h*.50);bY=Math.Min(bottom,h-tY);}
    double tl=Math.Min(w*.42,top*leftTop),tr=Math.Min(w*.42,top*rightTop),
     br=Math.Min(w*.42,bottom*rightBottom),bl=Math.Min(w*.42,bottom*leftBottom);
    double m=Mix(.710,.802,p),rX=x+w,bYPos=y+h;
    var ne=WetTurn(new Point(rX-tr,y),new Vector(tr,0),new Vector(0,tY),m,topEdge,right);
    var se=WetTurn(new Point(rX,bYPos-bY),new Vector(0,bY),new Vector(-br,0),m,right,bottomEdge);
    var sw=WetTurn(new Point(x+bl,bYPos),new Vector(-bl,0),new Vector(0,-bY),m,bottomEdge,left);
    var nw=WetTurn(new Point(x,y+tY),new Vector(0,-tY),new Vector(tl,0),m,left,topEdge);
    var g=new StreamGeometry();using(var c=g.Open()){
     c.BeginFigure(nw.G,true,true);WetPath(c,ne);WetPath(c,se);WetPath(c,sw);WetPath(c,nw);
    }g.Freeze();return g;
   }
   static Geometry WetLayer(double w,double h,double insetL,double insetT,double insetR,double insetB,
     IslandActivity kind,bool satellite,bool danger,double open,double head,double impulse,double[] contour,
     double left,double top,double right,double bottom){
    // On the contacted boundary every optical layer reaches exactly the
    // physical line: alpha cannot leave a hairline gap at screen pixel 0.
    double x=insetL*(1-left),y=insetT*(1-top),r=w-insetR*(1-right),b=h-insetB*(1-bottom);
    return WetSilhouette(x,y,r-x,b-y,head,kind,satellite,danger,open,impulse,contour,left,top,right,bottom);
   }
   public static void Hull(DrawingContext dc,double w,double h,IslandActivity kind,bool satellite,bool danger,string accent,double open,double head,double impulse,double[] contour,
     double edgeLeft,double edgeTop,double edgeRight,double edgeBottom){
    double left=E(edgeLeft),top=E(edgeTop),right=E(edgeRight),bottom=E(edgeBottom);
    // Without contact, preserve the original approved Fluid pixels exactly.
    if(left==0&&top==0&&right==0&&bottom==0){Hull(dc,w,h,kind,satellite,danger,accent,open,head,impulse,contour);return;}
    if(w<8||h<7)return;
    dc.DrawGeometry(depth,null,WetLayer(w,h,.83,1.55,.83,.32,kind,satellite,danger,open,head,impulse,contour,left,top,right,bottom));
    dc.DrawGeometry(edge,null,WetLayer(w,h,.35,.25,.35,.83,kind,satellite,danger,open,head,impulse,contour,left,top,right,bottom));
    dc.DrawGeometry(Body,null,WetLayer(w,h,.93,.71,.93,1.29,kind,satellite,danger,open,head,impulse,contour,left,top,right,bottom));
    // A wetted edge is flush, so remove its free-material catchlight smoothly.
    if(!satellite&&w>112&&top<1){
     double inset=Math.Min(31,h*.48)+3;
     if(w>2*inset+14){dc.PushOpacity(1-top);dc.DrawLine(hair,new Point(inset,.84),new Point(w-inset,.84));dc.Pop();}
    }
    if(!satellite&&!danger&&kind==IslandActivity.Idle&&w>136&&open<.99){
     double y=Math.Min(h-4,head>0?head:h)*.48,x=w-20;
     dc.PushOpacity(1-E(open));
     dc.DrawLine(grip,new Point(x-3.1,y-1.15),new Point(x,y+1.6));
     dc.DrawLine(grip,new Point(x,y+1.6),new Point(x+3.1,y-1.15));dc.Pop();
    }
   }

   static void Ring(DrawingContext d,Brush b,double x,double y,double radius,double weight){d.DrawEllipse(null,Stroke(b,weight),new Point(x,y),radius,radius);}
   static void Arc(DrawingContext d,double x,double y,double r,double phase,Pen p){
    double a=U(phase);if(a<.0005)return;
    if(a>.999){d.DrawEllipse(null,p,new Point(x,y),r,r);return;}
    double t=2*Math.PI*a-Math.PI*.5;
    var start=new Point(x,y-r);var end=new Point(x+r*Math.Cos(t),y+r*Math.Sin(t));
    var g=new StreamGeometry();using(var c=g.Open()){c.BeginFigure(start,false,false);c.ArcTo(end,new Size(r,r),0,a>.5,SweepDirection.Clockwise,true,false);}g.Freeze();d.DrawGeometry(null,p,g);
   }
   static void Pict(DrawingContext d,Geometry g,Pen p){d.DrawGeometry(null,p,g);}
   static void Dot(DrawingContext d,Brush b,double x,double y,double r){d.DrawEllipse(b,null,new Point(x,y),r,r);}
   static void Rounded(DrawingContext d,Brush b,double x,double y,double w,double h,double r){if(w>.001&&h>.001)d.DrawRoundedRectangle(b,null,new Rect(x,y,w,h),r,r);}
   public static void Mark(DrawingContext dc,IslandActivity kind,double phase,string accent){
    double p=U(phase);Brush actual=Accent(accent,nearWhite);
    switch(kind){
     case IslandActivity.Idle:
      // The app's actual established planet/orbit emblem, rebuilt using
      // native vectors at live-activity scale (no refreshing/status animation).
      Rounded(dc,appTile,8,3,24,24,6.5);
      dc.PushTransform(new RotateTransform(-40,20,16));dc.DrawEllipse(null,orbitLine,new Point(20,16),10,3.8);dc.Pop();
      dc.DrawEllipse(planet,null,new Point(20,15.9),6.6,7.45);
      Pict(dc,frontOrbit,orbitLine);dc.DrawGeometry(nearWhite,null,star);break;
     case IslandActivity.Connected:
      dc.PushTransform(new ScaleTransform(.76,.76,20,15));
      Pict(dc,connectedGlyph,green);dc.Pop();
      Dot(dc,lime,31.0,7.2,2.05);break;
     case IslandActivity.Joining:
      dc.PushTransform(new ScaleTransform(.78,.78,20,15));
      Pict(dc,waitingGlyph,orange);dc.Pop();break;
     case IslandActivity.Hop:
      // Remaining time is the real normalized countdown. It supplies both
      // the arc extent and the hand position; no ambient waveform/ticker.
      Ring(dc,track,20,15,11.45,2.1);Arc(dc,20,15,11.45,p,ArcPen(accent,actual));
      double t=(1-p)*Math.PI*2-Math.PI*.5;
      dc.DrawLine(white,new Point(20,15),new Point(20+6*Math.Cos(t),15+6*Math.Sin(t)));
      dc.DrawLine(muted,new Point(20,15),new Point(20,10.8));Dot(dc,nearWhite,20,15,1.35);
      break;
     case IslandActivity.Replay:
      // A real buffer meter beside an identifiable video glyph (no invented
      // movement, microphone waveform or file-write percentage).
      Pict(dc,videoGlyph,film);
      Dot(dc,rose,12.3,15.1,1.65);
      Rounded(dc,track,34,11.55,27,6.9,3.45);
      if(p>.0005)Rounded(dc,actual,34,11.55,27*p,6.9,Math.Min(3.45,13.5*p));
      break;
     case IslandActivity.Saving:
      Pict(dc,saveGlyph,white);
      // Saving means a real write, not a percent-complete estimate.
      Dot(dc,rose,47.3,8.5,2.1);
      break;
     case IslandActivity.Macro:
      int step=Math.Min(2,(int)(p*3));
      for(int i=0;i<3;i++){
       double x=6.9+10.0*i;
       Rounded(dc,i==step?actual:track,x,10.2,7.2,9.6,2.4);
       if(i==step)Dot(dc,Body,x+3.6,15,1.2);
      }
      break;
     default:
      Pict(dc,noticeGlyph,muted);Dot(dc,blue,28.7,7.2,2);break;
    }
   }
   public static Brush KeyBrush(string color,bool hot){
    Color c;try{c=C(color);}catch{c=Colors.DimGray;}
    // Primary actions retain the app's semantic palette, tuned to a quiet,
    // high-contrast Apple-like surface. Secondary controls are neutral only.
    if(c.G>125&&c.G>c.R+8)return Ink(hot?"#B1F7E5":"#87E1CA");
    if(c.R>170&&c.G>100&&c.B<145)return Ink(hot?"#FFD18A":"#FFB953");
    if(c.R>c.G+8&&c.R>c.B+3)return Ink(hot?"#492A30":"#352226");
    return Ink(hot?"#343538":"#202124");
   }
   public static ControlTemplate KeyTemplate(){
    var root=new FrameworkElementFactory(typeof(Border));
    root.SetValue(Border.CornerRadiusProperty,new CornerRadius(14));
    root.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));
    root.SetValue(Border.BorderBrushProperty,new TemplateBindingExtension(Control.BorderBrushProperty));
    root.SetValue(Border.BorderThicknessProperty,new Thickness(.55));
    root.SetValue(Border.PaddingProperty,new Thickness(1));
    var content=new FrameworkElementFactory(typeof(ContentPresenter));
    content.SetValue(ContentPresenter.HorizontalAlignmentProperty,HorizontalAlignment.Center);
    content.SetValue(ContentPresenter.VerticalAlignmentProperty,VerticalAlignment.Center);
    root.AppendChild(content);return new ControlTemplate(typeof(Button)){VisualTree=root};
   }
  }
 }
}

