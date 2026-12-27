using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Globalization;
using System.Web.Script.Serialization;
using System.Text;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Windows.Media.Imaging;
using Path=System.IO.Path;
using System.Windows.Input;
using System.Net.Http;
using System.Windows.Media.Media3D;
namespace Hopline {

 public static class Mesh10{
  static double Coord(string value){double v;if(!double.TryParse(value,NumberStyles.Float,CultureInfo.InvariantCulture,out v)||double.IsNaN(v)||Math.Abs(v)>1000000)throw new FormatException();return v;}
  public static MeshGeometry3D Read(string raw){
   var mesh=new MeshGeometry3D();var pts=mesh.Positions;var indices=mesh.TriangleIndices;
   using(var reader=new StringReader(raw)){
    string line;while((line=reader.ReadLine())!=null){
     if(!line.StartsWith("v ")&&!line.StartsWith("f "))continue;
     if(line.Length>4096||pts.Count>150000||indices.Count>600000)throw new InvalidDataException();
     var f=line.Split(new[]{' ','\t'},StringSplitOptions.RemoveEmptyEntries);
     if(f[0]=="v")pts.Add(new Point3D(Coord(f[1]),Coord(f[2]),Coord(f[3])));
     else{
      int first=0,prev=0;
      for(int i=1;i<f.Length;i++){
       int a=int.Parse(f[i].Split('/')[0]);a=a<0?pts.Count+a:a-1;if(a<0||a>=pts.Count)throw new InvalidDataException();
       if(i==1)first=a;
       if(i>=3){indices.Add(first);indices.Add(prev);indices.Add(a);}prev=a;
      }
     }
    }
   }
   if(indices.Count==0)throw new InvalidDataException();
   Rect3D bounds=mesh.Bounds;double length=Math.Max(bounds.SizeX,Math.Max(bounds.SizeY,bounds.SizeZ));if(length<.00001)throw new InvalidDataException();
   var center=new Point3D(bounds.X+bounds.SizeX/2,bounds.Y+bounds.SizeY/2,bounds.Z+bounds.SizeZ/2);
   for(int i=0;i<pts.Count;i++){var v=(pts[i]-center)*(3/length);pts[i]=new Point3D(v.X,v.Y,v.Z);}
   mesh.Freeze();return mesh;
  }
 }
 public sealed partial class Shell{
  string modelUrl10,modelOwner10;
  async void BindAccount10(TextBlock state){
   var browser=accountView;if(browser==null||browser.CoreWebView2==null||!Official(browser.CoreWebView2.Source))return;
   var web=browser.CoreWebView2;var ct=screen.Token;var key="bc"+Guid.NewGuid().ToString("N");var json=new JavaScriptSerializer();
   try{
    state.Text="Checking profile…";
    await web.ExecuteScriptAsync(@"(async k=>{try{const me=await(await fetch('https://users.roblox.com/v1/users/authenticated',{credentials:'include'})).json();if(!Number.isSafeInteger(me.id)||me.id<1)throw Error();let url='';try{let r=await fetch('https://thumbnails.roblox.com/v1/users/avatar-3d?userId='+me.id,{credentials:'include'});if(r.ok)url=(await r.json()).imageUrl||''}catch{}window[k]={id:String(me.id),name:me.name,imageUrl:url}}catch{window[k]=false}finally{setTimeout(()=>delete window[k],15000)}})('"+key+"')");
    for(int n=0;n<45;n++){
     await Task.Delay(250,ct);if(accountView!=browser||!Official(web.Source))return;
     var raw=await web.ExecuteScriptAsync("window['"+key+"']");ct.ThrowIfCancellationRequested();
     if(raw=="null")continue;
     var u=json.Deserialize<Item>(raw);if(u==null||!Id10(u.id))break;
     person10.name=Short10(u.name,24);person10.user=db.user=modelOwner10=u.id;modelUrl10=u.imageUrl;
     Save();state10=null;Chrome10();state.Text=person10.name+" linked";return;
    }state.Text="Sign in first.";
   }catch{if(!ct.IsCancellationRequested)state.Text="Check Roblox sign-in.";}
  }
  static string CDN10(string path){
   Uri uri;
   if(Uri.TryCreate(path,UriKind.Absolute,out uri)&&uri.Scheme=="https"&&uri.IsDefaultPort&&uri.Host.EndsWith(".rbxcdn.com",StringComparison.OrdinalIgnoreCase)&&uri.UserInfo=="")return uri.AbsoluteUri;
   if(!Regex.IsMatch(path??"",@"^[A-Za-z0-9_-]{20,128}$"))throw new InvalidDataException();
   int n=31;foreach(char ch in path.Take(32))n^=ch;
   return "https://t"+(n%8)+".rbxcdn.com/"+path;
  }
  async Task Avatar10(StackPanel body,string user,CancellationToken ct){
   var scene=new Viewport3D{Height=337,ClipToBounds=true};
   var bg=Box("#101C32",17,scene);var canvas=Box(Side,17,Logo(45));canvas.Height=337;
   var host=new Border{Child=canvas};var status=Wrap("A 3D mesh uses studio lighting. Imported OBJ geometry is displayed without textures.");
   long uid;if(long.TryParse(user,out uid)&&uid>0)Pictures(new Dictionary<long,Border>{{uid,canvas}},"avatar",ct);
   var yaw=new AxisAngleRotation3D(new Vector3D(0,1,0),0);var pitch=new AxisAngleRotation3D(new Vector3D(1,0,0),0);
   var camera=new PerspectiveCamera(new Point3D(0,0,5),new Vector3D(0,0,-1),new Vector3D(0,1,0),45);
   scene.Camera=camera;var key=new DirectionalLight(Colors.White,new Vector3D(-1,-1,-2));var group=new Model3DGroup();
   group.Children.Add(key);group.Children.Add(new AmbientLight(Color.FromRgb(79,96,134)));scene.Children.Add(new ModelVisual3D{Content=group});
   Action<MeshGeometry3D> draw=m=>{
    var transform=new Transform3DGroup();transform.Children.Add(new RotateTransform3D(yaw));transform.Children.Add(new RotateTransform3D(pitch));
    var mat=new DiffuseMaterial(B("#BDE5FF"));var model=new GeometryModel3D(m,mat){BackMaterial=mat,Transform=transform};
    if(group.Children.Count>2)group.Children.RemoveAt(2);group.Children.Add(model);host.Child=bg;status.Text="Drag to rotate. Scroll to zoom. Geometry preview.";
   };
   Point prior=new Point();bg.MouseLeftButtonDown+=(s,e)=>{prior=e.GetPosition(bg);bg.CaptureMouse();};bg.MouseLeftButtonUp+=delegate{bg.ReleaseMouseCapture();};
   bg.MouseMove+=(s,e)=>{if(bg.IsMouseCaptured){var p=e.GetPosition(bg);yaw.Angle+=p.X-prior.X;pitch.Angle=Math.Max(-85,Math.Min(85,pitch.Angle+p.Y-prior.Y));prior=p;}};
   bg.PreviewMouseWheel+=(s,e)=>{camera.FieldOfView=Math.Min(85,Math.Max(12,camera.FieldOfView-e.Delta/30d));e.Handled=true;};
   var local=A10("Open OBJ",async()=>{
    string f=Pick95("Wavefront|*.obj");if(f==null)return;
    try{if(new FileInfo(f).Length>12000000)throw new IOException();var mesh=await Task.Run(()=>Mesh10.Read(File.ReadAllText(f)),ct);if(!ct.IsCancellationRequested)draw(mesh);}catch{status.Text="Choose a valid OBJ up to 12 MB.";}
   });
   var right=Col(T("Studio light",19,Ink,true),Gap(status,0,8,0,16),Row(A10("Day",()=>{bg.Background=B("#182943");key.Color=Colors.White;}),A10("Dusk",()=>{bg.Background=B("#281731");key.Color=Colors.PeachPuff;})),Gap(Row(A10("Front",()=>{pitch.Angle=yaw.Angle=0;camera.FieldOfView=45;}),A10("Turn",()=>yaw.Angle+=45)),0,9),Gap(Row(local,A10("Roblox editor",()=>External("my/avatar"))),0,9));
   body.Children.Add(GridOf(true,new double[]{-5,-4},host,Gap(right,24)));
   var query=Entry85(user);Section85(body,"Profile",Row(query,A10("Portrait",()=>{if(Id10(query.Text))Switch(16,query.Text);}),A10("Link login",()=>Switch(2)),A10("Inventory",()=>Switch(17,user))));

   if(user!=modelOwner10||String.IsNullOrEmpty(modelUrl10)||client10.offline||preview)return;
   try{
    var manifest=await Api(CDN10(modelUrl10),ct);
    using(var resp=await net.GetAsync(CDN10(manifest.obj),ct)){
     resp.EnsureSuccessStatusCode();string raw=await resp.Content.ReadAsStringAsync();
     var mesh=await Task.Run(()=>Mesh10.Read(raw),ct);ct.ThrowIfCancellationRequested();draw(mesh);
    }
   }catch{status.Text="3D unavailable. Use Link profile in Friends to refresh access, or open an OBJ.";}
  }
  void World10(StackPanel body,List<Item> games){
   if(games.Count==0){body.Children.Add(Wrap("Load discovery results first."));return;}
   int focus=0;var map=new Canvas{Width=850,Height=415,Background=B("#0A152B"),ClipToBounds=true};double angle=0,tilt=.42;
   var legend=Wrap("");Action redraw=null;
   redraw=()=>{
    map.Children.Clear();var center=games[focus];var tags=Text10(center).ToLowerInvariant().Split(' ').Where(x=>x.Length>=5).Take(12).ToArray();
    Func<Item,string> relation=i=>!String.IsNullOrEmpty(center.creatorName)&&center.creatorName==i.creatorName?"creator":!String.IsNullOrEmpty(i.genreL1)&&i.genreL1==center.genreL1?"genre":tags.Any(t=>Has10(i.name,t))?"keyword":"";
    var set=games.Where(x=>x!=center&&relation(x)!="").Take(10).ToArray();
    legend.Text=set.Length+" connections by creator, genre or title. Drag to orbit. Choose a node to recenter or the middle to open.";
    Action<Item,double,double,double,string> node=(x,a,b,z,tag)=>{
     double scale=720/(720+z);double left=425+a*scale,top=207+b*scale;
     if(x!=center)map.Children.Add(new System.Windows.Shapes.Line{X1=425,Y1=207,X2=left,Y2=top,Stroke=B("#31578B"),StrokeThickness=1.5});
     var btn=Btn(Col(T(Short10(x.name,18),13,x==center?Dark:Ink,true),T(tag,11,x==center?Dark:Muted)),144,54,x==center?Accent:Slate,x.name,()=>{if(x==center)Game10(x);else{focus=games.IndexOf(x);redraw();}},14);
     btn.ContextMenu=GameMenu10(x);Canvas.SetLeft(btn,left-72);Canvas.SetTop(btn,top-27);Panel.SetZIndex(btn,500-(int)z);map.Children.Add(btn);
    };
    for(int j=0;j<set.Length;j++){double a=angle+j*Math.PI*2/set.Length;node(set[j],263*Math.Cos(a),156*Math.Sin(a)*Math.Cos(tilt),210*Math.Sin(a)*Math.Sin(tilt),relation(set[j]));}
    node(center,0,0,-230,"Open experience");
   };redraw();
   Point p=new Point();map.MouseLeftButtonDown+=(s,e)=>{p=e.GetPosition(map);map.CaptureMouse();};map.MouseLeftButtonUp+=delegate{map.ReleaseMouseCapture();};
   map.MouseMove+=(s,e)=>{if(map.IsMouseCaptured){var next=e.GetPosition(map);angle+=(next.X-p.X)*.008;tilt=Math.Max(-1,Math.Min(1,tilt+(next.Y-p.Y)*.008));p=next;redraw();}};
   Section85(body,"Relationship explorer",legend,new Viewbox{Child=map},A10("Next center",()=>{focus=(focus+1)%games.Count;redraw();}));
  }
 }

}
