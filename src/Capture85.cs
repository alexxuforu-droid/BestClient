using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Globalization;
using System.Security.Cryptography;
using Path=System.IO.Path;
namespace Hopline {

 using Windows.Graphics.Imaging;
 using Windows.Media.Ocr;
 using System.Runtime.InteropServices.WindowsRuntime;
 using D=System.Drawing;
 public class Bookmark85 { public string file="", note="", job=""; public long utc; }
 public sealed partial class Shell{
  string guardGame;bool armed85,checking85;int epoch85;
  [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,out Rect4 r);
  [DllImport("user32.dll")]static extern bool MoveWindow(IntPtr h,int x,int y,int w,int height,bool repaint);
  [DllImport("user32.dll")]static extern short GetAsyncKeyState(int k);
  static int[] Region85(string text){
   if(String.IsNullOrWhiteSpace(text))return null;var p=text.Split(',');if(p.Length!=4)return null;var a=new int[4];
   for(int i=0;i<4;i++)if(!int.TryParse(p[i],out a[i])||a[i]<0||a[i]>100)return null;
   return a[2]>0&&a[3]>0&&a[0]+a[2]<=100&&a[1]+a[3]<=100?a:null;
  }
  static IntPtr Player85(){
   IntPtr found=IntPtr.Zero;foreach(var p in Process.GetProcessesByName("RobloxPlayerBeta"))using(p){
    var h=p.MainWindowHandle;uint id;
    if(h!=IntPtr.Zero&&IsWindowVisible(h)&&!IsIconic(h)&&GetWindowThreadProcessId(h,out id)!=0&&id==p.Id){
     if(found!=IntPtr.Zero)return IntPtr.Zero;found=h;
    }
   }return found;
  }
  static D.Rectangle Bounds85(IntPtr h){
   Rect4 r;Point2 pt=new Point2();
   if(h==IntPtr.Zero||!GetClientRect(h,out r)||!ClientToScreen(h,ref pt)||r.r<=0||r.b<=0)throw new IOException("Restore one Roblox window first.");
   return new D.Rectangle(pt.x,pt.y,r.r,r.b);
  }
  Window selector85,reference85;
  void Select85(Fields85 f,int type){
   try{
    var a=Bounds85(Player85());if(selector85!=null)selector85.Close();
    var pad=new Canvas{Background=B("#44152E50")};var rect=Box(Accent,3,null);rect.Opacity=.45;pad.Children.Add(rect);
    var w=selector85=new Window{WindowStyle=WindowStyle.None,AllowsTransparency=true,Background=Brushes.Transparent,ResizeMode=ResizeMode.NoResize,Topmost=true,ShowInTaskbar=false,Content=pad,Width=300,Height=200};
    Point start=new Point();
    w.KeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Escape)w.Close();};
    pad.MouseLeftButtonDown+=(s,e)=>{start=e.GetPosition(pad);pad.CaptureMouse();};
    pad.MouseMove+=(s,e)=>{if(!pad.IsMouseCaptured)return;var m=e.GetPosition(pad);Canvas.SetLeft(rect,Math.Min(start.X,m.X));Canvas.SetTop(rect,Math.Min(start.Y,m.Y));rect.Width=Math.Abs(start.X-m.X);rect.Height=Math.Abs(start.Y-m.Y);};
    pad.MouseLeftButtonUp+=(s,e)=>{
     if(!pad.IsMouseCaptured)return;pad.ReleaseMouseCapture();
     if(rect.ActualWidth>3&&rect.ActualHeight>3){
      var v=String.Join(",",new[]{(int)(Canvas.GetLeft(rect)*100/pad.ActualWidth),(int)(Canvas.GetTop(rect)*100/pad.ActualHeight),Math.Max(1,(int)(rect.Width*100/pad.ActualWidth)),Math.Max(1,(int)(rect.Height*100/pad.ActualHeight))});
      if(Region85(v)!=null){if(type==105){Put10("area105",v);R10();w.Close();return;}if(type==0)f.area=v;else if(type==1)f.counter=v;else f.zones=(f.zones+";"+v).Trim(';');Store85();Redraw(type==2?4:6);}
     }w.Close();
    };
    w.Closed+=delegate{selector85=null;};w.Show();MoveWindow(new System.Windows.Interop.WindowInteropHelper(w).Handle,a.X,a.Y,a.Width,a.Height,true);
   }catch(Exception e){Say85(e.Message);}
  }
  [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr hwnd,uint cmd);
  [DllImport("dwmapi.dll",EntryPoint="DwmGetWindowAttribute")] static extern int Cloak85(IntPtr hwnd,uint a,out int v,int len);
  static D.Rectangle PixelArea85(int[] a,int w,int h){
   if(a==null||w<1||h<1)throw new IOException("Invalid area.");
   int left=(int)((long)w*a[0]/100),top=(int)((long)h*a[1]/100);
   int right=(int)(((long)w*(a[0]+a[2])+99)/100),bottom=(int)(((long)h*(a[1]+a[3])+99)/100);
   return D.Rectangle.FromLTRB(left,top,Math.Min(w,right),Math.Min(h,bottom));
  }
  static void VisibleArea85(IntPtr h,D.Rectangle a){
   if(h==IntPtr.Zero||GetForegroundWindow()!=h)throw new IOException("Keep Roblox in front.");
   using(var left=new D.Region(a))using(var mat=new D.Drawing2D.Matrix()){
    foreach(var screen in System.Windows.Forms.Screen.AllScreens)left.Exclude(screen.Bounds);
    if(left.GetRegionScans(mat).Length>0)throw new IOException("Move the selected area fully onto a display.");
   }
   var seen=new HashSet<IntPtr>();
   for(IntPtr above=GetWindow(h,3);above!=IntPtr.Zero;above=GetWindow(above,3)){
    if(!seen.Add(above)||seen.Count>1024)throw new IOException("Window stack changed; try again.");
    if(!IsWindowVisible(above)||IsIconic(above))continue;
    int invisible;Rect4 rr;
    if(Cloak85(above,14,out invisible,4)==0&&invisible!=0)continue;
    if(!GetWindowRect(above,out rr))throw new IOException("Unable to verify an overlapping window.");
    if(a.IntersectsWith(D.Rectangle.FromLTRB(rr.l,rr.t,rr.r,rr.b)))throw new IOException("A window covers the selected area. Move or hide it first.");
   }
  }
  static D.Bitmap Grab85(string region){
   var h=Player85();var bounds=Bounds85(h);var a=PixelArea85(Region85(region),bounds.Width,bounds.Height);
   a.Offset(bounds.Left,bounds.Top);if(a.Width<4||a.Height<4||(long)a.Width*a.Height>24000000)throw new IOException("Resize the selection.");
   VisibleArea85(h,a);var b=new D.Bitmap(a.Width,a.Height,D.Imaging.PixelFormat.Format32bppArgb);
   try{using(var g=D.Graphics.FromImage(b))g.CopyFromScreen(a.Left,a.Top,0,0,b.Size);
    if(Bounds85(h)!=bounds)throw new IOException("Roblox moved during capture.");VisibleArea85(h,a);return b;
   }catch{b.Dispose();throw;}
  }
  static async Task<string> OCR85(D.Bitmap b){
   var o=OcrEngine.TryCreateFromUserProfileLanguages();if(o==null)throw new IOException("Install a Windows OCR language.");
   if(b.Width>OcrEngine.MaxImageDimension||b.Height>OcrEngine.MaxImageDimension)throw new IOException("Select a smaller area.");
   byte[] raw=new byte[b.Width*b.Height*4];var data=b.LockBits(new D.Rectangle(0,0,b.Width,b.Height),D.Imaging.ImageLockMode.ReadOnly,D.Imaging.PixelFormat.Format32bppArgb);
   try{for(int row=0;row<b.Height;row++)Marshal.Copy(IntPtr.Add(data.Scan0,row*data.Stride),raw,row*b.Width*4,b.Width*4);}finally{b.UnlockBits(data);}
   using(var img=SoftwareBitmap.CreateCopyFromBuffer(raw.AsBuffer(),BitmapPixelFormat.Bgra8,b.Width,b.Height,BitmapAlphaMode.Ignore))return (await o.RecognizeAsync(img)).Text;
  }
  static Task<string> Scan85(string area){return Task.Run(async ()=>{using(var b=Grab85(area))return await OCR85(b);});}
  int sampleTicket85;
  async void ReadGuardSample85(Fields85 f){
   int ticket=++sampleTicket85,epoch=epoch85;string region=f.area,expected=place;
   Say85("Switch to Roblox within 8 seconds to read the selected area.");
   try{
    for(int i=0;i<32;i++){
     if(closing||ticket!=sampleTicket85||epoch!=epoch85||place!=expected)return;
     var h=Player85();if(h!=IntPtr.Zero&&h==GetForegroundWindow()){
      var result=await Scan85(region);if(!closing&&ticket==sampleTicket85&&epoch==epoch85)Say85(String.IsNullOrWhiteSpace(result)?"No readable text in this region.":result);
      return;
     }await Task.Delay(250);
    }if(!closing&&ticket==sampleTicket85)Say85("Sample canceled: Roblox wasn't in front.");
   }catch(Exception e){if(!closing&&ticket==sampleTicket85)Say85(e.Message);}
  }
  static string GuardReason85(string phrases,string text){
   var words=(phrases??"").Split(',').Select(w=>w.Trim()).Where(w=>w.Length>0).ToArray();
   if(words.Length==0)return "No guard phrases configured";
   if(String.IsNullOrWhiteSpace(text))return "No readable text";
   var norm=Regex.Replace(text.Trim(),@"\s+"," ");
   var match=words.FirstOrDefault(w=>norm.IndexOf(Regex.Replace(w,@"\s+"," "),StringComparison.OrdinalIgnoreCase)>=0);
   if(match==null)return null;
   var pos=norm.IndexOf(Regex.Replace(match,@"\s+"," "),StringComparison.OrdinalIgnoreCase);
   var start=Math.Max(0,pos-12);
   return "Matched: "+norm.Substring(start,Math.Min(80,norm.Length-start));
  }
  long nextEarly85;
  static bool PreflightDue85(long now,long deadline,long next){return now>=next&&deadline>now&&deadline-now<=5000;}
  void PulseGuard85(){
   if(!preview&&armed85&&!checking85&&ScheduledHop&&PreflightDue85(Now,run.Due,nextEarly85)){
    nextEarly85=Now+1400;Guard85(false);
   }
  }
  bool Hold85(){
   if(Missing85()){run.Due=Now+6000;Notify8("Waiting for squad members");return true;}
   if(!armed85)return false;
   if(!checking85)Guard85(true);return true;
  }
  async void Guard85(bool final){
   checking85=true;var gen=run.Generation;var deadline=run.Due;var f=Field85(guardGame);var region=f.area;var phrases=f.guard;var epoch=epoch85;var target=guardGame;string reason=null;
   try{
    if(guardGame!=place||!InGame||live.place!=guardGame)throw new IOException("Guard game changed.");
    reason=GuardReason85(phrases,await Scan85(region));
   }catch(Exception e){reason=e.Message;}finally{checking85=false;}
   if(closing||!armed85||epoch!=epoch85||gen!=run.Generation||deadline!=run.Due||!ScheduledHop)return;
   if(guardGame!=target||target!=place||!InGame||live.place!=target||f.area!=region||f.guard!=phrases)reason="Guard settings or game changed";
   if(!final&&(reason==null||!reason.StartsWith("Matched: ",StringComparison.Ordinal)))return;
   if(reason!=null){StopAuto("Guard held   /   "+reason,true);Notify8("Hop held   /   "+reason);}
   else if(final&&Now>=deadline&&(!busy||HasQueue)&&run.Valid(live)&&!Missing85())Request(null);
  }
  Fields85 farm85;string route85,game85,jobFarm;double gain85,base85=-1;long nextRead85,prevRead85;int seconds85,farmTicket85;bool reading85;
  void StartFarm(Fields85 f){
   Enable85();if(!active85||Region85(f.counter)==null){Say85("Check the counter area and stop key.");return;}
   farmTicket85++;farm85=f;game85=place;route85=String.IsNullOrWhiteSpace(f.method)?"Unlabelled route":f.method.Trim();gain85=seconds85=0;base85=-1;nextRead85=0;jobFarm=null;Say85("Tracking while Roblox is in front.");
  }
  string Rate85(){
   double rate=3600*gain85/Math.Max(seconds85,1),goal;
   return route85+"    /    +"+gain85.ToString("0.#")+"    ·    "+(rate/60).ToString("0.#")+"/min    ·    "+rate.ToString("0.#")+"/h    ·    "+Duration(seconds85)+
   (base85>=0&&rate>0&&Counter85(farm85.goal,out goal)&&goal>base85?"    ETA "+Duration((int)Math.Min(int.MaxValue,(goal-base85)*3600/rate)):"");
  }
  void FinishFarm(){if(farm85==null)return;if(seconds85>0){if(farm85.results==null)farm85.results=new List<string>();farm85.results.Insert(0,Rate85());farm85.results=farm85.results.Take(20).ToList();Store85();}farm85=null;farmTicket85++;}
  static bool Counter85(string text,out double n){
   n=0;if(String.IsNullOrWhiteSpace(text)||text.Length>150)return false;
   var m=Regex.Match(text.Trim(),@"^(?:[^\d.,$+\-]*[:=]?\s*)?[$+]?\s*((?:[0-9]{1,3}(?:,[0-9]{3})+|[0-9]{1,15})(?:\.[0-9]{1,6})?)\s*([KMB]?)$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
   if(!m.Success||!double.TryParse(m.Groups[1].Value,NumberStyles.AllowDecimalPoint|NumberStyles.AllowThousands,CultureInfo.InvariantCulture,out n))return false;
   switch(m.Groups[2].Value.ToUpperInvariant()){case "K":n*=1e3;break;case "M":n*=1e6;break;case "B":n*=1e9;break;}
   return n<=9007199254740991d;
  }
  async void ReadFarm(){
   if(!InGame||live.place!=game85||Locked||!playerFocused){base85=-1;return;}
   if(reading85||Now<nextRead85)return;
   reading85=true;nextRead85=Now+10000;var f=farm85;var j=live.job;int ticket=farmTicket85;
   try{
    var text=await Scan85(f.counter);double n;
    if(farm85!=f||ticket!=farmTicket85||!InGame||live.job!=j||live.place!=game85||Locked||!playerFocused||closing)return;
    if(!Counter85(text,out n))throw new IOException();
    if(base85>=0&&jobFarm==j&&Now-prevRead85<16000){gain85+=Math.Max(0,n-base85);seconds85+=(int)((Now-prevRead85)/1000);}
    jobFarm=j;base85=n;prevRead85=Now;Say85(Rate85());
   }catch{if(farm85==f&&ticket==farmTicket85&&!closing){base85=-1;Say85("Counter unreadable. Select one number, such as 12,450 or 12.4K.");}}finally{reading85=false;}
  }
  void Reference85(StackPanel b,Fields85 f){
   var text=Entry85(f.note,v=>f.note=v,610);text.AcceptsReturn=true;text.Height=76;text.TextWrapping=TextWrapping.Wrap;
   Section85(b,"Pin a reference",Wrap("Type notes, a checklist or a recipe. Choose a local image or save a screenshot. The overlay appears at the upper right. Ctrl+Alt+I shows it until you release I."),
    Label85("Reference notes",text),Row(Go("Choose image",()=>{var d=new Microsoft.Win32.OpenFileDialog{Filter="Images|*.png;*.jpg;*.jpeg;*.bmp"};if(d.ShowDialog(this)==true){f.image=d.FileName;Store85();Redraw(6);}},142),Gap(Act("Remove image",()=>{f.image="";Store85();Redraw(6);},145),8),Gap(Act("Pin / hide",()=>Overlay85(false)),8),Gap(Entry85(f.opacity.ToString(),v=>{int i;if(int.TryParse(v,out i)&&i>=15&&i<=100)f.opacity=i;},72),8),Gap(T("opacity %",13,Muted),8)),
    Wrap("Reference image   /   "+Path.GetFileName(f.image)));
   var note=Entry85(f.bookmarkNote,v=>f.bookmarkNote=v,520);
   Section85(b,"Session bookmarks",Wrap("Write a reminder, switch to Roblox, then press Ctrl+Alt+P. The latest 12 bookmarks per game include a local screenshot, server and time. Configured privacy zones are hidden; keep other windows away."),Label85("Bookmark note",note));
   foreach(var saved in (f.bookmarks??new List<Bookmark85>()).Where(x=>x!=null).Take(12)){
    string stamp;try{stamp=new DateTime(saved.utc,DateTimeKind.Utc).ToLocalTime().ToString("MMM d, HH:mm");}catch{stamp="Unknown time";}
    b.Children.Add(GroupLine(Wrap(stamp+"  /  "+(String.IsNullOrWhiteSpace(saved.note)?"No note":saved.note)+"\nServer: "+saved.job),Act("View",()=>ShowBookmark85(saved),82)));
   }
  }
  static string BookmarkPath85(string dir,string file){
   if(String.IsNullOrWhiteSpace(file)||!Regex.IsMatch(file,@"^snap-[0-9a-f]{32}\.jpg$"))return null;
   return Path.Combine(dir,file);
  }
  void ShowBookmark85(Bookmark85 saved){
   var path=BookmarkPath85(history.folder,saved.file);
   if(path==null||!File.Exists(path)){Say85("Bookmark image not available.");return;}
   try{
    var src=new BitmapImage();src.BeginInit();src.CacheOption=BitmapCacheOption.OnLoad;src.DecodePixelWidth=1280;src.UriSource=new Uri(path);src.EndInit();
    new Window{Owner=this,Title="Session bookmark",Width=720,Height=440,Background=B(Card),Content=new Image{Source=src,Stretch=Stretch.Uniform},WindowStartupLocation=WindowStartupLocation.CenterOwner}.Show();
   }catch{Say85("Could not open this bookmark.");}
  }
  static void MaskBookmark85(D.Bitmap b,string regions){
   if(String.IsNullOrWhiteSpace(regions))return;
   using(var g=D.Graphics.FromImage(b))foreach(var v in regions.Split(new[]{';'},StringSplitOptions.RemoveEmptyEntries)){
    var a=Region85(v);if(a==null)throw new IOException("Fix invalid privacy zone before saving.");g.FillRectangle(D.Brushes.Black,PixelArea85(a,b.Width,b.Height));
   }
  }
  bool savingBookmark85;
  async void Frame85(){
   if(closing||preview||savingBookmark85)return;
   if(!InGame||!playerFocused){Say85("Focus a confirmed Roblox session to save a bookmark.");return;}
   var id=live.place;var job=live.job;var f=Field85(id);var note=f.bookmarkNote??"";var zones=f.zones;
   string file="snap-"+Guid.NewGuid().ToString("N")+".jpg", path=BookmarkPath85(history.folder,file);
   var stamp=DateTime.UtcNow.Ticks;int epoch=epoch85;bool saved=false;savingBookmark85=true;
   try{
    await Task.Run(()=>{using(var b=Grab85("0,0,100,100")){MaskBookmark85(b,zones);using(var stream=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))b.Save(stream,D.Imaging.ImageFormat.Jpeg);}});
    if(closing||epoch85!=epoch||!InGame||live.place!=id||live.job!=job)return;
    var list=new List<Bookmark85>(f.bookmarks??new List<Bookmark85>());list.Insert(0,new Bookmark85{file=file,job=job,utc=stamp,note=note});
    var old=f.bookmarks;f.bookmarks=list.Take(12).ToList();
    try{AtomicJson(path85,kit);saved=true;}catch{f.bookmarks=old;throw;}
    foreach(var item in list.Skip(12)){var stale=item==null?null:BookmarkPath85(history.folder,item.file);if(stale!=null&&stale!=path)try{File.Delete(stale);}catch{}}
    Notify8("Saved session bookmark");if(shown85[1])Redraw(6);
   }catch(Exception e){if(!closing)Say85("Bookmark not saved: "+e.Message);}
   finally{if(!saved)try{File.Delete(path);}catch{}savingBookmark85=false;}
  }
  void CloseRef(){if(reference85!=null)reference85.Close();if(selector85!=null)selector85.Close();}
  [DllImport("user32.dll",EntryPoint="SetWindowPos")]
  static extern bool PlaceRef85(IntPtr window,IntPtr after,int x,int y,int cx,int cy,uint flags);
  static void AlignRef85(Window w,IntPtr h,D.Rectangle a){
   Rect4 own;if(!GetWindowRect(h,out own))return;
   var inset=Math.Min(18,Math.Min(a.Width/12,a.Height/12));
   int x=Math.Max(a.Left,a.Right-(own.r-own.l)-inset),y=Math.Max(a.Top,Math.Min(a.Bottom-(own.b-own.t),a.Top+3*inset));
   if(own.l!=x||own.t!=y)PlaceRef85(h,IntPtr.Zero,x,y,0,0,0x15);
  }
  void Overlay85(bool hold){
   if(reference85!=null){if(!hold)CloseRef();return;}
   try{
    var id=InGame?live.place:place;if(!Num85(id))throw new IOException();var player=Player85();var area=Bounds85(player);
    var f=Field85(id);var p=new StackPanel();
    if(!String.IsNullOrWhiteSpace(f.image)&&!f.image.StartsWith(@"\\")&&File.Exists(f.image)&&new FileInfo(f.image).Length<30000000){
     var img=new BitmapImage();img.BeginInit();img.CacheOption=BitmapCacheOption.OnLoad;img.DecodePixelWidth=480;img.UriSource=new Uri(f.image);img.EndInit();p.Children.Add(new Image{Source=img,MaxHeight=390});
    }
    p.Children.Add(Wrap(String.IsNullOrWhiteSpace(f.note)&&p.Children.Count==0?"No reference set for this game.":f.note??"",230));Enable85();if(!active85)return;
    var w=reference85=new Window{WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,Width=340,SizeToContent=SizeToContent.Height,AllowsTransparency=true,Background=Brushes.Transparent,Topmost=true,ShowActivated=false,ShowInTaskbar=false,Content=Box(Card,12,p,14),Opacity=f.opacity/100d};
    var clock=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(hold?60:350)};
    var parentH=new System.Windows.Interop.WindowInteropHelper(this).Handle;
    IntPtr ownH=IntPtr.Zero;
    clock.Tick+=delegate{
     try{IntPtr focus=GetForegroundWindow();if(closing||hold&&GetAsyncKeyState(73)>=0||(InGame?live.place:place)!=id||
       !IsWindowVisible(player)||IsIconic(player)||focus!=player&&focus!=parentH){w.Close();return;}AlignRef85(w,ownH,Bounds85(player));}
     catch{w.Close();}
    };
    w.Closed+=delegate{clock.Stop();if(reference85==w)reference85=null;};w.Show();Transparent(w,true);
    ownH=new System.Windows.Interop.WindowInteropHelper(w).Handle;AlignRef85(w,ownH,area);clock.Start();
   }catch{Say85("Restore Roblox and check the reference file.");}
  }

  bool reset85,lowered85;string applied85;int appliedPid;float original85;
  static D.Rectangle FitWindow85(string layout,D.Rectangle[] monitors){
   if(String.IsNullOrEmpty(layout)||monitors==null||monitors.Length==0)return D.Rectangle.Empty;
   var bits=layout.Split(',');var n=new int[4];if(bits.Length!=4)return D.Rectangle.Empty;
   for(int i=0;i<4;i++)if(!int.TryParse(bits[i],NumberStyles.Integer,CultureInfo.InvariantCulture,out n[i])||Math.Abs((long)n[i])>100000)return D.Rectangle.Empty;
   if(n[2]<160||n[3]<100)return D.Rectangle.Empty;
   var old=new D.Rectangle(n[0],n[1],n[2],n[3]);
   var screen=monitors.First();long best=0;
   foreach(var m in monitors){var hit=D.Rectangle.Intersect(m,old);long size=(long)hit.Width*hit.Height;if(size>best){best=size;screen=m;}}
   int w=Math.Min(old.Width,screen.Width),h=Math.Min(old.Height,screen.Height);
   int x=best==0?screen.Left+(screen.Width-w)/2:Math.Max(screen.Left,Math.Min(screen.Right-w,old.X));
   int y=best==0?screen.Top+(screen.Height-h)/2:Math.Max(screen.Top,Math.Min(screen.Bottom-h,old.Y));
   return new D.Rectangle(x,y,w,h);
  }
  void Remember85(Fields85 f){
   Rect4 v;var h=Player85();if(h==IntPtr.Zero||!GetWindowRect(h,out v)){Say85("Restore Roblox first.");return;}
   f.layout=String.Join(",",v.l,v.t,v.r-v.l,v.b-v.t);f.restore=true;Store85();Say85("Window saved.");Redraw(6);
  }
  void RestoreAudio(){if(lowered85)try{Sound85.Set(appliedPid,original85);}catch{}lowered85=false;applied85=null;}
  void Apply85(){
   string id=pendingPlace!=null&&pending!=null?pendingPlace:InGame?live.place:null;Fields85 f;
   bool loading=pending!=null;
   if(lowered85&&(!loading||id!=applied85))RestoreAudio();
   if(id==null||!Data85.games.TryGetValue(id,out f)||!f.restore&&f.volume<0&&!f.quiet)return;
   if(!reset85&&applied85==id&&loading==lowered85&&!loading&&lastWindow==live.job)return;
   try{
    IntPtr h=Player85();uint pid;if(h==IntPtr.Zero||GetWindowThreadProcessId(h,out pid)==0)return;
    if(loading){
     if(f.quiet&&!lowered85){
      float prev=Sound85.Set((int)pid,-2);if(prev<0)return;original85=prev;appliedPid=(int)pid;lowered85=true;applied85=id;
     }return;
    }
    if(f.restore&&f.layout!=""){
     var screens=System.Windows.Forms.Screen.AllScreens.OrderByDescending(x=>x.Primary).Select(x=>x.WorkingArea).ToArray();
     var r=FitWindow85(f.layout,screens);if(!r.IsEmpty)MoveWindow(h,r.Left,r.Top,r.Width,r.Height,true);
    }
    if(f.volume>=0&&Sound85.Set((int)pid,f.volume/100f)<0)return;
    lastWindow=live.job;applied85=id;reset85=false;
   }catch{}
  }
  string lastWindow;
 }
 static partial class Sound85{
  [ComImport,Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface Manager{void A();void B();void GetSessionEnumerator(out Sessions list);}
  [ComImport,Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface Sessions{void Count(out int n);void Get(int i,[MarshalAs(UnmanagedType.IUnknown)]out object c);}
  [ComImport,Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface Control{void State();void Display();void SetDisplay();void Icon();void SetIcon();void Group();void SetGroup();void Register();void Unregister();void Id();void Instance();void Pid(out uint p);}
  [ComImport,Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface Volume{void SetMasterVolume(float n,ref Guid context);void GetMasterVolume(out float n);void SetMute([MarshalAs(UnmanagedType.Bool)]bool mute,ref Guid context);void GetMute([MarshalAs(UnmanagedType.Bool)]out bool mute);}
  public static float Set(int pid,float target){
   using(var p=Process.GetProcessById(pid))if(p.ProcessName!="RobloxPlayerBeta")return -1;
   var bag=new Stack<object>();try{
    var list=(IDevices)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")));bag.Push(list);IDevice device;
    Marshal.ThrowExceptionForHR(list.GetDefaultAudioEndpoint(0,1,out device));bag.Push(device);
    var guid=typeof(Manager).GUID;object m;Marshal.ThrowExceptionForHR(device.Activate(ref guid,23,IntPtr.Zero,out m));bag.Push(m);Sessions sessions;
    ((Manager)m).GetSessionEnumerator(out sessions);bag.Push(sessions);int n;sessions.Count(out n);
    for(int i=0;i<n;i++){object x;sessions.Get(i,out x);bag.Push(x);uint owner;((Control)x).Pid(out owner);if(owner!=pid)continue;
     float prev;((Volume)x).GetMasterVolume(out prev);var context=Guid.Empty;((Volume)x).SetMasterVolume(target<0?prev*.1f:target,ref context);return prev;
    }return -1;
   }finally{foreach(var o in bag)Marshal.ReleaseComObject(o);}
  }
 }
}
