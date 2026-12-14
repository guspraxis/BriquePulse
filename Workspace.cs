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
using System.Runtime.InteropServices;
using System.Globalization;
using Path=System.IO.Path;
public partial class Pulse {

 class Layout{public string name;public List<int> widgets=new List<int>();public Dictionary<string,int> sizes=new Dictionary<string,int>();public int columns=3;public int period=7;public int accent;public int compareA=0,compareB=2;}
 Layout Board{get{return desk.boards[desk.board];}}
 Layout DefaultBoard(){return new Layout{name="Vue principale",widgets=PrivateGame()?new List<int>{12,0,3,6,13,14,15}:new List<int>{12,13,14}};}
 bool editing;
 string[] accents={"#61AEFF","#65DAB5","#C8A3FF","#FFA96C"};
 string[] namesExtra={"Direct","Objectifs","Rapport local","Courbes comparées","Tunnels","Appareils","Carte des départs","Carte de fréquentation","Plateformes","Pays"};
 string WidgetName(int n){return n<12?metrics[n].label:namesExtra[n-12];}
 FrameworkElement Overlay(Layout layout){
 var a=metrics[layout.compareA];var b=metrics[layout.compareB];
 var canvas=new Canvas{Height=142,Background=Brushes.Transparent,ClipToBounds=true};
 var series=new[]{a,b}.Select(m=>m.points.Where(p=>p.time<DateTime.UtcNow.Date.AddDays(-Lag(m))).Reverse().Take(layout.period).Reverse().ToArray()).ToArray();
 if(series.Any(s=>s.Length<2))return T("Il faut deux séries avec plusieurs mesures.",13,muted);
 var common=series[0].Select(p=>p.time).Intersect(series[1].Select(p=>p.time)).OrderBy(t=>t).ToArray();
 if(common.Length<2)return T("Pas assez de dates communes.",13,muted);
 var colors=new[]{blue,orange};
 canvas.SizeChanged+=delegate{canvas.Children.Clear();
 double w=canvas.ActualWidth-14;
 for(int k=0;k<2;k++){
 var line=new System.Windows.Shapes.Polyline{Stroke=B(colors[k]),StrokeThickness=2.3};
 var list=series[k].Where(p=>common.Contains(p.time)).ToArray();double max=Math.Max(.000001,list.Max(p=>p.value.Value));
 canvas.Children.Add(line);
 for(int j=0;j<list.Length;j++){var p=list[j];double x=7+w*(p.time-common[0]).TotalDays/(common.Last()-common[0]).TotalDays;double y=133-p.value.Value/max*122;
 line.Points.Add(new Point(x,y));var dot=new System.Windows.Shapes.Ellipse{Width=7,Height=7,Fill=B(colors[k]),ToolTip=Day(p)+"  ·  "+Format(p,k==0?a:b)};Canvas.SetLeft(dot,x-3);Canvas.SetTop(dot,y-3);canvas.Children.Add(dot);}
 }};
 return V(T(a.label,14,blue,true),T(b.label,14,orange,true),canvas,T(common.First().ToString("dd MMM")+"  —  "+common.Last().ToString("dd MMM")+"   ·   chaque série rapportée à son maximum",12,muted));}
 FrameworkElement Widget(int n){
 if(n<12){var card=Card(metrics[n],n);card.PreviewMouseLeftButtonUp+=delegate(object sender,System.Windows.Input.MouseButtonEventArgs e){e.Handled=true;selected=n;page=n/3+1;Draw();scroll.ScrollToTop();};return card;}
 if(n==12)return Chart(live);
 if(n==13)return Listing("Objectifs",GoalLines(),"Crée un objectif dans le menu.");
 if(n==14)return Box(T(LocalReport(),14));
 if(n==15)return Box(Overlay(Board));
 if(n==16)return Listing("Parcours",funnels.Select(f=>f.name+"  ·  "+f.Loss()));
 if(n==17)return Listing("FPS par système",Breakdowns(devices));
 if(n==18||n==19)return Map(n==18?"BPExit":"BPZone",WidgetName(n));
 return Ranking(metrics[n-8]);}
 ComboBox Choose(IEnumerable<string> names,int index,Action<int> changeValue){
 var c=new ComboBox{ItemsSource=names.ToArray(),SelectedIndex=index,Padding=new Thickness(7),MinWidth=75};
 c.SelectionChanged+=delegate{if(c.SelectedIndex>=0)changeValue(c.SelectedIndex);};return c;}
 void EditBoard(Layout l,StackPanel v){
 var title=Field(l.name);title.MaxLength=24;
 var rename=Btn("Renommer",()=>{if(title.Text.Trim()!=""){l.name=title.Text.Trim();SaveView();}});
 var cols=Choose(new[]{"1 colonne","2 colonnes","3 colonnes","4 colonnes"},l.columns-1,i=>{l.columns=i+1;SaveView();});
 var accent=Choose(new[]{"Bleu","Menthe","Lilas","Abricot"},l.accent,i=>{l.accent=i;SaveView();});
 v.Children.Add(Tiles(2,Row(title,rename),Tiles(2,cols,accent)));v.Children.Add(Gap());
 var chips=new WrapPanel();
 foreach(int n in PrivateGame()?Enumerable.Range(0,22):new[]{12,13,14}){
 int k=n;var button=Btn((l.widgets.Contains(k)?"✓ ":"+ ")+WidgetName(k),()=>{
 if(!l.widgets.Remove(k))l.widgets.Add(k);SaveView();},l.widgets.Contains(k));
 button.Margin=new Thickness(3);chips.Children.Add(button);}
 v.Children.Add(chips);
 if(l.widgets.Contains(15)){
 var labels=metrics.Take(12).Select(m=>m.label).ToArray();
 v.Children.Add(Gap());v.Children.Add(T("Séries à superposer",13,muted));v.Children.Add(Gap(6));v.Children.Add(Tiles(2,Choose(labels,l.compareA,i=>{l.compareA=i;SaveView();}),Choose(labels,l.compareB,i=>{l.compareB=i;SaveView();})));}
 v.Children.Add(Gap());v.Children.Add(T("Déplace les en-têtes pour échanger deux widgets. Le bouton ×1 à ×4 change leur largeur.",13,muted));v.Children.Add(Gap());}
 FrameworkElement Personal(){
 var l=Board;var v=V();
 var create=Btn("+ Vue",()=>{var b=DefaultBoard();b.name="Vue "+(desk.boards.Count+1);desk.boards.Add(b);desk.board=desk.boards.Count-1;editing=true;SaveView();});
 var buttons=H(create,Gap(5),Btn(editing?"Terminer":"Personnaliser",()=>{editing=!editing;Draw();},true));
 if(editing&&desk.boards.Count>1)buttons.Children.Add(Btn("Supprimer",()=>{if(MessageBox.Show("Supprimer cette disposition ?","Brique Pulse",MessageBoxButton.YesNo)==MessageBoxResult.Yes){desk.boards.Remove(l);desk.board=0;SaveView();}}));
 var views=Choose(desk.boards.Select(x=>x.name),desk.board,i=>{desk.board=i;SaveView();});
 v.Children.Add(Row(views,buttons));v.Children.Add(Gap());
 if(PrivateGame()){v.Children.Add(H(Btn("7 j",()=>{l.period=7;SaveView();},l.period==7),Gap(5),Btn("30 j",()=>{l.period=30;SaveView();},l.period==30)));v.Children.Add(Gap());}
 if(editing)EditBoard(l,v);
 var g=new Grid{Margin=new Thickness(-5)};int cols=Compact()?1:l.columns;
 for(int i=0;i<cols;i++)g.ColumnDefinitions.Add(new ColumnDefinition());
 int row=-1,col=0;var prior=days;days=l.period;
 foreach(var n in l.widgets){
 int index=n;string code=n.ToString();int size;
 if(!l.sizes.TryGetValue(code,out size))size=n>=12&&n!=13?l.columns:1;
 int span=Math.Min(size,cols);
 if(row<0||col+span>cols){row++;col=0;g.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});}
 var card=new Border{Margin=new Thickness(5),CornerRadius=new CornerRadius(10),BorderBrush=B(accents[l.accent]),BorderThickness=new Thickness(0,2,0,0),Background=B(panel),AllowDrop=editing};
 if(!editing)card.Child=Widget(index);
 else{
 var header=Row(T("⠿   "+WidgetName(index),14,white,true),Btn("×"+size,()=>{l.sizes[code]=size%l.columns+1;SaveView();}));
 var drag=(TextBlock)header.Children[0];drag.Cursor=System.Windows.Input.Cursors.SizeAll;
 drag.MouseMove+=(s,e)=>{if(e.LeftButton==System.Windows.Input.MouseButtonState.Pressed)DragDrop.DoDragDrop(drag,new DataObject("pulse-widget",index),DragDropEffects.Move);};
 card.Drop+=(s,e)=>{var data=e.Data.GetData("pulse-widget");if(!(data is int))return;int a=l.widgets.IndexOf((int)data),b=l.widgets.IndexOf(index);if(a<0||b<0)return;l.widgets[a]=index;l.widgets[b]=(int)data;SaveView();};
 card.Child=Box(header,12);}
 Grid.SetRow(card,row);Grid.SetColumn(card,col);Grid.SetColumnSpan(card,span);g.Children.Add(card);col+=span;}
 days=prior;v.Children.Add(g);return v;}
 System.Windows.Forms.NotifyIcon tray;
 bool full;
 WindowState priorState;
 void Fullscreen(){
 if(!full){priorState=WindowState;WindowState=WindowState.Normal;WindowStyle=WindowStyle.None;WindowState=WindowState.Maximized;}
 else{WindowState=WindowState.Normal;WindowStyle=WindowStyle.SingleBorderWindow;WindowState=priorState;}
 full=!full;}
 void RestoreTray(){Show();WindowState=WindowState.Normal;Activate();if(tray!=null){tray.Dispose();tray=null;}}
 void HideTray(){
 try{tray=new System.Windows.Forms.NotifyIcon{Icon=System.Drawing.Icon.ExtractAssociatedIcon(typeof(Pulse).Assembly.Location),Text="Brique Pulse • double-clic pour ouvrir",Visible=true};
 tray.DoubleClick+=delegate{RestoreTray();};var menu=new System.Windows.Forms.ContextMenuStrip();
 menu.Items.Add("Ouvrir",null,delegate{RestoreTray();});menu.Items.Add("Quitter",null,delegate{Close();});tray.ContextMenuStrip=menu;Hide();}
 catch{RestoreTray();}}

}
