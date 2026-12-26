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
using System.Web.Script.Serialization;
using Path=System.IO.Path;
namespace Hopline {
 using System.Security.Cryptography;
 using System.Net.WebSockets;
 using System.Net.Http;
 using System.Text;
 public class Signal8 {
  public string type,sender,choice,veto,job,game,pub,sig;
  public string payload;public long time;
  public byte[] Bytes(){return Encoding.UTF8.GetBytes(type+"|"+time+"|"+sender+"|"+game+"|"+job);}
 }
 internal sealed class Room8:IDisposable {
  public class Notice{public string message{get;set;}}
  public readonly string Invite,Topic,Target,Self=Guid.NewGuid().ToString("N");
  readonly byte[] encryption,auth;
  readonly ECDsaCng guest95=new ECDsaCng(256);
  public string GuestKey95{get{return Code(guest95.Key.Export(CngKeyBlobFormat.EccPublicBlob));}}
  public string pilot95,pilotKey95;
  public bool Pilot95{get{return Host?pilot95==null:pilot95==Self;}}
  public static string Finger95(string pub){try{return Code(Digest(Raw(pub))).Substring(0,12);}catch{return "";}}
  readonly ECDsaCng leader;
  readonly string fingerprint;
  public bool Host{get{return leader!=null;}}
  public readonly Dictionary<string,Signal8> votes=new Dictionary<string,Signal8>();
  public bool connected;public string status="Connecting…",latest,winning;
  public long latestAt,decisionAt;
  public readonly CancellationTokenSource end=new CancellationTokenSource();
  static readonly HttpClient relay=new HttpClient(new HttpClientHandler{UseCookies=false,AllowAutoRedirect=false}){Timeout=TimeSpan.FromSeconds(9)};
  readonly JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=8192,RecursionLimit=6};
  static string Code(byte[] b){return Convert.ToBase64String(b).TrimEnd('=').Replace('+','-').Replace('/','_');}
  static byte[] Raw(string s){string t=s.Replace('-','+').Replace('_','/');return Convert.FromBase64String(t.PadRight((t.Length+3)/4*4,'='));}
  static byte[] Digest(byte[] b){using(var sha=SHA256.Create())return sha.ComputeHash(b);}
  public Room8(string place,string invite){
   byte[] key;
   if(invite==null){
    Target=place??"0";leader=new ECDsaCng(256);
    fingerprint=Code(Digest(leader.Key.Export(CngKeyBlobFormat.EccPublicBlob)).Take(16).ToArray());
    key=new byte[24];using(var rng=RandomNumberGenerator.Create())rng.GetBytes(key);
   }else{
    var part=invite.Trim().Split('.');
    if(part.Length!=4||part[0]!="BC8"||part[1]!="0"&&History.Place(part[1])!=part[1]||part[2].Length!=32||part[3].Length!=22)throw new FormatException();
    Target=part[1];key=Raw(part[2]);fingerprint=part[3];
    if(key.Length!=24||Raw(fingerprint).Length!=16)throw new FormatException();
   }
   Invite="BC8."+Target+"."+Code(key)+"."+fingerprint;
   using(var k=new HMACSHA256(key)){
    encryption=k.ComputeHash(Encoding.ASCII.GetBytes("payload"));
    auth=k.ComputeHash(Encoding.ASCII.GetBytes("auth"));
    Topic="BC8_"+Code(k.ComputeHash(Encoding.ASCII.GetBytes("topic."+Target+"."+fingerprint))).Substring(0,32);
   }
  }
  public string Pack(Signal8 s){
   s.time=DateTime.UtcNow.Ticks;s.sender=Self;s.game=Target;
   if(s.type=="here"||s.type=="vote")s.pub=GuestKey95;
   if(!Host&&Pilot95&&(s.type=="hop"||s.type=="pick")){
    s.type="pilot"+s.type;s.pub=GuestKey95;s.sig=Code(guest95.SignData(s.Bytes()));
   }
   if(s.type=="delegate"||s.type=="hop"||s.type=="pick"||s.type=="closed"){
    if(!Host)throw new InvalidOperationException();
    s.pub=Code(leader.Key.Export(CngKeyBlobFormat.EccPublicBlob));s.sig=Code(leader.SignData(s.Bytes()));
   }
   byte[] b=Encoding.UTF8.GetBytes(json.Serialize(s));
   using(var aes=Aes.Create())using(var mac=new HMACSHA256(auth)){
    aes.Key=encryption;aes.GenerateIV();
    using(var enc=aes.CreateEncryptor()){
     var cipher=aes.IV.Concat(enc.TransformFinalBlock(b,0,b.Length)).ToArray();
     return Code(cipher.Concat(mac.ComputeHash(cipher)).ToArray());
    }
   }
  }
  public Signal8 Read(string packet){
   try{
    if(String.IsNullOrEmpty(packet)||packet.Length>3500)return null;
    byte[] b=Raw(packet);int n=b.Length-32;
    if(n<32||n%16!=0)return null;
    using(var mac=new HMACSHA256(auth)){
     byte[] tag=mac.ComputeHash(b,0,n);int diff=0;for(int i=0;i<32;i++)diff|=tag[i]^b[n+i];if(diff!=0)return null;
    }
    Signal8 s;
    using(var aes=Aes.Create()){
     aes.Key=encryption;aes.IV=b.Take(16).ToArray();
     using(var dec=aes.CreateDecryptor())s=json.Deserialize<Signal8>(Encoding.UTF8.GetString(dec.TransformFinalBlock(b,16,n-16)));
    }
    Guid id;
    if(s==null||s.game!=Target||!Guid.TryParseExact(s.sender,"N",out id)||s.sender==Self||Math.Abs(s.time-DateTime.UtcNow.Ticks)>450000000L)return null;
    if(s.type=="pilothop"||s.type=="pilotpick"){
     if(!Host||s.sender!=pilot95||s.pub!=pilotKey95||s.pub==null||s.type=="pilothop"&&(!History.ValidJob(s.job)||Target=="0")||s.type=="pilotpick"&&(s.job==null||History.Place(s.job)!=s.job))return null;
     using(var k=CngKey.Import(Raw(s.pub),CngKeyBlobFormat.EccPublicBlob))using(var v=new ECDsaCng(k))if(!v.VerifyData(s.Bytes(),Raw(s.sig)))return null;
     return s;
    }
    if(s.type=="kit"&&s.payload!=null&&s.payload.Length<=1800)return s;
    if(s.type=="vote"||s.type=="here"||s.type=="bye"){
     if(s.choice!=null&&History.Place(s.choice)!=s.choice||s.veto!=null&&History.Place(s.veto)!=s.veto)return null;
    }else{
     if(Host||s.type!="hop"&&s.type!="pick"&&s.type!="closed"&&s.type!="delegate")return null;
     if(s.type=="hop"&&(!History.ValidJob(s.job)||Target=="0")||s.type=="pick"&&(s.job==null||History.Place(s.job)!=s.job))return null;
     var pub=Raw(s.pub);if(Code(Digest(pub).Take(16).ToArray())!=fingerprint)return null;
     using(var key=CngKey.Import(pub,CngKeyBlobFormat.EccPublicBlob))using(var signer=new ECDsaCng(key)){
      if(!signer.VerifyData(s.Bytes(),Raw(s.sig)))return null;
     }
    }
    return s;
   }catch{return null;}
  }
  public void Record(Signal8 s){
   Signal8 prior;
   if(votes.TryGetValue(s.sender,out prior)&&s.time<=prior.time)return;
   if(s.type=="bye")votes.Remove(s.sender);
   else if(votes.Count<30||votes.ContainsKey(s.sender))votes[s.sender]=s;
  }
  public string Pick(){
   var blocked=new HashSet<string>(votes.Values.Select(x=>x.veto));
   return votes.Values.Select(x=>x.choice).Where(x=>x!=null&&!blocked.Contains(x)).GroupBy(x=>x).OrderByDescending(x=>x.Count()).ThenBy(x=>x.Key,StringComparer.Ordinal).Select(x=>x.Key).FirstOrDefault();
  }
  public static async Task Post(string topic,string packet,CancellationToken ct){
   using(var req=new HttpRequestMessage(HttpMethod.Post,"https://ntfy.sh/"+topic)){
    req.Headers.Add("X-Cache","no");req.Headers.Add("X-Firebase","no");req.Content=new StringContent(packet);
    using(var response=await relay.SendAsync(req,ct).ConfigureAwait(false))response.EnsureSuccessStatusCode();
   }
  }
  public async Task Listen(Action<string> message,Action<bool> ready){
   var token=end.Token;
   while(!token.IsCancellationRequested){
    try{
     using(var socket=new ClientWebSocket()){
      using(var timeout=CancellationTokenSource.CreateLinkedTokenSource(token)){
       timeout.CancelAfter(14000);await socket.ConnectAsync(new Uri("wss://ntfy.sh/"+Topic+"/ws"),timeout.Token).ConfigureAwait(false);
      }
      var buf=new byte[8192];ready(true);
      while(!token.IsCancellationRequested){
       int n=0;WebSocketReceiveResult result;
       do{
        if(n==buf.Length)throw new IOException();
        result=await socket.ReceiveAsync(new ArraySegment<byte>(buf,n,buf.Length-n),token).ConfigureAwait(false);
        if(result.MessageType==WebSocketMessageType.Close)throw new IOException();n+=result.Count;
       }while(!result.EndOfMessage);
       var frame=new JavaScriptSerializer().Deserialize<Notice>(Encoding.UTF8.GetString(buf,0,n));
       if(frame!=null&&frame.message!=null)message(frame.message);
      }
     }
    }catch{if(token.IsCancellationRequested)return;ready(false);}
    try{await Task.Delay(15000,token).ConfigureAwait(false);}catch{return;}
   }
  }
  public void Dispose(){guest95.Dispose();end.Cancel();if(leader!=null)leader.Dispose();}
 }
 public sealed partial class Shell{
  Room8 room;bool followRoom;string ballotDraft="",vetoDraft="",inviteDraft="",sentJob;
  long nextSend,lastReply;TextBlock roomLine;Border roomBoard;
  void ShowRoom(){
   if(!InDesk(1)||room==null||roomLine==null||roomBoard==null)return;
   roomLine.Text=room.status+"    ·    "+(room.Target=="0"?"Voting only":"Place "+room.Target);
   var panel=new StackPanel();roomBoard.Child=panel;
   if(room.winning!=null){
    var key=room.winning;
    panel.Children.Add(GroupLine(T("Party pick   ·   "+NameOf(key),18,Green,true),Act("Open servers",()=>OpenGame(key),138)));
   }
   panel.Children.Add(Gap(T(room.votes.Count+" participants    /    Votes and vetoes",16,Ink,true),0,8,0,9));
   foreach(var x in room.votes.Values){
    var s=x;
    panel.Children.Add(Gap(GridOf(true,new double[]{126,-1,-1},T(s.sender==room.Self?"You":s.sender.Substring(0,6),13,Tone,true),T(s.choice==null?"No vote":NameOf(s.choice),13,Ink),T(s.veto==null?"No veto":"Veto   "+NameOf(s.veto),13,Muted)),0,0,0,7));
   }
  }
  void StopFollowing(){followRoom=false;Redraw(1);}
  void LeaveRoom(){
   ClearGroup9();ClearParty95();
   var r=room;if(r==null)return;
   ClearParty85();room=null;followRoom=false;sentJob=null;inviteDraft="";nextSend=lastReply=0;
   if(!preview&&r.connected)ExitNotice(r);
   r.Dispose();if(!clicking&&!run.On&&recorder==null)UnregisterStop();Redraw(1);
  }
  static async void ExitNotice(Room8 r){
   try{await Room8.Post(r.Topic,r.Pack(new Signal8{type=r.Host?"closed":"bye"}),CancellationToken.None);}catch{}
  }
  void OpenRoom(bool host,bool guest=false){
   if(preview||room!=null||closing)return;
   try{
    ArmStop();if(!stopKey){Note("Free a stop shortcut first.");return;}
    var r=room=new Room8(guest?"0":place,host?null:inviteDraft);
    r.votes[r.Self]=new Signal8{sender=r.Self};inviteDraft="";Redraw(1);
    ListenRoom(r);
   }catch{Note("Check your invite code.",true);if(room==null&&!clicking&&!run.On&&recorder==null)UnregisterStop();}
  }
  async void ListenRoom(Room8 r){
   try{
    await r.Listen(packet=>Dispatcher.BeginInvoke(new Action(()=>{if(room==r)Receive(r,packet);})),ok=>Dispatcher.BeginInvoke(new Action(()=>{
     if(room!=r)return;r.connected=ok;r.status=ok?"Connected":"Relay offline · retrying";
     if(!ok){if(followRoom)Notify8("Follow paused. Re-enable after reconnecting.");followRoom=false;r.latest=null;r.latestAt=0;}
     else{sentJob=null;SendVote("here");}
     Redraw(1);
    })));
   }catch{if(room==r)LeaveRoom();}
  }
  void SendVote(string type){
   if(room==null)return;
   var prior=room.votes[room.Self];
   Publish(new Signal8{type=type,choice=prior.choice,veto=prior.veto});
  }
  async void Publish(Signal8 data){
   var r=room;if(r==null||!r.connected||preview)return;
   try{
    var packet=r.Pack(data);
    await Room8.Post(r.Topic,packet,r.end.Token);
    if(room!=r)return;
    if(data.type=="kit"&&!Signal95(data))Receive9(data);
    if(data.type=="vote"||data.type=="here")r.Record(data);
    if(data.type=="pick")r.winning=data.job;
    r.status="Connected";ShowRoom();
   }catch{if(room==r){r.status="Send failed · check relay limits";if(data.type=="hop"&&sentJob==data.job){sentJob=null;nextSend=Now+20000;}ShowRoom();}}
  }
  void Receive(Room8 r,string packet){
   var s=r.Read(packet);if(s==null)return;
   if(s.type=="pilothop"||s.type=="pilotpick"){
    if(s.time>lastPilot95){lastPilot95=s.time;Publish(new Signal8{type=s.type.Substring(5),job=s.job});}return;
   }
   if(s.type=="delegate"){
    if(s.time>lastPilot95){lastPilot95=s.time;r.pilot95=s.job;sentJob=null;if(r.Pilot95)followRoom=false;Redraw(1);Again95();}return;
   }
   if(s.type=="kit"){if(!Signal95(s)&&!Receive9(s))PartyReceive(s);return;}
   if(s.type=="closed"){LeaveRoom();Note("The host closed this squad.");return;}
   if(s.type=="hop"){
    if(s.time<=r.latestAt)return;r.latest=s.job;r.latestAt=s.time;r.status="Host   "+s.job.Substring(0,8);SquadTick();
   }else if(s.type=="pick"){
    if(s.time>r.decisionAt){r.winning=s.job;r.decisionAt=s.time;Notify8("Party pick   "+NameOf(s.job));}
   }else{
    r.Record(s);
    if(s.type=="here"&&Now>=lastReply){
     lastReply=Now+1500;SendVote("vote");
     if(r.Host){if(r.pilot95!=null)Publish(new Signal8{type="delegate",job=r.pilot95});sentJob=null;if(r.winning!=null)Publish(new Signal8{type="pick",job=r.winning});}
    }
   }
   ShowRoom();
  }
  void SquadTick(){
   var r=room;if(r==null||!r.connected||closing||Now<panicUntil)return;
   if(r.Pilot95){
    if(InGame&&live.place==r.Target&&sentJob!=live.job&&Now>=nextSend&&!Locked){
     sentJob=live.job;nextSend=Now+1500;Publish(new Signal8{type="hop",job=sentJob});
    }
    return;
   }
   if(!followRoom||r.latest==null||Locked||run.On||clicking||autoDialog||unavailable||Now-lastLaunch<3000)return;
   var job=r.latest;r.latest=null;
   if(DateTime.UtcNow.Ticks-r.latestAt>450000000L||history.Seen(job)||live.job==job)return;
   if(place!=r.Target||live.active&&live.accepted&&live.place!=r.Target){StopFollowing();Note("Squad follow paused after a game change.");return;}
   follow=false;Exact(r.Target,job);
  }
  void SquadView(StackPanel body){
   body.Children.Add(Gap(Act("Ready & rotation",()=>Open9(3),170),0,0,0,9));
   var r=room;
   if(r==null){
    var input=FieldText(inviteDraft);input.MaxLength=160;input.TextChanged+=delegate{inviteDraft=input.Text;};
    var host=Col(T(place==null?"Voting room":NameOf(place),20,Ink,true),Gap(Wrap("Invite friends to vote. Confirmed server IDs are shared only for the selected game."),0,8,0,16),Go("Create room",()=>OpenRoom(true),155));
    var guest=Col(Wrap("Paste a private invite code. Following starts off."),Gap(input,0,10,0,12),Go("Join room",()=>OpenRoom(false),142));
    body.Children.Add(GridOf(true,new double[]{-1,16,-1},Slab("Host",host),new Border(),Slab("Join",guest)));
    body.Children.Add(Gap(Wrap("Creating or joining connects to ntfy.sh. Votes and server IDs are encrypted. The relay sees connection metadata and timing. Anyone with the code can read room activity and vote. Share it privately. Roll call and coordination tools appear after joining. F7 leaves the room."),0,16));
    return;
   }
   roomLine=T("",13,Muted);
   var actions=Row(Act("Copy invite",()=>Copy(r.Invite),120),Gap(Act("Leave",LeaveRoom),8));
   if(!r.Host&&!r.Pilot95&&r.Target!="0"){
    var followBtn=Go(followRoom?"Pause following":"Follow host",()=>{
     if(followRoom){StopFollowing();return;}
     if(run.On||Locked||clicking||!r.connected||place!=r.Target||InGame&&live.place!=r.Target){Note("Load the squad game, connect and stop other automation first.");return;}
     if(MessageBox.Show(this,"Automatically follow this host to new servers in place "+r.Target+"? Already seen servers are skipped. Use Stop all to leave.","Enable following",MessageBoxButton.OKCancel)==MessageBoxResult.OK&&room==r&&r.connected){
      followRoom=true;SendVote("here");Redraw(1);SquadTick();
     }
    },153);
    actions.Children.Insert(0,Gap(followBtn,0,0,8));
    if(place!=r.Target)actions.Children.Insert(0,Gap(Act("Load game",()=>OpenGame(r.Target),109),0,0,8));
   }
   body.Children.Add(Pair(Col(T(r.Host?"Hosting":"Guest",19,Ink,true),roomLine),actions));
   var vote=FieldText(ballotDraft);var veto=FieldText(vetoDraft);
   vote.TextChanged+=delegate{ballotDraft=vote.Text;};veto.TextChanged+=delegate{vetoDraft=veto.Text;};
   var send=Go("Vote",()=>{
    if(!r.connected){Note("Wait for the connection first.");return;}
    string a=History.Place(vote.Text),b=History.Place(veto.Text);
    if(a==null&&!String.IsNullOrWhiteSpace(vote.Text)||b==null&&!String.IsNullOrWhiteSpace(veto.Text)||a!=null&&a==b){Note("Use different place IDs or Roblox links.");return;}
    Publish(new Signal8{type="vote",choice=a,veto=b});
   },90);
   body.Children.Add(Gap(GridOf(true,new double[]{65,-1,65,-1,110},T("Pick",13,Muted),vote,Gap(T("Veto",13,Muted),14),veto,send),0,17,0,9));
   var pick=Act("Choose game",()=>{
    var winner=r.Pick();if(winner==null){Note("All options vetoed or no votes yet.");return;}Publish(new Signal8{type="pick",job=winner});
   },138);
   body.Children.Add(GroupLine(Wrap("Use place IDs or links. Any veto removes a game. Highest votes win, with ties settled by ID."),r.Pilot95?(FrameworkElement)pick:T("Host decides",12,Muted)));
   roomBoard=new Border();body.Children.Add(roomBoard);ShowRoom();
   Inline85(body,2,"Squad coordination","Roll call, shared exclusions, rendezvous and private invitations.",PartyView);
  }
 }
}

