using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

#if UNINSTALLER
[assembly:AssemblyTitle("BestClient Uninstall")]
[assembly:AssemblyDescription("Removes the BestClient program for the current Windows user")]
#else
[assembly:AssemblyTitle("BestClient Setup")]
[assembly:AssemblyDescription("Installs BestClient for the current Windows user")]
#endif
[assembly:AssemblyProduct("BestClient")]
[assembly:AssemblyVersion("8.5.0.0")]
[assembly:AssemblyFileVersion("8.5.0.0")]

namespace BestClientSetup {
 internal static class Program {
  const int Success=0,Cancelled=1602,Failure=1603,Busy=1618;
  [STAThread] static int Main(string[] args){
   Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
   bool quiet=false,worker=false,help=false;string extract=null;int parent=0;
   var options=new Options();
   try{
    for(int i=0;i<args.Length;i++){
     string a=args[i].ToLowerInvariant();
     switch(a){
      case "/quiet":case "/silent":case "--quiet":quiet=true;break;
      case "/desktop":options.Desktop=true;break;
      case "/no-desktop":options.Desktop=false;break;
      case "/startup":options.Startup=true;break;
      case "/no-startup":options.Startup=false;break;
      case "/extract":case "--extract":
       if(++i>=args.Length)throw new ArgumentException("Extraction requires an empty destination folder.");
       extract=args[i];quiet=true;break;
      case "/?":case "/help":case "--help":help=true;break;
      case "--worker":worker=true;break;
      case "--parent":if(++i>=args.Length||!Int32.TryParse(args[i],out parent)||parent<=0)throw new ArgumentException("Invalid uninstall worker.");break;
      default:throw new ArgumentException("Unknown setup option: "+args[i]);
     }
    }
    options.Quiet=quiet;
#if UNINSTALLER
    if(extract!=null||options.Desktop.HasValue||options.Startup.HasValue)throw new ArgumentException("This is the BestClient uninstaller.");
    if(help){MessageBox.Show("BestClient Uninstall\n\nRun without options for confirmation, or use /quiet. Personal data is preserved.","BestClient",MessageBoxButtons.OK,MessageBoxIcon.Information);return Success;}
    if(worker){
     string temp=Safe.Full(Path.GetTempPath()),self=Safe.Full(Assembly.GetExecutingAssembly().Location);
     string name=Path.GetFileNameWithoutExtension(self);Guid id;
     if(!Safe.Same(Path.GetDirectoryName(self),temp)||!name.StartsWith("BestClient-Uninstall-",StringComparison.Ordinal)||
        !Guid.TryParseExact(name.Substring("BestClient-Uninstall-".Length),"N",out id)||parent<=0)
      throw new IOException("Invalid temporary uninstall helper.");
     Safe.RejectLink(self);
     try{using(var p=Process.GetProcessById(parent)){if(!p.WaitForExit(20000))throw new IOException("The uninstall launcher did not exit.");}}catch(ArgumentException){}
    }else if(parent!=0)throw new ArgumentException("Invalid uninstall command.");
    var scope=Scope.Live();
    scope.Check();scope.CheckAppClosed();string previous;Package.ReadOwned(scope.Root,out previous);
    using(var mutex=new Mutex(false,@"Local\BestClient.Setup")){
     bool locked=false;try{try{locked=mutex.WaitOne(worker?5000:0);}catch(AbandonedMutexException){locked=true;}
      if(!locked){if(!quiet)MessageBox.Show("Another BestClient setup is running.","BestClient",MessageBoxButtons.OK,MessageBoxIcon.Warning);return Busy;}
      if(!worker&&!quiet&&MessageBox.Show("Remove BestClient from this Windows account?\n\nYour personal profile, settings and clips will be preserved.", "Uninstall BestClient",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return Cancelled;
      // The installed executable cannot remove its own mapped image. Start a
      // temporary native worker outside the program directory; it waits for
      // this process to exit before touching the installation.
      if(!worker&&Safe.Same(Assembly.GetExecutingAssembly().Location,scope.Uninstaller)){
       string helper=Safe.Child(Path.GetTempPath(),"BestClient-Uninstall-"+Guid.NewGuid().ToString("N")+".exe");
       Safe.RejectLink(helper);File.Copy(Assembly.GetExecutingAssembly().Location,helper,false);
       try{
        string command="--worker --parent "+Process.GetCurrentProcess().Id+(quiet?" /quiet":"");
        var si=new ProcessStartInfo(helper,command){UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden,WorkingDirectory=Path.GetTempPath()};
        using(var proc=Process.Start(si)){if(proc==null)throw new IOException("Windows could not start the uninstall helper.");}
       }catch{try{File.Delete(helper);}catch{}throw;}
       return Success;
      }
      var result=Installer.Uninstall(scope,null);
      if(!quiet){
       string msg="BestClient was removed. Your personal data was preserved.";
       if(result.PreservedExtraFiles)msg+="\n\nAdditional files in the program folder were left untouched.";
       if(!String.IsNullOrEmpty(result.CleanupWarning))msg+="\n\nSome temporary files could not be cleaned automatically.";
       MessageBox.Show(msg,"BestClient",MessageBoxButtons.OK,MessageBoxIcon.Information);
      }
      return Success;
     }finally{if(locked)mutex.ReleaseMutex();}
    }
#else
    if(worker||parent!=0)throw new ArgumentException("Invalid setup command.");
    if(help){MessageBox.Show("BestClient Setup\n\n/quiet installs without an interactive window.\n/desktop and /startup are optional.\n/extract <empty folder> only extracts verified program files; it does not install.","BestClient",MessageBoxButtons.OK,MessageBoxIcon.Information);return Success;}
    var package=new Package(Assembly.GetExecutingAssembly());
    if(extract!=null){Installer.ExtractTo(package,extract);return Success;}
    var scope=Scope.Live();
    using(var mutex=new Mutex(false,@"Local\BestClient.Setup")){
     bool locked=false;try{try{locked=mutex.WaitOne(0);}catch(AbandonedMutexException){locked=true;}
      if(!locked){if(!quiet)MessageBox.Show("Another BestClient setup is running.","BestClient",MessageBoxButtons.OK,MessageBoxIcon.Warning);return Busy;}
      if(quiet){Installer.Install(scope,package,options,null);return Success;}
      using(var form=new SetupForm(scope,package,options)){Application.Run(form);return form.Result;}
     }finally{if(locked)mutex.ReleaseMutex();}
    }
#endif
   }catch(Exception e){
    if(!quiet)MessageBox.Show(e.Message,"BestClient Setup",MessageBoxButtons.OK,MessageBoxIcon.Error);
    return Failure;
   }
#if UNINSTALLER
   finally{
    if(worker){
     // Best effort only. If Windows doesn't allow per-user delayed deletion,
     // the copied helper is in the ordinary Windows temporary folder.
     try{string self=Safe.Full(Assembly.GetExecutingAssembly().Location);string n=Path.GetFileNameWithoutExtension(self);Guid g;
      if(Safe.Same(Path.GetDirectoryName(self),Path.GetTempPath())&&n.StartsWith("BestClient-Uninstall-",StringComparison.Ordinal)&&Guid.TryParseExact(n.Substring("BestClient-Uninstall-".Length),"N",out g))MoveFileEx(self,null,4);
     }catch{}
    }
   }
#endif
  }
#if UNINSTALLER
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
  static extern bool MoveFileEx(string from,string to,int flags);
#endif
 }
#if !UNINSTALLER
 internal sealed class SetupForm : Form {
  readonly Scope scope;readonly Package package;
  readonly CheckBox desktop,startup;readonly Button install,cancel;
  readonly Label status;readonly ProgressBar bar;
  bool running,done;internal int Result=1602;
  static readonly Color Ink=Color.FromArgb(22,31,44),Muted=Color.FromArgb(87,101,118),Paper=Color.FromArgb(247,249,252),Navy=Color.FromArgb(19,31,54);
  static Font F(float size,FontStyle style=FontStyle.Regular){return new Font("Segoe UI",size,style,GraphicsUnit.Point);}
  static Label TextAt(string text,int x,int y,int w,int h,float size,Color color,FontStyle style=FontStyle.Regular){
   return new Label{Text=text,Left=x,Top=y,Width=w,Height=h,Font=F(size,style),ForeColor=color,AutoEllipsis=true,BackColor=Color.Transparent};
  }
  static Button ButtonAt(string text,int x,int y,int w,bool primary){
   var b=new Button{Text=text,Left=x,Top=y,Width=w,Height=38,Font=F(10.0f,FontStyle.Bold),FlatStyle=FlatStyle.Flat,BackColor=primary?Color.FromArgb(34,75,120):Color.White,ForeColor=primary?Color.White:Ink,Cursor=Cursors.Hand};
   b.FlatAppearance.BorderColor=primary?Color.FromArgb(34,75,120):Color.FromArgb(205,214,224);return b;
  }
  Icon BrandIcon(){
   using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("BestClient.Setup.Icon"))
   {if(stream==null)return null;using(var icon=new Icon(stream))return (Icon)icon.Clone();}
  }
  internal SetupForm(Scope s,Package p,Options opt){
   scope=s;package=p;Text="BestClient Setup";StartPosition=FormStartPosition.CenterScreen;
   ClientSize=new Size(570,418);AutoScaleMode=AutoScaleMode.Dpi;FormBorderStyle=FormBorderStyle.FixedDialog;
   MaximizeBox=false;MinimizeBox=false;BackColor=Paper;Font=F(10);
   Icon=BrandIcon();
   var head=new Panel{Left=0,Top=0,Width=570,Height=89,BackColor=Navy};
   if(Icon!=null){var artwork=new PictureBox{Left=24,Top=17,Width=54,Height=54,Image=Icon.ToBitmap(),SizeMode=PictureBoxSizeMode.Zoom};head.Controls.Add(artwork);}
   head.Controls.Add(TextAt("BestClient",95,14,435,36,22,Color.White,FontStyle.Bold));
   head.Controls.Add(TextAt("Desktop setup  •  Current Windows account",97,57,445,22,10,Color.FromArgb(169,196,219)));
   Controls.Add(head);
   Controls.Add(TextAt(File.Exists(Safe.Child(scope.Root,Product.Marker))?"Ready to update":"Ready to install",25,111,510,32,17,Ink,FontStyle.Bold));
   Controls.Add(TextAt("BestClient will be installed without administrator access.",26,151,519,27,10.5f,Muted));
   Controls.Add(TextAt("INSTALLATION FOLDER",26,190,514,20,9,Muted,FontStyle.Bold));
   var location=new TextBox{ReadOnly=true,Text=scope.Root,Left=26,Top=214,Width=516,Height=28,Font=F(9.8f),BackColor=Color.White,BorderStyle=BorderStyle.FixedSingle};Controls.Add(location);
   desktop=new CheckBox{Left=27,Top=254,Width=248,Height=30,Text="Create a desktop shortcut",Font=F(10),Checked=opt.Desktop??Links.Owned(scope.DesktopLink,scope.App),ForeColor=Ink,UseVisualStyleBackColor=true};
   startup=new CheckBox{Left=283,Top=254,Width=263,Height=30,Text="Start with Windows",Font=F(10),Checked=opt.Startup??Links.Owned(scope.StartupLink,scope.App),ForeColor=Ink,UseVisualStyleBackColor=true};
   Controls.Add(desktop);Controls.Add(startup);
   Controls.Add(TextAt("Personal settings and clips are kept separate from program files.",27,296,522,24,9.7f,Muted));
   bar=new ProgressBar{Left=26,Top=328,Width=516,Height=9,Style=ProgressBarStyle.Marquee,MarqueeAnimationSpeed=24,Visible=false};Controls.Add(bar);
   status=TextAt("",26,341,516,28,9.2f,Muted);Controls.Add(status);
   cancel=ButtonAt("Cancel",347,367,92,false);install=ButtonAt("Install",450,367,92,true);
   Controls.Add(cancel);Controls.Add(install);AcceptButton=install;CancelButton=cancel;
   cancel.Click+=delegate{if(!running)Close();};install.Click+=delegate{if(done)Close();else Begin();};
   FormClosing+=delegate(object sender,FormClosingEventArgs e){if(running)e.Cancel=true;};
  }
  void Begin(){
   if(running)return;running=true;done=false;Result=1603;install.Enabled=cancel.Enabled=desktop.Enabled=startup.Enabled=false;bar.Visible=true;status.ForeColor=Muted;
   var opt=new Options{Desktop=desktop.Checked,Startup=startup.Checked};
   var t=new Thread(delegate(){
    try{
     var r=Installer.Install(scope,package,opt,delegate(string msg){BeginInvoke((Action)delegate{status.Text=msg;});});
     BeginInvoke((Action)delegate{Complete(r,null);});
    }catch(Exception e){BeginInvoke((Action)delegate{Complete(null,e);});}
   });t.IsBackground=true;t.SetApartmentState(ApartmentState.STA);t.Start();
  }
  void Complete(InstallResult installed,Exception error){
   running=false;bar.Visible=false;cancel.Enabled=true;install.Enabled=true;
   if(error==null){
    done=true;Result=0;status.Text=String.IsNullOrEmpty(installed.CleanupWarning)?"Installed. Open BestClient from the Start menu.":"Installed. Some temporary setup files remain.";status.ForeColor=Color.FromArgb(30,104,75);
    install.Text="Done";cancel.Visible=false;
   }else{
    status.Text="Installation could not finish. You can retry.";status.ForeColor=Color.FromArgb(154,47,45);
    desktop.Enabled=startup.Enabled=true;install.Text="Retry";
    MessageBox.Show(this,error.Message,"BestClient Setup",MessageBoxButtons.OK,MessageBoxIcon.Error);
   }
  }
 }
#endif
}

