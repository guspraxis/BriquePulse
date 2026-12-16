using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
public partial class Pulse {

 // Analyse des événements envoyés par Pulse.Event : volume par jour, joueurs touchés, part des joueurs actifs,
 // évolution sur 7 jours, chutes brutales et entonnoirs construits à partir de ces événements.

 class EventStat {
  public string name,shift;
  public double week,prev,users=-1,reach=-1,perPlayer=-1,sum=-1,unique=-1;
  public Dictionary<string,double> platforms=new Dictionary<string,double>();
  // Un compteur sans valeur vaut 1 par déclenchement : sa somme égale le nombre de déclenchements.
  // Tolérance de 5 % : la somme et les comptes quotidiens ne couvrent pas toujours exactement les mêmes jours.
  public bool HasValue{get{return sum>=0&&(week>0?Math.Abs(sum/week-1)>.05:sum>.5);}}
  public bool drop;
  public List<PointData> daily=new List<PointData>(),people=new List<PointData>();
 }

 Dictionary<string,List<PointData>> eventCounts=new Dictionary<string,List<PointData>>();
 Dictionary<string,List<PointData>> eventUsers=new Dictionary<string,List<PointData>>();
 Dictionary<string,double> eventWeekUsers=new Dictionary<string,double>(),eventSums=new Dictionary<string,double>();
 Dictionary<string,Dictionary<string,double>> eventPlatforms=new Dictionary<string,Dictionary<string,double>>();
 List<string> nativeEvents=new List<string>();
 List<EventStat> eventStats=new List<EventStat>();
 readonly HashSet<string> eventAlerted=new HashSet<string>();
 const string EventsWaiting="En attente des événements du plugin.";
 string eventStatus=EventsWaiting,eventPick,eventFilter="",funnelTitle="";
 List<string> funnelDraft=new List<string>();

 void ClearEvents(){eventCounts.Clear();eventUsers.Clear();eventWeekUsers.Clear();eventSums.Clear();eventPlatforms.Clear();nativeEvents.Clear();eventStats.Clear();eventAlerted.Clear();eventPick=null;eventStatus=EventsWaiting;}

 // Requête Open Cloud sur un événement du module (BPEvent, BPError…), découpée par code.
 static object EventQuery(string code,string metric,string granularity,int span,string also=null){
  var end=DateTime.UtcNow.Date;
  return new{metric=metric,granularity=granularity,breakdown=also==null?new[]{"CustomField1"}:new[]{"CustomField1",also},
   filter=new[]{new{dimension="CustomEventName",values=new[]{code},operation="In"}},startTime=Stamp(end.AddDays(-span)),endTime=Stamp(end)};}

 // Valeur d’une dimension dans une série découpée par plusieurs dimensions.
 static string DimValue(Series s,string dimension,int index){
  var d=s.breakdowns.FirstOrDefault(x=>x.dimension==dimension)??(s.breakdowns.Length>index?s.breakdowns[index]:null);
  return d==null?"":d.displayValue??d.value;}
 static string PlatformName(string raw){
  switch(raw){case "Computer":return "PC";case "Phone":return "Téléphone";case "Tablet":return "Tablette";case "Console":return "Console";case "VR":return "Casque VR";default:return raw==""?"Autre":raw;}}

 static Dictionary<string,List<PointData>> Daily(Op res){
  var map=new Dictionary<string,List<PointData>>();
  foreach(var s in res.response.values??new Series[0]){
   if(s.breakdowns==null||s.breakdowns.Length==0)continue;
   var pts=(s.dataPoints??new PointData[0]).Where(p=>p.value.HasValue&&p.status!="NotStatisticallySignificant")
    .Select(p=>new PointData{time=p.time.ToUniversalTime().Date,value=p.value}).OrderBy(p=>p.time).ToList();
   if(pts.Count>0)map[Label(s)]=pts;}
  return map;}

