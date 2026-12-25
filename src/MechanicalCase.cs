using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace Hopline {
 public sealed partial class Shell {
  // Solid native geometry. All contours are assembled as triangulated front
  // plates, bevel faces and underbodies; the light is a real scene light.
  static class WatchSolid {
   public static Material Alloy(string color,double gloss=15,string spec="#667079"){
    var group=new MaterialGroup();group.Children.Add(new DiffuseMaterial(B(color)));group.Children.Add(new SpecularMaterial(B(spec),gloss));group.Freeze();return group;
   }
   public static Model3DGroup Lights(){
    var g=new Model3DGroup();
    g.Children.Add(new AmbientLight(Color.FromRgb(129,133,132)));
    g.Children.Add(new DirectionalLight(Color.FromRgb(211,204,186),new Vector3D(.33,-.60,-.78)));
    g.Children.Add(new DirectionalLight(Color.FromRgb(87,105,126),new Vector3D(-.8,.12,-.32)));
    g.Children.Add(new DirectionalLight(Color.FromRgb(37,34,27),new Vector3D(0,1,-.1)));
    return g;
   }
   public static OrthographicCamera Camera(double width){
    var cam=new OrthographicCamera(new Point3D(-11,-170,1000),new Vector3D(11,170,-1000),new Vector3D(0,1,0),Math.Max(1,width));
    cam.NearPlaneDistance=5;cam.FarPlaneDistance=2500;return cam;
   }
   public static Viewport3D View(Model3DGroup scene,double width){
    var v=new Viewport3D{Camera=Camera(width),IsHitTestVisible=false,ClipToBounds=true};
    v.Children.Add(new ModelVisual3D{Content=scene});return v;
   }
   static Point3D Q(Point p,double z){return new Point3D(p.X,p.Y,z);}
   static void Face(MeshGeometry3D m,Point3D[] p,Vector3D toward){
    if(p.Length<3)return;Vector3D n=Vector3D.CrossProduct(p[1]-p[0],p[2]-p[0]);if(n.LengthSquared<1e-8)return;n.Normalize();
    bool reverse=Vector3D.DotProduct(n,toward)<0;if(reverse)n=-n;
    int start=m.Positions.Count;
    foreach(var v in p){m.Positions.Add(v);m.Normals.Add(n);}
    for(int i=1;i<p.Length-1;i++){m.TriangleIndices.Add(start);m.TriangleIndices.Add(start+(reverse?i+1:i));m.TriangleIndices.Add(start+(reverse?i:i+1));}
   }
   public static Point[] Chamfer(double x,double y,double w,double h,double r1,double r2){
    // y is the world-space bottom edge. Corner cuts are real mesh edges.
    r1=Math.Max(.15,Math.Min(Math.Min(w*.45,h*.45),r1));r2=Math.Max(.15,Math.Min(Math.Min(w*.45,h*.45),r2));
    return new[]{new Point(x+r1,y),new Point(x+w-r2,y),new Point(x+w,y+r2),new Point(x+w,y+h-r2),new Point(x+w-r2,y+h),new Point(x+r1,y+h),new Point(x,y+h-r1),new Point(x,y+r1)};
   }
   public static Point[] Rounded(double x,double y,double w,double h,double left,double right){
    var p=new List<Point>();double[] rx={right,right,left,left};
    double mx=x+w*.5,my=y+h*.5;
    for(int s=0;s<4;s++){
     double r=Math.Max(.2,Math.Min(Math.Min(w/2,h/2),rx[s]));
     double cx=s==0||s==1?x+w-r:x+r,cy=s==1||s==2?y+h-r:y+r;
     for(int k=0;k<=4;k++){double a=(-90+90*s+k*22.5)*Math.PI/180;p.Add(new Point(cx+r*Math.Cos(a),cy+r*Math.Sin(a)));}
    }
    return p.ToArray();
   }
   static Point[] Inset(Point[] p,double d){
    Point ctr=new Point();foreach(Point a in p){ctr.X+=a.X;ctr.Y+=a.Y;}ctr.X/=p.Length;ctr.Y/=p.Length;
    var o=new Point[p.Length];for(int i=0;i<p.Length;i++){
     var edge=p[i]-p[(i+p.Length-1)%p.Length];var ahead=p[(i+1)%p.Length]-p[i];edge.Normalize();ahead.Normalize();
     var na=new Vector(-edge.Y,edge.X);var nb=new Vector(-ahead.Y,ahead.X);
     if(Vector.Multiply(na,ctr-p[i])<0)na=-na;if(Vector.Multiply(nb,ctr-p[i])<0)nb=-nb;
     double dot=Math.Max(.35,1+Vector.Multiply(na,nb));o[i]=p[i]+d*(na+nb)/dot;
    }return o;
   }
   static void Add(Model3DGroup g,MeshGeometry3D mesh,Material mat){
    if(mesh.TriangleIndices.Count==0)return;mesh.Freeze();g.Children.Add(new GeometryModel3D(mesh,mat){BackMaterial=mat});
   }
   public static void Plate(Model3DGroup g,Point[] p,double depth,double top,double bevel,Material wall,Material rim,Material face){
    var q=Inset(p,bevel);var m=new MeshGeometry3D();var b=new MeshGeometry3D();var t=new MeshGeometry3D();
    for(int i=0;i<p.Length;i++){int j=(i+1)%p.Length;var normal=new Vector3D(p[j].Y-p[i].Y,p[i].X-p[j].X,0);
     Face(m,new[]{Q(p[i],depth),Q(p[j],depth),Q(p[j],top-bevel),Q(p[i],top-bevel)},normal);
     Face(b,new[]{Q(p[i],top-bevel),Q(p[j],top-bevel),Q(q[j],top),Q(q[i],top)},normal+new Vector3D(0,0,Math.Max(1,normal.Length/2)));
    }
    var front=new Point3D[q.Length];for(int i=0;i<q.Length;i++)front[i]=Q(q[i],top);Face(t,front,new Vector3D(0,0,1));
    Add(g,m,wall);Add(g,b,rim);Add(g,t,face);
   }
   sealed class MaterialBatch {
    public readonly MeshGeometry3D Mesh=new MeshGeometry3D();
    public void Add(MeshGeometry3D from,Matrix3D transform){
     int k=Mesh.Positions.Count;var inv=transform;bool inverse=inv.HasInverse;if(inverse)inv.Invert();
     for(int i=0;i<from.Positions.Count;i++){
      Mesh.Positions.Add(transform.Transform(from.Positions[i]));
      Vector3D n=i<from.Normals.Count?from.Normals[i]:new Vector3D(0,0,1);
      if(inverse)n=new Vector3D(n.X*inv.M11+n.Y*inv.M12+n.Z*inv.M13,n.X*inv.M21+n.Y*inv.M22+n.Z*inv.M23,n.X*inv.M31+n.Y*inv.M32+n.Z*inv.M33);
      if(n.LengthSquared>1e-8)n.Normalize();else n=new Vector3D(0,0,1);
      Mesh.Normals.Add(n);Mesh.TextureCoordinates.Add(i<from.TextureCoordinates.Count?from.TextureCoordinates[i]:new Point());
     }
     foreach(int i in from.TriangleIndices)Mesh.TriangleIndices.Add(k+i);
    }
   }
   static bool HasLiveAxis(Transform3D t,HashSet<AxisAngleRotation3D> moving){
    var r=t as RotateTransform3D; if(r!=null){var a=r.Rotation as AxisAngleRotation3D;return a!=null&&moving.Contains(a);}
    var g=t as Transform3DGroup;if(g!=null)foreach(var child in g.Children)if(HasLiveAxis(child,moving))return true;
    return false;
   }
   static Transform3D Joined(Transform3D local,Matrix3D parent){
    if(parent.IsIdentity)return local;
    var chain=new Transform3DGroup();chain.Children.Add(local);var world=new MatrixTransform3D(parent);world.Freeze();chain.Children.Add(world);return chain;
   }
   public static Model3DGroup BatchStatic(Model3DGroup root,IEnumerable<AxisAngleRotation3D> moving){
    var axes=new HashSet<AxisAngleRotation3D>();if(moving!=null)foreach(var a in moving)if(a!=null)axes.Add(a);
    return BatchChildren(root,axes);
   }
   static Model3DGroup BatchChildren(Model3DGroup source,HashSet<AxisAngleRotation3D> live){
    var merged=new Model3DGroup{Transform=source.Transform};
    var batches=new Dictionary<Tuple<Material,Material>,MaterialBatch>();
    foreach(Model3D child in source.Children)Collect(child,Matrix3D.Identity,live,merged,batches);
    foreach(var item in batches){
     var mesh=item.Value.Mesh;if(mesh.TriangleIndices.Count==0)continue;mesh.Freeze();
     merged.Children.Add(new GeometryModel3D(mesh,item.Key.Item1){BackMaterial=item.Key.Item2});
    }
    return merged;
   }
   static void Collect(Model3D node,Matrix3D parent,HashSet<AxisAngleRotation3D> live,Model3DGroup output,Dictionary<Tuple<Material,Material>,MaterialBatch> batches){
    var compound=node as Model3DGroup;
    if(compound!=null&&HasLiveAxis(compound.Transform,live)){
     // Preserve the actual mutable AxisAngleRotation3D object and its pivot.
     // Flatten only its stationary descendants, in that rotating parent's space.
     var rotating=BatchChildren(compound,live);rotating.Transform=Joined(compound.Transform,parent);output.Children.Add(rotating);return;
    }
    var world=node.Transform.Value;world.Append(parent);
    if(compound!=null){foreach(Model3D child in compound.Children)Collect(child,world,live,output,batches);return;}
    var gm=node as GeometryModel3D;var mesh=gm==null?null:gm.Geometry as MeshGeometry3D;
    if(mesh!=null&&!HasLiveAxis(gm.Transform,live)){
     var key=Tuple.Create(gm.Material,gm.BackMaterial);MaterialBatch entry;
     if(!batches.TryGetValue(key,out entry)){entry=new MaterialBatch();batches.Add(key,entry);}
     entry.Add(mesh,world);return;
    }
    if(parent.IsIdentity)output.Children.Add(node);
    else {var proxy=new Model3DGroup{Transform=new MatrixTransform3D(parent)};proxy.Children.Add(node);output.Children.Add(proxy);}
   }
   public static void Crown(Model3DGroup g,Point[] p,double depth,double top,double bevel,double dome,Material wall,Material rim,Material face){
    var q=Inset(p,bevel);var m=new MeshGeometry3D();var b=new MeshGeometry3D();
    for(int i=0;i<p.Length;i++){
     int j=(i+1)%p.Length;var normal=new Vector3D(p[j].Y-p[i].Y,p[i].X-p[j].X,0);
     Face(m,new[]{Q(p[i],depth),Q(p[j],depth),Q(p[j],top-bevel),Q(p[i],top-bevel)},normal);
     Face(b,new[]{Q(p[i],top-bevel),Q(p[j],top-bevel),Q(q[j],top),Q(q[i],top)},normal+new Vector3D(0,0,Math.Max(1,normal.Length*.42)));
    }
    Point ct=new Point();double minX=double.MaxValue,minY=double.MaxValue,maxX=double.MinValue,maxY=double.MinValue;
    foreach(var k in q){ct.X+=k.X;ct.Y+=k.Y;minX=Math.Min(minX,k.X);maxX=Math.Max(maxX,k.X);minY=Math.Min(minY,k.Y);maxY=Math.Max(maxY,k.Y);}ct.X/=q.Length;ct.Y/=q.Length;
    double hw=Math.Max(1,(maxX-minX)*.5),hh=Math.Max(1,(maxY-minY)*.5);
    var surf=new MeshGeometry3D();double[] rings={1,.84,.61,.32,0};
    for(int v=0;v<rings.Length;v++){
     double r=rings[v],Z=top+dome*Math.Sqrt(Math.Max(0,1-r*r));
     for(int i=0;i<q.Length;i++){
      double xx=ct.X+(q[i].X-ct.X)*r,yy=ct.Y+(q[i].Y-ct.Y)*r;
      var norm=new Vector3D((xx-ct.X)*dome/(hw*hw), (yy-ct.Y)*dome/(hh*hh), Math.Max(.28,Math.Sqrt(Math.Max(0,1-r*r))));
      norm.Normalize();surf.Positions.Add(new Point3D(xx,yy,Z));surf.Normals.Add(norm);
     }
    }
    int N=q.Length;
    for(int v=0;v<rings.Length-1;v++){for(int i=0;i<N;i++){int j=(i+1)%N,aa=v*N+i,bb=v*N+j,cc=(v+1)*N+j,dd=(v+1)*N+i;foreach(int ix in new[]{aa,bb,cc,aa,cc,dd})surf.TriangleIndices.Add(ix);}}
    Add(g,m,wall);Add(g,b,rim);Add(g,surf,face);
   }
   public static void Hinge(Model3DGroup m,double x,double y,double z,Material side,Material rim,Material shaft){
    var body=new Model3DGroup();Cylinder(body,0,0,1.9,-4.0,4.0,side,rim,shaft,20);
    Cylinder(body,0,0,2.25,-4.7,-3.95,side,rim,rim,20);Cylinder(body,0,0,2.25,3.95,4.7,side,rim,rim,20);
    var t=new Transform3DGroup();t.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0,1,0),90)));t.Children.Add(new TranslateTransform3D(x,y,z));body.Transform=t;m.Children.Add(body);
   }
   public static void Cylinder(Model3DGroup m,double cx,double cy,double r,double bottom,double top,Material baseMat,Material bevelMat,Material headMat,int segments=24){
    var p=new Point[segments];for(int i=0;i<segments;i++){double a=2*Math.PI*i/segments;p[i]=new Point(cx+r*Math.Cos(a),cy+r*Math.Sin(a));}
    Plate(m,p,bottom,top,Math.Min(r*.19,.45),baseMat,bevelMat,headMat);
   }
   static readonly Material screwRim=Alloy("#A6A08E",39,"#B5B5AA"),screwFace=Alloy("#6B6D66",35,"#898D87"),screwWall=Alloy("#34393A",18,"#686B65"),slot=Alloy("#151819",4,"#151819");
   public static void Screw(Model3DGroup m,double x,double y,double z,double r){
    Cylinder(m,x,y,r,z-.1,z+.8,screwWall,screwRim,screwFace,16);
    var cut=new Model3DGroup();Plate(cut,Chamfer(x-r*.69,y-r*.14,1.38*r,.28*r,.14*r,.14*r),z+.78,z+.87,.025,slot,slot,slot);cut.Transform=new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0,0,1),30),new Point3D(x,y,z));m.Children.Add(cut);
   }
  }
  sealed class MechanicalCaseView : Grid {
   readonly Viewport3D viewport;
   readonly Model3DGroup scene;
   Model3DGroup assembly;
   AxisAngleRotation3D trayJoint;
   readonly bool satellite;
   double lastW=-1,lastH=-1,lastHead=-1,lastOpen=-1,lastModule=-1;
   bool lastDanger;
   double head,open,module;bool warning,settled;
   static readonly Material under=WatchSolid.Alloy("#0C1117",17,"#44515A"),
      metal=WatchSolid.Alloy("#5F7077",43,"#BCC8C9"),plate=WatchSolid.Alloy("#151F25",44,"#657A82"),
      shoulder=WatchSolid.Alloy("#5C5C56",48,"#C5B89B"),gold=WatchSolid.Alloy("#A18A57",52,"#CBBA92"),
      deck=WatchSolid.Alloy("#111A20",26,"#54646D"),black=WatchSolid.Alloy("#0A1117",18,"#41505C"),
      dangerMat=WatchSolid.Alloy("#342920",16,"#716046");
   public MechanicalCaseView(bool pod=false){
    satellite=pod;IsHitTestVisible=false;Focusable=false;ClipToBounds=true;
    scene=WatchSolid.Lights();viewport=WatchSolid.View(scene,300);Children.Add(viewport);
    SizeChanged+=delegate{Rebuild();};
   }
   public void Update(double header,double reveal,double artWidth,bool danger,bool exact=false){
    if(head==header&&open==reveal&&module==artWidth&&warning==danger&&settled==exact)return;
    head=header;open=Unit(reveal);module=artWidth;warning=danger;settled=exact;Rebuild();
   }
   void Rebuild(){
    if(Visibility!=Visibility.Visible)return;
    double w=ActualWidth,h=ActualHeight;
    if(w<13||h<8)return;
    double epsilon=settled?.0001:.65;
    if(Math.Abs(w-lastW)<epsilon&&Math.Abs(h-lastH)<epsilon&&Math.Abs(head-lastHead)<.3&&lastDanger==warning&&Math.Abs(module-lastModule)<.3&&((lastOpen>.001)==(open>.001))){if(trayJoint!=null)trayJoint.Angle=62*(1-open);lastOpen=open;return;}
    lastW=w;lastH=h;lastHead=head;lastOpen=open;lastDanger=warning;lastModule=module;
    ((OrthographicCamera)viewport.Camera).Width=w;
    double x=-w*.5,y=-h*.5,top=h*.5;trayJoint=null;
    var g=new Model3DGroup();
    if(satellite||warning){
     var shape=WatchSolid.Chamfer(x+1.5,y+1.9,w-3,h-3,Math.Min(6,h*.2),Math.Min(4,h*.18));
     WatchSolid.Plate(g,shape,-1,2.1,1.0,under,warning?gold:shoulder,warning?dangerMat:black);
     if(satellite&&w>=74&&h>=22){WatchSolid.Screw(g,x+5,top-5,2.1,1.08);WatchSolid.Screw(g,x+w-5,y+5,2.1,1.08);}
    }else{
     // Open movement cradle and a separate, slimmer milled reader bridge.
     // The hinge carries a lower plate that rotates into view only when the dock opens.
     double H=Math.Min(h-1,Math.Max(30,head)),Y=top-H+1.1;
     double bay=Math.Min(w-22,Math.Max(42,module+14));double flange=Math.Min(19,bay*.18);
     double bodyX=x+bay-flange,bodyW=Math.Max(20,w-bay+flange-1.6);
     WatchSolid.Crown(g,WatchSolid.Chamfer(bodyX,Y+3.8,bodyW,H-7.6,4.1,6.6),-4.1,2.5,1.8,1.2,under,metal,plate);
     WatchSolid.Crown(g,WatchSolid.Rounded(x+1.5,Y+1.5,bay,H-3,Math.Min(17,H*.35),Math.Min(8,H*.17)),-4.4,3.0,2.35,.35,under,shoulder,black);
     double collarW=Math.Max(14,bay-9),collarH=Math.Max(11,H-10);
     WatchSolid.Plate(g,WatchSolid.Rounded(x+5,Y+5,collarW,collarH,Math.Min(13,H*.25),Math.Min(6,H*.14)),1.1,3.6,.89,black,metal,deck);
     if(H>36&&bay>=44){
      WatchSolid.Screw(g,x+8.5,top-6.2,3.52,1.45);
      WatchSolid.Screw(g,x+bay-5.8,Y+5.9,3.52,1.3);
      if(bodyW>32)WatchSolid.Screw(g,x+w-5.3,top-8.5,3.05,1.08);
     }
     if(h>H+4&&open>.001){
      double trayHeight=h-H+.5;
      if(trayHeight>2.6){
       var tray=new Model3DGroup();double floor=y+1.4,hinge=Y+1.0;
       var qt=WatchSolid.Chamfer(x+5,floor,w-10,trayHeight,4.0,4.0);
       WatchSolid.Crown(tray,qt,-3.9,1.1,1.5,.7,under,metal,deck);
       // World X-axis hinge: the lower plate starts edge-on behind the main
       // carrier and settles flat, mechanically registered to the content drawer.
       trayJoint=new AxisAngleRotation3D(new Vector3D(1,0,0),62*(1-open));tray.Transform=new RotateTransform3D(trayJoint,new Point3D(0,hinge,-.4));
       g.Children.Insert(0,tray);
       if(trayHeight>19){
        double cy=hinge-.7;for(int side=0;side<2;side++){
         double a=side==0?x+24:x+w-20;
         WatchSolid.Hinge(g,a,cy,1.0,under,gold,metal);
        }
       }
      }
     }
    }
    if(assembly!=null)scene.Children.Remove(assembly);assembly=WatchSolid.BatchStatic(g,new[]{trayJoint});scene.Children.Add(assembly);
   }
  }
  sealed class MechanicalLeverView : Grid {
   readonly Model3DGroup cast;
   readonly AxisAngleRotation3D joint;
   readonly static Material dark=WatchSolid.Alloy("#3C423D",15,"#7E857B"),
     bronze=WatchSolid.Alloy("#B59D63",36,"#E6D39E"),bronzeWall=WatchSolid.Alloy("#66583C",28,"#A69A7B"),
     leverEnd=WatchSolid.Alloy("#B8BDB5",48,"#E9EDE3"),blackEnd=WatchSolid.Alloy("#252C28",18,"#849086"),redCap=WatchSolid.Alloy("#883D31",40,"#C08A75");
   public MechanicalLeverView(){
    IsHitTestVisible=false;Focusable=false;Width=52;Height=36;
    cast=WatchSolid.Lights();var baseRig=new Model3DGroup();
    // An actual thumb-operated release cam: integral mounting shoe, bearing,
    // faceted lever arm and a ribbed/enamelled thumb cap. The moving assembly
    // has nothing to do with the static hit zone surrounding it.
    var shoe=WatchSolid.Rounded(-19,-7,22,14,4.0,3.0);
    WatchSolid.Crown(baseRig,shoe,-3.0,.4,1.3,.55,dark,dark,blackEnd);
    WatchSolid.Screw(baseRig,-16.3,-4.2,.7,1.35);WatchSolid.Screw(baseRig,-16.3,4.2,.7,1.35);
    WatchSolid.Cylinder(baseRig,-9.6,.1,5.1,-.3,2.1,dark,leverEnd,bronzeWall);
    WatchSolid.Cylinder(baseRig,-9.6,.1,3.1,2.0,3.45,bronzeWall,bronze,bronze);
    var moving=new Model3DGroup();var arm=new[]{
     new Point(-12,-2.8),new Point(6.6,-2.3),new Point(10.8,-1.2),new Point(11.9,1.3),new Point(7.5,3.0),new Point(-12,3.25),new Point(-14.1,.2)};
    WatchSolid.Crown(moving,arm,1.8,3.65,1.05,.48,bronzeWall,bronze,bronzeWall);
    WatchSolid.Plate(moving,WatchSolid.Chamfer(-6.8,-.52,13.3,1.44,.55,.42),4.09,4.28,.2,dark,leverEnd,leverEnd);
    WatchSolid.Cylinder(moving,10.4,.15,4.35,1.0,4.2,blackEnd,leverEnd,bronzeWall,30);
    WatchSolid.Cylinder(moving,10.4,.15,3.85,4.2,5.0,bronzeWall,bronze,redCap,30);
    WatchSolid.Cylinder(moving,-9.6,.1,2.0,3.78,4.66,dark,leverEnd,leverEnd,24);
    joint=new AxisAngleRotation3D(new Vector3D(0,0,1),12);
    moving.Transform=new RotateTransform3D(joint,new Point3D(-9.6,.1,2.1));baseRig.Children.Add(moving);cast.Children.Add(WatchSolid.BatchStatic(baseRig,new[]{joint}));
    Children.Add(WatchSolid.View(cast,40));
   }
   public double Angle {get{return joint.Angle;}}
   public void Set(double reveal,bool pressed,bool hover){
    double t=Unit(reveal);double ang=-40*(1-t)+(pressed?-23:hover?17:12)*t;
    if(Math.Abs(joint.Angle-ang)>.01)joint.Angle=ang;
   }
  }
  static ControlTemplate MechanicalReleaseTemplate(){
   var root=new FrameworkElementFactory(typeof(Border));root.SetValue(Border.CornerRadiusProperty,new CornerRadius(4));root.SetValue(Border.BackgroundProperty,Brushes.Transparent);root.SetValue(Border.BorderBrushProperty,new TemplateBindingExtension(Control.BorderBrushProperty));root.SetValue(Border.BorderThicknessProperty,new Thickness(.9));
   var c=new FrameworkElementFactory(typeof(ContentPresenter));c.SetValue(ContentPresenter.HorizontalAlignmentProperty,HorizontalAlignment.Center);c.SetValue(ContentPresenter.VerticalAlignmentProperty,VerticalAlignment.Center);
   root.AppendChild(c);return new ControlTemplate(typeof(Button)){VisualTree=root};
  }
  static ControlTemplate MechanicalKeyTemplate(){
   var root=new FrameworkElementFactory(typeof(Border));root.SetValue(Border.CornerRadiusProperty,new CornerRadius(3));root.SetValue(Border.BackgroundProperty,B("#101512"));root.SetValue(Border.BorderBrushProperty,new TemplateBindingExtension(Control.BorderBrushProperty));root.SetValue(Border.BorderThicknessProperty,new Thickness(.8));root.SetValue(Border.PaddingProperty,new Thickness(.7,.7,.7,1.8));
   var solid=new FrameworkElementFactory(typeof(Border));solid.SetValue(Border.CornerRadiusProperty,new CornerRadius(2));solid.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));solid.SetValue(Border.BorderBrushProperty,B("#727165"));solid.SetValue(Border.BorderThicknessProperty,new Thickness(.45,.55,.3,.2));
   var c=new FrameworkElementFactory(typeof(ContentPresenter));c.SetValue(ContentPresenter.HorizontalAlignmentProperty,HorizontalAlignment.Center);c.SetValue(ContentPresenter.VerticalAlignmentProperty,VerticalAlignment.Center);
   solid.AppendChild(c);root.AppendChild(solid);return new ControlTemplate(typeof(Button)){VisualTree=root};
  }
  static Brush MechanicalKeyBrush(string fill,bool hot){
   var c=B(fill).Color;bool light=c.R>140||c.G>150||c.B>150;
   if(light){double f=hot?1.08:.90;return B(String.Format("#{0:X2}{1:X2}{2:X2}",(byte)Math.Min(255,c.R*f),(byte)Math.Min(255,c.G*f),(byte)Math.Min(255,c.B*f)));}
   return B(hot?"#344248":"#202B31");
  }
 }
}