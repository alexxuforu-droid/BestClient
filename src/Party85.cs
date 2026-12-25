using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace Hopline {
 public sealed partial class Shell {
  bool roll85,share85,wait85,sync85,skipped85,wantsInvites85;
  string sent85="",batch85,invite85,recommend85;
  long inviteEnds85,batchAt85,retryBatch85,last85,marked85;
  string[] ordered85=new string[0],roster85=new string[0];
  readonly Dictionary<string,string> arrived85=new Dictionary<string,string>();
  readonly Dictionary<string,long> seen85=new Dictionary<string,long>(),rollClock85=new Dictionary<string,long>();
  readonly Dictionary<string,Dictionary<string,int[]>> metrics85=new Dictionary<string,Dictionary<string,int[]>>();
  readonly HashSet<string> blocked85=new HashSet<string>(StringComparer.OrdinalIgnoreCase),answered85=new HashSet<string>(),candidates85=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  TextBlock board85;
  void ResetBatch85(){
   batch85=null;recommend85=null;batchAt85=retryBatch85=0;answered85.Clear();metrics85.Clear();candidates85.Clear();ordered85=roster85=new string[0];
  }
  void ClearParty85(){
   roll85=share85=wait85=sync85=skipped85=wantsInvites85=false;sent85="";invite85=null;inviteEnds85=0;
   seen85.Clear();arrived85.Clear();rollClock85.Clear();blocked85.Clear();ResetBatch85();marked85=last85=0;board85=null;
  }
  void Cast85(string value){if(room!=null&&room.connected)Publish(new Signal8{type="kit",payload=value});}
  bool RosterOK85(){return room!=null&&roster85.Length==room.votes.Count&&roster85.All(room.votes.ContainsKey);}
  bool Ready85(){return batch85!=null&&Now-batchAt85<90000&&RosterOK85()&&roster85.All(x=>x==room.Self||answered85.Contains(x));}
  int Need85(){return room==null?1:Math.Max(1,room.votes.Count);}
  bool Allowed85(Room r){
   if(room==null||!room.Host||!share85||room.Target!=place)return true;
   if(!room.connected||r==null||!Ready85()||r.Space<Need85()||!candidates85.Contains(r.id)||blocked85.Contains(r.id))return false;
   foreach(var peer in metrics85.Values){int[] m;if(peer.TryGetValue(r.id,out m)&&m[1]<Need85())return false;}return true;
  }
  void QueryBatch85(){if(batch85!=null&&ordered85.Length>0){retryBatch85=Now+20000;Cast85("ask|"+batch85+"|"+String.Join(",",ordered85));}}
  void Batch85(){BeginBatch85(true);}
  void BeginBatch85(bool show){
   if(room==null||!room.Host||!room.connected||place!=room.Target){if(show)Say85("Connect as host and load the room game first.");return;}
   if(!share85){if(show)Say85("Turn on Shared exclusions to check with members.");return;}
   ResetBatch85();batchAt85=Now;retryBatch85=Now+15000;roster85=room.votes.Keys.ToArray();
   if(BufferAge>60){if(show)Say85("Refresh Servers; the host list is out of date.");LineUp();return;}
   if(blocked85.Count>4096)blocked85.Clear(); // Older candidates must still pass a new check.
   ordered85=choices.Where(r=>History.ValidJob(r.id)&&r.id!=live.job&&!history.Seen(r.id)&&r.Space>=Need85()&&!blocked85.Contains(r.id)).Select(r=>r.id).Distinct(StringComparer.OrdinalIgnoreCase).Take(24).ToArray();
   if(ordered85.Length==0){if(show)Say85("No candidates with enough open seats. Refresh Servers.");LineUp();return;}
   candidates85.UnionWith(ordered85);batch85=Guid.NewGuid().ToString("N");QueryBatch85();LineUp();
  }
  static bool Small85(string s,int min,int max,out int n){return Int32.TryParse(s,System.Globalization.NumberStyles.None,System.Globalization.CultureInfo.InvariantCulture,out n)&&n>=min&&n<=max;}
  void PartyReceive(Signal8 s){
   var r=room;if(s==null||s.payload==null||s.sender==null||r==null||s.sender==r.Self||!r.votes.ContainsKey(s.sender))return;
   var p=s.payload.Split('|');
   if(p.Length==2&&p[0]=="roll"&&(p[1]=="-"||p[1]=="skip"||History.ValidJob(p[1]))){
    long last;if(rollClock85.TryGetValue(s.sender,out last)&&s.time<=last)return;
    arrived85[s.sender]=p[1];seen85[s.sender]=Now;rollClock85[s.sender]=s.time;
   }else if(p.Length==1&&p[0]=="withhold"&&r.Host&&share85){
    // Discard the whole batch so a late reply cannot restore a revoked decision.
    BeginBatch85(false);LineUp();
   }else if(p.Length==3&&p[0]=="ask"&&share85&&!r.Host){
    Guid q;if(!Guid.TryParseExact(p[1],"N",out q))return;
    var ids=p[2].Split(',');if(ids.Length>24||!ids.All(History.ValidJob)||ids.Distinct(StringComparer.OrdinalIgnoreCase).Count()!=ids.Length)return;
    var observations=new List<string>();
    for(int i=0;i<ids.Length&&place==r.Target&&BufferAge<=60;i++){
     var listed=pool.FirstOrDefault(x=>String.Equals(x.id,ids[i],StringComparison.OrdinalIgnoreCase));
     if(listed!=null)observations.Add(i+":"+Math.Max(0,Math.Min(9999,listed.ping.GetValueOrDefault()))+":"+Math.Max(0,Math.Min(999,listed.Space)));
    }
    Cast85("seen85|"+p[1]+"|"+String.Join(",",ids.Where(x=>history.Seen(x)||String.Equals(live.job,x,StringComparison.OrdinalIgnoreCase)))+"|"+String.Join(",",observations));
   }else if((p.Length==4&&p[0]=="seen85"||p.Length==3&&p[0]=="seen")&&share85&&r.Host&&p[1]==batch85&&RosterOK85()&&Now-batchAt85<90000){
    var rejected=p[2]==""?new string[0]:p[2].Split(',');
    if(rejected.Length>24||rejected.Any(x=>!candidates85.Contains(x)))return;
    var obs=new Dictionary<string,int[]>(StringComparer.OrdinalIgnoreCase);
    if(p.Length==4&&p[3]!=""){
     var rows=p[3].Split(',');if(rows.Length>ordered85.Length)return;
     foreach(string row in rows){var cells=row.Split(':');int ix,ping,seats;
      if(cells.Length!=3||!Small85(cells[0],0,ordered85.Length-1,out ix)||!Small85(cells[1],0,9999,out ping)||!Small85(cells[2],0,999,out seats)||obs.ContainsKey(ordered85[ix]))return;
      obs[ordered85[ix]]=new[]{ping,seats};
     }
    }
    blocked85.UnionWith(rejected);metrics85[s.sender]=obs;answered85.Add(s.sender);LineUp();
   }else if(p.Length==3&&p[0]=="play"&&wantsInvites85&&p[1]==r.Target&&Num85(p[1])){
    int seats;if(!Small85(p[2],1,999,out seats))return;
    var ms=Math.Max(0,(DateTime.UtcNow.Ticks-s.time)/TimeSpan.TicksPerMillisecond);if(ms>=120000)return;
    invite85=s.sender.Substring(0,6)+" / "+NameOf(p[1])+" / "+seats+" open seats";inviteEnds85=Now+120000-ms;Notify8("Looking to play: "+invite85);
   }else if(p.Length==1&&p[0]=="cue"&&sync85&&recorder!=null&&s.time>marked85){
    long age=DateTime.UtcNow.Ticks-s.time;if(age>TimeSpan.FromSeconds(10).Ticks||age< -TimeSpan.FromSeconds(2).Ticks)return;
    marked85=s.time;int pos=recorder.PartNumber-(int)Math.Max(0,age/TimeSpan.TicksPerSecond);
    if(pos>=0&&!highlights.Contains(pos)){highlights.Add(pos);if(highlights.Count>1000)highlights.RemoveAt(0);Notify8("Squad highlight / Save before it rolls out");}
   }
   Board85();
  }
  void Cue85(){if(sync85&&room!=null){Highlight();Cast85("cue");}}
  string Status85(string who){
   string j;if(!arrived85.TryGetValue(who,out j))return "Unknown";
   if(j=="skip")return "Opted out";
   long at;if(!seen85.TryGetValue(who,out at)||Now-at>50000)return "Unknown";
   return j=="-"?"Loading":InGame&&live.place==room.Target&&String.Equals(j,live.job,StringComparison.OrdinalIgnoreCase)?"Here":"Separated";
  }
  bool Missing85(){return room!=null&&room.Host&&wait85&&room.Target==place&&(!room.connected||room.votes.Keys.Any(x=>x!=room.Self&&Status85(x)!="Here"&&Status85(x)!="Opted out"));}
  void Board85(){
   if(!InDesk(1)||board85==null||room==null)return;
   var line=String.Join("     ",room.votes.Keys.Select(x=>x==room.Self?"You":x.Substring(0,6)+"  "+Status85(x)))+
    (share85&&room.Host?"\n"+(Ready85()?"Checked":"Pending")+" / "+(batch85!=null&&Now-batchAt85<90000&&RosterOK85()?answered85.Count:0)+" of "+Math.Max(0,room.votes.Count-1)+" member replies / "+blocked85.Count+" excluded":"")+
    (wantsInvites85&&Now<inviteEnds85?"\n"+invite85:"");if(board85.Text!=line)board85.Text=line;
  }
  void PartyTick(){
   if(!room.connected)return;
   foreach(var k in arrived85.Keys.Where(x=>!room.votes.ContainsKey(x)).ToArray()){arrived85.Remove(k);seen85.Remove(k);rollClock85.Remove(k);}
   string here=skipped85?"skip":InGame&&live.place==room.Target?live.job:"-";
   if((roll85||skipped85)&&(sent85!=here||Now-last85>=30000)){Cast85("roll|"+here);sent85=here;last85=Now;}
   if(share85&&room.Host&&room.Target==place){
    if(batch85!=null&&(!RosterOK85()||Now-batchAt85>=90000)){BeginBatch85(false);}
    else if(Now>=retryBatch85){
     if(batch85==null||Ready85()&&!choices.Any(x=>Allowed85(x)&&x.id!=live.job&&!history.Seen(x.id)))BeginBatch85(false);
     else if(!Ready85())QueryBatch85();
     else retryBatch85=Now+5000;
    }
   }Board85();
  }
  int[] Score85(Room candidate){
   var pings=new List<int>();if(candidate.ping>0)pings.Add(candidate.ping.Value);
   if(share85&&Ready85())foreach(var peer in metrics85.Values){int[] pair;if(peer.TryGetValue(candidate.id,out pair)&&pair[0]>0)pings.Add(pair[0]);}
   return new[]{pings.Count,pings.Count==0?Int32.MaxValue:pings.Max(),pings.Count==0?Int32.MaxValue:(int)pings.Average()};
  }
  Room Best85(){
   if(room==null||!room.Host||!room.connected||place!=room.Target||BufferAge>30)return null;
   return choices.Where(x=>x.Space>=Need85()&&Allowed85(x)&&x.id!=live.job&&!history.Seen(x.id)).Select(x=>new {r=x,s=Score85(x)}).
    OrderByDescending(x=>x.s[0]).ThenBy(x=>x.s[1]).ThenBy(x=>x.s[2]).ThenByDescending(x=>x.r.Space).ThenBy(x=>x.r.id,StringComparer.OrdinalIgnoreCase).Select(x=>x.r).FirstOrDefault();
  }
  void Find85(){
   var chosen=Best85();recommend85=chosen==null?null:chosen.id;
   if(chosen==null){Say85("No joint match yet. Check member replies, host connection and fresh listings.");return;}
   var s=Score85(chosen);Say85("Recommended "+chosen.Short+" / "+chosen.Space+" host-listed seats / "+(s[0]==0?"latency unknown":s[1]+" ms worst listed ping across "+s[0]+" listing(s)")+". These are server listings, not client RTT measurements.");
  }
  void JoinBest85(){
   var candidate=Best85();if(candidate==null||recommend85!=candidate.id){Find85();return;}
   if(Missing85()){Say85("Last passenger: a member has neither arrived nor opted out.");return;}Request(candidate);
  }
  void PartyView(StackPanel b){
   b.Children.Add(Wrap("Private squad tools. Leaving clears sharing, attendance and invitations."));
   if(room==null)return;
   board85=Wrap("",200);b.Children.Add(board85);Board85();
   b.Children.Add(Setting("Roll call","Report your confirmed server for this game to the room.",Toggle(roll85,x=>{roll85=x;skipped85=!x;sent85="";PartyTick();})));
   b.Children.Add(Setting("Shared exclusions","Each member opts in. Share visited matches and fresh public listing stats for up to 24 candidates.",Toggle(share85,x=>{share85=x;ResetBatch85();if(x&&room.Host)Batch85();else if(!x&&!room.Host)Cast85("withhold");LineUp();})));
   if(room.Host)b.Children.Add(Setting("Last passenger","Hold scheduled hops until each member arrives or explicitly opts out.",Toggle(wait85,x=>wait85=x)));
   b.Children.Add(Setting("POV replay","Send timestamps on save and receive markers. Videos stay local.",Toggle(sync85,x=>sync85=x)));
   b.Children.Add(Setting("Looking to Play invitations","Receive temporary game and open-seat notices from this room only.",Toggle(wantsInvites85,x=>{wantsInvites85=x;if(!x){invite85=null;inviteEnds85=0;Board85();}})));
   if(room.Host)Section85(b,"Rendezvous",Wrap("Find a server before joining. Compare seats and available server-listed pings; client-to-server latency is not measured. Enable shared exclusions on each PC for a joint check."),
    Row(Act("Check candidates",Batch85,157),Gap(Act("Find server",Find85,120),8),Gap(Go("Join suggestion",JoinBest85,138),8)));
   Section85(b,"Room invitations",Wrap("Send a two-minute invite to members with invitations enabled. No footage or Roblox account details are sent."),
    Row(Act("Looking to play",()=>{
     var current=pool.FirstOrDefault(x=>x.id==live.job);if(!room.connected||!InGame||room.Target!=live.place||place!=live.place||current==null||BufferAge>60||current.Space<=0){Say85("Connect, enter the room game and refresh its listing; at least one open seat is required.");return;}
     Cast85("play|"+live.place+"|"+Math.Min(999,current.Space));Say85("Requested a two-minute invitation to this squad.");
    },152),Gap(Act("Opt out of roll call",()=>{roll85=false;skipped85=true;sent85="";PartyTick();Redraw(1);},157),8)));
  }
 }
}