 async Task LoadEvents(CancellationToken ct){
  var end=DateTime.UtcNow.Date;
  try{
   // Requêtes successives : l’API d’analyse limite le nombre d’appels simultanés par clé.
   var counts=Daily(await FunnelCall<Op>("metrics",EventQuery("BPEvent","CustomEventCount","OneDay",35),ct));
   var users=Daily(await FunnelCall<Op>("metrics",EventQuery("BPEvent","CustomEventCountUser","OneDay",35),ct));
   var week=Daily(await FunnelCall<Op>("metrics",EventQuery("BPEvent","CustomEventCountUser","None",7),ct));
   var sums=Daily(await FunnelCall<Op>("metrics",EventQuery("BPEvent","CustomEventSumValue","None",7),ct));
   var split=await FunnelCall<Op>("metrics",EventQuery("BPEvent","CustomEventCountUser","None",7,"Platform"),ct);
   ct.ThrowIfCancellationRequested();
   var platforms=new Dictionary<string,Dictionary<string,double>>();
   foreach(var s in split.response.values??new Series[0]){
    if(s.breakdowns==null||s.breakdowns.Length<2)continue;
    var p=(s.dataPoints??new PointData[0]).FirstOrDefault(x=>x.value.HasValue&&x.status!="NotStatisticallySignificant");if(p==null)continue;
    string name=DimValue(s,"CustomField1",0),platform=PlatformName(DimValue(s,"Platform",1));
    if(!platforms.ContainsKey(name))platforms[name]=new Dictionary<string,double>();
    double n;platforms[name].TryGetValue(platform,out n);platforms[name][platform]=n+p.value.Value;}
   eventCounts=counts;eventUsers=users;eventWeekUsers=week.ToDictionary(p=>p.Key,p=>p.Value[0].value.Value);
   eventSums=sums.ToDictionary(p=>p.Key,p=>p.Value[0].value.Value);eventPlatforms=platforms;
   eventStatus=counts.Count==0?"Aucun événement reçu. Appelle Pulse.Event(player, \"Code\") depuis un script serveur.":"35 derniers jours   ·   données quotidiennes Roblox en UTC";
   eventStats=EventStats();
   foreach(var st in eventStats)if(st.drop&&eventAlerted.Add(st.shift))Alert("Événement en chute",st.shift);
  }catch(Exception e){if(ct.IsCancellationRequested)return;eventStatus=Explain(e);}
  // Noms des autres événements personnalisés du jeu : Roblox ne permet pas de découper par nom,
  // seulement de lister les noms existants.
  try{
   var res=await FunnelCall<Discovery>("dimension-values",new{metric="CustomEventCount",dimensions=new[]{"CustomEventName"},startTime=Stamp(end.AddDays(-7)),endTime=Stamp(end)},ct);
   ct.ThrowIfCancellationRequested();
   nativeEvents=(res.response.values??new List<DimensionGroup>()).SelectMany(x=>x.values??new Dim[0]).Select(x=>x.displayValue??x.value)
    .Where(x=>!String.IsNullOrEmpty(x)&&!x.StartsWith("BP")).Distinct().Take(30).ToList();
  }catch{if(ct.IsCancellationRequested)return;nativeEvents.Clear();}}

 // Chute ou envolée de la dernière journée face à la moyenne des 7 jours précédents.
 static string EventShift(string name,List<PointData> pts,out bool drop){
  drop=false;
  if(pts.Count<8)return null;
  var last=pts[pts.Count-1];var before=pts.Skip(pts.Count-8).Take(7).Where(p=>last.time-p.time<=TimeSpan.FromDays(7)).ToList();
  if(before.Count<5)return null;
  double avg=before.Average(p=>p.value.Value),v=last.value.Value;
  drop=avg>=20&&v<=avg*.5;
  if(avg<20||!drop&&!(v>=avg*2&&v-avg>=20))return null;
  return name+"   ·   "+Num(v)+" le "+Day(last)+" contre "+Num(Math.Round(avg))+" par jour en moyenne ("+Change(v,avg)+")";}

 // Joueurs actifs quotidiens : première série des indicateurs.
 Metric Dau{get{return metrics[0];}}

