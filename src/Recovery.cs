using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using System.Windows;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace Hopline {
 public static partial class ProfileUpgrade {
  public static void WriteSafe(string file,string text,bool keep){
   string tmp=file+".writing";
   Check(file);Check(tmp);if(keep)Check(file+".bak");
   if(File.Exists(tmp))File.Move(tmp,tmp+".interrupted-"+Guid.NewGuid().ToString("N"));
   byte[] content=new UTF8Encoding(false).GetBytes(text);
   using(var output=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
    output.Write(content,0,content.Length);output.Flush(true);
   }
   if(File.Exists(file))File.Replace(tmp,file,keep?file+".bak":null);
   else File.Move(tmp,file);
  }
  static bool Healthy(string f,string name){
   try{
    if(!File.Exists(f))return false;
    if(name=="settings.txt")return File.ReadAllLines(f).Length==7;
    if(new FileInfo(f).Length>32000000)return false;
    string s=File.ReadAllText(f);
    if(name=="hopline2.json"){
     var o=json.Deserialize<Options>(s);
     return o!=null&&o.desk!=null&&o.Fav!=null&&o.Profiles!=null&&o.Names!=null&&o.Recent!=null&&o.Skins!=null&&o.Events!=null;
    }
    if(name=="sessions8.json"){
     var b=json.Deserialize<Logbook>(s);
     return b!=null&&b.hunts!=null&&b.alarms!=null&&b.seen!=null&&b.longPlay!=null&&b.radar!=null;
    }
    if(name=="field85.json"){
     var k=json.Deserialize<Kit85>(s);
     return k!=null&&k.games!=null&&k.vault!=null&&k.aliases!=null&&k.trusted!=null;
    }
    return true;
   }catch{return false;}
  }
  static readonly string[] persisted={"settings.txt","sessions8.json","hopline2.json","field85.json"};
  public static void RecoverWrites(string folder){
   if(!Directory.Exists(folder))return;
   Check(folder);
   foreach(string n in persisted){
    string f=Path.Combine(folder,n);Check(f);
    if(!File.Exists(f+".writing")&&!File.Exists(f+".tmp")&&!File.Exists(f+".bak"))continue;
    if(!File.Exists(f+".writing")&&!File.Exists(f+".tmp")&&File.Exists(f)&&Healthy(f,n))continue;
    foreach(var suffix in new[]{".writing",".tmp",".bak"}){
     string extra=f+suffix;if(!File.Exists(extra))continue;Check(extra);
     if(Healthy(f,n)){
      if(suffix!=".bak")File.Delete(extra);
      continue;
     }
     if(!Healthy(extra,n)){
      if(suffix!=".bak")File.Move(extra,extra+".incomplete-"+Guid.NewGuid().ToString("N"));
      continue;
     }
     string tmp=f+".recovered-"+Guid.NewGuid().ToString("N");
     File.Copy(extra,tmp);
     if(File.Exists(f))File.Replace(tmp,f,f+".damaged-"+Guid.NewGuid().ToString("N"));else File.Move(tmp,f);
     if(suffix!=".bak")File.Delete(extra);
    }
    if(File.Exists(f)&&!Healthy(f,n))throw new IOException("Unable to recover "+n+". Your files were retained in "+folder);
   }
  }
  static string Hash(Stream stream){using(var h=SHA256.Create())return Convert.ToBase64String(h.ComputeHash(stream));}
  static string Digest(string f){using(var stream=File.OpenRead(f))return Hash(stream);}
  static bool Member(string name){
   return files.Contains(name)||name=="settings.txt.bak"||name==Flag||
    (name.EndsWith(".json.bak",StringComparison.Ordinal)&&files.Contains(name.Substring(0,name.Length-4)))||
    System.Text.RegularExpressions.Regex.IsMatch(name,@"\Asnap-[0-9a-f]{32}\.jpg\z");
  }
  const long MaxArchive=1024L*1024*1024;
  public static void Backup(string folder,string archive){
   Check(folder);
   string tmp=archive+"."+Guid.NewGuid().ToString("N")+".partial";
   var checks=new Dictionary<string,string>();long total=0;
   try{
    using(var output=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
     using(var zip=new ZipArchive(output,ZipArchiveMode.Create,true)){
      foreach(var n in Names(folder).Concat(new[]{Flag,"settings.txt.bak"})){
       string path=Path.Combine(folder,n);Check(path);if(!File.Exists(path))continue;
       using(var file=File.OpenRead(path)){
        if(file.Length>128L*1024*1024||(total+=file.Length)>MaxArchive||checks.Count>=4096)throw new IOException("Backup limit reached.");
        checks.Add(n,Hash(file));file.Position=0;
        using(var dst=zip.CreateEntry(n,CompressionLevel.Fastest).Open())file.CopyTo(dst);
       }
      }
      using(var writer=new StreamWriter(zip.CreateEntry("checks.json").Open()))writer.Write(json.Serialize(checks));
     }
     output.Flush(true);
    }
    using(var z=new ZipArchive(File.OpenRead(tmp),ZipArchiveMode.Read)){
     foreach(var pair in checks){
      using(var s=z.GetEntry(pair.Key).Open())if(Hash(s)!=pair.Value)throw new IOException("Backup failed verification.");
      if(Digest(Path.Combine(folder,pair.Key))!=pair.Value)throw new IOException("Profile changed during backup.");
     }
    }
    File.Move(tmp,archive);
   }finally{if(File.Exists(tmp))File.Delete(tmp);}
  }
  static void Extract(string archive,string stage){
   var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   long total=0;var buffer=new byte[65536];
   using(var z=new ZipArchive(File.OpenRead(archive),ZipArchiveMode.Read)){
    if(z.Entries.Count>4097)throw new InvalidDataException("Too many entries.");
    foreach(var entry in z.Entries){
     string n=entry.FullName;
     if(!names.Add(n)||(!Member(n)&&n!="checks.json")||entry.Length>128L*1024*1024)throw new InvalidDataException("Unexpected backup entry.");
     using(var src=entry.Open())using(var dst=new FileStream(Path.Combine(stage,n),FileMode.CreateNew,FileAccess.Write)){
      int read;while((read=src.Read(buffer,0,buffer.Length))>0){
       if((total+=read)>MaxArchive||dst.Position+read>entry.Length)throw new InvalidDataException("Oversized backup.");
       dst.Write(buffer,0,read);
      }
      if(dst.Position!=entry.Length)throw new InvalidDataException("Truncated backup.");
      dst.Flush(true);
     }
    }
   }
   if(!names.Contains("hopline2.json")&&!names.Contains("excluded.tsv")&&!names.Contains("blocked.bin"))throw new InvalidDataException("No BestClient profile found.");
   if(names.Remove("checks.json")){
    string path=Path.Combine(stage,"checks.json");
    var expected=json.Deserialize<Dictionary<string,string>>(File.ReadAllText(path));
    if(expected.Count!=names.Count||names.Any(n=>!expected.ContainsKey(n)||expected[n]!=Digest(Path.Combine(stage,n))))throw new InvalidDataException("Backup checksum mismatch.");
    File.Delete(path);
   }
   foreach(string n in persisted){
    string f=Path.Combine(stage,n);if(File.Exists(f)&&!Healthy(f,n))throw new InvalidDataException("Invalid "+n);
   }
  }
  public static string Preview(string folder,string archive,out string fingerprint){
   if(new FileInfo(archive).Length>MaxArchive+16*1024*1024)throw new IOException("Backup is too large.");
   fingerprint=Digest(archive);
   string stage=Path.Combine(Path.GetTempPath(),"BC-preview-"+Guid.NewGuid().ToString("N"));
   Directory.CreateDirectory(stage);
   try{
    Extract(archive,stage);
    var old=new History(stage);var current=new History(folder);
    int added=old.Slice(null,0,old.Total).Count(row=>!current.Seen(row[1]));
    string prefs=Path.Combine(stage,"hopline2.json");string note="Current preferences stay in place.";
    if(File.Exists(prefs)){
     var opt=json.Deserialize<Options>(File.ReadAllText(prefs));
     note="Backup preferences replace current preferences, including "+opt.Fav.Count+" favorites and a "+opt.Seconds+"s hop interval.";
    }
    return added+" new visible visits, "+old.AllIds().Count(id=>!current.Seen(id))+" new exclusions. Existing exclusions and cleared visits stay protected.\n\n"+note+"\nIncluded sessions, notes and bookmarks will be restored. Your current profile will be backed up first.";
   }finally{Directory.Delete(stage,true);}
  }
  public static void QueueRestore(string folder,string archive,string expected){
   Check(folder);string path=Path.Combine(folder,"restore.pending");string tmp=path+Guid.NewGuid().ToString("N");
   try{
    File.Copy(archive,tmp);
    if(Digest(tmp)!=expected)throw new IOException("The backup changed. Preview it again.");
    File.Move(tmp,path);
   }finally{if(File.Exists(tmp))File.Delete(tmp);}
  }
  public static void Resume(string folder){
   string pending=Path.Combine(folder,"restore.pending"),ready=Path.Combine(folder,"restore.ready");
   if(!File.Exists(pending)&&!Directory.Exists(ready))return;
   Check(folder);Check(ready);Check(pending);
   if(!Directory.Exists(ready)){
    string stage=Path.Combine(folder,"restore-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(stage);
    try{
     Extract(pending,stage);
     var backup=new History(stage);var current=new History(folder);
     Backup(folder,Path.Combine(folder,"Before-restore-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N").Substring(0,6)+".zip"));
     MergeHistory(stage,backup,current);
     if(!File.Exists(Path.Combine(stage,"outcomes.txt")))File.WriteAllText(Path.Combine(stage,"outcomes.txt"),"");
     var merged=new History(stage);
     if(current.AllIds().Concat(backup.AllIds()).Any(id=>!merged.Seen(id)))throw new IOException("Restore would lose exclusions.");
     File.WriteAllText(Path.Combine(stage,Flag),"Restored "+DateTime.UtcNow.ToString("o"));
     Directory.Move(stage,ready);
    }catch{
     if(Directory.Exists(stage))Directory.Delete(stage,true);
     File.Move(pending,pending+".failed-"+Guid.NewGuid().ToString("N"));throw;
    }
   }
   // Publish a complete prepared set. Replaying a partially published directory is safe.
   foreach(string file in Directory.GetFiles(ready)){
    string n=Path.GetFileName(file);if(!Member(n))throw new InvalidDataException("Invalid prepared file.");
    string dest=Path.Combine(folder,n);Check(file);Check(dest);
    if(File.Exists(dest))File.Replace(file,dest,null);else File.Move(file,dest);
   }
   if(File.Exists(pending))File.Delete(pending);Directory.Delete(ready);
  }
 }
 public sealed partial class Shell{
  bool restart86;
  async void RestoreZip(){
   if(preview||backingUp||closing)return;
   if(Locked||run.On||clicking||recorder!=null||room!=null||job85!=null||editWork!=null||farm85!=null){Note("End active tools and the squad session before restoring.");return;}
   var d=new Microsoft.Win32.OpenFileDialog{Filter="BestClient backup|*.zip"};
   if(d.ShowDialog(this)!=true)return;
   string path=d.FileName,folder=history.folder,key=null;
   backingUp=true;
   try{
    var message=await Task.Run(()=>ProfileUpgrade.Preview(folder,path,out key));
    if(closing||MessageBox.Show(this,message+"\n\nOnly restore your own backup. Restore and restart BestClient?","Restore preview",MessageBoxButton.OKCancel,MessageBoxImage.Question)!=MessageBoxResult.OK)return;
    if(Locked||run.On||clicking||recorder!=null||room!=null||job85!=null||editWork!=null||farm85!=null)return;
    await Task.Run(()=>ProfileUpgrade.QueueRestore(folder,path,key));
    if(!closing){restart86=true;Close();}
   }catch(Exception e){Note("Restore cancelled. "+e.Message,true);}finally{backingUp=false;}
  }
  void HistoryDetails(){
   long first=long.MaxValue;
   foreach(var row in history.Slice(null,0,history.Total)){long t;if(long.TryParse(row[2],out t)&&t>0&&t<DateTime.MaxValue.Ticks)first=Math.Min(first,t);}
   long start=opt.LastClear>0&&opt.LastClear<=DateTime.UtcNow.Ticks?opt.LastClear:DateTime.UtcNow.Ticks;
   string next=opt.ClearIndex==0?"Off":new DateTime(start,DateTimeKind.Utc).AddMinutes(clearMinutes[opt.ClearIndex]).ToLocalTime().ToString("g");
   MessageBox.Show(this,"Visible visits   "+history.Total+"\nExcluded IDs   "+history.ExcludedCount+"\nOldest dated visit   "+(first==long.MaxValue?"Unknown":new DateTime(first,DateTimeKind.Utc).ToLocalTime().ToString("g"))+"\nNext automatic clear   "+next+"\nLast clear   "+(opt.ClearReason??"No record yet")+"\n\n"+history.folder,"History details");
  }
 }
}
