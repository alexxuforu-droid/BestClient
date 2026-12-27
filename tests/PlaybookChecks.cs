using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Collections.Generic;
using Hopline;
partial class PlayChecks {
 static void Nine(string root){
  var a=Make(3,60);var b=Make(15,35);
  Require(Plan9.Cost(a,0)>Plan9.Cost(b,0)&&Plan9.Cost(a,5)<Plan9.Cost(b,5),"balance changes ranking");
  for(int n=0;n<=50;n++)for(int k=0;k<=10;k++){
   a.playing=n;b.playing=n+1;b.ping=a.ping;
   if(Plan9.Cost(a,k)>Plan9.Cost(b,k))throw new Exception("inverted population order");
  }
  Require(Plan9.Arrival(8,3,10,20)==2&&Plan9.Arrival(8,30,1,20)==0&&Plan9.Arrival(2,-4,4,50)==2,"arrival extrapolation bounded");
  Require(Plan9.Typical(new[]{10,4,8,2})==6&&Plan9.Typical(new int[0])==0,"median and no history");
  Require(!Plan9.Stable(new List<int>{30,30,400})&&Plan9.Stable(new List<int>{45,46,43}),"reject temporary spike");
  Require(Plan9.Quiet(22,7,23)&&Plan9.Quiet(22,7,0)&&!Plan9.Quiet(22,7,7)&&Plan9.Hours("24-1")==null,"quiet hours wrap");
  Require(GroupPlan9.Common("123,34,12;56,34,123;34,1").SequenceEqual(new[]{"34"}),"every list must agree");
  Require(GroupPlan9.Common("1,2;4,5").Length==0&&GroupPlan9.Worst(new[]{5,0,2,6})==2,"no overlap and lowest valid rating");
  Require(!GroupPlan9.Fresh(100,450000101)&&!GroupPlan9.Fresh(100,99)&&GroupPlan9.Fresh(100,101),"reject expired and future invitations");
  var tz=TimeZoneInfo.FindSystemTimeZoneById("Eastern Standard Time");
  Require(GroupPlan9.Local(new DateTime(2026,3,8,2,20,0),tz,TimeZoneInfo.Utc).Contains("DST")&&GroupPlan9.Local(new DateTime(2026,11,1,1,30,0),tz,TimeZoneInfo.Utc).Contains("DST"),"ambiguous and invalid DST times");
  Require(MediaPlan9.Rate(5,30,false)>MediaPlan9.Rate(5,30,true)&&MediaPlan9.Rate(5,double.NaN,true)==0,"audio and export rate budgets");
  var bytes=new byte[512];bytes[1]=128;
  Require(MediaPlan9.Peaks(bytes)[0]==32768&&MediaPlan9.Peaks(bytes)[1]==0,"negative audio peak and silence");
  Require(MediaPlan9.Similar(new byte[64],Enumerable.Repeat((byte)2,64).ToArray())&&!MediaPlan9.Similar(new byte[64],Enumerable.Repeat((byte)50,64).ToArray()),"near duplicate and unrelated frames");
  var opt=(Options)Get("opt");var nine=opt.plus;
  opt.Profiles["123"]=new[]{0,2,0,0,0};var night=Night9.Take(opt);opt.Profiles.Clear();opt.GameGain=0;opt.plus.weight=10;night.Restore(opt);
  Require(opt.Profiles["123"][1]==2&&opt.GameGain==100&&nine.weight==3,"restore temporary overrides");
  var pool=(List<Room>)Get("pool");
  pool.Clear();pool.Add(Make(5,52));pool.Add(Make(4,51));pool.Add(Make(49,4));
  Set("groupPlace9","123");Set("party9",4);
  Require(((List<Room>)Call("Picks9",3)).Count==2,"never relax group seats");
  Set("ping",1);
  var repair=new StackPanel();
  Call("Repair9",repair,new Search9{game="123",filters=new[]{0,0,1,0,0},weight=3});
  Require(repair.Children.Count==1,"one-step search repair offered");
  Set("ping",0);
  var item=new Item{rootPlaceId=31,name="Some Game 2",genreL1="Action"};
  item.creatorName="Studio";nine.hiddenCreators.Add("Group:7");nine.aliases["Studio"]="Group:7";
  Require((bool)Call("Hidden9",item),"creator hidden on name-only discovery card");nine.hiddenCreators.Clear();
  Set("dropGame9","123");Set("lost9",-1000000L);
  var reconnect=new Border();Set("rejoin9",reconnect);Call("UpdateReconnect9");
  Require(reconnect.Visibility==Visibility.Collapsed,"expired reconnect hidden");Set("dropGame9",null);Set("rejoin9",null);
  nine.series.Add("some game");Require((bool)Call("Hidden9",item),"series hidden");nine.series.Clear();
  nine.snooze["31"]=DateTime.UtcNow.AddDays(1).Ticks;Require((bool)Call("Hidden9",item),"snooze active");
  nine.snooze["31"]=-1;nine.changed["31"]="old";item.updated="new";Require(!(bool)Call("Hidden9",item),"wake on new update");
  opt.desk.taste["123"]=1;opt.desk.genres["123"]="Action";Require((int)Call("Score9",item)==1,"explicit likes affect recommendation");
  nine.log.Add(new Visit9{game="123",seconds=540,end=DateTime.UtcNow.Ticks,note="test"});
  Call("Result9",false);Require(nine.misses["123"]==1,"failed launch increments count");
  Set("halt9",true);Set("meetCount9",1);Call("Stop9");Require(!(bool)Get("halt9")&&(int)Get("meetCount9")==0,"emergency clears hold and meetup state");
  for(int i=0;i<6;i++){
   Call("Open9",i);
   var stage=(Border)Get("stage");
   stage.Measure(new Size(960,610));stage.Arrange(new Rect(0,0,960,610));stage.UpdateLayout();
   var scroll=(ScrollViewer)Get("deskScroll");
   Require(scroll!=null&&scroll.ExtentHeight>0&&stage.ActualWidth>0,"playbook page "+i+" laid out");
   if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")=="true"){
    var picture=new RenderTargetBitmap(960,610,96,96,PixelFormats.Pbgra32);
    picture.Render(stage);var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(picture));
    using(var output=File.Create(Path.Combine(Environment.GetEnvironmentVariable("RUNNER_TEMP"),"page9-"+i+".png")))enc.Save(output);
   }
  }
  var type=typeof(Shell).Assembly.GetType("Hopline.Room8");
  object r=Activator.CreateInstance(type,new object[]{"123",null});Set("room",r);
  var votes=(Dictionary<string,Signal8>)type.GetField("votes").GetValue(r);
  string user=Guid.NewGuid().ToString("N");votes[user]=new Signal8{sender=user};
  long now=DateTime.UtcNow.Ticks;
  var msg=new Signal8{sender=user,time=now,payload="p9|"+Guid.NewGuid().ToString("N")+"|yes|123|3|0|start"};
  Call("Receive9",msg);
  var peers=(System.Collections.IDictionary)Get("peer9");
  Require(peers.Count==1,"ready check accepted for room member");
  msg.sender="outsider";msg.time++;Call("Receive9",msg);Require(peers.Count==1&&!peers.Contains("outsider"),"ignore outsider vote");
  Call("ClearGroup9");Require(peers.Count==0,"no votes retained on leave");Set("room",null);((IDisposable)r).Dispose();
  Set("groupPlace9",null);Set("party9",1);pool.Clear();
  string path=Environment.GetEnvironmentVariable("BC_TEST_VIDEO");
  if(!String.IsNullOrEmpty(path)){
   var clip=typeof(Shell).Assembly.GetType("Hopline.ClipSession");
   var analyze=clip.GetMethod("Analyze9",BindingFlags.Static|BindingFlags.NonPublic);
   var raw=(byte[])analyze.Invoke(null,new object[]{path,true,CancellationToken.None});
   Require(MediaPlan9.Peaks(raw).Max()>0,"audio extraction from synthetic video");
   var produce=clip.GetMethod("Produce85",BindingFlags.NonPublic|BindingFlags.Static);
   var movie=(string)produce.Invoke(null,new object[]{root,new[]{path,path},new[]{0d,1d},1d,4,50,2,CancellationToken.None,true,1});
   var audio11=(byte[])analyze.Invoke(null,new object[]{movie,true,CancellationToken.None});
   Require(audio11.Length>3200&&MediaPlan9.Peaks(audio11).Max()>0&&File.Exists(path),"two shots retain sound after EQ and normalization");
   var edit=clip.GetMethod("Edit",BindingFlags.NonPublic|BindingFlags.Static);
   var target=(string)edit.Invoke(null,new object[]{path,root,0d,2d,0,50,50,100,100,false,1,CancellationToken.None,new[]{0,0,5000,10000},2});
   var frame=(byte[])analyze.Invoke(null,new object[]{target,false,CancellationToken.None});
   Require(frame[1]<40&&frame[6]>180&&new FileInfo(target).Length<2097152&&File.Exists(path),"masked left half, preserved right half, original and size limit");
  }
 }
}
