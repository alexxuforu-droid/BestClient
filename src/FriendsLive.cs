using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;

namespace Hopline {
 public sealed class FriendStatus {
  public long userId,placeId;
  public string name,gameId,lastLocation;
  public int userPresenceType;
  public bool isPrivateServer;
  public bool HasServer{get{return !isPrivateServer&&userPresenceType==2&&placeId>0&&History.ValidJob(gameId);}}
  public string Label(){
   if(userPresenceType==0)return "Offline";
   if(userPresenceType==1)return "Online";
   if(userPresenceType==3)return "In Studio";
   if(userPresenceType!=2)return "Status unknown";
   if(isPrivateServer)return "Private server";
   return (String.IsNullOrWhiteSpace(lastLocation)?"Playing":lastLocation)+(HasServer?"":"  ·  Server hidden");
  }
  public string Availability(Room r){
   if(!HasServer||r==null||!String.Equals(r.id,gameId,StringComparison.OrdinalIgnoreCase)||!r.CapacityKnown)return "Unknown";
   return r.Space==0?"Full":"Open";
  }
 }
 public sealed partial class Shell {
  int friendVersion;
  long nextFriendRead;
  void RestoreBrowser(Border host){
   checkFriends9=null;++friendVersion;
   if(accountView!=null&&host.Child!=accountView){host.Child=accountView;accountView.Visibility=Visibility.Visible;}
  }
  // Run only on the official Roblox page. No tokens, cookies or contact list are persisted.
  const string ReadFriendsScript=@"(key=>{
   if(location.origin!=='https://www.roblox.com')return false;
   const ctrl=new AbortController(), timer=setTimeout(()=>ctrl.abort(),12000);
   async function read(url,data){
    const r=await fetch(url,{credentials:'include',cache:'no-store',signal:ctrl.signal,
     ...(data?{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify(data)}:{})});
    if(!r.ok)throw Error();return r.json();
   }
   (async()=>{
    const me=await read('https://users.roblox.com/v1/users/authenticated');
    if(!Number.isSafeInteger(me.id))throw Error();
    const list=await read('https://friends.roblox.com/v1/users/'+me.id+'/friends');
    const contacts=list.data.filter(x=>Number.isSafeInteger(x.id)&&x.id>0);
    const ids=contacts.map(x=>x.id), result=[];
    for(let i=0;i<ids.length;i+=50){
     const userIds=ids.slice(i,i+50);
     const [names,status]=await Promise.all([
      read('https://users.roblox.com/v1/users',{userIds}).catch(()=>({data:[]})),
      read('https://presence.roblox.com/v1/presence/users',{userIds}).catch(()=>({userPresences:[]}))]);
     for(const id of userIds){
      const u=names.data.find(x=>x.id===id)||contacts.find(x=>x.id===id);
      const p=status.userPresences.find(x=>x.userId===id)||{};
      result.push({userId:id,name:u.displayName||u.name||String(id),userPresenceType:p.userPresenceType??-1,
       gameId:p.gameId||null,isPrivateServer:p.isPrivateServer===true,placeId:p.placeId||0,lastLocation:p.lastLocation||''});
     }
    }
    return result;
   })().then(data=>window[key]=data).catch(()=>window[key]=false).finally(()=>{clearTimeout(timer);setTimeout(()=>delete window[key],15000)});
   return true;
  })('__KEY__')";
  async void OpenPlaying(Border host,TextBlock state){
   var web=accountView;
   if(web==null||web.CoreWebView2==null||!Official(web.CoreWebView2.Source)){state.Text="Open Friends first";return;}
   if(Now<nextFriendRead){state.Text="Wait a moment";return;}
   nextFriendRead=Now+5000;
   int version=++friendVersion;
   var ct=screen.Token;
   var core=web.CoreWebView2;
   string key="bc"+Guid.NewGuid().ToString("N");
   state.Text="Checking friends…";
   try{
    if(await core.ExecuteScriptAsync(ReadFriendsScript.Replace("__KEY__",key))!="true")throw new InvalidOperationException();
    for(int i=0;i<48;i++){
     await Task.Delay(275,ct);
     if(version!=friendVersion||web!=accountView||!Official(core.Source))return;
     string raw=await core.ExecuteScriptAsync("window['"+key+"']");
     if(version!=friendVersion||web!=accountView||ct.IsCancellationRequested)return;
     if(raw=="null")continue;
     if(raw=="false")break;
     var people=new JavaScriptSerializer().Deserialize<FriendStatus[]>(raw);
     if(people==null)break;
     var sorted=people.Where(f=>f!=null&&f.userId>0).OrderByDescending(f=>f.HasServer).ThenByDescending(f=>f.userPresenceType==2).ThenByDescending(f=>f.userPresenceType>0).ThenBy(f=>f.name).ToArray();
     ShowPlaying(host,state,sorted,ct,version);
     return;
    }
   }catch(OperationCanceledException){return;}catch(Exception){}
   if(version==friendVersion&&web==accountView){RestoreBrowser(host);state.Text="Sign in or retry later";}
  }
  void ShowPlaying(Border host,TextBlock state,FriendStatus[] people,CancellationToken ct,int version){
   snapshot10=people.Take(40).ToArray();snapshotTime10=DateTime.Now;
   var fetchedAt=Now;
   people=people.OrderByDescending(x=>x.userPresenceType==2).ThenBy(x=>x.placeId).ThenBy(x=>x.gameId).ToArray();
   var groups=people.Where(x=>x.userPresenceType==2&&x.placeId>0).GroupBy(x=>x.placeId).ToDictionary(x=>x.Key,x=>x.Count());
   var together=people.Where(x=>x.HasServer).GroupBy(x=>x.gameId).ToDictionary(x=>x.Key,x=>x.Count());
   if(meetCount9>0&&meetUntil9>Now&&people.Count(x=>team9.ContainsKey(x.userId)&&x.userPresenceType>=1&&x.userPresenceType<=2)>=meetCount9){
    meetCount9=0;Notify8("Your group is online");
   }
   if(meetUntil9<=Now)meetCount9=0;
   checkFriends9=()=>OpenPlaying(host,state);nextMeet9=Now+60000;
   var checkedSeats=new Dictionary<string,Room>(StringComparer.OrdinalIgnoreCase);
   var search=FieldText("");var list=new StackPanel();
   var scroll=new ScrollViewer{Content=list,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
   var count=people.Count(x=>x.userPresenceType==2);
   var heading=Pair(Col(T("Playing now",24,Ink,true),T(count+" playing   /   "+people.Length+" friends   ·   "+DateTime.Now.ToString("t"),13,Muted)),
    Row(Do9("Plan together",()=>Open9(2)),Act("Refresh",()=>OpenPlaying(host,state)),Gap(Act("Back to Roblox",()=>{RestoreBrowser(host);state.Text="Roblox account";},136),8)));
   var panel=Gap(GridOf(false,new double[]{72,54,-1},heading,GridOf(true,new double[]{154,-1},T("Friend or game",13,Muted),search),scroll),24,0,24,12);
   accountView.Visibility=Visibility.Hidden;host.Child=panel;
   state.Text="Friends snapshot";
   search.ToolTip="Filter by friend or game";
   Action draw=null;draw=()=>{
    list.Children.Clear();scroll.ScrollToTop();
    var q=search.Text.Trim();
    var matches=people.Where(f=>((f.name??"")+" "+f.lastLocation).IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0).ToArray();
    int shown=0;Action more=null;
    more=()=>{
     foreach(var f in matches.Skip(shown).Take(24)){
      if(f.userPresenceType==2&&f.placeId>0&&(shown==0||matches[shown-1].placeId!=f.placeId))
       list.Children.Add(Gap(T((f.lastLocation??NameOf(f.placeId.ToString()))+"    /    "+groups[f.placeId]+" playing",15,Tone,true),0,12,0,6));
      var line=T(f.Label(),13,Muted);
      var profile=Act("Profile",()=>{
       if(version!=friendVersion||accountView==null)return;
       RestoreBrowser(host);accountView.CoreWebView2.Navigate("https://www.roblox.com/users/"+f.userId+"/profile");
      },90);
      if(f.HasServer&&together[f.gameId]>1)line.Text+="   ·   "+together[f.gameId]+" together";
      Button team=null;
      team=Act(team9.ContainsKey(f.userId)?"Remove":"+ Group",()=>{
       if(!team9.Remove(f.userId)&&team9.Count<29)team9[f.userId]=f.name;
       meetCount9=0;draw();
      },95);
      var buttons=Row(team,Gap(profile,7));
      if(f.HasServer){
       var join=Go("Join",()=>{
        if(version!=friendVersion||ct.IsCancellationRequested)return;
        if(Now-fetchedAt>60000){line.Text="Refresh to check where they are now.";return;}
        FollowPlayer(f.userId.ToString());
       },76);
       Action<Room> updateSeats=r=>{
        string capacity=f.Availability(r);
        line.Text=f.Label()+"  ·  "+(capacity=="Open"?r.Space+" open seats":capacity=="Full"?"Full":"Capacity unknown");
        join.IsEnabled=capacity!="Full";
       };
       Room cached;
       if(checkedSeats.TryGetValue(f.gameId,out cached))updateSeats(cached);
       Button check=null;
       check=Act("Check seats",async ()=>{
        if(version!=friendVersion||!check.IsEnabled)return;
        join.IsEnabled=false;check.IsEnabled=false;line.Text="Checking public servers…";
        Room found=null;
        try{
         using(var response=await net.GetAsync("https://games.roblox.com/v1/games/"+f.placeId+"/servers/Public?sortOrder=Desc&excludeFullGames=false&limit=100",ct)){
          response.EnsureSuccessStatusCode();
          var raw=await response.Content.ReadAsStringAsync();
          var page=new JavaScriptSerializer().Deserialize<Page>(raw);
          found=page.data.FirstOrDefault(r=>r!=null&&String.Equals(r.id,f.gameId,StringComparison.OrdinalIgnoreCase));
         }
        }catch(Exception){}
        if(ct.IsCancellationRequested||version!=friendVersion)return;
        checkedSeats[f.gameId]=found;
        if(!check.IsLoaded)return;
        updateSeats(found);

        check.IsEnabled=true;
       },112);
       buttons.Children.Add(Gap(check,7));
       buttons.Children.Add(Gap(join,7));
      }
      list.Children.Add(Gap(Box(Card,11,Pair(Col(T(f.name,15,Ink,true),line),buttons),13,Line),0,4));
      shown++;
     }
     if(shown<matches.Length){
      Button next=null;next=Act("Show more",()=>{list.Children.Remove(next);more();});list.Children.Add(Gap(next,0,8));
     }
    };
    if(matches.Length==0)list.Children.Add(Wrap("No matching friends."));
    more();
   };
   search.TextChanged+=delegate{draw();};draw();
  }
 }
}
