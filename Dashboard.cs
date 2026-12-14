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
 var nav=V();nav.Width=slim?54:176;
 nav.Children.Add(Btn(slim?"☰":"☰    Brique Pulse",()=>{folded=!folded;Draw();}));
 nav.Children.Add(Gap(8));var profiles=Btn(slim?"@":"Comptes Roblox",()=>{Login();Accounts();});profiles.ToolTip="Mes comptes Roblox";nav.Children.Add(profiles);nav.Children.Add(Gap(12));
 if(!demo&&avatar==null){avatar=new Image{Height=48,Width=48};var loading=LoadIcon(avatar,id);}
 if(avatar!=null){if(avatar.Parent is Panel)((Panel)avatar.Parent).Children.Remove(avatar);nav.Children.Add(avatar);nav.Children.Add(Gap());}
 var labels=new[]{"Direct","Engagement","Rétention","Revenus","Audience","Performances","Tunnels","Carte du jeu","Versions du jeu","Tests A/B","Diagnostic","Live Monitor","Mon dashboard","Objectifs","Agent de suivi","Serveur MCP"};
 var glyph=new[]{"◉","↗","↻","$","◎","ϟ","▽","▦","◷","AB","✦","◍","▥","◉","✧","↔"};
 foreach(int i in new[]{0,12,11,14,13,15,1,2,3,4,5,6,7,8,9,10}){
 if(i>0&&i<11&&!PrivateGame())continue;
 int k=i;var item=Btn(slim?glyph[i]:glyph[i]+"   "+labels[i],()=>{page=k;selected=k==5?9:Math.Max(0,(k-1)*3);Draw();scroll.ScrollToTop();},i==page);
 item.ToolTip=labels[i];if(slim)item.Padding=new Thickness(5,9,5,9);
 nav.Children.Add(item);nav.Children.Add(Gap(4));}
 nav.Children.Add(Gap());
 var more=Btn(slim?"+":"+   Autre jeu",()=>new Pulse().Show());more.ToolTip="Suivre un autre jeu dans une nouvelle fenêtre";nav.Children.Add(more);
 nav.Children.Add(Gap(5));nav.Children.Add(Btn(slim?"□":"Plein écran   F11",Fullscreen));
 nav.Children.Add(Gap(5));nav.Children.Add(Btn(slim?"–":"Zone de notification",HideTray));
 nav.Children.Add(Gap(6));var update=Btn(slim?"↓":"Mises à jour",ReleasePage);update.ToolTip="Versions et mises à jour";nav.Children.Add(update);nav.Children.Add(Gap(6));var studio=Btn(slim?"S":"Plugin Studio",SavePlugin);studio.ToolTip="Enregistrer le plugin Studio";nav.Children.Add(studio);
 var root=new DockPanel();var rail=Box(nav,9,"#14171E",0);DockPanel.SetDock(rail,Dock.Left);var menu=new ScrollViewer{Content=rail,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Width=nav.Width+39};
 var oldPage=shownPage;double previous=shownPanel==null?0:shownPanel.VerticalOffset;shownPage=page;
 var display=new ScrollViewer{Content=main,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
 DockPanel.SetDock(menu,Dock.Left);root.Children.Add(menu);root.Children.Add(display);root.Height=scroll.ViewportHeight>0?scroll.ViewportHeight:Math.Max(600,Height-40);root.SetBinding(FrameworkElement.HeightProperty,new System.Windows.Data.Binding("ActualHeight"){Source=scroll});scroll.Content=root;shownPanel=display;if(oldPage==page)display.ScrollToVerticalOffset(previous);
 }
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
 #if !TEST
 lastAlert=first;
 try{var icon=new System.Windows.Forms.NotifyIcon{Icon=System.Drawing.SystemIcons.Information,Visible=true};
 icon.ShowBalloonTip(5000,"Brique Pulse • variation détectée",first,System.Windows.Forms.ToolTipIcon.Info);
 var delay=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(8)};
 delay.Tick+=delegate{delay.Stop();icon.Dispose();};delay.Start();}catch{}
 #endif
 }
 FrameworkElement AlertPanel(){
 var alerts=Alerts();var box=V(T("Variations à surveiller",17,white,true),Gap(8),T("Seuil de 20 % face à la moyenne des sept jours précédents. Déplace les cartes pour les réordonner.",13,muted));
 if(alerts.Count==0)box.Children.Add(T("Aucune alerte calculée sur les séries disponibles.",13,muted));
 foreach(var a in alerts)box.Children.Add(T(a,14,orange));return Box(box);}

}
