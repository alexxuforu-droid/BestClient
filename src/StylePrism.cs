using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;

namespace Hopline {
 public sealed partial class Shell {
  // Thin-film optics: structural faces, interference colors, and actual state data.
  // All units are logical pixels. No effects, bitmap surfaces or continuously running clock.
  static class PrismStyle {
   static Color C(string s){return (Color)ColorConverter.ConvertFromString(s);}
   static SolidColorBrush S(string s){var b=new SolidColorBrush(C(s));b.Freeze();return b;}
   static Brush Film(double a, params string[] colors){
    var b=new LinearGradientBrush{StartPoint=new Point(0,.5-a*.48),EndPoint=new Point(1,.5+a*.48)};
    for(int i=0;i<colors.Length;i++)b.GradientStops.Add(new GradientStop(C(colors[i]),(double)i/(colors.Length-1)));
    b.Freeze();return b;
   }
   static Pen PenOf(Brush b,double n){var p=new Pen(b,n){StartLineCap=PenLineCap.Flat,EndLineCap=PenLineCap.Flat,LineJoin=PenLineJoin.Bevel};p.Freeze();return p;}
   // A shallow, smoked optical casting. One cool white studio strip illuminates
   // the upper and left cuts; only near-grazing faces show the dielectric tint.
   static Brush Vertical(params string[] colors){
    var b=new LinearGradientBrush{StartPoint=new Point(.42,0),EndPoint=new Point(.42,1)};
    for(int i=0;i<colors.Length;i++)b.GradientStops.Add(new GradientStop(C(colors[i]),(double)i/(colors.Length-1)));
    b.Freeze();return b;
   }
   static readonly Brush graphite=Vertical("#242F39","#18212B","#141C26","#18202A"),
    lower=Vertical("#1C2732","#151E29","#18212C"),
    back=Vertical("#202D35","#131A22","#0C1218"),
    foil=Film(.95,"#B2D2DE","#62838B","#3D545E"),
    lowFoil=Vertical("#536771","#273944","#313F4B"),
    faceA=Film(.85,"#F7FFFF","#D2E5E9","#9CBCC6"),
    faceB=Film(.64,"#76939F","#526B79","#344853"),
    faceC=Film(.76,"#BACDD2","#A1ACBE","#8886A5"),
    glint=Film(.8,"#D4ECEF","#ABC4CF","#66838F"),
    polish=Film(.8,"#395962","#31434D","#182C37"),
    topFace=Film(-.13,"#9DBAC1","#42555F","#343E4D"),
    underside=Vertical("#BC506778","#E1313C4B","#D71C2634"),
    shoulder=Vertical("#BDD9DB","#7396AA","#516475","#5C526C","#38404F"),
    lens=Film(.9,"#8C597480","#75465D6B","#8B2D3C4B","#40263142"),
    filter=Film(.85,"#305E7181","#426A858F","#004C6472"),
    shadow=S("#A6091119"),channel=S("#0E1820"),softFace=S("#57536F7B"),
    muted=S("#B5B8C8D1"),light=S("#DAECF0F6"),softInk=S("#AB293D4A"),deepInk=S("#FF263842"),
    ghostOutline=S("#665A727C"),opticBed=Vertical("#354953","#22333E","#121C24"),
    opticMount=Vertical("#374D58","#24343F","#17232B");
   static readonly Pen seam=PenOf(glint,.8),lowSeam=PenOf(lowFoil,.75),sheen=PenOf(light,.9),wire=PenOf(ghostOutline,.7),
    cast=PenOf(shadow,1.25),hair=PenOf(muted,.68),eng=PenOf(softInk,.9),darkEng=PenOf(deepInk,.95),
    dotLine=PenOf(softFace,.65);
   class Ink {
    public Brush Core,Light,Muted;public Pen Edge,Hot;
    public Ink(string token){Color c;try{c=C(token);}catch{c=C("#B5D9DB");}
     Core=ColorBrush(c);Light=ColorBrush(Color.FromRgb((byte)(c.R*.44+255*.56),(byte)(c.G*.44+255*.56),(byte)(c.B*.44+255*.56)));
     Muted=ColorBrush(Color.FromArgb(95,c.R,c.G,c.B));Edge=PenOf(Core,1.25);Hot=PenOf(Light,1.45);
    }
    static Brush ColorBrush(Color c){var b=new SolidColorBrush(c);b.Freeze();return b;}
   }
   static readonly Dictionary<string,Ink> inks=new Dictionary<string,Ink>();
   static Ink GetInk(string token){token=String.IsNullOrEmpty(token)?"#A1DAD7":token;Ink i;if(inks.TryGetValue(token,out i))return i;if(inks.Count>=24)inks.Clear();i=new Ink(token);inks[token]=i;return i;}
   static Geometry W(params double[] p){
    var g=new StreamGeometry();using(var q=g.Open()){q.BeginFigure(new Point(p[0],p[1]),true,true);for(int i=2;i<p.Length;i+=2)q.LineTo(new Point(p[i],p[i+1]),true,false);}g.Freeze();return g;
   }
   static void P(DrawingContext d,Brush b,Pen stroke,params double[] xy){d.DrawGeometry(b,stroke,W(xy));}
   static void L(DrawingContext d,Pen p,double a,double b,double x,double y){d.DrawLine(p,new Point(a,b),new Point(x,y));}
   static void Spot(DrawingContext d,Brush b,double x,double y,double r){d.DrawEllipse(b,null,new Point(x,y),r,r);}
   static double Unit(double p){return Double.IsNaN(p)?0:Math.Min(1,Math.Max(0,p));}
   static Geometry OpticalContour(double radius,params double[] coords){
    int n=coords.Length/2;var pre=new Point[n];var post=new Point[n];var pts=new Point[n];
    for(int i=0;i<n;i++)pts[i]=new Point(coords[2*i],coords[2*i+1]);
    for(int i=0;i<n;i++){Point p=pts[i],a=pts[(i+n-1)%n],b=pts[(i+1)%n];
     Vector v=a-p,u=b-p;double vl=v.Length,ul=u.Length;
     double f=Math.Min(radius,.42*Math.Min(vl,ul));
     pre[i]=vl>0?p+v*(f/vl):p;post[i]=ul>0?p+u*(f/ul):p;
    }
    var g=new StreamGeometry();using(var q=g.Open()){q.BeginFigure(pre[0],true,true);
     for(int i=0;i<n;i++){if(i>0)q.LineTo(pre[i],true,false);q.QuadraticBezierTo(pts[i],post[i],true,false);}}
    g.Freeze();return g;
   }
   public static void Hull(DrawingContext dc,double w,double h,IslandActivity kind,bool satellite,bool danger,string accent,double open,double head,double impulse){
    if(w<12||h<8)return;
    open=Unit(open);impulse=Unit(impulse);Ink a=GetInk(danger?"#FFB84C":accent);
    bool mini=satellite||w<103||h<27;
    double k=Math.Min(Math.Min(w/67,h/35),1),depth=(mini?2.4:3.05)*k,top=1.15*k,baseY=h-depth-.8*k;
    double left=9.6*k,cut=8.5*k,right=w-1.6*k;
    // The top plane overhangs its rear casting by a small, measurable amount.
    // These are actual projected surface joins: no colored contour glow.
    double d=depth*.38;
    var foot=OpticalContour(3.9*k,1.0,top+9.5*k,left+d,top+depth,w-6*k,top+depth,right,w>12?top+5.1*k+depth:top,
     right,baseY+depth-5*k,w-cut+d,baseY+depth,left+d,baseY+depth,1.0+d,baseY+depth-5.8*k);
    dc.DrawGeometry(back,null,foot);
    dc.PushClip(foot);P(dc,underside,null,left,baseY-d,w-cut,baseY-d,right,baseY-5.3*k,right,baseY+depth-5*k,w-cut+d,baseY+depth,left+d,baseY+depth);
    P(dc,lowFoil,null,1.2,top+9.0*k,1.2+d,top+9.0*k+depth,1.2+d,baseY+depth-5.8*k,1.2,baseY-5.8*k);
    dc.Pop();var contour=OpticalContour(4.0*k,1.2,top+9*k,left,top,w-6.1*k,top,right,top+4.4*k,right,baseY-5.3*k,w-cut,baseY,left,baseY,1.2,baseY-5.8*k);
    dc.DrawGeometry(graphite,null,contour);
    // Mitered front-surface bevels meet precisely at the same vertices as the body.
    // Each sees a different amount of the white strip reflected through smoked glass.
    double lip=mini?1.25*k:1.55*k;dc.PushClip(contour);
    P(dc,topFace,null,1.2,top+9*k,left,top,w-6.1*k,top,w-6.1*k,top+lip,left+lip,top+lip,3.8*k,top+9*k);
    P(dc,shoulder,null,1.2,top+9*k,left,top,left+lip,top+lip,4.0*k,top+9.5*k,4.0*k,baseY-5.3*k,left+lip,baseY-lip,1.2,baseY-5.8*k);
    P(dc,polish,null,w-6.1*k,top,right,top+4.4*k,right,baseY-5.3*k,w-cut,baseY,w-cut-.35*k,baseY-lip,right-lip,baseY-5.4*k,right-lip,top+5.3*k,w-7.5*k,top+lip);
    P(dc,lowFoil,null,left,baseY,w-cut,baseY,w-cut-.35*k,baseY-lip,left+lip,baseY-lip);
    // Dielectric sheen is visible on the leading cut, not smeared along the readout.
    L(dc,sheen,1.9*k,top+9.0*k,left+.15*k,top+.35*k);
    L(dc,seam,left+.15*k,top+.25*k,Math.Min(w-8.0*k,left+Math.Min(w*.38,63)),top+.25*k);
    dc.Pop();if(w>75&&h>=27){
     dc.PushClip(contour);
     if(!satellite&&!danger){
      double hh=Math.Max(22,Math.Min(h-1.0,head>5?head:h));
      double opticWidth=Math.Min(w*.365,kind==IslandActivity.Replay||kind==IslandActivity.Saving?82:kind==IslandActivity.Idle?47:54);
      double topEnd=left+opticWidth*.83,botEnd=opticWidth-3.0;
      // The leading optical compartment is a single wedge running to its dark diagonal
      // occlusion. Its very narrow cast under the embedded glyph has matching edges.
      double low=Math.Min(baseY-2.2,hh-4.9);
      if(low>top+7){
       P(dc,lens,null,4.0,top+8.6,left+lip,top+lip,topEnd,top+lip,botEnd,low,10.5,low,4.0,low-4.1);
       P(dc,filter,null,4.0,top+8.6,left+lip,top+lip,topEnd*.59+2.6,top+lip,botEnd-3.4,low,botEnd-8.1,low);
       P(dc,back,null,topEnd,top+lip,topEnd+1.25,top+lip,botEnd+1.2,low,botEnd,low);
       // One restrained specular interruption, aligned to the physical joint.
       L(dc,wire,topEnd-.15,top+lip+.3,botEnd+.15,low-.8);
      }
     }
     if(!danger&&!satellite&&open>.03&&h>head+5&&head>4){
      // A hinged lower film rotates out of the parent surface, revealing a genuinely
      // separate projected edge below the live strip and then seating flush.
      double y=head+1,room=baseY-y-1.5;
      if(room>3){double seamY=y+.6*(1-open),footY=baseY-1.8;
       double projection=(1-open)*3.2;
       dc.PushOpacity(open);
       P(dc,back,null,6.1,y+1.1,w-10,y+1.1,w-5.9,footY-3.5,w-cut-1,footY+.5,11,footY+.5,5.7,footY-3);
       P(dc,lower,null,5.2,seamY+1.5,16,seamY,w-16,seamY,w-5.6,seamY+1.1,
        w-5.6-projection,footY-3.4,w-cut-1-projection,footY,11+projection,footY,6.4+projection,footY-3.1);
       L(dc,wire,16,seamY+.15,w-16,seamY+.15);
       dc.Pop();
      }
     }
     if(!danger&&!satellite&&kind==IslandActivity.Idle&&open<.99&&w>139){dc.PushOpacity(1-open);double x=w-24,cy=head>15?head*.5:h*.50;
      // Bent edge on a tiny fold tab, readable as a deliberate opening cue.
      P(dc,faceB,null,x-5.1,cy-1.5,x,cy+1.3,x,cy+3.8,x-5.9,cy+.2);
      P(dc,faceA,null,x,cy+1.3,x+5.1,cy-1.5,x+5.9,cy+.2,x,cy+3.8);dc.Pop();}
     dc.Pop();
    }
    // A real single-color indicator sits inside the front underside. No colored outline.
    if(danger||satellite){double x=left+3*k,y=baseY+depth*.46;
     if(w-x>12) L(dc,a.Hot,x,y,Math.Min(w-8,x+(danger?19:8)),y);
    }else if(kind!=IslandActivity.Idle&&w>80){
     double x=left+4*k,y=baseY+depth*.47;
     L(dc,a.Edge,x,y,x+8.0,y);
    }
   }

