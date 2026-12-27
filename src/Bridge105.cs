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
  public class Pack105{
   public int version,route;
   public string game,job,objective,nav,accent,corners,stamp,frame;
   public string[] favorites;
   public Dictionary<string,string> data;
  }
  public class Addon105{public string name,place,tools,news;public string[] quests,events;public int version;}
  static bool ShareKey105(string k){return k.Length<128&&(k=="edition"||k=="interests"||k=="atmos"||new[]{"badge.","record.","channel.","shelf.","look."}.Any(x=>k.StartsWith(x,StringComparison.Ordinal)));}
  static bool Safe105(Pack105 p){
   return p!=null&&p.version==1&&p.favorites!=null&&p.favorites.Length<=250&&p.favorites.All(Id10)&&p.data!=null&&p.data.Count<=300&&p.data.All(x=>ShareKey105(x.Key)&&x.Value!=null&&x.Value.Length<=1200)&&p.data.Sum(x=>x.Key.Length+x.Value.Length)<=42000&&(p.game==""||Id10(p.game))&&(p.job==""||Id10(p.game)&&History.ValidJob(p.job))&&(p.objective??"").Length<=1000&&(p.nav??"").Length<=70&&(p.frame??"").Length<=380000&&new[]{Accent,"#BDABFF","#FFAD94","#81F1C0"}.Contains(p.accent)&&new[]{"","round","flat"}.Contains(p.corners);
  }
  static bool AddonValid105(Addon105 a){
   return a!=null&&a.version==1&&!String.IsNullOrWhiteSpace(a.name)&&a.name.Length<=60&&(a.place=="*"||Id10(a.place))&&(a.news??"").Length<=2000&&new[]{a.quests,a.events}.All(arr=>arr==null||arr.Length<=20&&arr.All(x=>!String.IsNullOrWhiteSpace(x)&&x.Length<=150))&&
    (String.IsNullOrEmpty(a.tools)||a.tools.Split('\n').Length<=16&&a.tools.Split('\n').All(x=>Regex.IsMatch(x,@"\A(?:check|timer|count|note)\|[^|\r\n]{1,56}(?:\|[0-9]{1,6})?\z")));
  }
  Pack105 Capture105(bool includeFrame){
   string game=Id10(opt.ResumeGame)?opt.ResumeGame:"";var p=new Pack105{version=1,stamp=DateTime.UtcNow.ToString("u"),route=section,game=game,job=game!=""&&History.ValidJob(opt.ResumeId)?opt.ResumeId:"",objective=Short10(Read95("goal"),1000),nav=Get10("nav"),accent=person10.accent,corners=Get10("corners"),favorites=opt.Fav.Where(Id10).Take(250).ToArray(),data=person10.store.Where(x=>ShareKey105(x.Key)&&x.Value.Length<=1200).Take(300).ToDictionary(x=>x.Key,x=>x.Value)};
   if(includeFrame&&Id10(game)){var file=FramePath105(game);if(File.Exists(file)&&new FileInfo(file).Length<=280000)p.frame=Convert.ToBase64String(File.ReadAllBytes(file));else throw new IOException("Save a frame under 280 KB first.");}
   if(!Safe105(p))throw new IOException("Collection exceeds sync limits.");return p;
  }
  bool Ask105(string s){return !preview&&MessageBox.Show(this,s,"BestClient    /    Review",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes;}
  void Import105(string raw){
   var p=new JavaScriptSerializer().Deserialize<Pack105>(raw);if(!Safe105(p))throw new InvalidDataException();
   if(InGame||Locked||run.On||active85||Active95||sync105&&client10.offline||recorder!=null||clicking||render105!=null){Say10("Leave gameplay and stop active tools before merging.");return;}
   if(!Ask105("Merge "+p.favorites.Length+" favorites and "+p.data.Count+" entries from "+Short10(p.stamp,30)+"? Matching entries, layout and objective will be replaced. Game "+p.game+(String.IsNullOrEmpty(p.frame)?"":" includes an image.")))return;
   var next=new Dictionary<string,string>(person10.store);foreach(var x in p.data)next[x.Key]=x.Value;
   next["nav"]=p.nav??"";next["corners"]=p.corners;next["handoff"]=p.game;next["destination"]=p.job;
   if(next.Sum(x=>x.Key.Length+x.Value.Length)>150000)throw new IOException("Profile full.");
   if(!String.IsNullOrEmpty(p.frame)&&Id10(p.game)){
    byte[] bytes=Convert.FromBase64String(p.frame);using(var stream=new MemoryStream(bytes))using(var img=new System.Drawing.Bitmap(stream)){
     if(img.Width>1600||img.Height>1600)throw new InvalidDataException();var path=FramePath105(p.game);Directory.CreateDirectory(Path.GetDirectoryName(path));img.Save(path,System.Drawing.Imaging.ImageFormat.Jpeg);
    }
   }
   person10.store=next;person10.accent=p.accent;opt.Fav=opt.Fav.Union(p.favorites).ToList();Put95("goal",p.objective??"");Save();state10=null;R10();Say10("Merged. Review the destination before joining.");
  }
  bool sync105;
  async Task Sync105(string op,bool frame,CancellationToken ct){
   if(preview||client10.offline||sync105||space10==null||!Endpoint10(address10)){Say10("Connect to your trusted Space first.");return;}
   if(op!="pull"&&!Ask105(op=="erase"?"Delete your server snapshot?":"Replace your server snapshot with favorites, layout, collections, objectives, place and server IDs"+(frame?" and one image":"")+"? The operator of "+address10+" can read it."))return;
   sync105=true;
   try{var js=new JavaScriptSerializer();string payload=op=="push"?js.Serialize(Capture105(frame)):"";var token=secret10;
    using(var request=new HttpRequestMessage(HttpMethod.Post,address10.TrimEnd('/')+"/v1/space")){
     request.Headers.Authorization=new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer",token);
     request.Content=new StringContent(js.Serialize(new{op=op,payload=payload}),Encoding.UTF8,"application/json");
     using(var r=await gateway10.SendAsync(request,ct)){
      r.EnsureSuccessStatusCode();string value=await r.Content.ReadAsStringAsync();ct.ThrowIfCancellationRequested();if(secret10!=token)return;
      if(op=="pull"){var data=js.Deserialize<Dictionary<string,string>>(value)["payload"];if(data=="")Say10("No saved snapshot.");else Import105(data);}
      else Say10(op=="erase"?"Snapshot deleted.":"Saved. Use the same personal invite on your second PC.");
     }
    }
   }catch{if(!ct.IsCancellationRequested)Say10("Sync failed. Check invite, size and gateway version.");}finally{sync105=false;}
  }
  void Feed105(StackPanel b,string game,CancellationToken ct){
   if(!Id10(game))return;
   var address=Entry85(Get10("provider."+game),null,290);var details=new StackPanel();
   string key="developer."+game;
   Section85(b,"Developer feed",Wrap("An optional developer-hosted HTTPS origin can provide public news, events and quests for this game. The server sees your IP and the place ID. Never enter a login or token."),new WrapPanel{Children={Field10("Origin",address),A10("Fetch",async()=>{
    string origin=address.Text.TrimEnd('/');if(preview||client10.offline||!Endpoint10(origin)||!origin.StartsWith("https://",StringComparison.OrdinalIgnoreCase)){Say10("Check your developer’s HTTPS origin.");return;}
    if(!Ask105("Load public data for "+game+" from "+origin+"?"))return;
    try{using(var r=await gateway10.GetAsync(origin+"/bestclient/v1/"+game+".json",ct)){
     r.EnsureSuccessStatusCode();string raw=await r.Content.ReadAsStringAsync();ct.ThrowIfCancellationRequested();if(raw.Length>16000)throw new IOException();
     var j=new JavaScriptSerializer();var pack=j.Deserialize<Addon105>(raw);if(!AddonValid105(pack)||pack.place!=game||!String.IsNullOrEmpty(pack.tools))throw new IOException();
     Put10("provider."+game,origin);Put10(key,j.Serialize(pack));R10();
    }}catch{if(!ct.IsCancellationRequested)Say10("Feed unavailable or invalid for this game.");}
   }),A10("Forget",()=>{Put10("provider."+game,null);Put10(key,null);R10();})}},details);
   if(Get10(key)=="")return;var a=new JavaScriptSerializer().Deserialize<Addon105>(Get10(key));if(!AddonValid105(a))return;
   details.Children.Add(T(a.name,18,Tint10,true));details.Children.Add(Wrap(a.news??""));
   foreach(var ev in a.events??new string[0])details.Children.Add(GroupLine(Wrap(ev),A10("Save event",()=>{DateTime date;if(ev.Length<11||!DateTime.TryParseExact(ev.Substring(0,10),"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out date)){Say10("An event needs a YYYY-MM-DD date.");return;}if(!db.events.Contains(ev)){db.events.Add(ev);db.events.Sort();Save();}Say10("Event on calendar.");})));
   foreach(var q in a.quests??new string[0])details.Children.Add(Row(Field10("Done",Toggle(Get10("quest."+game+"."+q)=="1",v=>Put10("quest."+game+"."+q,v?"1":null))),Wrap(q)));
  }
  void Bridge105(StackPanel b,CancellationToken ct){
   var frame=new CheckBox{Content="Include one saved departure frame",Foreground=B(Ink)};
   Section85(b,"Cross-PC handoff",Wrap("Merge settings, favorites, badges, collections, personal bests and objectives. Never includes browser sessions or login tokens. Use the same personal Space invite on both devices. A push replaces one server snapshot."),frame,new WrapPanel{Children={A10("Spaces",()=>Switch(14)),A10("Push",async()=>await Sync105("push",frame.IsChecked==true,ct)),A10("Pull",async()=>await Sync105("pull",false,ct)),A10("Erase remote",async()=>await Sync105("erase",false,ct)),A10("Save file",()=>{
    try{var d=new Microsoft.Win32.SaveFileDialog{FileName="BestClient transfer.json",Filter="Transfer|*.json"};if(d.ShowDialog()==true)File.WriteAllText(d.FileName,new JavaScriptSerializer().Serialize(Capture105(frame.IsChecked==true)));}catch{Say10("Export failed. Check size and image settings.");}}),A10("Load file",()=>{try{var f=Pick95("Transfer|*.json");if(f!=null&&new FileInfo(f).Length<600000)Import105(File.ReadAllText(f));}catch{Say10("Invalid transfer.");}})}});
   var game=Get10("handoff");if(Id10(game))Section85(b,"Incoming session",Wrap(Read95("goal")),Row(A10("Experience",()=>Switch(11,game)),A10("Resume",()=>{if(History.ValidJob(Get10("destination")))Exact(game,Get10("destination"));else Switch(11,game);}),A10("Image",()=>ShowFrame105(game))));
   Section85(b,"Extension library",Wrap("Install data-only JSON from a trusted source. Tools can display text and store local counters, checklists and timers. No arbitrary code, network or file privileges."),Row(A10("Import JSON",()=>{
    try{string f=Pick95("Extension|*.json");if(f==null)return;if(new FileInfo(f).Length>16000)throw new IOException();
     var j=new JavaScriptSerializer();var a=j.Deserialize<Addon105>(File.ReadAllText(f));if(!AddonValid105(a))throw new IOException();
     if(Ask105("Add or replace "+a.name+" for "+a.place+"? Permissions include local tool state and reminders.")){Put10("ext."+a.name,j.Serialize(a));R10();}
    }catch{Say10("Unsupported extension. Check the SDK schema.");}}),A10("SDK guide",()=>OpenSite10(Repo10+"/tree/main/sdk"))));
   foreach(var x in person10.store.Where(x=>x.Key.StartsWith("ext.")).Take(20)){
    var a=new JavaScriptSerializer().Deserialize<Addon105>(x.Value);if(!AddonValid105(a))continue;
    bool enabled=Get10("off."+x.Key)=="";var actions=Row(A10(enabled?"Disable":"Enable",()=>{Put10("off."+x.Key,enabled?"1":null);R10();}),A10("Remove",()=>{Put10(x.Key,null);R10();}));
    Section85(b,a.name+"    /    "+a.place,actions);
    if(!enabled||a.place!="*"&&a.place!=Game95)continue;
    b.Children.Add(Wrap(a.news??""));foreach(string ev in a.events??new string[0])b.Children.Add(T(ev,14,Tint10));
    b.Children.Add(Board95(x.Key+"."+a.place,String.Join("\n",(a.quests??new string[0]).Select(s=>"check|"+s.Replace("|"," ").Replace("\n"," ")).Concat((a.tools??"").Split('\n')))));
   }
  }
 }
}
