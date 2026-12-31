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
  [DllImport("user32.dll",EntryPoint="SetForegroundWindow")]static extern bool Activate11(IntPtr hwnd);
  static bool LocalApp11(string path){
   try{return !String.IsNullOrWhiteSpace(path)&&Regex.IsMatch(path,@"^[A-Za-z]:\\")&&Path.GetExtension(path).Equals(".exe",StringComparison.OrdinalIgnoreCase)&&new DriveInfo(Path.GetPathRoot(path)).DriveType==DriveType.Fixed&&File.Exists(path);}catch{return false;}
  }
  void Console11(StackPanel b,CancellationToken ct){
   Section85(b,"Living room",Row(A10(big10?"Exit F11":"Fullscreen",Big10),Field10("Start fullscreen",Toggle(Get10("tvboot11")=="1",v=>Put10("tvboot11",v?"1":null))),Field10("Intro motion",Toggle(Get10("intro11")=="1",v=>Put10("intro11",v?"1":null))),A10("Controller",()=>Switch(47))),
    Wrap("To launch at Windows sign-in, place a BestClient shortcut in your Startup folder. Remove it there to disable."),A10("Startup folder",()=>OpenSite10(Environment.GetFolderPath(Environment.SpecialFolder.Startup)),146));
   var disk=Entry85(Get10("disk","32"),null,82);
   Section85(b,"Background activity",Row(Field10("Cache MiB",disk),A10("Apply cap",()=>{
    int n;if(!int.TryParse(disk.Text,out n)||n<0||n>256){Say10("Use 0–256 MiB.");return;}
    if(n==0&&!Ask105("Clear the shared discovery disk cache and stop writing new entries?"))return;
    Put10("disk",n.ToString());disk11=n;try{lock(cacheGate10)Prune11(Path.GetDirectoryName(CachePath10("home")),CacheLimit11(),"");Say10("Catalog cache updated.");}catch{Say10("Some cached files were busy.");}
   }),Field10("Home downloads",Toggle(Get10("autocovers11")!="off",v=>Put10("autocovers11",v?"1":"off"))),Field10("Gameplay digest",Toggle(Get10("digest")=="on",v=>Put10("digest",v?"on":null)))),
   Wrap("The catalog cache is shared across profiles. Clips use a separate budget. Digest holds routine notices while Roblox is focused, then summarizes them."));
   Section85(b,"Launchpad",Wrap("Pin trusted installed games on this PC. Review the full path every time you launch."),Row(A10("Pin EXE",()=>{
    string f=Pick95("Installed applications|*.exe");if(!LocalApp11(f)||!Ask105("Pin this local program?\n"+f))return;
    Put10("launcher11."+Guid.NewGuid().ToString("N"),f);R10();
   }),A10("Steam",()=>OpenSite10("steam://open/games")),A10("Xbox",()=>OpenSite10("xbox:"))));
   foreach(var kv in person10.store.Where(x=>x.Key.StartsWith("launcher11.")).Take(40)){
    string f=kv.Value;
    b.Children.Add(GroupLine(Wrap(f),Row(A10("Launch",()=>{if(LocalApp11(f)&&Ask105("Run this trusted local application?\n"+f))try{Process.Start(new ProcessStartInfo(f){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(f)});}catch{Say10("Couldn’t launch that application.");}}),A10("Unpin",()=>{Put10(kv.Key,null);R10();}))));
   }
   var windows=new WrapPanel();
   Section85(b,"Switch windows",A10("List open apps",()=>{
    windows.Children.Clear();if(preview)return;
    foreach(var proc in Process.GetProcesses())using(proc)try{
     var h=proc.MainWindowHandle;string name=proc.MainWindowTitle;if(h==IntPtr.Zero||String.IsNullOrWhiteSpace(name))continue;
     windows.Children.Add(A10(Short10(name,22),()=>{if(!Activate11(h))Say10("Window no longer available.");},208));
    }catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
   },148),windows);
  }
 }
}