   // Each glyph is suspended over the optical floor by the same small, dark mount.
   static void Stage(DrawingContext d,double dx,double width){
    P(d,shadow,null,dx+2,24.3,dx+width*.57,18.3,dx+width,22.0,dx+width*.39,28.5);
    P(d,opticMount,null,dx+1.6,22.6,dx+width*.58,16.9,dx+width-1.6,20.2,dx+width*.37,26.2);
    P(d,back,null,dx+1.6,22.6,dx+width*.37,26.2,dx+width-1.6,20.2,dx+width-1.6,21.4,dx+width*.37,27.7,dx+1.6,23.8);
    L(d,wire,dx+1.6,22.6,dx+width*.37,26.2);L(d,seam,dx+width*.37,26.2,dx+width-1.6,20.2);
   }
   static void Jewel(DrawingContext d,double x,double y,double s,bool online,Ink a){
    d.PushTransform(new MatrixTransform(s,0,0,s,x,y));
    // A thick light guide with a six-sided section. Three visible faces share edge
    // coordinates; interior reflections follow the same projected optical path.
    P(d,shadow,null,1.8,15.2,11.3,-.4,23.2,7.3,16.1,22.0);
    P(d,faceB,null,0,13.3,10.7,-1.7,13.1,-.4,4.0,14.4,13.7,18.8,12.4,20.7);
    P(d,faceC,null,10.7,-1.7,13.1,-.4,25.1,6.6,20.3,8.0);
    P(d,opticBed,null,13.7,18.8,20.3,8.0,25.1,6.6,16.5,20.1,12.4,20.7);
    P(d,faceA,null,0,13.3,10.7,-1.7,20.3,8.0,13.7,18.8,4.0,14.4);
    // One mirrored inner facet and the displaced image of its edge behind the glass.
    P(d,faceB,null,5.1,12.0,12.5,.9,17.4,6.25,10.3,14.1);
    P(d,faceC,null,5.1,12.0,10.3,14.1,17.4,6.25,18.8,8.0,11.4,17.4);
    L(d,sheen,.26,13.0,10.7,-1.43);L(d,seam,10.7,-1.43,20.0,8.0);L(d,wire,20,8.0,13.7,18.6);
    // Tiny status transmission inside the guide instead of an ornamental light.
    if(online){P(d,a.Light,null,9.3,12.0,11.0,8.45,13.4,9.4,11.3,13.1);}
    d.Pop();
   }