 List<EventStat> EventStats(){
  var list=new List<EventStat>();
  if(eventCounts.Count==0)return list;
  var anchor=eventCounts.Values.Where(v=>v.Count>0).Max(v=>v.Last().time).AddDays(1);
  Func<List<PointData>,int,int,List<PointData>> window=(pts,from,to)=>pts.Where(p=>p.time>=anchor.AddDays(-from)&&p.time<anchor.AddDays(-to)).ToList();
  var active=new Dictionary<DateTime,double>();
  foreach(var p in Dau.points)active[p.time.Date]=p.value.Value;
  foreach(var pair in eventCounts){
   var st=new EventStat{name=pair.Key,daily=pair.Value};
   st.week=window(pair.Value,7,0).Sum(p=>p.value.Value);st.prev=window(pair.Value,14,7).Sum(p=>p.value.Value);
   List<PointData> people;
   if(eventUsers.TryGetValue(pair.Key,out people)){
    st.people=people;var recent=window(people,7,0);
    if(recent.Count>0){
     st.users=recent.Average(p=>p.value.Value);
     var dau=recent.Where(r=>active.ContainsKey(r.time)).Select(r=>active[r.time]).ToList();
     if(dau.Count>0&&dau.Average()>0)st.reach=Math.Min(1,st.users/dau.Average());}}
   double unique,sum;Dictionary<string,double> platforms;
   if(eventWeekUsers.TryGetValue(pair.Key,out unique)&&unique>0){st.unique=unique;st.perPlayer=st.week/unique;}
   if(eventSums.TryGetValue(pair.Key,out sum))st.sum=sum;
   if(eventPlatforms.TryGetValue(pair.Key,out platforms))st.platforms=platforms;
   bool drop;st.shift=EventShift(pair.Key,pair.Value,out drop);st.drop=drop;
   list.Add(st);}
  return list.OrderByDescending(s=>s.week).ToList();}

 static string Change(double now,double before){return before<=0?"":(now>=before?"+":"")+Num(now/before-1," %");}
 // Vert ou rouge seulement au-delà de 2 % d’écart, gris sinon.
 static string Tone(double now,double before){return before<=0||Math.Abs(now/before-1)<.02?muted:now>before?green:red;}

 // Entonnoir à partir d’événements : joueurs uniques sur 7 jours pour chaque étape.
 Funnel EventFunnel(string saved){
  var parts=saved.Split('|');var f=new Funnel{name=parts[0]};
  foreach(var step in parts.Skip(1)){double n;f.steps.Add(Tuple.Create(step,eventWeekUsers.TryGetValue(step,out n)?n:0));}
  return f;}
 IEnumerable<string> SavedEventFunnels(){
  var saved=desk==null?new List<string>():desk.eventFunnels;
  if(saved.Count==0&&demo)return new[]{"Quêtes (exemple)|QuestStarted|QuestCompleted|BossDefeated"};
  return saved;}

