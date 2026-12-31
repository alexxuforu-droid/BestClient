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
using System.Windows.Input;
using System.Net.Http;
using System.Windows.Media.Media3D;
namespace Hopline {

 public class Library10{
  public string name="",user="",accent="#8DDFFF";
  public List<string> fav=new List<string>(),recent=new List<string>(),later=new List<string>(),archive=new List<string>();
  public Dictionary<string,string> friends=new Dictionary<string,string>(),folders=new Dictionary<string,string>();
  public Dictionary<string,int> cart=new Dictionary<string,int>(),taste=new Dictionary<string,int>(),time=new Dictionary<string,int>();
  public Dictionary<string,string> store=new Dictionary<string,string>();
  public Dictionary<string,int[]> filters=new Dictionary<string,int[]>();
 }
 public class Client10{
  public int active,scale;
  public bool offline,fold,contrast,reduce,colors;
  public Library10[] accounts={new Library10(),new Library10(),new Library10(),new Library10()};
 }
 public sealed partial class Shell{
  Client10 client10{get{return opt.client??(opt.client=new Client10());}}
  Library10 person10{get{return client10.accounts[client10.active];}}
  string Get10(string k,string alt=""){string v;return person10.store.TryGetValue(k,out v)?v:alt;}
  void Put10(string k,string v){
   if(v==null)person10.store.Remove(k);
   else if(v.Length>26000||person10.store.Where(x=>x.Key!=k).Sum(x=>x.Key.Length+x.Value.Length)+v.Length>150000){Say10("Profile full. Remove unused entries first.");return;}
   else person10.store[k]=v;
   Save();
  }
  static bool Id10(string s){long n;return long.TryParse(s,NumberStyles.None,CultureInfo.InvariantCulture,out n)&&n>0;}
  static bool Has10(string s,string q){return (s??"").IndexOf(q??"",StringComparison.OrdinalIgnoreCase)>=0;}
  static string Short10(string s,int limit=42){return s==null?"":s.Length<=limit?s:s.Substring(0,limit-1)+"…";}
  string Account10{get{return String.IsNullOrWhiteSpace(person10.name)?"Profile "+(client10.active+1):person10.name;}}
  string Tint10{get{return autoTone105!=null&&!client10.colors?autoTone105:client10.colors?"#FFDB78":new[]{Accent,"#BDABFF","#FFAD94","#81F1C0"}.Contains(person10.accent)?person10.accent:Accent;}}
  static bool reduce10,contrast10;
  Border search10,input10,tabHost10,bar10,account10;
  TextBox query10;
  TextBlock message10,player10;
  bool narrow10,big10;
  string state10;
  static readonly string[] titles10={"Home","Discover","Friends","Avatar","Marketplace","Groups","Library","Planner","Sessions","","Search","Experience","Creators","Calendar","Spaces","Workshop","Avatar studio","Inventory","Wallet","Achievements","Profile","Records","Wrapped","Setup","Accounts","Find games","Game links","Downloads","Play together","Progress","Player","Item","Recent","Customize","Beyond","Channels","Game night","Lens","Performance","Studio","Connect","Creator","Star map","Gameplay","Game DNA","People","Guilds","Controls","Training","Journey","Market data","Cinema","Console","Creator insights","Eclipse"};
  static readonly int[] lanes10={0,25,6,-1,34,2,14,28,13,16,17,4,19,15,-6,-5,8};
  static readonly string[] labels10={"Home","Discover","Library","Servers","Beyond","Friends","Spaces","Play together","Events","Avatar","Inventory","Marketplace","Achievements","Workshop","Recordings","Tools","Sessions"};
  static readonly string[] icons10={"\uE80F","\uE707","\uE8F1","\uE968","\uE81C","\uE716","\uE902","\uE7EE","\uE787","\uE77B","\uE7B8","\uE719","\uE735","\uE790","\uE714","\uE90F","\uE916"};
  int Route10{get{return view==7?section:-(view+1);}}
  string Title10{get{return view==7?(section>=0&&section<titles10.Length?titles10[section]:"Home"):new[]{"Servers","Library","History","Settings","Tools","Recordings","Server orbit"}[view];}}
  class Tab10{public int route,desk;public string query,label;}
  List<Tab10> tabs10=new List<Tab10>();int activeTab10;bool tabsOpen10;
  void Jump10(int id,string q=""){
   if(id<0)Nav(-id-1);else Switch(id,q);
  }
  void Tabs10(){
   if(tabHost10==null)return;
   if(tabs10.Count==0)tabs10.Add(new Tab10());
   tabs10[activeTab10]=new Tab10{route=Route10,query=term,desk=deskTab,label=Title10+(view==7&&term!=""?"  "+Short10(term,16):"")};
   tabHost10.Visibility=tabsOpen10?Visibility.Visible:Visibility.Collapsed;
   if(!tabsOpen10){tabHost10.Child=null;return;}
   var row=new StackPanel{Orientation=Orientation.Horizontal};
   for(int i=0;i<tabs10.Count;i++){int j=i;var x=tabs10[j];row.Children.Add(Row(Btn(T(Short10(x.label,19),12,Ink),142,30,j==activeTab10?Slate:Ghost,x.label,()=>PickTab10(j)),Small("\uE711","Close tab",()=>DropTab10(j))));}
   row.Children.Add(Small("\uE710","New tab",()=>NewTab10(0,"")));
   tabHost10.Child=new ScrollViewer{Content=row,VerticalScrollBarVisibility=ScrollBarVisibility.Disabled,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,MaxHeight=52};
  }
  void NewTab10(int id,string q){
   if(tabs10.Count>=8){Note("Eight tabs open. Close one first.");return;}
   tabsOpen10=true;activeTab10=tabs10.Count;tabs10.Add(new Tab10());state10=null;Jump10(id,q);Chrome10();
  }
  void PickTab10(int j){var t=tabs10[j];activeTab10=j;deskTab=t.desk;state10=null;Jump10(t.route,t.query);Chrome10();}
  void DropTab10(int j){if(tabs10.Count<2){tabsOpen10=false;Tabs10();return;}tabs10.RemoveAt(j);PickTab10(Math.Min(tabs10.Count-1,j<activeTab10?activeTab10-1:activeTab10));}
  void ShowInput10(){if(input10==null)return;input10.Visibility=Visibility.Visible;search10.Visibility=Visibility.Collapsed;}
  void ShellLayout10(Border search,Button detect,Button mini,Button max,Button close,Button stop){
   query10=FieldText("");query10.BorderThickness=new Thickness(0);query10.Background=Brushes.Transparent;query10.FontSize=13;query10.MaxLength=110;
   var hint=T("Search games, friends or items",13,Muted);
   query10.TextChanged+=delegate{hint.Visibility=query10.Text==""?Visibility.Visible:Visibility.Hidden;};
   Action submit=()=>{string text=query10.Text.Trim();if(History.ValidJob(text)){Exact(place,text);return;}var id=History.Place(text);if(!String.IsNullOrEmpty(id)&&Id10(id)){Jump10(11,id);return;}Jump10(10,text);};
   query10.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){submit();e.Handled=true;}};
   System.Windows.Automation.AutomationProperties.SetName(query10,"Universal search");
   search10=Box("#161824",11,GridOf(true,new double[]{40,-1,49},Small("\uE721","Search",submit,Ink),new Grid{Children={hint,query10}},T("Ctrl K",11,Muted)),0,"#2B2E40");
   input10=Box(Ghost,0,GridOf(true,new double[]{-1,130},search,Gap(detect,6)));
   search10.Height=input10.Height=40;input10.Visibility=Visibility.Collapsed;
   var flip=Small("\uE71B","Game link or server ID   Ctrl L",()=>{if(input10.IsVisible){input10.Visibility=Visibility.Collapsed;search10.Visibility=Visibility.Visible;}else{ShowInput10();input.Focus();}});
   var brand=Btn(Row(Seal11(),Gap(T("BestClient",19,Ink,true),11)),170,46,Ghost,"BestClient Home",()=>Switch(0));
   var fold=Small("\uE700","Collapse navigation",()=>{client10.fold=!client10.fold;Save();Size10();});
   var tab=Small("\uE8FD","Tabs   Ctrl T",()=>{tabsOpen10=!tabsOpen10;Tabs10();});
   var pad=Small("\uE7FC","Big Picture",Big10);
   var tools=Small("\uE713","Client setup",()=>Jump10(23));
   globalHopButton=Btn(Row(Mark(12,Dark),Gap(T("Hop",13,Dark,true),4)),72,36,Accent,"Next unseen server",DirectManualHop);
   globalHopSlot=new Grid{Width=78};globalHopStatus=new Border();globalHopSlot.Children.Add(globalHopButton);
   account10=new Border();
   var title=globalHopBar=GridOf(true,new double[]{210,-1,0},Row(fold,brand),Gap(new Grid{Children={input10,search10}},5,0,12),Row(flip,tab,pad,tools,Gap(globalHopSlot,8),Gap(stop,4,0,10),mini,max,close));
   title.Height=66;title.Margin=new Thickness(14,0,11,0);Draggable(title);
   player10=T("Player offline",12,Muted);player10.MaxWidth=245;
   var status=GridOf(true,new double[]{0,-1,0},Row(Glyph("\uE7FC",15,Accent),Gap(player10,9)),Gap(info,20,0,6),Row(Small("\uE945","Mini mode",Mini),Small("\uE756","Command palette",Commands),Small("\uE74E","Downloads",()=>Jump10(27))));
   status.Height=38;bar10=Box("#0D0E16",0,Gap(status,24,0,17));tabHost10=new Border{Visibility=Visibility.Collapsed};
   sideBody.Background=B("#0E0F17");
   shell=GridOf(false,new double[]{66,-1,38},title,GridOf(true,new double[]{0,-1},sideBody,GridOf(false,new double[]{0,-1},tabHost10,pageBody)),bar10);
  }
  void Size10(){
   if(shell==null||compact)return;
   bool narrow=client10.fold||ActualWidth<1150||view!=7&&ActualWidth<1220||section==8&&ActualWidth<1200;
   if(narrow!=narrow10){narrow10=narrow;state10=null;Chrome10();}
  }
  void Chrome10(){
   if(sideBody==null||closing||compact)return;
   if(view==0)ShowInput10();else if(input10!=null){input10.Visibility=Visibility.Collapsed;search10.Visibility=Visibility.Visible;}
   var sig=Route10+"|"+term+"|"+narrow10+"|"+Account10+"|"+activeTab10+"|"+deskTab+"|"+client10.offline+"|"+Tint10;
   if(sig==state10&&sideBody.Child!=null)return;
   state10=sig;Tabs10();RefreshPrimaryHop();
   int w=narrow10?66:197;sideBody.Width=w;
   var nav=new StackPanel();
   nav.Children.Add(Gap(Btn(narrow10?(FrameworkElement)Glyph("\uE7C1",17,Accent):Row(Glyph("\uE7C1",16,Accent),Gap(T("Eclipse",14,Ink,true),12),Gap(T("11",10,"#C1AFFD",true),38)),w-18,40,Route10>=42?"#443D71":"#221F3A","Eclipse",()=>Switch(54),11),0,3,0,6));
   string[] group={"PLAY","SOCIAL","COLLECTION","CREATE"};
   var order=NavOrder105();for(int j=0;j<lanes10.Length;j++){
    int i=order[j],id=lanes10[i];bool on=id==Route10||id==25&&Route10==1||id==16&&Route10==3||id==34&&Route10>=34&&Route10<42;
    if(j==0||j==5||j==9||j==13)nav.Children.Add(narrow10?(FrameworkElement)Gap(Rule(),13,9,13,9):Gap(T(group[j==0?0:j==5?1:j==9?2:3],10,"#9496AC",true),16,i==0?8:17,0,6));
    var line=Row(Glyph(icons10[i],16,on?Tint10:Muted));if(!narrow10)line.Children.Add(Gap(T(labels10[i],13,on?Ink:"#C2C5D5",on),13));
    var btn=Btn(Gap(line,14),w-18,34,on?"#222738":Ghost,labels10[i],()=>Jump10(id),Radius105,true);
    btn.ContextMenu=Menu10("Open in new tab",()=>NewTab10(id,""));nav.Children.Add(Gap(btn,0,1));
   }
   var foot=Row(Glyph("\uE77B",19,Tint10));if(!narrow10)foot.Children.Add(Gap(Col(T(Short10(Account10,16),13,Ink,true),T(client10.offline?"Offline":"Accounts",11,Muted)),10));
   sideBody.Child=GridOf(false,new double[]{-1,62},new ScrollViewer{Content=Gap(nav,8,2,8,7),VerticalScrollBarVisibility=ScrollBarVisibility.Hidden,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled},Gap(Btn(Gap(foot,12),w-18,49,"#1A1D2D","Accounts",()=>Switch(24),11,true),8,5));
  }
  static ContextMenu Menu10(string title,Action run){var menu=new ContextMenu();Add10(menu,title,run);return menu;}
  static void Add10(ContextMenu menu,string title,Action run){var i=new MenuItem{Header=title};i.Click+=delegate{run();};menu.Items.Add(i);}
  void ResetScene10(){Release11();message10=null;}
  void Say10(string s){if(message10!=null){message10.Text=s;message10.Visibility=Visibility.Visible;}Note(s);}
  void R10(){if(view==7&&stage!=null)RefreshHub();}
  static Button Fill10(Button b){b.Template=ButtonStyle(14,false,true);return b;}
  Button A10(string title,Action act,int width=114){return Gap(Act(title,act,width),0,2,7,3);}
  static Style railStyle10;
  FrameworkElement Field10(string title,FrameworkElement child){return Gap(Label85(title,child),0,0,15,4);}
  async Task Scene10(CancellationToken ct){
   int id=section;string q=term;var b=new StackPanel();var sc=new ScrollViewer{Content=b,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
   if(railStyle10==null)railStyle10=(Style)System.Windows.Markup.XamlReader.Parse(@"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ScrollBar'>
    <Setter Property='Width' Value='10'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'>
    <Track Name='PART_Track' Orientation='Vertical' IsDirectionReversed='True'>
    <Track.DecreaseRepeatButton><RepeatButton Command='ScrollBar.PageUpCommand' Opacity='0'/></Track.DecreaseRepeatButton>
    <Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Border Background='#354863' Margin='1,3,3,3' CornerRadius='3'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
    <Track.IncreaseRepeatButton><RepeatButton Command='ScrollBar.PageDownCommand' Opacity='0'/></Track.IncreaseRepeatButton>
    </Track></ControlTemplate></Setter.Value></Setter></Style>");
   sc.Resources[typeof(System.Windows.Controls.Primitives.ScrollBar)]=railStyle10;
   stage.Child=sc;homeHeader=null;
   if(id<34&&id!=0&&id!=11&&id!=22)b.Children.Add(Gap(Pair(T(titles10[id],32,Ink,true),Row(A10("New tab",()=>NewTab10(id,q),88),Small("\uE72C","Refresh",R10))),0,4,0,20));
   message10=Wrap("");message10.Foreground=B(Tint10);message10.Visibility=Visibility.Collapsed;b.Children.Add(message10);
   b.Margin=new Thickness(26,12,25,28);
   try{
    if(id>=42)await Page11(b,id,q,ct);else if(id>=34)Beyond105(b,id,ct);else if(id==0)await Home10(b,ct);
    else if(id==10||id==11||id==12||id==25||id==26||id==30||id==31||id==32||id==33)await Explore10(b,id,q,ct);
    else if(id==13||id==14||id==15||id==28)Spaces10(b,id);
    else if(id==23||id==24||id==27)Desktop10(b,id,ct);
    else await Collection10(b,id,q,ct);
   }catch(OperationCanceledException){}catch(Exception ex){if(!ct.IsCancellationRequested){if(preview)throw;Say10("Couldn’t load this view. "+Short10(ex.Message,100));}}
  }
 }

}
