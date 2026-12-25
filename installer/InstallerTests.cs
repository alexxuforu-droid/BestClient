using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using BestClientSetup;

internal static class InstallerTests {
 static int pass;
 static void Check(bool condition,string label){if(!condition)throw new Exception("FAIL: "+label);Console.WriteLine("PASS "+label);pass++;}
 static bool Refuses(Action a){try{a();return false;}catch(IOException){return true;}catch(UnauthorizedAccessException){return true;}}
 static void FilesExact(Scope scope,Package p){
  foreach(var entry in p.Entries){string path=Safe.Child(scope.Root,entry.Name);Check(File.Exists(path)&&Safe.Sha(path)==entry.Hash&&new FileInfo(path).Length==entry.Size,"installed "+entry.Name+" exact SHA256");}
 }
 static bool NoStaging(Scope s){return !Directory.Exists(s.Parent)||Directory.GetDirectories(s.Parent,".BestClient-Setup-*").Length==0;}
 [STAThread] static int Main(string[] args){
  try{
   if(args.Length!=2)throw new ArgumentException("Supply setup executable and a new fixture folder.");
   string setup=Safe.Full(args[0]),root=Safe.Full(args[1]);if(Directory.Exists(root)||File.Exists(root))throw new IOException("Fixture path must be new.");
   Safe.EnsureDirectory(root);
   var p=new Package(Assembly.LoadFrom(setup));Console.WriteLine("Testing exact embedded installer package "+Safe.Sha(setup));
   string profile=Path.Combine(root,"Profile"),legacy=Path.Combine(root,"PreviousInstallation");
   Safe.EnsureDirectory(profile);Safe.EnsureDirectory(legacy);
   string settings=Safe.Child(profile,"fixture-settings.txt"),old=Safe.Child(legacy,"fixture-previous.exe");
   File.WriteAllText(settings,"existing personal settings");File.WriteAllText(old,"previous installation");
   string settingsHash=Safe.Sha(settings),oldHash=Safe.Sha(old);
   var s=new Scope(Path.Combine(root,"Programs","BestClient"),Path.Combine(root,"StartMenu","BestClient"),Path.Combine(root,"Desktop"),Path.Combine(root,"Startup"),profile,Path.Combine(root,"Registry","Uninstall.txt"));
   var opts=new Options{Quiet=true};
   Installer.Install(s,p,opts,null);
   FilesExact(s,p);Check(File.Exists(Path.Combine(s.Root,Product.Marker)),"program ownership marker installed");
   Check(Links.Owned(s.StartLink,s.App)&&Links.Owned(s.RemoveLink,s.Uninstaller),"native Start menu shortcuts target exact installed binaries");
   Check(!File.Exists(s.DesktopLink)&&!File.Exists(s.StartupLink),"desktop and startup default off");
   string record=File.ReadAllText(s.Record);Check(record.Contains("DisplayName\tBestClient")&&record.Contains("InstallLocation\t"+s.Root)&&record.Contains("QuietUninstallString\t"+Safe.Quote(s.Uninstaller)+" /quiet"),"per-user uninstall registration data");
   Check(NoStaging(s),"successful install removes staging files");
   Check(Safe.Sha(settings)==settingsHash&&Safe.Sha(old)==oldHash,"personal data and previous installation unchanged");
   Installer.Install(s,p,new Options{Desktop=true,Startup=true,Quiet=true},null);
   Check(Links.Owned(s.DesktopLink,s.App)&&Links.Owned(s.StartupLink,s.App),"optional actual desktop/startup links");
   Installer.Install(s,p,new Options{Quiet=true},null);
   Check(Links.Owned(s.DesktopLink,s.App)&&Links.Owned(s.StartupLink,s.App),"silent update preserves prior selections");
   Installer.Install(s,p,new Options{Desktop=false,Startup=false,Quiet=true},null);
   Check(!File.Exists(s.DesktopLink)&&!File.Exists(s.StartupLink),"explicit opt-out removes only owned optional shortcuts");
   // A previous/user-created shortcut is not overwritten or removed.
   Safe.EnsureDirectory(s.DesktopFolder);Links.Create(s.DesktopLink,old,legacy,"Unrelated previous shortcut");
   string foreign=Safe.Sha(s.DesktopLink);
   Check(Refuses(()=>Installer.Install(s,p,new Options{Quiet=true,Desktop=true},null)),"foreign shortcut overwrite refused");
   Check(Safe.Sha(s.DesktopLink)==foreign&&Links.Owned(s.DesktopLink,old),"foreign shortcut preserved bytes");
   // Prove actual file rollback after a first replacement has completed.
   File.AppendAllText(s.App,"fixture mutation");string prior=Safe.Sha(s.App);
   using(var hold=new FileStream(Safe.Child(s.Root,"WebView2Loader.dll"),FileMode.Open,FileAccess.Read,FileShare.Read)){
    Check(Refuses(()=>Installer.Install(s,p,new Options{Quiet=true},null)),"locked destination causes safe install failure");
    Check(Safe.Sha(s.App)==prior,"earlier replaced file restored exactly during rollback");
   }
   Check(NoStaging(s),"failed transaction removed recoverable staging");
   Installer.Install(s,p,new Options{Quiet=true},null);FilesExact(s,p);
   // Program-only uninstall leaves user-owned files, profile and previous app.
   string extra=Safe.Child(s.Root,"personal-note.txt");File.WriteAllText(extra,"not an installed program file");string extraHash=Safe.Sha(extra);
   var removed=Installer.Uninstall(s,null);
   foreach(var entry in p.Entries)Check(!File.Exists(Safe.Child(s.Root,entry.Name)),"uninstalled "+entry.Name);
   Check(!File.Exists(Safe.Child(s.Root,Product.Marker))&&!File.Exists(s.Record),"ownership marker and uninstall registration removed");
   Check(!File.Exists(s.StartLink)&&!File.Exists(s.RemoveLink)&&!File.Exists(s.StartupLink),"owned shortcuts removed");
   Check(File.Exists(s.DesktopLink)&&Safe.Sha(s.DesktopLink)==foreign,"unrelated desktop shortcut preserved");
   Check(removed.PreservedExtraFiles&&Safe.Sha(extra)==extraHash,"unknown program-folder file preserved");
   Check(Safe.Sha(settings)==settingsHash&&Safe.Sha(old)==oldHash,"uninstall preserves personal settings and previous application");
   Check(Refuses(()=>Installer.Install(s,p,new Options{Quiet=true},null)),"refuses occupied unowned program folder");
   Check(NoStaging(s),"uninstall leaves no staging directory");
   // Malicious/invalid manifest names cannot escape the fixed file allowlist.
   string version;
   string bad=p.Text.Replace("BestClient.exe\t","..\\outside.exe\t");
   Check(Refuses(()=>Package.Parse(bad,out version)),"manifest path traversal rejected");
   Check(Refuses(()=>Package.Parse(p.Text+"\nBestClient.exe\t1\t"+new string('0',64),out version)),"duplicate manifest entry rejected");
   Check(Refuses(()=>Installer.ExtractTo(p,profile)),"nonempty extraction refused");
   Check(Safe.Sha(settings)==settingsHash,"nonempty extraction leaves prior file unchanged");
   Console.WriteLine(pass+" checks passed; no production registry/shortcuts/profile/launch accessed.");return 0;
  }catch(Exception e){Console.WriteLine(e);return 1;}
 }
}

