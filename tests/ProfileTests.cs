using System;
using System.IO;
using System.Linq;
using System.Threading;
using Hopline;
class ProfileTests {
 static void Check(bool yes,string message){if(!yes)throw new Exception(message);Console.WriteLine("PASS "+message);}
 static string Root(){string p=Path.Combine(Path.GetTempPath(),"BestClient-test-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(p);return p;}
 static string Id(){return Guid.NewGuid().ToString();}
 static void Main(){
  var local=Root();var old=Path.Combine(local,"Hopline");var h=new History(old);
  var hidden=Id();var visible=Id();h.Reserve("12",hidden);h.ClearVisible();h.Reserve("15",visible);h.Mark(visible,"Connected");
  File.WriteAllText(Path.Combine(old,"hopline2.json"),"{\"Theme\":2,\"Fav\":[\"1\"],\"Defaults\":[0,1,1,2,2]}");
  File.WriteAllText(Path.Combine(old,"island-style.txt"),"Orbital");
  File.WriteAllText(Path.Combine(old,"ignore.exe"),"ignored");
  var snap=Directory.GetFiles(old).ToDictionary(x=>x,x=>File.ReadAllBytes(x));
  File.WriteAllText(Path.Combine(local,"portable.flag"),"");
  Check(ProfileUpgrade.Prepare(local,local)==Path.Combine(local,"Data")&&!Directory.Exists(Path.Combine(local,"BestClient")),"portable isolation");
  File.Delete(Path.Combine(local,"portable.flag"));
  var dest=ProfileUpgrade.Prepare(local,local);var copy=new History(dest);
  Check(copy.Total==1&&copy.Status(visible)=="Connected"&&copy.Seen(hidden)&&copy.Slice(null,0,1).First()[2]==h.Slice(null,0,1).First()[2],"visible visits, exact dates, outcomes and hidden IDs");
  Check(!File.Exists(Path.Combine(dest,"ignore.exe"))&&File.ReadAllText(Path.Combine(dest,"island-style.txt"))=="Orbital","allowlist and island");
  Check(snap.All(k=>k.Value.SequenceEqual(File.ReadAllBytes(k.Key))),"original intact");
  var zip=Path.Combine(local,"backup.zip");
  ProfileUpgrade.Backup(dest,zip);
  using(var z=new System.IO.Compression.ZipArchive(File.OpenRead(zip))){
   Check(z.GetEntry("excluded.tsv")!=null&&z.GetEntry("hopline2.json")!=null&&z.GetEntry("ignore.exe")==null,"profile backup");
  }
  var csv=Path.Combine(local,"visits.csv");copy.ExportCsv(csv);
  Check(File.ReadAllLines(csv).Length==2&&File.ReadAllText(csv).Contains(visible)&&!File.ReadAllText(csv).Contains(hidden),"export excludes cleared IDs");
  copy.ClearVisible();ProfileUpgrade.Prepare(local,local);Check(new History(dest).Total==0,"no resurrection after user clear");
  string local2=Root(),legacy=Path.Combine(local2,"Hopline"),target=Path.Combine(local2,"BestClient","Profile");
  var other=new History(legacy);var current=new History(target);
  var v=Id();var w=Id();var matched=Id();other.Reserve("1",hidden);other.ClearVisible();other.Reserve("1",v);other.Mark(v,"Connected");other.Reserve("2",matched);
  current.Reserve("3",matched);current.ClearVisible();current.Reserve("4",w);current.Mark(w,"Unconfirmed");
  File.WriteAllText(Path.Combine(legacy,"hopline2.json.bak"),"{\"Theme\":1,\"Fav\":[\"1\"],\"ClipKey\":121}");
  File.WriteAllText(Path.Combine(legacy,"hopline2.json"),"{");
  File.WriteAllText(Path.Combine(target,"hopline2.json"),"{\"Theme\":3,\"Fav\":[\"2\"]}");
  ProfileUpgrade.Prepare(local2,local2);
  var result=new History(target);
  Check(result.Total==2&&result.AllIds().Length==4&&result.Seen(matched)&&result.Status(v)=="Connected"&&result.Status(w)=="Unconfirmed","merge deduplication and clear priority");
  var options=File.ReadAllText(Path.Combine(target,"hopline2.json"));
  Check(options.Contains("\"Theme\":3")&&options.Contains("\"ClipKey\":121")&&options.Contains("[\"2\",\"1\"]"),"settings priority, backup recovery, combined favorites");
  File.Delete(Path.Combine(target,"imported-hopline-v1.txt"));ProfileUpgrade.Prepare(local2,local2);
  Check(new History(target).Total==2&&File.ReadAllText(Path.Combine(target,"hopline2.json"))==options,"recovery before marker");
  var local3=Root();var broken=Directory.CreateDirectory(Path.Combine(local3,"Hopline"));
  File.WriteAllBytes(Path.Combine(broken.FullName,"blocked.bin"),new byte[]{1});
  bool failed=false;try{ProfileUpgrade.Prepare(local3,local3);}catch(IOException){failed=true;}
  Check(failed&&!Directory.Exists(Path.Combine(local3,"BestClient","Profile")),"damaged history stops import without committing");
  var fresh=Root();var before=new History(fresh);var extra=Id();before.Reserve("12",extra);
  var prefs=Path.Combine(fresh,"hopline2.json");File.WriteAllText(prefs,"{\"Theme\":1}");
  string digest;var report=ProfileUpgrade.Preview(fresh,zip,out digest);
  Check(report.Contains("1 new visible")&&report.Contains("2 new exclusions")&&new History(fresh).Total==1,"restore preview is read only");
  bool refused=false;
  try{ProfileUpgrade.QueueRestore(fresh,zip,"wrong");}catch(IOException){refused=true;}
  Check(refused&&!File.Exists(Path.Combine(fresh,"restore.pending")),"reject swapped backup");
  ProfileUpgrade.QueueRestore(fresh,zip,digest);
  bool blocked=false;using(var held=File.Open(prefs,FileMode.Open,FileAccess.Read,FileShare.Read)){
   try{ProfileUpgrade.Resume(fresh);}catch(IOException){blocked=true;}
  }
  Check(blocked&&Directory.Exists(Path.Combine(fresh,"restore.ready")),"file lock interrupts publish safely");
  ProfileUpgrade.Resume(fresh);ProfileUpgrade.Resume(fresh);
  var restored=new History(fresh);
  Check(restored.Total==2&&restored.Seen(extra)&&restored.Seen(hidden)&&restored.Status(visible)=="Connected"&&File.ReadAllText(prefs).Contains("\"Theme\":2"),"resume interrupted restore and keep exclusions");
  string safety=Directory.GetFiles(fresh,"Before-restore-*.zip").Single();
  ProfileUpgrade.Preview(fresh,safety,out digest);ProfileUpgrade.QueueRestore(fresh,safety,digest);ProfileUpgrade.Resume(fresh);
  Check(File.ReadAllText(prefs).Contains("\"Theme\":1")&&new History(fresh).ExcludedCount==3,"safety copy restores preferences without losing IDs");
  var tampered=Path.Combine(local,"changed.zip");File.Copy(zip,tampered);
  using(var z=new System.IO.Compression.ZipArchive(File.Open(tampered,FileMode.Open),System.IO.Compression.ZipArchiveMode.Update)){
   z.GetEntry("hopline2.json").Delete();using(var writer=new StreamWriter(z.CreateEntry("hopline2.json").Open()))writer.Write("{}");
  }
  refused=false;try{ProfileUpgrade.Preview(fresh,tampered,out digest);}catch(InvalidDataException){refused=true;}
  Check(refused,"reject altered backup");
  string unsafeZip=Path.Combine(local,"outside.zip");
  using(var z=new System.IO.Compression.ZipArchive(File.Create(unsafeZip),System.IO.Compression.ZipArchiveMode.Create)){z.CreateEntry("../settings.txt");}
  refused=false;try{ProfileUpgrade.Preview(fresh,unsafeZip,out digest);}catch(InvalidDataException){refused=true;}
  Check(refused,"reject unexpected entry");
  File.WriteAllText(prefs+".writing","{");ProfileUpgrade.RecoverWrites(fresh);
  Check(File.ReadAllText(prefs).Contains("\"Theme\":1")&&!File.Exists(prefs+".writing"),"preserve last committed write");
  File.WriteAllText(prefs,"{");File.WriteAllText(prefs+".bak","{\"Theme\":3}");ProfileUpgrade.RecoverWrites(fresh);
  Check(File.ReadAllText(prefs).Contains("\"Theme\":3"),"recover damaged settings at startup");
  string vacant=Root();var pending=Path.Combine(vacant,"sessions8.json");
  File.WriteAllText(pending+".writing","{\"elapsed\":42}");ProfileUpgrade.RecoverWrites(vacant);
  Check(File.ReadAllText(pending).Contains("42"),"recover first interrupted checkpoint");
  for(int n=0;n<100;n++)if(Browser.FitsLobby(n,5,20)!=(n>=5&&n<=20))throw new Exception("player range");
  Check(Browser.FitsLobby(0,0,0)&&!Browser.FitsLobby(1,2,0),"lobby limits and off mode");
  var blank=Root();Check(!Directory.Exists(ProfileUpgrade.Prepare(blank,blank)),"empty fresh start");
 }
}
