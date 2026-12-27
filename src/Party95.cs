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
namespace Hopline {

 public sealed partial class Shell{
  long lastPilot95,guestUntil95;
  Dictionary<string,string> roles95=new Dictionary<string,string>();
  Dictionary<string,string[]> likes95=new Dictionary<string,string[]>();
  Canvas board95;List<string> strokes95=new List<string>();
  void ClearParty95(){roles95.Clear();likes95.Clear();lastPilot95=guestUntil95=0;board95=null;strokes95.Clear();}
  void Stroke95(string path){
   var line=new System.Windows.Shapes.Polyline{Stroke=B(Accent),StrokeThickness=3};
   foreach(var p in path.Split(';').Take(90)){var v=p.Split(',');int x,y;if(v.Length!=2||!int.TryParse(v[0],out x)||!int.TryParse(v[1],out y)||x<0||y<0||x>640||y>300)return;line.Points.Add(new Point(x,y));}
   if(board95!=null&&line.Points.Count>1){if(board95.Children.Count>=100)board95.Children.RemoveAt(0);board95.Children.Add(line);}
  }
  bool Signal95(Signal8 s){
   if(s.payload==null||!s.payload.StartsWith("95|"))return false;
   if(room==null||Off95(2)||!room.votes.ContainsKey(s.sender))return true;
   var p=s.payload.Split('|');if(p.Length!=3)return true;
   if(p[1]=="draw"){if(strokes95.Count>=100)strokes95.RemoveAt(0);strokes95.Add(p[2]);Stroke95(p[2]);}
   if(p[1]=="role"&&new[]{"Scout","Recorder","Navigator","Player"}.Contains(p[2]))roles95[s.sender]=p[2];
   if(p[1]=="likes")likes95[s.sender]=p[2].Split(',').Where(x=>x!=""&&History.Place(x)==x).Distinct().Take(40).ToArray();
   return true;
  }
  void Party95(StackPanel b){
   var circle=Entry85("Regulars");var friends=new StackPanel();
   Action draw=()=>{friends.Children.Clear();var k="circle."+circle.Text.Trim();var set=new HashSet<string>(Read95(k).Split(',').Where(x=>x!=""));
    foreach(var f in db.friends.Take(80)){
     var id=f.Key;friends.Children.Add(GroupLine(T(f.Value,14,Ink),Row(Do9("Join player",()=>FollowPlayer(id)),Toggle(set.Contains(id),yes=>{if(yes)set.Add(id);else set.Remove(id);Put95(k,String.Join(",",set));}))));
    }
   };draw();var chips=new WrapPanel();
   foreach(string k in orbit.data.Keys.Where(x=>x.StartsWith("circle.")).ToArray()){string label=k.Substring(7);chips.Children.Add(Do9(label,()=>{circle.Text=label;draw();}));}
   Section85(b,"Friend circles",Wrap("Name a circle and load it to select saved friends. Changes save locally."),Row(circle,Do9("Load circle",draw),Do9("Saved friends",()=>Switch(2)),Do9("Delete circle",()=>{Put95("circle."+circle.Text.Trim(),null);Again95();})),chips,friends);
   Section85(b,"Private voice   /   independent of Roblox",Wrap("For consenting adults who can use voice. Open a local peer-to-peer call in your browser. Exchange connection text privately. It can disclose network addresses. No relay or recording. Close the browser tab to end audio. F7 only controls BestClient."),Do9("Open voice",LaunchVoice95));
   var r=room;
   if(r==null){Section85(b,"Temporary party",Wrap("A separate voting-only room lasts 30 minutes. No automatic server following or profile access. Share the private invite in Squad. The encrypted relay sees timing and connection metadata."),Row(Do9("Squad",()=>Desk(1)),Do9("Host guest room",()=>{if(room==null){OpenRoom(true,true);if(room!=null){guestUntil95=Now+1800000;Desk(1);}}},164)));return;}
   var roster=new StackPanel();foreach(var v in r.votes.Values){
    var id=v.sender;string role;roles95.TryGetValue(id,out role);
    string key=v.pub;
    roster.Children.Add(GroupLine(T((id==r.Self?"You":id.Substring(0,6))+"    "+(role??"Player")+"    "+(r.pilot95==id?"Leader":"")+"   "+(id==r.Self?Room8.Finger95(r.GuestKey95):Room8.Finger95(key)),14,Ink),
     r.Host&&id!=r.Self&&Room8.Finger95(key)!=""?(FrameworkElement)Do9("Pass lead",()=>{if(room!=r||!r.connected)return;r.pilot95=id;r.pilotKey95=key;Publish(new Signal8{type="delegate",job=id});Again95();}):new Border()));
   }
   string own;roles95.TryGetValue(r.Self,out own);
   Section85(b,"Party roles",Wrap("Choose your role. Confirm the recipient’s key fingerprint privately before transferring destination and voting control. The original host stays connected to relay decisions."),roster,
    Row(new[]{"Scout","Recorder","Navigator","Player"}.Select(x=>Do9(x,()=>{Cast85("95|role|"+x);roles95[r.Self]=x;Again95();},108)).ToArray()),
    Row(Do9("Refresh",Again95),Do9("Role tools",()=>{if(own=="Scout")Open9(0);else if(own=="Recorder")Nav(5);else if(own=="Navigator")Open95(1);else Desk(1);}),r.Host?(FrameworkElement)Do9("Take lead",()=>{if(room!=r)return;r.pilot95=r.pilotKey95=sentJob=null;Publish(new Signal8{type="delegate",job=""});Again95();}):new Border()));
   var liked=db.taste.Where(x=>x.Value>0).Select(x=>x.Key).Take(40).ToArray();var common=new StackPanel();
   foreach(var id in liked.Where(x=>likes95.Any(y=>y.Key!=r.Self&&r.votes.ContainsKey(y.Key)&&y.Value.Contains(x))))common.Children.Add(GroupLine(T(NameOf(id)+"   /   "+likes95.Count(x=>x.Key!=r.Self&&x.Value.Contains(id))+" matching friends",14,Tone),Do9("Open",()=>OpenGame(id))));
   Section85(b,"Mutual favorites",Wrap("Share up to 40 explicit likes with this room. Refresh to see matches."),Row(Do9("Share likes",()=>Cast85("95|likes|"+String.Join(",",liked))),Do9("Refresh",Again95)),common);
   var c=board95=new Canvas{Width=640,Height=300,Background=B(Side),ClipToBounds=true};
   foreach(string line in strokes95)Stroke95(line);
   System.Windows.Shapes.Polyline stroke=null;
   c.MouseLeftButtonDown+=(s,e)=>{stroke=new System.Windows.Shapes.Polyline{Stroke=B(Gold),StrokeThickness=3};stroke.Points.Add(e.GetPosition(c));c.Children.Add(stroke);c.CaptureMouse();};
   c.MouseMove+=(s,e)=>{if(stroke!=null&&stroke.Points.Count<90){var pt=e.GetPosition(c);if((pt-stroke.Points.Last()).Length>4)stroke.Points.Add(pt);}};
   c.MouseLeftButtonUp+=(s,e)=>{c.ReleaseMouseCapture();if(stroke==null)return;var path=String.Join(";",stroke.Points.Select(p=>Math.Max(0,Math.Min(640,(int)p.X))+","+Math.Max(0,Math.Min(300,(int)p.Y))));c.Children.Remove(stroke);stroke=null;if(room==r)Cast85("95|draw|"+path);};
   Section85(b,"Shared whiteboard",Wrap("Each completed stroke goes to connected peers. The last 100 strokes stay in this room’s memory."),new Viewbox{Child=c,StretchDirection=StretchDirection.DownOnly},Do9("Clear locally",()=>{strokes95.Clear();c.Children.Clear();}));
  }
  void LaunchVoice95(){
   if(preview)return;
   try{var f=Path.Combine(history.folder,"voice95.html");ProfileUpgrade.WriteSafe(f,Voice95,false);Process.Start(new ProcessStartInfo(f){UseShellExecute=true});}catch{Report9("Could not open your browser.");}
  }
  const string Voice95=@"<!doctype html><meta charset=utf-8><title>BestClient · Voice</title><style>body{background:#071226;color:#eef6ff;font:17px system-ui;max-width:680px;margin:6vh auto}button,textarea{background:#172d4a;color:white;border:1px solid #375678;border-radius:12px;padding:14px;font:inherit;margin:5px}textarea{width:93%}button:active{background:#337baa}</style>
<h1>Watch together</h1><p>Share a single window only with consenting peers. Sharing includes future peers until stopped. Check for private details before sharing. End sharing here, not with F7.</p>
<button id=share onclick='shareWindow()'>Share window</button><button onclick='stopShare()'>Stop sharing</button><button onclick='react(this.textContent)'>★</button><button onclick='react(this.textContent)'>GG</button><button onclick='react(this.textContent)'>♥</button><p>Both adults open this page. Start your mic, then one creates an offer. Send the output privately. The other pastes it in Input and creates an answer. Paste the answer back on the first PC and connect. Repeat for each peer. Direct networking only. Some networks block direct connections.</p>
<button id=start>Enable mic</button><button id=talk>Hold to talk</button><button onclick='location.reload()'>End call</button><p id=statusline>Mic off</p>
<textarea id=remote placeholder='Input'></textarea><button id=offer>Create offer</button><button id=answer>Create answer</button><button id=apply>Connect</button><textarea readonly id=localtext placeholder='Output'></textarea><div id=peers></div>
<script>
let mic,pending;const say=s=>statusline.textContent=s;
function mute(){if(mic)mic.getAudioTracks()[0].enabled=false}
start.onclick=async()=>{try{if(!mic){mic=await navigator.mediaDevices.getUserMedia({audio:{noiseSuppression:true,echoCancellation:true}});mute()}say('Ready · muted')}catch{say('Microphone unavailable')}};
talk.onpointerdown=e=>{talk.setPointerCapture(e.pointerId);if(mic)mic.getAudioTracks()[0].enabled=true};talk.onlostpointercapture=window.onblur=window.onpointerup=mute;
let count=0;const screens=[],channels=[];let capture;
function watch105(p,row){
 const video=document.createElement('video');video.style.width='100%';video.autoplay=true;video.muted=true;video.playsInline=true;video.controls=true;
 const pip=document.createElement('button');pip.textContent='Picture in picture';pip.onclick=async()=>{try{await video.requestPictureInPicture()}catch{say('Wait for a shared window or enable picture in picture')}};
 row.append(video,pip);
 const sender=p.addTransceiver('video',{direction:'sendrecv'}).sender;screens.push(sender);
 if(capture)sender.replaceTrack(capture.getVideoTracks()[0]).catch(()=>say('Share again'));
 const bind=c=>{channels.push(c);c.onmessage=e=>{if(['★','GG','♥'].includes(e.data))say('Peer reacted  '+e.data)}};
 p.ondatachannel=e=>bind(e.channel);bind(p.createDataChannel('reactions'));
 p.ontrack=e=>{if(e.track.kind==='video')video.srcObject=new MediaStream([e.track]);else{const a=row.querySelector('audio');a.srcObject=new MediaStream([e.track]);a.play().catch(()=>a.controls=true)}};
}
function stopShare(){const old=capture;capture=null;for(const s of screens)s.replaceTrack(null).catch(()=>{});if(old)old.getTracks().forEach(t=>t.stop());say('Sharing stopped')}
async function shareWindow(){
 try{const stream=await navigator.mediaDevices.getDisplayMedia({video:{displaySurface:'window',width:{ideal:1280},frameRate:{max:24}},audio:false});
 const track=stream.getVideoTracks()[0];if(track.getSettings().displaySurface!=='window'){stream.getTracks().forEach(t=>t.stop());say('Choose a single window');return}
 stopShare();capture=stream;track.onended=()=>{if(stream===capture)stopShare()};
 await Promise.all(screens.map(s=>s.replaceTrack(track)));say('Sharing window with all connected peers · '+track.label)
 }catch{stopShare();say('Screen sharing canceled or unavailable')}
}
function react(v){for(const c of channels)if(c.readyState==='open')c.send(v)}
function peer(){if(!mic||count>=6)throw Error('Enable mic first. Six peers maximum.');const p=new RTCPeerConnection(),row=document.createElement('p'),audio=document.createElement('audio'),vol=document.createElement('input'),label=document.createElement('span');count++;vol.type='range';vol.value=100;vol.oninput=()=>audio.volume=vol.value/100;row.append('Peer '+count+' ',label,vol,audio);peers.append(row);p.onconnectionstatechange=()=>label.textContent=p.connectionState;mic.getTracks().forEach(t=>p.addTrack(t,mic));watch105(p,row);return p}
async function signal(reply){try{let p=peer();localtext.value='';if(reply)await p.setRemoteDescription(JSON.parse(remote.value));else pending=p;p.onicecandidate=e=>{if(!e.candidate)localtext.value=JSON.stringify(p.localDescription)};await p.setLocalDescription(reply?await p.createAnswer():await p.createOffer());say('Share output privately once ready.')}catch(e){say(e.message)}}
offer.onclick=()=>signal(false);answer.onclick=()=>signal(true);apply.onclick=async()=>{try{await pending.setRemoteDescription(JSON.parse(remote.value));pending=null;say('Connecting')}catch{say('Check the answer and original offer')}};</script>";
 }

}
