using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Threading;
using System.Threading.Tasks;
using System.Net.Http;
using System.Diagnostics;
using System.Web.Script.Serialization;
namespace Hopline {
 public sealed partial class Shell{
  FrameworkElement Banner(Item i,CancellationToken ct){
   var title=T(i.name,32,Ink,true);title.MaxWidth=520;title.HorizontalAlignment=HorizontalAlignment.Left;
   var text=Col(T("SPOTLIGHT     /     "+(i.genreL1??"ROBLOX").ToUpperInvariant(),11,Accent,true),Gap(title,0,6),Gap(T(Stats(i),14,Ink),0,3),
    Gap(Row(Go("Play",()=>Servers(i,true),91),Gap(Act("Servers",()=>Servers(i,false)),9),Gap(Act("Back",()=>{selected=null;RefreshHub();}),9)),0,17));
   var hero=Panorama(Gap(text,35),202);hero.CornerRadius=new CornerRadius(0);hero.BorderThickness=new Thickness(0);
   HeroImage(hero,i,ct);return hero;
  }
  async void HeroImage(Border hero,Item i,CancellationToken ct){
   try{
    var data=await Api("https://thumbnails.roblox.com/v1/games/multiget/thumbnails?universeIds="+i.universeId+"&countPerUniverse=1&size=768x432&format=Png&isCircular=false",ct);
    await ArtFor(hero,data.data[0].thumbnails[0].imageUrl,768,ct);
    var brush=hero.Background as ImageBrush;
    if(brush!=null){
     brush.Stretch=Stretch.UniformToFill;brush.ViewportUnits=BrushMappingMode.RelativeToBoundingBox;brush.Viewport=new Rect(.44,0,.56,1);
     var fade=new LinearGradientBrush{StartPoint=new Point(0,.5),EndPoint=new Point(1,.5)};
     fade.GradientStops.Add(new GradientStop(B("#FF09142B").Color,.44));fade.GradientStops.Add(new GradientStop(B("#1009142B").Color,.74));
     ((Border)hero.Child).Background=fade;((Border)hero.Child).CornerRadius=new CornerRadius(0);
    }
   }catch{}
  }
  async Task Details(StackPanel body,Item i,CancellationToken ct){
   var key=i.Key;
   body.Children.Add(Gap(new WrapPanel{Children={Act(opt.Fav.Contains(key)?"Unfavorite":"Favorite",()=>{Favorite(key);RefreshHub();}),Gap(Act(db.later.Contains(key)?"Saved":"Play later",()=>ToggleList(db.later,key)),7),Gap(Act("Compare",()=>{compare=i;selected=null;RefreshHub();}),7),Gap(Act("Game DNA",()=>MoreLike(i),111),7),Gap(Act("Hide",()=>{db.hidden.Add(key);selected=null;Save();RefreshHub();},72),7),Gap(Act("Roblox",()=>External("games/"+key)),7),Gap(Act("Share",()=>Copy("https://www.roblox.com/games/"+key),78),7)}},0,13,0,12));
   int opinion;db.taste.TryGetValue(key,out opinion);
   body.Children.Add(Gap(Row(Act(opinion>0?"Liked":"Like",()=>RememberTaste(i,opinion>0?0:1)),Gap(Act(opinion<0?"Undo dislike":"Dislike",()=>RememberTaste(i,opinion<0?0:-1),119),8),Gap(Act("Watch updates",()=>Track(key,i.universeId,i.name),148),8),Gap(Act("Party pick",()=>{ballotDraft=key;Desk(1);},115),8)),0,0,0,7));
   if(compare!=null&&compare.Key!=key)body.Children.Add(T("Compared with "+compare.name+"    "+Stats(compare)+"     /     "+Stats(i),15,Tone,true));
   var j=(await Api("https://games.roblox.com/v1/games?universeIds="+i.universeId,ct)).data.First();
   ct.ThrowIfCancellationRequested();
   Detail9(body,i,j);
   List<int> values;if(!db.trend.TryGetValue(key,out values))db.trend[key]=values=new List<int>();
   long last;long now9=DateTime.UtcNow.Ticks;
   if(values.Count==0||!nine.trendTime.TryGetValue(key,out last)||last>now9||now9-last>=TimeSpan.TicksPerMinute*10){nine.trendTime[key]=now9;values.Add(j.playing);if(values.Count>24)values.RemoveAt(0);}
   if(String.IsNullOrEmpty(i.genreL1))i.genreL1=j.genre_l1;if(!String.IsNullOrEmpty(i.genreL1))db.genres[key]=i.genreL1;names[key]=j.name;Save();
   body.Children.Add(Gap(T((j.creator==null?"":j.creator.name)+"    ·    "+j.visits.ToString("N0")+" visits    ·    "+j.maxPlayers+" per server    ·    Updated "+(j.updated??"").Split('T')[0]+"    ·    "+Hours(key),14,Ink,true),0,9,0,10));
   var description=Wrap(j.description,95);body.Children.Add(description);
   if((j.description??"").Length>140){
    var expand=T("Read more",12,Accent,true);
    var read=Btn(expand,98,28,Ghost,"Expand or collapse description",()=>{bool full=description.MaxHeight==95;description.MaxHeight=full?double.PositiveInfinity:95;expand.Text=full?"Show less":"Read more";});read.HorizontalAlignment=HorizontalAlignment.Left;body.Children.Add(read);
   }
   body.Children.Add(Gap(Row(Act("Desktop shortcut",()=>DesktopGame(i),165),Gap(Act("Plan a session",()=>Switch(7,""),145),9)),0,10));
   var graph=Row();foreach(var v in values){var bar=Box(Accent,3,null);bar.Height=3+36.0*v/Math.Max(1,values.Max());bar.Width=10;bar.VerticalAlignment=VerticalAlignment.Bottom;bar.ToolTip=v+" players";graph.Children.Add(Gap(bar,0,0,4));}
   if(values.Count>1)body.Children.Add(Gap(Row(T("Population on visits",13,Muted),Gap(graph,14)),0,10,0,12));
   var review=FieldText(db.reviews.ContainsKey(key)?db.reviews[key]:"");var folder=FieldText(db.folders.ContainsKey(key)?db.folders[key]:"");
   body.Children.Add(GridOf(true,new double[]{105,-1,90,160,100},T("My review"),review,Gap(T("Folder"),12),folder,Act("Save",()=>{db.reviews[key]=review.Text;db.folders[key]=folder.Text;Save();Note("Saved.");})));
   var badges=await Api("https://badges.roblox.com/v1/universes/"+i.universeId+"/badges?limit=10",ct);
   if(badges.data.Length>0)body.Children.Add(Gap(Wrap("Badges    "+String.Join("    ·    ",badges.data.Select(b=>b.name))),0,12));
  }
  async Task Games(StackPanel body,CancellationToken ct){
   string q=term.Trim();
   var data=await Api(q==""?"https://apis.roblox.com/explore-api/v1/get-sorts?sessionId="+visit:"https://apis.roblox.com/search-api/omni-search?searchQuery="+Enc(q)+"&sessionId="+visit,ct);
   ct.ThrowIfCancellationRequested();
   var lists=((q==""?data.sorts:data.searchResults)??new Item[0]).Where(x=>(x.games??x.contents)!=null).ToArray();
   if(lists.Length==0){body.Children.Add(T("No matching games. Try another search."));return;}
   var all=lists.SelectMany(x=>x.games??x.contents).Where(x=>x.rootPlaceId>0&&x.universeId>0&&!db.hidden.Contains(x.Key)).GroupBy(x=>x.Key).Select(x=>x.First()).ToList();
   all=Feed9(all);
   if(section==0){
    if(tuning)body.Children.Add(FeedControls());
    all=Curate(all,db,opt.Fav,book.longPlay).OrderByDescending(Score9).ToList();
    if(offset>=all.Count)offset=0;
    if(all.Count==0){body.Children.Add(T("No matches. Open Tune to change filters or try Discover.",14,Muted));return;}
   }else{
    var sorts=new[]{"All","Top rated","Low population","Most active"}.Concat(lists.Select(x=>x.sortDisplayName).Where(x=>!String.IsNullOrEmpty(x))).ToArray();
    if(sortIndex>=sorts.Length)sortIndex=0;var sort=Act(sorts[sortIndex]+"  ›",()=>{sortIndex=(sortIndex+1)%sorts.Length;offset=0;RefreshHub();},135);
    sort.HorizontalAlignment=HorizontalAlignment.Left;var min=FieldText(minimum.ToString());var max=FieldText(maximum.ToString());var score=FieldText(stars.ToString());var genre=FieldText(genreFilter);
    body.Children.Add(Gap(GridOf(true,new double[]{-1,55,94,41,52,42,52,50,46,85},sort,Gap(T("Genre",12),9),genre,Gap(T("Min",12),9),min,Gap(T("Max",12),8),max,Gap(T("Like %",12),6),score,Act("Apply",()=>{int.TryParse(min.Text,out minimum);int.TryParse(max.Text,out maximum);int.TryParse(score.Text,out stars);genreFilter=genre.Text.Trim();offset=0;RefreshHub();},79)),0,0,0,14));
    if(sortIndex>=4&&sortIndex<sorts.Length){var sub=lists.First(x=>x.sortDisplayName==sorts[sortIndex]);var ids=new HashSet<long>((sub.games??sub.contents).Select(x=>x.universeId));all=all.Where(x=>ids.Contains(x.universeId)).ToList();}
    all=all.Where(x=>x.playerCount>=minimum&&(maximum<=0||x.playerCount<=maximum)&&x.Rating>=stars&&(x.genreL1??"").IndexOf(genreFilter,StringComparison.OrdinalIgnoreCase)>=0).ToList();
    if(sortIndex==1)all=all.OrderByDescending(x=>x.Rating).ToList();if(sortIndex==2)all=all.OrderBy(x=>x.playerCount).ToList();if(sortIndex==3)all=all.OrderByDescending(x=>x.playerCount).ToList();
    if(all.Count==0)body.Children.Add(Act("Reset filters",()=>{genreFilter="";minimum=maximum=stars=sortIndex=0;RefreshHub();},139));
    if(all.Count>0)body.Children.Add(Gap(Pair(T(all.Count+" games",19,Ink,true),Act("Surprise me",()=>SelectGame(all[new Random().Next(all.Count)]),120)),0,0,0,8));
   }
   var tiles=new Dictionary<long,Border>();var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=5};
   grid.SizeChanged+=delegate{grid.Columns=grid.ActualWidth<735?4:grid.ActualWidth>1200?7:5;};
   int size=section==0?10:15;
   foreach(var game in all.Skip(offset).Take(size)){
    var g=game;var icon=Box(Card,12,Logo(32));icon.Height=146;tiles[g.universeId]=icon;
    var label=T(section==0?CleanName(g.name):g.name,13,Ink,true);label.ToolTip=g.name;

   if(section==0){
     var menu=new ContextMenu();var hide=new MenuItem{Header="Hide this game"};hide.Click+=delegate{HidePick(g);};
     menu.Items.Add(hide);
     var like=new MenuItem{Header="More like this"};like.Click+=delegate{RememberTaste(g,1);};menu.Items.Add(like);
     var dislike=new MenuItem{Header="Dislike"};dislike.Click+=delegate{RememberTaste(g,-1);};menu.Items.Add(dislike);
     if(!String.IsNullOrWhiteSpace(g.genreL1)){
      var mute=new MenuItem{Header="Mute "+g.genreL1};
      mute.Click+=delegate{db.muted=String.IsNullOrWhiteSpace(db.muted)?g.genreL1:db.muted+", "+g.genreL1;Save();RefreshHub();};menu.Items.Add(mute);
     }
     icon.ContextMenu=menu;icon.ToolTip=g.name+"   ·   "+g.genreL1+"   ·   Right-click to hide";
    }
    var card=GridOf(false,new double[]{146,28,18},icon,label,T(Stats(g),11,Muted));
    card.MouseLeftButtonUp+=delegate{SelectGame(g);};card.Cursor=System.Windows.Input.Cursors.Hand;
    var lift=new TranslateTransform();card.RenderTransform=lift;
    card.MouseEnter+=delegate{label.Foreground=B(Accent);Glide(lift,TranslateTransform.YProperty,-3,Quick);};card.MouseLeave+=delegate{label.Foreground=B(Ink);Glide(lift,TranslateTransform.YProperty,0,Standard);};
    grid.Children.Add(Gap(card,5,5,5,16));
   }
   body.Children.Add(grid);PageButtons(body,all.Count,size);Pictures(tiles,"games",ct);
  }
 }
}
