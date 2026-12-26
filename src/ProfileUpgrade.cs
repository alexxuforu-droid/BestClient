using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Web.Script.Serialization;

namespace Hopline {
 // Runs inside the app's single-instance mutex, before History or settings open.
 public static class ProfileUpgrade {
  const string Flag="imported-hopline-v1.txt";
  static readonly string[] files={"settings.txt","island-style.txt","hopline2.json","sessions8.json","field85.json","blocked.bin","excluded.tsv","outcomes.txt"};
  static readonly JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=32000000};
  public static string Prepare(string local,string install){
   if(File.Exists(Path.Combine(install,"portable.flag")))return Path.Combine(install,"Data");
   string source=Path.Combine(local,"Hopline"),parent=Path.Combine(local,"BestClient"),dest=Path.Combine(parent,"Profile");
   if(File.Exists(Path.Combine(dest,Flag))||!Directory.Exists(source))return dest;
   Directory.CreateDirectory(parent);
   foreach(string path in new[]{source,parent,dest})Check(path);
   string[] names=Names(source).ToArray();
   if(!names.Any(n=>File.Exists(Path.Combine(source,n))))return dest;
   string stage=Path.Combine(parent,"Import-"+Guid.NewGuid().ToString("N"));
   Directory.CreateDirectory(stage);
   bool existing=Directory.Exists(dest);
   foreach(string n in names){
    var a=Path.Combine(source,n);var b=Path.Combine(dest,n);Check(a);Check(b);
    if(File.Exists(b)||File.Exists(a))File.Copy(File.Exists(b)?b:a,Path.Combine(stage,n));
   }
   var legacy=new History(source);
   if(existing){
    var current=new History(dest);
    if(current.AllIds().Length>0)MergeHistory(stage,legacy,current);
   }
   foreach(string n in files.Where(n=>n.EndsWith(".json"))){
    string b=Path.Combine(dest,n),a=Path.Combine(source,n),p=Path.Combine(stage,n);
    var old=Read(a);var now=Read(b);
    if(old!=null&&now!=null){Fill(now,old);File.WriteAllText(p,json.Serialize(now));}
    else if(old!=null||now!=null){
     if(!Valid(p))File.WriteAllText(p,json.Serialize(now??old));
    }
   }
   var test=new History(stage);
   if(legacy.AllIds().Any(x=>!test.Seen(x)))throw new IOException("Incomplete profile import.");
   File.WriteAllText(Path.Combine(stage,Flag),DateTime.UtcNow.ToString("o")+"\r\nVisible visits "+test.Total+"\r\nExcluded servers "+test.AllIds().Length);
   if(!existing){Directory.Move(stage,dest);return dest;}
   // Replace individual files atomically, retaining previous versions. A retry is idempotent.
   string backup=Path.Combine(parent,"Before-import-"+Guid.NewGuid().ToString("N"));
   Directory.CreateDirectory(backup);
   foreach(string n in names.Concat(new[]{Flag})){
    var tmp=Path.Combine(stage,n);var path=Path.Combine(dest,n);
    if(!File.Exists(tmp))continue;
    if(File.Exists(path))File.Replace(tmp,path,Path.Combine(backup,n));
    else File.Move(tmp,path);
   }
   Directory.Delete(stage);return dest;
  }
  static IEnumerable<string> Names(string source){
   return files.Concat(files.Where(n=>n.EndsWith(".json")).Select(n=>n+".bak"))
    .Concat(Directory.EnumerateFiles(source,"snap-*.jpg").Select(Path.GetFileName)
    .Where(n=>System.Text.RegularExpressions.Regex.IsMatch(n,@"^snap-[0-9a-f]{32}\.jpg$")));
  }
  public static void Backup(string folder,string archive){
   Check(folder);
   using(var output=new FileStream(archive,FileMode.CreateNew,FileAccess.Write,FileShare.None))
   using(var zip=new System.IO.Compression.ZipArchive(output,System.IO.Compression.ZipArchiveMode.Create)){
    foreach(var n in Names(folder)){
     var path=Path.Combine(folder,n);Check(path);if(!File.Exists(path))continue;
     var entry=zip.CreateEntry(n,System.IO.Compression.CompressionLevel.Fastest);
     using(var src=File.OpenRead(path))using(var dst=entry.Open())src.CopyTo(dst);
    }
   }
  }
  static void Check(string path){
   if((Directory.Exists(path)||File.Exists(path))&&(File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)
    throw new IOException("Linked profile files are not supported.");
  }
  static bool Valid(string p){
   if(!File.Exists(p)||new FileInfo(p).Length>32000000)return false;
   try{return json.DeserializeObject(File.ReadAllText(p)) is Dictionary<string,object>;}
   catch(ArgumentException){return false;}catch(InvalidOperationException){return false;}
  }
  static Dictionary<string,object> Read(string path){
   foreach(string f in new[]{path,path+".bak"})if(Valid(f))return (Dictionary<string,object>)json.DeserializeObject(File.ReadAllText(f));
   if(File.Exists(path)||File.Exists(path+".bak"))throw new IOException("Cannot read "+Path.GetFileName(path)+". Check its backup.");
   return null;
  }
  static void Fill(Dictionary<string,object> dest,Dictionary<string,object> source){
   foreach(var pair in source){
    object x;if(!dest.TryGetValue(pair.Key,out x)||x==null){dest[pair.Key]=pair.Value;continue;}
    var a=x as Dictionary<string,object>;var b=pair.Value as Dictionary<string,object>;
    if(a!=null&&b!=null){Fill(a,b);continue;}
    var first=x as object[];var second=pair.Value as object[];
    if(first==null||second==null||pair.Key=="Defaults"||second.Any(v=>!(v is string)&&!(v is Dictionary<string,object>)))continue;
    var seen=new HashSet<string>();var union=new List<object>();
    foreach(object item in first.Concat(second)){
     var row=item as Dictionary<string,object>;var key=json.Serialize(item);
     if(row!=null&&pair.Key=="radar"&&row.ContainsKey("place"))key="game:"+row["place"];
     if(seen.Add(key))union.Add(item);
    }
    dest[pair.Key]=union.ToArray();
   }
  }
  static void MergeHistory(string stage,History legacy,History current){
   var rows=current.Slice(null,0,int.MaxValue).Concat(legacy.Slice(null,0,int.MaxValue).Where(r=>!current.Seen(r[1])))
    .OrderBy(r=>long.Parse(r[2])).ToList();
   File.WriteAllLines(Path.Combine(stage,"excluded.tsv"),rows.Select(r=>String.Join("\t",r)),Encoding.ASCII);
   using(var output=File.Create(Path.Combine(stage,"blocked.bin"))){
    var ids=new HashSet<string>(current.AllIds().Concat(legacy.AllIds()),StringComparer.OrdinalIgnoreCase);
    ids.ExceptWith(rows.Select(r=>r[1]));
    foreach(string id in ids)output.Write(Guid.Parse(id).ToByteArray(),0,16);
   }
   var target=new History(stage);
   foreach(var row in rows){
    var owner=current.Seen(row[1])?current:legacy;
    var status=owner.Status(row[1]);
    if(status!="From player log"&&target.Status(row[1])!=status&&!target.Mark(row[1],status))throw new IOException("Unable to merge visit results.");
   }
  }
 }
}
