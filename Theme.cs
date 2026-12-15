using System;
using System.Collections.Generic;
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
 static readonly Dictionary<string,Color> colors=new Dictionary<string,Color>();
 static Color C(string s){lock(colors){Color c;if(!colors.TryGetValue(s,out c)){c=(Color)ColorConverter.ConvertFromString(s);colors[s]=c;}return c;}}
 const string hover="#1F1D1B",raisedHover="#2B2926",accentHover="#E3734D",onAccent="#FFF6F0";

 // Tableau à colonnes proportionnelles : Table(2,1,1) puis Put(g,AddRow(g),colonne,élément).
 static Grid Table(params double[] widths){var g=new Grid();foreach(var w in widths)g.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(w,GridUnitType.Star)});return g;}
 static int AddRow(Grid g){g.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});return g.RowDefinitions.Count-1;}
 static void Put(Grid g,int row,int col,UIElement e,int span=1){Grid.SetRow(e,row);Grid.SetColumn(e,col);if(span>1)Grid.SetColumnSpan(e,span);g.Children.Add(e);}
 // Saisie en cours (champ texte, mot de passe, liste ouverte) : l’actualisation automatique attend pour ne pas l’effacer.
 bool Typing(){
  if(shownPanel==null||!shownPanel.IsKeyboardFocusWithin)return false;
  var f=System.Windows.Input.Keyboard.FocusedElement;
  return f is System.Windows.Controls.Primitives.TextBoxBase||f is PasswordBox||f is ComboBoxItem||(f is ComboBox&&((ComboBox)f).IsDropDownOpen);}
 static readonly CultureInfo fr=CultureInfo.GetCultureInfo("fr-FR");
 string GameName(){return game!=null&&!String.IsNullOrEmpty(game.name)?game.name:"Univers "+id;}

 // Chiffres : police tabulaire pour que les valeurs ne « dansent » pas à chaque actualisation.
 static TextBlock Big(string s,double n=28,string c=white){
  var t=T(s,n,c,true);t.FontFamily=Digits;Typography.SetNumeralAlignment(t,FontNumeralAlignment.Tabular);return t;}
 static TextBlock Caption(string s){return T(s.ToUpper(fr),11,muted,true);}
 static Border Pill(string text,string color){
  return new Border{Child=T(text,12,color,true),Background=new SolidColorBrush(C(color)){Opacity=.14},CornerRadius=new CornerRadius(10),
   Padding=new Thickness(9,3,9,3),VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Right};}

 // Logo : trois briques en appareil.
 static FrameworkElement Logo(){
  var c=new Canvas{Width=22,Height=17,VerticalAlignment=VerticalAlignment.Center};
  Action<double,double,double> brick=(x,y,w)=>{
   var r=new System.Windows.Shapes.Rectangle{Width=w,Height=7,RadiusX=1.5,RadiusY=1.5,Fill=B(accent)};
   Canvas.SetLeft(r,x);Canvas.SetTop(r,y);c.Children.Add(r);};
  brick(0,9.5,10);brick(12,9.5,10);brick(5,.5,12);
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
  b.MouseEnter+=delegate{if(!active)b.Background=B(hover);};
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

 // Contrôles natifs (listes déroulantes, barres de défilement, dates) : sans ce thème, Windows les dessine en gris clair.
 static ResourceDictionary Skin(){
  const string x=@"<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' xmlns:p='clr-namespace:System.Windows.Controls.Primitives;assembly=PresentationFramework'>
 <SolidColorBrush x:Key='bpPanel' Color='{panel}'/><SolidColorBrush x:Key='bpEdge' Color='{edge}'/><SolidColorBrush x:Key='bpRaised' Color='{raised}'/><SolidColorBrush x:Key='bpBg' Color='{bg}'/>
 <SolidColorBrush x:Key='bpText' Color='{white}'/><SolidColorBrush x:Key='bpMuted' Color='{muted}'/><SolidColorBrush x:Key='bpAccent' Color='{accent}'/>
 <ControlTemplate x:Key='bpToggle' TargetType='ToggleButton'>
  <Border x:Name='b' Background='{StaticResource bpRaised}' BorderBrush='{StaticResource bpEdge}' BorderThickness='1' CornerRadius='6'>
   <Path HorizontalAlignment='Right' VerticalAlignment='Center' Margin='0,0,11,0' Data='M0,0 L4,4 L8,0' Stroke='{StaticResource bpMuted}' StrokeThickness='1.5' StrokeStartLineCap='Round' StrokeEndLineCap='Round'/>
  </Border>
  <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='#4A453F'/></Trigger>
   <Trigger Property='IsChecked' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='{StaticResource bpAccent}'/></Trigger></ControlTemplate.Triggers>
 </ControlTemplate>
 <Style TargetType='ComboBox'>
  <Setter Property='Foreground' Value='{StaticResource bpText}'/><Setter Property='FontSize' Value='13'/><Setter Property='MinHeight' Value='34'/>
  <Setter Property='Cursor' Value='Hand'/>
  <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ComboBox'>
   <Grid>
    <ToggleButton Template='{StaticResource bpToggle}' Focusable='False' IsChecked='{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}' ClickMode='Press'/>
    <ContentPresenter IsHitTestVisible='False' Margin='12,0,30,0' VerticalAlignment='Center' Content='{TemplateBinding SelectionBoxItem}' ContentTemplate='{TemplateBinding SelectionBoxItemTemplate}'/>
    <Popup x:Name='PART_Popup' IsOpen='{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}' Placement='Bottom' AllowsTransparency='True' Focusable='False' PopupAnimation='Fade'>
     <Border Margin='0,4,0,0' MinWidth='{Binding ActualWidth, RelativeSource={RelativeSource TemplatedParent}}' MaxHeight='{TemplateBinding MaxDropDownHeight}' Background='{StaticResource bpPanel}' BorderBrush='{StaticResource bpEdge}' BorderThickness='1' CornerRadius='6' Padding='4'>
      <ScrollViewer><ItemsPresenter/></ScrollViewer>
     </Border>
    </Popup>
   </Grid>
  </ControlTemplate></Setter.Value></Setter>
 </Style>
 <Style TargetType='ComboBoxItem'>
  <Setter Property='Foreground' Value='{StaticResource bpText}'/><Setter Property='Cursor' Value='Hand'/>
  <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ComboBoxItem'>
   <Border x:Name='b' Background='Transparent' CornerRadius='4' Padding='9,6,9,6'><ContentPresenter/></Border>
   <ControlTemplate.Triggers><Trigger Property='IsHighlighted' Value='True'><Setter TargetName='b' Property='Background' Value='{StaticResource bpRaised}'/></Trigger>
    <Trigger Property='IsSelected' Value='True'><Setter Property='Foreground' Value='{StaticResource bpAccent}'/></Trigger></ControlTemplate.Triggers>
  </ControlTemplate></Setter.Value></Setter>
 </Style>
 <Style TargetType='ScrollBar'>
  <Setter Property='Width' Value='10'/><Setter Property='MinWidth' Value='10'/>
  <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'>
   <Track x:Name='PART_Track' IsDirectionReversed='True'>
    <Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'>
     <Border x:Name='t' Background='#3A3632' CornerRadius='3' Margin='2,2,2,2'/>
     <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='t' Property='Background' Value='#57514A'/></Trigger></ControlTemplate.Triggers>
    </ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
   </Track>
  </ControlTemplate></Setter.Value></Setter>
  <Style.Triggers><Trigger Property='Orientation' Value='Horizontal'>
   <Setter Property='Width' Value='Auto'/><Setter Property='MinWidth' Value='0'/><Setter Property='Height' Value='10'/><Setter Property='MinHeight' Value='10'/>
   <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'>
    <Track x:Name='PART_Track' IsDirectionReversed='False'>
     <Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Border Background='#3A3632' CornerRadius='3' Margin='2'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
    </Track>
   </ControlTemplate></Setter.Value></Setter>
  </Trigger></Style.Triggers>
 </Style>
 <Style TargetType='DatePicker'>
  <Setter Property='Background' Value='{StaticResource bpRaised}'/><Setter Property='BorderBrush' Value='{StaticResource bpEdge}'/><Setter Property='Foreground' Value='{StaticResource bpText}'/>
 </Style>
 <Style TargetType='p:DatePickerTextBox'>
  <Setter Property='Foreground' Value='{StaticResource bpText}'/><Setter Property='CaretBrush' Value='{StaticResource bpAccent}'/>
  <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='p:DatePickerTextBox'>
   <Border Background='Transparent' Padding='4,2,4,2'><ScrollViewer x:Name='PART_ContentHost' VerticalAlignment='Center'/></Border>
  </ControlTemplate></Setter.Value></Setter>
 </Style>
 <Style TargetType='TextBox'>
  <Setter Property='Background' Value='{StaticResource bpBg}'/><Setter Property='Foreground' Value='{StaticResource bpText}'/><Setter Property='BorderBrush' Value='{StaticResource bpEdge}'/><Setter Property='CaretBrush' Value='{StaticResource bpAccent}'/>
 </Style>
 <Style TargetType='PasswordBox'>
  <Setter Property='Background' Value='{StaticResource bpBg}'/><Setter Property='Foreground' Value='{StaticResource bpText}'/><Setter Property='BorderBrush' Value='{StaticResource bpEdge}'/><Setter Property='CaretBrush' Value='{StaticResource bpAccent}'/><Setter Property='Padding' Value='10'/>
 </Style>
 <Style TargetType='ToolTip'>
  <Setter Property='Background' Value='{StaticResource bpPanel}'/><Setter Property='Foreground' Value='{StaticResource bpText}'/><Setter Property='BorderBrush' Value='{StaticResource bpEdge}'/><Setter Property='Padding' Value='8,5,8,5'/>
 </Style>
</ResourceDictionary>";
  var xaml=x.Replace("{panel}",panel).Replace("{edge}",edge).Replace("{raised}",raised).Replace("{bg}",bg).Replace("{white}",white).Replace("{muted}",muted).Replace("{accent}",accent);
  return (ResourceDictionary)System.Windows.Markup.XamlReader.Parse(xaml);}

}
