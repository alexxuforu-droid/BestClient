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
using System.Web.Script.Serialization;
using Path=System.IO.Path;
namespace Hopline {
 public sealed class Portable8{
  public int version=8;
  public int theme,hue,zoom,alpha,buttons,shortcut,refresh,period,seconds,resolution,limit,art,ram,feed,background;
  public bool motion,island,sleep,merge,hopKey,split,mask,compact;
  public int[] binds,filters;
  public string[] excluded,favorites;
  public Dictionary<string,int> skins;
  public Dictionary<string,int[]> profiles;
  public string muted;
  public static Portable8 From(Options o,History h,bool shortcutOn){
   return new Portable8{theme=o.Theme,hue=o.Hue,zoom=o.Zoom,alpha=o.Alpha,buttons=o.HiddenActions,shortcut=o.Shortcut,refresh=o.Refresh,
    period=o.Seconds,seconds=o.ClipLength,resolution=o.Quality,limit=o.StorageGB,art=o.desk.art,background=o.desk.background,ram=o.desk.ram,feed=o.desk.feed,
    motion=o.Motion,island=o.Island,sleep=o.desk.sleep,merge=o.desk.merge,hopKey=shortcutOn,split=o.desk.split,mask=o.desk.mask,compact=o.CompactIsland,
    binds=new[]{o.Capture,o.CaptureMods,o.Play,o.PlayMods,o.ClipKey,o.ClipMods},filters=o.Defaults,excluded=h.AllIds(),favorites=o.Fav.ToArray(),skins=o.Skins,profiles=o.Profiles,muted=o.desk.muted};
  }
  static bool PlaceKey(string k){return k!=null&&History.Place(k)==k;}
  static bool ValidFilters(int[] f){int[] sizes={4,5,6,6,6};return f!=null&&f.Length==5&&f.Select((x,i)=>x>=0&&x<sizes[i]).All(x=>x);}
  public void Validate(){
   if(version!=8||background<0||background>2||binds==null||binds.Length!=6||!ValidFilters(filters)||excluded==null||excluded.Length>600000||!excluded.All(History.ValidJob)||
    skins==null||skins.Any(x=>!PlaceKey(x.Key)||x.Value<0||x.Value>3)||profiles==null||profiles.Any(x=>!PlaceKey(x.Key)||!ValidFilters(x.Value))||
    favorites==null||!favorites.All(PlaceKey)||muted==null||muted.Length>2048||
    theme<0||theme>3||hue<0||hue>3||zoom<75||zoom>125||alpha<70||alpha>100||buttons<0||buttons>511||shortcut<0||shortcut>2||
    refresh<0||refresh>3||period<1||period>86400||seconds<5||seconds>300||resolution<0||resolution>2||limit<1||limit>100||art<0||art>2||ram<0||ram>2||feed<0||feed>2)throw new InvalidDataException();
   var keys=new HashSet<int>();
   for(int i=0;i<6;i+=2){
    int k=binds[i],m=binds[i+1];
    if(m<0||m>7||!keys.Add(k+256*m)||!((k>=112&&k<=122&&k!=117&&k!=118)||(k>=65&&k<=90&&(m&3)!=0))||
     m==3&&"FRMSTHIBVPG".Contains((char)k)||m==6&&k==74)throw new InvalidDataException();
   }
  }
  public void ApplyTo(Options o,History h){
   Validate();h.MergeIds(excluded);
   o.Theme=theme;o.Hue=hue;o.Zoom=zoom;o.Alpha=alpha;o.HiddenActions=buttons;o.Shortcut=shortcut;o.Refresh=refresh;o.Seconds=period;
   o.ClipLength=seconds;o.Quality=resolution;o.StorageGB=limit;o.desk.art=art;o.desk.background=background;o.desk.ram=ram;o.desk.feed=feed;o.Motion=motion;
   o.Island=island;o.desk.sleep=sleep;o.desk.merge=merge;o.desk.split=split;o.desk.mask=mask;o.CompactIsland=compact;
   o.Capture=binds[0];o.CaptureMods=binds[1];o.Play=binds[2];o.PlayMods=binds[3];o.ClipKey=binds[4];o.ClipMods=binds[5];o.Defaults=filters;
   o.Fav=o.Fav.Union(favorites).ToList();foreach(var pair in skins)o.Skins[pair.Key]=pair.Value;foreach(var pair in profiles)o.Profiles[pair.Key]=pair.Value;o.desk.muted=muted;
  }
 }
 public sealed partial class Shell{
  bool sleeping,pausedArt,playerFocused;
  int ReplayCap{get{return db.ram==0?32:db.ram==1?64:96;}}
  int ArtCap{get{return economy?2:db.art==0?2:db.art==1?6:14;}}
  long CachedBytes{get{return covers.Values.Sum(x=>4L*x.PixelWidth*x.PixelHeight);}}
  void TrimCache(){
   while(covers.Count>0&&(covers.Count>30||CachedBytes>ArtCap*1048576L))covers.Remove(covers.Keys.First());
   while(answers.Count>(economy?4:4+db.art*5))answers.Remove(answers.Keys.First());
  }
  void SleepTick(){
   bool rest=!IsActive&&(economy||(competitive||db.sleep)&&(playerFocused||WindowState==WindowState.Minimized));
   ManageAccountPower(economy&&rest);
   if(sleeping==rest)return;sleeping=rest;
   if(rest){
    if(player8!=null){if(previewClock!=null)previewClock.Stop();player8.Pause();}
    meterClock.Stop();ForgetBanner11();covers.Clear();answers.Clear();library10.Clear();legacy11=null;StopPreview105();
    if(view==7&&stage!=null&&section!=2&&section!=8&&(section<=34||section==39||section==42||section==43||section==48||section==51)&&screen!=null&&selected==null){
     pausedArt=true;EndHub();pageBody.Child=null;
    }
   }else{
    if(pausedArt&&view==7&&stage==null&&!compact)Paint();
    pausedArt=false;LiveLabels();
   }
  }
  void Transfer(bool incoming){
   if(preview)return;
   try{
    if(!incoming){
     var save=new Microsoft.Win32.SaveFileDialog{FileName="BestClient profile.json",Filter="BestClient profile|*.json"};
     if(save.ShowDialog(this)!=true)return;
     var snapshot=Portable8.From(opt,history,key.IsChecked==true);snapshot.Validate();
     string json=new JavaScriptSerializer{MaxJsonLength=32000000}.Serialize(snapshot);
     File.WriteAllText(save.FileName,json);Note("Profile exported without credentials, hunt logs, clips or squad codes.");return;
    }
    if(Locked||run.On||clicking||recorder!=null||room!=null){Note("End automation, recording and squad sessions before importing.");return;}
    var choose=new Microsoft.Win32.OpenFileDialog{Filter="BestClient profile|*.json"};
    if(choose.ShowDialog(this)!=true||new FileInfo(choose.FileName).Length>32000000)return;
    var pack=new JavaScriptSerializer{MaxJsonLength=32000000}.Deserialize<Portable8>(File.ReadAllText(choose.FileName));
    pack.Validate();
    if(MessageBox.Show(this,"Apply preferences and merge "+pack.excluded.Length+" excluded IDs? Existing exclusions stay blocked.","Import profile",MessageBoxButton.OKCancel)!=MessageBoxResult.OK)return;
    if(Locked||run.On||clicking||recorder!=null||room!=null)return;
    pack.ApplyTo(opt,history);key.IsChecked=pack.hopKey;SetKey();RegisterTools();effects=opt.Motion;
    Apply(place!=null&&opt.Profiles.ContainsKey(place)?opt.Profiles[place]:opt.Defaults);
    TrimCache();Save();Island();Render();Redraw(5);Note("Profile imported. Verify custom shortcuts on this PC.");
   }catch{Note("Could not transfer the profile. Check the file format, size and folder permissions.",true);}
  }
  bool backingUp;
  async void ExportLocal(bool csv){
   if(preview||backingUp)return;
   var d=new Microsoft.Win32.SaveFileDialog{FileName="BestClient "+(csv?"history ":"backup ")+DateTime.Now.ToString("yyyyMMdd-HHmmss"),Filter=csv?"CSV|*.csv":"ZIP|*.zip"};
   if(d.ShowDialog(this)!=true)return;
   if(File.Exists(d.FileName)){Note("Choose a new file name to keep the previous export.",true);return;}
   backingUp=true;
   try{
    if(csv)history.ExportCsv(d.FileName);
    else{
     Save();Checkpoint();
     string folder=history.folder,path=d.FileName;
     await Task.Run(()=>ProfileUpgrade.Backup(folder,path));
    }
    Note(csv?"History exported.":"Backup saved. Keep it private.");
   }catch{Note("Export incomplete. Choose a new name and check free space.",true);}
   finally{backingUp=false;}
  }
  void BudgetView(StackPanel body){
   PowerPanel(body);
   var sleep=Toggle(db.sleep,x=>{db.sleep=x;Redraw(5);});
   body.Children.Add(Setting("Sleep during play","Pause idle lists, artwork, counters and radar while Roblox is focused or BestClient is minimized.",sleep));
   Inline85(body,5,"Competitive & diagnostics","Performance history, resource snapshot, and shortcut conflicts.",System85);
   var activity=Choices(new[]{"Manual","Eco","Normal"},db.background,i=>{db.background=i;radarDue=Now+5000;watchAt=Now+5000;Save();Redraw(5);});activity.Width=265;
   body.Children.Add(Setting("Background checks","Manual pauses radar and seat alerts. Eco checks every 20 min and 60 s. Normal uses 10 min and 20 s.",activity));
   var sizes=Choices(new[]{"2 MiB","6 MiB","14 MiB"},db.art,i=>{db.art=i;TrimCache();Save();Redraw(5);});sizes.Width=265;
   body.Children.Add(Setting("Artwork cache","Decoded images in cache only. Visible tiles and the rest of the app use additional memory.",sizes));
   var ram=Choices(new[]{"32 MiB","64 MiB","96 MiB"},db.ram,i=>{db.ram=i;Save();Redraw(5);});ram.Width=265;ram.IsEnabled=recorder==null;
   body.Children.Add(Setting("Replay memory","Compressed ring buffer. A smaller cap may shorten clips. Stop recording before changing.",ram));
   body.Children.Add(Setting("Clear cached artwork",covers.Count+" images    ·    "+(CachedBytes/1048576d).ToString("F1")+" MiB    ·    "+answers.Count+" cached responses",Act("Clear",()=>{covers.Clear();answers.Clear();Redraw(5);})));
   body.Children.Add(Setting("History and backups",history.Total+" visible visits   /   "+history.ExcludedCount+" excluded IDs   /   "+(File.Exists(Path.Combine(history.folder,"imported-hopline-v1.txt"))?"Legacy profile imported":"Current profile"),Row(Act("CSV",()=>ExportLocal(true)),Gap(Act("Backup ZIP",()=>ExportLocal(false),126),7))));
   body.Children.Add(Setting("Restore a backup","Preview the ZIP, merge exclusions and keep an automatic safety copy.",Row(Act("Preview ZIP",RestoreZip,125),Gap(Act("Profile folder",()=>{try{Process.Start(new ProcessStartInfo(history.folder){UseShellExecute=true});}catch{Note("Cannot open profile.");}},135),7))));
   body.Children.Add(Wrap("ZIP includes settings, server history, private notes and bookmarks. Keep it private. Login sessions and replay video are excluded."));
   body.Children.Add(Setting("Portable profile","Transfer themes, filters, shortcuts, favorites and exclusions without login data.",Row(Act("Import",()=>Transfer(true)),Gap(Act("Export",()=>Transfer(false)),7))));
   body.Children.Add(Gap(T("Recovery",19,Ink,true),0,11,0,6));
   body.Children.Add(Wrap("Progress is saved on server changes, timer and hunt actions, and every 45 seconds during play. After an interruption hunts stay paused until you resume. Replay footage stays in memory until saved."));
  }
 }
}

