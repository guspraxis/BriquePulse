using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Security.Cryptography;
using System.Diagnostics;
using Path=System.IO.Path;
public partial class Pulse {

 readonly Border side=new Border{Width=420,Visibility=Visibility.Collapsed,Background=B(panel),BorderBrush=B(edge),BorderThickness=new Thickness(1,0,0,0)};
 int shownPage=-1;
 ScrollViewer shownPanel;
 bool folded;
 readonly List<string> memory=new List<string>();
 int[] order=Recall<int[]>("layout")??new[]{0,3,6};
 bool Compact(){return ActualWidth>0&&ActualWidth-(closeChat==null?0:side.Width)<960;}
 Image avatar;
 void Shell(StackPanel main){
 bool slim=folded||Compact();
 var nav=V();nav.Width=slim?40:184;
 var fold=NavItem(slim?IconUnfold:IconFold,slim?"Déplier le menu":"Replier le menu",false,true,()=>{folded=!folded;Draw();});
 nav.Children.Add(slim?(UIElement)fold:Row(Logo(),fold));
 nav.Children.Add(Gap(20));
 nav.Children.Add(NavItem(IconSearch,"Rechercher   Ctrl K",false,slim,QuickSearch));
 nav.Children.Add(Gap(14));
 if(!demo&&avatar==null){avatar=new Image{Height=48,Width=48};var loading=LoadIcon(avatar,id);}
 if(avatar!=null){if(avatar.Parent is Panel)((Panel)avatar.Parent).Children.Remove(avatar);nav.Children.Add(avatar);nav.Children.Add(Gap());}
 foreach(var group in Sections()){
 var pages=group.Item3.Where(Available).ToArray();
 if(pages.Length==0)continue;
 bool here=pages.Contains(page);
 var item=NavItem(group.Item2,group.Item1,here,slim,()=>Open(pages[0]));
 item.ToolTip=group.Item1+"   ·   "+group.Item4;
 nav.Children.Add(item);nav.Children.Add(Gap(2));}
 nav.Children.Add(Gap());
 Button more=null;
 more=NavItem(IconMore,"Plus",false,slim,()=>{
  var m=new ContextMenu{PlacementTarget=more,Placement=System.Windows.Controls.Primitives.PlacementMode.Right};
  Action<string,Action> add=(label,act)=>{var mi=new MenuItem{Header=label};mi.Click+=delegate{act();};m.Items.Add(mi);};
  add("Rechercher une page   (Ctrl+K)",QuickSearch);
  add("Suivre un autre jeu (nouvelle fenêtre)",()=>new Pulse().Show());
  add("Plein écran   (F11)",Fullscreen);
  add("Réduire dans la zone de notification",HideTray);
  m.Items.Add(new Separator());
  add("Installer le plugin Roblox Studio",SavePlugin);
  add("Mises à jour et versions",ReleasePage);
  Dark(m);m.IsOpen=true;});
 more.ToolTip="Autre jeu, plein écran, plugin Studio, mises à jour";nav.Children.Add(more);
 var root=new DockPanel();var railBox=Box(nav,12,rail,0);railBox.BorderThickness=new Thickness(0,0,1,0);DockPanel.SetDock(railBox,Dock.Left);var menu=new ScrollViewer{Content=railBox,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Width=nav.Width+39};
 var oldPage=shownPage;double previous=shownPanel==null?0:shownPanel.VerticalOffset;shownPage=page;
 var display=new ScrollViewer{Content=main,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
 DockPanel.SetDock(menu,Dock.Left);root.Children.Add(menu);root.Children.Add(display);root.Height=scroll.ViewportHeight>0?scroll.ViewportHeight:Math.Max(600,Height-40);root.SetBinding(FrameworkElement.HeightProperty,new System.Windows.Data.Binding("ActualHeight"){Source=scroll});scroll.Content=root;shownPanel=display;if(oldPage==page)display.ScrollToVerticalOffset(previous);
 }
 // Navigation regroupée : quelques rubriques dans la barre latérale, des onglets en haut de chaque rubrique.
 // Tuple : nom, symbole, pages (dans l’ordre des onglets), explication au survol.
 static Tuple<string,string,int[],string>[] Sections(){return sections;}
 static readonly Tuple<string,string,int[],string>[] sections={
  Tuple.Create("Accueil",IconHome,new[]{0},"Joueurs en ligne et derniers résultats"),
  Tuple.Create("Mon dashboard",IconGrid,new[]{12},"Tes widgets et tes vues personnalisées"),
  Tuple.Create("Statistiques",IconBars,new[]{1,2,3,21,4,5,18,16},"Engagement, rétention, revenus, Robux, audience, performances, économie, comparaison de périodes"),
  Tuple.Create("Joueurs",IconPeople,new[]{20,6,19,17,7,9},"Nouveaux joueurs, parcours, progression, événements, carte du jeu et tests A/B"),
  Tuple.Create("Santé du jeu",IconPulse,new[]{11,10,8},"Direct des serveurs, diagnostic et versions"),
  Tuple.Create("Objectifs et alertes",IconTarget,new[]{13},"Seuils à atteindre et alertes Windows ou Discord"),
  Tuple.Create("Assistant IA",IconChat,new[]{14,15},"Bilans automatiques et serveur MCP")};
 static readonly string[] PageNames={"Accueil","Engagement","Rétention","Revenus","Audience","Performances","Parcours","Carte du jeu","Versions","Tests A/B","Diagnostic","Live Monitor","Mon dashboard","Objectifs et alertes","Agent de suivi","Serveur MCP","Comparer","Événements","Économie","Progression","Nouveaux joueurs","Robux"};
 bool Available(int p){return p==0||(p>=11&&p<=15)||PrivateGame();}
 void Open(int p){page=p;selected=p==5?9:Math.Max(0,(p-1)*3);RememberPage();Draw();scroll.ScrollToTop();}
 FrameworkElement SectionTabs(){
  var group=Sections().FirstOrDefault(g=>g.Item3.Contains(page));
  if(group==null)return null;
  var pages=group.Item3.Where(Available).ToArray();
  if(pages.Length<2)return null;
  var row=new WrapPanel();
  foreach(var p in pages){var k=p;row.Children.Add(Tab(PageNames[k],k==page,()=>Open(k)));}
  return new Border{Child=row,BorderBrush=B(edge),BorderThickness=new Thickness(0,0,0,1)};}
 void Reorder(Border b,int index){
 b.ToolTip="Déplace cette carte pour changer sa position";
 Point start=new Point();b.AllowDrop=true;
 b.PreviewMouseLeftButtonDown+=(s,e)=>start=e.GetPosition(b);
 b.MouseMove+=(s,e)=>{if(e.LeftButton==System.Windows.Input.MouseButtonState.Pressed&&(e.GetPosition(b)-start).Length>8)DragDrop.DoDragDrop(b,new DataObject("BriqueCard",index),DragDropEffects.Move);};
 b.Drop+=(s,e)=>{var value=e.Data.GetData("BriqueCard");if(!(value is int))return;
 int a=Array.IndexOf(order,(int)value),dest=Array.IndexOf(order,index);
 if(a<0||dest<0)return;order[a]=index;order[dest]=(int)value;
 try{Keep("layout",order);}catch{} Draw();};}
 List<string> Alerts(){
 var results=new List<string>();
 foreach(var m in metrics.Take(12)){
 if(m.err!=null)continue;
 var pts=m.points.Where(p=>p.time<DateTime.UtcNow.Date.AddDays(-Lag(m))).Reverse().Take(8).ToList();
 if(pts.Count!=8||(pts[0].time-pts[7].time).Days!=7)continue;
 double mean=pts.Skip(1).Average(p=>p.value.Value);if(mean<=0)continue;
 double delta=pts[0].value.Value/mean-1;
 if(Math.Abs(delta)>=.2)results.Add(m.label+"   "+(delta>0?"+":"")+Num(delta," %")+"   ·   "+Day(pts[0])+" face aux 7 jours précédents");}
 return results;}
 string lastAlert="";
 void Notify(){
 var first=Alerts().FirstOrDefault();if(first==null||demo||first==lastAlert)return;
 lastAlert=first;Alert("Variation détectée",first);
 }
 FrameworkElement AlertPanel(){
 var alerts=Alerts();var box=V(T("Variations à surveiller",17,white,true),Gap(8),T("Seuil de 20 % face à la moyenne des sept jours précédents. Déplace les cartes pour les réordonner.",13,muted));
 if(alerts.Count==0)box.Children.Add(T("Aucune alerte calculée sur les séries disponibles.",13,muted));
 foreach(var a in alerts)box.Children.Add(T(a,14,orange));return Box(box);}

}
