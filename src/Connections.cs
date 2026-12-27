using System;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
namespace Hopline {
 public sealed partial class Shell {
  const string FriendsPage="https://www.roblox.com/users/friends#!/friends";
  const string ActivePage="https://www.roblox.com/home";
  WebView2 accountView;
  bool localList;
  static bool Official(string value){
   Uri uri;
   return Uri.TryCreate(value,UriKind.Absolute,out uri)&&uri.Scheme=="https"&&uri.IsDefaultPort&&uri.Host=="www.roblox.com"&&uri.UserInfo.Length==0;
  }
  static string ProfileId(string url){
   if(!Official(url))return null;
   var match=System.Text.RegularExpressions.Regex.Match(new Uri(url).AbsolutePath,@"^/(?:[a-z]{2}(?:-[a-z]{2})?/)?users/([1-9][0-9]{0,17})/profile/?$",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
   return match.Success?match.Groups[1].Value:null;
  }
  bool CanFollow(){
   if(client10.offline)return false;
   if(Locked||run.On||clicking||autoDialog||Now<panicUntil){Note("Stop automation or wait for the pending request first.");return false;}
   return !preview&&!closing;
  }
  void FollowPlayer(string id){
   long uid;if(!long.TryParse(id,out uid)||uid<=0||!CanFollow())return;
   if(Now-lastLaunch<3000){Note("Wait a moment before joining again.");return;}
   try{
    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("roblox://userId="+uid){UseShellExecute=true});
    StepAside();lastLaunch=Now;follow=true;Note("Join requested. Roblox Player checks access and availability.");
   }catch{Note("Unable to open Roblox Player.",true);}
  }
  void ReleaseAccount(){
   checkFriends9=null;++friendVersion;var old=accountView;accountView=null;accountResting=false;
   if(old!=null)old.Dispose();
  }
  void Connections(){
   var host=new Border{Background=B(Side)};
   var state=T("Opening Roblox…",12,Muted);
   Action<string> open=url=>{
    if(accountView!=null&&accountView.CoreWebView2!=null&&Official(url)){RestoreBrowser(host);accountView.CoreWebView2.Navigate(url);}
   };
   var leave=Act("Sign out",async delegate{
    var session=accountView;if(session==null||session.CoreWebView2==null)return;
    try{
     modelUrl10=modelOwner10=null;snapshot10=null;team9.Clear();meetCount9=0;RestoreBrowser(host);state.Text="Signing out…";session.CoreWebView2.Stop();session.Visibility=Visibility.Hidden;
     await session.CoreWebView2.Profile.ClearBrowsingDataAsync();
     if(accountView!=session)return;
     ReleaseAccount();host.Child=null;state.Text="Signed out on this PC";
     host.Child=Go("Sign in to Roblox",()=>RefreshHub(),180);
    }catch{if(session==accountView){session.Visibility=Visibility.Visible;state.Text="Sign out in Roblox settings.";}}
   });
   var join=Go("Join player",delegate{
    if(accountView!=null&&accountView.CoreWebView2!=null)FollowPlayer(ProfileId(accountView.CoreWebView2.Source));
   },114);
   join.Visibility=Visibility.Collapsed;join.ToolTip="Request to join this profile in Player. Access depends on their settings.";
   var favorites=Act("Favorites",delegate{
    if(accountView!=null&&accountView.CoreWebView2!=null){
     var user=ProfileId(accountView.CoreWebView2.Source);
     if(user!=null)Dispatcher.BeginInvoke(new Action(()=>FriendsPicks(user)));
    }
   },96);
   favorites.Visibility=Visibility.Collapsed;
   var liveButton=Act("Playing now",()=>OpenPlaying(host,state),114);
   var actions=Row(Act("Link profile",()=>BindAccount10(state),102),Gap(join,0,0,8),Gap(favorites,0,0,8),Go("Friends",()=>open(FriendsPage),92),Gap(liveButton,7),
    Gap(Act("Find player",()=>{localList=true;Switch(2);},112),7),
    Gap(Small("\uE72C","Reload",()=>{if(accountView==null)RefreshHub();else if(accountView.CoreWebView2!=null){RestoreBrowser(host);accountView.Reload();}}),5),
    Gap(leave,7),Gap(Act("Close",()=>Switch(0),76),7));
   var origin=Col(T("www.roblox.com",14,Ink,true),state);
   var panel=GridOf(false,new double[]{66,-1,35},Gap(Pair(origin,actions),12,0,12),host,
    Gap(T("Sign in here with Roblox. Select Playing now for live friend status. Open a profile for Join player. Player uses its current account.",12,Muted),22));
   stage.Child=panel;
   if(!preview||Environment.GetEnvironmentVariable("GUEST_TEST")=="1")Dispatcher.BeginInvoke(new Action(()=>{if(stage!=null&&stage.Child==panel)OpenAccount(host,state,join,favorites);}));
  }
  async void OpenAccount(Border host,TextBlock state,Button join,Button favorites){
   var browser=accountView=new WebView2();host.Child=browser;
   try{
    string dir=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(config),"RobloxWeb"+(client10.active==0?"":"-"+client10.active));
#if PREVIEW
    dir=System.IO.Path.GetFullPath(System.IO.Path.Combine("test-output","guest"+Guid.NewGuid().ToString("N")));
#endif
    var env=await CoreWebView2Environment.CreateAsync(null,dir);
    if(browser!=accountView)return;
    await browser.EnsureCoreWebView2Async(env);if(browser!=accountView)return;
    var core=browser.CoreWebView2;
    core.Settings.AreHostObjectsAllowed=false;core.Settings.IsWebMessageEnabled=false;
    core.Settings.IsPasswordAutosaveEnabled=false;core.Settings.IsGeneralAutofillEnabled=false;
    core.Settings.AreDevToolsEnabled=false;core.Settings.AreDefaultContextMenusEnabled=false;
    core.PermissionRequested+=(s,e)=>e.State=CoreWebView2PermissionState.Deny;
    core.DownloadStarting+=(s,e)=>e.Cancel=true;
    core.SourceChanged+=(s,e)=>{favorites.Visibility=join.Visibility=ProfileId(core.Source)==null?Visibility.Collapsed:Visibility.Visible;};
    core.NavigationStarting+=(s,e)=>{
     if(browser==accountView)RestoreBrowser(host);
     var scheme=e.Uri.StartsWith("roblox:",StringComparison.OrdinalIgnoreCase)||e.Uri.StartsWith("roblox-player:",StringComparison.OrdinalIgnoreCase);
     if(!Official(e.Uri)&&!scheme){e.Cancel=true;state.Text="External link blocked";return;}
     state.Text="Loading…";
    };
    core.LaunchingExternalUriScheme+=(s,e)=>{
     bool player=e.Uri.StartsWith("roblox:",StringComparison.OrdinalIgnoreCase)||e.Uri.StartsWith("roblox-player:",StringComparison.OrdinalIgnoreCase);
     e.Cancel=!player||!Official(core.Source)||!CanFollow();
     if(!e.Cancel){StepAside();follow=true;lastLaunch=Now;state.Text="Opening Player…";}
    };
    core.NewWindowRequested+=(s,e)=>{
     e.Handled=true;
     if(Official(e.Uri)){var target=e.Uri;Dispatcher.BeginInvoke(new Action(()=>{if(browser==accountView)core.Navigate(target);}));}
    };
    core.NavigationCompleted+=(s,e)=>{
#if PREVIEW
     Console.WriteLine("Roblox page "+e.IsSuccess+" "+new Uri(core.Source).AbsolutePath+" "+e.WebErrorStatus);
#endif
     state.Text=e.IsSuccess?"Roblox account":e.WebErrorStatus==CoreWebView2WebErrorStatus.OperationCanceled?"Roblox":"Could not load. Try refresh.";
    };
    core.Navigate(FriendsPage);
   }catch(Exception error){
    System.Diagnostics.Debug.WriteLine(error.Message);
#if PREVIEW
    Console.WriteLine(error.Message);
#endif
    if(accountView!=browser)return;
    ReleaseAccount();host.Child=Col(T("Roblox sign-in unavailable",20,Ink,true),Gap(T("Check your connection and Microsoft Edge WebView2 Runtime.",13,Muted),0,8),Gap(Go("Retry",RefreshHub),0,14));
    state.Text="Account offline";
   }
  }
 }
}
