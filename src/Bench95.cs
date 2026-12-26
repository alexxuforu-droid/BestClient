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

 public class Math95 {
  string s;int pos;
  bool Eat(char c){if(pos>=s.Length||s[pos]!=c)return false;pos++;return true;}
  decimal Atom(){
   if(Eat('-'))return -Atom();
   decimal n;if(Eat('(')){n=Sum();if(!Eat(')'))throw new FormatException();}
   else{
    int a=pos;while(pos<s.Length&&(char.IsDigit(s[pos])||s[pos]=='.'))pos++;
    n=decimal.Parse(s.Substring(a,pos-a),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture);
   }
   if(Eat('%'))return n/100;
   if(Eat('K'))return n*1000;if(Eat('M'))return n*1000000;if(Eat('B'))return n*1000000000;if(Eat('T'))return n*1000000000000m;return n;
  }
  decimal Product(){decimal v=Atom();for(;;){if(Eat('*'))v*=Atom();else if(Eat('/')||Eat(':'))v/=Atom();else return v;}}
  decimal Sum(){decimal v=Product();for(;;){if(Eat('+'))v+=Product();else if(Eat('-'))v-=Product();else return v;}}
  public static decimal Eval(string s){
   if(s==null||s.Length>256)throw new FormatException();
   var m=new Math95{s=s.Replace(" ","").ToUpperInvariant()};var result=m.Sum();if(m.pos!=m.s.Length)throw new FormatException();return result;
  }
  public static string Diff(string a,string b){
   var p=a.Split('\n');var q=b.Split('\n');return String.Join("\n",p.Except(q).Select(x=>"− "+x).Concat(q.Except(p).Select(x=>"+ "+x)).DefaultIfEmpty("No changed lines."));
  }
 }
 public sealed partial class Shell{
  void Calc95(){
   if(Off95(3))return;
   var e=Entry85(Read95("calc","2.5M * 15%"),null,282);var result=Wrap("");result.FontSize=22;
   Action solve=()=>{try{result.Text=Math95.Eval(e.Text).ToString("G25");}catch{result.Text="Check formula";}};
   e.TextChanged+=delegate{solve();};solve();
   var w=Float95("Calculator",Col(e,result,Row(Do9("Save formula",()=>Put95("calc",e.Text)),Do9("Copy",()=>Copy(result.Text)))),360,215);w.Topmost=true;
  }
  FrameworkElement Board95(string key,string specs){
   var b=new StackPanel();int i=0;
   foreach(var spec in specs.Split('\n').Take(24)){
    var p=spec.Trim().Split('|');if(p.Length<2)continue;
    var name=p[1];string id=key+"."+i++;var label=T(name,14,Ink,true);string arg=p.Length>2?p[2]:"";
    switch(p[0].Trim().ToLowerInvariant()){
     case "count":{
      int n,goal;int.TryParse(Read95(id),out n);int.TryParse(arg,out goal);var v=T(n.ToString(),16,Tone,true);
      Action<int> add=k=>{n=Math.Max(0,n+k);v.Text=n.ToString();Put95(id,v.Text);if(goal>0&&n==goal)Notify8(name+" reached "+goal);};
      b.Children.Add(GroupLine(label,Row(Do9("−",()=>add(-1),42),v,Gap(Do9("+",()=>add(1),42),8))));break;}
     case "check":b.Children.Add(GroupLine(label,Toggle(Read95(id)=="1",x=>Put95(id,x?"1":"0"))));break;
     case "timer":{
      int seconds;if(!int.TryParse(arg,out seconds)||seconds<1||seconds>86400)break;
      b.Children.Add(GroupLine(label,Do9("Start "+seconds+"s",()=>{if(timers95.Count<24){timers95[id]=Tuple.Create(Now+seconds*1000L,name);Report9("Timer set   ·   "+name);}})));break;}
     case "formula":{
      var value=Entry85("1",null,90);var answer=Wrap("Enter x");Action calc=()=>{try{answer.Text=Math95.Eval(arg.Replace("x","("+value.Text+")")).ToString("G12");}catch{answer.Text="Check x";}};value.TextChanged+=delegate{calc();};calc();b.Children.Add(GroupLine(label,Row(value,Gap(answer,9))));break;}
     case "note":{var note=Entry85(Read95(id));b.Children.Add(GroupLine(label,Row(note,Do9("Save",()=>Put95(id,note.Text),70))));break;}
     case "copy":b.Children.Add(Do9(name,()=>Copy(arg),210));break;
     default:b.Children.Add(Wrap("Unknown tool   "+p[0]));break;
    }
   }return b;
  }
  readonly Dictionary<string,Tuple<long,string>> timers95=new Dictionary<string,Tuple<long,string>>();
  void Remind95(){
   if(timers95.Count==0)return;
   foreach(var t in timers95.Where(x=>x.Value.Item1<=Now).ToArray()){timers95.Remove(t.Key);Notify8(t.Value.Item2+"   ·   time");}
  }
  void Workshop95(StackPanel b,CancellationToken ct){
   string g=Game95,key="kit."+g;var specs=Pad95(Read95(key,"count|Runs|10\ncheck|Daily quest\ntimer|Return|300\nformula|After tax|x*0.7\nnote|Next goal\ncopy|Copy greeting|Good game!"),138);
   var label95=Entry85("Runs",null,148);var param95=Entry85("10",null,143);

   int tool=0;var picker=new Border();Action<int> select=null;select=i=>{
    tool=i;label95.Text=new[]{"Runs","Daily goal","Return","After tax","Next goal","Greeting"}[i];
    param95.Text=new[]{"10","","300","x*0.7","","Good game!"}[i];picker.Child=Choices(new[]{"Counter","Checklist","Timer","Formula","Note","Copy"},i,select);
   };select(0);
   var livePreview=new Border{Child=Board95(key,specs.Text)};
   var add=Row(Label85("Label",label95),Label85("Target, seconds, formula or text",param95),Do9("Add tool",()=>{
    if(label95.Text.Trim()==""||label95.Text.Contains("|")||param95.Text.Contains("|")||specs.Text.Split('\n').Length>=24){Report9("Use a label, no | characters and at most 24 tools.");return;}
    specs.Text=(specs.Text.Trim()+"\n"+new[]{"count","check","timer","formula","note","copy"}[tool]+"|"+label95.Text.Trim()+"|"+param95.Text).Trim();
    livePreview.Child=Board95(key,specs.Text);
   }),Do9("Clear draft",()=>{specs.Text="";livePreview.Child=null;}));
   Section85(b,"Build a panel   /   "+NameOf(g),Wrap("Select a component and add it to your panel. Count targets and timers trigger reminders."),picker,add,new Expander{Header=T("Edit rows directly",13,Tone),Content=specs},
    Row(Go("Save panel",()=>{Put95(key,specs.Text);Again95();}),Do9("Float panel",()=>Float95("Tools "+g,Board95(key,specs.Text),440,510)),Do9("Calculator",Calc95)),livePreview);
   var give=Entry85("3*200 + 50");var get=Entry85("1.2K");var trade=Wrap("");
   Section85(b,"Trade desk",Wrap("Enter quantities × prices as expressions. Use * for multiplication, K, M, B or T for large values."),Row(Label85("Give",give),Label85("Receive",get),Do9("Compare",()=>{try{decimal a=Math95.Eval(give.Text),d=Math95.Eval(get.Text)-a;trade.Text="Break-even "+a+"   ·   net "+d+(a>0?"   /   "+(d/a).ToString("P1"):"");}catch{trade.Text="Check both expressions.";}})),trade);
   var wallet=Entry85("500",null,96);var rate=Entry85("30",null,96);var goal=Entry85("10K",null,96);var upgrades=Pad95(Read95("sim."+g,"1000,25\n2000,60"),68);var forecast=Wrap("");
   Section85(b,"Upgrade simulator",Wrap("Compare buying one upgrade against saving directly. One line per alternative, cost followed by extra income per minute."),Row(Label85("Balance",wallet),Label85("Per minute",rate),Label85("Goal",goal)),upgrades,Do9("Simulate",()=>{
    try{decimal w=Math95.Eval(wallet.Text),r=Math95.Eval(rate.Text),target=Math95.Eval(goal.Text);if(w<0||r<=0||target<=w)throw new FormatException();
     var paths=new Dictionary<string,decimal>{{"Save directly",(target-w)/r}};
     foreach(var line in upgrades.Text.Split('\n').Take(20)){if(line.Trim()=="")continue;var x=line.Trim().Split(',');var cost=Math95.Eval(x[0]);var gain=Math95.Eval(x[1]);if(cost<0||gain<0)throw new FormatException();var wait=Math.Max(0,(cost-w)/r);paths[line.Trim()]=wait+Math.Max(0,target-(w+r*wait-cost))/(r+gain);}
     forecast.Text=String.Join("\n",paths.OrderBy(x=>x.Value).Select(x=>x.Key+"    /    "+x.Value.ToString("0.##")+" min"));Put95("sim."+g,upgrades.Text);
    }catch{forecast.Text="Check amounts and a positive income.";}}),forecast);
   var rates=Pad95(Read95("units."+g,"Coins=1\nGems=125"),68);var convert=Entry85("250 Coins Gems",null,225);var units=Wrap("");
   Section85(b,"Unit converter",Wrap("Set each unit’s value in a shared base. Enter amount, source and destination separated by spaces."),rates,Row(convert,Do9("Convert",()=>{try{
    var a=rates.Text.Split('\n').Where(x=>x.Trim()!="").Select(x=>x.Trim().Split('=')).ToDictionary(x=>x[0],x=>Math95.Eval(x[1]),StringComparer.OrdinalIgnoreCase);var f=convert.Text.Split(' ');units.Text=(Math95.Eval(f[0])*a[f[1]]/a[f[2]]).ToString("G12")+" "+f[2];Put95("units."+g,rates.Text);
   }catch{units.Text="Check units and values.";}})),units);
   var phrases=Pad95(Read95("phrases","/gg=Good game!\n/brb=Be right back."),70);var message=Pad95("",64);
   Section85(b,"Phrase shortcuts",Wrap("Type a shortcut in the draft and press Expand. Review before copying. No messages are sent."),phrases,message,Row(Do9("Expand",()=>{foreach(var line in phrases.Text.Split('\n')){var p=line.Trim().Split(new[]{'='},2);if(p.Length==2&&p[0]!=""&&message.Text.Contains(p[0]))message.Text=String.Join(" ",message.Text.Split(' ').Select(x=>x==p[0]?p[1]:x).Take(100));}Put95("phrases",phrases.Text);}),Do9("Copy draft",()=>Copy(message.Text))));
   Atlas95(b,g);Wiki95(b,g);
   if(g!="general"){
    var result=Wrap("");Section85(b,"Update comparison",Wrap("Compare the current description and public details with your previous check."),Do9("Compare",async ()=>{
     try{var u=await Api("https://apis.roblox.com/universes/v1/places/"+g+"/universe",ct);
      var x=(await Api("https://games.roblox.com/v1/games?universeIds="+u.universeId,ct)).data.First();ct.ThrowIfCancellationRequested();
      string next=x.name+"\nUpdated "+x.updated+"\nSeats "+x.maxPlayers+"\n"+x.description,old=Read95("diff."+g);
      result.Text=old==""?"First snapshot saved.\n"+next:Math95.Diff(old,next);Put95("diff."+g,next);
     }catch{result.Text="Details unavailable.";}}),result);
   }
  }
  static string Pick95(string filter){var dialog=new Microsoft.Win32.OpenFileDialog{Filter=filter};return dialog.ShowDialog()==true?dialog.FileName:null;}
  static BitmapImage Image95(string path){
   if(!Path.IsPathRooted(path)||path.StartsWith(@"\\")||!File.Exists(path)||new FileInfo(path).Length>25000000)return null;
   var image=new BitmapImage();using(var f=File.OpenRead(path)){image.BeginInit();image.StreamSource=f;image.CacheOption=BitmapCacheOption.OnLoad;image.DecodePixelWidth=900;image.EndInit();image.Freeze();}return image;
  }
  void Atlas95(StackPanel b,string g){
   string k="map."+g;var c=new Canvas{Width=640,Height=360,Background=B(Side),ClipToBounds=true};
   try{var img=Image95(Read95("local."+k));if(img!=null){c.Background=new ImageBrush(img){Stretch=Stretch.Fill};c.Height=Math.Min(700,640.0*img.PixelHeight/img.PixelWidth);}}catch{}
   var points=Read95(k).Split(';').Where(x=>x!="").ToList();Action redraw=null;
   redraw=()=>{c.Children.Clear();var line=new System.Windows.Shapes.Polyline{Stroke=B(Accent),StrokeThickness=2};c.Children.Add(line);int index=0;
    foreach(var s in points){int i=index++;var p=s.Split(',');int x,y;if(p.Length!=3||!int.TryParse(p[0],out x)||!int.TryParse(p[1],out y))continue;line.Points.Add(new Point(x,y));
     var m=Btn((i+1).ToString(),32,32,p[2]=="1"?Green:Slate,"Toggle visited",()=>{points[i]=p[0]+","+p[1]+","+(p[2]=="1"?0:1);Put95(k,String.Join(";",points));redraw();});Canvas.SetLeft(m,x-16);Canvas.SetTop(m,y-16);c.Children.Add(m);}
   };redraw();
   c.MouseLeftButtonDown+=(s,e)=>{if(e.OriginalSource!=c||points.Count>=100)return;var q=e.GetPosition(c);points.Add((int)q.X+","+(int)q.Y+",0");Put95(k,String.Join(";",points));redraw();};
   Section85(b,"Route map",Wrap("Import a local map. Click to add a stop, then click a number to mark it visited."),Row(Do9("Choose image",()=>{var f=Pick95("Image|*.png;*.jpg;*.jpeg");if(f!=null){Put95("local."+k,f);Again95();}}),Do9("Undo point",()=>{if(points.Count>0)points.RemoveAt(points.Count-1);Put95(k,String.Join(";",points));redraw();})),new Viewbox{Child=c,StretchDirection=StretchDirection.DownOnly});
  }
  void Wiki95(StackPanel b,string g){
   string root="wiki."+g+".";
   var name=Entry85("Guide");var search=Entry85("");var body=Pad95(Read95(root+"Guide"),140);var results=new StackPanel();var rendered=new StackPanel();var image=new Image{MaxHeight=280};
   Action<string> open=null;open=title=>{
    name.Text=title;body.Text=Read95(root+title);rendered.Children.Clear();image.Source=null;
    try{image.Source=Image95(Read95("local."+root+title));}catch{}
    foreach(string row in body.Text.Split('\n').Take(80)){
     if(row.StartsWith("#"))rendered.Children.Add(T(row.TrimStart('#'),18,Tone,true));
     else if(row.Contains("|"))rendered.Children.Add(Row(row.Split('|').Take(5).Select(x=>(FrameworkElement)Gap(T(x,13,Ink),0,3,18)).ToArray()));
     else rendered.Children.Add(Wrap(row));
     foreach(Match m in Regex.Matches(row,@"\[\[([^\]]{1,60})\]\]").Cast<Match>().Take(3)){string target=m.Groups[1].Value;rendered.Children.Add(Do9(target,()=>open(target),180));}
    }
   };open("Guide");
   Section85(b,"Game wiki",Wrap("Use # for headings, | for table columns and [[Page]] for cross-references. Attach a local screenshot by path."),Row(Label85("Page title",name),Do9("Open",()=>open(name.Text)),Do9("Save page",()=>{if(name.Text.Trim()!=""){Put95(root+name.Text,body.Text);open(name.Text);}}),Do9("Screenshot",()=>{var f=Pick95("Image|*.png;*.jpg;*.jpeg");if(f!=null){Put95("local."+root+name.Text,f);try{image.Source=Image95(f);}catch{Report9("Unreadable image.");}}})),body,Row(search,Do9("Search",()=>{results.Children.Clear();foreach(var pair in orbit.data.Where(x=>x.Key.StartsWith(root)&&(x.Key+" "+x.Value).IndexOf(search.Text,StringComparison.OrdinalIgnoreCase)>=0).Take(20)){var title=pair.Key.Substring(root.Length);results.Children.Add(Do9(title,()=>open(title),220));}})),results,rendered,image);
  }
 }

}