 // Barres d’entonnoir partagées par les parcours Roblox et les entonnoirs d’événements.
 static FrameworkElement FunnelBars(Funnel f){
  var v=new StackPanel();
  if(f.steps.Count==0)return v;
  double top=Math.Max(1,f.steps.Max(s=>s.Item2));
  int worst=f.Worst();double worstRate=worst<0?1:f.steps[worst].Item2/f.steps[worst-1].Item2;
  for(int i=0;i<f.steps.Count;i++){
   var s=f.steps[i];
   UIElement badge;
   if(i==0)badge=T("départ",12,muted);
   else{
    double a=f.steps[i-1].Item2;
    if(a<=0)badge=T("—",12,muted);
    else if(s.Item2>a){var more=Pill("plus que l’étape précédente",muted);more.ToolTip="Des joueurs arrivent ici sans être passés par l’étape précédente, ou l’ordre choisi ne correspond pas au jeu.";badge=more;}
    else badge=Pill(Num(s.Item2/a," %")+" de l’étape précédente",i==worst&&worstRate<.9?red:muted);}
   var head=new Grid();
   head.ColumnDefinitions.Add(new ColumnDefinition());head.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});head.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(110)});
   var label=H(T((i+1)+"",12,muted,true),Gap(10),T(s.Item1,14,white));head.Children.Add(label);
   Grid.SetColumn(badge,1);head.Children.Add(badge);
   var count=Big(Num(s.Item2),15,white);count.HorizontalAlignment=HorizontalAlignment.Right;Grid.SetColumn(count,2);head.Children.Add(count);
   var bar=new Grid{Height=8,Margin=new Thickness(0,7,0,0)};
   bar.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(Math.Max(.001,s.Item2),GridUnitType.Star)});
   bar.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(Math.Max(.001,top-s.Item2),GridUnitType.Star)});
   var track=new Border{Background=B(bg),CornerRadius=new CornerRadius(4)};Grid.SetColumnSpan(track,2);bar.Children.Add(track);
   bar.Children.Add(new Border{Background=B(i==worst&&worstRate<.9?accent:blue),CornerRadius=new CornerRadius(4)});
   if(i>0)v.Children.Add(Gap(14));
   v.Children.Add(head);v.Children.Add(bar);}
  double first=f.steps[0].Item2,lastValue=f.steps[f.steps.Count-1].Item2;
  if(first>0&&f.steps.Count>1){v.Children.Add(Gap(16));v.Children.Add(T("Conversion totale   "+Num(lastValue/first," %")+"   ·   "+Num(lastValue)+" joueurs sur "+Num(first),13,muted));}
  return v;}

 static FrameworkElement Spark(List<PointData> pts,string color){
  var c=new Canvas{Height=26,MinWidth=60,Background=Brushes.Transparent,ClipToBounds=true,VerticalAlignment=VerticalAlignment.Center};
  var recent=pts.Skip(Math.Max(0,pts.Count-28)).ToList();
  if(recent.Count<2)return c;
  c.SizeChanged+=delegate{
   c.Children.Clear();double w=c.ActualWidth,h=c.Height,max=recent.Max(p=>p.value.Value),min=recent.Min(p=>p.value.Value);
   if(max<=min)max=min+1;
   var line=new Polyline{Stroke=B(color),StrokeThickness=1.4,StrokeLineJoin=PenLineJoin.Round};
   for(int i=0;i<recent.Count;i++)line.Points.Add(new Point(2+(w-6)*i/(recent.Count-1),3+(h-6)*(max-recent[i].value.Value)/(max-min)));
   c.Children.Add(line);
   var end=line.Points.Last();var dot=new Ellipse{Width=5,Height=5,Fill=B(color)};Canvas.SetLeft(dot,end.X-2.5);Canvas.SetTop(dot,end.Y-2.5);c.Children.Add(dot);};
  return c;}

 FrameworkElement EventsView(){
  var v=V(T("Événements",22,white,true),Gap(6),T(eventStatus,13,muted),Gap());
  var stats=eventStats;
  if(stats.Count==0){
   v.Children.Add(Box(V(T("Aucun événement à analyser pour l’instant",16,white,true),Gap(8),
    T("Depuis un script serveur : Pulse.Event(player, \"FirstMission\"). Déclare chaque code dans le plugin Studio (champ « Événements… autorisés »), puis publie le jeu. Roblox publie les chiffres le lendemain.",13,muted))));
   return WithNative(v);}
  double total=stats.Sum(s=>s.week),before=stats.Sum(s=>s.prev);
  var rising=stats.Where(s=>s.prev>=20).OrderByDescending(s=>s.week/s.prev).FirstOrDefault();
  var watch=stats.FirstOrDefault(s=>s.drop);
  var tiles=new List<FrameworkElement>{
   Box(V(Caption("Événements suivis"),Gap(8),Big(stats.Count.ToString(),26))),
   Box(V(Caption("Déclenchements · 7 j"),Gap(8),Row(Big(Num(total),26),before>0?(UIElement)Pill(Change(total,before),Tone(total,before)):Gap(1)))),
   Box(V(Caption("Plus forte hausse"),Gap(8),T(rising==null||rising.week<=rising.prev?"—":rising.name,16,white,true),Gap(3),T(rising==null||rising.week<=rising.prev?"aucune sur 7 jours":Change(rising.week,rising.prev)+" sur 7 jours",12,green))),
   Box(V(Caption("À surveiller"),Gap(8),T(watch==null?"Rien à signaler":watch.name,16,watch==null?muted:white,true),Gap(3),T(watch==null?"aucune chute brutale":"chute hier",12,watch==null?muted:red)))};
  v.Children.Add(Tiles(Compact()?2:4,tiles.ToArray()));v.Children.Add(Gap());
  var shifts=stats.Where(s=>s.shift!=null).ToList();
  if(shifts.Count>0){
   var sv=V(T("Signaux de la dernière journée",15,white,true));
   foreach(var s in shifts){sv.Children.Add(Gap(9));sv.Children.Add(H(Pill(s.drop?"chute":"hausse",s.drop?red:green),Gap(10),T(s.shift,13,white)));}
   v.Children.Add(Box(sv));v.Children.Add(Gap());}

  // Tableau filtrable : les lignes sont construites une fois, la saisie ne fait que les masquer.
  var g=Table(2.0,1,1.1,1,1,.9,1.5);
  var heads=new[]{"Événement","7 jours","Sur 7 j","Joueurs / jour","Part des actifs","Par joueur","28 jours"};
  int top=AddRow(g);
  for(int c=0;c<heads.Length;c++){var h=Caption(heads[c]);h.Margin=new Thickness(c==0?10:0,0,c==6?0:12,10);if(c>0&&c<6)h.HorizontalAlignment=HorizontalAlignment.Right;Put(g,top,c,h);}
  var rows=new List<Tuple<string,UIElement[]>>();
  foreach(var s in stats){
   var st=s;int r=AddRow(g);bool on=st.name==eventPick;
   var idle=on?B(raised):Brushes.Transparent;
   var back=new Border{Background=idle,BorderBrush=B(edge),BorderThickness=new Thickness(0,1,0,0),Cursor=System.Windows.Input.Cursors.Hand,ToolTip="Voir le détail de "+st.name};
   back.MouseEnter+=delegate{if(!on)back.Background=B(hover);};back.MouseLeave+=delegate{back.Background=idle;};
   back.MouseLeftButtonUp+=delegate{eventPick=on?null:st.name;Draw();};
   var cells=new UIElement[]{
    H(st.drop?(UIElement)new Ellipse{Width=7,Height=7,Fill=B(red),Margin=new Thickness(0,0,8,0)}:Gap(0),st.HasValue?(UIElement)V(T(st.name,14,on?accent:white,on),T("valeur "+Num(Math.Round(st.sum)),11,muted)):T(st.name,14,on?accent:white,on)),
    Big(Num(st.week),15),
    st.prev>0?(UIElement)Pill(Change(st.week,st.prev),Tone(st.week,st.prev)):T("nouveau",12,muted),
    T(st.users<0?"—":Num(Math.Round(st.users)),14,white),
    T(st.reach<0?"—":Num(st.reach," %"),14,white),
    T(st.perPlayer<0?"—":st.perPlayer.ToString("0.0",fr),14,muted),
    Spark(st.daily,st.drop?red:blue)};
   Put(g,r,0,back,7);
   for(int c=0;c<cells.Length;c++){
    var fe=(FrameworkElement)cells[c];fe.IsHitTestVisible=false;fe.VerticalAlignment=VerticalAlignment.Center;
    fe.Margin=new Thickness(c==0?10:0,10,c==6?8:12,10);if(c>0&&c<6)fe.HorizontalAlignment=HorizontalAlignment.Right;Put(g,r,c,fe);}
   rows.Add(Tuple.Create(st.name,new UIElement[]{back}.Concat(cells).ToArray()));}
  var none=T("Aucun événement ne correspond au filtre.",13,muted);Put(g,AddRow(g),0,none,7);
  var search=Field(eventFilter);search.FontSize=13;search.Padding=new Thickness(10,7,10,7);search.ToolTip="Filtrer par nom";
  var hint=T("Filtrer par nom…",13,muted);hint.IsHitTestVisible=false;hint.Margin=new Thickness(12,0,0,0);
  Action filter=()=>{
   int shown=0;
   foreach(var row in rows){bool keep=eventFilter==""||row.Item1.IndexOf(eventFilter,StringComparison.OrdinalIgnoreCase)>=0;if(keep)shown++;foreach(var e in row.Item2)e.Visibility=keep?Visibility.Visible:Visibility.Collapsed;}
   none.Visibility=shown==0?Visibility.Visible:Visibility.Collapsed;
   hint.Visibility=search.Text==""?Visibility.Visible:Visibility.Collapsed;};
  search.TextChanged+=delegate{eventFilter=search.Text.Trim();filter();};
  filter();
  var searchBox=new Grid{Width=220};searchBox.Children.Add(search);searchBox.Children.Add(hint);
  v.Children.Add(Box(V(Row(T("Tous les événements",16,white,true),searchBox),Gap(6),
   T("Part des actifs : joueurs ayant déclenché l’événement / joueurs actifs du même jour, en moyenne sur 7 jours. Par joueur : déclenchements / joueurs uniques sur 7 jours.",12,muted),Gap(14),g)));

  var pick=stats.FirstOrDefault(s=>s.name==eventPick);
  if(pick!=null){
   v.Children.Add(Gap());
   var count=new Metric("Event","Déclenchements par jour");count.points.AddRange(pick.daily);
   var people=new Metric("EventUsers","Joueurs par jour");people.points.AddRange(pick.people);
   v.Children.Add(Row(T(pick.name+"   ·   30 derniers jours",17,white,true),Btn("Fermer",()=>{eventPick=null;Draw();})));v.Children.Add(Gap(10));
   var facts=new List<FrameworkElement>();
   if(pick.HasValue){
    facts.Add(Box(V(Caption("Valeur totale · 7 j"),Gap(8),Big(Num(Math.Round(pick.sum)),24))));
    facts.Add(Box(V(Caption("Par déclenchement"),Gap(8),Big(Num(pick.sum/Math.Max(1,pick.week)),24))));
    if(pick.unique>0)facts.Add(Box(V(Caption("Par joueur · 7 j"),Gap(8),Big(Num(pick.sum/pick.unique),24))));}
   if(pick.platforms.Count>0){
    double all=Math.Max(1,pick.platforms.Values.Sum());var pv=V(Caption("Joueurs par appareil · 7 j"));
    foreach(var pair in pick.platforms.OrderByDescending(x=>x.Value)){pv.Children.Add(Gap(8));pv.Children.Add(Row(T(pair.Key,13,white),T(Num(pair.Value/all," %"),13,muted)));}
    facts.Add(Box(pv));}
   if(facts.Count>0){v.Children.Add(Tiles(Compact()?2:facts.Count,facts.ToArray()));v.Children.Add(Gap());}
   v.Children.Add(Tiles(Compact()?1:2,Chart(count,30),Chart(people,30)));}

  // Entonnoirs d’événements.
  v.Children.Add(Gap());
  var fv=V(T("Entonnoirs d’événements",16,white,true),Gap(6),
   T("Joueurs uniques sur 7 jours pour chaque événement, dans l’ordre choisi. C’est une approximation : Roblox ne donne pas l’ordre des actions d’un joueur. Pour un parcours ordonné exact, utilise Pulse.Step (onglet Parcours).",12,muted));
  foreach(var saved in SavedEventFunnels().ToList()){
   var f=EventFunnel(saved);var key=saved;
   fv.Children.Add(Gap(20));
   var actions=desk!=null&&desk.eventFunnels.Contains(key)?(UIElement)Btn("Retirer",()=>{desk.eventFunnels.Remove(key);StoreDesk();Draw();}):T("",12,muted);
   fv.Children.Add(Row(T(f.name,15,white,true),actions));fv.Children.Add(Gap(12));fv.Children.Add(FunnelBars(f));}
  fv.Children.Add(Gap(22));
  fv.Children.Add(new Border{Height=1,Background=B(edge)});fv.Children.Add(Gap(16));
  fv.Children.Add(T("Nouvel entonnoir",14,white,true));fv.Children.Add(Gap(8));
  var names=stats.Select(s=>s.name).OrderBy(n=>n).ToList();
  var choice=new ComboBox{ItemsSource=names,SelectedIndex=0,MinWidth=200};
  var funnelName=Field(funnelTitle);funnelName.TextChanged+=delegate{funnelTitle=funnelName.Text;};funnelName.FontSize=13;funnelName.Padding=new Thickness(10,7,10,7);funnelName.MaxLength=40;funnelName.ToolTip="Nom de l’entonnoir";
  fv.Children.Add(H(choice,Gap(8),Btn("Ajouter l’étape",()=>{var n=choice.SelectedItem as string;if(n!=null&&funnelDraft.Count<8&&!funnelDraft.Contains(n)){funnelDraft.Add(n);Draw();}})));
  fv.Children.Add(Gap(10));
  fv.Children.Add(T(funnelDraft.Count==0?"Choisis au moins deux événements, dans l’ordre où les joueurs les rencontrent.":String.Join("   →   ",funnelDraft),13,funnelDraft.Count==0?muted:white));
  if(funnelDraft.Count>0){
   fv.Children.Add(Gap(10));
   var nameBox=new Grid{Width=240};nameBox.Children.Add(funnelName);
   fv.Children.Add(H(nameBox,Gap(8),Btn("Enregistrer",()=>{
     if(funnelDraft.Count<2){MessageBox.Show("Ajoute au moins deux étapes.");return;}
     var title=funnelName.Text.Replace("|"," ").Trim();if(title=="")title=funnelDraft[0]+" → "+funnelDraft[funnelDraft.Count-1];
     if(desk!=null){desk.eventFunnels.Add(title+"|"+String.Join("|",funnelDraft));StoreDesk();}
     funnelDraft.Clear();funnelTitle="";Draw();},true),Gap(6),Btn("Effacer",()=>{funnelDraft.Clear();funnelTitle="";Draw();})));}
  v.Children.Add(Box(fv));

  return WithNative(v);}
 StackPanel WithNative(StackPanel v){
  if(nativeEvents.Count>0){v.Children.Add(Gap());v.Children.Add(Listing("Autres événements personnalisés de ton jeu   ·   7 jours",nativeEvents));v.Children.Add(Gap(6));v.Children.Add(T("Envoyés sans Brique Pulse. Roblox n’en donne que les noms ici : leurs chiffres sont sur le Creator Hub.",12,muted));}
  return v;}

 // Lignes pour le rapport, l’assistant et le serveur MCP.
 IEnumerable<string> EventLines(){
  foreach(var s in eventStats.Take(15))
   yield return s.name+"   ·   "+Num(s.week)+" en 7 jours"+(s.prev>0?" ("+Change(s.week,s.prev)+")":"")+(s.reach>=0?"   ·   "+Num(s.reach," %")+" des joueurs actifs":"")+(s.HasValue?"   ·   valeur "+Num(Math.Round(s.sum)):"")+(s.drop?"   ·   chute hier":"");}

 void DemoEvents(){
  ClearEvents();
  var rng=new Random(21);var end=DateTime.UtcNow.Date;
  var plan=new[]{
   Tuple.Create("ShopOpened",2600.0,2.4),Tuple.Create("PetHatched",1700.0,3.1),Tuple.Create("QuestStarted",1900.0,1.3),Tuple.Create("TutorialDone",1450.0,1.0),
   Tuple.Create("QuestCompleted",1200.0,1.2),Tuple.Create("FirstMission",840.0,1.0),Tuple.Create("BossDefeated",310.0,1.1),Tuple.Create("InviteSent",160.0,1.4),
   Tuple.Create("CoinsCollected",5200.0,4.6)};
  var devices=new[]{Tuple.Create("Téléphone",.52),Tuple.Create("PC",.31),Tuple.Create("Tablette",.11),Tuple.Create("Console",.06)};
  foreach(var e in plan){
   var counts=new List<PointData>();var users=new List<PointData>();
   for(int d=35;d>=1;d--){
    double v=e.Item2*(1+.07*Math.Sin(d*.9)+.08*rng.NextDouble());
    if(e.Item1=="PetHatched"&&d<=7)v*=1.28;
    if(e.Item1=="QuestCompleted"&&d==1)v*=.43;
    v=Math.Round(v);
    counts.Add(new PointData{time=end.AddDays(-d),value=v});users.Add(new PointData{time=end.AddDays(-d),value=Math.Round(v/e.Item3)});}
   eventCounts[e.Item1]=counts;eventUsers[e.Item1]=users;
   eventWeekUsers[e.Item1]=Math.Round(users.Skip(28).Sum(p=>p.value.Value)*.58);
   double week=counts.Skip(28).Sum(p=>p.value.Value);
   eventSums[e.Item1]=e.Item1=="CoinsCollected"?Math.Round(week*24.6):week;
   var split=new Dictionary<string,double>();int k=0;
   foreach(var d in devices){split[d.Item1]=Math.Round(eventWeekUsers[e.Item1]*d.Item2*(e.Item1=="BossDefeated"&&k==0?.6:1));k++;}
   eventPlatforms[e.Item1]=split;}
  nativeEvents.Add("DailyLogin");nativeEvents.Add("EmoteUsed");
  eventStatus="Exemples fictifs   ·   35 derniers jours";
  eventStats=EventStats();}

}
