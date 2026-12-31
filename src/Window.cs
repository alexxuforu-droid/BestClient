using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Windows.Shapes;
using Path=System.IO.Path;
[assembly:AssemblyTitle("BestClient")]
[assembly:AssemblyProduct("BestClient")]
[assembly:AssemblyDescription("Windows companion for Roblox")]
[assembly:AssemblyInformationalVersion("11.0.0")]
[assembly:AssemblyVersion("11.0.0.0")]
[assembly:AssemblyFileVersion("11.0.0.0")]
namespace Hopline {
public sealed partial class Shell : Window {
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h,int id,uint mods,uint key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h,int id);
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    readonly DispatcherTimer timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
    readonly History history;
    readonly PlayerLog logs;
    readonly string config;
    readonly List<Room> pool=new List<Room>();
    readonly Dictionary<string,string> names=new Dictionary<string,string>();
    readonly int[] seats={1,2,3,5,8};
    TextBlock info;
    TextBox input;
    CheckBox keep,web,key;
    IntPtr handle;
    Session live {get{return logs.session;}}
    string place,preferred,pending,selectedBefore,lastSession;
    bool wasActive,follow=true,busy,armed,closing,keyOn,preview;
    int style,slot,sequence,serial;
    DateTime fetched=DateTime.MinValue;
    long lastLaunch=-3000;
    CancellationTokenSource network=new CancellationTokenSource();
    List<Room> choices=new List<Room>();
    void Save(){
        if(preview)return;
        try{
            Persist();
            var text=String.Join(Environment.NewLine,new[]{preferred??"",style.ToString(),slot.ToString(),key.IsChecked.ToString(),keep.IsChecked.ToString(),web.IsChecked.ToString(),follow.ToString()})+Environment.NewLine;
            if(!File.Exists(config)||File.ReadAllText(config)!=text)ProfileUpgrade.WriteSafe(config,text,true);
        }
        catch{Note("Could not save your preferences.",true);}
    }
    void SetKey(){
        if(preview){keyOn=key.IsChecked==true;return;}
        if(keyOn)UnregisterHotKey(handle,51);
        keyOn=key.IsChecked==true&&RegisterHotKey(handle,51,(uint)(opt.Shortcut==0?0x4003:opt.Shortcut==1?0x4006:0x4000),(uint)(opt.Shortcut==0?0x48:opt.Shortcut==1?0x4A:0x75));
        if(!keyOn&&key.IsChecked==true){key.IsChecked=false;Note("Shortcut in use. Use Server hop.",true);}
    }
#if PREVIEW
    DateTime? fixtureStart;
    string simulatedLink;
    Page fixturePage;
#endif
    bool Scan(){
#if PREVIEW
        if(preview&&fixtureStart.HasValue){logs.ScanFiles(fixtureStart.Value);return true;}
#endif
        if(preview)return true;
        try{logs.Scan();return true;}
        catch{Note("Unable to read local server history. Hopping paused to prevent repeats.",true);return false;}
    }
    void Manual(){
        if(run.On||autoDialog||armed||pending!=null)return;
        if(History.ValidJob(input.Text.Trim())){var id=input.Text;input.Text=place??"";Exact(place,id);return;}
        if(preview)return;
        string p=History.Place(input.Text);
        if(p==null){Note("Use a numeric place ID or a roblox.com/games/ link.",true);return;}
        follow=false;SetPlace(p);
    }
    void Detect(){
        if(run.On||autoDialog||armed||pending!=null||preview||!Scan())return;
        if(live.place==null&&logs.recentPlace==null){Note("No recent place found. Open your game or paste its Roblox link.",true);return;}
        follow=true;SetPlace(live.place??logs.recentPlace);
    }
    void SetPlace(string p,bool preserveTab=false){
        if(p==null||run.On||autoDialog)return;
        stopReason=null;
        if(p!=place){resumeCursor=null;pool.Clear();fetched=DateTime.MinValue;page=0;after=null;
            if(opt.Profiles.ContainsKey(p))Apply(opt.Profiles[p]);else Apply(opt.Defaults);
        }
        opt.Recent.Remove(p);opt.Recent.Insert(0,p);
        if(!preserveTab){if(view!=6)view=0;drawer=false;binding=-1;}
        opt.Theme=opt.Skins.ContainsKey(p)?opt.Skins[p]:0;
        preferred=place=p;Ratings95();input.Text=p;lastSession=live.job;Save();
        if(!preview&&!client10.offline&&!routeSend95)Reload();else Render();
    }
    async void Lookup(string p,CancellationToken cancel){
        if(names.ContainsKey(p)||Browser.Wait>0)return;
        try{
            var value=await Browser.Title(p,cancel);
            if(!closing&&!cancel.IsCancellationRequested){names[p]=value;Save();if(place==p){Paint();SyncHome();}}
        }catch{}
    }
    async void Reload(){if(!preview)await Fetch();else Render();}
    async Task<bool> Fetch(){
#if PREVIEW
        if(preview&&blockFetch!=null)return await blockFetch.Task;
#endif
#if PREVIEW
        if(preview&&!testListing&&fixturePage==null)return false;
#endif
        if(closing||client10.offline||place==null)return false;
        int seq=++sequence;
        network.Cancel();network.Dispose();network=new CancellationTokenSource();
        var token=network.Token;
        string p=place;
        int direction=run.On?0:style;
        bool timed=run.On;
        bool warm=pool.Count>0&&BufferAge<60;
        var incoming=new List<Room>();
        busy=true;lastRefresh=Now;
        if(!warm){pool.Clear();fetched=DateTime.MinValue;Render();}else ClockText();
        if(!warm&&pending==null&&!retrying)Note("Checking public servers…");
        if(!preview)Lookup(p,token);
        bool success=false;
        string cursor=timed&&queue.Count<LowWater?resumeCursor:null;
        bool continued=cursor!=null;
        try{
            for(int batch=0;batch<5;batch++){
#if PREVIEW
                var result=fixturePage??await Browser.Load(p,direction,cursor,token);
#else
                var result=await Browser.Load(p,direction,cursor,token);
#endif
                if(seq!=sequence||closing)return false;
                if(result==null||result.data==null)throw new InvalidOperationException("Roblox returned an unreadable server list.");
                incoming.AddRange(result.data);cursor=result.nextPageCursor;
                int available=EligibleRooms(incoming).Count;
                if(String.IsNullOrEmpty(cursor)||armed&&available>0||available>=BufferSize&&(!timed||batch>=1))break;
                if(timed&&!armed&&!HasQueue&&available>0){
                    pool.Clear();pool.AddRange(incoming);fetched=DateTime.UtcNow;Render();
                }
                if(batch<4)await Task.Delay(850,token);
            }
            SampleRooms(incoming);success=true;
        }catch(Exception e){
            if(seq!=sequence||closing)return false;
            if(!token.IsCancellationRequested&&(e is System.Net.Http.HttpRequestException||e is TaskCanceledException||e.Message.StartsWith("Roblox returned 5")))LostService();
            earliestRefresh=Now+1000L*Math.Max(6,Browser.Wait);
            if(incoming.Count==0&&continued)cursor=null;
            success=incoming.Count>0;
            if(!success&&!retrying)Note(e is InvalidOperationException?e.Message:"Could not load servers. Check the connection.",true);
        }finally{
            if(seq==sequence&&!closing){
                busy=false;
                if(success){
                    pool.Clear();pool.AddRange(incoming.Take(512));fetched=DateTime.UtcNow;
                }
                after=cursor;if(timed)resumeCursor=cursor;
                Render();if(success&&pending==null)Summary();if(page9==0)Refresh9();
            }
        }
        return success;
    }
    bool Eligible(){
        if(!Scan())return false;
        if(!RememberLive())return false;
        if(run.On)return run.Place==place&&SameGame&&(retrying||run.Anchor==null||run.Valid(live));
        // A running Player on Home has no job. Only confirmed sessions can override the selected place.
        if(follow&&live.active&&live.accepted&&live.place!=null&&place!=live.place){
            SetPlace(live.place,true);Note("Your active game changed. Check the new list before hopping.",true);return false;
        }
        return true;
    }
    // Test hooks are honored only in explicit demo/test mode. Normal mode always
    // uses the public listing and only launches after the final seat check.
    internal Func<string,int,string,CancellationToken,Task<Page>> PreviewFreshPage;
    internal string PreviewJoinLink;
    internal bool PreviewLaunchFailure;
    async Task<Page> SeatPage(string game,int direction,string cursor,CancellationToken token){
        if(!preview)return await Browser.LoadFresh(game,direction,cursor,token);
        if(PreviewFreshPage!=null)return await PreviewFreshPage(game,direction,cursor,token);
#if PREVIEW
        if(blockFetch!=null&&!await blockFetch.Task)return null;
        return fixturePage??new Page{data=pool.ToList()};
#else
        return new Page{data=new List<Room>()};
#endif
    }
    int HopTravellers(Room requested){
        return Math.Max(groupPlace9==place?party9:1,room!=null&&room.Host&&room.Target==place&&(share85||requested!=null&&String.Equals(recommend85,requested.id,StringComparison.OrdinalIgnoreCase))?Need85():1);
    }
    async void Request(Room requested){await TryJoin(requested);}
    async Task TryJoin(Room requested){
        if(client10.offline){Note("Turn off offline mode before joining.");return;}
        if(Cool95>0){if(run.On)ArmRetry("Launch cooldown",Cool95);else Note("Launch cooldown   "+Cool95+"s");return;}
        if(OfflineNow()){Note("Waiting for Roblox to reconnect.");return;}
        if(followRoom){Note("Turn off squad following before hopping.");return;}
        if(Now<panicUntil||closing||armed||pending!=null||place==null||autoDialog||(!run.On&&drawer))return;
        if(run.On&&retrying&&Now<retryAt)return;
        if(!run.On&&Now-lastLaunch<3000){Note("Please wait a moment before hopping again.");return;}
        bool timed=run.On;
        int generation=run.Generation,checkSeq=-1;
        stopReason=null;
        if(preview)PreviewJoinLink=null;
        DismissWarning();armed=true;ReadIsland();
        try{
            if(input.Text.Trim().Length>0&&input.Text.Trim()!=place){Note("Load the game you entered before hopping.",true);return;}
            if(!Eligible()){if(timed)StopAuto("Auto hop stopped. Unable to verify the current game.",true);return;}
            if(!preview&&Browser.Wait>0){
                if(timed)ArmRetry("Waiting for the server list.",Browser.Wait);
                else Note("Roblox rate limit. Retry in "+Browser.Wait+" seconds.",true);
                return;
            }
            if(timed&&!preview&&Now<earliestRefresh){
                ArmRetry("Waiting for the server list.",Math.Max(2,(int)((earliestRefresh-Now+999)/1000)));return;
            }
            string before=live.job,gameId=place;
            int sort=style,filter=slot,pingFilter=ping,playersFilter=cap,fpsFilter=fps;
            int direction=timed?0:sort,travellers=HopTravellers(requested);
            UpdateButton();LineUp();
            var target=requested==null?queue.FirstOrDefault():pool.FirstOrDefault(r=>r!=null&&String.Equals(r.id,requested.id,StringComparison.OrdinalIgnoreCase))??requested;
            // Do not race a cached background page refresh. Its stale continuation
            // cannot overwrite this fresh result or launch a queued candidate.
            checkSeq=++sequence;
            network.Cancel();network.Dispose();network=new CancellationTokenSource();
            var token=network.Token;
            busy=true;lastRefresh=Now;
            Note("Checking open seats...");
            Browser.FreshSelection observed;
            try{
                observed=!timed&&requested==null&&!Off95(1)&&Read95("race")=="yes"?await Race95(gameId,seats[filter],travellers,token):await Browser.VerifyFresh(gameId,direction,target,requested!=null,seats[filter],travellers,
                   EligibleRooms,Allowed85,SeatPage,token,null,preview?(Func<int,CancellationToken,Task>)((ms,ct)=>Task.FromResult(0)):null);
            }catch(OperationCanceledException){
                if(closing||checkSeq!=sequence||generation!=run.Generation||token.IsCancellationRequested)return;
                pool.Clear();fetched=DateTime.MinValue;after=resumeCursor=null;LineUp();
                earliestRefresh=Now+6000;
                if(timed)ArmRetry("Server check timed out. No join sent.",6);
                else Note("Server check timed out. No join sent.",true);
                return;
            }catch(Exception e){
                if(closing||checkSeq!=sequence||generation!=run.Generation||token.IsCancellationRequested)return;
                pool.Clear();fetched=DateTime.MinValue;after=resumeCursor=null;LineUp();
                earliestRefresh=Now+1000L*Math.Max(6,Browser.Wait);
                if(!preview&&(e is System.Net.Http.HttpRequestException||e.Message.StartsWith("Roblox returned 5",StringComparison.Ordinal)))LostService();
                if(timed&&run.On)ArmRetry("Could not verify an open server. No join sent.",Math.Max(6,Browser.Wait));
                else Note("Could not verify an open server. No join sent.",true);
                return;
            }
            if(closing||checkSeq!=sequence||generation!=run.Generation||token.IsCancellationRequested)return;
            if(!Eligible()||place!=gameId||sort!=style||slot!=filter||ping!=pingFilter||cap!=playersFilter||fps!=fpsFilter||
               input.Text.Trim().Length>0&&input.Text.Trim()!=place||!retrying&&before!=live.job||HopTravellers(requested)!=travellers){
                if(timed)StopAuto("Auto hop stopped. Game or options changed.",true);
                else Note("The game or session changed. Check the list.",true);
                return;
            }
            if(timed&&(AcceptLate()||Paused9()))return;
            // Replace, rather than relabel, the old queue. Displayed choices
            // reflect this check; none are reserved seats.
            pool.Clear();
            if(observed.Pages>0){SampleRooms(observed.Rows);pool.AddRange(observed.Rows);fetched=observed.ObservedUtc;}
            else fetched=DateTime.MinValue;
            after=observed.NextCursor;if(timed)resumeCursor=observed.NextCursor;
            var pick=observed.Pick;
            if(pick==null){
                string reason=requested!=null?(observed.ExactRejected?"Selected server no longer has the required open seats or matching filters.":"Selected server was not confirmed in fresh public listings."):"No freshly verified servers with enough open seats.";
                if(timed)ArmRetry(reason+" Checking again.",8);
                else Note(reason+" No join sent.",true);
                return;
            }
            if(OfflineNow())return;
            if(!Browser.Fresh(pick,DateTime.UtcNow)||!Browser.HasCapacity(pick,seats[filter],HopTravellers(requested),requested==null)||
               !Allowed85(pick)||!EligibleRooms(new[]{pick}).Any(r=>String.Equals(r.id,pick.id,StringComparison.OrdinalIgnoreCase))){
                if(timed)ArmRetry("Seat check expired or changed. No join sent.",4);
                else Note("Seat check expired or changed. No join sent.",true);
                return;
            }
            if(timed&&Paused9())return;
            if(!history.Reserve(gameId,pick.id)){
                if(timed)ArmRetry("Already excluded. Selecting another server.");
                else Note("Already seen. Select another server.",true);
                return;
            }
            if(!Browser.Fresh(pick,DateTime.UtcNow)){
                history.Mark(pick.id,"Stopped");
                if(timed)ArmRetry("Seat check expired before launch. No join sent.",4);
                else Note("Seat check expired before launch. No join sent.",true);
                return;
            }
            Launch(gameId,pick,timed,true);
        }catch{
            pending=null;
            if(timed)StopAuto("Cannot verify server history. Auto hop stopped.",true);
            else Note("Could not save your history. No request sent.",true);
        }
        finally{
            if(checkSeq==sequence)busy=false;
            armed=false;
            if(!closing){
                if(generation!=run.Generation&&stopReason!=null)Note(stopReason);
                if(!timed&&pending==null&&generation==run.Generation&&info!=null&&!String.IsNullOrEmpty(info.Text))Flash(info.Text);
                Render();ReadIsland();SetCadence();
            }
        }
    }

