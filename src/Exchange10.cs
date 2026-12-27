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
  async Task<Item> Try10(string url,CancellationToken ct){
   try{return await Api(url,ct);}catch{ct.ThrowIfCancellationRequested();return new Item{data=new Item[0],unavailable10=true};}
  }
  static string Date10(string v){return (v??"").Split('T')[0];}
  static string Text10(Item i){return i.name+" "+i.genreL1+" "+i.genre_l1+" "+i.description+" "+(i.creator==null?i.creatorName:i.creator.name);}
  void Entries10(StackPanel body,IEnumerable<Item> rows,string type,CancellationToken ct){
   var pics=new Dictionary<long,Border>();
   foreach(var i in rows.Take(8)){
    long key;if(!long.TryParse(i.id??i.assetId,out key)||key<=0)continue;
    int tab=type=="market"?31:type=="groups"?12:30;string arg=(tab==12?"Group.":"")+key;
    var tile=Box(Side,11,Logo(22));tile.Width=tile.Height=52;pics[key]=tile;
    var button=Btn(GridOf(true,new double[]{66,-1,125},tile,Col(T(i.displayName??i.name??i.assetName??"Item "+key,15,Ink,true),T(type=="market"?(i.price.HasValue?i.price+" Robux":"Price unknown"):type=="groups"?i.memberCount+" members":"@"+i.name,12,Muted)),Glyph("\uE76C",15,Tint10)),0,66,Ghost,"Open "+i.name,()=>Switch(tab,arg),9,false);
    button.ContextMenu=Menu10("Open in new tab",()=>NewTab10(tab,arg));body.Children.Add(Fill10(button));
   }
   Pictures(pics,type,ct);
  }
  async Task Explore10(StackPanel body,int id,string q,CancellationToken ct){
   if(id==10){
    body.Children.Add(Gap(T(q==""?"Type in the search bar above.":"Results for “"+Short10(q)+"”",17,Tint10,true),0,0,0,12));
    var cmd=new WrapPanel();
    for(int i=0;i<titles10.Length;i++){int j=i;if(!new[]{9,10,11,30,31}.Contains(i)&&Has10(titles10[i],q))cmd.Children.Add(A10(titles10[i],()=>Switch(j),135));}
    foreach(var item in new Dictionary<string,Action>{{"Server hop",DirectManualHop},{"Stop all",Emergency},{"Save clip",SaveReplay},{"Calculator",Calc95},{"Settings",()=>Nav(3)},{"History",()=>Nav(2)},{"Tools",()=>Nav(4)},{"Commands",Commands}})if(Has10(item.Key,q))cmd.Children.Add(A10(item.Key,item.Value,135));
    body.Children.Add(cmd);if(q=="")return;
    foreach(var f in db.friends.Where(x=>Has10(x.Value,q)).Take(6))body.Children.Add(GroupLine(T(f.Value),A10("Friend",()=>Switch(30,f.Key))));
    foreach(var s in person10.store.Where(x=>(x.Key.StartsWith("badge.")||x.Key.StartsWith("record."))&&Has10(x.Key+" "+x.Value,q)).Take(8))body.Children.Add(GroupLine(T(Short10(s.Key.StartsWith("record.")?s.Key.Substring(7):s.Value,62)),A10("Open",()=>Switch(s.Key.StartsWith("badge.")?19:21))));
    foreach(var p in opt.Fav.Concat(opt.Recent).Distinct().Where(x=>Has10(NameOf(x),q)).Take(6))body.Children.Add(GroupLine(T(NameOf(p)),A10("Open",()=>Switch(11,p))));
    var games=Games10(q,ct);string[] urls={"https://users.roblox.com/v1/users/search?limit=10&keyword=","https://catalog.roblox.com/v1/search/items/details?Category=11&Limit=30&Keyword=","https://groups.roblox.com/v1/groups/search?limit=10&keyword="};
    var jobs=urls.Select(x=>Try10(x+Enc(q),ct)).ToArray();
    var found=await games;ct.ThrowIfCancellationRequested();
    Heading10(body,"Experiences","All results",()=>Switch(1,q));Shelf10(body,found.Take(4),4,ct);
    for(int i=0;i<3;i++){int n=i;var rows=(await jobs[i]).data??new Item[0];ct.ThrowIfCancellationRequested();int target=new[]{2,4,5}[i];
     Heading10(body,new[]{"Players","Items","Groups"}[n],"Browse",()=>{localList=true;Switch(target,q);});
     Entries10(body,rows.Take(4),new[]{"users","market","groups"}[i],ct);if(rows.Length==0)body.Children.Add(Wrap("No results available."));}return;
   }
   if(id==33){
    Section85(body,"Home sections",Row(new[]{"Quick","Recent","Friends","Events","Picks","New"}.Select(x=>(FrameworkElement)Gap(Field10(x,Toggle(Get10(x.ToLowerInvariant())!="off",v=>Put10(x.ToLowerInvariant(),v?null:"off"))),0,0,28)).ToArray()));
    var prefs=Get10("interests").Split(',').Where(x=>x!="").ToList();var choices=new WrapPanel();
    foreach(string tag in new[]{"RPG","Horror","Survival","Roleplay","Simulator","Tycoon","Adventure","Anime","Strategy","Action","Obby","Racing","Fantasy","Puzzle","Trading","Sports"}){
     bool on=prefs.Contains(tag);choices.Children.Add(Gap(Btn((on?"✓  ":"")+tag,126,37,on?"#244976":Slate,tag,()=>{if(!prefs.Remove(tag))prefs.Add(tag);Put10("interests",String.Join(",",prefs));R10();}),0,0,8,8));}
    Section85(body,"What do you like playing?",Wrap("Select interests, then choose between two games to teach your feed."),choices);
    if(library10.Count>=2){var pair=library10.OrderBy(x=>Guid.NewGuid()).Take(2).ToArray();
     Section85(body,"Which would you play?",Row(pair.Select(x=>A10(Short10(x.name,30),()=>{db.taste[x.Key]=1;if(x.genreL1!=null)db.genres[x.Key]=x.genreL1;Save();R10();},280)).ToArray()));}
    body.Children.Add(Go("Back home",()=>Switch(0)));return;
   }
   if(id==32){Heading10(body,"Recently opened","Hop history",()=>Nav(2));Shelf10(body,opt.Recent.Where(Id10).Select(Place10).Take(16),4,ct);return;}
   if(id==25||id==26){
    var keyword=Entry85(q,null,172);var tags=Entry85(Get10("filter"),null,200);var year=Entry85(Get10("year"),null,70);
    Action filter=()=>{Put10("filter",tags.Text.Trim());Put10("year",year.Text.Trim());Switch(25,keyword.Text.Trim());};
    keyword.KeyDown+=(s,e)=>{if(e.Key==Key.Enter)filter();};
    Section85(body,"Find your next game",Row(Field10("Search",keyword),Field10("Genre, mechanic or style",tags),Field10("Year",year),Gap(Go("Search",filter),10)),Row(A10("Top picks",()=>{Put10("gems",null);R10();}),A10("Hidden gems",()=>{Put10("gems","1");R10();}),A10("Game links",()=>Switch(26,q)),A10("Full filters",()=>Switch(1,q)),A10("Creators",()=>Switch(12)),A10("Tune",()=>Switch(33),74)));
    List<Item> all=await Games10(q,ct);ct.ThrowIfCancellationRequested();
    if(id==26){World10(body,all);return;}
    bool gems=Get10("gems")=="1";all=all.Where(x=>!Suppressed11(x)).ToList();var list=gems?all.Where(x=>x.totalUpVotes>=20&&x.Rating>=75&&x.playerCount<2000).OrderByDescending(Gem10).ToList():all.OrderByDescending(Interest10).ToList();
    bool detailed=tags.Text.Trim()!=""||year.Text.Trim()!="";
    if(detailed&&all.Count>0){
     var meta=await Try10("https://games.roblox.com/v1/games?universeIds="+String.Join(",",list.Take(40).Select(x=>x.universeId)),ct);
     foreach(var x in list.Take(40)){var m=(meta.data??new Item[0]).FirstOrDefault(y=>y.id==x.universeId.ToString());if(m!=null){x.description=m.description;x.genre_l1=m.genre_l1;x.created=m.created;x.creator=m.creator;}}
     list=list.Where(x=>tags.Text.Split(',').All(z=>Has10(Text10(x),z.Trim()))&&(year.Text.Trim()==""||(x.created??"").StartsWith(year.Text.Trim()))).ToList();
    }
    body.Children.Add(Gap(T(gems?"Hidden gems   /   75%+ positive, under 2,000 playing":"Recommended for you",18,Ink,true),0,6,0,12));
    if(detailed)body.Children.Add(Wrap("Matches public descriptions and tags. Extra metadata is checked for the first 40 games."));
    Shelf10(body,list.Skip(offset).Take(12),4,ct);PageButtons(body,list.Count,12);return;
   }
   if(id==11&&Id10(q)){
    var g=focus10!=null&&focus10.Key==q?focus10:Place10(q);var banner=new Border{Child=Feature10(g,0,1,null,ct)};body.Children.Add(banner);
    if(!preview)try{var r=await ResolveGame(q,ct);ct.ThrowIfCancellationRequested();r.rootPlaceId=long.Parse(q);g=r;focus10=r;names[q]=r.name;banner.Child=Feature10(g,0,1,null,ct);}catch{ct.ThrowIfCancellationRequested();body.Children.Add(Wrap("No live details. Showing the saved entry."));}
    Snapshot105(g);Inspect11(body,g);var creator=g.creator;var k=creator==null?null:creator.type+"."+creator.id;
    var tools=new WrapPanel{Children={A10("Servers",()=>Servers(g,false)),A10("Invite",()=>Copy("https://www.roblox.com/games/"+q)),A10("Progress",()=>Switch(29,q)),A10("Channel",()=>Switch(35,q)),A10("Reviews",()=>Switch(14,"review."+q)),A10("New tab",()=>NewTab10(11,q)),A10("Shortcut",()=>Shortcut10(g))}};
    body.Children.Add(Gap(tools,0,14,0,10));
    if(k!=null)body.Children.Add(GroupLine(T("By "+creator.name+"    ·    "+Date10(g.created)+"    ·    "+g.maxPlayers+" per server",15,Ink),A10("Creator",()=>Switch(12,k))));
    if(g.universeId<=0){body.Children.Add(A10("Roblox",()=>External("games/"+q)));return;}
    Section85(body,"Experience",Wrap(g.description??"No description available.",160),Row(A10("Videos & media",()=>External("games/"+q),140),A10("Badge center",()=>Switch(19)),A10("Copy link",()=>Copy("https://www.roblox.com/games/"+q))));
    var passes=await Try10("https://apis.roblox.com/game-passes/v1/universes/"+g.universeId+"/game-passes?passView=Full&pageSize=10",ct);
    if(passes.gamePasses!=null)foreach(var pass in passes.gamePasses.Where(x=>Id10(x.id)))body.Children.Add(GroupLine(T(pass.name+"  ·  "+(pass.price.HasValue?pass.price+" R$":"View price")),A10("View pass",()=>External("game-pass/"+pass.id))));
    if(!preview)try{await Details(body,g,ct);}catch{ct.ThrowIfCancellationRequested();}return;
   }
   if(id==12){
    foreach(var s in person10.store.Where(x=>x.Key.StartsWith("follow.")))body.Children.Add(GroupLine(T(s.Value,16,Ink),A10("Storefront",()=>Switch(12,s.Key.Substring(7)))));
    var parts=q.Split('.');if(parts.Length!=2||!Id10(parts[1])){body.Children.Add(Wrap("Open a creator from any experience or group."));body.Children.Add(A10("Groups",()=>Switch(5)));return;}
    bool group=parts[0]=="Group";var owner=await Try10("https://"+(group?"groups.roblox.com/v1/groups/":"users.roblox.com/v1/users/")+parts[1],ct);
    Section85(body,owner.name??q,Wrap(owner.description),Row(A10(Get10("follow."+q)==""?"Follow":"Unfollow",()=>{Put10("follow."+q,Get10("follow."+q)==""?owner.name??q:null);R10();}),A10("Announcements",()=>External((group?"communities/":"users/")+parts[1]+(group?"":"/profile")),150)));
    var page=await Try10("https://games.roblox.com/v2/"+(group?"groups":"users")+"/"+parts[1]+"/games?accessFilter=Public&limit=50&sortOrder=Desc",ct);
    var items=(page.data??new Item[0]).Where(x=>x.rootPlace!=null&&Id10(x.rootPlace.id)&&Id10(x.id)).ToList();foreach(var m in items){m.rootPlaceId=long.Parse(m.rootPlace.id);m.universeId=long.Parse(m.id);}
    Shelf10(body,items.Skip(offset).Take(12),4,ct);PageButtons(body,items.Count,12);return;
   }
   if(id==30&&Id10(q)){
    var u=await Try10("https://users.roblox.com/v1/users/"+q,ct);var face=Box(Side,16,Logo(34));face.Height=face.Width=105;
    Pictures(new Dictionary<long,Border>{{long.Parse(q),face}},"users",ct);
    Section85(body,u.displayName??u.name??q,face,Wrap(u.description),Row(A10("Join",()=>FollowPlayer(q)),A10("Avatar",()=>Switch(16,q)),A10("Experiences",()=>Switch(12,"User."+q)),A10("Save friend",()=>{db.friends[q]=u.name??q;Save();Say10("Saved locally.");}),A10("Profile",()=>External("users/"+q+"/profile"))));return;
   }
   if(id==31&&Id10(q)){await ItemPage10(body,q,ct);return;}
   body.Children.Add(Wrap("Select a result from Search."));
  }
 }

}
