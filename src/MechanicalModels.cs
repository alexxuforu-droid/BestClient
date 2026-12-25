using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Media3D;

namespace Hopline {
 public sealed partial class Shell {
  // A true retained watch movement. Every tooth, shaft, bridge and numbered barrel
  // is a mesh; the only flat artwork is typography actually printed on the barrels.
  sealed class MechanicalMovementView : Grid {
   readonly Viewport3D viewport;
   readonly OrthographicCamera camera;
   Model3DGroup scene;
   ModelVisual3D visual;
   IslandActivity lastKind;
   string metricShape=null;
   string lastMetric=null;
   double lastPhase=double.NaN;
   AxisAngleRotation3D gearA,gearB,gearC,latch;
   double baseA,baseB,baseC,gearRatioB,gearRatioC;
   double drive=0,previousDrive=double.NaN;
   bool motionEnabled=true;
   public bool MotionEnabled {get{return motionEnabled;}set{motionEnabled=value;if(!value)SnapMotions();}}
   sealed class MechanicalMotion {public AxisAngleRotation3D Axis;public double From,To,Elapsed,Seconds;}
   readonly Dictionary<AxisAngleRotation3D,MechanicalMotion> motions=new Dictionary<AxisAngleRotation3D,MechanicalMotion>();
   readonly List<AxisAngleRotation3D> completedMotions=new List<AxisAngleRotation3D>(16);
   public bool IsMoving {get{return motions.Count!=0;}}
   void SnapMotions(){foreach(var m in motions.Values)m.Axis.Angle=m.To;motions.Clear();}
   public void Step(double dt){
    if(dt<=0||Double.IsNaN(dt)||Double.IsInfinity(dt)||motions.Count==0)return;
    if(!motionEnabled){SnapMotions();return;}
    completedMotions.Clear();foreach(var m in motions.Values){
     m.Elapsed+=dt;double x=Math.Min(1,m.Elapsed/m.Seconds),ease=x*x*(3-2*x);
     m.Axis.Angle=m.From+(m.To-m.From)*ease;
     if(x>=1){m.Axis.Angle=m.To;completedMotions.Add(m.Axis);}
    }foreach(var axis in completedMotions)motions.Remove(axis);
   }
   public string DisplayedMetric {get;private set;}
   public AxisAngleRotation3D[] DrumRotations {get;private set;}
   public int[] DrumPositions {get;private set;}
   sealed class MechanicalPeer : FrameworkElementAutomationPeer {
    readonly MechanicalMovementView view;
    public MechanicalPeer(MechanicalMovementView owner):base(owner){view=owner;}
    protected override string GetNameCore(){return String.IsNullOrEmpty(view.DisplayedMetric)?"Session movement":view.DisplayedMetric;}
    protected override string GetClassNameCore(){return "MechanicalMovement";}
    protected override AutomationControlType GetAutomationControlTypeCore(){return AutomationControlType.Text;}
    protected override bool IsControlElementCore(){return true;}
    protected override bool IsContentElementCore(){return true;}
   }
   protected override AutomationPeer OnCreateAutomationPeer(){return new MechanicalPeer(this);}
   public double GearDriveAngle {get{return drive;}}
   public AxisAngleRotation3D PrimaryGear {get{return gearA;}}
   public AxisAngleRotation3D SecondaryGear {get{return gearB;}}
   public AxisAngleRotation3D TertiaryGear {get{return gearC;}}

   static readonly Material black=Metal("#151D20",.09,26);
   static readonly Material gunmetal=Metal("#27333A",.31,55),oiled=Metal("#111C22",.21,46);
   static readonly Material plate=Metal("#303C40",.25,43);
   static readonly Material edge=Metal("#56636A",.42,58);
   static readonly Material brass=Metal("#A88646",.38,52);
   static readonly Material gild=Metal("#DFC794",.50,65);
   static readonly Material bronze=Metal("#584221",.20,32);
   static readonly Material nickel=Metal("#A6B0B5",.49,66);
   static readonly Material bright=Metal("#D1D1C9",.40,40);
   static readonly Material steel=Metal("#777E7E",.34,48);
   static readonly Material blueSteel=Metal("#343F49",.44,42);
   static readonly Material ruby=Metal("#813A31",.44,55);
   static readonly Material enamel=Metal("#AD4F2C",.14,32);
   static readonly Material tape=Metal("#262925",.31,46);
   static readonly Material ivory=Metal("#ECE5CF",.14,32);
   static readonly Material brassFace=BrushedFace("#AA8B50",.38),nickelFace=BrushedFace("#ACB3B7",.46);
   static readonly Material digitMaterial=MakeNumberMaterial(10),sixDigitMaterial=MakeNumberMaterial(6);
   static readonly Dictionary<char,Material> GlyphMaterials=new Dictionary<char,Material>();

