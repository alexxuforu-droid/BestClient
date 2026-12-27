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
using System.Net.Http;
using System.Windows.Media.Media3D;
namespace Hopline {
 public sealed partial class Shell{
  IEnumerable<Post10> Posts11(params string[] kinds){return space10==null||space10.posts==null?Enumerable.Empty<Post10>():space10.posts.Where(x=>x!=null&&x.state=="live"&&kinds.Contains(x.kind));}
  void Post11(string kind,string title,string body){
   if(space10==null){Say10("Connect to your Space first.");return;}
   string flag=kind=="message"?"messages":kind=="invite"?"invites":new[]{"status","broadcast","match"}.Contains(kind)?"presence":"content";
   if(!(space10.flags??new string[0]).Contains(flag)){Say10("Enable "+flag+" under People first.");return;}
   Share105(kind,title.Trim(),body.Trim());
  }
  void Network11(StackPanel b,int id,CancellationToken ct){
   var s=space10;
   Section85(b,s==null?"Private network":s.room+"     /     "+s.user,new WrapPanel{Children={A10("Spaces",()=>Switch(14)),A10("Refresh",RefreshSpace105),A10("People",()=>Switch(45)),A10("Guilds",()=>Switch(46)),A10("Play together",()=>Switch(28)),A10("Pocket",()=>{if(space10!=null&&address10.StartsWith("https://",StringComparison.OrdinalIgnoreCase))OpenSite10(address10.TrimEnd('/')+"/mobile");else Say10("Open your trusted HTTPS Space address followed by /mobile on your phone.");})}});
   if(s==null){b.Children.Add(Wrap("Connect to an invitation-only Space. People includes privacy, matchmaking and moderated messaging. Guilds manages shared games, roles and attendance. Community features need the 11.0 gateway."));return;}
   if(id==45){
    var prefs=new WrapPanel();var checks=new Dictionary<string,CheckBox>();
    foreach(var flag in new[]{"messages","invites","presence","content"}){
     var c=new CheckBox{IsChecked=(s.flags??new string[0]).Contains(flag),Content=T(flag),Margin=new Thickness(0,6,24,8),VerticalContentAlignment=VerticalAlignment.Center};prefs.Children.Add(c);checks.Add(flag,c);}
    Section85(b,"Privacy",Wrap("New Eclipse features are opt-in. Messages and invites require adult eligibility on both accounts. Moderators can read and must approve them. Turning off presence or content removes those Eclipse posts. Earlier Space features have separate controls.",132),prefs,A10("Save privacy",()=>{if(Ask105("Apply these permissions? Turning off presence or content removes corresponding Eclipse posts."))_Send10("privacy",new Post10{body=String.Join(",",checks.Where(p=>p.Value.IsChecked==true).Select(p=>p.Key))},screen.Token);}));
    var name=Entry85("",null,170);var msg=Entry85("",null,325);msg.MaxLength=500;
    if(s.role=="adult"||s.role=="admin"){
     Section85(b,"Messenger",Wrap("Private to you, the recipient and moderators. Send a game card by entering its numeric place ID. Never share credentials or private links."),Row(Field10("Exact member name",name),Field10("Message or place ID",msg)),Row(A10("Message",()=>Post11("message",name.Text,msg.Text)),A10("Game card",()=>{if(Id10(msg.Text))Post11("invite",name.Text,msg.Text);else Say10("Enter a numeric place ID.");})));
     foreach(var p in Posts11("message","invite").Where(x=>x.author==s.user||x.title==s.user).Take(12))b.Children.Add(GroupLine(Col(T(p.author+"    →    "+p.title,13,Ice11),Wrap(p.body)),p.kind=="invite"?A10("Open",()=>Switch(11,p.body)):A10("Reply",()=>name.Text=p.author==s.user?p.title:p.author)));
    }
    var status=Entry85(Get10("status11","Available"),null,215);var match=Entry85(Get10("tags11",""),null,315);
    Section85(b,"Matchmaking",Wrap("Use comma-separated language, region, experience, objectives and play style. Match scores compare tags from the last two hours."),Row(Field10("Status",status),Field10("Tags",match)),new WrapPanel{Children={A10("Set status",()=>{Put10("status11",status.Text);Post11("status","Now",status.Text);}),A10("Find team",()=>{Put10("tags11",match.Text);Post11("match",Game95,match.Text);}),A10("Spectate",()=>Switch(43)),A10("Hunt badges",()=>Switch(49))}});
    long since=DateTimeOffset.UtcNow.ToUnixTimeSeconds()-7200;
    foreach(var p in Posts11("match","status").Where(x=>x.stamp>since).OrderByDescending(x=>MatchRate105(match.Text,x.body)).Take(22)){
     string score=p.kind=="match"?MatchRate105(match.Text,p.body)+"%   ":"";
     b.Children.Add(GroupLine(Col(T(score+p.author,14,Ice11),Wrap(p.body)),A10("Select",()=>{name.Text=p.author;Say10("Selected "+p.author+" for messaging and commendation.");})));
    }
    var praise=Entry85("");Section85(b,"Commend a teammate",Wrap("One commendation per other member, subject to moderation. No public negative votes."),Row(praise,A10("Selected",()=>praise.Text=name.Text)),Row(new[]{"Teamwork","Helpful","Reliable"}.Select(x=>A10(x,()=>Post11("commend",praise.Text,x))).ToArray()));
    foreach(var member in Posts11("commend").GroupBy(x=>x.title).OrderByDescending(x=>x.Count()))b.Children.Add(Wrap(member.Key+"     "+String.Join("     ",member.GroupBy(x=>x.body).Select(x=>x.Key+" ×"+x.Select(y=>y.author).Distinct().Count()))));
   }else{
    var eventName=Entry85("",null,180);var body=Entry85("",null,340);
    Section85(b,"One Space per guild",Wrap("Use your Space as a guild. Share recruitment, applications, ranks and attendance with the group. Ranks are descriptive. A server operator handles membership and actual access."),Row(Field10("Event, player or team",eventName),Field10("Description or rank",body)),new WrapPanel{Children={A10("Recruit",()=>Post11("guild",eventName.Text,body.Text)),A10("Apply",()=>Post11("application",eventName.Text,body.Text)),A10("Attend",()=>Post11("attendance11",eventName.Text,"Attending")),A10("Assign rank",()=>{if(s.role=="admin")Post11("rank",eventName.Text,body.Text);else Say10("Administrator access required.");}),A10("Events",()=>Switch(13))}});
    var picks=Entry85(String.Join(",",opt.Fav.Take(15)),null,345);
    Section85(b,"Shared library",Wrap("Each member contributes a selection. The most recent approved list from each member counts."),Row(picks,A10("Contribute",()=>Post11("library","Our games",String.Join(",",Ids10(picks.Text))))));
    var shared=Posts11("library").GroupBy(x=>x.author).SelectMany(g=>Ids10(g.First().body)).GroupBy(x=>x).OrderByDescending(x=>x.Count()).ToArray();
    if(shared.Length>0){b.Children.Add(T(shared.Length+" games    ·    "+shared[0].Count()+" votes for "+NameOf(shared[0].Key),14,Ice11));Shelf10(b,shared.Take(8).Select(x=>Place10(x.Key)),4,ct);}
    foreach(var p in Posts11("guild","application","rank","attendance11").Take(32))b.Children.Add(Wrap(p.kind+"    /    "+p.author+"    /    "+p.title+"    "+p.body));
   }
  }
 }
}
