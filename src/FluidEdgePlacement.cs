using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Forms=System.Windows.Forms;

namespace Hopline {
 public sealed partial class Shell {
  struct FluidEdgeSolution {
   public Rect Visible,Host;
   public double OffsetX,OffsetY,Left,Top,Right,Bottom;
   public int DockX,DockY;
  }
  static double Finite(double x,double fallback){return Double.IsNaN(x)||Double.IsInfinity(x)?fallback:x;}
  static double Between(double x,double lo,double hi){if(hi<lo)return lo;return Math.Max(lo,Math.Min(hi,x));}
  static double EdgeWeight(double d){return 1-Scurve(Math.Max(0,d)/30.0);}
  static FluidEdgeSolution SolveFluidEdge(Rect work,Point anchor,Size hull,Size host,double scale,int dockX,int dockY){
   if(work.IsEmpty||work.Width<1||work.Height<1)work=new Rect(0,0,1920,1080);
   scale=Between(Finite(scale,1),.75,1.25);
   double bw=Math.Min(work.Width,Math.Max(1,Finite(hull.Width,126)*scale));
   double bh=Math.Min(work.Height,Math.Max(1,Finite(hull.Height,38)*scale));
   double hw=Math.Max(bw,Math.Max(1,Finite(host.Width,576)*scale));
   double hh=Math.Max(bh,Math.Max(1,Finite(host.Height,172)*scale));
   double ax=Finite(anchor.X,work.Left+work.Width*.5),ay=Finite(anchor.Y,work.Top+9);
   double left=ax-bw*.5,top=ay;
   // Dock flags are explicit anchors, not irreversible state changes from an
   // expansion that happens to pass near a display boundary. During a drag
   // the suggested axes are computed, and committed only on mouse release.
   int dx=Math.Sign(dockX),dy=Math.Sign(dockY);
   double dl=left-work.Left,dr=work.Right-left-bw,dt=top-work.Top,db=work.Bottom-top-bh;
   if(dx==0){if(dl<=5&&dl<=dr)dx=-1;else if(dr<=5)dx=1;}
   if(dy==0){if(dt<=5&&dt<=db)dy=-1;else if(db<=5)dy=1;}
   if(dx<0)left=work.Left;
   else if(dx>0)left=work.Right-bw;
   else {
    double l=EdgeWeight(dl),r=EdgeWeight(dr);
    if(l>r)left=work.Left+dl*(1-.63*l);
    else if(r>0)left=work.Right-bw-dr*(1-.63*r);
   }
   if(dy<0)top=work.Top;
   else if(dy>0)top=work.Bottom-bh;
   else{
    double t=EdgeWeight(dt),b=EdgeWeight(db);
    if(t>b)top=work.Top+dt*(1-.63*t);
    else if(b>0)top=work.Bottom-bh-db*(1-.63*b);
   }
   left=Between(left,work.Left,work.Right-bw);top=Between(top,work.Top,work.Bottom-bh);
   var visible=new Rect(left,top,bw,bh);
   // The window remains mostly inside the monitor and may be larger than its
   // visible liquid surface. During an edge-anchored spring, the HWND origin is
   // stable while only the native pill translates/changes dimensions inside it.
   double wx=dx<0?work.Left:dx>0?work.Right-hw:ax-hw*.5;
   double wy=dy<0?work.Top:dy>0?work.Bottom-hh:ay-4*scale;
   if(hw<=work.Width)wx=Between(wx,work.Left,work.Right-hw);
   else wx=Between(wx,work.Right-hw,work.Left);
   if(hh<=work.Height)wy=Between(wy,work.Top,work.Bottom-hh);
   else wy=Between(wy,work.Bottom-hh,work.Top);
   wx=Between(wx,visible.Right-hw,visible.Left);
   wy=Between(wy,visible.Bottom-hh,visible.Top);
   var ans=new FluidEdgeSolution{Visible=visible,Host=new Rect(wx,wy,hw,hh),DockX=dx,DockY=dy};
   ans.OffsetX=(visible.Left-wx)/scale-(hw/scale-bw/scale)*.5;
   ans.OffsetY=(visible.Top-wy)/scale-4;
   ans.Left=EdgeWeight(visible.Left-work.Left);ans.Right=EdgeWeight(work.Right-visible.Right);
   ans.Top=EdgeWeight(visible.Top-work.Top);ans.Bottom=EdgeWeight(work.Bottom-visible.Bottom);
   // Unless the whole surface literally fills a tiny display, the opposite
   // edge must not become artificially wet simply because the space is small.
   if(ans.Left>.999&&ans.Right<.999)ans.Right=0;else if(ans.Right>.999&&ans.Left<.999)ans.Left=0;
   if(ans.Top>.999&&ans.Bottom<.999)ans.Bottom=0;else if(ans.Bottom>.999&&ans.Top<.999)ans.Top=0;
   return ans;
  }
  bool fluidEdgeActive,fluidEdgeFixture,fluidDragging,fluidApplyingPlacement,fluidRefreshQueued;
  double fluidScale=1,fluidGrabX=.5,fluidGrabY=.5,fluidHostHeight=172;
  int fluidDockX,fluidDockY;
  Rect fluidEdgeWork;
  Point fluidAnchor,fluidDragScreen;
  string fluidMonitorName;
  FluidEdgeSolution fluidEdgeSolution;
  TranslateTransform fluidPosition;
  Grid islandHostGrid;
  Grid fluidContextGrid;
  Border fluidContextFrame,fluidTrayFrame;
  StackPanel fluidNormalRail;
  Panel fluidWrapRail;
  List<UIElement> fluidActionEntries;
  int fluidRailColumns=9,fluidRailRows=1;
  bool fluidContextStacked;
  StackPanel fluidInlinePanel;
  TextBlock fluidInlineReplay,fluidInlineClicks;
  bool FluidBounded {get{return Fluid&&fluidEdgeActive&&!fluidEdgeWork.IsEmpty&&fluidEdgeWork.Width>0&&fluidEdgeWork.Height>0;}}
  double FluidLimitWidth {get{return FluidBounded?Math.Min(552,fluidEdgeWork.Width/fluidScale):552;}}
  double FluidLimitHeight {get{return FluidBounded?Math.Min(fluidHostHeight-14,fluidEdgeWork.Height/fluidScale):Tall;}}
  double FluidInlineHeight(IslandState s){
   if(!Fluid||!s.InlineSecondary)return 0;
   return (recorder!=null&&s.Kind!=IslandActivity.Replay&&s.Kind!=IslandActivity.Saving&&clicking&&s.Kind!=IslandActivity.Macro)?29:18;
  }
  double FluidSplitFor(IslandState s){return s.InlineSecondary?0:FluidSecondaryWidth(s);}
  StackPanel edgeWarningLine,edgeWarningTimer,edgeWarningActions;
  double FluidWarningHeight(){
   if(!FluidBounded||FluidLimitWidth>=476)return 66;
   return Math.Max(120,FluidLimitWidth-27)<258?137:91;
  }
  void RegisterEdgeWarning(StackPanel line,StackPanel timer,StackPanel actions){
   edgeWarningLine=line;edgeWarningTimer=timer;edgeWarningActions=actions;ConfigureEdgeWarning();
  }
  void ClearEdgeWarning(){edgeWarningLine=edgeWarningTimer=edgeWarningActions=null;}
  void ConfigureEdgeWarning(){
   if(edgeWarningLine==null||warning==null||snooze==null||stayButton==null)return;
   bool narrow=FluidBounded&&FluidLimitWidth<476;
   if(!narrow){
    edgeWarningLine.Orientation=Orientation.Horizontal;edgeWarningTimer.HorizontalAlignment=HorizontalAlignment.Stretch;
    edgeWarningActions.Orientation=Orientation.Horizontal;edgeWarningActions.Margin=new Thickness(10,0,0,0);
    stayButton.Margin=new Thickness(10,0,0,0);snooze.Width=166;stayButton.Width=112;return;
   }
   double available=Math.Max(120,FluidLimitWidth-27);
   edgeWarningLine.Orientation=Orientation.Vertical;edgeWarningTimer.HorizontalAlignment=HorizontalAlignment.Center;
   edgeWarningActions.Margin=new Thickness(0,5,0,0);
   if(available<258){
    edgeWarningActions.Orientation=Orientation.Vertical;
    snooze.Width=Math.Min(166,available);stayButton.Width=Math.Min(120,available);
    stayButton.Margin=new Thickness(0,5,0,0);
   }else{
    edgeWarningActions.Orientation=Orientation.Horizontal;stayButton.Margin=new Thickness(8,0,0,0);
    snooze.Width=Math.Min(166,Math.Max(140,available-104));stayButton.Width=Math.Min(112,available-snooze.Width-8);
   }
  }
  double FluidContextHeight {get{return FluidBounded&&fluidContextStacked?72:42;}}
  double FluidTrayHeight {get{return FluidBounded&&fluidRailRows>1?25+50*fluidRailRows:75;}}
  double FluidOpenExtra(bool all){return all?(FluidBounded&&fluidRailRows>1?FluidTrayHeight+7:82):(FluidBounded&&fluidContextStacked?FluidContextHeight+9:54);}
  void SetFluidEdgeFixture(Rect work,Point anchor,int dockX,int dockY){
   if(island==null||pill==null||!preview)return;
   fluidEdgeFixture=true;fluidEdgeActive=true;fluidEdgeWork=work;fluidAnchor=anchor;fluidDockX=Math.Sign(dockX);fluidDockY=Math.Sign(dockY);
   fluidScale=Math.Max(.75,Math.Min(1.25,opt.Zoom/100.0));
   ConfigureFluidBounds();UpdateIslandState(true);
  }
  void ClearFluidEdgeFixture(){
   if(!preview)return;fluidEdgeFixture=false;RestoreOrdinaryFluidPosition();if(island!=null&&pill!=null)UpdateIslandState(true);
  }
  void DropFluidEdge(){
   fluidEdgeActive=fluidEdgeFixture=fluidDragging=fluidApplyingPlacement=fluidRefreshQueued=false;fluidDockX=fluidDockY=0;
   fluidEdgeWork=Rect.Empty;fluidMonitorName=null;fluidPosition=null;islandHostGrid=null;fluidContextGrid=null;fluidContextFrame=fluidTrayFrame=null;
   fluidNormalRail=null;fluidWrapRail=null;fluidActionEntries=null;fluidRailColumns=9;fluidRailRows=1;fluidContextStacked=false;
   fluidInlinePanel=null;fluidInlineReplay=fluidInlineClicks=null;ClearEdgeWarning();fluidHostHeight=172;fluidScale=1;
  }
  void BuildFluidInline(Canvas canvas){
   fluidInlineReplay=Label("",10.2,"#FFA59F",true);fluidInlineClicks=Label("",10.2,"#D6C8F6",true);
   fluidInlineReplay.FontFamily=fluidInlineClicks.FontFamily=quietFace;
   fluidInlineReplay.HorizontalAlignment=fluidInlineClicks.HorizontalAlignment=HorizontalAlignment.Center;
   fluidInlinePanel=Col(fluidInlineReplay,Gap(fluidInlineClicks,0,1));fluidInlinePanel.Visibility=Visibility.Collapsed;fluidInlinePanel.IsHitTestVisible=false;
   canvas.Children.Add(fluidInlinePanel);
  }
  void ConfigureFluidBounds(){
   if(island==null||pill==null)return;
   double limit=FluidLimitWidth;
   double nextHost=FluidBounded&&limit<548?Math.Min(290,Math.Max(Tall+14,fluidEdgeWork.Height/fluidScale+4)):Tall+14;
   fluidHostHeight=nextHost;
   if(islandHostGrid!=null)islandHostGrid.Height=fluidHostHeight;
   double windowHeight=fluidHostHeight*fluidScale;
   if(Math.Abs(island.Height-windowHeight)>.05)island.Height=windowHeight;
   bool stack=FluidBounded&&(limit-FluidSplitFor(activity))<370;
   if(fluidContextGrid!=null&&stack!=fluidContextStacked){
    fluidContextStacked=stack;fluidContextGrid.ColumnDefinitions.Clear();fluidContextGrid.RowDefinitions.Clear();
    if(stack){
     fluidContextGrid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
     fluidContextGrid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
     fluidContextGrid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
     Grid.SetColumn(contextCopy,0);Grid.SetRow(contextCopy,0);Grid.SetColumn(contextControls,0);Grid.SetRow(contextControls,1);
     contextControls.HorizontalAlignment=HorizontalAlignment.Center;contextControls.Margin=new Thickness(0,4,0,0);
    }else{
     fluidContextGrid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
     fluidContextGrid.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
     Grid.SetColumn(contextCopy,0);Grid.SetRow(contextCopy,0);Grid.SetColumn(contextControls,1);Grid.SetRow(contextControls,0);
     contextControls.HorizontalAlignment=HorizontalAlignment.Stretch;contextControls.Margin=new Thickness(0);
    }
   }
   if(fluidContextFrame!=null)fluidContextFrame.Height=FluidContextHeight;
   // Keep the existing nine native buttons; wrap their same UIElements on a
   // narrow workarea. Nothing becomes unreachable beyond an offscreen rail.
   int n=visibleActions.Count,cols=FluidBounded?Math.Max(1,Math.Min(Math.Max(1,n),(int)Math.Floor((limit-24+3)/59))):Math.Max(1,n);
   bool wrap=FluidBounded&&n>cols;
   int rows=wrap?(n+cols-1)/cols:1;
   if(fluidNormalRail!=null&&rail!=null){
    var lane=rail.Child as Canvas;
    if(lane!=null&&(cols!=fluidRailColumns||rows!=fluidRailRows||wrap!=(fluidWrapRail!=null))){
     if(fluidActionEntries==null)fluidActionEntries=fluidNormalRail.Children.Cast<UIElement>().ToList();
     if(fluidWrapRail!=null){fluidWrapRail.Children.Clear();lane.Children.Remove(fluidWrapRail);fluidWrapRail=null;}
     fluidNormalRail.Children.Clear();lane.Children.Remove(fluidNormalRail);
     if(wrap){
      var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=cols,Rows=rows,Width=cols*59,Height=rows*50-3};fluidWrapRail=grid;
      foreach(var child in fluidActionEntries)grid.Children.Add(child);lane.Children.Add(grid);islandActionList=grid;islandActionWidth=cols*59;
     }else{
      foreach(var child in fluidActionEntries)fluidNormalRail.Children.Add(child);
      lane.Children.Add(fluidNormalRail);islandActionList=fluidNormalRail;islandActionWidth=Math.Max(0,n*59-3);fluidNormalRail.Width=islandActionWidth;
     }
    }
   }
   fluidRailColumns=cols;fluidRailRows=rows;
   if(rail!=null)rail.Height=rows>1?rows*50-3:47;
   if(fluidTrayFrame!=null)fluidTrayFrame.Height=FluidTrayHeight;ConfigureEdgeWarning();
  }
  Rect FluidWorkFor(Forms.Screen screen){
   var area=screen.WorkingArea;var ps=island==null?null:PresentationSource.FromVisual(island);
   var matrix=ps!=null?ps.CompositionTarget.TransformFromDevice:Matrix.Identity;
   return Rect.Transform(new Rect(area.X,area.Y,area.Width,area.Height),matrix);
  }
  Point DesktopDip(Point pixel){
   var ps=island==null?null:PresentationSource.FromVisual(island);
   return ps==null?pixel:ps.CompositionTarget.TransformFromDevice.Transform(pixel);
  }
  Forms.Screen FindFluidMonitor(){
   if(!String.IsNullOrEmpty(fluidMonitorName)){
    var chosen=Forms.Screen.AllScreens.FirstOrDefault(x=>String.Equals(x.DeviceName,fluidMonitorName,StringComparison.OrdinalIgnoreCase));
    if(chosen!=null)return chosen;
   }
   if(!String.IsNullOrEmpty(opt.FluidMonitor)){
    var chosen=Forms.Screen.AllScreens.FirstOrDefault(x=>String.Equals(x.DeviceName,opt.FluidMonitor,StringComparison.OrdinalIgnoreCase));
    if(chosen!=null)return chosen;
   }
   if(island!=null){
    var ps=PresentationSource.FromVisual(island);if(ps!=null){
     var abs=ps.CompositionTarget.TransformToDevice.Transform(new Point(island.Left+island.Width*.5,island.Top+20));
     return Forms.Screen.FromPoint(new System.Drawing.Point((int)abs.X,(int)abs.Y));
    }
   }
   return Forms.Screen.PrimaryScreen;
  }
  void StartFluidBounds(double scale){
   fluidScale=scale;if(!Fluid||island==null||pill==null)return;
   if(fluidEdgeFixture){fluidEdgeActive=true;ConfigureFluidBounds();return;}
   if(preview)return; // ordinary detached fixtures are byte-identical until a virtual workarea is explicitly supplied
   var screen=FindFluidMonitor();if(screen==null)return;
   fluidEdgeWork=FluidWorkFor(screen);fluidMonitorName=screen.DeviceName;
   if(opt.FluidEdgePlaced){
    fluidEdgeActive=true;fluidDockX=Math.Sign(opt.FluidDockX);fluidDockY=Math.Sign(opt.FluidDockY);
    fluidAnchor=new Point(fluidEdgeWork.Left+Unit(opt.FluidAnchorU)*fluidEdgeWork.Width,fluidEdgeWork.Top+Unit(opt.FluidAnchorV)*fluidEdgeWork.Height);
   }else if(fluidEdgeWork.Width/scale<552||fluidEdgeWork.Height/scale<Tall+14){
    fluidEdgeActive=true;fluidDockX=fluidDockY=0;fluidAnchor=new Point(fluidEdgeWork.Left+fluidEdgeWork.Width*.5,fluidEdgeWork.Top+9);
   }else if(fluidEdgeActive){RestoreOrdinaryFluidPosition();return;}else fluidEdgeActive=false;
   ConfigureFluidBounds();
  }
  void RestoreOrdinaryFluidPosition(){
   if(pill==null)return;
   fluidEdgeActive=false;fluidDragging=false;if(!fluidEdgeFixture)fluidDockX=fluidDockY=0;
   if(fluidPosition!=null){pill.RenderTransform=Transform.Identity;fluidPosition=null;}
   if(islandHull!=null)islandHull.Edge(0,0,0,0);if(satelliteHull!=null)satelliteHull.Edge(0,0,0,0);
   if(fluidInlinePanel!=null)fluidInlinePanel.Visibility=Visibility.Collapsed;
   ConfigureFluidBounds();
   if(island!=null&&!preview){
    var ps=PresentationSource.FromVisual(island);Forms.Screen screen=null;
    double desiredX=opt.Center==0?SystemParameters.WorkArea.Left+SystemParameters.WorkArea.Width*.5:opt.Center;
    double desiredY=opt.Top==0?SystemParameters.WorkArea.Top+9:opt.Top;
    if(ps!=null){var px=ps.CompositionTarget.TransformToDevice.Transform(new Point(desiredX,desiredY));screen=Forms.Screen.FromPoint(new System.Drawing.Point((int)px.X,(int)px.Y));}
    if(screen==null)screen=Forms.Screen.PrimaryScreen;
    if(screen!=null){Rect work=FluidWorkFor(screen);
     double center=opt.Center==0?work.Left+work.Width*.5:opt.Center;
     island.Left=Between(center-island.Width*.5,work.Left,work.Right-island.Width);
     island.Top=Between(opt.Top==0?work.Top+9:opt.Top,work.Top,work.Bottom-island.Height);
    }
   }
  }
  void FluidEdgeForFrame(double w,double h){
   if(!FluidBounded||pill==null||island==null)return;
   var solution=SolveFluidEdge(fluidEdgeWork,fluidAnchor,new Size(w,h),new Size(576,fluidHostHeight),fluidScale,fluidDragging?0:fluidDockX,fluidDragging?0:fluidDockY);
   fluidEdgeSolution=solution;
   if(fluidPosition==null){fluidPosition=new TranslateTransform();pill.RenderTransform=fluidPosition;}
   if(Math.Abs(fluidPosition.X-solution.OffsetX)>.001)fluidPosition.X=solution.OffsetX;
   if(Math.Abs(fluidPosition.Y-solution.OffsetY)>.001)fluidPosition.Y=solution.OffsetY;
   fluidApplyingPlacement=true;
   try{
    if(Math.Abs(island.Left-solution.Host.Left)>.05)island.Left=solution.Host.Left;
    if(Math.Abs(island.Top-solution.Host.Top)>.05)island.Top=solution.Host.Top;
   }finally{fluidApplyingPlacement=false;}
  }
  double EdgePodY(double y,double h,double podH){
   if(!FluidBounded)return y;
   double t=fluidEdgeSolution.Top,b=fluidEdgeSolution.Bottom;
   if(t>b&&t>.001)return y*(1-t);
   if(b>.001)return y+(h-podH-y)*b;
   return y;
  }
  void EdgeShells(double split,double satWidth,double y,double satH,double fullH){
   if(!FluidBounded)return;
   double l=fluidEdgeSolution.Left,r=fluidEdgeSolution.Right,t=fluidEdgeSolution.Top,b=fluidEdgeSolution.Bottom;
   double transfer=Scurve((split-3)/28);
   islandHull.Edge(l,t,r*(1-transfer),b);
   satelliteHull.Edge(0,t*(1-Scurve(y/7)),r*Scurve((satWidth-2)/18),b*(1-Scurve(Math.Max(0,fullH-y-satH)/7)));
  }
  void RefreshInlineData(){
   if(fluidInlinePanel==null||!Fluid||!activity.InlineSecondary)return;
   fluidInlineReplay.Text=satelliteReplay.Text;fluidInlineClicks.Text=satelliteClicks.Text;
   fluidInlineReplay.Visibility=Has(fluidInlineReplay.Text)?Visibility.Visible:Visibility.Collapsed;
   fluidInlineClicks.Visibility=Has(fluidInlineClicks.Text)?Visibility.Visible:Visibility.Collapsed;
  }
  void EdgeInline(double mainW,double header,double inline,double split){
   if(fluidInlinePanel==null)return;
   bool show=Fluid&&warning==null&&activity.InlineSecondary&&Has(activity.Secondary);
   fluidInlinePanel.Visibility=show?Visibility.Visible:Visibility.Collapsed;
   if(!show)return;
   fluidInlineReplay.Text=satelliteReplay.Text;fluidInlineClicks.Text=satelliteClicks.Text;
   fluidInlineReplay.Visibility=Has(fluidInlineReplay.Text)?Visibility.Visible:Visibility.Collapsed;
   fluidInlineClicks.Visibility=Has(fluidInlineClicks.Text)?Visibility.Visible:Visibility.Collapsed;
   fluidInlinePanel.Width=Math.Max(80,mainW-24);fluidInlinePanel.Height=inline;
   Canvas.SetLeft(fluidInlinePanel,11);Canvas.SetTop(fluidInlinePanel,header-1);
   fluidInlinePanel.Opacity=1-Scurve((split-5)/55);
  }
  void BeginFluidDrag(Point local){
   if(!Fluid||pill==null||island==null||preview)return;
   fluidGrabX=Between(local.X/Math.Max(1,pill.ActualWidth),0,1);
   fluidGrabY=Between(local.Y/Math.Max(1,pill.ActualHeight),0,1);
  }
  void MoveFluidDrag(Point screenPoint){
   if(!Fluid||pill==null||island==null||preview)return;
   fluidDragging=true;fluidDragScreen=screenPoint;fluidEdgeActive=true;fluidDockX=fluidDockY=0;
   var monitor=Forms.Screen.FromPoint(new System.Drawing.Point((int)screenPoint.X,(int)screenPoint.Y));
   Rect work=FluidWorkFor(monitor);bool changed=work!=fluidEdgeWork||fluidMonitorName!=monitor.DeviceName;
   fluidEdgeWork=work;fluidMonitorName=monitor.DeviceName;
   var point=DesktopDip(screenPoint);fluidAnchor=new Point(point.X-(fluidGrabX-.5)*pill.Width*fluidScale,point.Y-fluidGrabY*pill.Height*fluidScale);
   if(changed){ConfigureFluidBounds();UpdateIslandState(true);}else ApplyIslandFrame();
  }
  void FinishFluidDrag(){
   if(!fluidDragging)return;fluidDragging=false;
   fluidDockX=fluidEdgeSolution.DockX;fluidDockY=fluidEdgeSolution.DockY;
   opt.FluidEdgePlaced=true;opt.FluidDockX=fluidDockX;opt.FluidDockY=fluidDockY;opt.FluidMonitor=fluidMonitorName;
   opt.FluidAnchorU=Unit((fluidAnchor.X-fluidEdgeWork.Left)/fluidEdgeWork.Width);
   opt.FluidAnchorV=Unit((fluidAnchor.Y-fluidEdgeWork.Top)/fluidEdgeWork.Height);
   ApplyIslandFrame();if(!preview)Save();
  }
  void QueueFluidDisplayRefresh(){
   if(!Fluid||island==null||preview||fluidRefreshQueued)return;
   fluidRefreshQueued=true;var active=island;
   active.Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(()=>{
    fluidRefreshQueued=false;if(active!=island||!Fluid)return;
    if(fluidDragging){MoveFluidDrag(fluidDragScreen);return;}
    // WM_DPICHANGED/display/work-area changes are event-driven. Re-read the
    // selected monitor only here, never from the transient frame clock.
    StartFluidBounds(fluidScale);UpdateIslandState(true);
   }));
  }
 }
}