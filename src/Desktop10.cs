using System.Net.Http;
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
namespace Hopline {
 public sealed partial class Shell{
  bool registered10;Window overlay10;WindowState saved10;
  System.Windows.Threading.DispatcherTimer pad10;
  [DllImport("xinput1_4.dll")]static extern uint XInputGetState(uint index,out PadState10 state);
  [StructLayout(LayoutKind.Sequential)]struct PadState10{public uint packet;public ushort buttons;public byte lt,rt;public short lx,ly,rx,ry;}
  int held10;
  void PadTick10(){
   if(!big10||!IsActive)return;
   try{PadState10 state;if(XInputGetState(0,out state)!=0){held10=0;return;}
    int buttons=state.buttons|Stick11(state.lx,state.ly,Get10("dead11")==""?20:Count11("dead11"),Get10("curve11")=="1");
    int edge=buttons&~held10;held10=buttons;
    if(Get10("swap11")=="1")edge=(edge&~12288)|((edge&8192)>>1)|((edge&4096)<<1);if(edge==0)return;
    var el=Keyboard.FocusedElement as UIElement??this;var btn=el as Button;
    if((edge&16)!=0)Big10();else if((edge&8192)!=0)Switch(0);
    else if((edge&4096)!=0&&btn!=null&&btn.IsEnabled)btn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    else if((edge&15)!=0)el.MoveFocus(new TraversalRequest((edge&1)!=0?FocusNavigationDirection.Up:(edge&2)!=0?FocusNavigationDirection.Down:(edge&4)!=0?FocusNavigationDirection.Left:FocusNavigationDirection.Right));
   }catch(DllNotFoundException){pad10.Stop();}catch(EntryPointNotFoundException){pad10.Stop();}
  }
  void Scale10(){double n=Math.Min(big10?1.38:1+client10.scale*.10,Math.Max(1,ActualWidth/1030));shell.LayoutTransform=n<=1?Transform.Identity:new ScaleTransform(n,n);Size10();}
  void Init10(){
   Init105();Init11();
   contrast10=client10.contrast;reduce10=client10.reduce;Scale10();
   Deactivated+=delegate{StopPreview105();};
   pad10=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(80)};pad10.Tick+=delegate{PadTick10();};
   Activated+=delegate{if(big10)pad10.Start();};Deactivated+=delegate{pad10.Stop();};SizeChanged+=delegate{Scale10();};
  }
  void Close10(){Release11();Cleanup105();if(registered10)UnregisterHotKey(handle,89);if(overlay10!=null)overlay10.Close();if(pad10!=null)pad10.Stop();}
  void Pulse10(){
   Tick105();Tick11();bool game=InGame;
   if(player10!=null){string s=game?"Playing   ·   "+Short10(NameOf(live.place),25):client10.offline?"Offline browsing":"Player offline";if(player10.Text!=s)player10.Text=s;}
   bool bind=game&&Get10("overlay")!="off"&&GetForegroundWindow()==Player85();
   if(bind&&!registered10)registered10=RegisterHotKey(handle,89,0x4004,9);
   if(!bind&&registered10){UnregisterHotKey(handle,89);registered10=false;}
  }
  void Overlay10(){
   if(overlay10!=null){overlay10.Close();return;}
   if(preview||!InGame||Player85()!=GetForegroundWindow())return;
   PresentOverlay10(NameOf(live.place));
  }
  void PresentOverlay10(string label){
   var win=overlay10=new Window{Topmost=true,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,AllowsTransparency=true,Background=Brushes.Transparent,WindowStartupLocation=WindowStartupLocation.CenterScreen,SizeToContent=SizeToContent.WidthAndHeight};
   Func<string,Action,Button> action=(s,f)=>A10(s,()=>{win.Close();f();},125);
   win.Content=Box("#101C34",22,Col(T("BESTCLIENT     /     NOW PLAYING",12,Tint10,true),Gap(T(Short10(label,27),24,Ink,true),0,8),T(choices.Count+" servers ready     ·     Esc to resume",13,Muted),Gap(Row(action("Hop",DirectManualHop),action("Save replay",SaveReplay),action("Stop all",Emergency)),0,20),Gap(Row(action("Friends",()=>{ShowMain(7);Switch(2);}),action("Library",()=>{ShowMain(7);Switch(6);}),action("Resume",()=>{})),0,8)),24,Line);
   win.Deactivated+=delegate{Dispatcher.BeginInvoke(new Action(()=>{if(win.IsVisible&&!win.IsActive)win.Close();}));};win.Closed+=delegate{overlay10=null;};win.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape||e.Key==Key.Tab&&Keyboard.Modifiers==ModifierKeys.Shift)win.Close();};win.Show();
  }
  void Big10(){if(compact||preview)return;big10=!big10;if(big10){saved10=WindowState;WindowState=WindowState.Maximized;pad10.Start();MoveFocus(new TraversalRequest(FocusNavigationDirection.First));}else{WindowState=saved10;pad10.Stop();}Scale10();}
  bool Keys10(KeyEventArgs e){
   if(compact)return false;
   if(e.Key==Key.F11||big10&&e.Key==Key.Escape){if(!e.IsRepeat)Big10();return true;}
   if(Keyboard.Modifiers!=ModifierKeys.Control)return false;
   if(e.Key==Key.K){input10.Visibility=Visibility.Collapsed;search10.Visibility=Visibility.Visible;query10.Focus();query10.SelectAll();}
   else if(e.Key==Key.T)NewTab10(0,"");else if(e.Key==Key.W)DropTab10(activeTab10);
   else if(e.Key==Key.Tab&&tabs10.Count>0)PickTab10((activeTab10+1)%tabs10.Count);else return false;return true;
  }

  void Shortcut10(Item item){
   if(preview||!Id10(item.Key))return;
   try{
    string dir=Directory.CreateDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),"BestClient Games")).FullName;
    string name=Regex.Replace(Short10(item.name??"Game",50),@"[^\w -]"," ").Trim();
    File.WriteAllText(Path.Combine(dir,"BestClient "+name+" "+item.Key+".url"),"[InternetShortcut]\r\nURL=https://www.roblox.com/games/"+item.Key+"\r\n");Say10("Added Roblox link to Start. Search Windows for "+name+".");
   }catch{Say10("Couldn’t create a Windows shortcut.");}
  }
  void OpenSite10(string url){if(!preview)try{Process.Start(new ProcessStartInfo(url){UseShellExecute=true});}catch{Say10("Couldn’t open this link.");}}
  void Profile10(int index){
   if(index==client10.active||index<0||index>=4)return;
   if(InGame||run.On||Locked||clicking||recorder!=null||room!=null||posting10||sync105||render105!=null||Active95||active85){Say10("Leave the game and stop active tools before switching.");return;}
   Release11();Cleanup105();ReleaseAccount();var p=person10;var n=client10.accounts[index];
   p.fav=opt.Fav;p.recent=opt.Recent;p.filters=opt.Profiles;p.friends=db.friends;p.later=db.later;p.archive=db.archive;p.folders=db.folders;p.cart=db.cart;p.taste=db.taste;p.time=db.time;
   opt.Fav=n.fav;opt.Recent=n.recent;opt.Profiles=n.filters;db.friends=n.friends;db.later=n.later;db.archive=n.archive;db.folders=n.folders;db.cart=n.cart;db.taste=n.taste;db.time=n.time;db.user=n.user;
   client10.active=index;client10.accounts[index]=new Library10{name=n.name,user=n.user,accent=n.accent,store=n.store};
   address10=secret10=filter10="";space10=null;modelUrl10=modelOwner10=null;snapshot10=null;team9.Clear();meetCount9=0;
   tabs10.Clear();activeTab10=0;library10.Clear();answers.Clear();focus10=compare=null;query10.Clear();state10=null;Save();Switch(24);
  }
   public class Release10{public string tag_name,name,digest,browser_download_url;public Release10[] assets;public long size;}
  const string Repo10="https://github.com/alexxuforu-droid/BestClient";
  static bool ValidRelease10(Release10 release,Release10 file){
   return Regex.IsMatch(release.tag_name??"",@"\Av[0-9]+\.[0-9]+\.[0-9]+\z")&&file.name=="BestClient-"+release.tag_name.Substring(1)+"-x64.msi"&&file.browser_download_url==Repo10+"/releases/download/"+release.tag_name+"/"+file.name&&Regex.IsMatch(file.digest??"",@"\Asha256:[a-f0-9]{64}\z")&&file.size>0&&file.size<80000000;
  }
  async Task Download10(TextBlock state,CancellationToken ct){
   if(preview||client10.offline)return;string temp=null;
   try{using(var timeout=CancellationTokenSource.CreateLinkedTokenSource(ct))using(var http=new HttpClient{MaxResponseContentBufferSize=2000000}){
    timeout.CancelAfter(TimeSpan.FromMinutes(2));ct=timeout.Token;
    http.DefaultRequestHeaders.UserAgent.ParseAdd("BestClient/11.0");state.Text="Checking latest release…";
    var result=await http.GetAsync("https://api.github.com/repos/alexxuforu-droid/BestClient/releases/latest",ct);result.EnsureSuccessStatusCode();
    var release=new JavaScriptSerializer().Deserialize<Release10>(await result.Content.ReadAsStringAsync());
    var file=release.assets.First(x=>ValidRelease10(release,x));string dir=Directory.CreateDirectory(Path.Combine(Path.GetDirectoryName(config),"Packages")).FullName;
    var path=Path.Combine(dir,file.name);temp=path+"."+Guid.NewGuid().ToString("N")+".partial";
    state.Text="Downloading "+release.tag_name+"…";
    using(var response=await http.GetAsync(file.browser_download_url,HttpCompletionOption.ResponseHeadersRead,ct)){
     response.EnsureSuccessStatusCode();using(var input=await response.Content.ReadAsStreamAsync())using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None,65536,true)){
      byte[] buf=new byte[65536];int count;
      while((count=await input.ReadAsync(buf,0,buf.Length,ct))>0){if(output.Length+count>file.size)throw new IOException();await output.WriteAsync(buf,0,count,ct);}
      if(output.Length!=file.size)throw new IOException();
     }}
    var hash=await Task.Run(()=>{using(var sha=SHA256.Create())using(var f=File.OpenRead(temp))return BitConverter.ToString(sha.ComputeHash(f)).Replace("-","").ToLowerInvariant();},ct);
    ct.ThrowIfCancellationRequested();if("sha256:"+hash!=file.digest)throw new InvalidDataException();
    if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);state.Text=file.name+"   ·   GitHub SHA-256 matched. Review before installing.";OpenSite10(dir);
   }}catch{state.Text="Download failed or couldn’t be verified.";}finally{try{if(temp!=null)File.Delete(temp);}catch{}}
  }
  void Desktop10(StackPanel body,int id,CancellationToken ct){
   if(id==24){
    Section85(body,Account10,Wrap("Each slot has its own Roblox web session, favorites, recent games and collection. Server history, tools and device settings are shared. Joining uses the account in Roblox Player."),Row(A10("Sign in / link",()=>Switch(2)),A10("Profile",()=>Switch(20)),A10("Security",()=>External("my/account#!/security"))));
    for(int i=0;i<4;i++){int j=i;var account=client10.accounts[j];body.Children.Add(GroupLine(T("0"+(j+1)+"     "+(account.name==""?"Local profile":account.name)+"   "+account.user,16,Ink),A10(j==client10.active?"Active":"Switch",()=>Profile10(j))));}return;
   }
   if(id==27){
    var state=Wrap("Download only. The installer is unsigned and will never run automatically.");var button=A10("Get latest MSI",()=>{},150);
    button.Click+=async delegate{button.IsEnabled=false;try{await Download10(state,ct);}finally{button.IsEnabled=true;}};
    Section85(body,"BestClient 11.0",state,Row(button,A10("Releases",()=>OpenSite10(Repo10+"/releases")),A10("Update guide",()=>OpenSite10(Repo10+"/tree/main/installer"))));
    string player="Desktop Player not found in the default folder";
    try{var dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Roblox","Versions");
     var exe=Directory.GetDirectories(dir,"version-*").Select(x=>Path.Combine(x,"RobloxPlayerBeta.exe")).Where(File.Exists).OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();if(exe!=null)player="Player   "+FileVersionInfo.GetVersionInfo(exe).FileVersion+"\n"+exe;
    }catch{}
    Section85(body,"Roblox installation",Wrap(player),Row(A10("Reinstall",()=>External("download")),A10("Installed apps",()=>OpenSite10("ms-settings:appsfeatures"),140),A10("Help",()=>OpenSite10("https://en.help.roblox.com/"))));
    Section85(body,"Optional components",Row(A10("Recording",()=>Nav(5)),A10("WebView2",()=>OpenSite10("https://developer.microsoft.com/microsoft-edge/webview2/"))));return;
   }
   var colors=new WrapPanel();foreach(var color in new[]{Accent,"#BDABFF","#FFAD94","#81F1C0"})colors.Children.Add(Gap(Btn(T(person10.accent==color?"✓":"",14,Side),72,30,color,color,()=>{person10.accent=color;Save();R10();}),0,0,10));
   Section85(body,"Appearance",colors,Row(A10("Home layout",()=>Switch(33)),A10("Atmosphere",()=>Nav(3)),A10("Normal",()=>{client10.scale=0;Scale10();Save();}),A10("Larger text",()=>{client10.scale=2;Scale10();Save();})));
   Section85(body,"Accessibility",Row(Field10("Reduce motion",Toggle(client10.reduce,v=>{reduce10=client10.reduce=v;Save();})),Field10("High contrast",Toggle(client10.contrast,v=>{contrast10=client10.contrast=v;Save();})),Field10("Gold highlights",Toggle(client10.colors,v=>{client10.colors=v;Save();}))),Wrap("Changes apply on the next page. Text scaling adapts to window width."));
   Section85(body,"Play",Row(Field10("Shift + Tab overlay",Toggle(Get10("overlay")!="off",v=>Put10("overlay",v?null:"off"))),Field10("Cache only browsing",Toggle(client10.offline,v=>{client10.offline=v;Save();state10=null;Chrome10();})),A10("Big Picture",Big10)),Wrap("F11 or Start exits Big Picture. D-pad navigates, A selects, B returns home. Offline browsing uses cached catalog data. Separate desktop tools may still connect."));
   Section85(body,"Shortcuts",Wrap("Ctrl K search    ·    Ctrl T new tab    ·    Ctrl W close    ·    Ctrl Tab next"),new WrapPanel{Children={A10("Downloads",()=>Switch(27)),A10("History",()=>Nav(2)),A10("Orbit",()=>Nav(6)),A10("Groups",()=>Switch(5)),A10("Planner",()=>Switch(7)),A10("Accounts",()=>Switch(24))}});
  }
 }
}
