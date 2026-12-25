using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;

namespace Hopline {
 public sealed partial class Shell {
  // A sealed optical cell: two aspheric glass surfaces separated by an ink layer.
  // Native vectors, composited within this element; never samples the desktop.
  static class OrbitalStyle {
   static Color C(string value){return (Color)ColorConverter.ConvertFromString(value);}
   static Point P(double x,double y){return new Point(x,y);}
   static Brush S(string value){var b=new SolidColorBrush(C(value));b.Freeze();return b;}
   static Brush Ramp(double sx,double sy,double ex,double ey,string[] cs,double[] v){
    var b=new LinearGradientBrush{StartPoint=P(sx,sy),EndPoint=P(ex,ey),ColorInterpolationMode=ColorInterpolationMode.SRgbLinearInterpolation};
    for(int i=0;i<cs.Length;i++)b.GradientStops.Add(new GradientStop(C(cs[i]),v[i]));b.Freeze();return b;
   }
   static Brush Strip(string a,string b,string c,string d){return Ramp(.05,0,.12,1,new[]{a,b,c,d},new[]{0d,.26,.7,1});}
   static Brush Orb(string a,string b,string c,string d){
    var r=new RadialGradientBrush{GradientOrigin=P(.27,.18),Center=P(.47,.45),RadiusX=.66,RadiusY=.72};
    string[] cs={a,b,c,d};double[] ofs={0,.34,.74,1};for(int i=0;i<4;i++)r.GradientStops.Add(new GradientStop(C(cs[i]),ofs[i]));r.Freeze();return r;
   }
   static Pen PenOf(Brush b,double w){var p=new Pen(b,w){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};p.Freeze();return p;}
   static Color Mix(Color a,Color b,double t){return Color.FromRgb((byte)(a.R+(b.R-a.R)*t),(byte)(a.G+(b.G-a.G)*t),(byte)(a.B+(b.B-a.B)*t));}
   static Brush Tint(Color a,Color b,double t){var g=new SolidColorBrush(Mix(a,b,t));g.Freeze();return g;}
   static readonly Brush bodyEdge=Ramp(0,.1,.4,1,new[]{"#596068","#343C44","#181F26","#414950"},new[]{0d,.26,.65,1d}),
    backGlass=Strip("#394048","#212930","#0C1218","#222C34"),
    faceGlass=Ramp(.5,0,.5,1,new[]{"#26343D","#19252E","#111C24","#111B23","#1E2A32"},new[]{0d,.16,.46,.88,1d}),
    dangerGlass=Strip("#393231","#252627","#1D2225","#262A2E"),
    lowerGlass=Ramp(.5,0,.5,1,new[]{"#101A22","#19242B","#182229","#171F27"},new[]{0d,.20,.74,1d}),
    lensPool=Orb("#395264","#334956","#00243847","#00243847"),
    lensBase=Ramp(.20,0,.7,1,new[]{"#131C25","#1A2A35","#233640","#293942"},new[]{0d,.38,.77,1d}),
    lensBevel=Ramp(.12,0,.7,1,new[]{"#52636E","#263741","#19242D","#334854"},new[]{0d,.29,.69,1d}),
    lensGlass=Orb("#25404C","#1B2A34","#101B24","#111C24"),
    silver=Ramp(.05,0,.8,1,new[]{"#DEE5E7","#9DAEB6","#47545C","#9BAFB8","#C0C7CA"},new[]{0d,.26,.51,.76,1}),
    smoke=S("#142029"),well=S("#0C141B"),white=S("#E0ECF0"),ice=S("#A3B4BB"),frost=S("#91A8B5"),
    pearl=Orb("#F7FAF6","#B8D3D7","#567782","#294754"),
    deep=Orb("#BBD1D4","#7A9CA8","#34505A","#17282F"),
    cloud=Orb("#EDF0F1","#B1BEC7","#576974","#30414B"),
    seal=Strip("#697B82","#303D45","#1F2C34","#566872"),
    pane=Strip("#96B2BE","#4B6773","#263942","#607680"),
    cut=Strip("#D2E0E2","#829DA7","#586C76","#8DA6AF");
   static readonly Pen nightEdge=PenOf(S("#E0091017"),.7),gasket=PenOf(S("#3C495158"),.55),
    railReflex=PenOf(Ramp(0,0,1,.6,new[]{"#0092A6B1","#908D9DA5","#406F818C","#006A7C85"},new[]{0d,.22,.59,1d}),.82),
    footReflex=PenOf(Ramp(0,0,1,.4,new[]{"#005B737E","#806D8088","#306B7D86","#006A7B84"},new[]{0d,.64,.87,1d}),.86),
    seamShade=PenOf(S("#BE070C11"),.8),seamReflect=PenOf(S("#485F707C"),.6),
    rim=PenOf(silver,.75),rimSoft=PenOf(S("#6A8D9FA8"),.7),high=PenOf(white,1.05),soft=PenOf(ice,.77),cutline=PenOf(S("#344553"),.8),hard=PenOf(S("#172A34"),1.1);
   static readonly Dictionary<string,Geometry> shapes=new Dictionary<string,Geometry>();
   static Geometry G(string path){Geometry g;if(!shapes.TryGetValue(path,out g)){g=Geometry.Parse(path);g.Freeze();shapes.Add(path,g);}return g;}
   static void Path(DrawingContext d,Brush b,Pen p,string g){d.DrawGeometry(b,p,G(g));}
   static void Ell(DrawingContext d,Brush b,Pen p,double x,double y,double rx,double ry){d.DrawEllipse(b,p,P(x,y),rx,ry);}
   static void Line(DrawingContext d,Pen p,double x,double y,double xx,double yy){d.DrawLine(p,P(x,y),P(xx,yy));}
   static void RR(DrawingContext d,Brush b,Pen p,double x,double y,double w,double h,double rad){d.DrawRoundedRectangle(b,p,new Rect(x,y,w,h),rad,rad);}
   static Geometry Cell(double left,double top,double width,double height,double l,double r,double lb,double rb){
    double right=left+width,bottom=top+height,k=.55,limit=Math.Min(width*.36,height*.5);
    l=Math.Min(l,limit);r=Math.Min(r,limit);lb=Math.Min(lb,limit);rb=Math.Min(rb,limit);
    var g=new StreamGeometry();using(var q=g.Open()){
     q.BeginFigure(P(left+l,top),true,true);q.LineTo(P(right-r,top),true,false);
     q.BezierTo(P(right-r*(1-k),top),P(right,top+r*(1-k)),P(right,top+r),true,true);
     q.LineTo(P(right,bottom-rb),true,true);
     q.BezierTo(P(right,bottom-rb*(1-k)),P(right-rb*(1-k),bottom),P(right-rb,bottom),true,true);
     q.LineTo(P(left+lb,bottom),true,false);
     q.BezierTo(P(left+lb*(1-k),bottom),P(left,bottom-lb*(1-k)),P(left,bottom-lb),true,true);
     q.LineTo(P(left,top+l),true,true);
     q.BezierTo(P(left,top+l*(1-k)),P(left+l*(1-k),top),P(left+l,top),true,true);
    }g.Freeze();return g;
   }
   static Geometry Curve(Point a,Point b,Point c,Point z){var g=new StreamGeometry();using(var q=g.Open()){q.BeginFigure(a,false,false);q.BezierTo(b,c,z,true,true);}g.Freeze();return g;}
   public static void Hull(DrawingContext dc,double w,double h,IslandActivity kind,bool satellite,bool danger,string accent,double open,double head,double impulse){
    if(w<13||h<10)return;
    open=Math.Max(0,Math.Min(1,open));double l=satellite?15:kind==IslandActivity.Receipt?19:29,r=satellite?13:19;
    double lb=l+(14-l)*open,rb=r+(14-r)*open;
    if(danger){l=19;r=19;lb=19;rb=19;}
    var silhouette=Cell(.85,.55,w-1.7,h-1.3,l,r,lb,rb);
    var window=Cell(1.9,1.45,w-3.8,h-3.45,l-.9,r-1,Math.Max(1,lb-1),Math.Max(1,rb-1));
    dc.DrawGeometry(backGlass,nightEdge,silhouette);
    dc.DrawGeometry(bodyEdge,null,Cell(.85,.55,w-1.7,h-2.45,l,r,lb,rb));
    dc.DrawGeometry(danger?dangerGlass:faceGlass,null,window);
    dc.PushClip(window);
    if(!satellite&&!danger&&w>90){
     // The coated lens is seated under the indicator, not over the status text.
     // Its illumination is local to the aperture and fades continuously to smoke.
     double apertureWidth=(kind==IslandActivity.Replay||kind==IslandActivity.Saving)?96:71;
     double cap=Math.Min(52,Math.Min(h-2,Math.Max(22,head-2))); 
     dc.PushOpacity(.42+Math.Min(.13,Math.Max(0,impulse)*.11));
     dc.DrawRectangle(lensPool,null,new Rect(-10,1,apertureWidth+10,cap));dc.Pop();
     double cx=(kind==IslandActivity.Replay||kind==IslandActivity.Saving)?44.5:kind==IslandActivity.Connected?29.0:33.0;
     if(w<115)cx=w*.5;
     double cy=Math.Min(cap/2+1,26),rx=(kind==IslandActivity.Replay||kind==IslandActivity.Saving)?33:kind==IslandActivity.Connected?20:22.3;
     double ry=Math.Min(17.3,cy-3);if(ry>5){
      // Cutaway surface: a recessed elliptical optical window, not a second button.
      Ell(dc,lensBase,null,cx,cy,rx+.7,ry+.6);Ell(dc,lensBevel,null,cx,cy+.25,rx,ry);
      Ell(dc,lensGlass,null,cx+.35,cy+.55,rx-1.25,ry-1.3);
      dc.DrawGeometry(null,railReflex,Curve(P(cx-rx+1,cy+2.6),P(cx-rx+.4,cy-ry*.68),P(cx-rx*.36,cy-ry+1),P(cx,cy-ry+.75)));
     }
     // Thin, short reflection at the lower end where the clear lens meets its dark ferrule.
     double x=3.0,ym=cap*.77;
     dc.DrawGeometry(null,railReflex,Curve(P(x,cap*.31),P(x-1,ym),P(5,ym+4),P(13,cap-1)));
    }
    if(!satellite&&!danger&&open>.03&&h>head+12&&w>90){
     double y=Math.Max(7,head-1),bottom=h-2.3;
     if(bottom-y>8){
      // A single curved seam over the full-width lower optical pane; the
      // lower part is a continuation of the enclosure rather than another card.
      double k=3.0*(1-open),a=2,b=w-2;
      var panel=new StreamGeometry();using(var q=panel.Open()){
       q.BeginFigure(P(a,y+k),true,true);
       q.BezierTo(P(w*.31,y),P(w*.69,y),P(b,y+k),true,true);
       q.LineTo(P(b,bottom+1),true,false);q.LineTo(P(a,bottom+1),true,false);
      }panel.Freeze();
      dc.PushOpacity(Math.Min(1,open*1.35));
      dc.DrawGeometry(lowerGlass,null,panel);
      dc.DrawGeometry(null,seamShade,Curve(P(a,y+k),P(w*.31,y),P(w*.69,y),P(b,y+k)));
      dc.DrawGeometry(null,seamReflect,Curve(P(a,y+k+1),P(w*.31,y+1),P(w*.69,y+1),P(b,y+k+1)));
      dc.Pop();
     }
    }
    dc.Pop();
    // A restrained light source, visible solely on two segments of the real shell.
    // Avoid continuous chrome piping and the diagonal sheen that competes with text.
    if(w>48){
     dc.PushClip(silhouette);dc.DrawGeometry(null,railReflex,Curve(P(3,Math.Min(h*.36,12)),P(7,1.8),P(24,1.0),P(Math.Min(w*.70,110),1.2)));
     dc.DrawGeometry(null,footReflex,Curve(P(w*.50,h-1.8),P(w*.77,h-1.25),P(w-6,h-1.1),P(w-2.2,h-Math.Min(h*.29,9))));dc.Pop();
    }
    if(!danger&&!satellite&&kind==IslandActivity.Idle&&open<.96&&w>134){
     // A cutout handle, not a gratuitous floating circle.
     double x=w-21,y=Math.Max(9,Math.Min(h/2,24));dc.PushOpacity(1-open);
     dc.DrawRoundedRectangle(smoke,gasket,new Rect(x-7.5,y-6,15,12),6,6);
     Line(dc,soft,x-3.1,y-1.1,x,y+2.1);Line(dc,soft,x,y+2.1,x+3.1,y-1.1);
     dc.Pop();
    }
   }
   sealed class Cast { public string Key;public DrawingGroup Plate;public Pen Accent,Trace;public Brush Jewel,Lit; }
   static readonly Cast[] cast=new Cast[8];
   static Cast Make(IslandActivity k,string key){
    int i=(int)k;var a=cast[i];
    if(a!=null&&a.Key==key)return a;
    Color requested;
    try{requested=(Color)ColorConverter.ConvertFromString(key);}catch(Exception){requested=Color.FromRgb(139,206,214);}
    a=new Cast{Key=key,Jewel=Tint(requested,Color.FromRgb(101,137,156),.40),Lit=Tint(requested,Colors.White,.65)};
    a.Accent=PenOf(a.Lit,1.3);a.Trace=PenOf(a.Jewel,1.65);
    var f=new DrawingGroup();using(var d=f.Open()){
     switch(k){
      case IslandActivity.Connected:
       // Two opposite focal surfaces forming a joined image.
       Path(d,null,rimSoft,"M4,18 C5,10 18,2 29,4 C34,5 36,8 34,12");
       Ell(d,deep,rimSoft,26,10.9,6.2,6.2);Ell(d,pearl,rimSoft,15.2,18.1,8.35,8.35);
       Path(d,null,rim,"M6,21 C9,26.5 22,26 32.8,15.5");Path(d,null,high,"M10.2,15 C11.2,12.6 12,12.1 14.2,11.65");
       Line(d,a.Accent,20.2,14.4,22,12.8);break;
      case IslandActivity.Joining:
       // Two milled lens elements on one optical axis, with light between them.
       Path(d,deep,rim,"M9,5.4 C18,5.5 19.8,22 12.7,25.9 C13.3,17.4 12,10 9,5.4 Z");
       Path(d,pane,rimSoft,"M8.8,5.7 C4.5,8.2 6.3,25.7 12.5,26.0 C14.0,20.1 12.8,10.2 8.8,5.7 Z");
       Path(d,cloud,rim,"M26.6,4.0 C34,6.1 35.1,20.3 29.7,23.3 C30.3,15.6 28.7,8.9 26.6,4.0 Z");
       Path(d,deep,rimSoft,"M26.5,4.2 C21.4,8 23.2,23.1 29.7,23.2 C30.5,17.2 29.1,8.0 26.5,4.2 Z");
       Path(d,null,a.Accent,"M5,18.1 L25.8,12.5 L36,11.6");
       Ell(d,a.Lit,null,19.1,14.3,1.5,1.5);break;
      case IslandActivity.Hop:
       Ell(d,backGlass,rimSoft,19.8,16,12,11.9);Ell(d,cut,null,19.5,14.5,11.9,11.55);
       Ell(d,deep,null,19.3,14.35,10.55,10.35);Ell(d,well,rimSoft,19.3,14.4,7.85,7.65);
       for(int n=0;n<12;n++){double r=n*Math.PI/6;double sn=Math.Sin(r),cs=Math.Cos(r);bool major=n%3==0;Line(d,major?high:soft,19.3+sn*(major?8.15:8.78),14.45-cs*(major?8.1:8.7),19.3+sn*9.65,14.45-cs*9.5);}
       Path(d,null,rim,"M4.6,18.6 C2.2,23.5 8.7,27.7 16.2,27.3");break;
      case IslandActivity.Replay:case IslandActivity.Saving:
       // Physical two-lens film gate, with three exposed contact cells.
       Path(d,backGlass,rimSoft,"M5,9.3 L49.2,3.8 Q53.4,3.3 54.4,6.7 L58.3,19.2 Q58.8,21.4 55,22.0 L13.3,27.1 Q9.2,27.3 8.4,24.4 L4.5,12.3 Q3.8,10.4 5,9.3Z");
       Path(d,seal,rim,"M4.8,7.8 L48.8,2.4 Q52.3,1.8 53.1,4.3 L57.1,17.9 Q57.9,19.8 54.3,20.4 L12.4,25.5 Q9.4,26.0 8.4,23.1 L4,10.1 Q3.4,8.5 4.8,7.8Z");
       Path(d,well,null,"M7,9.4 L50.5,4.3 L54.2,17.8 L11.1,23Z");
       for(int n=0;n<3;n++){d.PushTransform(new TranslateTransform(n*13.4,-n*1.65));
        Path(d,n==0?deep:n==1?pane:cloud,cutline,"M8.35,10.35 L20.2,8.95 L23.1,19.5 L11.2,20.95 Z");
        Path(d,null,soft,"M9.3,11.1 L17.35,10.1");
        Path(d,null,rimSoft,"M11.2,12.9 L14,12.5 M11.8,15.2 L17.3,14.5 M12.5,17.5 L16,17.02");
        d.Pop();}
       for(int n=0;n<7;n++){double x=8.5+n*6.4,y=8.25-n*.78;Line(d,soft,x,y,x+1.6,y-.20);Line(d,rimSoft,x+3.45,y+14.45,x+5.05,y+14.25);}
       if(k==IslandActivity.Saving){Ell(d,well,rim,53.2,20.5,7.4,7.35);Path(d,null,high,"M53.2,16.8 V23.2 M50.4,20.8 L53.2,23.65 L56,20.8");}
       break;
      case IslandActivity.Macro:
       // Three stacked lenticular switches: only the current physical step lights.
       Path(d,seal,rim,"M3.3,15.4 L22,4.4 Q23.1,3.8 24.7,4.3 L36,9.5 Q37.3,10.2 36.3,11.8 L18.4,24.5 Q17.2,25.4 15.9,24.8 L4.3,19.3 Q2.5,18.4 3.3,15.4Z");
       for(int n=0;n<3;n++){d.PushTransform(new TranslateTransform(n*6.55,-n*3.7));
        Path(d,deep,cutline,"M5.5,14.45 L11.5,10.65 L21.5,15.0 L15.5,19.3 L6,15.9Z");
        Path(d,pane,rimSoft,"M5.5,14 L11.4,10.4 L21.1,14.7 L15.4,18.75Z");d.Pop();}break;
      case IslandActivity.Receipt:
       Path(d,seal,rimSoft,"M7.1,8.7 L24.4,3.3 Q25.6,3 26.5,4.15 L33.7,14.8 L32.6,19.65 L15.65,26.5Z");
       Path(d,cloud,rim,"M5.7,8 L23.35,2.65 L32.95,15.1 L28.3,21 L15.0,25.4Z");
       Path(d,pane,rimSoft,"M25.2,17.7 L32.9,15.1 L28.3,21Z");
       Path(d,null,hard,"M11.2,10.6 L22.85,6.9 M13.7,13.9 L24.2,10.6 M16.1,17.2 L20.9,15.6");break;
      default:
       // Back and front half of a non-circular orbital band occlude the sphere correctly.
       Path(d,null,rimSoft,"M4.2,20 C1.8,15.65 11.6,7.15 23.1,5.3 C31.4,3.8 36.6,5.8 36.1,9.15");
       Ell(d,deep,rimSoft,20.8,15.0,10.8,10.8);
       Path(d,pearl,null,"M19.2,4.55 C14,7 13.4,14.8 17.3,19.7 C19.8,23.2 23.6,24.55 26.15,24.2 C17.2,29.3 9.6,22.7 9.95,15 C10,9.1 13.85,5.05 19.2,4.55Z");
       Path(d,null,high,"M12.15,11.75 C13.6,8.05 15.95,6.7 18.1,6.2");
       Path(d,silver,rimSoft,"M3.8,18.15 C5.8,23.75 22.65,19.25 31.7,12.45 C34.8,10.15 36.1,8.3 35.65,7.05 C39.15,10.6 33.25,17.15 22.65,21.2 C11.2,25.75 3.45,24.6 3.8,18.15Z");
       break;
     }
    }f.Freeze();a.Plate=f;cast[i]=a;return a;
   }
   public static void Mark(DrawingContext dc,IslandActivity kind,double phase,string accent){
    int k=(int)kind;if(k<0||k>=cast.Length)return;
    var a=Make(kind,String.IsNullOrEmpty(accent)?"#95CECD":accent);
    double p=Double.IsNaN(phase)?0:Math.Max(0,Math.Min(1,phase));dc.DrawDrawing(a.Plate);
    if(kind==IslandActivity.Hop){
     double rad=p*Math.PI*2-Math.PI/2,cs=Math.Cos(rad),sn=Math.Sin(rad);
     Line(dc,a.Accent,19.3-cs*1.8,14.4-sn*1.8,19.3+cs*6.4,14.4+sn*6.4);Ell(dc,a.Lit,null,19.3,14.4,1.35,1.35);
    }else if(kind==IslandActivity.Replay||kind==IslandActivity.Saving){
     // Moving scan cursor is driven only by the measured replay fill fraction.
     double x=11.2+40.4*p,y=21.5-4.9*p;
     Line(dc,a.Accent,x-2.67,y-10.05,x,y);Ell(dc,a.Lit,null,x,y,.95,.95);
    }else if(kind==IslandActivity.Macro){
     int n=Math.Min(2,(int)(p*3));dc.PushTransform(new TranslateTransform(n*6.55,-n*3.7));
     Path(dc,a.Jewel,null,"M7.1,14 L11.55,11.12 L19.55,14.8 L15.35,17.9Z");Path(dc,null,high,"M8.4,14.3 L11.5,12.3");dc.Pop();
    }
   }
   static ControlTemplate key;
   static readonly Brush keyEdge=Ramp(.2,0,.5,1,new[]{"#505D66","#202C34","#1C2630","#303C44"},new[]{0d,.25,.7,1d}),keyFocus=S("#D6E6EC"),keyHotEdge=S("#899EA8"),keyPressedEdge=S("#27343F");
   public static Brush KeyBrush(string color,bool hot){
    Color c;try{c=C(color);}catch(FormatException){c=Color.FromRgb(26,35,43);}
    bool amber=c.R>140&&c.G>75&&c.G<c.R*.87&&c.B<100,primary=c.G>139&&c.B>120&&c.R<c.G,red=c.R>c.G+12&&c.R>c.B+7;
    // Main controls use neutral smoked glass. Primary and warning labels supplied
    // by the shell use dark ink, so reserve lighter fills for those rare actions.
    Color a,b,z;
    if(amber||primary){a=Mix(c,Colors.White,hot?.24:.12);b=Mix(c,Colors.Black,hot?.01:.10);z=Mix(c,Colors.Black,hot?.10:.20);}
    else if(red){a=Mix(c,C("#3D3239"),hot?.78:.50);b=Mix(c,C("#242B31"),hot?.62:.35);z=Mix(c,C("#111922"),.50);}
    else{a=C(hot?"#3D4A53":"#303B44");b=C(hot?"#303C45":"#26323B");z=C(hot?"#26333C":"#202B34");}
    var g=new LinearGradientBrush{StartPoint=P(.5,0),EndPoint=P(.5,1)};
    g.GradientStops.Add(new GradientStop(a,0));g.GradientStops.Add(new GradientStop(b,.52));g.GradientStops.Add(new GradientStop(z,1));g.Freeze();return g;
   }
   public static ControlTemplate KeyTemplate(){
    if(key!=null)return key;
    var grid=new FrameworkElementFactory(typeof(Grid));
    var shadow=new FrameworkElementFactory(typeof(Border));
    shadow.SetValue(Border.CornerRadiusProperty,new CornerRadius(8));
    shadow.SetValue(Border.BackgroundProperty,well);
    shadow.SetValue(FrameworkElement.MarginProperty,new Thickness(.35,.8,.35,.2));grid.AppendChild(shadow);
    var edge=new FrameworkElementFactory(typeof(Border),"GlassEdge");
    edge.SetValue(UIElement.IsHitTestVisibleProperty,false);
    edge.SetValue(Border.CornerRadiusProperty,new CornerRadius(8));
    edge.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));
    edge.SetValue(Border.BorderBrushProperty,keyEdge);
    edge.SetValue(Border.BorderThicknessProperty,new Thickness(.8,.8,.8,.7));
    edge.SetValue(FrameworkElement.MarginProperty,new Thickness(.7,.5,.7,1.25));
    grid.AppendChild(edge);
    var cp=new FrameworkElementFactory(typeof(ContentPresenter));cp.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);cp.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);grid.AppendChild(cp);
    var t=new ControlTemplate(typeof(Button)){VisualTree=grid};
    var hover=new Trigger{Property=UIElement.IsMouseOverProperty,Value=true};hover.Setters.Add(new Setter(Border.BorderBrushProperty,keyHotEdge,"GlassEdge"));t.Triggers.Add(hover);
    var pressed=new Trigger{Property=Button.IsPressedProperty,Value=true};pressed.Setters.Add(new Setter(Border.BorderBrushProperty,keyPressedEdge,"GlassEdge"));pressed.Setters.Add(new Setter(FrameworkElement.MarginProperty,new Thickness(.85,1.45,.85,.55),"GlassEdge"));t.Triggers.Add(pressed);
    var focus=new Trigger{Property=UIElement.IsKeyboardFocusedProperty,Value=true};focus.Setters.Add(new Setter(Border.BorderBrushProperty,keyFocus,"GlassEdge"));focus.Setters.Add(new Setter(Border.BorderThicknessProperty,new Thickness(1.4),"GlassEdge"));t.Triggers.Add(focus);
    var disabled=new Trigger{Property=UIElement.IsEnabledProperty,Value=false};disabled.Setters.Add(new Setter(UIElement.OpacityProperty,.6,"GlassEdge"));t.Triggers.Add(disabled);
    key=t;return t;
   }
  }
 }
}