   public MechanicalMovementView(){
    Width=68; Height=50; ClipToBounds=true;
    IsHitTestVisible=false; Focusable=false; SnapsToDevicePixels=true;
    camera=new OrthographicCamera(new Point3D(0,0,180),new Vector3D(0,0,-1),new Vector3D(0,1,0),68){NearPlaneDistance=1,FarPlaneDistance=260};
    viewport=new Viewport3D{Camera=camera,ClipToBounds=true,IsHitTestVisible=false,Focusable=false};
    viewport.HorizontalAlignment=HorizontalAlignment.Stretch;viewport.VerticalAlignment=VerticalAlignment.Stretch;
    visual=new ModelVisual3D();
    viewport.Children.Add(visual);Children.Add(viewport);
    // Geometry is constructed in DIP-sized physical units; actual aspect ratio may change
    // during the island spring. Keep the whole mechanism inside its design envelope.
    SizeChanged+=delegate{FitCamera();};
    Update(IslandActivity.Idle,0,"");
   }
   void FitCamera(){
    if(ActualWidth<=0||ActualHeight<=0)return;
    camera.Width=Math.Max(Width,50*ActualWidth/ActualHeight);
   }
   static Color Col(string s){return (Color)ColorConverter.ConvertFromString(s);}
   static SolidColorBrush Ink(string s){var b=new SolidColorBrush(Col(s));b.Freeze();return b;}
   static Material Metal(string s,double sheen,double power){
    var d=new DiffuseMaterial(Ink(s));d.Freeze();
    Color c=Col(s);byte i=(byte)Math.Round(255*sheen);
    var spec=new SolidColorBrush(Color.FromRgb(i,i,i));spec.Freeze();
    var g=new MaterialGroup();g.Children.Add(d);g.Children.Add(new SpecularMaterial(spec,power));g.Freeze();return g;
   }
   static Material BrushedFace(string shade,double sheen){
    Color c=Col(shade);const int n=192;var pixels=new byte[n*n*4];int k=0;
    for(int y=0;y<n;y++)for(int x=0;x<n;x++){
     double px=(x+.5-n*.5)/(n*.5),py=(y+.5-n*.5)/(n*.5),r=Math.Sqrt(px*px+py*py),a=Math.Atan2(py,px);
     // A weak radial machining texture: material grain follows the real wheel.
     // Broad satin variation is bounded; incident light still comes from 3D.
     double detail=.965+.032*Math.Cos(2*a+.4)+.020*Math.Sin(r*72)+.012*Math.Sin(r*173+1.3);
     pixels[k++]=(byte)Math.Max(0,Math.Min(255,c.B*detail));pixels[k++]=(byte)Math.Max(0,Math.Min(255,c.G*detail));pixels[k++]=(byte)Math.Max(0,Math.Min(255,c.R*detail));pixels[k++]=255;
    }
    var texture=System.Windows.Media.Imaging.BitmapSource.Create(n,n,96,96,PixelFormats.Bgra32,null,pixels,n*4);texture.Freeze();
    var b=new ImageBrush(texture){Stretch=Stretch.Fill};b.Freeze();
    byte v=(byte)(sheen*255);var spec=new SolidColorBrush(Color.FromRgb(v,v,v));spec.Freeze();
    var g=new MaterialGroup();g.Children.Add(new DiffuseMaterial(b));g.Children.Add(new SpecularMaterial(spec,50));g.Freeze();return g;
   }
   sealed class MeshMaker {
    readonly MeshGeometry3D mesh=new MeshGeometry3D();
    static Vector3D Normal(Point3D a,Point3D b,Point3D c){
     var n=Vector3D.CrossProduct(b-a,c-a);if(n.LengthSquared<1e-14)return new Vector3D(0,0,1);n.Normalize();return n;
    }
    void V(Point3D p,Vector3D n,Point uv){mesh.Positions.Add(p);mesh.Normals.Add(n);mesh.TextureCoordinates.Add(uv);}
    public void Tri(Point3D a,Point3D b,Point3D c){
     var n=Normal(a,b,c);int i=mesh.Positions.Count;
     V(a,n,new Point());V(b,n,new Point());V(c,n,new Point());mesh.TriangleIndices.Add(i);mesh.TriangleIndices.Add(i+1);mesh.TriangleIndices.Add(i+2);
    }
    public void Quad(Point3D a,Point3D b,Point3D c,Point3D d){Tri(a,b,c);Tri(a,c,d);}
    public void QuadTex(Point3D a,Point3D b,Point3D c,Point3D d,Point u0,Point u1,Point u2,Point u3){
     var n=Normal(a,b,c);int i=mesh.Positions.Count;
     V(a,n,u0);V(b,n,u1);V(c,n,u2);V(d,n,u3);
     mesh.TriangleIndices.Add(i);mesh.TriangleIndices.Add(i+1);mesh.TriangleIndices.Add(i+2);
     mesh.TriangleIndices.Add(i);mesh.TriangleIndices.Add(i+2);mesh.TriangleIndices.Add(i+3);
    }
    public void QuadTexSmooth(Point3D a,Point3D b,Point3D c,Point3D d,Vector3D na,Vector3D nb,Vector3D nc,Vector3D nd,Point u0,Point u1,Point u2,Point u3){
     int i=mesh.Positions.Count;V(a,na,u0);V(b,nb,u1);V(c,nc,u2);V(d,nd,u3);
     mesh.TriangleIndices.Add(i);mesh.TriangleIndices.Add(i+1);mesh.TriangleIndices.Add(i+2);mesh.TriangleIndices.Add(i);mesh.TriangleIndices.Add(i+2);mesh.TriangleIndices.Add(i+3);
    }
    public void QuadSmooth(Point3D a,Point3D b,Point3D c,Point3D d,Vector3D na,Vector3D nb,Vector3D nc,Vector3D nd){
     int i=mesh.Positions.Count;
     V(a,na,new Point());V(b,nb,new Point());V(c,nc,new Point());V(d,nd,new Point());
     mesh.TriangleIndices.Add(i);mesh.TriangleIndices.Add(i+1);mesh.TriangleIndices.Add(i+2);
     mesh.TriangleIndices.Add(i);mesh.TriangleIndices.Add(i+2);mesh.TriangleIndices.Add(i+3);
    }
    public GeometryModel3D Model(Material m){
     mesh.Freeze();return new GeometryModel3D(mesh,m);
    }
   }
   static Point3D Pt(double x,double y,double z){return new Point3D(x,y,z);}
   static Point3D Pol(double r,double a,double z){return Pt(r*Math.Cos(a),r*Math.Sin(a),z);}
   static double Rad(double d){return d*Math.PI/180.0;}
   static double Degree(double radians){return radians*180.0/Math.PI;}
   static TranslateTransform3D Shift(double x,double y,double z){return new TranslateTransform3D(x,y,z);}
   static Model3DGroup AddGroup(Model3DGroup group,double x,double y,double z){
    var child=new Model3DGroup{Transform=Shift(x,y,z)};group.Children.Add(child);return child;
   }
   static Model3DGroup Axle(Model3DGroup parent,double x,double y,double z,out AxisAngleRotation3D angle){
    var center=AddGroup(parent,x,y,z);angle=new AxisAngleRotation3D(new Vector3D(0,0,1),0);
    var rotating=new Model3DGroup{Transform=new RotateTransform3D(angle)};center.Children.Add(rotating);return rotating;
   }
   static Point[] Chamfered(double w,double h,double r){
    double x=w*.5,y=h*.5;r=Math.Min(Math.Min(x,y),r);
    return new[]{new Point(-x+r,-y),new Point(x-r,-y),new Point(x,-y+r),new Point(x,y-r),new Point(x-r,y),new Point(-x+r,y),new Point(-x,y-r),new Point(-x,-y+r)};
   }
   static void Polygon(Model3DGroup group,Point[] pts,double z,double thickness,double shrink,Material top,Material side){
    int n=pts.Length;double mx=0,my=0;for(int i=0;i<n;i++){mx+=pts[i].X;my+=pts[i].Y;}mx/=n;my/=n;
    var surface=new MeshMaker();var flank=new MeshMaker();double b=Math.Min(.32,thickness*.42);
    var outer=new Point3D[n];var bottom=new Point3D[n];var upper=new Point3D[n];
    for(int i=0;i<n;i++){
     outer[i]=Pt(pts[i].X,pts[i].Y,z+thickness-b);bottom[i]=Pt(pts[i].X,pts[i].Y,z);
     upper[i]=Pt(mx+(pts[i].X-mx)*(1-shrink),my+(pts[i].Y-my)*(1-shrink),z+thickness);
    }
    for(int i=0;i<n;i++){int j=(i+1)%n;
     surface.Tri(Pt(mx,my,z+thickness),upper[i],upper[j]);flank.Quad(bottom[i],bottom[j],outer[j],outer[i]);flank.Quad(outer[i],outer[j],upper[j],upper[i]);
     // Underside is concealed by the movement's fixed backing plate.
    }
    group.Children.Add(surface.Model(top));group.Children.Add(flank.Model(side));
   }
   static void Block(Model3DGroup root,double x,double y,double z,double w,double h,double t,Material mat,Material bevel,double chamfer=.7){
    var p=AddGroup(root,x,y,z);Polygon(p,Chamfered(w,h,chamfer),0,t,Math.Min(.15,.55/Math.Min(w,h)),mat,bevel);
   }
   static void Beam(Model3DGroup root,double x1,double y1,double x2,double y2,double z,double width,double tipWidth,double thick,Material mat,Material sides){
    var v=new Vector(x2-x1,y2-y1);if(v.Length<.01)return;v.Normalize();var n=new Vector(-v.Y,v.X);
    Point a=new Point(x1,y1),b=new Point(x2,y2);
    Polygon(root,new[]{a-n*width*.5,b-n*tipWidth*.5,b+n*tipWidth*.5,a+n*width*.5},z,thick,.09,mat,sides);
   }
   static GeometryModel3D Turned(double[] radii,double[] levels,Material mat,int steps=44){
    var m=new MeshMaker();
    for(int k=0;k<radii.Length-1;k++){
     double r0=radii[k],r1=radii[k+1],z0=levels[k],z1=levels[k+1],dr=r1-r0,dz=z1-z0,len=Math.Sqrt(dr*dr+dz*dz);
     if(len<.0001||(Math.Abs(dz)<.0001&&dr>0))continue; // physically hidden underside
     for(int i=0;i<steps;i++){
      double a=i*Math.PI*2/steps,b=(i+1)*Math.PI*2/steps;
      var na=new Vector3D(dz*Math.Cos(a)/len,dz*Math.Sin(a)/len,-dr/len);
      var nb=new Vector3D(dz*Math.Cos(b)/len,dz*Math.Sin(b)/len,-dr/len);
      if(r0<.0001)m.Tri(Pol(0,a,z0),Pol(r1,b,z1),Pol(r1,a,z1));
      else if(r1<.0001)m.Tri(Pol(r0,a,z0),Pol(r0,b,z0),Pol(0,a,z1));
      else m.QuadSmooth(Pol(r0,a,z0),Pol(r0,b,z0),Pol(r1,b,z1),Pol(r1,a,z1),na,nb,nb,na);
     }
    }
    return m.Model(mat);
   }
   static void RoundPart(Model3DGroup root,double x,double y,double z,double radius,double height,Material material,int sides=40){
    sides=Math.Min(sides,Math.Max(9,(int)Math.Ceiling(radius*2.9)));
    double b=Math.Min(.31,Math.Min(height*.38,radius*.20));
    var part=Turned(new[]{0.0,radius-b,radius,radius,radius-b,0.0},new[]{0.0,0.0,b,height-b,height,height},material,sides);
    part.Transform=Shift(x,y,z);root.Children.Add(part);
   }
   static void Ring(Model3DGroup root,double x,double y,double z,double outer,double inner,double height,Material material,int steps=44){
    steps=Math.Min(steps,Math.Max(10,(int)Math.Ceiling(outer*2.95)));
    double b=Math.Min(.22,Math.Min((outer-inner)*.26,height*.3));
    var part=Turned(new[]{inner,outer-b,outer,outer,outer-b,inner+b,inner,inner},new[]{0.0,0.0,b,height-b,height,height,height-b,0.0},material,steps);
    part.Transform=Shift(x,y,z);root.Children.Add(part);
   }
   static void Screw(Model3DGroup g,double x,double y,double z,double radius){
    Ring(g,x,y,z,radius+0.38,Math.Max(.2,radius-.16),.32,black,24);
    RoundPart(g,x,y,z+.25,radius,.52,blueSteel,28);
    // Two actual planar raised halves over the dark recessed slot.
    var child=AddGroup(g,x,y,z+.72);
    for(int sign=-1;sign<=1;sign+=2){
     var pts=new List<Point>();double r=radius*.82;
     double a=Math.Asin(Math.Min(.70,.17/r));
     if(sign>0){for(int i=0;i<=7;i++){double f=a+(Math.PI-2*a)*i/7;pts.Add(new Point(Math.Cos(f)*r,Math.Sin(f)*r));}}
     else{for(int i=0;i<=7;i++){double f=Math.PI+a+(Math.PI-2*a)*i/7;pts.Add(new Point(Math.Cos(f)*r,Math.Sin(f)*r));}}
     Polygon(child,pts.ToArray(),0,.11,.015,steel,blueSteel);
    }
   }
   static void Bearing(Model3DGroup g,double x,double y,double z,double r){
    Ring(g,x,y,z,r,Math.Max(.4,r*.61),.65,gild,32);
    RoundPart(g,x,y,z+.12,r*.59,.37,ruby,28);
    RoundPart(g,x,y,z+.38,r*.20,.33,steel,20);
   }
   static void SpringRibbon(Model3DGroup g,double x,double y,double z,double low,double high,int turns,double width,Material mat){
    var b=new MeshMaker();int steps=turns*24;
    for(int i=0;i<steps;i++){
     double a0=2*Math.PI*turns*i/steps,a1=2*Math.PI*turns*(i+1)/steps;
     double r0=low+(high-low)*i/steps,r1=low+(high-low)*(i+1)/steps;
     Point3D p0=Pt(x+(r0-width*.5)*Math.Cos(a0),y+(r0-width*.5)*Math.Sin(a0),z);
     Point3D p1=Pt(x+(r0+width*.5)*Math.Cos(a0),y+(r0+width*.5)*Math.Sin(a0),z);
     Point3D p2=Pt(x+(r1+width*.5)*Math.Cos(a1),y+(r1+width*.5)*Math.Sin(a1),z);
     Point3D p3=Pt(x+(r1-width*.5)*Math.Cos(a1),y+(r1-width*.5)*Math.Sin(a1),z);
     b.Quad(p0,p1,p2,p3);
    }
    g.Children.Add(b.Model(mat));
   }
   struct PolarTooth {public double Angle,R;public PolarTooth(double a,double r){Angle=a;R=r;}}
   static double Involute(double r,double rb){if(r<=rb)return 0;double v=Math.Sqrt((r/rb)*(r/rb)-1);return v-Math.Atan(v);}
   static List<PolarTooth> Teeth(int count,double pitch){
    double module=2*pitch/count,rb=pitch*Math.Cos(Rad(20)),root=pitch-1.22*module,outer=pitch+module,tau=2*Math.PI/count;
    double flankBase=tau*.25+Involute(pitch,rb),rstart=Math.Max(root,rb);
    var pts=new List<PolarTooth>();
    for(int z=0;z<count;z++){
     double a=z*tau;pts.Add(new PolarTooth(a-tau*.50,root));pts.Add(new PolarTooth(a-flankBase-.025*tau,root));
     for(int j=0;j<=2;j++){double r=rstart+(outer-rstart)*j/2;pts.Add(new PolarTooth(a-flankBase+Involute(r,rb),r));}
     for(int j=2;j>=0;j--){double r=rstart+(outer-rstart)*j/2;pts.Add(new PolarTooth(a+flankBase-Involute(r,rb),r));}
     pts.Add(new PolarTooth(a+flankBase+.025*tau,root));
    }return pts;
   }
   static void Gear(Model3DGroup g,int count,double pitch,Material face,Material shoulder,Material flank,int spokes=5){
    var teeth=Teeth(count,pitch);double inner=pitch*.61;
    double bevel=Math.Min(.36,pitch*.044),zBack=-.93,zShoulder=.42,zTop=.94;
    var top=new MeshMaker();var side=new MeshMaker();var polished=new MeshMaker();
    for(int i=0;i<teeth.Count;i++){
     int j=(i+1)%teeth.Count;double a=teeth[i].Angle,b=teeth[j].Angle;
     double ra=teeth[i].R,rb=teeth[j].R;
     Point3D lowA=Pol(ra,a,zBack),lowB=Pol(rb,b,zBack),highA=Pol(ra,a,zShoulder),highB=Pol(rb,b,zShoulder);
     Point3D t1=Pol(ra-bevel,a,zTop),t2=Pol(rb-bevel,b,zTop);
     Point3D q0=Pol(inner,a,zTop),q3=Pol(inner,b,zTop);double uvScale=1/(2*(pitch+2));
     Func<Point3D,Point> uv=p=>new Point(.5+p.X*uvScale,.5-p.Y*uvScale);
     top.QuadTex(q0,t1,t2,q3,uv(q0),uv(t1),uv(t2),uv(q3));
     side.Quad(lowA,lowB,highB,highA);side.Quad(Pol(inner,b,zBack),Pol(inner,a,zBack),Pol(inner,a,zTop),Pol(inner,b,zTop));
     // The back annulus is entirely behind the backing plate in this fixed camera.
     polished.Quad(highA,highB,t2,t1);
    }
    g.Children.Add(side.Model(flank));g.Children.Add(top.Model(face==brass?brassFace:face==nickel?nickelFace:face));g.Children.Add(polished.Model(shoulder));
    double hub=pitch*.235;
    for(int i=0;i<spokes;i++){
     double a=i*Math.PI*2/spokes+Rad(8),b=a+.19;
     Beam(g,Math.Cos(a)*hub*.85,Math.Sin(a)*hub*.85,Math.Cos(b)*(inner+.38),Math.Sin(b)*(inner+.38),.02,pitch*.20,pitch*.13,.82,face,flank);
    }
    Ring(g,0,0,-.2,hub,hub*.37,1.30,shoulder,36);
    Ring(g,0,0,.98,hub*.92,hub*.73,.15,face,36);
   }
   static void Reel(Model3DGroup group,double radius,Material face,int spokes){
    Ring(group,0,0,-.45,radius,radius*.47,.65,black,44);
    // Edge-fed visible ribbon wound around the central spindle.
    RoundPart(group,0,0,.02,radius*.66,1.22,tape,44);
    Ring(group,0,0,1.22,radius,radius*.75,.47,face,52);
    for(int i=0;i<spokes;i++){
     double a=2*Math.PI*i/spokes;
     Beam(group,Math.Cos(a)*radius*.28,Math.Sin(a)*radius*.28,Math.Cos(a+.21)*radius*.80,Math.Sin(a+.21)*radius*.80,1.19,radius*.24,radius*.23,.45,face,steel);
    }
    Ring(group,0,0,1.18,radius*.32,radius*.09,.62,nickel,40);
   }
   void BaseMovement(Model3DGroup g){
    // Recessed main plate with four real mounting screws, darkened wells and
    // visible lower sliver of metal. It remains at the same physical datum.
    Block(g,0,0,-5.7,64,43,1.8,edge,black,5);
    Block(g,0,0,-4.05,61.8,41.1,1.3,plate,black,4.4);
    Block(g,0,0,-2.76,58.4,37.7,.58,black,plate,3.8);
    Screw(g,-27.5,17.4,-2.62,1.50);Screw(g,27.5,17.4,-2.62,1.50);Screw(g,-27.5,-17.4,-2.62,1.50);Screw(g,27.5,-17.4,-2.62,1.50);
   }
   void WatchTrain(Model3DGroup movement,IslandActivity kind){
    // Module .90; pitch distances are their exact sums. Three wheels form an
    // actual opposing train, with tooth-phase aligned and no interpenetrating rings.
    const int nA=28,nB=17,nC=12;
    const double m=.90,rA=nA*m*.5,rB=nB*m*.5,rC=nC*m*.5;
    const double xA=-14,yA=-3;
    double alpha=Rad(28),xB=xA+(rA+rB)*Math.Cos(alpha),yB=yA+(rA+rB)*Math.Sin(alpha);
    double beta=Rad(-51),xC=xB+(rB+rC)*Math.Cos(beta),yC=yB+(rB+rC)*Math.Sin(beta);
    baseA=Degree(alpha);baseB=Degree(alpha+Math.PI+Math.PI/nB);
    double toothAtB=(beta-Rad(baseB))/(2*Math.PI/nB);
    baseC=Degree(beta+Math.PI-(.5-toothAtB)*2*Math.PI/nC);
    gearRatioB=-(double)nA/nB;gearRatioC=(double)nA/nC;
    RoundPart(movement,xA,yA,-2.5,rA*.72,.46,plate,44);
    Ring(movement,xA,yA,-1.98,rA*.72,rA*.65,.24,edge,44);
    SpringRibbon(movement,xA,yA,-1.78,rA*.25,rA*.64,2,.48,bronze);
    var a=Axle(movement,xA,yA,-.2,out gearA);Gear(a,nA,rA,brass,gild,bronze,5);
    var b=Axle(movement,xB,yB,-.2,out gearB);Gear(b,nB,rB,nickel,bright,steel,4);
    var c=Axle(movement,xC,yC,-.2,out gearC);Gear(c,nC,rC,brass,gild,bronze,4);
    // A watch bridge carries each pinion bearing. Offset arms keep the
    // gear meshes visible, with relieved edges rather than painted streaks.
    Beam(movement,-25,-14,xA,yA,1.21,3.7,3.1,1.02,steel,blueSteel);
    RoundPart(movement,-25,-14,1.22,2.1,1.03,steel,30);
    Beam(movement,xB+2,17,xB,yB,1.21,2.9,2.7,1.03,nickel,steel);
    Beam(movement,23,-12,xC,yC,1.21,2.4,2.6,.89,steel,blueSteel);
    Screw(movement,-25,-14,2.20,1.12);Screw(movement,xB+2,17,2.26,1.12);Screw(movement,23,-12,2.15,1.05);
    Bearing(movement,xA,yA,2.02,2.05);Bearing(movement,xB,yB,2.02,1.72);Bearing(movement,xC,yC,2.02,1.40);
    var lever=Axle(movement,20.2,-11.6,2.25,out latch);
    Beam(lever,0,0,-7.0,-2.0,0,2.0,1.7,.75,blueSteel,black);
    Beam(lever,-6.8,-2.0,-9.6,0.0,.07,1.7,1.27,.64,kind==IslandActivity.Connected?gild:enamel,bronze);
    Bearing(movement,20.2,-11.6,2.68,1.4);
    latch.Angle=kind==IslandActivity.Joining?-34:kind==IslandActivity.Connected?6:kind==IslandActivity.Hop?17:-11;
   }
   void FilmTrain(Model3DGroup movement,IslandActivity kind){
    baseA=7;baseB=11;baseC=0;gearRatioB=-1.22;gearRatioC=0;
    var a=Axle(movement,-14.5,0,-.9,out gearA);Reel(a,13.3,gild,5);
    var b=Axle(movement,13.9,1,-.9,out gearB);Reel(b,10.8,nickel,4);
    Ring(movement,-14.5,0,1.22,2.25,1.12,.50,steel,36);Bearing(movement,-14.5,0,1.58,1.2);
    Ring(movement,13.9,1,1.22,2.0,.86,.54,bronze,36);Bearing(movement,13.9,1,1.60,1.0);
    // Two fine guide rollers and a threaded ribbon form a real reel route.
    RoundPart(movement,-1.1,-13.6,-.6,3.20,1.8,steel,32);RoundPart(movement,18.9,-12.1,-.6,3.25,1.7,steel,32);
    Beam(movement,-14.5,-9.1,-1.1,-15.0,.15,1.6,1.6,.44,tape,black);
    Beam(movement,-1.1,-15.0,18.9,-13.2,.15,1.6,1.6,.44,tape,black);
    Beam(movement,20.7,-12.0,22.0,-5.5,.15,1.55,1.55,.44,tape,black);
    Screw(movement,-1.1,-13.6,1.22,1.16);Screw(movement,18.9,-12.1,1.17,1.16);
    var lockLever=Axle(movement,21.5,13.6,1.2,out latch);
    Beam(lockLever,0,0,-9.8,-2.2,0,2.5,2.0,.74,kind==IslandActivity.Saving?enamel:blueSteel,steel);
    latch.Angle=kind==IslandActivity.Saving?25:-19;Bearing(movement,21.5,13.6,1.80,1.40);
   }
   void CamTrain(Model3DGroup movement){
    const double ra=12.1,rb=ra*18/24,xA=-13.2,yA=-1;
    double phi=Rad(-2.43),xB=xA+(ra+rb)*Math.Cos(phi),yB=yA+(ra+rb)*Math.Sin(phi);
    baseA=Degree(phi);baseB=Degree(phi+Math.PI+Math.PI/18);baseC=0;gearRatioB=-24.0/18;gearRatioC=0;
    var a=Axle(movement,-13.2,-1,-.2,out gearA);Gear(a,24,12.1,brass,gild,bronze,4);
    RoundPart(a,3.5,1.5,.73,3.10,1.1,gild,36);
    RoundPart(a,3.5,1.5,1.60,1.35,.72,ruby,28);
    Bearing(movement,-13.2,-1,1.3,1.86);
    var b=Axle(movement,xB,yB,-.2,out gearB);Gear(b,18,rb,nickel,bright,steel,4);
    Bearing(movement,xB,yB,1.4,1.66);
    // The asymmetric cam drives a pivoting striker from real step progress.
    var striker=Axle(movement,22.1,12.2,1.90,out latch);
    Beam(striker,0,0,-12.3,-1.7,0,2.4,3.0,.92,steel,blueSteel);
    Block(striker,-14.2,-1.7,.35,4.3,3.4,.74,enamel,bronze,.35);
    Bearing(movement,22.1,12.2,2.61,1.76);
    Block(movement,23.2,-7.1,-.15,4.7,10.8,1.15,black,plate,.7);
    for(int i=0;i<4;i++)Beam(movement,22.5,-11+i*2.7,25.2,-9.6+i*2.7,.56,.45,.45,.18,steel,blueSteel);
   }
   void ReceiptTrain(Model3DGroup movement){
    RoundPart(movement,0,-1,-2.10,15.3,1.1,black,60);
    Ring(movement,0,-1,-1.16,14.4,11.8,1.02,gild,60);
    RoundPart(movement,0,-1,-.42,11.8,.66,plate,52);
    Beam(movement,-6,-2,-1,-6,.26,2.5,2.5,.73,nickel,steel);
    Beam(movement,-1,-6,7,5,.26,2.5,2.5,.73,nickel,steel);
    Screw(movement,-18.5,10,-1.75,1.1);Screw(movement,18.5,-10,-1.75,1.1);
   }

