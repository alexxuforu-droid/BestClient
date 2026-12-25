using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Hopline {
 public sealed partial class Shell {
  bool Fluid {get{return islandStyleId=="Fluid";}}
  Panel fluidSurfaceLayer;
  StackPanel fluidSatelliteLabels;
  FluidBridgeView fluidBridge;
  readonly Dictionary<Button,TranslateTransform> fluidKeyMotion=new Dictionary<Button,TranslateTransform>();
  TranslateTransform fluidTitleMotion,fluidSubtitleMotion,fluidMetricMotion;
  double fluidValueImpulse;
  long fluidLastMetricPulse;
  static double LiquidEase(double x){return Scurve(x);}
  // Geometry across the actual main/pod boundaries. As the secondary activity
  // separates, the neck narrows to a point and disappears; the reverse path
  // uses the same geometry and retained spring positions. This isn't a
  // picture of an animation or a cross-fade between separately drawn pills.
  sealed class FluidBridgeView:FrameworkElement {
   double mainX,gap,podW,center,halfH,amount;
   public FluidBridgeView(){IsHitTestVisible=false;Focusable=false;}
   public double Neck {get{return amount;}}
   public void Update(double w,double h,double main,double gapSize,double satelliteWidth,double satelliteCenter,double satelliteHeight,double strain,bool show){
    Width=w;Height=h;
    double m=show&&satelliteWidth>2.0?Unit(strain):0;
    if(Math.Abs(main-mainX)<.001&&Math.Abs(gapSize-gap)<.001&&Math.Abs(satelliteWidth-podW)<.001&&Math.Abs(satelliteCenter-center)<.001&&Math.Abs(satelliteHeight*.5-halfH)<.001&&Math.Abs(m-amount)<.0005)return;
    mainX=main;gap=gapSize;podW=satelliteWidth;center=satelliteCenter;halfH=satelliteHeight*.5;amount=m;InvalidateVisual();
   }
   protected override void OnRender(DrawingContext dc){
    if(amount<.015||podW<2||ActualWidth<20||ActualHeight<12)return;
    double touch=Math.Min(19,Math.Max(3,podW*.45));
    double x0=Math.Max(0,mainX-23),x1=mainX+gap+touch;
    x1=Math.Min(ActualWidth,x1);
    if(x1<=x0+1)return;
    double podHalf=Math.Min(halfH*.89,Math.Max(1.7,podW*.47));
    double mainHalf=Math.Min(20,Math.Max(5,halfH*.95));
    double throat=Math.Min(mainHalf,podHalf)*amount*amount;
    if(throat<.3)return;
    // Near the tangent join the derivative is horizontal, not a hard triangle.
    // The narrow centre is symmetrically damped; the anchors are under the solid lobes.
    double mx=mainX+gap*.5, span=x1-x0;
    double leftHook=Math.Max(3,(mx-x0)*.62),rightHook=Math.Max(3,(x1-mx)*.60);
    var g=new StreamGeometry();using(var f=g.Open()){
     f.BeginFigure(new Point(x0,center-mainHalf),true,true);
     f.BezierTo(new Point(x0+leftHook,center-mainHalf),new Point(mx-leftHook*.40,center-throat),new Point(mx,center-throat),true,true);
     f.BezierTo(new Point(mx+rightHook*.40,center-throat),new Point(x1-rightHook,center-podHalf),new Point(x1,center-podHalf),true,true);
     f.LineTo(new Point(x1,center+podHalf),true,true);
     f.BezierTo(new Point(x1-rightHook,center+podHalf),new Point(mx+rightHook*.40,center+throat),new Point(mx,center+throat),true,true);
     f.BezierTo(new Point(mx-leftHook*.40,center+throat),new Point(x0+leftHook,center+mainHalf),new Point(x0,center+mainHalf),true,true);
    }
    g.Freeze();dc.DrawGeometry(FluidStyle.Body,null,g);
   }
  }
  void SetupFluid(){
   if(fluidSurfaceLayer==null)return;
   if(Fluid){
    if(fluidBridge==null){fluidBridge=new FluidBridgeView();fluidSurfaceLayer.Children.Insert(0,fluidBridge);}
    fluidBridge.Visibility=Visibility.Visible;
    if(fluidTitleMotion==null){
     fluidTitleMotion=new TranslateTransform();fluidSubtitleMotion=new TranslateTransform();fluidMetricMotion=new TranslateTransform();
     capsule.RenderTransform=fluidTitleMotion;subtitleLabel.RenderTransform=fluidSubtitleMotion;valueLabel.RenderTransform=fluidMetricMotion;
    }
   }else ResetFluidPresentation();
  }
  void ResetFluidPresentation(){
   if(fluidBridge!=null)fluidBridge.Visibility=Visibility.Collapsed;
   if(fluidSatelliteLabels!=null)fluidSatelliteLabels.Opacity=1;
   if(fluidTitleMotion!=null){
    capsule.RenderTransform=Transform.Identity;subtitleLabel.RenderTransform=Transform.Identity;valueLabel.RenderTransform=Transform.Identity;
    capsule.Opacity=subtitleLabel.Opacity=valueLabel.Opacity=1;subtitleLabel.MaxHeight=double.PositiveInfinity;
    eventLabel.TextTrimming=TextTrimming.None;shortcutTitle.Text="SHORTCUTS";shortcutTitle.TextTrimming=TextTrimming.None;shortcutTitle.ToolTip=null;
    foreach(var item in fluidKeyMotion){item.Key.RenderTransform=Transform.Identity;item.Key.Opacity=1;}fluidKeyMotion.Clear();
    fluidTitleMotion=fluidSubtitleMotion=fluidMetricMotion=null;fluidValueImpulse=0;
   }
  }
  void DropFluid(){
   fluidBridge=null;fluidSurfaceLayer=null;fluidSatelliteLabels=null;fluidTitleMotion=fluidSubtitleMotion=fluidMetricMotion=null;
   fluidKeyMotion.Clear();fluidValueImpulse=0;fluidLastMetricPulse=0;
  }
  IslandState SizeFluid(IslandState s){
   if(!Fluid)return s;
   bool compact=opt.CompactIsland,sat=Has(s.Secondary),evt=Has(s.Event);
   double w,h;
   switch(s.Kind){
    case IslandActivity.Idle:w=compact?148:176;h=38;break;
    case IslandActivity.Connected:
     w=Math.Min(330,Math.Max(compact?233:252,s.Title.Length*7.65+112));h=42;break;
    case IslandActivity.Joining:w=compact?310:328;h=48;break;
    case IslandActivity.Hop:w=compact?306:324;h=48;break;
    case IslandActivity.Replay:case IslandActivity.Saving:w=compact?324:342;h=47;break;
    case IslandActivity.Macro:
     w=Math.Min(445,(compact?297:315)+Math.Max(0,(s.Metric??"").Length-3)*10.0);h=46;break;
    default:w=Math.Min(432,Math.Max(compact?290:308,(s.Subtitle??"").Length*5.35+96));h=44;break;
   }
   if(DirectQuick(s.Quick))w=Math.Min(470,Math.Max(w+58,s.Kind==IslandActivity.Idle&&s.DirectPlace!=null?Math.Min(324,128+s.Title.Length*7.65):206));
   double livePod=FluidSecondaryWidth(s);if(sat){s.InlineSecondary=FluidBounded&&w+livePod>FluidLimitWidth;if(s.InlineSecondary){h+=FluidInlineHeight(s);livePod=0;}else{w+=livePod;h=Math.Max(47,h);}}
   if(evt){h+=21;w=Math.Max(w,Math.Min(490,(s.Event??"").Length*5.15+55+(sat?livePod:0)));}
   s.Width=Math.Min(FluidBounded?Math.Min(520,FluidLimitWidth):520,w);s.Height=h;
   return s;
  }
  const double FluidSplitTarget=116;
  double FluidSecondaryWidth(IslandState s){
   if(!Has(s.Secondary))return 0;
   // The detached pod is content-sized too. Typical two-line data occupies
   // the standard 108-DIP face; exceptional literal counts get more room.
   double width=FluidSplitTarget;
   if(recorder!=null&&s.Kind!=IslandActivity.Replay&&s.Kind!=IslandActivity.Saving){
    string label=replay.Phase==ReplayPhase.Saving?"SAVING":"REC  "+Duration(buffered);
    width=Math.Max(width,label.Length*6.25+24);
   }
   if(clicking&&s.Kind!=IslandActivity.Macro){
    string label=delivered.ToString("N0")+" clicks";
    width=Math.Max(width,label.Length*6.25+24);
   }
   return Math.Min(158,Math.Ceiling(width));
  }
  double FluidOpenWidth(double satellite){
   double detail=Has(activity.Detail)?Math.Min(265,Math.Max(126,activity.Detail.Length*6.5)):126;
   // Context is measured independently from the compact live task. No fixed
   // maximal width for a small idle dock or a single activity.
   double body=Math.Max(362,225+detail);
   return Math.Min(FluidLimitWidth,Math.Max(compactWidth,body+satellite));
  }
  void NoteFluidMetric(IslandState next,bool force){
   if(!Fluid||force||!Animate||opt.InstantBar||next.Kind!=activity.Kind||!Has(next.Metric)||next.Metric==activity.Metric)return;
   if(next.Kind!=IslandActivity.Hop&&next.Kind!=IslandActivity.Replay&&next.Kind!=IslandActivity.Saving&&next.Kind!=IslandActivity.Macro&&next.Kind!=IslandActivity.Joining)return;
   // Never delay an actual value. Its native text changes immediately; the
   // two-DIP ink settle only signals that a literal counter has changed.
   if(next.Kind==IslandActivity.Macro&&fluidLastMetricPulse!=0&&Now-fluidLastMetricPulse<130)return;
   fluidValueImpulse=1;fluidLastMetricPulse=Now;StartIslandClock();
  }
  void FluidKey(Button key,double x,double y,double opacity){
   if(key==null)return;
   TranslateTransform t;if(!fluidKeyMotion.TryGetValue(key,out t)){t=new TranslateTransform();fluidKeyMotion.Add(key,t);key.RenderTransform=t;}
   t.X=x;t.Y=y;key.Opacity=opacity;
  }
  void ApplyFluidPresentation(double w,double h,double open,double drawer,double mainW,double satWidth,double satGap,double satY,double satH,double room){
   if(!Fluid||fluidBridge==null)return;
   double strain=1-LiquidEase((satWidth-54)/49);
   fluidBridge.Update(w,h,mainW,satGap,satWidth,satY+satH*.5,satH,strain,warning==null);
   if(fluidSatelliteLabels!=null)fluidSatelliteLabels.Opacity=LiquidEase((satWidth-54)/45);
   if(fluidTitleMotion!=null){
    double flip=signalImpulse;
    fluidTitleMotion.Y=-2.6*flip;fluidSubtitleMotion.Y=2.2*flip;fluidMetricMotion.Y=2.4*fluidValueImpulse;
    capsule.Opacity=1-.16*flip;valueLabel.Opacity=1-.10*fluidValueImpulse;
    bool quiet=activity.Kind==IslandActivity.Idle||activity.Kind==IslandActivity.Connected;
    if(quiet){
     double ink=warning==null?LiquidEase((open-.12)/.53):0;
     subtitleLabel.Visibility=ink>.001?Visibility.Visible:Visibility.Collapsed;
     subtitleLabel.MaxHeight=13.8*ink;subtitleLabel.Opacity=ink*(1-.12*flip);
    }else{
     subtitleLabel.Visibility=Visibility.Visible;subtitleLabel.MaxHeight=double.PositiveInfinity;subtitleLabel.Opacity=1-.12*flip;
    }
    eventLabel.TextTrimming=TextTrimming.CharacterEllipsis;
   }
   if(warning!=null)return;
   double body=LiquidEase(room/.85)*LiquidEase((open-.10)/.60);
   islandBody.Opacity=body;
   double i=LiquidEase((open-.12)/.52),a=LiquidEase((open-.31)/.56);
   revealCopy.Y=-4*(1-i);revealActions.Y=4*(1-a);
   contextCopy.Opacity=i;contextControls.Opacity=a;
   // Native actions are staggered by available surface, but all finish before
   // the existing hit-test gate enables their actual handlers.
   Button[] action={contextButton,moreButton,islandPin};
   for(int j=0;j<action.Length;j++){
    double q=LiquidEase((open-.34-.036*j)/.48);
    FluidKey(action[j],0,6*(1-q),.18+.82*q);
   }
   double contextAlpha=1-LiquidEase(drawer/.53),trayAlpha=LiquidEase((drawer-.24)/.76);
   contextRow.Opacity=contextAlpha;trayPanel.Opacity=trayAlpha;contextRow.Visibility=contextAlpha>.001?Visibility.Visible:Visibility.Hidden;trayPanel.Visibility=trayAlpha>.001?Visibility.Visible:Visibility.Hidden;
   contextShift.X=-12*(1-contextAlpha);drawerShift.X=12*(1-trayAlpha);
   shortcutTitle.Text=(islandTray&&Has(activity.Secondary))?activity.Secondary:"SHORTCUTS";
   shortcutTitle.TextTrimming=TextTrimming.CharacterEllipsis;shortcutTitle.ToolTip=(islandTray&&Has(activity.Secondary))?activity.Secondary:null;
   if(islandTray&&rail!=null&&islandActionList!=null){
    double available=w-24,rowLeft=(available-islandActionWidth)*.5;
    for(int j=0;j<visibleActions.Count;j++){
     int col=FluidBounded&&fluidRailRows>1?j%fluidRailColumns:j;
    double x=rowLeft+col*59,clearance=Math.Min(x,available-x-56);
     double rise=LiquidEase((drawer-.20-.021*j)/.50);
     FluidKey(islandKeys[visibleActions[j]],(col-((FluidBounded&&fluidRailRows>1?fluidRailColumns:visibleActions.Count)-1)*.5)*1.8*(1-rise),7*(1-rise),LiquidEase((clearance+5)/5)*rise);
    }
   }
  }
 }
}