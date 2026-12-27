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

 public class Post10{
  public string kind,title,body,author,state;public int id,parent;public long stamp;
 }
 public class Member10{public string name,role;}
 public class Space10{
  public string room,user,role;public string[] flags=new string[0];
  public Post10[] posts=new Post10[0];public Member10[] members=new Member10[0];
 }
 public sealed partial class Shell{
  static readonly HttpClient gateway10=new HttpClient(new HttpClientHandler{UseCookies=false,AllowAutoRedirect=false}){Timeout=TimeSpan.FromSeconds(10),MaxResponseContentBufferSize=6000000};
  Space10 space10;string address10="",secret10="",filter10="";bool posting10;
  static bool Endpoint10(string s){
   Uri u;return Uri.TryCreate(s,UriKind.Absolute,out u)&&u.UserInfo==""&&u.Query==""&&u.Fragment==""&&u.AbsolutePath=="/"&&(u.Scheme=="https"||u.Scheme=="http"&&u.Host=="127.0.0.1");
  }
  async Task Send10(string op,Post10 post,CancellationToken ct){
   if(posting10||client10.offline||!Endpoint10(address10)||secret10.Length<20){Say10("Check your connection, server and invitation.");return;}
   var a=address10;var k=secret10;posting10=true;
   try{
    using(var request=new HttpRequestMessage(HttpMethod.Post,a.TrimEnd('/')+"/v1/space")){
     var json=new JavaScriptSerializer{MaxJsonLength=6000000};
     request.Headers.Authorization=new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer",k);
     request.Content=new StringContent(json.Serialize(new {op=op,flags=op=="privacy"?post.body.Split(new[]{','},StringSplitOptions.RemoveEmptyEntries):null,id=post.id,kind=post.kind,title=post.title,body=post.body,parent=post.parent}),Encoding.UTF8,"application/json");
     using(var r=await gateway10.SendAsync(request,ct)){
      r.EnsureSuccessStatusCode();string raw=await r.Content.ReadAsStringAsync();
      var data=await Task.Run(()=>json.Deserialize<Space10>(raw),ct);ct.ThrowIfCancellationRequested();
      if(a!=address10||k!=secret10||data.posts==null||data.members==null)return;
      data.posts=data.posts.Where(x=>x!=null&&x.kind!=null&&x.title!=null&&x.body!=null&&x.author!=null&&x.body.Length<=10000).Take(200).ToArray();
      space10=data;R10();Say10(op=="post"&&data.role!="admin"?"Submitted for moderation.":"Connected   /   "+data.room);
     }
    }
   }catch(OperationCanceledException){}catch{if(!ct.IsCancellationRequested)Say10("Request rejected or server unavailable. Check your invite, permissions and posting limits.");}
   finally{posting10=false;}
  }
  void PostSpace10(Post10 post,string op="post"){
   if(space10==null||screen==null)return;
   if(op=="post"&&(post.title.Trim()==""||post.title.Length>90||post.body.Length>6000)){Say10("Use a title up to 90 characters and text up to 6,000.");return;}
   if(MessageBox.Show(this,op+"   /   "+post.title+"\n"+Short10(post.body??"",450)+"\n\nSpace   "+space10.room,"Confirm shared change",MessageBoxButton.OKCancel,MessageBoxImage.Question,MessageBoxResult.Cancel)!=MessageBoxResult.OK)return;
   _Send10(op,post,screen.Token);
  }
  async void _Send10(string op,Post10 post,CancellationToken ct){await Send10(op,post,ct);}
  static string Bracket10(string input){
   var names=input.Split(new[]{',','\n'},StringSplitOptions.RemoveEmptyEntries).Select(x=>x.Trim()).Where(x=>x!="").Distinct().Take(32).ToList();
   if(names.Count<2)return "Enter at least two participants.";
   var output=new List<string>();int round=1;
   while(names.Count>1){var next=new List<string>();for(int i=0;i<names.Count;i+=2){
    if(i+1==names.Count){next.Add(names[i]);continue;}string match=round+"."+(i/2+1);
    output.Add(match+"   "+names[i]+"   vs   "+names[i+1]);next.Add("Winner "+match);
   }names=next;round++;}return String.Join("\n",output);
  }
  void Install10(Post10 row){
   if(!Id10(Game95)&&row.kind!="theme"){Say10("Choose a game before installing.");return;}
   string key,value=row.body;
   if(row.kind=="theme"){
    if(!new[]{Accent,"#BDABFF","#FFAD94","#81F1C0"}.Contains(value)){Say10("Unsupported theme color.");return;}key="theme";
   }else if(row.kind=="panel"){
    if(value.Split('\n').Length>24||value.Split('\n').Any(x=>!Regex.IsMatch(x,@"^(count|check|timer|note|copy|formula)\|.{1,180}\r?$"))){Say10("Invalid tool panel.");return;}key="kit."+Game95;
   }else if(row.kind=="map"){
    if(value.Split(';').Length>100||value.Split(';').Any(v=>!Regex.IsMatch(v,@"^\d{1,3},\d{1,3},[01]$"))){Say10("Invalid markers.");return;}key="map."+Game95;
   }else if(row.kind=="guide")key="wiki."+Game95+"."+Short10(row.title,50);
   else return;
   if(MessageBox.Show(this,"Install "+row.title+" into "+key+"? This replaces the matching entry.","Review workshop content",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
   if(key=="theme"){person10.accent=value;Save();R10();}else Put95(key,value);Say10("Installed   /   "+key);
  }
  static int Seats10(Post10 party,Post10[] posts){
   int seats;if(!int.TryParse(party.body.Split('|')[0],out seats)||seats<1||seats>50)return 0;
   return Math.Max(0,seats-posts.Where(p=>p.parent==party.id&&p.kind=="attendance"&&p.body=="In"&&p.state=="live"&&p.author!=party.author).Select(p=>p.author).Distinct().Count());
  }
  static long Score10(IEnumerable<Post10> rows,bool best){
   var numbers=rows.Where(x=>x.state=="live"&&x.kind=="progress"&&Regex.IsMatch(x.body??"","^[0-9]{1,9}$")).Select(x=>long.Parse(x.body));
   return best?numbers.DefaultIfEmpty().Max():numbers.Sum();
  }
  void Match10(StackPanel body,Space10 s){
   var game=Entry85(Get10("looking",place??""),null,156);var style=Entry85(Get10("style"),null,165);var seats=Entry85("3",null,70);
   Action save=()=>{Put10("looking",game.Text.Trim());Put10("style",Short10(style.Text.Trim(),48));};
   var actions=new WrapPanel{Children={A10("Find party",()=>{save();R10();})}};
   if(s.role!="reader")actions.Children.Add(A10("Host for 1h",()=>{
    int n;if(!Id10(game.Text)||!int.TryParse(seats.Text,out n)||n<1||n>50){Say10("Enter a place ID and 1–50 openings.");return;}
    save();PostSpace10(new Post10{kind="party",title=game.Text,body=n+"|"+Get10("style")});}));
   Section85(body,"Party finder",Wrap("Match by place and play style within your Space. Seat counts use approved RSVPs, not reservations in Roblox."),Row(Field10("Place ID",game),Field10("Language or style",style),Field10("Openings",seats)),actions);
   long cutoff=DateTimeOffset.UtcNow.ToUnixTimeSeconds()-3600;
   var open=s.posts.Where(x=>x.state=="live"&&x.kind=="party"&&x.stamp>=cutoff&&Id10(x.title)&&(!Id10(game.Text)||x.title==game.Text)&&Has10(x.body,style.Text.Trim())).OrderByDescending(x=>x.stamp);
   int found=0;
   foreach(var x in open.Take(20)){
    int left=Seats10(x,s.posts);bool inside=s.posts.Any(p=>p.parent==x.id&&p.state=="live"&&p.kind=="attendance"&&p.author==s.user&&p.body=="In");
    if(left==0&&!inside)continue;
    var row=new WrapPanel{Children={A10("Game",()=>Switch(11,x.title))}};
    if(s.role!="reader"&&x.author!=s.user)row.Children.Add(A10(inside?"Leave":"Request",()=>PostSpace10(new Post10{kind="attendance",parent=x.id,title=x.title,body=inside?"Out":"In"})));
    body.Children.Add(GroupLine(T(x.author+"    /    "+Short10(x.body,34)+"   ·   "+left+" open"),row));found++;
   }
   if(found==0)body.Children.Add(Wrap("No matching parties in the last hour."));
   var title=Entry85("Team campaign");var target=Entry85("100",null,90);
   if(s.role!="reader")Section85(body,"Shared goals",Row(Field10("Campaign",title),Field10("Target",target),A10("Create",()=>{if(Regex.IsMatch(target.Text,@"^[1-9][0-9]{0,8}$"))PostSpace10(new Post10{kind="goal",title=title.Text,body=target.Text});else Say10("Enter a positive target.");})));
   foreach(var x in s.posts.Where(p=>p.state=="live"&&(p.kind=="goal"||p.kind=="challenge")).Take(6)){
    bool best=x.kind=="challenge";var replies=s.posts.Where(p=>p.parent==x.id&&p.state=="live"&&p.kind=="progress").ToArray();
    long goal;long.TryParse(x.body,out goal);long score=Score10(replies,best);var amount=Entry85("1",null,105);
    var leaders=replies.GroupBy(p=>p.author).OrderByDescending(g=>Score10(g,best)).Take(5).Select(g=>g.Key+"  "+Score10(g,best));
    Section85(body,Short10(x.title)+"   /   "+score+(goal>0?" of "+goal:""),new ProgressBar{Maximum=Math.Max(1,goal),Value=score,Height=6,Foreground=B(Tint10)},Wrap(String.Join("      ",leaders)),s.role=="reader"?(FrameworkElement)new Border():Row(amount,A10(best?"Submit best":"Contribute",()=>{if(Regex.IsMatch(amount.Text,"^[0-9]{1,9}$"))PostSpace10(new Post10{kind="progress",parent=x.id,title=x.title,body=amount.Text});else Say10("Use a whole score.");})));
   }
  }
  void Spaces10(StackPanel body,int page){
   bool workshop=page==15,events=page==13,play=page==28;
   string review=term.StartsWith("review.")?term.Substring(7):"";
   if(events){
    var date=Entry85(DateTime.Today.ToString("yyyy-MM-dd"),null,140);var name=Entry85("",null,230);var repeat=new ComboBox{ItemsSource=new[]{"Once","Weekly × 8","Daily × 7"},SelectedIndex=0,Width=125};
    Section85(body,"My calendar",Row(date,name,repeat,Go("Schedule",()=>{
     DateTime day;if(!DateTime.TryParseExact(date.Text,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out day)||day.Year>9998||name.Text.Trim()==""){Say10("Enter a date and event.");return;}
     for(int i=0;i<(repeat.SelectedIndex==1?8:repeat.SelectedIndex==2?7:1);i++){var ev=day.AddDays(i*(repeat.SelectedIndex==1?7:1)).ToString("yyyy-MM-dd")+" "+name.Text;if(!db.events.Contains(ev))db.events.Add(ev);}
     db.events.Sort();Save();R10();
    })),A10("Manage",()=>Switch(7)));
    foreach(string ev in db.events.Where(x=>String.CompareOrdinal(x,DateTime.Today.ToString("yyyy-MM-dd"))>=0).Take(14))body.Children.Add(GroupLine(T(ev,14,Ink),space10==null?(FrameworkElement)A10("Planner",()=>Switch(7)):A10("Share",()=>PostSpace10(new Post10{kind="event",title=Short10(ev,85),body=ev}))));
    foreach(var item in book.radar.Take(10))body.Children.Add(Wrap("Tracking   ·   "+item.name));body.Children.Add(A10("Update radar",()=>Desk(2)));
   }
   if(play){
    var launch=Entry85(place??"",null,230);var names=Pad95(Get10("bracket"),76);var show=Wrap(Bracket10(names.Text),640);
    Section85(body,"Invite players",Wrap("Copy a cross-platform Roblox link. The recipient chooses how to launch it."),Row(launch,A10("Copy link",()=>{var id=History.Place(launch.Text);if(id!=null)Copy("https://www.roblox.com/games/"+id);}),A10("Squad",()=>Desk(1))));
    Section85(body,"Single elimination",Wrap("Separate names with commas or line breaks. Share the bracket and attach result references in the Space."),names,Row(A10("Generate",()=>{Put10("bracket",names.Text);show.Text=Bracket10(names.Text);}),space10==null?(FrameworkElement)new Border():A10("Publish",()=>PostSpace10(new Post10{kind="bracket",title="Tournament",body=show.Text}))),show);
   }
   if(workshop)Section85(body,"My creations",Row(A10("Panel builder",()=>Open95(3)),A10("Design theme",()=>Switch(23)),A10("Dashboard",Dash95)));
   if(Id10(review))Section85(body,NameOf(review),Wrap(Hours(review)+" locally tracked   /   unverified"),A10("Game",()=>Switch(11,review)));
   if(space10==null){
    var address=Entry85(address10,null,245);var token=new PasswordBox{Width=205,Height=33,MaxLength=150};
    Section85(body,"Connect to a private Space",Wrap("Enter an HTTPS server and personal invite from someone you trust. Credentials stay in memory until disconnect. Use a private, age-appropriate group. No public matching or direct messages."),Row(Field10("Server",address),Field10("Personal invite",token),Go("Connect",()=>{
     if(!Endpoint10(address.Text)||token.Password.Length<20){Say10("Use an HTTPS origin and a personal invite.");return;}
     address10=address.Text;secret10=token.Password;token.Clear();_Send10("list",new Post10(),screen.Token);
    })),A10("Hosting guide",()=>OpenSite10("https://github.com/alexxuforu-droid/BestClient/tree/main/community")));
    return;
   }
   var s=space10;var list=s.posts;
   Section85(body,s.room+"   /   "+s.user+"   ·   "+s.role,Wrap(String.Join("    ·    ",s.members.Where(x=>x!=null).Take(40).Select(x=>x.name+" ("+x.role+")"))),
    Row(A10("Refresh",()=>_Send10("list",new Post10(),screen.Token)),A10("Disconnect",()=>{secret10="";space10=null;R10();}),A10("Activity",()=>Switch(14)),A10("Workshop",()=>Switch(15)),A10("Calendar",()=>Switch(13)),A10("Play",()=>Switch(28))));
   if(play)Match10(body,s);
   string[] kinds=workshop?new[]{"panel","guide","theme","map"}:play?new[]{"party","bracket","result","goal","challenge"}:events?new[]{"event","release"}:Id10(review)?new[]{"review"}:new[]{"activity","game","review","challenge","guide","goal","outfit","profile","record"};
   var kind=new ComboBox{ItemsSource=kinds,SelectedIndex=0,Width=140};var title=Entry85(Id10(review)?review:"",null,260);var text=Pad95(Id10(review)?Hours(review)+" (local, unverified)\n":play?"Language / playstyle / seats / starting time":"",94);
   var tools=new WrapPanel();
   if(workshop)tools.Children.Add(A10("Use current",()=>{
    string t=kind.SelectedItem as string;text.Text=t=="theme"?Tint10:t=="guide"?Read95("wiki."+Game95+".Guide"):Read95((t=="map"?"map.":"kit.")+Game95);
   }));
   if(s.role!="reader")Section85(body,"Share with this Space",Wrap("Title can be a place ID. Include date and zone for events. Reviews and results are self-reported. No passwords, private links or personal information."),Row(kind,Field10("Title or place ID",title)),text,Row(tools,Go("Submit",()=>PostSpace10(new Post10{kind=(string)kind.SelectedItem,title=title.Text.Trim(),body=text.Text}))));
   var filter=Entry85(filter10,null,270);body.Children.Add(Row(filter,A10("Filter",()=>{offset=0;filter10=filter.Text;R10();})));
   var rows=list.Where(p=>(page==14&&review==""||kinds.Contains(p.kind))&&(review==""||p.title==review)&&Has10(p.author+" "+p.kind+" "+p.title+" "+p.body,filter10)).ToList();
   foreach(var p in rows.Skip(offset).Take(12)){
    var reply=Entry85("",null,170);var actions=new WrapPanel();
    var replies=list.Where(x=>x.parent==p.id&&x.state=="live").ToArray();
    var ratings=replies.Where(x=>x.kind=="rating"&&Regex.IsMatch(x.body,"^[1-5]$")).Select(x=>int.Parse(x.body)).ToList();
    string score=ratings.Count>0?"   ★ "+ratings.Average().ToString("0.0"):"";
    string label=Short10(p.title,44)+"   /   "+p.kind+"   ·   "+p.author+score+"   #"+p.id+"   "+p.state;
    if(p.state=="pending"&&s.role=="admin"&&p.kind!="report")actions.Children.Add(A10("Approve",()=>PostSpace10(p,"approve")));
    if(s.role=="admin"||s.user==p.author)actions.Children.Add(A10("Remove",()=>PostSpace10(p,"remove"),88));
    if(p.state=="live"){
     if(new[]{"theme","map","panel","guide"}.Contains(p.kind))actions.Children.Add(A10("Install",()=>Install10(p)));
     if(Id10(p.title))actions.Children.Add(A10("Game",()=>Switch(11,p.title)));
     if(s.role!="reader"){
      Action<string,string> replyTo=(k,v)=>PostSpace10(new Post10{title=p.title,parent=p.id,kind=k,body=v});
      actions.Children.Add(reply);
      string verb=p.kind=="event"||p.kind=="party"?"attendance":p.kind=="bracket"?"result":p.kind=="challenge"||p.kind=="goal"?"progress":"rating";
      actions.Children.Add(A10(verb=="rating"?"Rate 1–5":verb,()=>replyTo(verb,reply.Text)));
      actions.Children.Add(A10("Report",()=>replyTo("report",reply.Text),76));
     }
    }
    var prior=list.Where(x=>x.title==p.title&&x.kind==p.kind&&x.author==p.author&&x.id<p.id).Select(x=>"#"+x.id);
    Section85(body,label,Wrap(p.body,420),Wrap(String.Join("    ",replies.Select(x=>x.author+"  "+Short10(x.body,50)).Concat(prior).Take(10))),actions);
   }
   if(rows.Count>12)PageButtons(body,rows.Count,12);
  }
 }

}
