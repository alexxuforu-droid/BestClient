using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32;

namespace BestClientSetup {
 internal static class Product {
  internal const string Name="BestClient",Version="8.5.0.0",Marker=".bestclient-install",RegistryPath=@"Software\Microsoft\Windows\CurrentVersion\Uninstall\BestClientDesktop";
  internal const string ManifestHeader="BestClient installation v1";
  internal static readonly string[] AppFiles={"BestClient.exe","WebView2Loader.dll","Microsoft.Web.WebView2.Core.dll","Microsoft.Web.WebView2.Wpf.dll","OFL.txt","Sora-license.txt","WebView2-license.txt","WebView2-NOTICE.txt"};
  internal static readonly string[] Files={"BestClient.exe","WebView2Loader.dll","Microsoft.Web.WebView2.Core.dll","Microsoft.Web.WebView2.Wpf.dll","OFL.txt","Sora-license.txt","WebView2-license.txt","WebView2-NOTICE.txt","Uninstall.exe"};
  internal const string ResourcePrefix="BestClient.Payload.";
  internal static bool Allowed(string name){foreach(string f in Files)if(String.Equals(f,name,StringComparison.Ordinal))return true;return false;}
 }
 internal static class Safe {
  internal static string Full(string path){
   if(String.IsNullOrWhiteSpace(path))throw new IOException("An installation folder could not be resolved.");
   string full=Path.GetFullPath(path);string root=Path.GetPathRoot(full);
   if(String.Equals(full,root,StringComparison.OrdinalIgnoreCase))return full;
   return full.TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);
  }
  internal static bool Same(string a,string b){try{return String.Equals(Full(a),Full(b),StringComparison.OrdinalIgnoreCase);}catch{return false;}}
  internal static string Child(string root,string name){
   if(String.IsNullOrEmpty(name)||Path.IsPathRooted(name)||name.IndexOfAny(new[]{'\\','/',':'})>=0||name=="."||name=="..")throw new IOException("Invalid package file name.");
   string parent=Full(root),path=Full(Path.Combine(parent,name));
   if(!path.StartsWith(parent+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new IOException("File is outside the installation folder.");
   return path;
  }
  internal static void RejectLink(string path){
   if(File.Exists(path)||Directory.Exists(path)){
    if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new IOException("A symbolic link or redirected installation path was not followed: "+Path.GetFileName(path));
   }
  }
  internal static void SafeParents(string path){
   var d=new DirectoryInfo(Full(path));while(d!=null){RejectLink(d.FullName);d=d.Parent;}
  }
  internal static void EnsureDirectory(string path){SafeParents(path);Directory.CreateDirectory(path);SafeParents(path);}
  internal static string NewStage(string parent){
   EnsureDirectory(parent);string d=Child(parent,".BestClient-Setup-"+Guid.NewGuid().ToString("N"));
   if(Directory.Exists(d)||File.Exists(d))throw new IOException("Could not allocate a private staging folder.");Directory.CreateDirectory(d);RejectLink(d);return d;
  }
  internal static void CleanStage(string path,string parent){
   if(String.IsNullOrEmpty(path)||!Directory.Exists(path))return;
   if(!Same(Path.GetDirectoryName(Full(path)),parent)||!Path.GetFileName(path).StartsWith(".BestClient-Setup-",StringComparison.Ordinal))throw new IOException("Invalid staging folder.");
   SafeParents(path);
   // No recursive deletion. A private staging area owns only its flat files.
   foreach(string f in Directory.GetFiles(path)){RejectLink(f);File.Delete(f);}
   if(Directory.GetFileSystemEntries(path).Length==0)Directory.Delete(path,false);
  }
  internal static void RemoveEmpty(string path){if(Directory.Exists(path)){RejectLink(path);if(Directory.GetFileSystemEntries(path).Length==0)Directory.Delete(path,false);}}
  internal static string Quote(string s){return "\""+s+"\"";}
  internal static string Hex(byte[] b){var sb=new StringBuilder(b.Length*2);foreach(byte v in b)sb.Append(v.ToString("x2",CultureInfo.InvariantCulture));return sb.ToString();}
  internal static string Sha(string path){using(var input=File.OpenRead(path))using(var sha=SHA256.Create())return Hex(sha.ComputeHash(input));}
 }
 internal sealed class Entry {
  internal string Name,Hash;
  internal long Size;
 }
 internal sealed class Package {
  readonly Assembly source;
  internal readonly List<Entry> Entries;
  internal readonly string Version;
  internal string Text {get;private set;}
  internal Package(Assembly a){
   source=a;
   using(var stream=a.GetManifestResourceStream(Product.ResourcePrefix+"Manifest"))
   {if(stream==null||stream.Length>65536)throw new IOException("The setup package manifest is missing or invalid.");
    using(var reader=new StreamReader(stream,Encoding.UTF8,true,1024))Text=reader.ReadToEnd();}
   Entries=Parse(Text,out Version);
   if(Version!=Product.Version)throw new IOException("The setup manifest version does not match this installer.");
  }
  internal static List<Entry> Parse(string text,out string version){
   version=null;var list=new List<Entry>();var used=new HashSet<string>(StringComparer.Ordinal);
   if(text==null||text.Length>65536)throw new IOException("Invalid BestClient installation manifest.");
   using(var r=new StringReader(text)){
    if(r.ReadLine()!=Product.ManifestHeader)throw new IOException("This folder is not a recognized BestClient installation.");
    version=r.ReadLine();System.Version parsed;if(String.IsNullOrEmpty(version)||!System.Version.TryParse(version,out parsed))throw new IOException("Invalid installation version.");
    string line;while((line=r.ReadLine())!=null){
     if(line.Length==0)continue;
     string[] p=line.Split('\t');long size;
     if(p.Length!=3||!Product.Allowed(p[0])||!used.Add(p[0])||!Int64.TryParse(p[1],NumberStyles.None,CultureInfo.InvariantCulture,out size)||size<1||p[2].Length!=64)throw new IOException("Invalid or unexpected package entry.");
     foreach(char ch in p[2])if(!Uri.IsHexDigit(ch))throw new IOException("Invalid package checksum.");
     list.Add(new Entry{Name=p[0],Size=size,Hash=p[2].ToLowerInvariant()});
    }
   }
   if(list.Count!=Product.Files.Length)throw new IOException("The package file list is incomplete.");
   return list;
  }
  internal static List<Entry> ReadOwned(string root,out string version){
   version=null;Safe.SafeParents(root);
   if(!Directory.Exists(root)){return null;}
   string marker=Safe.Child(root,Product.Marker);Safe.RejectLink(marker);
   if(!File.Exists(marker)){
    if(Directory.GetFileSystemEntries(root).Length==0)return null;
    throw new IOException("The installation folder contains files not owned by BestClient Setup. Nothing was changed.");
   }
   var info=new FileInfo(marker);if(info.Length>65536)throw new IOException("Invalid BestClient installation manifest.");
   return Parse(File.ReadAllText(marker,Encoding.UTF8),out version);
  }
  internal void Extract(string stage,Action<string> progress){
   Safe.EnsureDirectory(stage);
   foreach(var f in Entries){
    if(progress!=null)progress("Verifying "+f.Name);
    string path=Safe.Child(stage,f.Name);
    using(var stream=source.GetManifestResourceStream(Product.ResourcePrefix+f.Name)){
     if(stream==null||stream.Length!=f.Size)throw new IOException("Package entry is incomplete: "+f.Name);
     using(var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None)){stream.CopyTo(output);output.Flush(true);}
    }
    if(new FileInfo(path).Length!=f.Size||Safe.Sha(path)!=f.Hash)throw new IOException("Package checksum mismatch: "+f.Name);
   }
  }
  internal long Size {get{long n=0;foreach(var e in Entries)n+=e.Size;return n;}}
 }
 internal sealed class Scope {
  internal readonly string Root,StartFolder,DesktopFolder,StartupFolder,Profile,Record;
  internal readonly bool Fixture;
  internal Scope(string root,string start,string desktop,string startup,string profile,string record){
   Root=Safe.Full(root);StartFolder=Safe.Full(start);DesktopFolder=Safe.Full(desktop);StartupFolder=Safe.Full(startup);Profile=Safe.Full(profile);Record=record==null?null:Safe.Full(record);Fixture=Record!=null;
   if(Safe.Same(Root,Profile))throw new IOException("Program and personal data folders must remain separate.");
  }
  internal static Scope Live(){
   string local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
   string start=Environment.GetFolderPath(Environment.SpecialFolder.Programs),desktop=Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),startup=Environment.GetFolderPath(Environment.SpecialFolder.Startup);
   if(String.IsNullOrWhiteSpace(local)||String.IsNullOrWhiteSpace(start)||String.IsNullOrWhiteSpace(desktop)||String.IsNullOrWhiteSpace(startup))throw new IOException("Windows user folders are unavailable.");
   return new Scope(Path.Combine(local,"Programs",Product.Name),Path.Combine(start,Product.Name),desktop,startup,Path.Combine(local,Product.Name,"Profile"),null);
  }
  internal string App {get{return Safe.Child(Root,"BestClient.exe");}}
  internal string Uninstaller {get{return Safe.Child(Root,"Uninstall.exe");}}
  internal string StartLink {get{return Safe.Child(StartFolder,Product.Name+".lnk");}}
  internal string RemoveLink {get{return Safe.Child(StartFolder,"Uninstall "+Product.Name+".lnk");}}
  internal string DesktopLink {get{return Safe.Child(DesktopFolder,Product.Name+".lnk");}}
  internal string StartupLink {get{return Safe.Child(StartupFolder,Product.Name+".lnk");}}
  internal string Parent {get{return Path.GetDirectoryName(Root);}}
  internal void Check(){
   Safe.SafeParents(Root);
   if(Safe.Same(Root,Path.GetPathRoot(Root))||Safe.Same(Root,Parent))throw new IOException("Unsafe install path.");
   if(!Fixture&&!Environment.Is64BitOperatingSystem)throw new IOException("BestClient requires 64-bit Windows.");
  }
  internal void CheckAppClosed(){
   if(Fixture)return;
   foreach(var p in Process.GetProcessesByName("BestClient")){
    try{if(Safe.Same(p.MainModule.FileName,App))throw new IOException("BestClient is running. Close it and retry; setup will not close it for you.");}
    catch(System.ComponentModel.Win32Exception){}catch(InvalidOperationException){}finally{p.Dispose();}
   }
  }
 }
 internal static class Links {
  static object Invoke(object obj,string name,BindingFlags flags,params object[] args){return obj.GetType().InvokeMember(name,flags,null,obj,args,CultureInfo.InvariantCulture);}
  static void Release(object obj){if(obj!=null&&Marshal.IsComObject(obj))Marshal.FinalReleaseComObject(obj);}
  static object Shell(){Type t=Type.GetTypeFromProgID("WScript.Shell");if(t==null)throw new IOException("Windows shortcut support is unavailable.");return Activator.CreateInstance(t);}
  internal static string Target(string path){
   if(!File.Exists(path))return null;Safe.RejectLink(path);
   object shell=null,link=null;try{shell=Shell();link=Invoke(shell,"CreateShortcut",BindingFlags.InvokeMethod,path);return Convert.ToString(Invoke(link,"TargetPath",BindingFlags.GetProperty),CultureInfo.InvariantCulture);}
   finally{Release(link);Release(shell);}
  }
  internal static bool Owned(string path,string target){return File.Exists(path)&&Safe.Same(Target(path),target);}
  internal static void Create(string path,string target,string work,string label){
   object shell=null,link=null;try{
    shell=Shell();link=Invoke(shell,"CreateShortcut",BindingFlags.InvokeMethod,path);
    Invoke(link,"TargetPath",BindingFlags.SetProperty,target);Invoke(link,"WorkingDirectory",BindingFlags.SetProperty,work);
    Invoke(link,"Description",BindingFlags.SetProperty,label);Invoke(link,"IconLocation",BindingFlags.SetProperty,target+",0");
    Invoke(link,"Save",BindingFlags.InvokeMethod);
   }finally{Release(link);Release(shell);}
   if(!File.Exists(path)||!Owned(path,target))throw new IOException("Windows did not create the expected shortcut.");
  }
 }
 internal sealed class RegistryValue {
  internal object Data;internal RegistryValueKind Kind;
  internal RegistryValue(object data,RegistryValueKind kind){Data=data;Kind=kind;}
 }
 internal sealed class Registration {
  readonly Scope scope;
  internal Registration(Scope s){scope=s;}
  internal Dictionary<string,RegistryValue> Read(){
   var d=new Dictionary<string,RegistryValue>(StringComparer.OrdinalIgnoreCase);
   if(scope.Fixture){
    if(!File.Exists(scope.Record))return d;Safe.RejectLink(scope.Record);
    foreach(string line in File.ReadAllLines(scope.Record)){int i=line.IndexOf('\t');if(i>0)d[line.Substring(0,i)]=new RegistryValue(line.Substring(i+1),RegistryValueKind.String);}
    return d;
   }
   using(var key=Registry.CurrentUser.OpenSubKey(Product.RegistryPath)){
    if(key==null)return d;if(key.SubKeyCount!=0)throw new IOException("An unrelated registry entry uses the BestClient installation name.");
    foreach(string name in key.GetValueNames())d[name]=new RegistryValue(key.GetValue(name,null,RegistryValueOptions.DoNotExpandEnvironmentNames),key.GetValueKind(name));
   }
   return d;
  }
  internal void Validate(Dictionary<string,RegistryValue> values){
   if(values.Count==0)return;RegistryValue v;
   if(!values.TryGetValue("InstallLocation",out v)||!Safe.Same(Convert.ToString(v.Data),scope.Root))throw new IOException("An existing BestClient uninstall registration belongs to another installation. Nothing was changed.");
  }
  internal void Write(Dictionary<string,RegistryValue> values){
   if(scope.Fixture){
    if(values.Count==0){if(File.Exists(scope.Record)){Safe.RejectLink(scope.Record);File.Delete(scope.Record);}return;}
    Safe.EnsureDirectory(Path.GetDirectoryName(scope.Record));Safe.RejectLink(scope.Record);
    var lines=new List<string>();foreach(var x in values)lines.Add(x.Key+"\t"+Convert.ToString(x.Value.Data,CultureInfo.InvariantCulture));
    File.WriteAllLines(scope.Record,lines.ToArray(),new UTF8Encoding(false));return;
   }
   if(values.Count==0){Registry.CurrentUser.DeleteSubKey(Product.RegistryPath,false);return;}
   using(var key=Registry.CurrentUser.CreateSubKey(Product.RegistryPath)){
    if(key==null)throw new IOException("Windows could not create the per-user uninstall registration.");
    foreach(string name in key.GetValueNames())if(!values.ContainsKey(name))key.DeleteValue(name,false);
    foreach(var x in values)key.SetValue(x.Key,x.Value.Data,x.Value.Kind);
   }
  }
  internal Dictionary<string,RegistryValue> New(long bytes){
   var d=new Dictionary<string,RegistryValue>(StringComparer.OrdinalIgnoreCase);
   Action<string,string> set=(k,v)=>d[k]=new RegistryValue(v,RegistryValueKind.String);
   Action<string,int> dw=(k,v)=>d[k]=new RegistryValue(v,RegistryValueKind.DWord);
   set("DisplayName",Product.Name);set("DisplayVersion",Product.Version);set("InstallLocation",scope.Root);
   set("DisplayIcon",Safe.Quote(scope.App)+",0");set("UninstallString",Safe.Quote(scope.Uninstaller));set("QuietUninstallString",Safe.Quote(scope.Uninstaller)+" /quiet");
   set("InstallDate",DateTime.Now.ToString("yyyyMMdd",CultureInfo.InvariantCulture));
   dw("EstimatedSize",(int)Math.Min(Int32.MaxValue,(bytes+1023)/1024));dw("NoModify",1);dw("NoRepair",1);
   return d;
  }
 }
 internal sealed class FileTransaction {
  sealed class Change{internal string Dest,Backup;internal bool Had,Applied;}
  readonly string stage;readonly List<Change> changes=new List<Change>();int seq;
  internal FileTransaction(string s){stage=s;}
  string Backup(){return Safe.Child(stage,"backup-"+(++seq).ToString("D4",CultureInfo.InvariantCulture));}
  internal void Put(string source,string dest){
   Safe.EnsureDirectory(Path.GetDirectoryName(dest));Safe.RejectLink(dest);Safe.RejectLink(source);
   if(Directory.Exists(dest))throw new IOException("An installation file is blocked by a folder.");
   var c=new Change{Dest=dest,Had=File.Exists(dest),Backup=Backup()};changes.Add(c);
   bool sameVolume=String.Equals(Path.GetPathRoot(source),Path.GetPathRoot(dest),StringComparison.OrdinalIgnoreCase);
   if(sameVolume){
    if(c.Had){File.Replace(source,dest,c.Backup,true);c.Applied=true;}
    else{File.Move(source,dest);c.Applied=true;}
   }else{
    // Redirected user shortcut folders may be on another volume. Preserve
    // the original first, and keep it available for rollback during copy.
    if(c.Had)File.Copy(dest,c.Backup,false);c.Applied=true;File.Copy(source,dest,c.Had);
   }
  }
  internal void Delete(string dest){
   Safe.RejectLink(dest);if(!File.Exists(dest))return;
   var c=new Change{Dest=dest,Had=true,Backup=Backup()};changes.Add(c);
   File.Move(dest,c.Backup);c.Applied=true;
  }
  internal string Rollback(){
   var errors=new List<string>();
   for(int i=changes.Count-1;i>=0;i--){
    var c=changes[i];try{
     // If a Windows replace fault created a backup before returning an
     // exception, that backup also counts as a recoverable original.
     if(c.Had&&File.Exists(c.Backup)){
      if(String.Equals(Path.GetPathRoot(c.Backup),Path.GetPathRoot(c.Dest),StringComparison.OrdinalIgnoreCase)){
       if(File.Exists(c.Dest))File.Replace(c.Backup,c.Dest,null,true);else File.Move(c.Backup,c.Dest);
      }else{File.Copy(c.Backup,c.Dest,true);File.Delete(c.Backup);}
     }else if(c.Applied&&!c.Had&&File.Exists(c.Dest))File.Delete(c.Dest);
    }catch(Exception e){errors.Add(Path.GetFileName(c.Dest)+": "+e.Message);}
   }return String.Join("; ",errors.ToArray());
  }
 }
 internal sealed class Options {
  internal bool? Desktop,Startup;internal bool Quiet;
 }
 internal sealed class InstallResult {
  internal bool PreservedExtraFiles;
  internal string CleanupWarning;
 }
 internal static class Installer {
  static void Report(Action<string> p,string s){if(p!=null)p(s);}
  static void PreflightLink(string path,string target,bool desired){
   if(desired&&File.Exists(path)&&!Links.Owned(path,target))throw new IOException("An existing shortcut named "+Path.GetFileName(path)+" points elsewhere. Setup will not overwrite it.");
  }
  static void Link(FileTransaction t,string stage,string path,string target,string root,string label,bool wanted,int n){
   if(wanted){string tmp=Safe.Child(stage,"link-"+n.ToString(CultureInfo.InvariantCulture)+".lnk");Links.Create(tmp,target,root,label);t.Put(tmp,path);}
   else if(Links.Owned(path,target))t.Delete(path);
  }
  static void FinishStage(string stage,Scope s,InstallResult result){
   try{Safe.CleanStage(stage,s.Parent);}catch(Exception e){result.CleanupWarning=e.Message;}
  }
  static Exception Fail(Exception cause,string rollback,string stage){
   if(!String.IsNullOrEmpty(rollback))return new IOException(cause.Message+" Rollback could not restore every file: "+rollback+". Recovery files were retained in "+stage+".",cause);
   return cause;
  }
  internal static InstallResult Install(Scope scope,Package package,Options options,Action<string> progress){
   scope.Check();scope.CheckAppClosed();string previousVersion;var previous=Package.ReadOwned(scope.Root,out previousVersion);
   var reg=new Registration(scope);var oldReg=reg.Read();reg.Validate(oldReg);
   bool desktop=options.Desktop??Links.Owned(scope.DesktopLink,scope.App),startup=options.Startup??Links.Owned(scope.StartupLink,scope.App);
   PreflightLink(scope.StartLink,scope.App,true);PreflightLink(scope.RemoveLink,scope.Uninstaller,true);PreflightLink(scope.DesktopLink,scope.App,desktop);PreflightLink(scope.StartupLink,scope.App,startup);
   string stage=Safe.NewStage(scope.Parent);var tx=new FileTransaction(stage);bool registered=false;bool fresh=previous==null;
   var result=new InstallResult();
   try{
    Report(progress,"Checking embedded application package");package.Extract(stage,progress);
    Safe.EnsureDirectory(scope.Root);scope.CheckAppClosed();
    // Only the explicit program manifest is installed, never user profiles.
    foreach(var entry in package.Entries){Report(progress,"Installing "+entry.Name);tx.Put(Safe.Child(stage,entry.Name),Safe.Child(scope.Root,entry.Name));}
    string marker=Safe.Child(stage,Product.Marker);File.WriteAllText(marker,package.Text,new UTF8Encoding(false));tx.Put(marker,Safe.Child(scope.Root,Product.Marker));
    Report(progress,"Creating Windows shortcuts");
    Link(tx,stage,scope.StartLink,scope.App,scope.Root,"Open BestClient",true,1);
    Link(tx,stage,scope.RemoveLink,scope.Uninstaller,scope.Root,"Uninstall BestClient",true,2);
    Link(tx,stage,scope.DesktopLink,scope.App,scope.Root,"Open BestClient",desktop,3);
    Link(tx,stage,scope.StartupLink,scope.App,scope.Root,"Open BestClient",startup,4);
    Report(progress,"Registering BestClient in Windows");
    registered=true;reg.Write(reg.New(package.Size));
   }catch(Exception e){
    string rollback=tx.Rollback();
    if(registered)try{reg.Write(oldReg);}catch(Exception re){rollback+=" "+re.Message;}
    if(fresh)try{Safe.RemoveEmpty(scope.Root);Safe.RemoveEmpty(scope.StartFolder);}catch(Exception re){rollback+=" "+re.Message;}
    if(String.IsNullOrWhiteSpace(rollback))FinishStage(stage,scope,result);
    throw Fail(e,rollback.Trim(),stage);
   }
   FinishStage(stage,scope,result);Report(progress,"BestClient is installed");return result;
  }
  internal static InstallResult Uninstall(Scope scope,Action<string> progress){
   scope.Check();scope.CheckAppClosed();string version;var installed=Package.ReadOwned(scope.Root,out version);
   var reg=new Registration(scope);var oldReg=reg.Read();reg.Validate(oldReg);
   var result=new InstallResult();string stage=Safe.NewStage(scope.Parent);var tx=new FileTransaction(stage);bool registered=false;
   try{
    Report(progress,"Removing installed program files");
    if(installed!=null)foreach(var entry in installed)tx.Delete(Safe.Child(scope.Root,entry.Name));
    if(installed!=null)tx.Delete(Safe.Child(scope.Root,Product.Marker));
    Report(progress,"Removing owned shortcuts");
    if(Links.Owned(scope.StartLink,scope.App))tx.Delete(scope.StartLink);
    if(Links.Owned(scope.RemoveLink,scope.Uninstaller))tx.Delete(scope.RemoveLink);
    if(Links.Owned(scope.DesktopLink,scope.App))tx.Delete(scope.DesktopLink);
    if(Links.Owned(scope.StartupLink,scope.App))tx.Delete(scope.StartupLink);
    registered=true;reg.Write(new Dictionary<string,RegistryValue>());
   }catch(Exception e){
    string rollback=tx.Rollback();
    if(registered)try{reg.Write(oldReg);}catch(Exception re){rollback+=" "+re.Message;}
    if(String.IsNullOrWhiteSpace(rollback))FinishStage(stage,scope,result);
    throw Fail(e,rollback.Trim(),stage);
   }
   FinishStage(stage,scope,result);
   try{Safe.RemoveEmpty(scope.StartFolder);Safe.RemoveEmpty(scope.Root);}catch(Exception e){result.CleanupWarning=e.Message;}
   result.PreservedExtraFiles=Directory.Exists(scope.Root);
   Report(progress,"BestClient program removed; personal data was preserved");return result;
  }
  internal static void ExtractTo(Package package,string directory){
   string dir=Safe.Full(directory);Safe.SafeParents(dir);
   if(Directory.Exists(dir)&&Directory.GetFileSystemEntries(dir).Length!=0)throw new IOException("Choose an empty extraction folder.");
   if(Safe.Same(dir,Path.GetPathRoot(dir)))throw new IOException("Choose a dedicated extraction folder.");
   string parent=Path.GetDirectoryName(dir);if(!Directory.Exists(parent))throw new IOException("The extraction folder's parent must already exist.");
   Safe.EnsureDirectory(dir);string stage=Safe.NewStage(dir);
   bool keepRecovery=false;
   try{
    package.Extract(stage,null);Safe.EnsureDirectory(dir);
    var tx=new FileTransaction(stage);try{foreach(var entry in package.Entries)tx.Put(Safe.Child(stage,entry.Name),Safe.Child(dir,entry.Name));}
    catch(Exception e){string rollback=tx.Rollback();if(!String.IsNullOrEmpty(rollback)){keepRecovery=true;throw new IOException("Extraction rollback was incomplete: "+rollback+". Recovery files remain in "+stage+".",e);}throw;}
   }finally{if(!keepRecovery)try{Safe.CleanStage(stage,dir);}catch{}}
  }
 }
}

