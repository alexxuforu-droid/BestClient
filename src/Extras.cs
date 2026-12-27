using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using System.Collections.Generic;
namespace Hopline {
 public sealed partial class Shell{
  System.Windows.Forms.NotifyIcon trayIcon;
  void DesktopGame(Item game){
   if(preview)return;
   try{
    string label=new string(game.name.Take(58).Where(c=>!System.IO.Path.GetInvalidFileNameChars().Contains(c)).ToArray());
    string file=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),"Roblox - "+label+" "+game.Key+".url");
    using(var output=new System.IO.StreamWriter(new System.IO.FileStream(file,System.IO.FileMode.CreateNew,System.IO.FileAccess.Write)))
     output.WriteLine("[InternetShortcut]\r\nURL=https://www.roblox.com/games/"+game.Key);
    Note("Game link saved to your desktop.");
   }catch{Note("Shortcut already exists or could not be saved.");}
  }
  void SetupTray(){
   if(trayIcon!=null){trayIcon.Visible=false;trayIcon.ContextMenuStrip.Dispose();trayIcon.Icon.Dispose();trayIcon.Dispose();trayIcon=null;}
   if(closing||preview||!db.tray)return;
   var menu=new System.Windows.Forms.ContextMenuStrip();
   Action show=()=>{Show();WindowState=WindowState.Normal;Activate();};
   menu.Items.Add("Open BestClient",null,delegate{show();});
   menu.Items.Add("Discover",null,delegate{show();Switch(1);});
   menu.Items.Add("Stop all",null,delegate{Emergency();});
   menu.Items.Add("Exit",null,delegate{Close();});
   trayIcon=new System.Windows.Forms.NotifyIcon{Icon=System.Drawing.Icon.ExtractAssociatedIcon(System.Reflection.Assembly.GetExecutingAssembly().Location),Text="BestClient",ContextMenuStrip=menu,Visible=true};
   trayIcon.DoubleClick+=delegate{show();};
  }
  long playedAt,savedAt,probeAt;bool unavailable,probing,through,throughKey;
  string historyQuery="";
  [DllImport("user32.dll",EntryPoint="GetWindowLongW")]static extern int ExStyle(IntPtr h,int index);
  [DllImport("user32.dll",EntryPoint="SetWindowLongW")]static extern int SetStyleBits(IntPtr h,int index,int style);
  [DllImport("user32.dll")]static extern bool ClientToScreen(IntPtr h,ref Point2 point);
  static void Transparent(Window w,bool on){
   if(w==null)return;var h=new WindowInteropHelper(w).Handle;if(h==IntPtr.Zero)return;
   int style=ExStyle(h,-20);SetStyleBits(h,-20,on?style|32:style&~32);
  }
  void ApplyThrough(){Transparent(island,through&&warning==null);}
  void ToggleThrough(){
   if(!throughKey){Note("Ctrl+Alt+T is in use. "+Suggest());return;}
   through=!through;ApplyThrough();Note(through?"Island click-through on. Ctrl+Alt+T restores controls.":"Island controls enabled.");
  }
  string Suggest(){
   foreach(int code in new[]{113,114,115,119,120,121,122}){
    var keyName=Describe(code,2);
    if(keyName==BindName(0)||keyName==BindName(1)||keyName==BindName(2))continue;
    if(!preview&&!RegisterHotKey(handle,61,0x4002,(uint)code))continue;
    if(!preview)UnregisterHotKey(handle,61);return "Try "+keyName+".";
   }return "Choose another shortcut.";
  }
  static int ScalePoint(int v,int before,int after){
   return Math.Max(0,Math.Min(after-1,(int)Math.Round((double)v*after/Math.Max(1,before))));
  }
  Window markers;
  void PreviewPoints(){
   if(preview||points.Count==0||!Usable()||capturedPlace!=live.place){Feedback("Capture a point in the current Roblox window first.");return;}
   var p=new Point2();if(!ClientToScreen(gameWindow,ref p))return;
   if(markers!=null)markers.Close();
   var canvas=new Canvas{ClipToBounds=true};
   var w=markers=new Window{Topmost=true,ShowActivated=false,ShowInTaskbar=false,AllowsTransparency=true,WindowStyle=WindowStyle.None,Background=System.Windows.Media.Brushes.Transparent,Content=canvas,ResizeMode=ResizeMode.NoResize};
   w.SourceInitialized+=delegate{
    Transparent(w,true);
    var transform=PresentationSource.FromVisual(w).CompositionTarget.TransformFromDevice;
    var start=transform.Transform(new Point(p.x,p.y));w.Left=start.X;w.Top=start.Y;
    w.Width=originalWidth*transform.M11;w.Height=originalHeight*transform.M22;
    int n=0;foreach(var point in points){
     var t=T((++n).ToString(),12,Dark,true);t.TextAlignment=TextAlignment.Center;
     var marker=Box(Accent,15,t,0,Ink);marker.Width=marker.Height=30;
     Canvas.SetLeft(marker,ScalePoint(point.X,point.W,originalWidth)*transform.M11-15);
     Canvas.SetTop(marker,ScalePoint(point.Y,point.H,originalHeight)*transform.M22-15);canvas.Children.Add(marker);
    }
   };
   var expiry=new DispatcherTimer{Interval=TimeSpan.FromSeconds(3)};expiry.Tick+=delegate{w.Close();};
   w.Closed+=delegate{expiry.Stop();markers=null;};w.Show();expiry.Start();
  }
  void LostService(){
   if(preview||unavailable)return;offlineGame9=InGame?live.place:null;unavailable=true;probeAt=Now+5000;DismissWarning();Note("Connection interrupted. Joins paused until Roblox responds.",true);
  }
  bool OfflineNow(){
   if(preview)return false;
   if(!System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable())LostService();
   return unavailable;
  }
  async void ProbeService(){
   if(!unavailable||Now<probeAt||probing||closing)return;
   probing=true;
   try{
    if(!System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable())return;
    if(place!=null)await Browser.Load(place,0,null,System.Threading.CancellationToken.None);
    if(closing)return;unavailable=false;
    if(run.On){run.Due=Math.Max(run.Due,Now+6000);retryAt=Math.Max(retryAt,Now+6000);}
    Reconnect9();Note("Connection restored.");
   }catch{}finally{probing=false;probeAt=Now+10000;}
  }
  void TickDesk(){
   ProbeService();history.Expire();
   long n=Now;if(n-playedAt<1000)return;
   int elapsed=(int)((n-playedAt)/1000);playedAt+=elapsed*1000;
   if(elapsed>15||!live.active||!live.accepted||live.place==null)return;
   int prior;db.time.TryGetValue(live.place,out prior);db.time[live.place]=prior+elapsed;Log11(live.place,elapsed);
   if(n-savedAt>=60000){savedAt=n;Save();}
  }
  string FilterHint(){
   if(pool.Count==0)return "No servers returned. Refresh or check the place ID.";
   var found=Browser.Choose(pool,history,live.job,1,0);
   if(found.Count==0)return "All listed servers are full, current or previously used.";
   found.RemoveAll(r=>r.Space<seats[slot]);if(found.Count==0)return "No servers have your required seats. Refresh or load more.";
   found.RemoveAll(r=>ping!=0&&!(r.ping>0&&r.ping<=maxPing[ping]));if(found.Count==0)return "Raise the ping limit or allow missing ping.";
   found.RemoveAll(r=>cap!=0&&r.playing>maxPlayers[cap]);if(found.Count==0)return "Raise the player limit.";
   return "Lower the minimum FPS or include unreported FPS.";
  }
  readonly Dictionary<string,int> previousPop=new Dictionary<string,int>();
  void SampleRooms(List<Room> batch){
   foreach(var r in batch){
    if(r==null||r.id==null)continue;int old;
    if(previousPop.TryGetValue(r.id,out old))r.Forecast=Math.Min(r.maxPlayers,Math.Max(0,2*r.playing-old));
   }
   ObserveRooms9(batch);
   previousPop.Clear();foreach(var r in batch)if(r!=null&&r.id!=null)previousPop[r.id]=r.playing;
  }
  bool Matches(string[] row){
   long ticks;string date=long.TryParse(row[2],out ticks)&&ticks>0&&ticks<DateTime.MaxValue.Ticks?new DateTime(ticks,DateTimeKind.Utc).ToLocalTime().ToString("MMM d, HH:mm"):"";
   return (row[0]+" "+NameOf(row[0])+" "+row[1]+" "+history.Status(row[1])+" "+date).IndexOf(historyQuery,StringComparison.OrdinalIgnoreCase)>=0;
  }
  FrameworkElement SearchHistory(){
   var q=FieldText(historyQuery);Action find=()=>{historyQuery=q.Text.Trim();activityPage=0;Paint();};
   q.KeyDown+=delegate(object o,System.Windows.Input.KeyEventArgs e){if(e.Key==System.Windows.Input.Key.Enter){e.Handled=true;find();}};
   var undo=Act("Undo clear",()=>{try{if(history.Undo()){opt.ClearReason=DateTime.Now.ToString("g")+"   /   Clear undone";Save();historyQuery="";activityPage=0;Paint();}else Note("Undo expired.");}catch{Note("Unable to restore history.",true);}},120);
   undo.IsEnabled=history.CanUndo;
   return Gap(GridOf(true,new double[]{175,-1,117,127},T("Game, ID, status or time",12,Muted),q,Act("Search",find),undo),0,0,0,9);
  }
 }
}
