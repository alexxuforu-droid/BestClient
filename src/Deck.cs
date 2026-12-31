using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using D=System.Drawing;
using F=System.Windows.Forms;
using Host=System.Windows.Forms.Integration.WindowsFormsHost;
namespace Hopline {
public sealed partial class Shell {
 readonly System.Collections.Generic.List<Host> surfaces=new System.Collections.Generic.List<Host>();
 FrameworkElement Navigation(){
  int[] tabs={0,6,4,5,1,2,3,7};string[] names={"Servers","Orbit 3D","Tools","Replay","Library","History","Settings","Home"};
  var nav=Row();globalNavTabs.Clear();
  for(int n=0;n<tabs.Length;n++){
   int id=tabs[n];bool active=view==id;string c=active?Accent:Muted;
   var text=Row(Glyph(symbols[id],14,id==5&&recorder!=null?Error:id==4&&clicking?Green:c),Gap(T(names[n],12.2,c,true),7));
   var tab=Btn(text,GlobalNavWidths[n],41,Ghost,names[n],()=>{if(id==7)Switch(0);else Nav(id);},6);tab.ContextMenu=Menu10("Open in new tab",()=>NewTab10(id==7?0:-id-1,""));globalNavTabs.Add(tab);
   nav.Children.Add(GridOf(false,new double[]{41,3},tab,Gap(Box(active?Accent:Ghost,1,null),6,0,6)));
  }
  var mini=Btn(Row(Glyph("\uE8A7",14,Muted),Gap(T("Mini mode",12,Muted,true),7)),118,40,Ghost,"Mini mode",Mini);
  player10=T(live.active?"Player online":"Player offline",12,live.active?Green:Muted);player10.MaxWidth=162;var state=Row(Dot(live.active?Green:Muted),Gap(player10,8));
  // Reuse the status slot: there is exactly one primary Hop affordance on
  // non-Servers full views. The Servers hero and Mini already contain one.
  globalHopButton=Btn(Row(Mark(12,Dark),Gap(T("Hop",12,Dark,true),4)),68,34,Accent,"Hop to the next unseen server",DirectManualHop,8);
  globalHopButton.HorizontalAlignment=HorizontalAlignment.Right;globalHopButton.Margin=new Thickness(0,0,3,0);ToolTipService.SetShowOnDisabled(globalHopButton,true);
  globalHopStatus=state;state.HorizontalAlignment=HorizontalAlignment.Center;state.ClipToBounds=true;
  globalHopSlot=new Grid();globalHopSlot.Children.Add(state);globalHopSlot.Children.Add(globalHopButton);
  var link=globalHopBar=GridOf(true,new double[]{0,-1,125},Gap(nav,9),globalHopSlot,mini);
  link.SizeChanged+=delegate{RefreshPrimaryHop();};globalHopSlot.SizeChanged+=delegate{RefreshPrimaryHop();};
  RefreshPrimaryHop();
  return GridOf(false,new double[]{1,-1},Box(Line,0,null),link);
 }
 void ReleaseDeck(){rejoin9=null;foreach(var host in surfaces)host.Dispose();surfaces.Clear();}
 FrameworkElement Native(Room[] rows=null){
  var deck=new Deck(this,rows);
  if(!drawer&&!autoDialog&&(!preview||Environment.GetEnvironmentVariable("DECK_HOST")=="1")){
   var host=new Host{Child=deck};surfaces.Add(host);return host;
  }
  return new Still(deck);
 }
 sealed class Still:FrameworkElement{
  readonly Deck deck;
  public Still(Deck source){deck=source;Unloaded+=delegate{deck.Dispose();};}
  protected override void OnRender(System.Windows.Media.DrawingContext context){
   int w=(int)ActualWidth,h=(int)ActualHeight;if(w<1||h<1)return;
   using(var bmp=new D.Bitmap(w,h))
   using(var g=D.Graphics.FromImage(bmp))
   using(var stream=new System.IO.MemoryStream()){
    deck.Draw(g,w,h);bmp.Save(stream,D.Imaging.ImageFormat.Png);stream.Position=0;
    var src=new BitmapImage();src.BeginInit();src.CacheOption=BitmapCacheOption.OnLoad;src.StreamSource=stream;src.EndInit();src.Freeze();context.DrawImage(src,new Rect(0,0,w,h));
   }
  }
 }
 sealed class Deck:F.Control{
  readonly Shell app;readonly Room[] rows;
  readonly int[] ids={7,0,6,4,5,1,2,3,-1};
  readonly string[] labels={"Home","Servers","Orbit 3D","Tools","Replay","Library","History","Settings","Mini mode"};
  readonly int[] offsets={10,99,199,305,389,483,578,675};
  int hot=-1;float scale=1;
  public Deck(Shell a,Room[] r){
   app=a;rows=r;DoubleBuffered=ResizeRedraw=true;TabStop=false;SetStyle(F.ControlStyles.Selectable,false);
   AccessibleName=r==null?"Navigation":"Public servers";
  }
  float X(int i,float w){return i==8?w-123:offsets[i];}
  int Hit(int x,int y){
   float w=Width/scale,u=x/scale,v=y/scale;
   if(rows==null){for(int i=0;i<9;i++)if(u>=X(i,w)&&u<X(i,w)+(i>=7?106:offsets[i+1]-offsets[i]))return i;return -1;}
   int n=(int)((v-30)/47);if(v<30||n>=rows.Length||u<w-124)return -1;
   return 2*n+(u>=w-84?1:0);
  }
  void Hover(int i){if(hot==i)return;hot=i;Cursor=i<0?F.Cursors.Default:F.Cursors.Hand;Invalidate();}
  protected override void OnMouseLeave(EventArgs e){Hover(-1);}
  protected override void OnMouseMove(F.MouseEventArgs e){Hover(Hit(e.X,e.Y));}
  void Later(Action a){app.Dispatcher.BeginInvoke(new Action(delegate{if(!IsDisposed&&!app.closing)a();}));}
  protected override void OnMouseClick(F.MouseEventArgs e){
   int i=Hit(e.X,e.Y);if(i<0||e.Button!=F.MouseButtons.Left)return;
   Later(delegate{
    if(rows==null){if(i==8)app.Mini();else if(i==0)app.Switch(0);else app.Nav(ids[i]);return;}
    Room r=rows[i/2];if(i%2==0)app.Copy(Browser.Link(app.place,r.id,true));
    else if(!app.Locked&&!app.retrying)app.Request(r);
   });
  }
  protected override void OnMouseWheel(F.MouseEventArgs e){
   if(rows==null)return;
   Later(delegate{
    int p=app.page+Math.Sign(-e.Delta);
    if(DateTime.UtcNow>=app.nextWheel&&p>=0&&p*app.perPage<app.choices.Count){
     app.nextWheel=DateTime.UtcNow.AddMilliseconds(120);app.page=p;app.Paint();
    }
   });
  }
  protected override void OnPaint(F.PaintEventArgs e){
   scale=e.Graphics.DpiX/96f;e.Graphics.ScaleTransform(scale,scale);Draw(e.Graphics,Width/scale,Height/scale);
  }
  sealed class ServerFont:IDisposable {
   readonly D.Text.PrivateFontCollection faces=new D.Text.PrivateFontCollection();
   IntPtr bytes;
   D.FontFamily family;
   public ServerFont(string name){
    try{
     using(var stream=System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream(name)){
      using(var reader=new System.IO.BinaryReader(stream)){
       byte[] data=reader.ReadBytes((int)stream.Length);bytes=System.Runtime.InteropServices.Marshal.AllocHGlobal(data.Length);
       System.Runtime.InteropServices.Marshal.Copy(data,0,bytes,data.Length);
       faces.AddMemoryFont(bytes,data.Length);family=faces.Families.First();
      }
     }
    }catch{Dispose();}
    if(Application.Current!=null)Application.Current.Exit+=delegate{Dispose();};
   }
   public D.Font At(float size){return family==null?new D.Font("Segoe UI",size,D.GraphicsUnit.Pixel):new D.Font(family,size,D.FontStyle.Regular,D.GraphicsUnit.Pixel);}
   bool closed;
   public void Dispose(){
    if(closed)return;closed=true;
    if(family!=null)family.Dispose();faces.Dispose();
    if(bytes!=IntPtr.Zero)System.Runtime.InteropServices.Marshal.FreeHGlobal(bytes);
   }
  }
  static readonly ServerFont dataFont=new ServerFont("Sora400.ttf"),labelFont=new ServerFont("Sora700.ttf");
  static D.Color ColorOf(string c){return D.ColorTranslator.FromHtml(c);}
  public void Draw(D.Graphics g,float w,float h){
   g.Clear(ColorOf(Dark));g.TextRenderingHint=D.Text.TextRenderingHint.ClearTypeGridFit;
   using(var brush=new D.SolidBrush(D.Color.White))
   using(var normal=dataFont.At(12.5f))
   using(var bold=labelFont.At(12.5f))
   using(var micro=labelFont.At(10.5f))
   using(var mono=new D.Font("Consolas",15,D.FontStyle.Bold,D.GraphicsUnit.Pixel))
   using(var icon=new D.Font("Segoe MDL2 Assets",15,D.FontStyle.Regular,D.GraphicsUnit.Pixel)){
    Action<string,float,float,float,float> rect=(c,x,y,a,b)=>{brush.Color=ColorOf(c);g.FillRectangle(brush,x,y,a,b);};
    Action<string,float,float,string,D.Font> txt=(s,x,y,c,f)=>{brush.Color=ColorOf(c);g.DrawString(s,f,brush,x,y);};
    if(rows==null){
     rect(Line,0,0,w,1);
     for(int i=0;i<9;i++){
      float x=X(i,w);bool on=app.view==ids[i];string c=on?Accent:i==hot?Ink:Muted;
      if(i==hot)rect(Card,x,1,i>=7?106:offsets[i+1]-offsets[i],h-1);
      if(on)rect(Accent,x+8,h-3,76,3);
      txt(i==8?"\uE8A7":app.symbols[ids[i]],x+8,15,i==4&&app.recorder!=null?Error:i==3&&app.clicking?Green:c,icon);
      txt(labels[i],x+30,13,c,bold);
     }
     if(w>1050)txt(app.live.active?"●   Player online":"○   Player offline",w-254,14,app.live.active?Green:Muted,normal);
     return;
    }
    float p=w*.26f,l=w*.50f,fps=w*.665f;
    txt("SERVER",10,5,Muted,micro);txt("PLAYERS  /  EST.",p,5,Muted,micro);txt("PING",l,5,Muted,micro);txt("FPS",fps,5,Muted,micro);
    for(int i=0;i<rows.Length;i++){
     var r=rows[i];int y=30+47*i;bool over=hot>=0&&hot/2==i;
     if(over)rect(Card,0,y,w,47);
     rect(Line,0,y,w,1);txt(r.Short,10,y+14,Ink,mono);
     for(int j=0;j<10;j++)rect(j*r.maxPlayers<10*r.playing?"#9FADFC":Line,p+2+j*5,y+19,3,10);
     txt(r.playing+" / "+r.maxPlayers+(r.Forecast<0||r.Forecast==r.playing?"":" → "+r.Forecast),p+55,y+14,Ink,normal);
     int ping=r.ping.GetValueOrDefault();string color=ping<=0?Muted:ping<90?Green:ping<175?"#FFC36C":Error;
     txt(ping<=0?"—":ping+" ms",l,y+14,color,bold);
     txt(r.fps.HasValue?r.fps.Value.ToString("0.#"):"—",fps,y+14,Ink,normal);
     txt("\uE71B",w-112,y+16,hot==2*i?Accent:Muted,icon);
     bool enabled=!app.Locked&&!app.retrying,lit=enabled&&hot==2*i+1;
     rect(lit?Accent:Card,w-82,y+8,80,31);
     txt("Join",w-69,y+14,lit?Dark:enabled?Accent:Muted,bold);txt("\uE8A7",w-32,y+16,lit?Dark:Muted,icon);
    }
   }
  }
 }
 sealed class Countdown:FrameworkElement {
  int ticks=-1;
  public void Set(double fraction){
   int next=Math.Min(48,Math.Max(0,(int)Math.Ceiling(48*fraction)));
   if(ticks==next)return;ticks=next;InvalidateVisual();
  }
  protected override void OnRender(System.Windows.Media.DrawingContext dc){
   var track=new System.Windows.Media.Pen(B("#2C3B5D"),1.7);
   var lit=new System.Windows.Media.Pen(B(Accent),1.9);
   double x=ActualWidth/2,y=ActualHeight/2;
   for(int i=0;i<48;i++){
    double a=i*Math.PI/24,dx=Math.Sin(a),dy=-Math.Cos(a),r=i%4==0?21:24;
    dc.DrawLine(i<ticks?lit:track,new Point(x+r*dx,y+r*dy),new Point(x+29*dx,y+29*dy));
   }
   dc.DrawEllipse(B(Accent),null,new Point(x,y),4,4);
   dc.PushTransform(new System.Windows.Media.RotateTransform(-28,x,y));
   dc.DrawEllipse(null,lit,new Point(x,y),13,5);dc.Pop();
  }
 }
 Countdown countdown;
 FrameworkElement Flight(){
  autoTime=T(run.On?RunStatus():choices.Count.ToString(),32,run.On?Accent:Ink,true);
  countdown=run.On?new Countdown{Width=64,Height=64,VerticalAlignment=VerticalAlignment.Center}:null;
  autoCount=T(run.On?"":run.Count>0&&run.Place==place?run.Count+" joined last run":"After filters",13,Muted,true);UpdateRun();
  var head=Col(T(run.On?"NEXT HOP":"AVAILABLE SERVERS",11,Accent,true),Gap(autoTime,0,3),autoCount);
  var body=Col(run.On?GridOf(true,new double[]{-1,64},head,countdown):(FrameworkElement)head,Gap(Rule(),0,17,0,16));
  if(run.On)body.Children.Add(QueuePanel());
  else{
   rejoin9=Gap(Act("Reconnect",ReconnectClick9,156),0,0,0,12);
   body.Children.Add(rejoin9);UpdateReconnect9();
   body.Children.Add(Gap(Act("Plan next hop",()=>Open9(0),156),0,0,0,12));
   body.Children.Add(T("Quick access",16,Ink,true));
   foreach(string item in opt.Fav.Concat(opt.Recent).Distinct().Take(5)){
    string id=item;
    body.Children.Add(Btn(GridOf(true,new double[]{26,-1},Glyph(opt.Fav.Contains(id)?"\uE735":"\uE823",13,Gold),T(NameOf(id),13,Ink)),0,36,Ghost,NameOf(id),delegate{OpenGame(id);},6,true));
   }
   body.Children.Add(Btn("Open library  →",150,36,Slate,"Game library",delegate{Nav(1);}));
  }
  body.VerticalAlignment=VerticalAlignment.Top;
  return Box(Side,0,new ScrollViewer{Content=Gap(body,21,21,21,16),VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});
 }
}
}
