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
  public double week,prev,users=-1,reach=-1,perPlayer=-1;
  public bool drop;
  public List<PointData> daily=new List<PointData>(),people=new List<PointData>();
 }

 Dictionary<string,List<PointData>> eventCounts=new Dictionary<string,List<PointData>>();
 Dictionary<string,List<PointData>> eventUsers=new Dictionary<string,List<PointData>>();
 Dictionary<string,double> eventWeekUsers=new Dictionary<string,double>();
 List<string> nativeEvents=new List<string>();
 readonly HashSet<string> eventAlerted=new HashSet<string>();
 string eventStatus="En attente des événements du plugin.",eventPick,eventFilter="";
 List<string> funnelDraft=new List<string>();
 TextBox eventSearch;

 void ClearEvents(){eventCounts.Clear();eventUsers.Clear();eventWeekUsers.Clear();nativeEvents.Clear();eventAlerted.Clear();eventPick=null;eventStatus="En attente des événements du plugin.";}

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
  Func<string,string,int,object> query=(metric,granularity,span)=>new{metric=metric,granularity=granularity,breakdown=new[]{"CustomField1"},
   filter=new[]{new{dimension="CustomEventName",values=new[]{"BPEvent"},operation="In"}},startTime=Stamp(end.AddDays(-span)),endTime=Stamp(end)};
  try{
   var counts=Daily(await FunnelCall<Op>("metrics",query("CustomEventCount","OneDay",35),ct));
   var users=Daily(await FunnelCall<Op>("metrics",query("CustomEventCountUser","OneDay",35),ct));
   var week=await FunnelCall<Op>("metrics",query("CustomEventCountUser","None",7),ct);
   ct.ThrowIfCancellationRequested();
   var weekUsers=new Dictionary<string,double>();
   foreach(var s in week.response.values??new Series[0]){
    if(s.breakdowns==null||s.breakdowns.Length==0)continue;
    var p=(s.dataPoints??new PointData[0]).FirstOrDefault(x=>x.value.HasValue&&x.status!="NotStatisticallySignificant");
    if(p!=null)weekUsers[Label(s)]=p.value.Value;}
   eventCounts=counts;eventUsers=users;eventWeekUsers=weekUsers;
   eventStatus=counts.Count==0?"Aucun événement reçu. Appelle Pulse.Event(player, \"Code\") depuis un script serveur.":"35 derniers jours   ·   données quotidiennes Roblox en UTC";
   foreach(var st in EventStats())if(st.drop&&eventAlerted.Add(st.shift))Alert("Événement en chute",st.shift);
  }catch(Exception e){if(ct.IsCancellationRequested)return;eventStatus=Explain(e);}
  // Événements personnalisés envoyés par le jeu sans passer par Brique Pulse, si l’API accepte ce découpage.
  try{
   var res=await FunnelCall<Op>("metrics",new{metric="CustomEventCount",granularity="None",breakdown=new[]{"CustomEventName"},startTime=Stamp(end.AddDays(-7)),endTime=Stamp(end)},ct);
   ct.ThrowIfCancellationRequested();
   nativeEvents=(res.response.values??new Series[0]).Where(s=>s.breakdowns!=null&&s.breakdowns.Length>0&&!Label(s).StartsWith("BP"))
    .Select(s=>new{name=Label(s),p=(s.dataPoints??new PointData[0]).FirstOrDefault(x=>x.value.HasValue)}).Where(x=>x.p!=null)
    .OrderByDescending(x=>x.p.value.Value).Take(15).Select(x=>x.name+"   ·   "+Num(x.p.value.Value)).ToList();
  }catch{if(ct.IsCancellationRequested)return;nativeEvents.Clear();}}

 // Chute ou envolée de la dernière journée face à la moyenne des 7 jours précédents.
 static string EventShift(string name,List<PointData> pts,out bool drop){
  drop=false;
  if(pts.Count<8)return null;
  var last=pts[pts.Count-1];var before=pts.Skip(pts.Count-8).Take(7).Where(p=>last.time-p.time<=TimeSpan.FromDays(7)).ToList();
  if(before.Count<5)return null;
  double avg=before.Average(p=>p.value.Value),v=last.value.Value;
  if(avg<20)return null;
  if(v<=avg*.5){drop=true;return name+"   ·   "+Num(v)+" le "+Day(last)+" contre "+Num(Math.Round(avg))+" par jour en moyenne ("+Num(v/avg-1," %")+")";}
  if(v>=avg*2&&v-avg>=20)return name+"   ·   "+Num(v)+" le "+Day(last)+" contre "+Num(Math.Round(avg))+" par jour en moyenne (+"+Num(v/avg-1," %")+")";
  return null;}

 List<EventStat> EventStats(){
  var list=new List<EventStat>();
  if(eventCounts.Count==0)return list;
  var anchor=eventCounts.Values.Where(v=>v.Count>0).Max(v=>v.Last().time).AddDays(1);
  Func<List<PointData>,int,int,List<PointData>> window=(pts,from,to)=>pts.Where(p=>p.time>=anchor.AddDays(-from)&&p.time<anchor.AddDays(-to)).ToList();
  foreach(var pair in eventCounts){
   var st=new EventStat{name=pair.Key,daily=pair.Value};
   st.week=window(pair.Value,7,0).Sum(p=>p.value.Value);st.prev=window(pair.Value,14,7).Sum(p=>p.value.Value);
   List<PointData> people;
   if(eventUsers.TryGetValue(pair.Key,out people)){
    st.people=people;var recent=window(people,7,0);
    if(recent.Count>0){
     st.users=recent.Average(p=>p.value.Value);
     var dau=metrics[0].points.Where(p=>recent.Any(r=>r.time==p.time.Date)).ToList();
     if(dau.Count>0&&dau.Average(p=>p.value.Value)>0)st.reach=Math.Min(1,st.users/dau.Average(p=>p.value.Value));}}
   double unique;
   if(eventWeekUsers.TryGetValue(pair.Key,out unique)&&unique>0)st.perPlayer=st.week/unique;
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

 bool EventsBusy(){return page==17&&(funnelDraft.Count>0||(eventSearch!=null&&eventSearch.IsKeyboardFocusWithin));}

 FrameworkElement EventsView(){
  var v=V(T("Événements",22,white,true),Gap(6),T(eventStatus,13,muted),Gap());
  var stats=EventStats();
  if(stats.Count==0){
   v.Children.Add(Box(V(T("Aucun événement à analyser pour l’instant",16,white,true),Gap(8),
    T("Depuis un script serveur : Pulse.Event(player, \"FirstMission\"). Déclare chaque code dans le plugin Studio (champ « Événements… autorisés »), puis publie le jeu. Roblox publie les chiffres le lendemain.",13,muted))));
   if(nativeEvents.Count>0){v.Children.Add(Gap());v.Children.Add(Listing("Autres événements envoyés par ton jeu   ·   7 jours",nativeEvents));}
   return v;}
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

  // Tableau filtrable : la saisie filtre les lignes sans redessiner la page.
  var table=new StackPanel();
  eventSearch=Field(eventFilter);eventSearch.FontSize=13;eventSearch.Padding=new Thickness(10,7,10,7);eventSearch.ToolTip="Filtrer par nom";
  Action fill=()=>{
   table.Children.Clear();
   var g=new Grid();
   foreach(var w in new[]{2.0,1,1.1,1,1,.9,1.5})g.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(w,GridUnitType.Star)});
   Action<int,int,UIElement> put=(row,c,e)=>{Grid.SetRow(e,row);Grid.SetColumn(e,c);g.Children.Add(e);};
   g.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
   var heads=new[]{"Événement","7 jours","Sur 7 j","Joueurs / jour","Part des actifs","Par joueur","28 jours"};
   for(int c=0;c<heads.Length;c++){var h=Caption(heads[c]);h.Margin=new Thickness(c==0?10:0,0,c==6?0:12,10);if(c>0&&c<6)h.HorizontalAlignment=HorizontalAlignment.Right;put(0,c,h);}
   int r=1;
   foreach(var s in stats.Where(x=>eventFilter==""||x.name.IndexOf(eventFilter,StringComparison.OrdinalIgnoreCase)>=0)){
    var st=s;g.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
    bool on=st.name==eventPick;
    var back=new Border{Background=on?B(raised):Brushes.Transparent,BorderBrush=B(edge),BorderThickness=new Thickness(0,1,0,0),CornerRadius=new CornerRadius(0),Cursor=System.Windows.Input.Cursors.Hand,ToolTip="Voir le détail de "+st.name};
    Grid.SetColumnSpan(back,7);put(r,0,back);
    back.MouseEnter+=delegate{if(!on)back.Background=B("#1F1D1B");};back.MouseLeave+=delegate{back.Background=on?B(raised):Brushes.Transparent;};
    back.MouseLeftButtonUp+=delegate{eventPick=on?null:st.name;Draw();};
    Func<UIElement,int,UIElement> cell=(e,c)=>{var fe=(FrameworkElement)e;fe.IsHitTestVisible=false;fe.VerticalAlignment=VerticalAlignment.Center;fe.Margin=new Thickness(c==0?10:0,10,c==6?8:12,10);if(c>0&&c<6)fe.HorizontalAlignment=HorizontalAlignment.Right;return fe;};
    put(r,0,cell(H(st.drop?(UIElement)new Ellipse{Width=7,Height=7,Fill=B(red),Margin=new Thickness(0,0,8,0)}:Gap(0),T(st.name,14,on?accent:white,on)),0));
    put(r,1,cell(Big(Num(st.week),15),1));
    put(r,2,cell(st.prev>0?(UIElement)Pill(Change(st.week,st.prev),Tone(st.week,st.prev)):T("nouveau",12,muted),2));
    put(r,3,cell(T(st.users<0?"—":Num(Math.Round(st.users)),14,white),3));
    put(r,4,cell(T(st.reach<0?"—":Num(st.reach," %"),14,white),4));
    put(r,5,cell(T(st.perPlayer<0?"—":st.perPlayer.ToString("0.0",CultureInfo.GetCultureInfo("fr-FR")),14,muted),5));
    put(r,6,cell(Spark(st.daily,st.drop?red:blue),6));
    r++;}
   if(r==1){g.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});put(1,0,T("Aucun événement ne correspond au filtre.",13,muted));}
   table.Children.Add(g);};
  eventSearch.TextChanged+=delegate{eventFilter=eventSearch.Text.Trim();fill();};
  fill();
  var hint=T("Filtrer par nom…",13,muted);hint.IsHitTestVisible=false;hint.Margin=new Thickness(12,0,0,0);hint.Visibility=eventFilter==""?Visibility.Visible:Visibility.Collapsed;
  eventSearch.TextChanged+=delegate{hint.Visibility=eventSearch.Text==""?Visibility.Visible:Visibility.Collapsed;};
  var searchBox=new Grid{Width=220};searchBox.Children.Add(eventSearch);searchBox.Children.Add(hint);
  v.Children.Add(Box(V(Row(T("Tous les événements",16,white,true),searchBox),Gap(6),
   T("Part des actifs : joueurs ayant déclenché l’événement / joueurs actifs du même jour, en moyenne sur 7 jours. Par joueur : déclenchements / joueurs uniques sur 7 jours.",12,muted),Gap(14),table)));

  var pick=stats.FirstOrDefault(s=>s.name==eventPick);
  if(pick!=null){
   v.Children.Add(Gap());
   var count=new Metric("Event","Déclenchements par jour");count.points.AddRange(pick.daily);
   var people=new Metric("EventUsers","Joueurs par jour");people.points.AddRange(pick.people);
   v.Children.Add(Row(T(pick.name+"   ·   30 derniers jours",17,white,true),Btn("Fermer",()=>{eventPick=null;Draw();})));v.Children.Add(Gap(10));
   int keep=days;days=30;
   v.Children.Add(Tiles(Compact()?1:2,Chart(count),Chart(people)));days=keep;}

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
  var funnelName=Field("");funnelName.FontSize=13;funnelName.Padding=new Thickness(10,7,10,7);funnelName.MaxLength=40;funnelName.ToolTip="Nom de l’entonnoir";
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
     funnelDraft.Clear();Draw();},true),Gap(6),Btn("Effacer",()=>{funnelDraft.Clear();Draw();})));}
  v.Children.Add(Box(fv));

  if(nativeEvents.Count>0){v.Children.Add(Gap());v.Children.Add(Listing("Autres événements envoyés par ton jeu   ·   7 jours",nativeEvents));}
  return v;}

 // Lignes pour le rapport, l’assistant et le serveur MCP.
 IEnumerable<string> EventLines(){
  foreach(var s in EventStats().Take(15))
   yield return s.name+"   ·   "+Num(s.week)+" en 7 jours"+(s.prev>0?" ("+Change(s.week,s.prev)+")":"")+(s.reach>=0?"   ·   "+Num(s.reach," %")+" des joueurs actifs":"")+(s.drop?"   ·   chute hier":"");}

 void DemoEvents(){
  ClearEvents();
  var rng=new Random(21);var end=DateTime.UtcNow.Date;
  var plan=new[]{
   Tuple.Create("ShopOpened",2600.0,2.4),Tuple.Create("PetHatched",1700.0,3.1),Tuple.Create("QuestStarted",1900.0,1.3),Tuple.Create("TutorialDone",1450.0,1.0),
   Tuple.Create("QuestCompleted",1200.0,1.2),Tuple.Create("FirstMission",840.0,1.0),Tuple.Create("BossDefeated",310.0,1.1),Tuple.Create("InviteSent",160.0,1.4)};
  foreach(var e in plan){
   var counts=new List<PointData>();var users=new List<PointData>();
   for(int d=35;d>=1;d--){
    double v=e.Item2*(1+.07*Math.Sin(d*.9)+.08*rng.NextDouble());
    if(e.Item1=="PetHatched"&&d<=7)v*=1.28;
    if(e.Item1=="QuestCompleted"&&d==1)v*=.43;
    v=Math.Round(v);
    counts.Add(new PointData{time=end.AddDays(-d),value=v});users.Add(new PointData{time=end.AddDays(-d),value=Math.Round(v/e.Item3)});}
   eventCounts[e.Item1]=counts;eventUsers[e.Item1]=users;
   eventWeekUsers[e.Item1]=Math.Round(users.Skip(28).Sum(p=>p.value.Value)*.58);}
  nativeEvents.Add("CoinsCollected   ·   48 210");nativeEvents.Add("LevelUp   ·   6 932");
  eventStatus="Exemples fictifs   ·   35 derniers jours";}

}
