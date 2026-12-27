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
 public sealed partial class Shell{
  int Radius105{get{return Get10("corners")=="flat"?2:Get10("corners")=="round"?17:9;}}
  int[] NavOrder105(){
   var raw=Get10("nav").Split(',');var order=Enumerable.Range(0,lanes10.Length).ToArray();
   if(raw.Length!=order.Length)return order;var a=new List<int>();int n;
   foreach(var s in raw){if(!int.TryParse(s,out n)||n<0||n>=raw.Length||a.Contains(n))return order;a.Add(n);}return a.ToArray();
  }
  async void Tone105(string id){
   var account=client10.active;
   if(client10.offline||preview)return;
   try{var ct=network.Token;var info=await Api("https://apis.roblox.com/universes/v1/places/"+id+"/universe",ct);
    var tile=Box(Side,0,null);var t=await Api("https://thumbnails.roblox.com/v1/games/icons?universeIds="+info.universeId+"&size=150x150&format=Png&isCircular=false",ct);
    await ArtFor(tile,t.data.First().imageUrl,150,ct);
    if(closing||account!=client10.active||Game95!=id||Get10("atmos")!="on")return;
    var img=new FormatConvertedBitmap((BitmapSource)((ImageBrush)tile.Background).ImageSource,PixelFormats.Bgra32,null,0);
    int w=img.PixelWidth,h=img.PixelHeight;if(w*h>500000)return;byte[] bytes=new byte[w*h*4];img.CopyPixels(bytes,w*4,0);
    long r=0,g=0,b=0,total=0;for(int j=0;j<bytes.Length;j+=64){int weight=1+Math.Abs(bytes[j]-bytes[j+1])+Math.Abs(bytes[j]-bytes[j+2]);r+=bytes[j+2]*weight;g+=bytes[j+1]*weight;b+=bytes[j]*weight;total+=weight;}
    var tones=new[]{new[]{141,223,255},new[]{189,171,255},new[]{255,173,148},new[]{129,241,192}};
    var best=tones.OrderBy(v=>Math.Pow(r/total-v[0],2)+Math.Pow(g/total-v[1],2)+Math.Pow(b/total-v[2],2)).First();
    autoTone105=String.Format("#{0:X2}{1:X2}{2:X2}",best[0],best[1],best[2]);state10=null;Chrome10();
   }catch{}
  }
  MediaPlayer sound105;Window projection105;
  void StopMusic105(){if(sound105!=null){sound105.Close();sound105=null;}}
  static GeometryModel3D Block105(double x,double y,double z,double w,double h,double d,Brush color){
   var mesh=new MeshGeometry3D();for(int i=0;i<8;i++)mesh.Positions.Add(new Point3D(x+((i&1)==0?-w:w)/2,y+((i&2)==0?-h:h)/2,z+((i&4)==0?-d:d)/2));
   foreach(int t in new[]{4,5,7,4,7,6,0,2,3,0,3,1,0,4,6,0,6,2,1,3,7,1,7,5,2,6,7,2,7,3,0,1,5,0,5,4})mesh.TriangleIndices.Add(t);
   mesh.Freeze();var mat=new DiffuseMaterial(color);return new GeometryModel3D(mesh,mat){BackMaterial=mat};
  }
  void Room105(StackPanel b,CancellationToken ct){
   int style;int.TryParse(Get10("room.style"),out style);style=Math.Max(0,Math.Min(7,style));
   var map=new Viewport3D{Height=330,Camera=new PerspectiveCamera(new Point3D(0,4.7,12),new Vector3D(0,-3.95,-12),new Vector3D(0,1,0),71)};
   map.SizeChanged+=delegate{((PerspectiveCamera)map.Camera).FieldOfView=2*Math.Atan(Math.Max(.48,.235*map.ActualWidth/330))*180/Math.PI;};
   var panel=Box(Side,18,map);panel.Background=Sky10(style);var group=new Model3DGroup();var yaw=new AxisAngleRotation3D(new Vector3D(0,1,0),-18);group.Transform=new RotateTransform3D(yaw);
   group.Children.Add(new AmbientLight(Color.FromRgb(153,154,182)));group.Children.Add(new DirectionalLight(Colors.White,new Vector3D(-1,-2,-1)));
   var targets=new Dictionary<Model3D,Action>();var title=T(Account10+"    /    Click a seat, shelf or trophy",14,Tint10,true);
   Action<double,double,double,double,double,double,string,Action> add=(x,y,z,w,h,d,c,act)=>{var model=Block105(x,y,z,w,h,d,B(c));group.Children.Add(model);if(act!=null)targets[model]=act;};
   add(0,-.46,0,7.42,.09,5.24,Tint10,null);
   add(0,-.26,0,7.8,.35,5.6,"#13274E",null);add(0,-.05,0,7.6,.09,5.4,"#264478",null);add(0,.01,0,4,.02,3,"#5F51A8",null);
   var members=space10==null?new string[0]:space10.posts.Where(p=>p.kind=="room"&&p.state=="live"&&p.author!=space10.user).Select(p=>p.author).Distinct().Take(3).ToArray();
   int seat;if(!int.TryParse(Get10("seat","1"),out seat)||seat<0||seat>3)seat=1;
   for(int i=0;i<4;i++){int j=i;double x=i*1.65-2.45;Action sit=()=>{Put10("seat",j.ToString());R10();};
    add(x,.29,-1.35,1.35,.58,1.18,"#203356",sit);add(x,.78,-1.9,1.35,1.32,.23,Tint10,sit);
    bool mine=seat==i;int member=i-(i>seat?1:0);
    if(mine||member<members.Length){
     var name=mine?Account10:members[member];Action who=()=>title.Text=name+"    /    Seat "+(j+1);
     int personStart=group.Children.Count;
     add(x,1.02,-1.25,.7,.9,.57,i%2==0?Green:Gold,who);add(x,1.8,-1.25,.72,.72,.72,"#FFF4CF",who);
     add(x,2.18,-1.25,.84,.12,.84,Side,who);add(x,1.77,-.87,.42,.055,.05,"#DA8668",who);
     foreach(int sign in new[]{-1,1}){add(x+sign*.2,.54,-.74,.34,.29,.78,Side,who);add(x+sign*.2,.54,-.33,.34,.29,.09,Ink,who);add(x+sign*.16,1.84,-.88,.065,.09,.04,Dark,who);add(x+sign*.48,1.04,-1.24,.2,.6,.44,Ink,who);}
     if(Animate&&!preview&&IsActive){
      var landing=new TranslateTransform3D();for(int idx=personStart;idx<group.Children.Count;idx++)group.Children[idx].Transform=landing;
      landing.BeginAnimation(TranslateTransform3D.OffsetYProperty,Ease(.7,0,Standard));
     }
    }
   }
   add(0,.35,.7,2.1,.2,1.12,"#DCA06D",null);add(0,.19,.7,1,.28,.66,Side,null);
   add(0,.74,.7,.15,.68,.15,"#FFBC50",()=>Switch(19));add(0,1.1,.7,.62,.44,.56,"#FFDB78",()=>Switch(19));
   foreach(int sign in new[]{-1,1}){
    add(sign*3,.4,1.4,.74,.8,.71,Side,null);add(sign*3,.84,1.4,.76,.08,.72,Tint10,null);
    add(sign*3,1.16,1.4,.1,.61,.1,Gold,null);add(sign*3,1.53,1.4,.62,.48,.54,"#FFD08F",null);
   }
   int n=0;foreach(var game in opt.Fav.Where(Id10).Take(5)){int index=n++;add(index*.76-1.5,.32,2.22,.62,.64,.23,index%2==0?Accent:Green,()=>Switch(11,game));}
   map.Children.Add(new ModelVisual3D{Content=group});Point start=new Point();double angle=0;
   map.MouseLeftButtonDown+=(s,e)=>{start=e.GetPosition(map);angle=yaw.Angle;map.CaptureMouse();};
   map.MouseMove+=(s,e)=>{if(map.IsMouseCaptured)yaw.Angle=angle+(e.GetPosition(map).X-start.X)*.55;};
   map.MouseLeftButtonUp+=(s,e)=>{map.ReleaseMouseCapture();var p=e.GetPosition(map);if((p-start).Length>4)return;var hit=VisualTreeHelper.HitTest(map,p) as RayMeshGeometry3DHitTestResult;Action act;if(hit!=null&&targets.TryGetValue(hit.ModelHit,out act))act();};
   var identity=Box(Side,28,Logo(23));identity.Height=identity.Width=54;long uid;
   if(long.TryParse(person10.user,out uid)&&uid>0)Pictures(new Dictionary<long,Border>{{uid,identity}},"users",ct);
   var identityRow=Row(identity,Gap(Col(title,T(opt.Fav.Count+" favorites    /    "+person10.store.Keys.Count(x=>x.StartsWith("badge."))+" tracked badges    /    "+members.Length+" recent visitors",12,Muted)),13));
   b.Children.Add(Pair(identityRow,A10("My profile",()=>Switch(20))));b.Children.Add(Gap(panel,0,12,0,10));
   b.Children.Add(new WrapPanel{Children={A10("Backdrop",()=>{Put10("room.style",((style+1)%8).ToString());R10();}),A10("Share room",()=>Share105("room",Account10,style+","+Get10("seat","1"))),A10("Refresh",RefreshSpace105),A10("Local audio",()=>{var path=Pick95("Your audio|*.wav;*.mp3;*.m4a");if(path==null)return;try{StopMusic105();sound105=new MediaPlayer{Volume=.22};sound105.Open(new Uri(path));sound105.Play();}catch{Say10("Audio unavailable.");}}),A10("Stop audio",StopMusic105),A10("Avatar",()=>Switch(16))}});
   b.Children.Add(Wrap("Drag to orbit. Blocks on the front shelf open favorites. Room posts represent recent visitors, not live presence. Audio stays local."));
   if(space10!=null)foreach(var p in space10.posts.Where(x=>x.kind=="room"&&x.state=="live"&&Regex.IsMatch(x.body,"^[0-7],[0-3]$")).Take(6))b.Children.Add(GroupLine(T(p.author+"    /    "+p.title),A10("Visit",()=>{Put10("room.style",p.body.Substring(0,1));Put10("seat",p.body.Substring(2));R10();})));
  }
  void Studio105(StackPanel b,CancellationToken ct){
   Room105(b,ct);var order=NavOrder105();var entries=new WrapPanel();
   for(int i=0;i<order.Length;i++){int index=i;entries.Children.Add(A10("↑  "+labels10[order[i]],()=>{if(index==0)return;int n=order[index];order[index]=order[index-1];order[index-1]=n;Put10("nav",String.Join(",",order));state10=null;R10();},132));}
   Section85(b,"Navigation studio",Wrap("Click to move an entry up one position. Export this layout in Connect."),entries,new WrapPanel{Children={A10("Reset order",()=>{Put10("nav",null);state10=null;R10();}),A10("Square",()=>{Put10("corners","flat");state10=null;R10();}),A10("Pill",()=>{Put10("corners","round");state10=null;R10();}),A10("Colors",()=>Switch(23)),A10("Widget",Widget105)}},
    Field10("Match artwork on game entry",Toggle(Get10("atmos")=="on",v=>{Put10("atmos",v?"on":null);autoTone105=null;if(v&&Id10(Game95))Tone105(Game95);state10=null;Chrome10();})));
  }
  CancellationTokenSource render105;
  void Creator105(StackPanel b,CancellationToken ct){
   var scene=Entry85(Get10("scene","Live"),null,230);var caption=Entry85(Get10("caption"),null,310);
   Action update=()=>{Put10("scene",scene.Text);Put10("caption",caption.Text);if(projection105!=null)projection105.Content=Box(Side,0,Col(T(scene.Text,33,Tint10,true),Wrap(caption.Text)),26);};
   Section85(b,"Broadcast slate",Wrap("Capture this separate window in your streaming software. Review names, chat, mic and private links before switching sources."),Row(scene,caption),
    new WrapPanel{Children={A10("Show slate",()=>{if(preview)return;if(projection105==null){projection105=new Window{Title="BestClient Slate",Width=680,Height=225,Background=B(Side)};projection105.Closed+=delegate{projection105=null;};}update();projection105.Show();}),A10("Break",()=>{scene.Text="Back soon";caption.Text="";update();}),A10("Update",update),A10("Mark",()=>{Put10("marks",Short10(DateTime.Now.ToString("s")+"   "+scene.Text+"\n"+Get10("marks"),3800));Say10("Timestamp saved locally.");}),A10("Recording",()=>Nav(5))}},
    Wrap((recorder==null?"Replay off":"Replay active")+"   /   "+(db.mask?"Privacy mask on":"Privacy mask off")+"\n"+Get10("marks"),130));
   var paths=new string[2];var times=new[]{Entry85("0"),Entry85("0")};var seconds=Entry85("15");var status=Wrap("");
   var view=new StackPanel();for(int i=0;i<2;i++){int j=i;var name=T("No clip selected");view.Children.Add(Row(A10("Angle "+(j+1),()=>{var path=Pick95("MP4|*.mp4");if(ClipSession.Local85(path)){paths[j]=path;name.Text=Short10(Path.GetFileName(path),35);}}),Field10("Start second",times[j]),name));}
   Section85(b,"Squad reel",Wrap("Align the same event in two consenting players’ clips. The side-by-side export uses audio from the first clip. Requires FFmpeg and FFprobe."),view,Row(Field10("Length in seconds",seconds),A10("Export MP4",async()=>{
    if(render105!=null||preview)return;ArmStop();if(!stopKey){Say10("Emergency key is unavailable.");return;}render105=CancellationTokenSource.CreateLinkedTokenSource(ct);var cancel=render105.Token;
    try{var starts=times.Select(t=>double.Parse(t.Text,CultureInfo.InvariantCulture)).ToArray();double len=double.Parse(seconds.Text,CultureInfo.InvariantCulture);
     if(!paths.All(ClipSession.Local85))throw new IOException("Choose two local clips.");var inputs=paths.ToArray();status.Text="Rendering…";var file=await Task.Run(()=>ClipSession.Produce85(ClipSession.Movies,inputs,starts,len,3,80,opt.StorageGB,cancel),cancel);status.Text=file;
    }catch(Exception e){status.Text=Short10(e.Message,165);}finally{render105.Dispose();render105=null;UnregisterStop();}
   })),status);
  }
 }
}
