using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
public partial class Pulse {

 // Style graphique : fond charbon chaud, une seule couleur d'accent (brique), chiffres en Bahnschrift,
 // icônes vectorielles dessinées ici plutôt que des symboles Unicode.

 const string accent="#D9623B",raised="#24221F",rail="#171614";
 static readonly FontFamily Digits=new FontFamily("Bahnschrift, Segoe UI");
 static Color C(string s){return (Color)ColorConverter.ConvertFromString(s);}

 // Chiffres : police tabulaire pour que les valeurs ne « dansent » pas à chaque actualisation.
 static TextBlock Big(string s,double n=28,string c=white){
  var t=T(s,n,c,true);t.FontFamily=Digits;Typography.SetNumeralAlignment(t,FontNumeralAlignment.Tabular);return t;}
 static TextBlock Caption(string s){return T(s.ToUpper(CultureInfo.GetCultureInfo("fr-FR")),11,muted,true);}
 static Border Pill(string text,string color){
  return new Border{Child=T(text,12,color,true),Background=new SolidColorBrush(C(color)){Opacity=.14},CornerRadius=new CornerRadius(10),
   Padding=new Thickness(9,3,9,3),VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Right};}

 // Logo : trois briques en appareil.
 static FrameworkElement Logo(bool withText=true){
  var c=new Canvas{Width=22,Height=17,VerticalAlignment=VerticalAlignment.Center};
  Action<double,double,double> brick=(x,y,w)=>{
   var r=new System.Windows.Shapes.Rectangle{Width=w,Height=7,RadiusX=1.5,RadiusY=1.5,Fill=B(accent)};
   Canvas.SetLeft(r,x);Canvas.SetTop(r,y);c.Children.Add(r);};
  brick(0,9.5,10);brick(12,9.5,10);brick(5,.5,12);
  if(!withText)return c;
  return H(c,Gap(10),T("Brique",17,white,true),T(" Pulse",17,muted));}

 const string IconHome="M3,9.5 L10,3.5 L17,9.5 M5,8 L5,16.5 L15,16.5 L15,8";
 const string IconGrid="M3.5,3.5 L8.5,3.5 L8.5,8.5 L3.5,8.5 Z M11.5,3.5 L16.5,3.5 L16.5,8.5 L11.5,8.5 Z M3.5,11.5 L8.5,11.5 L8.5,16.5 L3.5,16.5 Z M11.5,11.5 L16.5,11.5 L16.5,16.5 L11.5,16.5 Z";
 const string IconBars="M4,16.5 L4,11 M8,16.5 L8,6 M12,16.5 L12,9 M16,16.5 L16,3.5";
 const string IconPeople="M7,6.5 A3,3 0 1 0 13,6.5 A3,3 0 1 0 7,6.5 M3.5,17 C4,12.5 16,12.5 16.5,17";
 const string IconPulse="M2,10.5 L6,10.5 L8,5 L12,16 L14,10.5 L18,10.5";
 const string IconTarget="M3,10 A7,7 0 1 0 17,10 A7,7 0 1 0 3,10 M7,10 A3,3 0 1 0 13,10 A3,3 0 1 0 7,10";
 const string IconChat="M3.5,4.5 L16.5,4.5 L16.5,13 L9,13 L5.5,16.5 L5.5,13 L3.5,13 Z";
 const string IconMore="M4.5,10 L4.6,10 M10,10 L10.1,10 M15.5,10 L15.6,10";
 const string IconSearch="M3.5,8.5 A5,5 0 1 0 13.5,8.5 A5,5 0 1 0 3.5,8.5 M12.2,12.2 L16.5,16.5";
 const string IconFold="M12,5 L7,10 L12,15";
 const string IconUnfold="M8,5 L13,10 L8,15";

 static System.Windows.Shapes.Path Icon(string data,string color){
  return new System.Windows.Shapes.Path{Data=Geometry.Parse(data),Stroke=B(color),StrokeThickness=data==IconMore?2.6:1.6,
   StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round,
   Width=20,Height=20,Stretch=Stretch.None,VerticalAlignment=VerticalAlignment.Center};}

 static ControlTemplate Flat(double radius,Thickness border){
  var f=new FrameworkElementFactory(typeof(Border));
  f.SetValue(Border.CornerRadiusProperty,new CornerRadius(radius));
  f.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));
  f.SetValue(Border.BorderBrushProperty,new TemplateBindingExtension(Control.BorderBrushProperty));
  f.SetValue(Border.BorderThicknessProperty,border);
  f.SetValue(Border.PaddingProperty,new TemplateBindingExtension(Control.PaddingProperty));
  var p=new FrameworkElementFactory(typeof(ContentPresenter));
  p.SetValue(ContentPresenter.HorizontalAlignmentProperty,new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
  p.SetValue(ContentPresenter.VerticalAlignmentProperty,VerticalAlignment.Center);
  f.AppendChild(p);
  return new ControlTemplate(typeof(Button)){VisualTree=f};}

 // Entrée de la barre latérale : icône + libellé, fond discret et icône brique quand la rubrique est ouverte.
 static Button NavItem(string icon,string label,bool active,bool slim,Action act){
  var content=new StackPanel{Orientation=Orientation.Horizontal};
  content.Children.Add(Icon(icon,active?accent:muted));
  if(!slim){content.Children.Add(Gap(11));content.Children.Add(T(label,13.5,active?white:muted,active));}
  var idle=active?B(raised):Brushes.Transparent;
  var b=new Button{Content=content,Background=idle,BorderBrush=Brushes.Transparent,Padding=slim?new Thickness(8,7,8,7):new Thickness(10,7,10,7),
   HorizontalContentAlignment=HorizontalAlignment.Left,Cursor=System.Windows.Input.Cursors.Hand,ToolTip=label,Template=Flat(7,new Thickness(0))};
  b.MouseEnter+=delegate{if(!active)b.Background=B("#1F1D1B");};
  b.MouseLeave+=delegate{b.Background=idle;};
  b.Click+=delegate{act();};
  return b;}

 // Onglet de rubrique : texte souligné d'un trait brique quand il est actif.
 static Button Tab(string label,bool active,Action act){
  var b=new Button{Content=T(label,13.5,active?white:muted,active),Background=Brushes.Transparent,BorderBrush=active?B(accent):Brushes.Transparent,
   Padding=new Thickness(2,6,2,9),Margin=new Thickness(0,0,22,0),Cursor=System.Windows.Input.Cursors.Hand,Template=Flat(0,new Thickness(0,0,0,2))};
  if(!active){b.MouseEnter+=delegate{((TextBlock)b.Content).Foreground=B(white);};b.MouseLeave+=delegate{((TextBlock)b.Content).Foreground=B(muted);};}
  b.Click+=delegate{act();};
  return b;}

 static void Dark(ContextMenu m){
  m.Background=B(panel);m.Foreground=B(white);m.BorderBrush=B(edge);m.Padding=new Thickness(4);
  foreach(var item in m.Items){var mi=item as MenuItem;if(mi!=null){mi.Foreground=B(white);mi.Padding=new Thickness(6,6,10,6);}}}

}
