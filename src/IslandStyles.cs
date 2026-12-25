using System;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Automation;
using System.Windows.Controls.Primitives;

namespace Hopline {
 public sealed partial class Shell {
  static readonly string[] IslandSkinIds={"Machined","Orbital","Porcelain","Prism","Complication","Fluid"};
  static readonly string[] IslandSkinNames={"Machined","Orbital Glass","Porcelain","Prism Fold","Complication","Fluid"};
  static readonly string[] IslandSkinDescriptions={"Faceted metal, recessed gauges","Smoked lenses, floating rings","Ivory enamel, inset mechanisms","Folded film, optical instruments","Exposed precision movement and numeral drums","Continuous liquid shape and responsive live activities"};
  static string NormalizeIslandStyle(string id) {
   if(id!=null)for(int i=0;i<IslandSkinIds.Length;i++)if(String.Equals(id.Trim(),IslandSkinIds[i],StringComparison.OrdinalIgnoreCase))return IslandSkinIds[i];
   return "Machined";
  }
  static string IslandStyleLocation(string dir,bool demo) {
   var test=demo?Environment.GetEnvironmentVariable("BESTCLIENT_ISLAND_STYLE_FILE"):null;
   return String.IsNullOrWhiteSpace(test)?Path.Combine(dir,"island-style.txt"):test;
  }
  static string LoadIslandStyle(string path) {
   try {
    using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)) {
     if(file.Length>96)return "Machined";
     using(var r=new StreamReader(file,Encoding.UTF8,true,128))return NormalizeIslandStyle(r.ReadToEnd());
    }
   }catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}catch(NotSupportedException){}
   return "Machined";
  }
  static bool SaveIslandStyle(string path,string id) {
   string tmp=null;
   try {
    if(String.IsNullOrWhiteSpace(path))return false;
    var file=Path.GetFullPath(path);var dir=Path.GetDirectoryName(file);Directory.CreateDirectory(dir);
    tmp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
    using(var stream=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)) {
     var bytes=Encoding.UTF8.GetBytes(NormalizeIslandStyle(id)+"\n");
     stream.Write(bytes,0,bytes.Length);stream.Flush(true);
    }
    if(File.Exists(file)) File.Replace(tmp,file,null);
    else {try {File.Move(tmp,file);}catch(IOException){if(!File.Exists(file))throw;File.Replace(tmp,file,null);}}
    tmp=null;return true;
   }catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}catch(NotSupportedException){}
   finally{if(tmp!=null){try{File.Delete(tmp);}catch(IOException){}catch(UnauthorizedAccessException){}}}
   return false;
  }
  string islandStyleId="Machined",islandStylePath;
  bool islandStyleSaved=true;
  TextBlock shortcutTitle;
  ControlTemplate currentIslandKeyTemplate;
  ControlTemplate CurrentIslandTemplate() {
   if(currentIslandKeyTemplate==null)switch(islandStyleId){
    case "Orbital":currentIslandKeyTemplate=OrbitalStyle.KeyTemplate();break;
    case "Porcelain":currentIslandKeyTemplate=PorcelainStyle.KeyTemplate();break;
    case "Prism":currentIslandKeyTemplate=PrismStyle.KeyTemplate();break;
    case "Complication":currentIslandKeyTemplate=MechanicalKeyTemplate();break;
    case "Fluid":currentIslandKeyTemplate=FluidStyle.KeyTemplate();break;
    default:currentIslandKeyTemplate=IslandKeyStyle();break;
   }
   return currentIslandKeyTemplate;
  }
  static void RenderHullFor(string id,DrawingContext dc,double w,double h,IslandActivity k,bool pod,bool warn,string color,double open,double head,double impulse) {
   switch(id){
    case "Orbital":OrbitalStyle.Hull(dc,w,h,k,pod,warn,color,open,head,impulse);break;
    case "Porcelain":PorcelainStyle.Hull(dc,w,h,k,pod,warn,color,open,head,impulse);break;
    case "Prism":PrismStyle.Hull(dc,w,h,k,pod,warn,color,open,head,impulse);break;
    case "Fluid":FluidStyle.Hull(dc,w,h,k,pod,warn,color,open,head,impulse);break;
   }
  }
  static void RenderMarkFor(string id,DrawingContext dc,IslandActivity k,double phase,string color) {
   switch(id){
    case "Orbital":OrbitalStyle.Mark(dc,k,phase,color);break;
    case "Porcelain":PorcelainStyle.Mark(dc,k,phase,color);break;
    case "Prism":PrismStyle.Mark(dc,k,phase,color);break;
    case "Fluid":FluidStyle.Mark(dc,k,phase,color);break;
   }
  }
  Grid islandMainLayer,islandSideLayer,islandMarkLayer;
  MechanicalCaseView mechanicalCase,mechanicalSatellite;
  MechanicalMovementView mechanicalMovement;
  MechanicalLeverView mechanicalLever;
  StackPanel mechanicalQuickContent;
  ControlTemplate mechanicalReleaseTemplate;
  bool Complication {get{return islandStyleId=="Complication";}}
  static double MechanicalWidth(IslandState s){
   if(!Has(s.Metric))return 68;
   if(s.Metric.Length<=5)return 132;
   if(s.Metric.Length<=8)return 162;
   return 188;
  }
  void EnsureMechanicalVisuals(){
   if(islandMainLayer==null||islandSideLayer==null||islandMarkLayer==null)return;
   if(Complication){
    if(mechanicalCase==null){
     mechanicalCase=new MechanicalCaseView();mechanicalSatellite=new MechanicalCaseView(true);
     islandMainLayer.Children.Insert(0,mechanicalCase);islandSideLayer.Children.Insert(0,mechanicalSatellite);
     mechanicalMovement=new MechanicalMovementView();islandMarkLayer.Children.Add(mechanicalMovement);
     mechanicalLever=new MechanicalLeverView();
    }
    mechanicalCase.Visibility=mechanicalSatellite.Visibility=mechanicalMovement.Visibility=Visibility.Visible;
   }else if(mechanicalCase!=null){
    mechanicalCase.Visibility=mechanicalSatellite.Visibility=mechanicalMovement.Visibility=Visibility.Collapsed;
   }
  }
  void ClearMechanicalVisuals(){
   mechanicalCase=null;mechanicalSatellite=null;mechanicalMovement=null;mechanicalLever=null;
   mechanicalQuickContent=null;islandMainLayer=islandSideLayer=islandMarkLayer=null;
  }
  void MechanicalQuick(bool lever){
   if(quickButton==null||quickLabel==null)return;
   lever=Complication&&lever&&mechanicalLever!=null;
   if(lever){
    if(mechanicalQuickContent==null){
     quickButton.Content=null;
     mechanicalQuickContent=Row(mechanicalLever,quickLabel);
    }
    if(!Object.ReferenceEquals(quickButton.Content,mechanicalQuickContent))quickButton.Content=mechanicalQuickContent;
    if(!Object.ReferenceEquals(quickButton.Template,mechanicalReleaseTemplate)){if(mechanicalReleaseTemplate==null)mechanicalReleaseTemplate=MechanicalReleaseTemplate();quickButton.Template=mechanicalReleaseTemplate;}quickButton.BorderBrush=quickButton.IsKeyboardFocused?B("#BFA978"):Brushes.Transparent;quickButton.Background=Brushes.Transparent;quickButton.Width=87;quickButton.Height=42;
   }else{
    if(mechanicalQuickContent!=null){
     quickButton.Content=null;mechanicalQuickContent.Children.Clear();mechanicalQuickContent=null;quickButton.Template=CurrentIslandTemplate();var repaint=quickButton.Tag as Action<bool>;if(repaint!=null)repaint(false);
    }
    if(!Object.ReferenceEquals(quickButton.Content,quickLabel))quickButton.Content=quickLabel;
    quickButton.Width=53;quickButton.Height=28;
   }
  }
  void SetMechanicalReadout(IslandState s){
   if(!Complication||mechanicalMovement==null)return;
   mechanicalMovement.MotionEnabled=Animate&&!opt.InstantBar;
   mechanicalMovement.Update(s.Kind,s.Progress,s.Metric??"");if(mechanicalMovement.IsMoving)StartIslandClock();
   AutomationProperties.SetName(mechanicalMovement,Has(s.Metric)?s.Title+" "+s.Metric:s.Title);
   headerMark.Width=mechanicalMovement.Width;
   mechanicalMovement.Height=50;compactMark.Visibility=activeMark.Visibility=Visibility.Collapsed;
   metricPlate.Visibility=Visibility.Collapsed;
  }
  IslandState SizeMechanical(IslandState s){
   if(!Complication)return s;
   bool eventStrip=Has(s.Event),sat=Has(s.Secondary);
   double module=MechanicalWidth(s);
   s.Height=Math.Max(s.Height-(eventStrip?21:0),55)+(eventStrip?21:0);
   double textRoom=s.Kind==IslandActivity.Idle?91:s.Kind==IslandActivity.Connected?146:s.Kind==IslandActivity.Receipt?158:132;
   if(opt.CompactIsland)textRoom=Math.Max(75,textRoom-17);
   double key=s.Quick=="Stop"?92:Has(s.Quick)?59:5;
   s.Width=Math.Min(500,Math.Max(s.Width,module+textRoom+key+37+(sat?109:0)));
   return s;
  }
  void ApplyMechanicalFrame(double reveal,double split){
   if(!Complication||mechanicalCase==null)return;
   bool exact=springWidth.Rest&&springHeight.Rest&&springFace.Rest&&springDrawer.Rest&&springSatellite.Rest;
   mechanicalCase.Update(compactHeight,reveal,mechanicalMovement==null?68:mechanicalMovement.Width,warning!=null,exact);
   mechanicalSatellite.Update(34,0,0,false,exact);
   if(mechanicalQuickContent!=null&&quickButton!=null)mechanicalLever.Set(1-Unit(signalImpulse),quickButton.IsPressed,quickButton.IsMouseOver);
  }
  void RestyleKey(Button b,ControlTemplate template){
   b.Template=template;var paint=b.Tag as Action<bool>;if(paint!=null)paint(b.IsPressed);
   SetKeyTypography(b.Content as UIElement);
  }
  void ApplyIslandStyle(string id,bool persist) {
   id=NormalizeIslandStyle(id);bool wasFluid=Fluid;bool changed=id!=islandStyleId;
   islandStyleId=id;
   if(persist)islandStyleSaved=SaveIslandStyle(islandStylePath,id);
   if(!changed)return;
   currentIslandKeyTemplate=null;
   if(islandHull==null||activeMark==null||pill==null)return;
   islandHull.SetSkin(id);satelliteHull.SetSkin(id);activeMark.SetSkin(id);EnsureMechanicalVisuals();SetupFluid();if(Fluid)StartFluidBounds(Math.Max(.75,Math.Min(1.25,opt.Zoom/100.0)));else if(wasFluid)RestoreOrdinaryFluidPosition();
   var key=CurrentIslandTemplate();
   foreach(Button b in islandKeys.Values)RestyleKey(b,key);
   foreach(Button b in new[]{contextButton,quickButton,moreButton,islandPin,trayBack,snooze,stayButton})if(b!=null)RestyleKey(b,key);
   ApplyIslandInks();if(warning==null)UpdateIslandState();else if(wasFluid||Fluid)Morph(true,true);ApplyIslandFrame();
  }
  static readonly FontFamily quietFace=new FontFamily("Segoe UI");
  static readonly FontFamily instrumentFace=new FontFamily("Bahnschrift");
  static readonly FontFamily precisionFace=new FontFamily("Consolas");
  sealed class OriginalKeyInk {
   public FontFamily Face;public FontWeight Weight;public double Size;
   public OriginalKeyInk(TextBlock t){Face=t.FontFamily;Weight=t.FontWeight;Size=t.FontSize;}
  }
  readonly System.Runtime.CompilerServices.ConditionalWeakTable<TextBlock,OriginalKeyInk> islandKeyInks=new System.Runtime.CompilerServices.ConditionalWeakTable<TextBlock,OriginalKeyInk>();
  void SetKeyTypography(UIElement element) {
   if(element==null)return;
   var t=element as TextBlock;
   if(t!=null){
    var old=islandKeyInks.GetValue(t,x=>new OriginalKeyInk(x));
    if(islandStyleId=="Machined"){t.FontFamily=old.Face;t.FontWeight=old.Weight;t.FontSize=old.Size;}
    else {
     t.FontFamily=islandStyleId=="Porcelain"?instrumentFace:quietFace;
     t.FontWeight=islandStyleId=="Prism"?FontWeights.Medium:FontWeights.SemiBold;
     t.FontSize=old.Size;
    }
    return;
   }
   var p=element as Panel;if(p!=null){foreach(UIElement child in p.Children)SetKeyTypography(child);return;}
   var d=element as Decorator;if(d!=null)SetKeyTypography(d.Child);
  }
  Brush MaterialKeyBrush(string fill,bool hot) {
   switch(islandStyleId){
    case "Orbital":return OrbitalStyle.KeyBrush(fill,hot);
    case "Porcelain":return PorcelainStyle.KeyBrush(fill,hot);
    case "Prism":return PrismStyle.KeyBrush(fill,hot);
    case "Complication":return MechanicalKeyBrush(fill,hot);
    case "Fluid":return FluidStyle.KeyBrush(fill,hot);
    default:return KeycapBrush(fill,hot);
   }
  }
  Brush MaterialKeyRim(string fill,bool focus) {
   if(Fluid)return B(focus?"#C1C3C7":"#303236");
   if(Complication)return B(focus?"#C5AD76":fill=="#FFAD36"?"#BFA26A":"#596155");
   if(focus)return B(fill==Tone||fill=="#FFAD36"?"#192020":islandStyleId=="Porcelain"?"#F9FAF3":"#BDC8D0");
   bool active=fill==Tone||fill=="#FFAD36";
   return B(islandStyleId=="Porcelain"?(active?"#6C6758":"#3E403B"):islandStyleId=="Orbital"?(active?"#506C66":"#30404D"):(active?"#74837F":"#3C4652"));
  }
  void ApplyMeterSkin(bool idle){
   int i=Array.IndexOf(IslandSkinIds,islandStyleId); bool old=i==0,ivory=i==2;
   metricPlate.CornerRadius=new CornerRadius(old?3:ivory?5:0);
   metricPlate.Background=!old?Brushes.Transparent:idle?Brushes.Transparent:B("#090F16");
   metricPlate.BorderBrush=!idle&&old?B("#293C48"):Brushes.Transparent;
   if(old)return;
   // Counters sit in a physical reading area, not half a dozen unrelated outlined badges.
   // Porcelain retains a nearly flush satin indentation; the optical designs read directly on their surface.
   if(ivory&&!idle){
    metricPlate.Background=B("#210F1914");
    metricPlate.BorderBrush=B("#2C3B3B30");
   }
  }
  string ActivityInk(IslandActivity kind,string legacy,bool metric){
   if(islandStyleId=="Machined")return legacy;
   if(Fluid)return metric?"#F5F5F7":kind==IslandActivity.Hop||kind==IslandActivity.Macro||kind==IslandActivity.Joining?"#FFD0CA":"#F5F5F7";
   if(Complication)return metric?"#EFE9D9":kind==IslandActivity.Joining?"#FFD4A0":kind==IslandActivity.Replay||kind==IslandActivity.Saving?"#EED9B8":"#E3DCC9";
   if(islandStyleId=="Porcelain"&&metric){
    switch(kind){case IslandActivity.Replay:case IslandActivity.Saving:return "#7B2B21";case IslandActivity.Joining:return "#654315";default:return "#282D28";}
   }
   if(metric&&kind==IslandActivity.Connected)return "#CCE6DD";
   switch(kind){
    case IslandActivity.Replay:case IslandActivity.Saving:return metric?"#FFD1C5":"#FFD2C9";
    case IslandActivity.Macro:return metric?"#EBE2F8":"#EDE6F6";
    case IslandActivity.Hop:return metric?"#E2F3EF":"#BEE1D7";
    case IslandActivity.Joining:return "#FFE0B6";
    default:return metric?"#E9EDEB":legacy;
   }
  }
  void SetIslandType(TextBlock t,bool title,double oldSize,double newSize,string oldColor,string newColor) {
   if(t==null)return;bool old=islandStyleId=="Machined";
   t.FontFamily=old?(title?displayFace:bodyFace):islandStyleId=="Porcelain"?instrumentFace:quietFace;
   t.FontWeight=old?FontWeights.Normal:title?FontWeights.SemiBold:FontWeights.Normal;
   t.FontSize=old?oldSize:newSize;t.Foreground=B(old?oldColor:newColor);
  }
  void RefreshIslandTypography() {
   bool ivory=islandStyleId=="Porcelain",old=islandStyleId=="Machined",prism=islandStyleId=="Prism";
   SetIslandType(capsule,true,13.5,ivory?14:14,"#F2F7FC",ivory?"#222724":Complication?"#F2EBDB":Fluid?"#F6F6F8":"#F1F4F7");
   SetIslandType(subtitleLabel,false,10.7,11,"#A8B9C4",ivory?"#51544F":Complication?"#B8B8A7":Fluid?"#A2A2AA":"#AEBBC7");
   SetIslandType(contextLabel,true,12,12,"#EAF1F5",ivory?"#252A26":Fluid?"#F2F2F5":"#F0F4F5");
   SetIslandType(contextLine,false,10.5,11,"#9DAEB9",ivory?"#55584E":Fluid?"#98989F":"#AAB5BE");
   SetIslandType(shortcutTitle,true,10,10.5,"#A7B7B6",ivory?"#55584E":"#B4BDC4");
   if(valueLabel!=null){valueLabel.FontFamily=old?displayFace:ivory?instrumentFace:prism?precisionFace:quietFace;valueLabel.FontWeight=old?FontWeights.SemiBold:prism?FontWeights.Normal:FontWeights.SemiBold;System.Windows.Documents.Typography.SetNumeralAlignment(valueLabel,old?FontNumeralAlignment.Normal:FontNumeralAlignment.Tabular);}
   if(islandDivider!=null)islandDivider.Background=old?B("#425563"):Brushes.Transparent;
   if(satelliteReplay!=null){
    satelliteReplay.FontFamily=satelliteClicks.FontFamily=old?displayFace:ivory?instrumentFace:quietFace;
    satelliteReplay.FontWeight=satelliteClicks.FontWeight=old?FontWeights.Normal:FontWeights.SemiBold;
    satelliteReplay.Foreground=B(old?"#FF9CA9":Fluid?"#FFA59F":"#FFD1C5");satelliteClicks.Foreground=B(old?"#C4B4FF":Fluid?"#D6C8F6":"#E2D9F3");
   }
  }
  void ApplyIslandInks() {
   RefreshIslandTypography();
   bool ivory=islandStyleId=="Porcelain",old=islandStyleId=="Machined";
   if(eventBand!=null&&eventLabel!=null){
    bool glass=islandStyleId=="Orbital",prism=islandStyleId=="Prism";
    eventBand.CornerRadius=new CornerRadius(Fluid?10:ivory?3:glass?7:prism?1:3);
    eventBand.Background=B(Fluid?"#202124":ivory?"#E1E0D5":glass?"#263542":prism?"#222A31":"#1A2A36");
    eventBand.BorderBrush=Fluid?Brushes.Transparent:B(ivory?"#B6B7A9":glass?"#3E505C":prism?"#424F58":"#3B5664");
    eventLabel.FontFamily=old?bodyFace:ivory?instrumentFace:quietFace;
    eventLabel.Foreground=B(ivory?"#3D453B":old?"#ADD1D8":"#DEE6EA");
   }
   foreach(Button b in islandKeys.Values)SetKeyTypography(b.Content as UIElement);
   foreach(Button b in new[]{contextButton,quickButton,moreButton,islandPin,trayBack,snooze,stayButton})if(b!=null)SetKeyTypography(b.Content as UIElement);
  }
  FrameworkElement MakeIslandStylePicker() {
   var tiles=new UniformGrid{Rows=2,Columns=3};
   var status=T("",12,Muted);
   var radios=new RadioButton[IslandSkinIds.Length];
   var cards=new Border[IslandSkinIds.Length];
   var names=new TextBlock[IslandSkinIds.Length];
   Action refresh=delegate{
    for(int j=0;j<radios.Length;j++){
     if(radios[j]==null)continue;bool on=islandStyleId==IslandSkinIds[j];
     cards[j].Background=B(on?"#1D2D40":"#111923");cards[j].BorderBrush=B(on?"#86E0D0":"#334353");
     names[j].Foreground=B(on?"#C9F7EE":"#DBE2E9");
     radios[j].IsChecked=on;
    }
    int index=Array.IndexOf(IslandSkinIds,islandStyleId);status.Text=(islandStyleSaved?"Selected: ":"Applied for this session only: ")+IslandSkinNames[index]+"   /   "+IslandSkinDescriptions[index]+(islandStyleSaved?"":". Could not save the preference.");
   };
   var clickTemplate=new ControlTemplate(typeof(RadioButton));
   var content=new FrameworkElementFactory(typeof(ContentPresenter));content.SetValue(ContentPresenter.HorizontalAlignmentProperty,HorizontalAlignment.Stretch);clickTemplate.VisualTree=content;
   for(int j=0;j<IslandSkinIds.Length;j++){
    int i=j;var label=names[i]=Label(IslandSkinNames[i],12,"#DBE2E9",true);label.HorizontalAlignment=HorizontalAlignment.Center;label.Margin=new Thickness(0,3,0,0);
    var mark=new IslandMarkV4();mark.SetSkin(IslandSkinIds[i]);mark.Width=49;mark.Height=29;mark.Update(IslandActivity.Hop,.62,"#8CE3D7");mark.HorizontalAlignment=HorizontalAlignment.Center;
    var sample=new Grid{Width=94,Height=35};
    if(IslandSkinIds[i]=="Complication"){
     var caseView=new MechanicalCaseView();caseView.Update(35,0,85,false);sample.Children.Add(caseView);
     var movement=new MechanicalMovementView();movement.MotionEnabled=false;movement.Update(IslandActivity.Hop,.62,"01:04");var mount=new Viewbox{Stretch=Stretch.Uniform,Child=movement};sample.Children.Add(mount);
    }else{
     var hull=new IslandHull();hull.SetSkin(IslandSkinIds[i]);hull.Update(IslandActivity.Hop,false,"#8CE3D7",0,35,0);sample.Children.Add(hull);sample.Children.Add(mark);
    }
    var card=cards[i]=new Border{CornerRadius=new CornerRadius(8),Padding=new Thickness(3,5,3,6),Margin=new Thickness(2),BorderThickness=new Thickness(1.2),Child=Col(sample,label)};
    var radio=radios[i]=new RadioButton{GroupName="BestClientIslandFinish",Template=clickTemplate,Content=card,HorizontalContentAlignment=HorizontalAlignment.Stretch,Cursor=Cursors.Hand,ToolTip=IslandSkinDescriptions[i],MinHeight=58};
    AutomationProperties.SetName(radio,"Island style: "+IslandSkinNames[i]);AutomationProperties.SetHelpText(radio,IslandSkinDescriptions[i]);
    radio.GotKeyboardFocus+=delegate{card.BorderBrush=B("#FFFFFF");};radio.LostKeyboardFocus+=delegate{card.BorderBrush=B(islandStyleId==IslandSkinIds[i]?"#86E0D0":"#334353");};
    radio.Checked+=delegate{if(islandStyleId!=IslandSkinIds[i]){ApplyIslandStyle(IslandSkinIds[i],true);refresh();}};
    tiles.Children.Add(radio);
   }
   refresh();
   return Col(T("Island style",15,Ink,true),Gap(tiles,0,5,0,4),status);
  }
 }
}