    [System.Runtime.InteropServices.DllImport("user32.dll",EntryPoint="ShowWindow")]
    static extern bool MinimizeForHop(IntPtr window,int command);
    void StepAside(){
        if(preview||closing||!opt.MinimizeOnHop||!IsVisible||WindowState==WindowState.Minimized)return;
        // SW_SHOWMINNOACTIVE leaves the foreground application alone.
        MinimizeForHop(handle,7);
    }
    void Launch(string game,Room pick,bool timed,bool verifiedPublic=false){
            string url=Browser.Link(game,pick.id,!timed&&!followRoom&&web.IsChecked==true);
            TraceJoin("Requested  "+pick.Short);pendingPlace=game;
            ReleaseDuck95();if(nine.offer&&InGame&&live.place!=game)Tail9();
            if(clicking)EndClicks("Stopped for a server change. Verify the target before restarting.",false);
            history.Mark(pick.id,"Requested");selectedBefore=live.job;serial=live.serial;failureAtSend=live.failures;
            pending=pick.id;lateJob=null;retrying=false;
            lastLaunch=requestTime=Now;ReadIsland();
            try{
                if(preview){
                    if(PreviewLaunchFailure)throw new InvalidOperationException();
                    PreviewJoinLink=url;
#if PREVIEW
                    if(simulateLaunchFailure)throw new InvalidOperationException();
                    simulatedLink=url;
#endif
                }else{
#if PREVIEW
                    throw new InvalidOperationException();
#else
                    using(var launched=Process.Start(new ProcessStartInfo(url){UseShellExecute=true})){}
                    StepAside();
#endif
                }
                Note("Requested "+pick.Short+(verifiedPublic?". Seats checked; waiting for Roblox.":". Exact link; capacity unverified. Waiting for Roblox."));
            }catch{
                FailedJoin("Launch failed","Roblox did not launch.");
            }
    }

