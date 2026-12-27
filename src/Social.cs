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
using System.Net.Http;
using System.Diagnostics;
using System.Web.Script.Serialization;
namespace Hopline {
 public sealed partial class Shell{
  Border homeHeader;
  void ResetDesk(){board95=null;banner9=null;info85=detail85=board85=null;deskScroll=null;anchor85=null;roomBoard=null;roomLine=null;sessionClock=huntReadout=null;readouts.Clear();ReleaseEditor();}
  void SyncHome(){if(view==7&&homeHeader!=null&&stage!=null)homeHeader.Child=HomeScene();}
  FrameworkElement HomeScene(){
   string id=place??opt.Recent.FirstOrDefault();
   bool current=id!=null&&live.accepted&&live.active&&live.place==id;
   var label=Row(Dot(current?Green:Accent),Gap(T(current?"Playing now":id==null?"BestClient":"Continue playing",13,Frost,true),8));
   var title=T(id==null?"Find your next game":NameOf(id),42,Ink,true);title.MaxWidth=550;title.HorizontalAlignment=HorizontalAlignment.Left;title.ToolTip=title.Text;
   var meta=T(id==null?"Browse public servers and save games to your collection.":Hours(id)+"     ·     "+history.Count(id)+(history.Count(id)==1?" server seen":" servers seen"),13,Frost);
   var primary=Btn(Row(Mark(17,Dark),Gap(T(id==null?"Discover games":current?"View servers":"Play",15,Dark,true),9)),179,43,Accent,"Open game",()=>{
    if(id==null)Switch(1);else if(current)Nav(0);else Servers(new Item{rootPlaceId=long.Parse(id),name=NameOf(id)},true);
   },9);
   var second=Btn(Row(Glyph(id==null?"\uE734":"\uE950",15,Ink),Gap(T(id==null?"Collection":current?"Orbit 3D":"Servers",14,Ink,true),8)),126,43,"#BA182C50","Browse",()=>{if(id==null)Switch(6);else if(current)Nav(6);else OpenGame(id);});
   var scene=Panorama(Gap(Col(label,Gap(title,0,4),Gap(meta,0,6),Gap(Row(primary,Gap(second,10),Gap(Btn(Row(Glyph("\uE916",15,Accent),Gap(T("Orbit 9.5",14,Ink,true),8)),135,43,"#BA182C50","Workspace and sessions",()=>Open95(0)),10)),0,18)),36),216);
   scene.CornerRadius=new CornerRadius(0);scene.BorderThickness=new Thickness(0);return scene;
  }
  FrameworkElement Hub(){
   if(stage!=null)return stage;
   stage=new Border();RefreshHub();return stage;
  }
  async void RefreshHub(){
   if(stage==null)return;
   ResetScene10();ResetDesk();ReleaseAccount();
   if(screen!=null){screen.Cancel();screen.Dispose();}
   screen=new CancellationTokenSource();var ct=screen.Token;var serial=++stamp;

   Chrome10();
   if((section==0||section>=10)&&selected==null){await Scene10(ct);return;}
   if(section==8&&selected==null){DeskPage(ct);return;}
   if(section==2&&!localList){homeHeader=null;Connections();return;}
   var body=new StackPanel();
   var search=FieldText(term);search.MaxLength=100;
   Action submit=()=>Switch(section==0?1:section,search.Text.Trim());
   search.KeyDown+=delegate(object o,System.Windows.Input.KeyEventArgs e){if(e.Key==System.Windows.Input.Key.Enter){submit();e.Handled=true;}};
   string[] prompts={"Search games","Game name","Roblox username","User ID","Item name","Group name","Title or folder","Date and event"};
   bool home=section==0&&selected==null;int railTab=section==8?1:section;
   var rail=new StackPanel();
   string[] icons={"\uE7C1","\uE721","\uE716","\uE77B","\uE719","\uE902","\uE734","\uE787"};
   for(int j=0;j<pages.Length;j++){
    int index=j;bool active=j==section;string color=active?Accent:Muted;
    if(j==0||j==2||j==6)rail.Children.Add(Gap(T(j==0?"GAMES":j==2?"ROBLOX":"PERSONAL",11,Muted,true),14,j==0?4:18,0,6));
    var nav=Btn(Gap(Row(Glyph(icons[j],15,color),Gap(T(pages[j],14,active?Ink:Muted,true),13)),14),172,36,active?"#243B62":Ghost,pages[j],()=>Switch(index),8,true);
    rail.Children.Add(nav);
   }
   var field=Box(Card,9,GridOf(true,new double[]{36,-1},Glyph("\uE721",14,Muted),search),0,Line);
   search.FontFamily=displayFace;search.Background=System.Windows.Media.Brushes.Transparent;search.BorderThickness=new Thickness(0);field.Height=37;
   var query=Row(field,Gap(Go(section==7?"Add":"Search",submit,88),8));field.Width=247;
   string[] captions={"","Find an experience by name","Find players by username","Look up a Roblox user ID","Browse items by name","Search Roblox groups","Search titles and folders","Add a date and reminder"};
   var heading=Col(Gap(Row(Dot(Accent),Gap(T("BestClient",13,Frost,true),8)),0,0,0,3),T(pages[railTab],33,Ink,true),Gap(T(captions[railTab],13,Muted),0,4));
   var hero=Panorama(Gap(heading,35),136,section==3||section==4);
   hero.CornerRadius=new CornerRadius(0);hero.BorderThickness=new Thickness(0);
   var status=T("Loading…",13,Tone);body.Children.Add(status);
   var scroll=new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Hidden,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
   var head=Pair(home?(FrameworkElement)Row(T(db.feed==2?"Trending":db.feed==1?"Hidden gems":"Top picks",21,Ink,true),Gap(Btn(Row(Glyph("\uE71C",14,Accent),Gap(T(tuning?"Done":"Tune",12,Ink,true),6)),82,32,Slate,"Customize recommendations",()=>{tuning=!tuning;RefreshHub();}),14)):T(prompts[railTab],16,Ink,true),query);
   var main=GridOf(false,new double[]{selected!=null?7:68,-1},head,scroll);
   var railHost=new ScrollViewer{Content=Gap(rail,18,9,18),VerticalScrollBarVisibility=ScrollBarVisibility.Hidden};
   railHost.SizeChanged+=delegate{
    bool tight=railHost.ActualHeight<410;
    foreach(FrameworkElement el in rail.Children){
     if(el is Button)el.Height=tight?Math.Max(29,Math.Min(40,(railHost.ActualHeight-12)/8)):36;
     else el.Visibility=tight?Visibility.Collapsed:Visibility.Visible;
    }
   };
   var lower=Gap(main,26,0,23);
   var top=new Border{Child=selected!=null?Banner(selected,ct):home?HomeScene():hero};
   homeHeader=home?top:null;
   if(selected!=null)head.Visibility=Visibility.Collapsed;
   stage.Child=GridOf(false,new double[]{selected!=null?202:home?216:136,-1},top,lower);
   if(!home)Reveal(main,0,7);
   try{
    if(selected!=null)await Details(body,selected,ct);
    else if(section<2)await Games(body,ct);
    else if(section>=6)Local(body);
    else await Social(body,ct);
    status.Visibility=Visibility.Collapsed;
   }catch(Exception ex){if(preview)Console.WriteLine(ex.ToString());if(!ct.IsCancellationRequested&&stamp==serial)status.Text="Roblox data unavailable. Try again or open the official page.";}
  }
  void Local(StackPanel b){
   if(section==7){
    if(term.Length>0){DateTime date;if(term.Length<12||!DateTime.TryParseExact(term.Substring(0,10),"yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out date)||term[10]!=' ')b.Children.Add(T("Use a date followed by a space and an event name.",13,Error));else{if(!db.events.Contains(term))db.events.Add(term);db.events.Sort();Save();term="";}}
    b.Children.Add(Gap(T("Upcoming    /    Enter YYYY-MM-DD followed by a reminder",15,Muted),0,0,0,18));
    foreach(var item in db.events){string ev=item;b.Children.Add(Gap(Pair(T(ev,16),Act("Remove",()=>{db.events.Remove(ev);Save();RefreshHub();})),0,0,0,9));}
    b.Children.Add(Gap(T("Playtime by game",21,Ink,true),0,18,0,14));
    foreach(var pair in db.time.OrderByDescending(x=>x.Value).Take(20))b.Children.Add(Gap(Pair(T(NameOf(pair.Key)),T(Hours(pair.Key),14,Accent)),0,0,0,8));
    return;
   }
   var ids=opt.Fav.Concat(db.later).Concat(opt.Recent).Concat(db.folders.Keys).Distinct().Where(x=>!db.archive.Contains(x)&&(NameOf(x)+" "+(db.folders.ContainsKey(x)?db.folders[x]:"")).IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0).ToArray();
   b.Children.Add(Gap(Row(Act("Restore archived",()=>{db.archive.Clear();Save();RefreshHub();},152),Gap(Act("Unhide games",()=>{db.hidden.Clear();Save();RefreshHub();},140),8),Gap(Act("Pick for party",()=>{if(ids.Length>0)OpenGame(ids[new Random().Next(ids.Length)]);},138),8)),0,0,0,14));
   foreach(var id in ids.Skip(offset).Take(12)){
    string k=id;
    b.Children.Add(Gap(Box(Card,10,Pair(Col(T(NameOf(k),16,Ink,true),T((db.later.Contains(k)?"Play later     ":"")+(db.folders.ContainsKey(k)?db.folders[k]:"")+"   "+Hours(k),12,Muted)),Row(Act("Browse",()=>OpenGame(k)),Gap(Act("Details",()=>Switch(1,NameOf(k))),7),Gap(Act("Archive",()=>ToggleList(db.archive,k)),7))),13),0,0,0,8));
   }
   PageButtons(b,ids.Length,12);
  }
  async Task Social(StackPanel body,CancellationToken ct){
   int tab=section;string q=Enc(term);var tiles=new Dictionary<long,Border>();
   if(tab==4)body.Children.Add(Gap(Row(A10("Wallet",()=>Switch(18)),A10("Inventory",()=>Switch(17)),A10("Outfits",()=>Switch(16))),0,0,0,10));
   if(tab==3){
    body.Children.Add(Gap(Row(Act("Edit avatar",()=>External("my/avatar"),132),Gap(Act("Inventory",()=>External("users/"+db.user+"/inventory"),120),8)),0,0,0,10));
    long user;if(!long.TryParse(term==""?db.user:term,out user)||user<1){body.Children.Add(T("Choose a player in Friends or enter a numeric user ID."));return;}
    body.Children.Add(Gap(Act("Public favorites",()=>FriendsPicks(user.ToString()),158),0,0,0,8));
    var person=await Api("https://users.roblox.com/v1/users/"+user,ct);
    ct.ThrowIfCancellationRequested();db.user=user.ToString();Save();
    var art=Box(Card,18,Logo(60));art.Width=art.Height=260;tiles[user]=art;Pictures(tiles,"avatar",ct);
    var bio=Col(T(person.displayName,28,Ink,true),T("@"+person.name+"    ·    Joined "+(person.created??"").Split('T')[0],14,Accent),Gap(Wrap(person.description,120),0,12,0,16),Act("Profile",()=>External("users/"+user+"/profile")));
    body.Children.Add(GridOf(true,new double[]{284,-1},Box("#1C2D4D",18,art,10),Gap(bio,24)));
    var kit=await Api("https://avatar.roblox.com/v1/users/"+user+"/currently-wearing",ct);
    if(kit.assetIds!=null){
     var wardrobe=new WrapPanel();var items=new Dictionary<long,Border>();
     body.Children.Add(Gap(T("Wearing now",19,Ink,true),0,14,0,10));body.Children.Add(wardrobe);
     foreach(long asset in kit.assetIds){
      var piece=Box(Card,12,Logo(22));piece.Width=piece.Height=91;piece.ToolTip="Open item "+asset;piece.Cursor=System.Windows.Input.Cursors.Hand;items[asset]=piece;
      piece.MouseLeftButtonUp+=delegate{External("catalog/"+asset);};wardrobe.Children.Add(Gap(piece,0,0,10,10));
     }Pictures(items,"market",ct);
    }
    return;
   }
   bool market=tab==4,groups=tab==5;
   var saved=groups?db.groups:db.friends;
   if(!market){
    body.Children.Add(Gap(Pair(T(groups?"Pinned communities":"Saved players",16,Ink,true),Act(groups?"Open Roblox":"My friends",()=>{if(groups)External("communities");else{localList=false;Switch(2);}},125)),0,0,0,10));
    foreach(var pair in saved.ToArray()){
     string k=pair.Key;var field=FieldText(pair.Value);
     long userId;if(!long.TryParse(k,out userId))continue;
     var portrait=Box(Side,12,Logo(22));portrait.Height=portrait.Width=48;tiles[userId]=portrait;
     field.LostFocus+=delegate{saved[k]=field.Text;Save();};
     body.Children.Add(Gap(GridOf(true,new double[]{58,-1,110,110,90},portrait,field,Act(groups?"Community":"Avatar",()=>{if(groups)External("communities/"+k);else Switch(3,k);}),Act(groups?"Profile":"Join",()=>{if(groups)External("communities/"+k);else FollowPlayer(k);}),Act("Remove",()=>{saved.Remove(k);Save();RefreshHub();},82)),0,3,0,6));
    }
    Pictures(tiles,groups?"groups":"users",ct);tiles=new Dictionary<long,Border>();if(term=="")return;
   }else{
    body.Children.Add(Gap(Pair(T("Wishlist    "+db.cart.Count+" items     ·     "+db.cart.Values.Where(x=>x>0).Sum(x=>(long)x)+" Robux",16,Tone,true),Row(A10("Wallet",()=>Switch(18)),Act("Marketplace",()=>External("catalog"),140))),0,0,0,9));
    foreach(var pair in db.cart.Take(12)){var k=pair.Key;body.Children.Add(Pair(Act("Item "+k+"    "+pair.Value+" R$",()=>Switch(31,k),220),Act("Remove",()=>{Wish10(k,null,0);RefreshHub();})));}
   }
   string url=market?"https://catalog.roblox.com/v1/search/items/details?Category=11&Limit=30&Keyword=":groups?"https://groups.roblox.com/v1/groups/search?limit=10&keyword=":"https://users.roblox.com/v1/users/search?limit=10&keyword=";
   var results=(await Api(url+q,ct)).data;ct.ThrowIfCancellationRequested();
   foreach(var item in results.Skip(offset).Take(10)){
    var row=item;var id=row.id.ToString();
    var tile=Box(Side,8,Logo(22));tile.Width=tile.Height=59;tiles[long.Parse(id)]=tile;
    string meta=market?(row.price.HasValue?row.price+" Robux":"Price unavailable"):groups?row.memberCount+" members":"@"+row.name;
    var left=GridOf(true,new double[]{70,-1},tile,Gap(Col(T(row.displayName??row.name,15,Ink,true),T(meta,13,Muted)),9));
    var controls=Row(Act(market?"Wishlist":groups?"Follow":"Add locally",()=>{
     if(market)Wish10(id,row.name??"Item "+id,row.price??-1);else saved[id]=row.displayName??row.name;Save();RefreshHub();
    },110),Gap(Act(market?"View item":groups?"Open":"Profile",()=>Switch(market?31:groups?12:30,groups?"Group."+id:id)),8));
    if(tab==2)controls.Children.Add(Gap(Go("Join",()=>FollowPlayer(id),77),8));
    body.Children.Add(Gap(Box(Card,10,Pair(left,controls),10),0,6));
   }
   Pictures(tiles,groups?"groups":market?"market":"users",ct);PageButtons(body,results.Length,10);
  }
 }
}

