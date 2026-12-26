using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;

namespace Hopline {
 // No WebView types here. Repair runs before the WPF shell is constructed.
 internal static class Startup {
  const string Product="{8E0175EF-A86B-4799-934E-E8C827F5CBED}";
  [DllImport("msi.dll",CharSet=CharSet.Unicode)]static extern int MsiQueryProductState(string product);
  [DllImport("msi.dll",CharSet=CharSet.Unicode)]static extern uint MsiReinstallFeature(string product,string feature,uint mode);
  [DllImport("msi.dll")]static extern int MsiSetInternalUI(int level,IntPtr owner);
  static readonly string[] files={"Microsoft.Web.WebView2.Core.dll","Microsoft.Web.WebView2.Wpf.dll","WebView2Loader.dll"};
  static bool Complete(string root){return files.All(n=>File.Exists(Path.Combine(root,n)));}
  public static bool Ensure(){
   string root=AppDomain.CurrentDomain.BaseDirectory;
   if(Complete(root))return true;
   string installed=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"BestClient Desktop");
   if(!String.Equals(Path.GetFullPath(root).TrimEnd('\\'),installed,StringComparison.OrdinalIgnoreCase)||MsiQueryProductState(Product)!=5)return false;
   int prior=MsiSetInternalUI(2,IntPtr.Zero);
   try{return MsiReinstallFeature(Product,"Desktop",2)==0&&Complete(root);}
   finally{MsiSetInternalUI(prior,IntPtr.Zero);}
  }
 }
 public sealed partial class Shell {
  static int ProbeDesktop(){
   string folder=Path.Combine(Path.GetTempPath(),"BestClient-Probe-"+Guid.NewGuid().ToString("N"));
   try{
    var app=new Application();
    var w=new Shell(folder,true){ShowInTaskbar=false,ShowActivated=false,Opacity=0};
    w.view=3;w.Paint();bool rendered=false;
    w.ContentRendered+=delegate{rendered=w.ActualWidth>0&&w.Content!=null;w.Close();};
    app.Run(w);
    return rendered?0:3;
   }catch{return 4;}
   finally{try{if(Directory.Exists(folder))Directory.Delete(folder,true);}catch{}}
  }
 }
}