    void Poll(){
        if(closing)return;
        if(!preview)Pulse10();
        if(!preview&&previousFocus!=GetForegroundWindow())RegisterTools();
        if(armed){RefreshReplay();if(!preview){TickBook();ReadIsland();}return;}
        try{PollOnce();if(!preview){SleepTick();TickDesk();Observe();TickBook();ReadIsland();if(!sleeping&&!competitive&&!pressure95&&!client10.offline){if(live.active||view==3)Metrics();Watch();}}}
        catch(Exception){
            if(run.On)StopAuto("Auto hop stopped. Could not verify the current session.",true);
            else Note("Could not update the player session.",true);
        }finally{if(!closing)SetCadence();}
    }
    void PollOnce(){
        ClockText();CheckClear();RefreshReplay();CheckVisible();
        if(!Scan()){
            if(pending!=null)history.Mark(pending,"Unconfirmed");
            pending=null;if(run.On)StopAuto("Auto hop stopped. Unable to read player logs.",true);else Paint();return;
        }
        Drop9();UpdateReconnect9();
        bool changed=lastSession!=live.job||wasActive!=live.active;wasActive=live.active;
        lastSession=live.job;
        if(changed&&!RememberLive())return;if(changed)SyncHome();
        if(pending!=null){
            double age=(Now-requestTime)/1000d;
            UpdateRun();
            if(!run.On){
                string status=live.serial>serial&&live.job==pending?"Roblox is joining ":"Waiting for Roblox to open ";
                Note(status+pending.Substring(0,8).ToUpperInvariant()+"  ·  "+Math.Max(0,20-(int)age)+"s left");
            }
            if(live.active&&live.serial>serial&&live.job!=null&&live.accepted){
                Complete(pending);
            }else if(live.failures>failureAtSend){
                FailedJoin("Join failed",run.On?"Join failed. Skipping that server.":"Roblox reported a join error. Server excluded. Press Server hop for another.");
            }else if(age>=(run.On?opt.JoinTimeout:20)){
                // Silence is ambiguous. Keep the same request alive for a late
                // confirmation, then stop instead of ejecting a connected player.
                if(run.On&&age<opt.JoinTimeout+10){
                    Note("Waiting for Roblox confirmation. No new hop will be sent.",true);
                    return;
                }
                Flash("Hop unconfirmed");Result9(false);book.failures++;bad++;TraceJoin("No confirmation after "+(int)age+"s");history.Mark(pending,"Unconfirmed");pending=null;
                if(run.On)StopAuto("No confirmation from Roblox. Auto hop stopped to avoid another launch.",true);
                else {fetched=DateTime.MinValue;Note("Roblox did not confirm the join. Next hop will refresh the list.",true);Render();}
                return;
            }else {if(changed)Render();Prefetch();return;}
        }
        if(run.On){
            Advance();Prefetch();return;
        }
        if(autoDialog)return;
        if(changed){
            if(follow&&live.active&&live.accepted&&live.place!=null&&live.place!=place&&(input.Text==place||input.Text.Length==0)){SetPlace(live.place,true);return;}
            Render();
        }
        if(place==null&&live.active&&live.place!=null&&input.Text.Length==0){follow=true;SetPlace(live.place??logs.recentPlace,true);return;}
        if(!preview&&!client10.offline&&!pressure95&&!competitive&&!sleeping&&!unavailable&&place!=null&&(IsActive||(live.active&&live.place==place))&&!busy&&pending==null&&Browser.Wait==0&&fetched!=DateTime.MinValue&&RefreshTime>0&&BufferAge>=RefreshTime&&Now>=earliestRefresh)Reload();
    }
    public Shell(string dir,bool demo){
        preview=demo;islandStylePath=IslandStyleLocation(dir,demo);islandStyleId=LoadIslandStyle(islandStylePath);config=Path.Combine(dir,"settings.txt");history=new History(dir);
        logs=new PlayerLog(history,demo?Path.Combine(dir,"warm"):Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Roblox","logs"));
        replay=new ReplayControl(ExportClip);
        Layout();
        meterClock.Tick+=delegate{RefreshMeters();};
        if(demo){keyOn=true;return;}
        try{
            string[] opts=File.ReadAllLines(config);
            if(opts.Length==7){
                int v;preferred=History.Place(opts[0]);if(int.TryParse(opts[1],out v)&&v>=0&&v<4)style=v;
                if(int.TryParse(opts[2],out v)&&v>=0&&v<seats.Length)slot=v;
                key.IsChecked=opts[3]=="True";keep.IsChecked=opts[4]=="True";web.IsChecked=opts[5]=="True";follow=opts[6]=="True";
                Topmost=keep.IsChecked==true;
            }
        }catch{}
        Restore();
        var stamp=Path.Combine(dir,"imported-hopline-v1.txt");
        if(opt.ClearIndex>0&&File.Exists(stamp))opt.LastClear=Math.Max(opt.LastClear,File.GetLastWriteTimeUtc(stamp).Ticks);
        if(orbit.restore!=null){orbit.restore.Apply(opt);orbit.restore=null;}RestoreNight9();StartBook();effects=opt.Motion;competitive=cutMotion=db.competitive85;UpdatePower();
        Activated+=delegate{if(sleeping){SleepTick();if(timer.IsEnabled&&timer.Interval.TotalMilliseconds>1000)timer.Interval=TimeSpan.FromMilliseconds(200);}};
        Paint();
        SourceInitialized+=delegate{
            handle=new WindowInteropHelper(this).Handle;
            muteKey9=RegisterHotKey(handle,91,0x4003,0x55);
            HwndSource.FromHwnd(handle).AddHook(delegate(IntPtr h,int msg,IntPtr id,IntPtr lp,ref bool done){if(msg==0x312&&id.ToInt32()==89){done=true;Overlay10();return IntPtr.Zero;}
                if(msg==0x218&&id.ToInt32()==10){UpdatePower();SleepTick();}
                if(msg==0x312&&id.ToInt32()==91){done=true;Mute9();return IntPtr.Zero;}
                if(msg==0x312&&id.ToInt32()==62){done=true;Found();return IntPtr.Zero;}
                if(msg==0x312&&id.ToInt32()>=70&&id.ToInt32()<=74){done=true;Key85(id.ToInt32());return IntPtr.Zero;}
                if(msg==0x312&&id.ToInt32()==63){done=true;Highlight();return IntPtr.Zero;}
                if(msg==0x312&&id.ToInt32()==60){done=true;ToggleThrough();if(view==3)Paint();return IntPtr.Zero;}
                if(msg==0x312&&id.ToInt32()==58){done=true;Commands();return IntPtr.Zero;}
                if(msg==0x312&&id.ToInt32()==59){done=true;Rewind();return IntPtr.Zero;}
                if(msg==0x312&&id.ToInt32()==52){done=true;Emergency();return IntPtr.Zero;}
                if(msg==0x312&&id.ToInt32()==53&&captureKey){done=true;Capture();return IntPtr.Zero;}
                if(msg==0x312&&id.ToInt32()==54&&playKey){done=true;StartClicks(true);return IntPtr.Zero;}
                if(msg==0x312&&id.ToInt32()==55&&saveKey){done=true;SaveReplay();return IntPtr.Zero;}
                if(msg==0x312&&id.ToInt32()==51&&keyOn){done=true;Request(null);}return IntPtr.Zero;
            });
            Init10();SetKey();InitTools();Init85();huntKey=RegisterHotKey(handle,62,0x4003,70);markKey=RegisterHotKey(handle,63,0x4003,77);throughKey=RegisterHotKey(handle,60,0x4003,84);RegisterHotKey(handle,58,0x4002,32);RegisterHotKey(handle,59,0x4003,82);
        };
        Loaded+=delegate{
            if(Scan()){
                CheckClear();
                var p=(follow?live.place:null)??preferred??live.place??logs.recentPlace;
                if(p!=null)SetPlace(p);else{Render();Summary();}
            }else Render();
            Nav(0);if(recovered)Note("Progress recovered. Open Sessions for details.");SetupTray();Island();timer.Tick+=delegate{Poll();};timer.Start();
        };
        Closing+=delegate{closing=true;ForgetBanner11();Close10();Stop95(true);Exit9();Shutdown85();LeaveRoom();CancelEdit();PlaySummary.Archive(book,DateTime.UtcNow.Ticks);book.running=false;Checkpoint();UnregisterHotKey(handle,62);UnregisterHotKey(handle,63);SetupTray();EndHub();if(markers!=null)markers.Close();if(throughKey)UnregisterHotKey(handle,60);if(island!=null)island.Close();if(panel!=null)panel.Close();if(palette!=null)palette.Close();UnregisterHotKey(handle,58);UnregisterHotKey(handle,59);EndChecks();DismissWarning();if(recorder!=null)StopReplay("Closing");DisposeTools();run.End();UnregisterStop();timer.Stop();network.Cancel();if(keyOn)UnregisterHotKey(handle,51);Save();};
    }
#if PREVIEW
    bool simulateLaunchFailure=false,testListing=false;
    TaskCompletionSource<bool> blockFetch=null;
    public void Demo(List<Room> rooms,string title,string p){
        keyOn=true;place=p;names[p]=title;live.active=true;live.place=p;live.job="abcd1234-2222-4444-8888-0123456789ab";
        input.Text=p;pool.AddRange(rooms);opt.Recent.Add(p);fetched=DateTime.UtcNow;Render();Summary();
    }
#endif
    [STAThread] public static void Main(){
        SetProcessDPIAware();ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
        bool probe=Environment.GetCommandLineArgs().Contains("--startup-check");
        if(!Startup.Ensure()){
            Environment.ExitCode=2;
            if(!probe)MessageBox.Show("Missing application components. Reopen the original BestClient MSI and select Repair.","BestClient");
            return;
        }
        if(probe){Environment.ExitCode=ProbeDesktop();return;}
        bool first,restart=false;
        using(var mutex=new Mutex(true,@"Local\Hopline.ServerBrowser.1",out first)){
            if(!first){MessageBox.Show("BestClient is already running. Close it before opening another instance.","BestClient");return;}
            try{
                var app=new Application();
                var profile=ProfileUpgrade.Prepare(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),AppDomain.CurrentDomain.BaseDirectory);
                ProfileUpgrade.RecoverWrites(profile);
                ProfileUpgrade.Resume(profile);
                var main=new Shell(profile,false);
                app.Run(main);restart=main.restart86;
            }catch(Exception ex){MessageBox.Show("BestClient could not continue. "+ex.Message,"BestClient");}
        }
        if(restart)Process.Start(Assembly.GetExecutingAssembly().Location);
    }
}
}
