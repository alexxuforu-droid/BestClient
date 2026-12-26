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

 using System.Net;
 using System.Net.Sockets;
 public class Passport95{
  public Portable8 prefs;
  public Dictionary<string,string> tools,collections;
  public static byte[] Seal(byte[] input,string password,bool open){
   if(password.Length<12||input.Length>33000000||open&&input.Length<80)throw new InvalidDataException();
   byte[] salt=new byte[16];if(open)Buffer.BlockCopy(input,0,salt,0,16);else using(var rng=RandomNumberGenerator.Create())rng.GetBytes(salt);
   using(var k=new Rfc2898DeriveBytes(password,salt,600000,HashAlgorithmName.SHA256))
   using(var aes=Aes.Create()){
    aes.Key=k.GetBytes(32);
    using(var auth=new HMACSHA256(k.GetBytes(32))){
     if(open){
      int n=input.Length-32;var tag=auth.ComputeHash(input,0,n);int diff=0;for(int i=0;i<32;i++)diff|=tag[i]^input[n+i];if(diff!=0)throw new InvalidDataException();
      aes.IV=input.Skip(16).Take(16).ToArray();using(var d=aes.CreateDecryptor())return d.TransformFinalBlock(input,32,n-32);
     }
     aes.GenerateIV();using(var e=aes.CreateEncryptor()){
      var cipher=e.TransformFinalBlock(input,0,input.Length);byte[] result=new byte[64+cipher.Length];
      Buffer.BlockCopy(salt,0,result,0,16);Buffer.BlockCopy(aes.IV,0,result,16,16);Buffer.BlockCopy(cipher,0,result,32,cipher.Length);
      Buffer.BlockCopy(auth.ComputeHash(result,0,result.Length-32),0,result,result.Length-32,32);return result;
     }
    }
   }
  }
  public static bool Carry(string s){return new[]{"kit.","wiki.","units.","sim.","map.","circle.","region.","avoid.","phrases","calc","goal"}.Any(k=>s.StartsWith(k,StringComparison.Ordinal));}
 }
 public static class Pair95{
  // Fixed version 4-L byte mode, mask zero. Four white modules on all sides.
  static int Mul(int x,int y){int z=0;for(;y!=0;y>>=1){if((y&1)!=0)z^=x;x=(x<<1)^((x&128)==0?0:285);}return z;}
  public static byte[] Matrix(string address){
   var bytes=Encoding.ASCII.GetBytes(address);if(bytes.Length>78)throw new ArgumentException();
   int[] data=new int[100];int pos=0;Action<int,int> put=(value,count)=>{while(count-->0){data[pos/8]|=((value>>count)&1)<<(7-pos%8);pos++;}};
   put(4,4);put(bytes.Length,8);foreach(byte v in bytes)put(v,8);put(0,4);for(int i=0;pos<640;i++)put(i%2==0?236:17,8);
   int[] gen=new int[21];gen[0]=1;int root=1;
   for(int i=0;i<20;i++){for(int j=i+1;j>0;j--)gen[j]^=Mul(gen[j-1],root);root=Mul(root,2);}
   for(int i=0;i<80;i++){int v=data[i]^data[80];for(int j=0;j<20;j++)data[80+j]=(j==19?0:data[81+j])^Mul(v,gen[j+1]);}
   var m=new byte[41*41];var taken=new bool[33,33];
   Action<int,int,bool> set=(x,y,dark)=>{if(x>=0&&y>=0&&x<33&&y<33){taken[x,y]=true;m[(y+4)*41+x+4]=(byte)(dark?1:0);}};
   for(int i=0;i<33;i++){set(6,i,i%2==0);set(i,6,i%2==0);}
   foreach(int k in new[]{0,1,2})for(int y=-4;y<=4;y++)for(int x=-4;x<=4;x++){
    int d=Math.Max(Math.Abs(y),Math.Abs(x));set((k==1?29:3)+x,(k==2?29:3)+y,d!=2&&d!=4);
   }
   for(int y=-2;y<=2;y++)for(int x=-2;x<=2;x++)set(26+x,26+y,Math.Max(Math.Abs(x),Math.Abs(y))!=1);
   for(int i=0;i<15;i++){
    bool v=((0x77c4>>i)&1)!=0;
    if(i<8)set(8,i<6?i:i+1,v);else set(i==8?7:14-i,8,v);
    if(i<8)set(32-i,8,v);else set(8,18+i,v);
   }
   set(8,25,true);pos=0;
   for(int right=32;right>=1;right-=2){
    if(right==6)right--;
    for(int j=0;j<33;j++)for(int a=0;a<2;a++){
     int x=right-a,y=((right+1)&2)==0?32-j:j;if(taken[x,y])continue;
     bool v=pos<800&&((data[pos/8]>>(7-pos%8))&1)!=0;set(x,y,v^((x+y)%2==0));pos++;
    }
   }return m;
  }
  public static Image QR(string url){
   var pixels=Matrix(url);var raw=pixels.Select(x=>(byte)(x==1?0:255)).ToArray();
   var image=new Image{Source=BitmapSource.Create(41,41,96,96,PixelFormats.Gray8,null,raw,41),Width=205,Height=205};
   RenderOptions.SetBitmapScalingMode(image,BitmapScalingMode.NearestNeighbor);return image;
  }
 }
 public sealed partial class Shell{
  void PassportPanel95(StackPanel b){
   var p=new PasswordBox{Width=240,Height=32,MaxLength=256};var state=Wrap("");
   Section85(b,"Passport",Wrap("Save an encrypted copy to a folder you sync. Merge it manually on another PC. Includes exclusions, favorites, folders, portable preferences and workshop notes. No login, private links or image files. Use at least 12 characters."),
    Row(Label85("Passphrase",p),Do9("Save copy",()=>PassportIO95(false,p,state)),Do9("Merge copy",()=>PassportIO95(true,p,state))),state);
  }
  bool passportBusy95;
  async void PassportIO95(bool read,PasswordBox p,TextBlock state){
   if(passportBusy95||preview)return;
   string pass=p.Password;if(pass.Length<12){state.Text="Use a longer passphrase.";return;}
   string file;if(read)file=Pick95("Passport|*.bcp");else{var dialog=new Microsoft.Win32.SaveFileDialog{Filter="Passport|*.bcp",FileName="BestClient.bcp"};file=dialog.ShowDialog()==true?dialog.FileName:null;}
   if(file==null)return;p.Clear();passportBusy95=true;state.Text="Working…";
   try{
    var json=new JavaScriptSerializer{MaxJsonLength=32000000};
    if(read){
     var pack=await Task.Run(()=>{if(new FileInfo(file).Length>33000000)throw new IOException();return json.Deserialize<Passport95>(Encoding.UTF8.GetString(Passport95.Seal(File.ReadAllBytes(file),pass,true)));});
     pack.prefs.Validate();
     if(closing||Locked||run.On||clicking||Active95||recorder!=null||room!=null||orbit.restore!=null){state.Text="End active sessions first.";return;}
     if(MessageBox.Show(this,"Apply portable settings, replace matching tool entries and merge "+pack.prefs.excluded.Length+" exclusions?","Passport",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes){state.Text="Canceled.";return;}
     pack.prefs.ApplyTo(opt,history);
     foreach(var pair in pack.tools)if(Passport95.Carry(pair.Key))orbit.data[pair.Key]=pair.Value;
     foreach(var pair in pack.collections)db.folders[pair.Key]=pair.Value;
     key.IsChecked=pack.prefs.hopKey;SetKey();RegisterTools();effects=opt.Motion;Save();Island();Render();
    }else{
     var pack=new Passport95{prefs=Portable8.From(opt,history,key.IsChecked==true),collections=db.folders,tools=orbit.data.Where(x=>Passport95.Carry(x.Key)).ToDictionary(x=>x.Key,x=>x.Value)};
     pack.prefs.Validate();var data=Encoding.UTF8.GetBytes(json.Serialize(pack));
     await Task.Run(()=>{var bytes=Passport95.Seal(data,pass,false);var tmp=file+"."+Guid.NewGuid().ToString("N");try{File.WriteAllBytes(tmp,bytes);if(File.Exists(file))File.Replace(tmp,file,null);else File.Move(tmp,file);}finally{if(File.Exists(tmp))File.Delete(tmp);}});
    }state.Text=read?"Merged.":"Encrypted copy saved.";
   }catch{state.Text="Check the passphrase, package, shortcuts and destination.";}finally{passportBusy95=false;}
  }
  TcpListener link95;long linkEnd95;string url95;IPAddress paired95;
  void EndLink95(){if(link95!=null){link95.Stop();link95=null;url95=null;paired95=null;UnregisterStop();}}
  void LinkPanel95(StackPanel b){
   if(link95!=null){Section85(b,"BestClient Link   /   private",Wrap("Scan with your phone. The first paired IP gets control for 30 minutes. Disconnect to revoke access."),Pair95.QR(url95),Do9("Disconnect",()=>{EndLink95();Again95();}));return;}
   var list=new ComboBox{Width=185};
   try{foreach(var ip in Dns.GetHostAddresses(Dns.GetHostName()).Where(ip=>ip.AddressFamily==AddressFamily.InterNetwork)){var a=ip.GetAddressBytes();if(a[0]==10||a[0]==192&&a[1]==168||a[0]==172&&a[1]>=16&&a[1]<=31)list.Items.Add(ip);}}catch{}
   list.SelectedIndex=list.Items.Count>0?0:-1;
   Section85(b,"BestClient Link",Wrap("Trusted private Wi-Fi only. A 30-minute HTTP remote can see queue and saved friend names, hop, snooze, save a clip or stop. LAN traffic including the pairing token is unencrypted. No firewall changes."),Row(list,Do9("Start pairing",()=>{
    if(preview||list.SelectedItem==null||link95!=null)return;
    try{ArmStop();if(!stopKey)throw new IOException();
     var ip=(IPAddress)list.SelectedItem;var token=Guid.NewGuid().ToString("N");link95=new TcpListener(ip,0);link95.Start(4);
     string host=link95.LocalEndpoint.ToString();url95="http://"+host+"/#"+token;linkEnd95=Now+1800000;
     Listen95(link95,host,token);Again95();
    }catch{EndLink95();Report9("Could not start. Check your network and emergency shortcut.");}
   })));
  }
  const string Remote95=@"<!doctype html><meta name=viewport content='width=device-width, initial-scale=1'><title>BestClient Link</title>
<style>body{background:#050e23;color:#d9ecff;font:18px system-ui;margin:6vw}button{background:#18345b;border:0;border-radius:16px;color:white;font:inherit;width:46%;padding:20px;margin:2%}button:first-of-type{background:#93dfff;color:#041926}pre{white-space:pre-wrap;font:inherit}</style><h2>BestClient Link</h2><button>Hop</button><button>Snooze</button><button>Clip</button><button>Stop</button><pre>Connecting…</pre>
<script>const key=location.hash.slice(1),out=document.querySelector('pre');history.replaceState(null,'','/');let busy=false;async function send(a){if(busy&&a==='Status')return;busy=true;try{const r=await fetch('/'+a,{method:'POST',headers:{'X-Link':key}});if(!r.ok)throw 0;out.textContent=await r.text()}catch{out.textContent='Disconnected'}finally{busy=false}}document.querySelectorAll('button').forEach(b=>b.onclick=()=>send(b.textContent));send('Status');setInterval(()=>{if(!document.hidden)send('Status')},4000)</script>";
  async void Listen95(TcpListener server,string host,string token){
   try{while(link95==server){
    using(var client=await server.AcceptTcpClientAsync()){
     await Dispatcher.InvokeAsync(()=>{});
     try{
      using(var timeout=new CancellationTokenSource(2500))using(timeout.Token.Register(client.Close)){
       var stream=client.GetStream();byte[] raw=new byte[4096];int n=0;string header="";
       while(n<raw.Length&&!header.Contains("\r\n\r\n")){int r=await stream.ReadAsync(raw,n,raw.Length-n);if(r==0)break;n+=r;header=Encoding.ASCII.GetString(raw,0,n);}
       var lines=header.Split(new[]{"\r\n"},StringSplitOptions.None);if(!lines.Contains("Host: "+host,StringComparer.OrdinalIgnoreCase)||server!=link95||Now>=linkEnd95)continue;
       var remote=((IPEndPoint)client.Client.RemoteEndPoint).Address;
       if(paired95!=null&&!paired95.Equals(remote))continue;
       string content=Remote95,type="html";
       if(lines[0]!="GET / HTTP/1.1"){
        if(!lines.Contains("X-Link: "+token,StringComparer.OrdinalIgnoreCase)||!lines.Contains("Origin: http://"+host,StringComparer.OrdinalIgnoreCase))continue;
        if(paired95==null){if(lines[0]!="POST /Status HTTP/1.1")continue;paired95=remote;}
        switch(lines[0]){
         case "POST /Hop HTTP/1.1":DirectManualHop();break;
         case "POST /Stop HTTP/1.1":Emergency();break;
         case "POST /Clip HTTP/1.1":if(recorder!=null)SaveReplay();break;
         case "POST /Snooze HTTP/1.1":if(RouteWarning95)ExtendRoute95();else if(ScheduledHop&&Now<run.Due){run.Due+=30000;DismissWarning();UpdateRun();SetCadence();}break;
         case "POST /Status HTTP/1.1":break;default:continue;
        }
        type="plain";content=(run.On?RunStatus():pending!=null?"Joining":routeOn95?"Route "+(orbit.leg+1)+"   "+Duration(orbit.remaining):"Manual")+"\n"+(info==null?"":info.Text)+"\n\nQueue\n"+String.Join("\n",queue.Take(5).Select(RoomLine9))+"\n\nSaved friends\n"+String.Join("\n",db.friends.Values.Take(30));
       }
       byte[] output=Encoding.UTF8.GetBytes("HTTP/1.1 200 OK\r\nCache-Control: no-store\r\nX-Frame-Options: DENY\r\nX-Content-Type-Options: nosniff\r\nContent-Type: text/"+type+"; charset=utf-8\r\nConnection: close\r\n\r\n"+content);
       await stream.WriteAsync(output,0,output.Length);
      }
     }catch(Exception e){if(preview)Console.WriteLine("Link fixture: "+e.Message);}
    }
   }}catch{if(server==link95)EndLink95();}
  }
 }

}
