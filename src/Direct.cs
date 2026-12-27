using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
namespace Hopline {
 public sealed partial class Shell {
  string pendingPlace;
  TextBox serverField;
  string directText="";
  void FocusServer(){
   if(Locked||run.On)return;
   Nav(2);if(serverField!=null){serverField.Focus();serverField.SelectAll();}
  }
  FrameworkElement DirectBar(){
   var field=serverField=new TextBox{Text=directText,MaxLength=64,FontSize=14,FontFamily=new FontFamily("Consolas"),
    Background=Brushes.Transparent,Foreground=B(Ink),CaretBrush=B(Accent),BorderThickness=new Thickness(0),
    VerticalContentAlignment=VerticalAlignment.Center,IsReadOnly=Locked||run.On};
   var prompt=T("Paste a server ID (Job ID)",13,Muted);
   prompt.Visibility=field.Text.Length==0?Visibility.Visible:Visibility.Hidden;
   field.TextChanged+=delegate{directText=field.Text;prompt.Visibility=field.Text.Length==0?Visibility.Visible:Visibility.Hidden;};
   var layer=new Grid();layer.Children.Add(prompt);layer.Children.Add(field);
   Action send=delegate{Exact(place,field.Text);};
   field.KeyDown+=delegate(object o,KeyEventArgs e){if(e.Key==Key.Enter){send();e.Handled=true;}};
   var go=Btn(T("Join by ID",13,Dark,true),108,36,Accent,"Join exact server ID",send);go.IsEnabled=!Locked&&!run.On;
   return Gap(Box(Card,10,GridOf(true,new double[]{-1,212,108},layer,Gap(T(NameOf(place),13,Muted),10,0,14),go),10,Line),0,0,0,10);
  }
  void Exact(string game,string raw){
   if(client10.offline){Note("Offline mode is on.");return;}
   if(OfflineNow()){Note("Waiting for Roblox to reconnect.");return;}
   if(run.On||Locked||closing||autoDialog||Now<panicUntil)return;
   string id=raw.Trim().ToLowerInvariant();
   if(!History.ValidJob(id)){Note("Paste the full server ID, including hyphens.",true);return;}
   if(game==null){Note("Load the game first so Roblox knows which place to open.",true);return;}
   if(Now-lastLaunch<3000){Note("Please wait a moment before hopping again.",true);return;}
   if(!Scan()||!RememberLive())return;
   if(live.active&&live.accepted&&live.job==id){Note("Already in that server.");return;}
   if(game==place&&Browser.DistinctListings(pool).Any(r=>String.Equals(r.id,id,StringComparison.OrdinalIgnoreCase)&&Browser.Fresh(r,DateTime.UtcNow)&&r.CapacityKnown&&r.Space==0)){Note("That exact server is listed as full. No join sent.",true);return;}
   try{
    stopReason=null;
    if(!history.Seen(id))history.Reserve(game,id);
    Launch(game,new Room{id=id},false);
   }catch{Note("Unable to record the server. No request sent.",true);}
   Render();SetCadence();
  }
  sealed class Slot{
   public string game,id;public Border box;public long until;public Room observed;
  }
  readonly List<Slot> slots=new List<Slot>();
  CancellationTokenSource checking;
  long checkDue;
  string checkKey;
  void EndChecks(){
   if(checking!=null){checking.Cancel();checking.Dispose();checking=null;}
   checkKey=null;slots.Clear();checkDue=0;
  }
  void UpdateSlots(){
   foreach(var slot in slots){
    bool show=slot.until>Now&&!Locked&&!run.On&&!(live.active&&live.accepted&&live.job==slot.id);
    if(!show){slot.box.Child=null;continue;}
    if(slot.box.Child==null)slot.box.Child=Btn("Join",73,32,Slate,"Rejoin "+slot.id,delegate{
     if(slot.until>Now&&slots.Contains(slot))ExactHistorySlot(slot);
     else UpdateSlots();
    });
   }
  }
  // A history Join button advertises an observed public opening. Recheck that
  // exact server instead of treating its 15-second display lease as a reservation.
  async void ExactHistorySlot(Slot slot){
   if(slot==null||!slots.Contains(slot)||slot.until<=Now||OfflineNow()||closing||Locked||run.On||autoDialog||Now<panicUntil)return;
   if(Now-lastLaunch<3000){Note("Please wait a moment before hopping again.",true);return;}
   if(!preview&&Browser.Wait>0){Note("Roblox rate limit. Retry in "+Browser.Wait+" seconds.",true);return;}
   if(!Scan()||!RememberLive())return;
   if(live.active&&live.accepted&&live.job==slot.id){Note("Already in that server.");return;}
   string before=live.job,game=slot.game,id=slot.id;int generation=run.Generation;
   if(preview)PreviewJoinLink=null;
   armed=true;ReadIsland();int seq=++sequence;
   network.Cancel();network.Dispose();network=new CancellationTokenSource();var token=network.Token;
   busy=true;lastRefresh=Now;Note("Checking that server's open seats...");
   try{
    Func<string,int,string,CancellationToken,Task<Page>> load=SeatPage;
#if PREVIEW
    // Legacy preview harnesses inject public rows through Listed; no network.
    if(preview&&PreviewFreshPage==null&&slot.observed!=null)load=(g,d,c,t)=>Task.FromResult(new Page{data=new List<Room>{slot.observed}});
#endif
    var fresh=await Browser.VerifyFresh(game,0,slot.observed??new Room{id=id},true,1,1,
       rows=>rows.ToList(),r=>true,load,token,null,preview?(Func<int,CancellationToken,Task>)((ms,ct)=>Task.FromResult(0)):null);
    if(closing||seq!=sequence||generation!=run.Generation||token.IsCancellationRequested)return;
    if(!slots.Contains(slot)||!Scan()||!RememberLive()||before!=live.job){Note("Your session changed. No rejoin sent.",true);return;}
    var pick=fresh.Pick;
    if(pick==null||!Browser.Fresh(pick,DateTime.UtcNow)||!Browser.HasCapacity(pick,1,1,false)){
     slot.until=0;Note("That history server is no longer confirmed open. No rejoin sent.",true);return;
    }
    if(!history.Seen(id)&&!history.Reserve(game,id)){Note("Unable to record the server. No rejoin sent.",true);return;}
    if(!Browser.Fresh(pick,DateTime.UtcNow)){Note("That seat check expired. No rejoin sent.",true);return;}
    Launch(game,pick,false,true);
   }catch{
    if(!closing&&seq==sequence&&generation==run.Generation&&!token.IsCancellationRequested){slot.until=0;Note("Could not verify that server. No rejoin sent.",true);}
   }finally{
    if(seq==sequence)busy=false;armed=false;
    if(!closing){Render();ReadIsland();SetCadence();}
   }
  }

