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
  string FramePath105(string id){return Path.Combine(history.folder,"Frames105",client10.active+"-"+id+".jpg");}
  void ShowFrame105(string id){var path=FramePath105(id);if(File.Exists(path))OpenSite10(path);else Say10("Save a frame from Lens during a session.");}
  static int Duration105(string s){
   var m=Regex.Match(s,@"(?<![\d:])(?:(\d{1,2})\s*:\s*)?(\d{1,2})\s*:\s*([0-5]\d)(?![\d:])");if(!m.Success)return 0;
   int h=m.Groups[1].Success?int.Parse(m.Groups[1].Value):0,min=int.Parse(m.Groups[2].Value);
   if(min>59&&m.Groups[1].Success)return 0;return 3600*h+min*60+int.Parse(m.Groups[3].Value);
  }
  static Dictionary<string,long> Stock105(string s){
   var data=new Dictionary<string,long>(StringComparer.OrdinalIgnoreCase);
   foreach(string line in s.Split('\n')){
    var m=Regex.Match(line.Trim(),@"^(.{1,65}?)\s*(?:[:=×x]\s*|\s+)([\d,]{1,14})$");long n;
    if(m.Success&&long.TryParse(m.Groups[2].Value.Replace(",",""),out n))data[m.Groups[1].Value.Trim()]=n;
   }return data;
  }
  static string Delta105(string a,string b){
   var old=Stock105(a);var now=Stock105(b);var rows=new List<string>();
   foreach(string label in old.Keys.Union(now.Keys,StringComparer.OrdinalIgnoreCase)){
    long p,n;old.TryGetValue(label,out p);now.TryGetValue(label,out n);
    if(p!=n)rows.Add(label+"     "+p+" → "+n+"    ("+(n-p).ToString("+0;-0;0")+")");
   }return String.Join("\n",rows);
  }
  async Task Scan105(TextBox editor,bool frame,CancellationToken ct){
   string id=Game95;var region=frame?"0,0,100,100":Get10("area105","10,10,80,40");int account=client10.active;
   if(preview||!Id10(id)){Say10("Select a game first.");return;}int epoch=epoch85;Say10("Switch to Roblox within 8 seconds. Keep the game unobstructed.");
   try{
    for(int t=0;t<32;t++){
     await Task.Delay(250,ct);var h=Player85();if(h==IntPtr.Zero||GetForegroundWindow()!=h)continue;
     if(id!=Game95||account!=client10.active||epoch!=epoch85)return;
     var dest=FramePath105(id);var masks=Field85(id).zones;
     string raw=await Task.Run(async()=>{
      using(var bitmap=Grab85(region)){
       if(!frame)return await OCR85(bitmap);
       MaskBookmark85(bitmap,masks);var dir=Directory.CreateDirectory(Path.GetDirectoryName(dest));
       int width=Math.Max(1,Math.Min(1600*bitmap.Width/bitmap.Height,Math.Min(bitmap.Width,1024)));using(var small=new System.Drawing.Bitmap(bitmap,width,Math.Max(1,bitmap.Height*width/bitmap.Width))){
        ct.ThrowIfCancellationRequested();if(epoch!=epoch85)return "";small.Save(dest,System.Drawing.Imaging.ImageFormat.Jpeg);
       }
       foreach(var old in dir.GetFiles("*.jpg").Where(x=>x.Name.StartsWith(account+"-")).OrderByDescending(x=>x.LastWriteTimeUtc).Skip(12))old.Delete();
       return "";
      }},ct);
     ct.ThrowIfCancellationRequested();if(epoch!=epoch85)return;if(!frame)editor.Text=raw;Say10(frame?"Departure image saved locally.":"Text captured. Review before saving.");return;
    }Say10("No visible Player window.");
   }catch(OperationCanceledException){}catch(Exception ex){if(!ct.IsCancellationRequested)Say10(Short10(ex.Message,120));}
  }
  async Task Translate105(string text,string url,string lang,TextBlock output,CancellationToken ct){
   if(preview||client10.offline||!Endpoint10(url)||!Regex.IsMatch(lang,"^[a-z]{2,3}$")||text.Length==0||text.Length>3000){Say10("Use an HTTPS LibreTranslate origin, language code and 1–3,000 characters.");return;}
   if(MessageBox.Show(this,"Send the text in the editor to "+url+" for translation?","Translation",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
   try{var j=new JavaScriptSerializer();using(var payload=new StringContent(j.Serialize(new{q=text,source="auto",target=lang,format="text"}),Encoding.UTF8,"application/json"))
    using(var response=await gateway10.PostAsync(url.TrimEnd('/')+"/translate",payload,ct)){
     response.EnsureSuccessStatusCode();output.Text=j.Deserialize<Dictionary<string,string>>(await response.Content.ReadAsStringAsync())["translatedText"];ct.ThrowIfCancellationRequested();Put10("translator",url);Put10("language",lang);}
   }catch{if(!ct.IsCancellationRequested)Say10("Translation unavailable. Check your service and language pair.");}
  }
  void Lens105(StackPanel b,CancellationToken ct){
   var id=Game95;var area=Get10("area105","10,10,80,40");var editor=Pad95(Get10("lens."+id),135);editor.MaxLength=16000;
   var result=Wrap("",300);var list=new StackPanel();
   Action read=async()=>{var path=Pick95("Screenshot or text|*.jpg;*.png;*.bmp;*.txt;*.md;*.srt");if(path==null)return;
    try{if(new FileInfo(path).Length>12000000)throw new IOException();
     var value=await Task.Run(async()=>{if(new[]{".txt",".md",".srt"}.Contains(Path.GetExtension(path).ToLowerInvariant()))return File.ReadAllText(path);
      using(var image=new System.Drawing.Bitmap(path)){if(image.Width>4096||image.Height>4096)throw new IOException();using(var clone=new System.Drawing.Bitmap(image))return await OCR85(clone);}},ct);
     if(!ct.IsCancellationRequested){editor.Text=Short10(value,16000);Say10("Review OCR and line breaks before indexing.");}
    }catch{Say10("Couldn’t read this file. Check size and installed Windows OCR languages.");}};
   Section85(b,"Read a region    /    "+area,Wrap("Capture only while Roblox is in front. You can also import an image, guide or subtitle file. Review OCR before using it."),new WrapPanel{Children={A10("Select region",()=>Select85(new Fields85(),105)),A10("Read screen",async()=>await Scan105(editor,false,ct)),A10("Open file",read),A10("Save frame",async()=>await Scan105(editor,true,ct)),A10("View frame",()=>ShowFrame105(id)),A10("Delete frame",()=>{try{File.Delete(FramePath105(id));Say10("Frame removed.");}catch{Say10("Frame is in use.");}})}},editor,
    new WrapPanel{Children={A10("Start timer",()=>{int n=Duration105(editor.Text);if(n==0){Say10("Select a countdown like 05:30.");return;}deadline105=DateTime.UtcNow.AddSeconds(n).Ticks;SetCadence();Say10("Reminder set for "+TimeSpan.FromSeconds(n));}),A10("Cancel timer",()=>{deadline105=0;Say10("Reminder cleared.");}),A10("Compare",()=>{var d=Delta105(Get10("lens."+id),editor.Text);result.Text=d==""?"No quantity changes. Use one item per line, like Gold 280.":d;}),A10("Save baseline",()=>{Put10("lens."+id,editor.Text);Say10("Saved for "+id);}),A10("Inventory",()=>result.Text=String.Join("\n",Stock105(editor.Text).OrderByDescending(x=>x.Value).Select(x=>x.Key+"    ×"+x.Value))) }},result);
   var tag=Entry85(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),null,220);var query=Entry85("",null,220);var guide=new StackPanel();
   Action search=()=>{list.Children.Clear();var words=query.Text.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
    var all=person10.store.Where(x=>x.Key.StartsWith("memory.")||x.Key.StartsWith("lens.")).Concat(orbit.data.Where(x=>x.Key.StartsWith("wiki.")||x.Key=="goal"));
    foreach(var item in all.Where(x=>words.All(y=>Has10(x.Key+" "+x.Value,y))).Take(16)){
     var line=item.Value.Split('\n').FirstOrDefault(x=>words.Any(y=>Has10(x,y)))??item.Value;
     list.Children.Add(GroupLine(Col(T(Short10(item.Key),14,Tint10),T(Short10(line,54))),Row(A10("Load",()=>editor.Text=item.Value,80),item.Key.StartsWith("memory.")?(FrameworkElement)A10("Delete",()=>{Put10(item.Key,null);R10();},80):new Border())));
    }if(list.Children.Count==0)list.Children.Add(Wrap("No matching indexed text."));};
   Section85(b,"Game memory",Wrap("Give screenshots and transcripts a name. Search saved text, inventory, objectives and guide pages by keyword. Only text is indexed."),Row(tag,A10("Index text",()=>{Put10("memory."+id+"."+Short10(tag.Text,48),editor.Text);search();}),query,A10("Search",search)),list);
   var steps=Entry85("",null,220);Section85(b,"Guide reader",Row(Field10("Filter steps",steps),A10("Build steps",()=>{guide.Children.Clear();int n=0;foreach(var raw in editor.Text.Split('\n').Select(x=>x.Trim()).Where(x=>x!="").Take(100)){
    int index=n++;if(!Has10(raw,steps.Text))continue;
    if(raw.StartsWith("#"))guide.Children.Add(T(raw.TrimStart('#'),18,Tint10,true));
    else{var check=new CheckBox{Content=Wrap(raw,90),Margin=new Thickness(4),Foreground=B(Ink),IsChecked=Get10("step."+id+"."+index)==raw};check.Click+=delegate{Put10("step."+id+"."+index,check.IsChecked==true?raw:null);};guide.Children.Add(check);}
   }})),guide);
   var endpoint=Entry85(Get10("translator"),null,280);var lang=Entry85(Get10("language","en"),null,70);var output=Wrap("",280);
   Section85(b,"Translate selected text",Row(Field10("LibreTranslate server",endpoint),Field10("Target",lang),A10("Translate",async()=>await Translate105(editor.SelectedText==""?editor.Text:editor.SelectedText,endpoint.Text,lang.Text,output,ct))),output);
   Section85(b,"Live captions",Wrap("On supported Windows 11 devices use Win + Ctrl + L for on-device system captions. This may caption other apps too. Use only with permission. For recorded speech, import the subtitle file above."),Row(A10("Open captions",()=>{var path=Path.Combine(Environment.SystemDirectory,"LiveCaptions.exe");if(File.Exists(path))OpenSite10(path);else Say10("Try Win + Ctrl + L on supported devices.");},140),A10("Caption settings",()=>OpenSite10("ms-settings:easeofaccess-closedcaptioning"),145),A10("Support",()=>OpenSite10("https://support.microsoft.com/en-us/accessibility/windows/use-live-captions-to-better-understand-audio"))));
  }
 }
}
