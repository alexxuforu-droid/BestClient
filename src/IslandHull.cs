using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Hopline {
 public sealed partial class Shell {
  // A resolution-independent projected metal shell. Outer and inset contours are
  // separate polygons; their connecting faces carry distinct incident lighting.
  // No bitmap backdrop, video, depth effect or extra compositor surface.
  sealed class IslandHull : FrameworkElement {
   static Brush Matte=Metal("#1D2933","#111A23","#0E141C",.37);
   static Brush Deck=Metal("#111720","#0A1118","#161F28",.68);
   static Brush Shadow=B("#06090F");
   static Brush Outer=B("#121921");
   static Brush[] Bevel={
    Metal("#687682","#333E49","#536675",.24),B("#3C4B56"),
    Metal("#43525D","#27333E","#121A22",.53),B("#1B2530"),
    B("#0D131A"), B("#151D29"),
    Metal("#4A5964","#29353D","#17202A",.65), B("#465661")
   };
   static Pen Outline=Stroke("#35404B",.7),Inner=Stroke("#070D14",.8);
   static Pen Specular=Stroke("#71818D",.75);
   static Pen LowerLine=Stroke("#2D3B46",.6);
   static Pen GripLight=Stroke("#91A2AB",1);
   static Pen GripShade=Stroke("#374652",.6);
   static readonly double[][] Profiles={
    new[]{16d,16d,9d,9d},    // quiet dock: low, machined shoulders
    new[]{11d,24d,8d,16d},   // connected: forward swept nose
    new[]{21d,10d,17d,8d},   // joining: alignment wedge
    new[]{18d,18d,18d,18d},  // timer: symmetric octagonal instrument
    new[]{7d,15d,4d,8d},     // replay: stepped recorder, squared foot
    new[]{7d,15d,4d,8d},     // saving: same instrument
    new[]{8d,8d,12d,12d},    // macro: keyboard module
    new[]{6d,22d,15d,5d}     // notice: asymmetric ticket
   };
   static readonly double[] SatelliteProfile={9d,9d,9d,9d},WarningProfile={15d,15d,10d,10d};
   static Point[] Corners(double x,double y,double w,double h,double[] profile) {
    double tl=Math.Min(Math.Min(w*.23,h*.44),profile[0]),tr=Math.Min(Math.Min(w*.23,h*.44),profile[1]);
    double br=Math.Min(Math.Min(w*.23,h*.44),profile[2]),bl=Math.Min(Math.Min(w*.23,h*.44),profile[3]);
    return new[]{new Point(x+tl,y),new Point(x+w-tr,y),new Point(x+w,y+tr),new Point(x+w,y+h-br),
     new Point(x+w-br,y+h),new Point(x+bl,y+h),new Point(x,y+h-bl),new Point(x,y+tl)};
   }
   static Geometry Face(params Point[] pts){
    var g=new StreamGeometry();using(var c=g.Open()){c.BeginFigure(pts[0],true,true);for(int i=1;i<pts.Length;i++)c.LineTo(pts[i],true,false);}g.Freeze();return g;
   }
   static Pen Stroke(string color,double width){var p=new Pen(B(color),width){StartLineCap=PenLineCap.Flat,EndLineCap=PenLineCap.Flat};p.Freeze();return p;}
   internal static Brush Metal(string a,string b,string c,double knee){
    var v=new LinearGradientBrush();v.StartPoint=new Point(.02,0);v.EndPoint=new Point(.07,1);
    v.GradientStops.Add(new GradientStop(B(a).Color,0));v.GradientStops.Add(new GradientStop(B(b).Color,knee));v.GradientStops.Add(new GradientStop(B(c).Color,1));v.Freeze();return v;
   }
   static Brush Ink(Color c,double a){var b=new SolidColorBrush(c){Opacity=a};b.Freeze();return b;}
   readonly bool satellite;
   string skinId="Machined";
   double[] liquidForm,liquidFrom,liquidGoal;double el,et,er,eb;
   public void Edge(double left,double top,double right,double bottom){if(Math.Abs(el-left)<.00025&&Math.Abs(et-top)<.00025&&Math.Abs(er-right)<.00025&&Math.Abs(eb-bottom)<.00025)return;el=left;et=top;er=right;eb=bottom;if(skinId=="Fluid")InvalidateVisual();}
   public void SetSkin(string id){if(skinId!=id){skinId=id;liquidForm=liquidFrom=liquidGoal=null;el=et=er=eb=0;InvalidateVisual();}}
   IslandActivity kind;bool danger;double revealed,header;
   string accentName;Brush luminous,dim;
   double[] oldForm=Profiles[0],newForm=Profiles[0],form=new[]{16d,16d,9d,9d};double morph=0;
   public IslandHull(bool pod=false){satellite=pod;IsHitTestVisible=false;}
   public void Update(IslandActivity k,bool warn,string accent,double open,double head,double remaining){
    var desired=satellite?SatelliteProfile:warn?WarningProfile:Profiles[(int)k];bool changed=false;
    if(newForm!=desired){oldForm=(double[])form.Clone();newForm=desired;changed=true;}
    if(accentName!=accent){accentName=accent;Color c=B(accent).Color;luminous=Ink(c,satellite?.66:.83);dim=Ink(c,.27);changed=true;}
    double amount=(!satellite&&!warn)?Math.Max(0,Math.Min(1,remaining)):0;
    if(skinId=="Fluid"){
     var goal=FluidStyle.Form(k,satellite,warn);
     if(liquidForm==null){liquidGoal=goal;liquidForm=(double[])goal.Clone();liquidFrom=(double[])goal.Clone();changed=true;}
     else if(!Object.ReferenceEquals(liquidGoal,goal)){liquidFrom=(double[])liquidForm.Clone();liquidGoal=goal;changed=true;}
     for(int i=0;i<4;i++){double f=liquidGoal[i]+(liquidFrom[i]-liquidGoal[i])*amount;if(Math.Abs(f-liquidForm[i])>.0001){liquidForm[i]=f;changed=true;}}
    }
    for(int i=0;i<4;i++){double f=newForm[i]+(oldForm[i]-newForm[i])*amount;if(Math.Abs(f-form[i])>.001){form[i]=f;changed=true;}}
    if(kind!=k||danger!=warn||Math.Abs(revealed-open)>.0005||header!=head){kind=k;danger=warn;revealed=open;header=head;changed=true;}
    if(skinId!="Machined"&&Math.Abs(morph-amount)>.0005)changed=true;
    morph=amount;
    if(changed)InvalidateVisual();
   }
   protected override void OnRender(DrawingContext dc){
    double w=ActualWidth,h=ActualHeight;
    if(w<12||h<8)return;
    if(skinId=="Fluid"){FluidStyle.Hull(dc,w,h,kind,satellite,danger,accentName??"#81B1B6",revealed,header,morph,liquidForm??FluidStyle.Form(kind,satellite,danger),el,et,er,eb);return;}
    if(skinId!="Machined"){RenderHullFor(skinId,dc,w,h,kind,satellite,danger,accentName??"#81B1B6",revealed,header,morph);return;}
    double d=satellite?1.9:2.6+.40*revealed;
    // The projected foot is lower on the screen. A bright upper slab is visibly
    // lifted off it, using the thickness of the side faces rather than a glow.
    var foot=Corners(.65,1.3,w-1.3,h-2,form);
    var top=Corners(.7,.5,w-1.4,h-3.1,form);
    var inner=Corners(.7+d,.5+d,w-1.4-2*d,h-3.1-2*d,form);
    var contour=Face(inner);
    dc.DrawGeometry(Shadow,null,Face(foot));
    dc.DrawGeometry(Outer,Outline,Face(top));
    for(int i=0;i<8;i++){int j=(i+1)&7;dc.DrawGeometry(Bevel[i],null,Face(top[i],top[j],inner[j],inner[i]));}
    dc.DrawGeometry(Matte,Inner,contour);
    // Specular rails are actual highlights along the bevel's edge, not colored stroke UI.
    if(top[1].X-top[0].X>7)dc.DrawLine(Specular,new Point(top[0].X+2,top[0].Y+.55),new Point(top[1].X-3,top[1].Y+.55));
    dc.PushClip(contour);
    if(!satellite&&revealed>.001&&h>header+5&&!danger){
     double y=Math.Max(4,header-1),bottom=h-5.8;
     if(bottom>y){
      // Project a separate shallow deck from its hinge: its lower edge starts
      // further from the eye, coming forward as the mechanism opens. The text
      // itself stays orthographic and perfectly upright/readable.
      double phi=(1-revealed)*.94;
      double z=(bottom-y)*Math.Sin(phi),f=340/(340+z);
      Func<double,double> px=x=>w*.5+(x-w*.5)*f;
      double footDepth=1.0+2.6*Math.Sin(phi);
      var lower=Face(new Point(7,y+6),new Point(13,y),new Point(w-13,y),new Point(w-7,y+6),new Point(px(w-7),bottom-4-footDepth),new Point(px(w-11),bottom-footDepth),new Point(px(11),bottom-footDepth),new Point(px(7),bottom-4-footDepth));
      var footFace=Face(new Point(px(11),bottom-footDepth),new Point(px(w-11),bottom-footDepth),new Point(px(w-11),bottom),new Point(px(11),bottom));
      dc.PushOpacity(Math.Min(1,revealed*1.35));dc.DrawGeometry(Shadow,null,footFace);dc.DrawGeometry(Deck,LowerLine,lower);dc.Pop();
     }
    }
    if(!satellite&&!danger&&kind==IslandActivity.Idle&&revealed<.999&&w>139){
    double cx=w-25,cy=h*.50;dc.PushOpacity(1-revealed);
    dc.DrawRoundedRectangle(Shadow,GripShade,new Rect(cx-9,cy-5.5,18,11),3,3);
    dc.DrawLine(GripLight,new Point(cx-3.5,cy-1),new Point(cx,cy+2));
    dc.DrawLine(GripLight,new Point(cx,cy+2),new Point(cx+3.5,cy-1));dc.Pop();
   }
   if(luminous!=null){
     // Color belongs to a recessed seam, giving the mark/metric priority.
     double x1=Math.Max(inner[0].X+3,10),x2=Math.Min(inner[1].X-6,x1+(satellite?18:kind==IslandActivity.Idle?16:kind==IslandActivity.Replay||kind==IslandActivity.Saving?42:kind==IslandActivity.Hop?34:27));
     if(x2>x1){dc.DrawRoundedRectangle(dim,null,new Rect(x1,3.8,x2-x1,1.7),.7,.7);dc.DrawRoundedRectangle(luminous,null,new Rect(x1,3.8,x2-x1,1),.4,.4);}
     double rx=inner[1].X-4;if(rx>x2+7)dc.DrawRectangle(dim,null,new Rect(rx-7,4,7,1));
     if(!satellite&&kind==IslandActivity.Replay&&h>=42){double bw=Math.Min(27,w*.10);dc.DrawRectangle(dim,null,new Rect(11,h-7,bw,1));}
    }
    dc.Pop();
   }
  }
  static Brush KeycapBrush(string color,bool hot){
   var c=B(color).Color;
   Func<double,double,Color> shade=(m,min)=>Color.FromRgb((byte)Math.Min(255,c.R*m+min),(byte)Math.Min(255,c.G*m+min),(byte)Math.Min(255,c.B*m+min));
   var g=new LinearGradientBrush();g.StartPoint=new Point(0,0);g.EndPoint=new Point(.08,1);
   g.GradientStops.Add(new GradientStop(shade(hot?1.12:1,hot?20:27),0));g.GradientStops.Add(new GradientStop(shade(hot?1.07:.96,hot?12:5),.22));g.GradientStops.Add(new GradientStop(shade(hot?.96:.63,hot?6:1),1));g.Freeze();return g;
  }
  static ControlTemplate IslandKeyStyle(){
   var root=new FrameworkElementFactory(typeof(Border));root.SetValue(Border.CornerRadiusProperty,new CornerRadius(6));root.SetValue(Border.BackgroundProperty,B("#0C1017"));root.SetValue(Border.BorderBrushProperty,new TemplateBindingExtension(Control.BorderBrushProperty));root.SetValue(Border.BorderThicknessProperty,new Thickness(1));root.SetValue(Border.PaddingProperty,new Thickness(1,1,1,2.4));
   var face=new FrameworkElementFactory(typeof(Border));face.SetValue(Border.CornerRadiusProperty,new CornerRadius(4.5));face.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));face.SetValue(Border.BorderBrushProperty,IslandHull.Metal("#64727C","#323E48","#171D25",.21));face.SetValue(Border.BorderThicknessProperty,new Thickness(.7,.85,.7,.5));
   var content=new FrameworkElementFactory(typeof(ContentPresenter));content.SetValue(ContentPresenter.HorizontalAlignmentProperty,HorizontalAlignment.Center);content.SetValue(ContentPresenter.VerticalAlignmentProperty,VerticalAlignment.Center);
   face.AppendChild(content);root.AppendChild(face);
   return new ControlTemplate(typeof(Button)){VisualTree=root};
  }
 }
}

