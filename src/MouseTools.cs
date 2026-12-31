using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
namespace Hopline {
 public sealed partial class Shell {
  [StructLayout(LayoutKind.Sequential)]struct Point2{public int x,y;}
  [StructLayout(LayoutKind.Sequential)]struct Rect4{public int l,t,r,b;}
  [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")]static extern IntPtr WindowFromPoint(Point2 point);
  [DllImport("user32.dll")]static extern IntPtr GetAncestor(IntPtr h,uint flag);
  [DllImport("user32.dll")]static extern bool GetCursorPos(out Point2 p);
  [DllImport("user32.dll")]static extern bool ScreenToClient(IntPtr h,ref Point2 p);
  [DllImport("user32.dll")]static extern bool GetClientRect(IntPtr h,out Rect4 r);
  [DllImport("user32.dll")]static extern bool IsIconic(IntPtr h);
  [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")]static extern bool IsHungAppWindow(IntPtr h);
  [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
#if !PREVIEW
  [DllImport("user32.dll",EntryPoint="PostMessageW",ExactSpelling=true)]static extern bool PostToWindow(IntPtr h,uint msg,IntPtr wp,IntPtr lp);
#endif
  sealed class ActionPoint{
   public int X,Y,Button,Wait,W,H;
  }
  readonly List<ActionPoint> points=new List<ActionPoint>();
  readonly DispatcherTimer pulse=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(12)};
  readonly string[] buttonNames={"Left","Middle","Right"};
  readonly uint[] downCodes={0x201,0x207,0x204};
  readonly int[] flags={1,16,2};
  IntPtr gameWindow;
  Process player;
  uint owner;
  int originalWidth,originalHeight,stepNo,rounds,delivered;
  long nextStep,wheelAt,upBy,lastPaint,lastPulse,panicUntil;
  bool clicking,pressed,finalStep;
  int heldButton,binding=-1;
  IntPtr heldPosition;
  string capturedPlace,feedback="Open Roblox and hover over the spot you want to click.";
  TextBlock mouseStatus,countDisplay;
  bool captureKey,playKey;
  int actionPage;
#if PREVIEW
  bool emulateTarget,emulateVisible=true,emulateSame=true,emulateForeground=true;
  int fakePosts;
#endif
  void ArmStop(){
   if(stopKey)return;
   stopAlt=false;stopKey=preview||RegisterHotKey(handle,52,0x4000,0x76);
   if(!stopKey){stopKey=RegisterHotKey(handle,52,0x4003,0x53);stopAlt=stopKey;}
  }
  void Emergency(){
   lensRun11++;Release11();Cleanup105();Stop95(false);Stop9();panicUntil=Now+1200;End85();LeaveRoom();if(book.active!=null){pausedHunt=true;Checkpoint();Redraw(0);}CancelEdit();through=false;ApplyThrough();if(markers!=null)markers.Close();
   bool already=pending!=null;
   if(recorder!=null)StopReplay("Emergency stop. Replay disabled.");
   if(clicking)EndClicks("Emergency stop. Clicks stopped.",false);
   if(run.On)StopAuto("Stopped.");
   else{
    run.End();ResetRetries();
    if(armed||busy){sequence++;network.Cancel();busy=false;}
    if(pending!=null){history.Mark(pending,"Stopped");pending=null;}
    UnregisterStop();
   }
   binding=-1;drawer=false;
   if(autoDialog)CloseAuto();
   stopReason=already?"Stopped all tools. A request already handed to Roblox cannot be recalled.":"Stopped all tools and auto hopping.";
   Note(stopReason);Render();
  }
  bool IsOwner(){
#if PREVIEW
   return emulateTarget&&emulateSame&&gameWindow!=IntPtr.Zero&&owner==42;
#else
   try{
    uint id;
    return gameWindow!=IntPtr.Zero&&player!=null&&!player.HasExited&&
       GetWindowThreadProcessId(gameWindow,out id)!=0&&id==owner&&player.Id==(int)owner;
   }catch{return false;}
#endif
  }
  bool Usable(){
   if(!IsOwner())return false;
#if PREVIEW
   return emulateVisible&&originalWidth==1920&&originalHeight==1080;
#else
   Rect4 area;
   return IsWindowVisible(gameWindow)&&!IsIconic(gameWindow)&&!IsHungAppWindow(gameWindow)
     && GetClientRect(gameWindow,out area)&&area.r<=32767&&area.b<=32767&&(originalWidth=area.r)>0&&(originalHeight=area.b)>0;
#endif
  }
  void Feedback(string text){
   feedback=text;
   if(mouseStatus!=null)mouseStatus.Text=text;
   Note(text);ReadIsland();
  }
  void ClearPoints(){
   if(clicking)EndClicks("Stopped.",false);
   points.Clear();actionPage=0;gameWindow=IntPtr.Zero;owner=0;capturedPlace=null;
   if(player!=null){player.Dispose();player=null;}
   Feedback("Points cleared. Capture a new position in Roblox.");Paint();
  }
  void Capture(){TryPoint11();}
  bool TryPoint11(){
   if(clicking||Locked||autoDialog||binding>=0||Now<panicUntil)return false;
   try{
#if PREVIEW
    if(!emulateTarget||!emulateForeground)return false;
    gameWindow=new IntPtr(200);owner=42;originalWidth=1920;originalHeight=1080;
    var pt=new Point2{x=780+points.Count*33,y=436+points.Count*17};
#else
    IntPtr h=GetForegroundWindow();Point2 pt;uint id;Rect4 area;
    if(h==IntPtr.Zero||GetWindowThreadProcessId(h,out id)==0||id==0||IsIconic(h)||!IsWindowVisible(h)
        ||!GetCursorPos(out pt)||GetAncestor(WindowFromPoint(pt),2)!=h
        ||!ScreenToClient(h,ref pt)||!GetClientRect(h,out area)||pt.x<0||pt.y<0||pt.x>=area.r||pt.y>=area.b||pt.x>32767||pt.y>32767){
     Feedback("Hover inside the foreground Roblox game window first.");return false;
    }
    Process app=Process.GetProcessById((int)id);
    try{
     if(!String.Equals(app.ProcessName,"RobloxPlayerBeta",StringComparison.OrdinalIgnoreCase)||app.MainWindowHandle!=h||
       !String.Equals(System.IO.Path.GetFileName(app.MainModule.FileName),"RobloxPlayerBeta.exe",StringComparison.OrdinalIgnoreCase)){
      Feedback("Capture works only inside Roblox Player.");return false;
     }
     if(opt.Sequence&&points.Count>0&&(gameWindow!=h||owner!=id||!Usable()||capturedPlace!=live.place)){
      Feedback("The target changed. Clear the existing points first.");return false;
     }
     if(player!=null)player.Dispose();
     player=app;app=null;gameWindow=h;owner=id;originalWidth=area.r;originalHeight=area.b;
    }finally{if(app!=null)app.Dispose();}
#endif
    if(!opt.Sequence)points.Clear();
    if(points.Count>=32){Feedback("32 steps reached. Remove a step to add another.");return false;}
    capturedPlace=live.place;
    points.Add(new ActionPoint{W=originalWidth,H=originalHeight,X=pt.x,Y=pt.y,Button=opt.Button,Wait=opt.Interval});
    actionPage=(points.Count-1)/5;
    Feedback("Captured "+pt.x+", "+pt.y+" in Roblox. Use "+BindName(1)+" to start.");
    Paint();return true;
   }catch{Feedback("Roblox could not be verified. No point captured.");return false;}
  }
  // Every mouse message goes to the verified Player HWND, including in focused mode.
  bool focusedClicks11,releaseFailed11;
  bool AtPoint11(int x,int y){
#if PREVIEW
   return emulateForeground;
#else
   Point2 p;
   return GetForegroundWindow()==gameWindow&&GetCursorPos(out p)&&GetAncestor(WindowFromPoint(p),2)==gameWindow&&
      ScreenToClient(gameWindow,ref p)&&Math.Abs(p.x-x)<=3&&Math.Abs(p.y-y)<=3&&IsOwner();
#endif
  }
  bool SendButton(int b,IntPtr pos,bool down){
   if(!IsOwner())return false;
#if PREVIEW
   fakePosts++;return true;
#else
   if(down&&!PostToWindow(gameWindow,0x0200,IntPtr.Zero,pos))return false;
   return PostToWindow(gameWindow,downCodes[b]+(down?0u:1u),down?new IntPtr(flags[b]):IntPtr.Zero,pos);
#endif
  }
  void LetGo(){
   if(!pressed)return;
   pressed=false;
   if(!SendButton(heldButton,heldPosition,false)&&IsOwner()&&!SendButton(heldButton,heldPosition,false))releaseFailed11=true;
  }
  void EndClicks(string why,bool draw=true){
   pulse.Stop();LetGo();clicking=false;finalStep=false;focusedClicks11=false;RegisterTools();
   if(!run.On&&recorder==null)UnregisterStop();
   Feedback(releaseFailed11?"Stopped. Windows rejected the button release. Check Roblox before restarting.":why);if(draw&&!closing)Paint();
  }
  void StartClicks(bool keyboard=false){
   if(clicking){EndClicks("Click tools stopped.");return;}
   if(autoDialog||binding>=0||Locked||Now<panicUntil){Feedback("Finish the pending action or wait a moment after Stop all.");return;}
   focusedClicks11=opt.FocusClicks11&&!opt.Sequence;
   if(focusedClicks11&&!keyboard){Feedback("Hover in Roblox and press "+BindName(1)+" to start focused clicks.");return;}
   if(keyboard&&!opt.Sequence&&(focusedClicks11||points.Count==0)){
    if(!TryPoint11())return;
   }
   if(points.Count==0){Feedback("Hover inside Roblox and press "+(opt.Sequence?BindName(0):BindName(1))+".");return;}
#if PREVIEW
   if(keyboard&&!emulateForeground)return;
#else
   if(keyboard&&GetForegroundWindow()!=gameWindow){Feedback("Switch to the captured Roblox window or capture a new point.");return;}
#endif
   if(!Usable()||capturedPlace!=live.place){Feedback("Restore Roblox or capture a new point.");return;}
   ArmStop();
   if(!stopKey){Feedback("F7 and Ctrl+Alt+S are busy. Free a stop shortcut first.");return;}
   stepNo=rounds=delivered=0;pressed=finalStep=releaseFailed11=false;
   clicking=true;lastPulse=Now;upBy=0;nextStep=Now+(focusedClicks11?280:100);wheelAt=Now+opt.WheelSeconds*1000L;lastPaint=0;
   Feedback((focusedClicks11?"Focused clicks. Moving away stops them. ":"Window messages queued. Roblox may ignore them. ")+StopLabel+" stops all tools.");
   RegisterTools();Paint();pulse.Interval=TimeSpan.FromMilliseconds(20);pulse.Start();
  }
  void MouseTick(){
   if(!clicking)return;
   try{
    long now=Now;
    if(releaseFailed11){EndClicks("Release failed.");return;}
    if(!stopKey){EndClicks("Emergency shortcut unavailable. Stopped.");return;}
    if(focusedClicks11&&!AtPoint11(points[0].X,points[0].Y)){EndClicks("Stopped. Keep Roblox focused and the cursor on the target.");return;}
    if(!Usable()||capturedPlace!=live.place){
     EndClicks(IsOwner()&&IsIconic(gameWindow)?"Roblox minimized. Restore it in windowed mode and start again.":"Stopped. Check the game window and recapture with "+BindName(0)+".");return;
    }
    if(now-lastPulse>900){
     long gap=now-lastPulse;LetGo();lastPulse=now;
     if(finalStep||gap>3000||releaseFailed11){EndClicks("Stopped after a delay. Verify the target before restarting.");return;}
     nextStep=now+Math.Max(100,points[stepNo].Wait);wheelAt=now+opt.WheelSeconds*1000L;return;
    }
    lastPulse=now;if(Held9()){LetGo();nextStep=now+100;wheelAt=now+opt.WheelSeconds*1000L;return;}
    if(pressed){
     if(now<upBy)return;
     LetGo();
     if(releaseFailed11){EndClicks("Release failed.");return;}
     if(finalStep){EndClicks("Complete. "+delivered+" click requests queued.");return;}
     return;
    }
    bool wheel=opt.WheelSeconds>0&&now>=wheelAt;
    if(finalStep){EndClicks("Complete. "+delivered+" click requests.");return;}
    if(now<upBy+35||!wheel&&now<nextStep)return;
    ActionPoint pt=points[wheel?0:stepNo];
    heldButton=wheel?1:pt.Button;heldPosition=new IntPtr((ScalePoint(pt.Y,pt.H,originalHeight)<<16)|ScalePoint(pt.X,pt.W,originalWidth));
    if(!SendButton(heldButton,heldPosition,true)){EndClicks("Windows rejected the click. Check that both apps use the same permissions.");return;}
    pressed=true;
    upBy=now+(focusedClicks11?Math.Min(55,pt.Wait-35):28);delivered++;
    if(wheel){wheelAt=now+opt.WheelSeconds*1000L;nextStep=Math.Max(nextStep,now+63);}
    else{
     nextStep=now+pt.Wait;stepNo++;
     if(stepNo>=points.Count){stepNo=0;rounds++;if(opt.Loops>0&&rounds>=opt.Loops)finalStep=true;}
    }
    if(now-lastPaint>=150){lastPaint=now;if(countDisplay!=null)countDisplay.Text=delivered+" queued";ReadIsland();}
   }catch{EndClicks("Stopped because the target could not be verified.");}
   finally{
    if(clicking){
     long due=pressed?upBy:opt.WheelSeconds>0?Math.Min(wheelAt,nextStep):nextStep;
     long delay=Math.Max(8,Math.Min(focusedClicks11?32:100,due-Now));
     if(pulse.Interval.TotalMilliseconds!=delay)pulse.Interval=TimeSpan.FromMilliseconds(delay);
    }
   }
  }
  static string Describe(int code,int modifiers){
   string prefix=((modifiers&2)!=0?"Ctrl + ":"")+((modifiers&1)!=0?"Alt + ":"")+((modifiers&4)!=0?"Shift + ":"");
   return prefix+KeyInterop.KeyFromVirtualKey(code).ToString();
  }
  string BindName(int id){return id==0?Describe(opt.Capture,opt.CaptureMods):id==1?Describe(opt.Play,opt.PlayMods):Describe(opt.ClipKey,opt.ClipMods);}
  // Keep the capture and play shortcuts available to other programs outside Roblox.
  delegate void FocusEvent(IntPtr hook,uint code,IntPtr hwnd,int obj,int child,uint tid,uint time);
  [DllImport("user32.dll")]static extern IntPtr SetWinEventHook(uint first,uint last,IntPtr mod,FocusEvent fn,uint pid,uint tid,uint flags);
  [DllImport("user32.dll")]static extern bool UnhookWinEvent(IntPtr hook);
  FocusEvent focusEvent;
  IntPtr focusHook,previousFocus;
  void RegisterTools(bool probe=false){
   if(preview){captureKey=playKey=true;return;}
   if(closing)return;
   IntPtr h=previousFocus=GetForegroundWindow();uint pid;
   bool inGame=false;
   if(h!=IntPtr.Zero&&GetWindowThreadProcessId(h,out pid)!=0){
    try{using(var app=Process.GetProcessById((int)pid)){
     inGame=String.Equals(app.ProcessName,"RobloxPlayerBeta",StringComparison.OrdinalIgnoreCase)&&app.MainWindowHandle==h;
    }}catch{}
   }
   if(captureKey)UnregisterHotKey(handle,53);
   // Keep the running stop shortcut continuously registered while switching apps.
   bool keepStop11=clicking&&playKey&&!probe;
   if(playKey&&!keepStop11)UnregisterHotKey(handle,54);
   playerFocused=inGame;
   if(!inGame&&registered10){UnregisterHotKey(handle,89);registered10=false;}
   if(inGame&&timer.IsEnabled&&timer.Interval.TotalMilliseconds>1000)timer.Interval=TimeSpan.FromMilliseconds(180);bool active=opt.HotTools&&(probe||inGame);
   captureKey=active&&RegisterHotKey(handle,53,(uint)(opt.CaptureMods|0x4000),(uint)opt.Capture);
   playKey=keepStop11||(active||clicking)&&RegisterHotKey(handle,54,(uint)(opt.PlayMods|0x4000),(uint)opt.Play);
   if(active&&!probe&&(!captureKey||!playKey))Feedback("Shortcut unavailable. Choose a different binding in Tools.");
  }
  void Rebind(KeyEventArgs e){
   e.Handled=true;
   var k=e.Key==Key.System?e.SystemKey:e.Key;
   if(k==Key.Escape){binding=-1;Paint();return;}
   int vk=KeyInterop.VirtualKeyFromKey(k);
   var m=Keyboard.Modifiers;int mods=(int)m&7;
   if(mods==3&&"FRMSTHIBVPG".IndexOf((char)vk)>=0){Feedback("BestClient already uses that shortcut. "+Suggest());return;}
   if((m&ModifierKeys.Windows)!=0||vk==0x76||vk==0x75||vk==0x7B||
      (vk==0x53&&mods==3)||(vk==0x48&&mods==3)||(vk==0x4A&&mods==6)||
      !((vk>=112&&vk<=122)||(vk>=65&&vk<=90&&(mods&3)!=0))){
    Feedback("Use F1–F5, F8–F11 or Ctrl / Alt with a letter. Esc cancels.");return;
   }
   if(binding==2){
    if(Describe(vk,mods)==BindName(0)||Describe(vk,mods)==BindName(1)||(!preview&&!RegisterHotKey(handle,56,(uint)(mods|0x4000),(uint)vk))){
     Feedback("Shortcut busy. "+Suggest());return;
    }
    if(!preview)UnregisterHotKey(handle,56);
    opt.ClipKey=vk;opt.ClipMods=mods;binding=-1;Save();Paint();Note("Replay shortcut saved.");return;
   }
   if(Describe(vk,mods)==BindName(2)){Feedback("Already used for replay.");return;}
   int oldVk=binding==0?opt.Capture:opt.Play,oldMods=binding==0?opt.CaptureMods:opt.PlayMods;
   if(binding==0){opt.Capture=vk;opt.CaptureMods=mods;}else{opt.Play=vk;opt.PlayMods=mods;}
   RegisterTools(true);
   if(!captureKey||!playKey||BindName(0)==BindName(1)){
    if(binding==0){opt.Capture=oldVk;opt.CaptureMods=oldMods;}else{opt.Play=oldVk;opt.PlayMods=oldMods;}
    RegisterTools();Feedback("Shortcut busy. "+Suggest());return;
   }
   binding=-1;RegisterTools();Save();Paint();Feedback("Shortcuts saved.");
  }
  void InitTools(){
   pulse.Tick+=delegate{MouseTick();};
   if(opt.Sequence)opt.FocusClicks11=false;
   if(opt.Interval<70||opt.Interval>60000)opt.Interval=250;
   if(opt.WheelSeconds<0||opt.WheelSeconds>3600)opt.WheelSeconds=0;
   if(opt.Loops<0||opt.Loops>9999)opt.Loops=0;
   if(opt.Button<0||opt.Button>2)opt.Button=0;
   if(!preview){
    focusEvent=delegate{if(!closing)Dispatcher.BeginInvoke(new Action(delegate{if(!closing&&GetForegroundWindow()!=previousFocus)RegisterTools();}));};
    focusHook=SetWinEventHook(3,3,IntPtr.Zero,focusEvent,0,0,0);
    RegisterTools();
   }
  }
  void DisposeTools(){
   if(focusHook!=IntPtr.Zero)UnhookWinEvent(focusHook);
   pulse.Stop();LetGo();clicking=false;
   if(player!=null){player.Dispose();player=null;}
   if(saveKey&&!preview)UnregisterHotKey(handle,55);
   if(captureKey&&!preview)UnregisterHotKey(handle,53);
   if(playKey&&!preview)UnregisterHotKey(handle,54);
  }
 }
}


