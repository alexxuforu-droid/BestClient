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
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Windows.Media.Imaging;
using Path=System.IO.Path;
using Hopline;

using System.Net;
using System.Net.Sockets;
using System.Windows.Threading;
partial class PlayChecks{
 static void OrbitTests(string root){
  var opt=(Options)Get("opt");
  for(int i=0;i<6;i++){
   Call("Open95",i);var stage=(Border)Get("stage");
   stage.Measure(new Size(960,610));stage.Arrange(new Rect(0,0,960,610));stage.UpdateLayout();
   var scroll=(ScrollViewer)Get("deskScroll");
   Require(scroll!=null&&scroll.ExtentHeight>0&&stage.ActualWidth>0&&((int)Get("deskTab"))==8,"Orbit page "+i+" laid out");
   var picture=new RenderTargetBitmap(960,610,96,96,PixelFormats.Pbgra32);
   picture.Render(stage);var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(picture));
   using(var output=File.Create(Path.Combine(Environment.GetEnvironmentVariable("RUNNER_TEMP"),"page9-orbit"+i+".png")))enc.Save(output);
  }
  Require(Math95.Eval("2.5M * 15% + (6:3)") ==375002m,"percent, ratio and precedence");
  foreach(string s in new[]{"1/0","1 2x","(123","2+","NaN","x=0","-3..5"}){bool bad=false;try{Math95.Eval(s);}catch{bad=true;}Require(bad,"reject invalid expression "+s);}
  Require(Math95.Diff("a\nb","a\nc")=="− b\n+ c","line diff preserves unchanged rows");
  Require(Leg95.Parse("123/15\n456/60")[1].seconds==60&&Leg95.Trend(10,5,30).Contains("30s"),"route and departure trend");
  foreach(string s in new[]{"","123/0","xyz/45","123/999999","123/1;456/90"}){bool bad=false;try{Leg95.Parse(s);}catch{bad=true;}Require(bad,"route rejects "+s);}
  var preset=Preset95.Take(opt,false);opt.Zoom=80;opt.Interval=547;preset.Apply(opt);Require(opt.Zoom==preset.zoom&&opt.Interval==preset.interval,"reversible workspace profile");
  var full=Make(49,4);var quiet=Make(2,20);var ideal=Make(8,21);
  opt.orbit.low=8;opt.orbit.high=12;
  Require((int)Call("Penalty95",quiet)>(int)Call("Penalty95",ideal),"target population penalty");
  opt.orbit.low=opt.orbit.high=0;
  Call("Strike95");Call("Strike95");Require((long)Get("cool95")>0,"repeated failure cooldown");Set("cool95",0L);Set("strikes95",0);
  var stops=Leg95.Parse("123/20,456/60");Set("legs95",stops);Set("routeOn95",true);Set("routeTime95",100000L);opt.orbit.remaining=5;
  Call("Warn");Require(Get("warning")!=null,"five-second warning for cross-game route");
  ((Button)Get("snooze")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  Require(Get("warning")==null&&opt.orbit.remaining==35,"route snooze adds 30 seconds");
  opt.orbit.remaining=5;Call("Warn");
  ((Button)Get("stayButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  Require(!(bool)Get("routeOn95")&&Get("warning")==null,"stay stops cross-game route");
  var testPool=(List<Room>)Get("pool");
  var seen=Make(1,1);((History)Get("history")).Reserve("123",seen.id);
  var candidates=new List<Room>{seen,full,ideal};int calls=0;
  Func<string,int,string,CancellationToken,Task<Hopline.Page>> fake=(game,direction,cursor,cancel)=>{calls++;return Task.FromResult(new Hopline.Page{data=candidates});};
  Set("PreviewFreshPage",fake);
  var race=((Task<Browser.FreshSelection>)Call("Race95","123",2,3,CancellationToken.None)).GetAwaiter().GetResult();
  Require(calls==2&&race.Pick==ideal,"race checks both lists and excludes repeats and undersized lobbies");
  Set("PreviewFreshPage",null);
  string password="VM-only sample passphrase";byte[] plain=Encoding.UTF8.GetBytes("private prefs"),sealedData=Passport95.Seal(plain,password,false);
  Require(!sealedData.SequenceEqual(plain)&&Passport95.Seal(sealedData,password,true).SequenceEqual(plain),"passport round trip");
  sealedData[35]^=1;bool rejected=false;try{Passport95.Seal(sealedData,password,true);}catch(InvalidDataException){rejected=true;}
  Require(rejected&&!Passport95.Carry("local.map.1")&&!Passport95.Carry("login"),"reject altered passport and exclude local secrets");
  string address="http://192.168.100.220:65432/#12345678901234567890123456789012";
  var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
  File.WriteAllBytes(Path.Combine(temp,"matrix.bin"),Pair95.Matrix(address));
  File.WriteAllText(Path.Combine(temp,"matrix.txt"),address);
  foreach(string name in new[]{"Voice95","Remote95"}){
   var html=(string)typeof(Shell).GetField(name,BindingFlags.Static|BindingFlags.NonPublic).GetRawConstantValue();
   File.WriteAllText(Path.Combine(temp,name+".html"),html);
   File.WriteAllText(Path.Combine(temp,name+".js"),Regex.Match(html,@"<script>([\s\S]+)</script>").Groups[1].Value);
  }
  var priorContext=SynchronizationContext.Current;SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(w.Dispatcher));
  var server=new TcpListener(IPAddress.Loopback,0);server.Start();Set("link95",server);Set("linkEnd95",long.MaxValue);
  var host=server.LocalEndpoint.ToString();Call("Listen95",server,host,"paired");
  var frame=new DispatcherFrame();
  var worker=Task.Run(()=>{Func<string,string> request=key=>{
   using(var c=new TcpClient("127.0.0.1",((IPEndPoint)server.LocalEndpoint).Port)){
    c.ReceiveTimeout=4000;
    var stream=c.GetStream();var bytes=Encoding.ASCII.GetBytes("POST /Status HTTP/1.1\r\nHost: "+host+"\r\nOrigin: http://"+host+"\r\nX-Link: "+key+"\r\n\r\n");
    stream.Write(bytes,0,bytes.Length);return new StreamReader(stream).ReadToEnd();}
   };Require(request("wrong")=="","phone rejects bad token");Require(request("paired").Contains("Saved friends"),"phone serves paired status");});
  worker.ContinueWith(t=>frame.Continue=false);Dispatcher.PushFrame(frame);worker.GetAwaiter().GetResult();Call("EndLink95");SynchronizationContext.SetSynchronizationContext(priorContext);
  var type=typeof(Shell).Assembly.GetType("Hopline.Room8");
  using(var owner=(IDisposable)Activator.CreateInstance(type,new object[]{"123",null}))
  using(var guest=(IDisposable)Activator.CreateInstance(type,new object[]{"123",type.GetField("Invite").GetValue(owner)})){
   string self=(string)type.GetField("Self").GetValue(guest);type.GetField("pilot95").SetValue(guest,self);
   var packet=type.GetMethod("Pack").Invoke(guest,new object[]{new Signal8{type="pick",job="123"}});
   var read=type.GetMethod("Read");
   Require(read.Invoke(owner,new[]{packet})==null,"cannot delegate yourself");
   type.GetField("pilot95").SetValue(owner,self);type.GetField("pilotKey95").SetValue(owner,type.GetProperty("GuestKey95").GetValue(guest,null));
   Require(read.Invoke(owner,new[]{packet})!=null,"assigned member can relay pick");
   Set("room",owner);var votes=(Dictionary<string,Signal8>)type.GetField("votes").GetValue(owner);votes[self]=new Signal8{sender=self,pub=(string)type.GetProperty("GuestKey95").GetValue(guest,null)};
   Call("Signal95",new Signal8{sender=self,payload="95|draw|1,1;200,150"});Call("Signal95",new Signal8{sender=self,payload="95|role|Scout"});
   Call("Open95",2);Require(((Canvas)Get("board95")).Children.Count==1,"shared drawing in connected room");Call("ClearParty95");Set("room",null);
  }
  var cut=new Cut95{file=Environment.GetEnvironmentVariable("BC_TEST_VIDEO"),timeline="0,1,0.5,0.3\n1,2,2",mode=1,fade=true,captions="1\n00:00:00,000 --> 00:00:00,500\nsample"};
  double length;cut.Graph(3,true,out length);Require(Math.Abs(length-2.8)<.001,"speed and freeze duration");
  Require(Cut95.Silence("silence_start: 1.0\nsilence_end: 2.0",3).Split('\n').Length==2,"silence suggestions");
  var clip=typeof(Shell).Assembly.GetType("Hopline.ClipSession");
  var export=clip.GetMethod("Film95");
  var outputFile=(string)export.Invoke(null,new object[]{cut,root,1,0,CancellationToken.None,null,null});
  Require(File.Exists(outputFile)&&File.Exists(Path.ChangeExtension(outputFile,"srt"))&&File.Exists(cut.file),"vertical video, subtitle sidecar and original");
  File.WriteAllText(Path.Combine(temp,"render95.txt"),outputFile);
  cut.audio=2;cut.mode=0;cut.file=Environment.GetEnvironmentVariable("BC_TWO_TRACKS");cut.mic=0;
  Require(File.Exists((string)export.Invoke(null,new object[]{cut,root,1,0,CancellationToken.None,null,null})),"two-track remix");
  Require((long)clip.GetMethod("Bench95").Invoke(null,new object[]{"libx264",CancellationToken.None})>0,"software encoder benchmark");
  Call("Open9",5);
 }
}