   static void Blade(DrawingContext d,double x,double y,double z,Brush left,Brush right){
    P(d,left,null,x-3*z,y,x+.2*z,y-2.0*z,x+3.1*z,y-8.8*z,x+.4*z,y-8.2*z);
    P(d,right,null,x+.2*z,y-2.0*z,x+1.6*z,y+.2*z,x+4.4*z,y-6.5*z,x+3.1*z,y-8.8*z);
    L(d,seam,x+.2*z,y-2.0*z,x+3.1*z,y-8.8*z);
   }
   public static void Mark(DrawingContext d,IslandActivity kind,double phase,string accent){
    Ink a=GetInk(accent);phase=Unit(phase);
    switch(kind){
     case IslandActivity.Idle:
      Stage(d,1.1,35.6);Jewel(d,6.9,4.7,1.13,false,a);break;
     case IslandActivity.Connected:
      Stage(d,.8,37.4);Jewel(d,15.6,3,.84,true,a);Jewel(d,3.8,10.2,.71,true,a);
      L(d,a.Edge,6.4,23.4,13.6,24.9);Spot(d,a.Light,14,24.85,1);break;
     case IslandActivity.Joining:
      Stage(d,1,37.6);
      // Two individually folded portals viewed edge-on; the join glyph bridges them.
      P(d,faceB,null,13.5,22,17.5,23.5,29.3,6.4,26.9,3.7);
      P(d,faceC,null,9,7.3,12.2,5.1,26.9,3.7,24.5,6.4);P(d,faceA,null,9,7.3,11.5,6.9,5.8,17.8,3.8,19.4);
      P(d,faceB,null,22.2,22.2,25.9,23.7,36.0,9.3,34.2,6.9);
      P(d,faceC,null,18.3,9.8,20.5,7.9,34.2,6.9,32.9,9.1);
      L(d,a.Hot,4.9,17.8,18.3,14.6);
      P(d,a.Light,null,16.9,11.7,23.7,13.4,17.4,17.8,18.6,14.4);break;
     case IslandActivity.Hop:{
      // A folded fan of twelve time vanes. Only the remaining fraction varies.
      Stage(d,1.1,35.7);double cx=18.9,cy=17.8;
      for(int i=0;i<12;i++){
       double t0=(-181+i*15)*Math.PI/180,t1=t0+12*Math.PI/180;
       double r=14.75-1.4*Math.Cos(i*.45);bool lit=(i+.45)/12.0<=phase;
       double ax=cx+(r-4.9)*Math.Cos(t0),ay=cy+(r-4.9)*Math.Sin(t0)*.81;
       double bx=cx+r*Math.Cos(t0),by=cy+r*Math.Sin(t0)*.81;
       double ex=cx+r*Math.Cos(t1),ey=cy+r*Math.Sin(t1)*.81;
              double ix=cx+(r-4.9)*Math.Cos(t1),iy=cy+(r-4.9)*Math.Sin(t1)*.81;
       P(d,opticBed,null,ax,ay,ix,iy,ix+1.1,iy+1.5,ax+1.1,ay+1.5);
       P(d,lit?faceA:faceB,null,ax,ay,bx,by,ex,ey,ix,iy);
       if(lit)L(d,a.Edge,ax,ay,ix,iy);
      }
      double angle=(-181+180*phase)*Math.PI/180;double nx=cx+12.6*Math.Cos(angle),ny=cy+10.2*Math.Sin(angle);
      P(d,a.Light,null,cx-1.7,cy+.6,nx,ny,cx+1.2,cy+1.6);
      P(d,faceB,lowSeam,cx-3,cy+1,cx+1,cy-1.2,cx+4.5,cy+1.4,cx+.3,cy+3.3);
      L(d,sheen,4.5,19.6,9,20.6);break;}
     case IslandActivity.Replay:case IslandActivity.Saving:{
      // The footage is a miniature slotted film ribbon. Its lit length is buffer fill,
      // including while saving; it is deliberately not labelled as export completion.
      bool saving=kind==IslandActivity.Saving;Stage(d,1.4,60.9);
      for(int i=2;i>=0;i--){double x=4.5+i*2.7,y=7.1-i*2.0;
       P(d,i==0?faceC:i==1?faceB:opticBed,null,x,y+1.6,x+41,y-1.5,x+48,y+11.1,x+6.9,y+15); }
      P(d,channel,lowSeam,8.3,10.3,44.1,7.6,48.6,16.2,12.7,19.2);
      for(int i=0;i<7;i++){
       double x=11.2+4.75*i,y=11.35-.345*i,fill=Unit(phase*7-i);
       P(d,softFace,null,x,y,x+3.6,y-.27,x+6.0,y+4.95,x+2.4,y+5.23);
       if(fill>0)P(d, a.Core,null,x,y,x+3.6*fill,y-.27*fill,x+2.4+3.6*fill,y+5.23-.28*fill,x+2.4,y+5.23);
      }
      // Perforations make this read as film even at the 75% display setting.
      for(int i=0;i<6;i++) {double x=11+i*5.5,y=20.6-i*.41;L(d,darkEng,x,y,x+1.8,y-.13);}
      L(d,sheen,4.8,8.9,45.55,5.9); if(saving){P(d,a.Light,null,53,9.5,55.3,9,56.9,14.4,59.1,13.8,55.9,18.7,51.4,16.1,54.2,15.3);L(d,a.Edge,52.8,20,60.1,18.5);}
      else{Spot(d,a.Muted,55.5,13.9,3.25);Spot(d,a.Light,55.5,13.9,1.55);}break;}
     case IslandActivity.Macro:{
      Stage(d,1.2,36.6);int step=Math.Min(2,(int)(phase*3));
      for(int i=0;i<3;i++){double x=7.5+i*9.2,y=23.1-i*1.35;
       P(d,faceB,null,x-3,y,x+.2,y-2.0,x+5.5,y-.1,x+1.3,y+1.8);
       Blade(d,x,y-(i==step?2.3:0),i==step?1.64:1.04,i==step?faceA:faceC,i==step?a.Core:faceB);}
      break;}
     case IslandActivity.Receipt:
      Stage(d,.7,36.6);
      P(d,faceB,null,5.4,15.6,24.1,12.9,34.9,20.4,15.9,23.3);
      P(d,faceC,null,5.4,15.6,19.5,4.6,32.2,7.5,21.6,17.5);
      P(d,faceA,null,5.4,15.6,19.5,4.6,21.6,17.5);
      P(d,faceB,null,21.6,17.5,32.2,7.5,34.9,20.4);
      L(d,darkEng,17.2,12.1,18.9,13.0);L(d,darkEng,18.9,13,22.8,9.2);
      L(d,seam,6,15.4,19.5,4.9);break;
    }
   }
   public static Brush KeyBrush(string color,bool hot){
    Color c;try{c=C(color);}catch{c=C("#282E35");}
    double max=Math.Max(c.R,Math.Max(c.G,c.B));bool bright=max>145;
    // Tinted optical surface still derives from the semantic button ink (including the
    // live warning's amber/primary keys). Keep the existing foreground contrast.
    Func<double,double,Color> shade=(m,k)=>Color.FromRgb((byte)Math.Min(255.0,c.R*m+k),(byte)Math.Min(255.0,c.G*m+k),(byte)Math.Min(255.0,c.B*m+k));
    var g=new LinearGradientBrush{StartPoint=new Point(.22,0),EndPoint=new Point(.35,1)};
    g.GradientStops.Add(new GradientStop(shade(bright?1.03:1,bright?9:hot?27:18),0));
    g.GradientStops.Add(new GradientStop(shade(1,bright?3:hot?16:9),.24));
    g.GradientStops.Add(new GradientStop(shade(bright?.88:.81,hot?6:1),1));g.Freeze();return g;
   }
   public static ControlTemplate KeyTemplate(){
    var t=new ControlTemplate(typeof(Button));var g=new FrameworkElementFactory(typeof(Grid));
    g.SetValue(Panel.BackgroundProperty,Brushes.Transparent);
    var backPlate=new FrameworkElementFactory(typeof(Border),"FilmBack");
    backPlate.SetValue(Border.MarginProperty,new Thickness(1.0,2.4,.15,0));
    backPlate.SetValue(Border.CornerRadiusProperty,new CornerRadius(5,3.8,5.6,4));
    backPlate.SetValue(Border.BackgroundProperty,back);backPlate.SetValue(Border.BorderBrushProperty,S("#40525C"));
    backPlate.SetValue(Border.BorderThicknessProperty,new Thickness(.65));g.AppendChild(backPlate);
    var front=new FrameworkElementFactory(typeof(Border),"Film");
    front.SetValue(Border.MarginProperty,new Thickness(0,0,1.3,2.35));
    front.SetValue(Border.CornerRadiusProperty,new CornerRadius(5,3.7,5.5,4));
    front.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));
    front.SetValue(Border.BorderBrushProperty,Vertical("#83979D","#354852","#30404A"));
    front.SetValue(Border.BorderThicknessProperty,new Thickness(.65,.9,.65,.7));g.AppendChild(front);
    var ink=new FrameworkElementFactory(typeof(ContentPresenter),"Ink");
    ink.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);ink.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
    ink.SetValue(FrameworkElement.MarginProperty,new Thickness(0,0,1,1.7));g.AppendChild(ink);t.VisualTree=g;
    var hover=new Trigger{Property=UIElement.IsMouseOverProperty,Value=true};hover.Setters.Add(new Setter(Border.BorderBrushProperty,glint,"Film"));t.Triggers.Add(hover);
    var press=new Trigger{Property=Button.IsPressedProperty,Value=true};press.Setters.Add(new Setter(FrameworkElement.MarginProperty,new Thickness(.5,1.7,.8,.65),"Film"));press.Setters.Add(new Setter(FrameworkElement.MarginProperty,new Thickness(.5,1.7,0,0),"Ink"));t.Triggers.Add(press);
    var focus=new Trigger{Property=UIElement.IsKeyboardFocusWithinProperty,Value=true};focus.Setters.Add(new Setter(Border.BorderBrushProperty,light,"Film"));focus.Setters.Add(new Setter(Border.BorderThicknessProperty,new Thickness(1.4),"Film"));t.Triggers.Add(focus);
    return t;
   }

  }
 }
}
