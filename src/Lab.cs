using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Globalization;
using System.Security.Cryptography;
using Path=System.IO.Path;
namespace Hopline {

 public class Fields85 {
  public string guard="",area="10,10,80,40",counter="65,5,30,10",method="Route A",goal="",note="",image="",zones="",layout="";
  public int volume=-1,opacity=85;public bool quiet,restore;
  public List<string> results=new List<string>();
  public string bookmarkNote=""; public List<Bookmark85> bookmarks=new List<Bookmark85>();
 }
 public class Kit85{
  public Dictionary<string,Fields85> games=new Dictionary<string,Fields85>();
  public Dictionary<string,string> vault=new Dictionary<string,string>(),aliases=new Dictionary<string,string>(),trusted=new Dictionary<string,string>();
 }
 public sealed partial class Shell {
  Kit85 kit;bool competitive,active85;static bool cutMotion;
  string path85{get{return Path.Combine(history.folder,"field85.json");}}
  Kit85 Data85{get{return kit??(kit=(preview?null:LoadJson<Kit85>(path85))??new Kit85());}}
  Fields85 Field85(string id){
   Fields85 f;if(!Data85.games.TryGetValue(id??"0",out f))Data85.games[id??"0"]=f=new Fields85();return f;
  }
  void Store85(){if(!preview)try{AtomicJson(path85,kit);}catch{Note("Could not save toolkit preferences.",true);}}
  string state85="";int stateTab85=-1;TextBlock info85;
  void Say85(string s){state85=s;stateTab85=section==8?deskTab:-1;if(info85!=null){info85.Text=s;info85.Visibility=Visibility.Visible;}Note(s);}
  void Status85Line(StackPanel b){
   if(info85!=null)return;
   string status=stateTab85==deskTab?state85:"";
   info85=Wrap(status);info85.Foreground=B(Accent);
   info85.Visibility=String.IsNullOrEmpty(status)?Visibility.Collapsed:Visibility.Visible;
   b.Children.Add(Gap(info85,2,7,0,13));
  }
  // The field features belong in the established Sessions destinations.
  readonly bool[] shown85=new bool[6];
  FrameworkElement anchor85;
  int jump85=-1;
  static int Dest85(int i){return new[]{6,6,1,3,4,5}[i];}
  void Open85(int i){
   if(i<0||i>5)return;
   if(i>0){shown85[i]=true;jump85=i;}else jump85=-1;
   Desk(Dest85(i));
  }
  void Inline85(StackPanel b,int i,string title,string hint,Action<StackPanel> build){
   var details=new StackPanel();
   bool made=false;Button trigger=null;
   Action update=delegate{
    bool open=shown85[i];
    trigger.Content=Row(T(open?"Hide":"Show",13,Ink,true),Gap(Glyph(open?"\uE70E":"\uE70D",11,Muted),8));
    System.Windows.Automation.AutomationProperties.SetName(trigger,(open?"Hide ":"Show ")+title);
    details.Visibility=open?Visibility.Visible:Visibility.Collapsed;
    if(open&&!made){made=true;
     Status85Line(details);build(details);}
   };
   trigger=Act("Show "+title,()=>{shown85[i]=!shown85[i];update();},100);
   var summary=Col(T(title,15,Ink,true),Gap(Wrap(hint,40),0,3));
   var summaryRow=Gap(Box(Card,12,GridOf(true,new double[]{-1,111},summary,Gap(trigger,8,0,0)),13,Line),0,0,0,9);
   b.Children.Add(summaryRow);b.Children.Add(details);update();
   if(jump85==i){anchor85=summaryRow;jump85=-1;}
  }
  void Reach85(ScrollViewer scroll){
   jump85=-1;if(anchor85==null)return;var target=anchor85;anchor85=null;
   if(preview)return;
   Dispatcher.BeginInvoke(new Action(()=>{if(deskScroll==scroll&&target.IsVisible)target.BringIntoView();}),System.Windows.Threading.DispatcherPriority.Loaded);
  }
  readonly string[] keys85={"Reference   Ctrl+Alt+I","Lag report   Ctrl+Alt+B","Open link   Ctrl+Alt+V","Game bookmark   Ctrl+Alt+P","Replay GIF   Ctrl+Alt+G"};
  readonly bool[] ok85=new bool[5]; bool hasState85;
  void Init85(){hasState85=File.Exists(path85)||File.Exists(path85+".bak");for(int i=0;i<ok85.Length;i++)ok85[i]=RegisterHotKey(handle,70+i,0x4003,"IBVPG"[i]);}
  void Shutdown85(){End85();for(int i=0;i<ok85.Length;i++)if(ok85[i])UnregisterHotKey(handle,70+i);}
  void End85(){active85=armed85=black85=false;CloseRef();FinishFarm();RestoreAudio();if(job85!=null)job85.Cancel();epoch85++;}
  void Key85(int key){if(closing||preview)return;try{if(key==70)Overlay85(true);if(key==71)Report85();if(key==72)Paste85();if(key==73)Frame85();if(key==74)InstantGif85();}catch(Exception ex){Say85(ex.Message);}}
  void Enable85(){ArmStop();active85=stopKey;}
  void KitTick(){
   if(preview||closing)return;
   PulseGuard85();
   if(room!=null)PartyTick();
   if(!competitive&&black85)Sample85();
   if(farm85!=null)ReadFarm();
   if((kit!=null||hasState85)&&(InGame||pending!=null||lowered85||reset85))Apply85();
  }
  void Section85(StackPanel b,string label,params UIElement[] content){
   var p=new StackPanel();foreach(var c in content){
    var row=c as StackPanel;if(row!=null&&row.Orientation==Orientation.Horizontal){
     var flow=new WrapPanel{VerticalAlignment=VerticalAlignment.Center};
     while(row.Children.Count>0){var child=(FrameworkElement)row.Children[0];row.Children.RemoveAt(0);var m=child.Margin;child.Margin=new Thickness(m.Left,m.Top,m.Right,m.Bottom+4);child.VerticalAlignment=VerticalAlignment.Bottom;flow.Children.Add(child);}
     p.Children.Add(Gap(flow,0,3,0,6));
    }else p.Children.Add(Gap((FrameworkElement)c,0,3,0,6));
   }
   b.Children.Add(Gap(Slab(label,p),0,0,0,12));
  }
  FrameworkElement Label85(string label,FrameworkElement field){
   System.Windows.Automation.AutomationProperties.SetName(field,label);
   return Col(Gap(T(label,11.5,Tone,true),0,0,0,5),field);
  }
  TextBox Entry85(string s,Action<string> save=null,int w=160){
   var box=FieldText(s??"");box.Width=w;box.MaxLength=1024;
   if(save!=null){box.TextChanged+=delegate{save(box.Text);};box.LostKeyboardFocus+=delegate{Store85();};}return box;
  }
  void Kit(StackPanel b,CancellationToken ct){
   Status85Line(b);
   if(place==null){b.Children.Add(Wrap("Enter a game link or place ID in the search bar."));return;}
   var f=Field85(place);
   Inline85(b,1,"Reference & bookmarks","Pin a guide, save screenshots and keep local session notes.",panel=>Reference85(panel,f));
   Section85(b,"Smart Hop Guard",Wrap("Reads the selected Roblox area during the last five seconds and at the hop deadline. Separate phrases with commas. A match pauses hopping; an unreadable final check stops it."),
    Row(Label85("Stop phrases",Entry85(f.guard,v=>f.guard=v,300)),Gap(Label85("Screen area (%)",Entry85(f.area,v=>f.area=v,170)),8),Gap(Act("Pick area",()=>Select85(f,0)),8),Gap(Go(armed85?"Disarm":"Arm guard",()=>{
     if(armed85)armed85=false;else if(f.guard.Trim(' ',',').Length>0&&Region85(f.area)!=null){Enable85();armed85=active85;guardGame=place;}else Say85("Enter a phrase and valid area.");Store85();Redraw(6);}),8)),
    GroupLine(Wrap("Areas use percentages    /    left, top, width, height"),Act("Read sample",()=>ReadGuardSample85(f),138)));
   Section85(b,"Farming analytics",Wrap("Route name, target amount and counter area. Pick a plain numeric counter. Samples every 10 seconds while playing."),
    Row(Label85("Route",Entry85(f.method,v=>f.method=v)),Gap(Label85("Target",Entry85(f.goal,v=>f.goal=v,110)),8),Gap(Label85("Counter area (%)",Entry85(f.counter,v=>f.counter=v)),8),Gap(Act("Pick area",()=>Select85(f,1)),8),Gap(Go(farm85==null?"Track":"Finish",()=>{if(farm85!=null)FinishFarm();else StartFarm(f);Redraw(6);}),8)),
    Wrap(String.Join("\n",f.results.Take(5)),130));
   Section85(b,"Game sound and window",Wrap("Roblox session volume from 0 to 100. Use -1 to leave unchanged. Loading attenuation starts with a BestClient launch and ends after connection."),
    Row(Label85("Volume %",Entry85(f.volume.ToString(),v=>{int n;if(int.TryParse(v,out n)&&n>=-1&&n<=100)f.volume=n;},80)),Gap(Act(f.quiet?"Quiet loading on":"Quiet loading off",()=>{f.quiet=!f.quiet;Store85();Redraw(6);},170),12),Gap(Act("Remember window",()=>Remember85(f),174),12),Gap(Act(f.restore?"Disable restore":"Enable restore",()=>{f.restore=!f.restore;Store85();Redraw(6);},160),12),Gap(Go("Apply",()=>{Store85();reset85=true;Apply85();}),12)));
  }
  static bool Web85(string link,out Uri u){return Uri.TryCreate(link,UriKind.Absolute,out u)&&link.Length<=3000&&u.Scheme=="https"&&u.IsDefaultPort&&u.UserInfo==""&&(u.Host=="www.roblox.com"||u.Host=="roblox.com");}
  static string Query85(Uri u,string key){
   if(u==null||u.Query.Length<2||u.Query.Length>2000)return null;string result=null;
   try{foreach(var part in u.Query.Substring(1).Split('&')){
    var i=part.IndexOf('=');if(i<=0||!String.Equals(Uri.UnescapeDataString(part.Substring(0,i)),key,StringComparison.OrdinalIgnoreCase))continue;
    if(result!=null)return null;result=Uri.UnescapeDataString(part.Substring(i+1));
   }}catch{return null;}return result;
  }
  static bool Private85(string s){
   Uri u;if(!Web85(s,out u))return false;
   var path=u.AbsolutePath;bool game=Regex.IsMatch(path,@"^/(?:[A-Za-z]{2}(?:-[A-Za-z]{2})?/)?games/[0-9]{1,19}(?:/.*)?$");
   var code=game?Query85(u,"privateServerLinkCode"):path.TrimEnd('/').Equals("/share",StringComparison.OrdinalIgnoreCase)&&String.Equals(Query85(u,"type"),"Server",StringComparison.OrdinalIgnoreCase)?Query85(u,"code"):null;
   return code!=null&&Regex.IsMatch(code,@"^[A-Za-z0-9_-]{1,256}$");
  }
  void LaunchWeb85(string s){Uri u;if(!preview&&Web85(s,out u)&&MessageBox.Show(this,"Open this Roblox destination?\n"+u.AbsolutePath,"BestClient",MessageBoxButton.OKCancel)==MessageBoxResult.OK)try{Process.Start(new ProcessStartInfo(u.AbsoluteUri){UseShellExecute=true});}catch{Say85("Could not open Roblox.");}}
  void Paste85(){
   try{
    string s=Clipboard.GetText().Trim();Uri u;
    if(Private85(s)){LaunchWeb85(s);return;}
    if(Web85(s,out u)){
     var m=Regex.Match(u.AbsolutePath,@"^/(?:[a-z]{2}(?:-[a-z]{2})?/)?(games|users|groups|communities)/(\d{1,19})(?:/|$)",RegexOptions.IgnoreCase);
     if(m.Success){if(m.Groups[1].Value.Equals("games",StringComparison.OrdinalIgnoreCase)){
      var exact=Query85(u,"gameInstanceId");if(exact!=null){
       if(!History.ValidJob(exact)){Say85("Invalid server instance ID.");return;}
       if(MessageBox.Show(this,"Request this exact server?","BestClient",MessageBoxButton.YesNo)==MessageBoxResult.Yes)Exact(m.Groups[2].Value,exact);
      }else{OpenGame(m.Groups[2].Value);Activate();}
     }else LaunchWeb85(s);return;}
    }
    if(History.ValidJob(s)&&place!=null&&MessageBox.Show(this,"Request server "+s+"?","BestClient",MessageBoxButton.YesNo)==MessageBoxResult.Yes){Exact(place,s);return;}
    Say85("Copy a Roblox game, profile, community, server link or server ID.");
   }catch{Say85("Clipboard unavailable.");}
  }
  static string Seal85(string value){return Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(value),null,DataProtectionScope.CurrentUser));}
  static string Reveal85(string value){return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(value),null,DataProtectionScope.CurrentUser));}
  void Discover85(StackPanel b,CancellationToken ct){
   var a=Entry85("",null,140);var d=Entry85("",null,140);var output=new StackPanel();
   Section85(b,"People",Wrap("Compare two public badge lists, or save a private alias by user ID. Results are paged on demand."),
    Row(Label85("User ID",a),Gap(Label85("Second ID or alias",d),8),Gap(Go("Compare badges",()=>Badges85(a.Text,d.Text,output,ct),160),8),Gap(Act("Save alias",()=>{
     if(Num85(a.Text)&&d.Text.Trim().Length>0){Data85.aliases[a.Text]=d.Text.Trim();Store85();Redraw(3);}
    },125),8),Gap(Act("Clipboard",Paste85),8)),output);
   foreach(var kv in Data85.aliases)b.Children.Add(GroupLine(T(kv.Value+"    /    "+kv.Key,14,Ink),Row(Act("Favorites",()=>FriendsPicks(kv.Key)),Gap(Act("Remove",()=>{Data85.aliases.Remove(kv.Key);Store85();Redraw(3);}),8))));
   var game=Entry85(place,null,280);var list=new StackPanel();
   Section85(b,"Game identity and developer collection",Wrap("Save a trusted original, then check another place ID or link against your saved games."),
    Row(Label85("Place ID or game link",game),Gap(Go("Check game",()=>Identity85(game.Text,0,list,ct),135),8),Gap(Act("Trust original",()=>Identity85(game.Text,1,list,ct),135),8),Gap(Act("More by creator",()=>Identity85(game.Text,2,list,ct),160),8)),list);
   foreach(var kv in Data85.trusted)b.Children.Add(GroupLine(T(kv.Value+"    /    "+kv.Key,13,Tone),Act("Forget",()=>{Data85.trusted.Remove(kv.Key);Store85();Redraw(3);})));
   var title=Entry85("",null,170);var link=new PasswordBox{Width=350,Height=32,MaxLength=2000};
   Section85(b,"Private server vault",Wrap("Name and private Roblox link. Links are encrypted for this Windows user. Opening one uses your browser."),
    Row(Label85("Server name",title),Gap(Label85("Private Roblox link",link),10),Gap(Go("Save link",()=>{try{if(!Private85(link.Password)||title.Text.Trim()==""||Data85.vault.ContainsKey(title.Text))throw new Exception();Data85.vault[title.Text]=Seal85(link.Password);Store85();Redraw(3);}catch{Say85("Use a unique name and Roblox private server URL.");}}),10)));
   foreach(var kv in Data85.vault)b.Children.Add(GroupLine(T(kv.Key,14,Ink),Row(Act("Open",()=>{try{string s=Reveal85(kv.Value);if(Private85(s))LaunchWeb85(s);}catch{Say85("Unable to unlock this entry.");}}),Gap(Act("Remove",()=>{Data85.vault.Remove(kv.Key);Store85();Redraw(3);}),8))));
  }
  static bool Num85(string n){return Regex.IsMatch(n??"", "^[1-9][0-9]{0,18}$");}
  sealed class PublicPage85{
   internal readonly string url; internal string cursor; internal bool done; internal int pages;
   internal readonly List<Item> rows=new List<Item>();
   readonly HashSet<string> ids=new HashSet<string>(), cursors=new HashSet<string>();
   internal PublicPage85(string url){this.url=url;}
   internal bool Has(string id){return id!=null&&ids.Contains(id);}
   internal string Next{get{return url+(cursor==null?"":"&cursor="+Enc(cursor));}}
   internal void Add(Item response){
    if(done||response==null||response.data==null)throw new IOException("Public results unavailable.");
    foreach(var item in response.data){if(item==null)continue;string id=item.id??(item.rootPlace==null?null:item.rootPlace.id);if(id!=null&&ids.Add(id))rows.Add(item);}
    pages++;cursor=response.nextPageCursor;
    if(String.IsNullOrEmpty(cursor)){done=true;cursor=null;}else if(!cursors.Add(cursor))throw new IOException("Roblox repeated its page cursor.");
   }
   internal bool CanRead{get{return !done&&pages<20;}}
  }
  int badgeRequest85,identityRequest85;
  void Badges85(string a,string d,StackPanel p,CancellationToken ct){
   int serial=++badgeRequest85;p.Children.Clear();
   if(!Num85(a)||!Num85(d)){Say85("Enter two numeric IDs.");return;}
   var baseUrl="https://badges.roblox.com/v1/users/";var tail="/badges?limit=100&sortOrder=Desc";
   var left=new PublicPage85(baseUrl+a+tail);var right=new PublicPage85(baseUrl+d+tail);int display=0;bool loading=false;
   Action render=null;Action more=null;
   render=delegate{
    if(ct.IsCancellationRequested||serial!=badgeRequest85)return;p.Children.Clear();
    var diff=right.rows.Where(x=>!left.Has(x.id)).ToList();int shared=right.rows.Count-diff.Count;
    p.Children.Add(Wrap(shared+" shared in loaded pages   /   "+left.rows.Count+" read for "+a+"   /   "+right.rows.Count+" for "+d));
    p.Children.Add(Wrap(left.done?diff.Count+" badges from the second list are absent from the first public list.":diff.Count+" not seen yet on the first list. Load more before treating these as missing."));
    int start=Math.Min(display,Math.Max(0,((diff.Count-1)/12)*12));
    foreach(var item in diff.Skip(start).Take(12))p.Children.Add(GroupLine(T(item.name??("Badge "+item.id),13,Ink),Act("Badge",()=>External("badges/"+item.id))));
    var prev=Act("Previous",()=>{display=Math.Max(0,start-12);render();});prev.IsEnabled=start>0;
    var next=Act("Next",()=>{display=start+12;render();});next.IsEnabled=start+12<diff.Count;
    var load=Go("Load next pages",more,155);load.IsEnabled=(left.CanRead||right.CanRead)&&!loading;
    p.Children.Add(Row(prev,Gap(next,7),Gap(load,7)));
    p.Children.Add(Wrap(left.done&&right.done?"Both public lists are complete.":left.CanRead||right.CanRead?"Each click fetches at most one page per person.":"Reached 2,000 badges per person; the comparison is partial."));
   };
   more=async delegate{
    if(loading||ct.IsCancellationRequested||serial!=badgeRequest85)return;loading=true;
    try{
     if(left.CanRead){var result=await Api(left.Next,ct);if(ct.IsCancellationRequested||serial!=badgeRequest85)return;left.Add(result);}
     if(right.CanRead){var result=await Api(right.Next,ct);if(ct.IsCancellationRequested||serial!=badgeRequest85)return;right.Add(result);}
     render();
    }catch{if(!ct.IsCancellationRequested&&serial==badgeRequest85)Say85("Couldn't read the public badges. A private profile, network error or rate limit can prevent comparison.");}
    finally{loading=false;if(!ct.IsCancellationRequested&&serial==badgeRequest85)render();}
   };
   p.Children.Add(Wrap("Reading public badge lists..."));more();
  }
  async void Identity85(string s,int mode,StackPanel p,CancellationToken ct){
   int req=++identityRequest85;try{
    var id=History.Place(s);if(id==null)throw new Exception();
    var g=await ResolveGame(id,ct);if(ct.IsCancellationRequested||req!=identityRequest85)return;var c=g.creator;var owner=c.type+" "+c.id;var key=g.universeId+" / "+owner;
    p.Children.Clear();var normal=CleanName(g.name);var hit=Data85.trusted.Any(x=>x.Key!=key&&(CleanName(x.Value).Equals(normal,StringComparison.OrdinalIgnoreCase)||x.Key.StartsWith(g.universeId+" / ")));
    string label=Data85.trusted.ContainsKey(key)?"Trusted original":hit?"Possible copy or creator change":"Unverified";
    p.Children.Add(Wrap(label+"    ·    "+g.name+"    /    "+c.name+"    /    "+key));
    if(mode==1){Data85.trusted[key]=g.name;Store85();Redraw(3);}
    if(mode!=2)return;
    var path="https://games.roblox.com/v2/"+(c.type=="Group"?"groups":"users")+"/"+c.id+"/games?accessFilter=Public&limit=50&sortOrder=Desc";
    var shelf=new PublicPage85(path);var results=new StackPanel();p.Children.Add(results);
    bool busy=false;int offset=0;Action load=null;Action paint=null;paint=delegate{
     if(ct.IsCancellationRequested||req!=identityRequest85)return;results.Children.Clear();
     results.Children.Add(Wrap(shelf.rows.Count+" public experiences loaded"+(shelf.done?"   /   complete":"")));
     foreach(var item in shelf.rows.Skip(offset).Take(10).Where(x=>x.rootPlace!=null&&Num85(x.rootPlace.id)))results.Children.Add(GroupLine(T(item.name,14,Ink),Act("Servers",()=>OpenGame(item.rootPlace.id))));
     var left=Act("Previous",()=>{offset=Math.Max(offset-10,0);paint();});left.IsEnabled=offset>0;
     var right=Act("Next",()=>{offset+=10;paint();});right.IsEnabled=offset+10<shelf.rows.Count;
     var more=Act("Load more",load);more.IsEnabled=shelf.CanRead&&!busy;results.Children.Add(Row(left,Gap(right,7),Gap(more,7)));
    };
    load=async delegate{if(busy||!shelf.CanRead||ct.IsCancellationRequested||req!=identityRequest85)return;busy=true;try{var page=await Api(shelf.Next,ct);if(ct.IsCancellationRequested||req!=identityRequest85)return;shelf.Add(page);}catch{if(!ct.IsCancellationRequested&&req==identityRequest85)Say85("Developer collection unavailable; try again later.");}finally{busy=false;paint();}};
    load();
   }catch{if(!ct.IsCancellationRequested)Say85("Check the place ID or try again later.");}
  }
 }
}