  void CheckVisible(){
   if(sleeping||view!=2||compact||closing||run.On||Locked||slots.Count==0)return;
   UpdateSlots();
   if(checking!=null||Now<checkDue||preview||WindowState==WindowState.Minimized)return;
   checking=new CancellationTokenSource();CheckPages(checking);
  }
  void Listed(string game,IEnumerable<Room> rooms){
   foreach(var r in Browser.DistinctListings(rooms)){
    if(r==null||!History.ValidJob(r.id))continue;
    foreach(var s in slots)if(s.game==game&&String.Equals(s.id,r.id,StringComparison.OrdinalIgnoreCase))
     {s.observed=r;s.until=Browser.HasCapacity(r,1,1,false)?Now+15000:0;}
   }
   UpdateSlots();
  }
  async void CheckPages(CancellationTokenSource owner){
   var token=owner.Token;
   try{
    var pages=new Queue<Tuple<string,string>>();
    foreach(var game in slots.Select(s=>s.game).Distinct())pages.Enqueue(Tuple.Create(game,(string)null));
    var cursors=new HashSet<string>();
    while(pages.Count>0){
     var item=pages.Dequeue();
     if(!cursors.Add(item.Item1+"/"+item.Item2))continue;
     var batch=await Browser.Load(item.Item1,0,item.Item2,token);
     if(token.IsCancellationRequested)return;
     if(batch==null||batch.data==null)break;
     Listed(item.Item1,batch.data);
     if(!String.IsNullOrEmpty(batch.nextPageCursor)&&slots.Any(s=>s.game==item.Item1&&s.until<=Now))
      pages.Enqueue(Tuple.Create(item.Item1,batch.nextPageCursor));
     if(pages.Count>0)await Task.Delay(600,token);
    }
   }catch(OperationCanceledException){}
    catch(Exception){if(!token.IsCancellationRequested)Note("Could not verify every history entry. Unverified joins are hidden.",true);}
   finally{
    if(checking==owner){checking=null;owner.Dispose();checkDue=Now+Math.Max(12,Browser.Wait)*1000L;}
   }
  }
 }
}