   static void GlyphDrawing(DrawingContext dc,char ch,Rect frame,Brush ink){
    if(ch==' ')return;
    var ft=new FormattedText(ch.ToString(),CultureInfo.InvariantCulture,FlowDirection.LeftToRight,
       new Typeface(new FontFamily("Bahnschrift"),FontStyles.Normal,FontWeights.Normal,FontStretches.Normal),74,ink,1.0);
    var geo=ft.BuildGeometry(new Point());Rect b=geo.Bounds;if(b.IsEmpty||b.Width<.001||b.Height<.001)return;
    double targetW=frame.Width*.78,targetH=frame.Height*(ch==':'?.57:ch==','?.35:.80);
    double sY=targetH/b.Height,sX=Math.Min(sY,targetW/b.Width);
    if(ch==':'||ch==',')sX=Math.Min(sX,sY);
    double x=frame.X+(frame.Width-b.Width*sX)*.5,y=frame.Y+(frame.Height-b.Height*sY)*.5;
    if(ch==',')y=frame.Bottom-b.Height*sY-7;
    var t=new TransformGroup();t.Children.Add(new TranslateTransform(-b.X,-b.Y));t.Children.Add(new ScaleTransform(sX,sY));t.Children.Add(new TranslateTransform(x,y));
    geo.Transform=t;dc.DrawGeometry(ink,null,geo);
   }
   static Material PrintMaterial(DrawingGroup art,Rect bounds){
    // WPF's automatic DrawingBrush-to-texture path may choose a tiny texture
    // for ten barrel faces. Rasterize the original vector print at fixed high
    // resolution once, then use it only as color ink on the mesh's UVs.
    art.Freeze();var print=new DrawingVisual();
    using(var dc=print.RenderOpen())dc.DrawDrawing(art);
    var texture=new System.Windows.Media.Imaging.RenderTargetBitmap((int)(bounds.Width*2),(int)(bounds.Height*2),192,192,PixelFormats.Pbgra32);
    texture.Render(print);texture.Freeze();
    var brush=new ImageBrush(texture){Stretch=Stretch.Fill,TileMode=TileMode.None};
    brush.Freeze();
    var m=new MaterialGroup();m.Children.Add(new DiffuseMaterial(brush));m.Children.Add(new SpecularMaterial(Ink("#333630"),34));m.Freeze();return m;
   }
   static Material MakeNumberMaterial(int count){
    var g=new DrawingGroup();Brush baseInk=Ink("#20241F"),typeInk=Ink("#E7DBBD");
    using(var dc=g.Open()){
     dc.DrawRectangle(baseInk,null,new Rect(0,0,76,count*108));
     for(int i=0;i<count;i++)GlyphDrawing(dc,(char)('0'+i),new Rect(0,i*108,76,108),typeInk);
    }
    return PrintMaterial(g,new Rect(0,0,76,count*108));
   }
   static Material MakeGlyphMaterial(char ch){
    Material m;if(GlyphMaterials.TryGetValue(ch,out m))return m;
    var g=new DrawingGroup();using(var dc=g.Open()){dc.DrawRectangle(Ink("#20241F"),null,new Rect(0,0,76,108));GlyphDrawing(dc,ch,new Rect(0,0,76,108),Ink("#E7DBBD"));}
    m=PrintMaterial(g,new Rect(0,0,76,108));GlyphMaterials[ch]=m;return m;
   }
   static void NumberBarrel(Model3DGroup root,double cx,double w,double radius,double z,int positions,out AxisAngleRotation3D rotation){
    var anchor=AddGroup(root,cx,0,z);rotation=new AxisAngleRotation3D(new Vector3D(1,0,0),0);
    var wheel=new Model3DGroup{Transform=new RotateTransform3D(rotation)};anchor.Children.Add(wheel);
    var b=new MeshMaker();double half=w*.5;
    int segments=positions*3; // curved barrel, not a row of planar UI tiles
    for(int i=0;i<segments;i++){
     double t0=(double)i/segments,t1=(double)(i+1)/segments;
     double a=(.5/positions-t0)*Math.PI*2,c=(.5/positions-t1)*Math.PI*2;
     double y0=Math.Sin(a)*radius,y1=Math.Sin(c)*radius,z0=Math.Cos(a)*radius,z1=Math.Cos(c)*radius;
     var n0=new Vector3D(0,Math.Sin(a),Math.Cos(a));var n1=new Vector3D(0,Math.Sin(c),Math.Cos(c));
     b.QuadTexSmooth(Pt(-half,y0,z0),Pt(-half,y1,z1),Pt(half,y1,z1),Pt(half,y0,z0),n0,n1,n1,n0,new Point(0,t0),new Point(0,t1),new Point(1,t1),new Point(1,t0));
    }
    wheel.Children.Add(b.Model(positions==6?sixDigitMaterial:digitMaterial));
    // Individual real axle flanges, placed on the rotating body. Most of the
    // drum mass is physically behind the face and its narrow aperture.
    foreach(int side in new[]{-1,1}){
     var cap=Turned(new[]{0.0,radius*.985,radius*.985,0.0},new[]{-.12,-.12,.12,.12},steel,positions*2);
     var t=new Transform3DGroup();t.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0,1,0),90)));t.Children.Add(Shift(side*half,0,0));cap.Transform=t;wheel.Children.Add(cap);
    }
   }
   static void FixedGlyph(Model3DGroup root,char c,double cx,double w,double height,double z){
    var g=new MeshMaker();double x=cx-w*.5,x1=cx+w*.5,y=height*.5;
    g.QuadTex(Pt(x,y,z),Pt(x,-y,z),Pt(x1,-y,z),Pt(x1,y,z),new Point(0,0),new Point(0,1),new Point(1,1),new Point(1,0));
    root.Children.Add(g.Model(MakeGlyphMaterial(c)));
   }
   static bool Digit(char c){return c>='0'&&c<='9';}
   static double CharWeight(char c){return c==':'?.39:c==','||c=='.'?.31:c=='s'?.72:1.0;}
   static int Positions(string metric,int i){
    if(!Digit(metric[i]))return 0;
    int count=0;foreach(char ch in metric)if(ch==':')count++;
    if(count==0||metric[i]>'5')return 10;
    bool starts=i==0||metric[i-1]==':',ends=i+2==metric.Length||i+2<metric.Length&&metric[i+2]==':';
    if(starts&&ends&&i+1<metric.Length&&Digit(metric[i+1])&&(i>0||count==1))return 6;
    return 10;
   }
   static string ShapeOf(string raw){var chars=raw.ToCharArray();for(int i=0;i<chars.Length;i++)if(Digit(chars[i]))chars[i]=Positions(raw,i)==6?'6':'0';return new string(chars);}
   static double WidthFor(string metric){return metric.Length==0?68:metric.Length<=5?132:metric.Length<=8?162:188;}
   void DrumHousing(Model3DGroup g,string metric,double viewW,double gearW){
    DrumRotations=new AxisAngleRotation3D[metric.Length];DrumPositions=new int[metric.Length];
    if(metric.Length==0)return;
    double left=-viewW*.5+gearW+1.3,right=viewW*.5-1.6,maxWidth=right-left;
    // Long exact counts allocate narrow punctuation rather than shrinking an
    // entire string. The letters on the stationary carriers are also physical plates.
    double weight=0;foreach(char ch in metric)weight+=CharWeight(ch);
    if(weight<=0)return;
    double baseWidth=Math.Min(13.45,(maxWidth-5.0)/weight);
    double digitHeight=17.2,slotW=baseWidth*weight,center=(left+right)*.5;
    double x0=center-slotW*.5,x=x0;
    const double zGlyph=2.55;
    Block(g,center,0,-4.1,slotW+5.0,32.0,1.7,gunmetal,black,3.0);
    Block(g,center,0,-2.5,slotW+3.1,30.7,.74,oiled,black,2.0);
    for(int i=0;i<metric.Length;i++){
     char ch=metric[i];double cell=baseWidth*CharWeight(ch),cw=Math.Max(.9,cell-.43),cx=x+cell*.5;
     if(Digit(ch)){
      int p=Positions(metric,i);DrumPositions[i]=p;double radius=digitHeight/(2*Math.Sin(Math.PI/p));
      double zCenter=zGlyph-radius;NumberBarrel(g,cx,cw,radius,zCenter,p,out DrumRotations[i]);
     }
     else FixedGlyph(g,ch,cx,cw,digitHeight,zGlyph);
     // Genuine mechanical separation web between adjacent numbered barrels.
     if(i>0)Block(g,x,0,zGlyph+.12,.40,digitHeight+.3,.38,black,black,0);
     x+=cell;
    }
    // Aperture side cheeks and top/bottom members physically conceal adjacent
    // digits while leaving a moving ten-facet barrel visible through each slot.
    // These are actual solids in front of the wheels, not a 2D masking drawing.
    double railH=7.5,railY=digitHeight*.5+railH*.5;
    Block(g,center,railY,zGlyph+.04,slotW+4.0,railH,1.12,gunmetal,oiled,.65);
    Block(g,center,-railY,zGlyph+.04,slotW+4.0,railH,1.12,oiled,black,.65);
    // Narrow hand-polished lips on the inner aperture edge retain the wheel.
    Beam(g,x0-.7,digitHeight*.5+.35,x0+slotW+.7,digitHeight*.5+.35,zGlyph+1.00,.75,.75,.30,gild,bronze);
    Beam(g,x0-.7,-digitHeight*.5-.35,x0+slotW+.7,-digitHeight*.5-.35,zGlyph+1.00,.65,.65,.27,steel,black);
    foreach(int sign in new[]{-1,1}){
     Block(g,center+sign*(slotW*.5+1.0),0,zGlyph+.04,2.0,digitHeight+railH*2,1.18,gunmetal,black,.44);
     Screw(g,center+sign*(slotW*.5-.9),railY,zGlyph+1.02,.92);
    }
   }
   void Rebuild(IslandActivity kind,string metric){
    motions.Clear();gearA=gearB=gearC=latch=null;baseA=baseB=baseC=gearRatioB=gearRatioC=0;previousDrive=double.NaN;
    double wanted=WidthFor(metric);Width=wanted;camera.Width=wanted;
    scene=new Model3DGroup();
    scene.Children.Add(new AmbientLight(Color.FromRgb(72,73,75)));
    scene.Children.Add(new DirectionalLight(Color.FromRgb(206,193,166),new Vector3D(.43,-.65,-.78)));
    scene.Children.Add(new DirectionalLight(Color.FromRgb(70,89,112),new Vector3D(-.76,.18,-.69)));
    scene.Children.Add(new DirectionalLight(Color.FromRgb(59,50,37),new Vector3D(.55,.35,-.3)));
    double gearW=metric.Length>8?58:68;
    var movement=AddGroup(scene,-wanted*.5+gearW*.5,0,0);
    double movementScale=gearW/68;
    // The escapement is deliberately angled inside the deeper left bay. Its
    // tooth flank and spindle depth remain visible while the odometer axle
    // sits square to the user on its own mechanical mounting bridge.
    movement.Transform=new Transform3DGroup{Children=new Transform3DCollection{
     new ScaleTransform3D(movementScale,movementScale,movementScale),
     new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(1,0,0),18)),
     new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0,1,0),-14)),
     Shift(-wanted*.5+gearW*.5,0,0)}};
    if(metric.Length>0){
     // The actual 3D rails form the inner aperture; crop outside the
     // surrounding case envelope rather than exposing the backs of drums.
     var clip=new GeometryGroup();clip.Children.Add(new RectangleGeometry(new Rect(0,0,gearW+1,50)));
     clip.Children.Add(new RectangleGeometry(new Rect(gearW+1,9,wanted-gearW-1,32)));clip.Freeze();viewport.Clip=clip;
    }else viewport.Clip=null;
    BaseMovement(movement);
    if(kind==IslandActivity.Replay||kind==IslandActivity.Saving)FilmTrain(movement,kind);
    else if(kind==IslandActivity.Macro)CamTrain(movement);
    else if(kind==IslandActivity.Receipt)ReceiptTrain(movement);
    else WatchTrain(movement,kind);
    DrumHousing(scene,metric,wanted,gearW);
    var liveAxes=new List<AxisAngleRotation3D>{gearA,gearB,gearC,latch};liveAxes.AddRange(DrumRotations);
    scene=WatchSolid.BatchStatic(scene,liveAxes);
    visual.Content=scene;
    lastKind=kind;lastPhase=double.NaN;metricShape=ShapeOf(metric);lastMetric=null;
   }
   static long NumericMetric(string s){
    if(String.IsNullOrEmpty(s))return -1;
    // Parse the existing clock display, not an independently estimated clock.
    var p=s.Split(':');long n=0,value;
    if(p.Length>1){
     for(int i=0;i<p.Length;i++){if(!Int64.TryParse(p[i],out value)||value<0)return -1;n=n*60+value;}return n;
    }
    s=s.Replace(",","");if(s.EndsWith("s",StringComparison.Ordinal))s=s.Substring(0,s.Length-1);
    return Int64.TryParse(s,out value)?value:-1;
   }
   bool CanMotion(){return motionEnabled;}
   void RotateToward(AxisAngleRotation3D r,double to,bool animate,int ms){
    if(r==null)return;double from=r.Angle;MechanicalMotion old;
    if(motions.TryGetValue(r,out old)&&Math.Abs(old.To-to)<.00001&&animate)return;
    motions.Remove(r);
    if(!animate||Math.Abs(from-to)<.001){r.Angle=to;return;}
    motions[r]=new MechanicalMotion{Axis=r,From=from,To=to,Seconds=ms*.001};
   }
   public void Update(IslandActivity kind,double phase,string metric){
    metric=metric??"";phase=Double.IsNaN(phase)||Double.IsInfinity(phase)?0:Math.Max(0,Math.Min(1,phase));
    string form=ShapeOf(metric);bool rebuilt=metricShape!=form||lastKind!=kind;
    if(rebuilt)Rebuild(kind,metric);
    if(lastMetric==metric&&lastPhase==phase)return;
    string old=lastMetric;bool animated=!rebuilt&&CanMotion();
    long number=NumericMetric(metric),prev=NumericMetric(old);
    if(DrumRotations!=null)for(int i=0;i<metric.Length;i++){
     var r=DrumRotations[i];if(r==null||!Digit(metric[i]))continue;
     if(old!=null&&i<old.Length&&old[i]==metric[i])continue;
     double to=-360.0/DrumPositions[i]*(metric[i]-'0');
     if(animated){
      double from=r.Angle;to+=Math.Round((from-to)/360.0)*360.0;
      if(number>=0&&prev>=0){
       if(number>prev&&to>from+.001)to-=360;
       else if(number<prev&&to<from-.001)to+=360;
      }
     }
     RotateToward(r,to,animated,120);
    }
    double next=0;
    if(kind==IslandActivity.Hop)next=number>=0?-number*6.0:(1-phase)*360.0;
    else if(kind==IslandActivity.Replay||kind==IslandActivity.Saving)next=old==metric&&!Double.IsNaN(previousDrive)?previousDrive:phase*720.0;
    else if(kind==IslandActivity.Macro)next=number>=0?(number%288)*15.0:phase*360.0;
    else if(kind==IslandActivity.Joining&&number>=0)next=-number*24.0;
    if(!Double.IsNaN(previousDrive)&&kind==IslandActivity.Macro&&number>=0)
     next+=Math.Round((previousDrive-next)/4320.0)*4320.0;
    if(Double.IsNaN(previousDrive)||Math.Abs(next-previousDrive)>.0001){
     drive=next;bool run=animated&&!Double.IsNaN(previousDrive)&&Math.Abs(next-previousDrive)<90.0;
     RotateToward(gearA,baseA+drive,run,115);RotateToward(gearB,baseB+drive*gearRatioB,run,115);RotateToward(gearC,baseC+drive*gearRatioC,run,115);
     previousDrive=next;
    }
    if(kind==IslandActivity.Macro&&latch!=null&&(old!=metric||lastPhase!=phase))RotateToward(latch,-8+phase*22,animated,95);
    lastPhase=phase;lastMetric=metric;DisplayedMetric=metric;
    AutomationProperties.SetName(this,metric);
    AutomationProperties.SetHelpText(this,metric);
   }
  }
 }
}

