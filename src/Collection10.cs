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
  static string[] Ids10(string s){return (s??"").Split(',').Where(Id10).Distinct().Take(60).ToArray();}
  void Wish10(string id,string name,int price){
   if(name==null){db.cart.Remove(id);Put10("wish."+id,null);Put10("target."+id,null);}
   else{db.cart[id]=price;Put10("wish."+id,name);}
  }
  async Task ItemPage10(StackPanel body,string q,CancellationToken ct){
   var info=await Try10("https://economy.roblox.com/v2/assets/"+q+"/details",ct);
   var price=info.priceInRobux??0;string name=info.name??("Item "+q);var image=Box(Side,15,null);image.Width=image.Height=150;
   Pictures(new Dictionary<long,Border>{{long.Parse(q),image}},"market",ct);
   bool saved=db.cart.ContainsKey(q);var target=Entry85(Get10("target."+q,"0"));
   Section85(body,name,image,Wrap(Short10(info.description,420)),T(price>0?price+" R$":"No listed price",20,Tint10),
    Row(A10("Roblox",()=>External("catalog/"+q)),A10(saved?"Remove":"Wishlist",()=>{Wish10(q,saved?null:name,price>0&&price<int.MaxValue?(int)price:-1);R10();}),A10("Wallet",()=>Switch(18)),A10("Wear in draft",()=>{Put10("draft",String.Join(",",Ids10(q+","+Get10("draft"))));Switch(16);})),
    Row(Field10("Alert below R$",target),A10("Track",()=>{int n;if(int.TryParse(target.Text,out n)&&n>=0){Put10("target."+q,n.ToString());Wish10(q,name,price>0&&price<int.MaxValue?(int)price:-1);R10();}})));
   if(price>0&&!preview&&!client10.offline){var history=Get10("prices."+q).Split('|').Where(x=>x!=""&&!x.StartsWith(DateTime.Today.ToString("yyyy-MM-dd"))).ToList();history.Add(DateTime.Today.ToString("yyyy-MM-dd")+"   "+price);Put10("prices."+q,String.Join("|",history.Skip(Math.Max(0,history.Count-30))));}
   body.Children.Add(Wrap(Get10("prices."+q).Replace("|","\n")));
   var sale=await Try10("https://economy.roblox.com/v1/assets/"+q+"/resale-data",ct);
   if(sale.recentAveragePrice.HasValue){
    Section85(body,"Resale   /   "+sale.recentAveragePrice+" R$ average",Wrap(String.Join("    ",(sale.priceDataPoints??new Item[0]).OrderByDescending(x=>x.date).Take(8).Select(x=>Date10(x.date)+"   "+x.value))),
     A10(Get10("limited."+q)==""?"Add portfolio":"Remove",()=>{Put10("limited."+q,Get10("limited."+q)==""?name:null);Switch(18);}));
   }
  }
  static Dictionary<string,long> Costs10(string csv){
   var result=new Dictionary<string,long>();
   foreach(string s in csv.Split('\n').Where(x=>x.Trim()!="")){
    var a=s.Trim().Split(',');DateTime day;int n;
    if(a.Length!=3||!DateTime.TryParseExact(a[0],"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out day)||!int.TryParse(a[2],out n)||n<0||a[1].Length<1||a[1].Length>48)throw new FormatException();
    var k=a[0].Substring(0,7)+"   "+a[1];if(!result.ContainsKey(k))result[k]=0;result[k]+=n;
   }return result;
  }
  async Task Wallet10(StackPanel b,CancellationToken ct){
   var budget=Entry85(Get10("budget","0"));var csv=Pad95(Get10("ledger"),85);csv.MaxLength=25000;
   var costs=Costs10(csv.Text);long spent=costs.Where(x=>x.Key.StartsWith(DateTime.Now.ToString("yyyy-MM"))).Sum(x=>x.Value);
   long cap;long.TryParse(budget.Text,out cap);
   Section85(b,spent+" R$ this month    /    "+(cap-spent)+" remaining",Wrap("Paste expenses as YYYY-MM-DD,category,amount. Saving replaces the local ledger."),csv,Row(Field10("Monthly R$",budget),A10("Save",()=>{try{Costs10(csv.Text);int n;if(!int.TryParse(budget.Text,out n)||n<0)throw new FormatException();Put10("budget",n.ToString());Put10("ledger",csv.Text);R10();}catch{Say10("Check the date, category and whole Robux amount on each row.");}}),A10("Transactions",()=>External("transactions"))),Wrap(String.Join("\n",costs.OrderByDescending(x=>x.Key).Take(18).Select(x=>x.Key+"    "+x.Value+" R$"))));
   var add=Entry85("");b.Children.Add(Row(Field10("Asset ID",add),A10("Inspect",()=>{if(Id10(add.Text))Switch(31,add.Text);}),A10("Marketplace",()=>Switch(4))));
   foreach(string prefix in new[]{"wish.","limited."}){
    bool wish=prefix=="wish.";var total=T("",16,Tint10);long sum=0;int unknown=0;Section85(b,wish?"Wishlist":"Limited portfolio   /   one of each",total);
    var list=wish?db.cart.Keys.Where(Id10).Select(k=>new KeyValuePair<string,string>(prefix+k,Get10(prefix+k,"Item "+k))).ToArray():person10.store.Where(x=>x.Key.StartsWith(prefix)).ToArray();var rows=list.Skip(offset).Take(10).ToArray();
    foreach(var r in rows){
     string key=r.Key.Substring(prefix.Length);if(!Id10(key))continue;
     var info=await Try10("https://economy.roblox.com/"+(wish?"v2/assets/"+key+"/details":"v1/assets/"+key+"/resale-data"),ct);ct.ThrowIfCancellationRequested();
     long cost=wish?(info.priceInRobux??0):info.recentAveragePrice??0;int goal;int.TryParse(Get10("target."+key),out goal);if(cost>0)sum+=cost;else unknown++;
     b.Children.Add(GroupLine(T(Short10(r.Value,30)+"   /   "+(cost>0?cost+" R$"+(cost<=goal?"   ·   target reached":""):"Unavailable"),14,cost>0&&cost<=goal?Green:Ink),Row(A10("View",()=>Switch(31,key)),A10("Remove",()=>{if(wish)Wish10(key,null,0);else Put10(r.Key,null);R10();}))));
    }
    total.Text="Page total   "+sum+" R$    "+(wish?(cap-spent-sum)+" left after purchases":"estimated")+"   ·   "+unknown+" unknown";
   }PageButtons(b,Math.Max(db.cart.Count,person10.store.Keys.Count(x=>x.StartsWith("limited."))),10);
  }
  async Task Collection10(StackPanel b,int id,string q,CancellationToken ct){
   string user=Id10(q)&&id!=29?q:person10.user;
   b.Children.Add(Gap(new WrapPanel{Children={A10("Profile",()=>Switch(20)),A10("Studio",()=>Switch(16)),A10("Inventory",()=>Switch(17)),A10("Wallet",()=>Switch(18)),A10("Awards",()=>Switch(19)),A10("Records",()=>Switch(21)),A10("Wrapped",()=>Switch(22))}},0,0,0,18));
   if(id==18){await Wallet10(b,ct);return;}
   if(id==16){
    await Avatar10(b,user,ct);ct.ThrowIfCancellationRequested();
    var name=Entry85("Look "+(1+person10.store.Keys.Count(x=>x.StartsWith("look."))));var ids=Entry85(Get10("draft"),null,380);
    Section85(b,"Outfit board",Wrap("Comma-separated asset IDs. Save combinations locally, then equip owned items in Roblox."),Row(ids,A10("Preview",()=>{Put10("draft",String.Join(",",Ids10(ids.Text)));R10();})),Row(name,A10("Save look",()=>{if(name.Text.Trim()!=""){Put10("look."+Short10(name.Text,30),String.Join(",",Ids10(ids.Text)));R10();}}),A10("Equip online",()=>External("my/avatar"))));
    var panel=new WrapPanel();var pics=new Dictionary<long,Border>();foreach(string key in Ids10(Get10("draft")).Take(16)){var x=Box(Side,12,null);x.Width=x.Height=90;pics[long.Parse(key)]=x;panel.Children.Add(Btn(x,100,100,Ghost,key,()=>Switch(31,key)));}b.Children.Add(panel);if(pics.Count>0)Pictures(pics,"market",ct);
    foreach(var x in person10.store.Where(x=>x.Key.StartsWith("look.")))b.Children.Add(GroupLine(T(x.Key.Substring(5)),Row(A10("Load",()=>{Put10("draft",x.Value);R10();}),A10("Delete",()=>{Put10(x.Key,null);R10();}))));return;
   }
   if(id==17){
    var who=Entry85(user);var type=new ComboBox{ItemsSource=new[]{"Hats","Shirts","Pants","Hair","Faces","Gear"},SelectedIndex=0,Width=125};var codes=new[]{8,11,12,41,18,19};
    int j;int.TryParse(Get10("assetType"),out j);type.SelectedIndex=Math.Max(0,Math.Min(j,5));
    b.Children.Add(Row(Field10("Public user ID",who),type,A10("Load",()=>{if(Id10(who.Text)){Put10("assetType",type.SelectedIndex.ToString());Switch(17,who.Text);}}),A10("My inventory",()=>External(Id10(user)?"users/"+user+"/inventory":"home"))));
    if(!Id10(user))return;var data=await Try10("https://inventory.roblox.com/v2/users/"+user+"/inventory/"+codes[type.SelectedIndex]+"?limit=100&sortOrder=Desc",ct);
    var rows=(data.data??new Item[0]).Where(x=>Id10(x.assetId)).ToArray();if(rows.Length==0)b.Children.Add(Wrap("Empty, private or unavailable. Check visibility on Roblox."));
    foreach(var r in rows.Skip(offset).Take(12))b.Children.Add(GroupLine(T(r.assetName??r.assetId),Row(A10("View",()=>Switch(31,r.assetId)),A10("Add to look",()=>{Put10("draft",String.Join(",",Ids10(r.assetId+","+Get10("draft"))));Say10("Saved in Studio.");}))));
    PageButtons(b,rows.Length,12);return;
   }
   if(id==20){
    var name=Entry85(Account10);var bio=Entry85(Get10("bio"),null,360);
    Section85(b,Account10,Wrap(Get10("bio")),Row(Field10("Local name",name),Field10("Tagline",bio)),Row(A10("Save",()=>{person10.name=Short10(name.Text,24);Put10("bio",Short10(bio.Text,160));R10();}),A10("Accounts",()=>Switch(24)),A10("Customize",()=>Switch(33)),A10("Roblox",()=>{if(Id10(user))Switch(30,user);})));
    foreach(var k in opt.Fav.Take(6))b.Children.Add(A10(Short10(NameOf(k)),()=>Switch(11,k),340));return;
   }
   if(id==22){
    var ranked=db.time.OrderByDescending(x=>x.Value).Where(x=>x.Value>0).ToArray();long sum=ranked.Sum(x=>(long)x.Value);
    string recap=Account10+"    /    "+ranked.Length+" games    ·    "+opt.Fav.Count+" favorites";
    b.Children.Add(Box("#332C65",22,Col(T("WRAPPED     /     ALL TIME",14,Tint10,true),Gap(T(ranked.Length==0?"Your first session awaits":Short10(NameOf(ranked[0].Key),34),32,Ink,true),0,17),Wrap(recap),A10("Copy recap",()=>Copy(recap+"\n"+String.Join("\n",ranked.Take(5).Select(x=>NameOf(x.Key)))))),30));
    foreach(var r in ranked.Take(10)){double pct=r.Value*100.0/sum;b.Children.Add(Gap(Col(T(NameOf(r.Key)+"   "+pct.ToString("0.#")+"%"),new ProgressBar{Value=pct,Height=6,Foreground=B(Tint10)}),0,16));}return;
   }
   if(id==21){
    var label=Entry85("");var value=Entry85("");var target=Entry85("");
    Section85(b,"Personal bests    /    higher wins",Row(Field10("Challenge",label),Field10("Score",value),Field10("Goal",target)),A10("Log attempt",()=>{int score,goal;string k="record."+Short10(label.Text.Trim(),48);if(k.Length<=7||!int.TryParse(value.Text,out score)||!int.TryParse(target.Text,out goal)||goal<1||score<0){Say10("Enter a name, score and positive goal.");return;}int old;int.TryParse(Get10(k).Split('|')[0],out old);Put10(k,Math.Max(score,old)+"|"+goal+"|"+DateTime.Now.ToString("g"));R10();}));
    foreach(var p in person10.store.Where(x=>x.Key.StartsWith("record."))){var a=p.Value.Split('|');int score,goal;if(a.Length!=3||!int.TryParse(a[0],out score)||!int.TryParse(a[1],out goal))continue;b.Children.Add(GroupLine(T(p.Key.Substring(7)+"   "+score+" / "+goal+"    "+a[2],14,score>=goal?Green:Ink),A10("Reset",()=>{Put10(p.Key,null);R10();})));}return;
   }
   string game=id==29&&Id10(q)?q:place;var input=Entry85(game??"");var player=Entry85(Get10("badgeUser",user));
   Section85(b,"Badge checklist",Row(Field10("Place ID",input),Field10("User ID",player),A10("Check",()=>{if(Id10(player.Text))Put10("badgeUser",player.Text);if(Id10(input.Text))Switch(29,input.Text);})));
   user=Get10("badgeUser",user);
   foreach(var goal in person10.store.Where(x=>x.Key.StartsWith("badge.")))b.Children.Add(GroupLine(T(goal.Value),A10("Untrack",()=>{Put10(goal.Key,null);R10();})));
   if(!Id10(game))return;var g=await Try10("https://apis.roblox.com/universes/v1/places/"+game+"/universe",ct);
   if(g.universeId<1)return;var items=await Try10("https://badges.roblox.com/v1/universes/"+g.universeId+"/badges?limit=100&sortOrder=Asc",ct);
   var badges=(items.data??new Item[0]).Where(x=>Id10(x.id)).ToArray();var earned=new HashSet<string>();int checkedCount=0;
   if(Id10(user))for(int i=0;i<badges.Length;i+=10){var batch=badges.Skip(i).Take(10);var keys=await Try10("https://badges.roblox.com/v1/users/"+user+"/badges/awarded-dates?badgeIds="+String.Join(",",batch.Select(x=>x.id)),ct);if(keys.data==null||keys.unavailable10)break;checkedCount+=batch.Count();foreach(var a in keys.data)earned.Add(a.badgeId);}
   ct.ThrowIfCancellationRequested();
   if(checkedCount>0&&user==person10.user&&Id10(game))Put10("checks11."+user+"."+game,String.Join(",",badges.Take(checkedCount).Select(x=>(earned.Contains(x.id)?"+":"-")+x.id)));
   b.Children.Add(T(earned.Count+" earned   /   "+checkedCount+" checked   ·   "+badges.Length+" loaded",18,Tint10));
   foreach(var badge in badges.Skip(offset).Take(15)){string k="badge."+badge.id;b.Children.Add(GroupLine(T(Short10(badge.name)+(earned.Contains(badge.id)?"    ✓":""),14,earned.Contains(badge.id)?Green:Ink),A10(Get10(k)==""?"Track":"Untrack",()=>{Put10(k,Get10(k)==""?badge.name:null);R10();})));}
   PageButtons(b,badges.Length,15);
  }
 }
}
