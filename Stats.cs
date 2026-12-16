using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
public partial class Pulse {

 // Statistiques de jeu : économie (Pulse.Earn / Pulse.Spend), progression (Pulse.Level)
 // et arrivée des nouveaux joueurs (indicateurs Roblox découpés par IsNewUser).

 class Economy {
  public string currency;
  public List<PointData> earned=new List<PointData>(),spent=new List<PointData>(),wallet=new List<PointData>();
  // Montants sur 7 jours : (type de transaction brut, montant) et (objet, montant dépensé).
  public List<Tuple<string,double>> sources=new List<Tuple<string,double>>(),sinks=new List<Tuple<string,double>>(),items=new List<Tuple<string,double>>();
 }

 const string StatsWaiting="En attente des données Roblox.";
 List<Economy> economies=new List<Economy>();
 List<Tuple<int,double>> levelsAll=new List<Tuple<int,double>>(),levelsNew=new List<Tuple<int,double>>();
 List<PointData> newDaily=new List<PointData>(),returningDaily=new List<PointData>();
 List<Tuple<string,double>> firstSessions=new List<Tuple<string,double>>();
 double newSession=-1,oldSession=-1;
 bool levelsNewOnly=true;
 string economyPick,economyStatus=StatsWaiting,progressStatus=StatsWaiting,newcomerStatus=StatsWaiting;

 void ClearStats(){
  economies.Clear();levelsAll.Clear();levelsNew.Clear();newDaily.Clear();returningDaily.Clear();firstSessions.Clear();
  newSession=oldSession=-1;economyPick=null;economyStatus=progressStatus=newcomerStatus=StatsWaiting;}

 // Requête Open Cloud générique : les clés absentes ne sont pas envoyées.
 static Dictionary<string,object> Ask(string metric,string granularity,int span,string[] breakdown=null,string filterDimension=null,string filterValue=null){
  var end=DateTime.UtcNow.Date;
  var q=new Dictionary<string,object>{{"metric",metric},{"granularity",granularity},{"startTime",Stamp(end.AddDays(-span))},{"endTime",Stamp(end)}};
  if(breakdown!=null)q["breakdown"]=breakdown;
  if(filterDimension!=null)q["filter"]=new[]{new Dictionary<string,object>{{"dimension",filterDimension},{"values",new[]{filterValue}},{"operation","In"}}};
  return q;}
 static List<PointData> Points(Series s){
  return (s.dataPoints??new PointData[0]).Where(p=>p.value.HasValue&&p.status!="NotStatisticallySignificant")
   .Select(p=>new PointData{time=p.time.ToUniversalTime().Date,value=p.value}).OrderBy(p=>p.time).ToList();}
 // Valeur unique d’une série sans découpage temporel (-1 si absente ou non significative).
 static double Total(Series s){var p=(s.dataPoints??new PointData[0]).FirstOrDefault(x=>x.value.HasValue&&x.status!="NotStatisticallySignificant");return p==null?-1:p.value.Value;}
 static Series[] All(Op res){return res.response.values??new Series[0];}
 // Somme des jours UTC entre J-from (inclus) et J-to (exclu).
 static double Sum(List<PointData> pts,int from,int to){var end=DateTime.UtcNow.Date;return pts.Where(p=>p.time>=end.AddDays(-from)&&p.time<end.AddDays(-to)).Sum(p=>p.value.Value);}
 static bool IsSink(string flow){return flow.IndexOf("sink",StringComparison.OrdinalIgnoreCase)>=0;}
 // Roblox renvoie IsNewUser sous forme de texte : on accepte les écritures courantes.
 static bool? NewUser(string raw){
  var v=(raw??"").Trim().ToLowerInvariant();
  if(v=="false"||v=="0"||v.Contains("return")||v.Contains("existing")||v.Contains("ancien"))return false;
  if(v=="true"||v=="1"||v.Contains("new")||v.Contains("nouveau"))return true;
  return null;}
 static string Kind(string raw){
  switch(raw){case "Gameplay":return "Jeu";case "Shop":return "Boutique";case "IAP":return "Achats en Robux";case "TimedReward":return "Récompenses dans le temps";
   case "Onboarding":return "Démarrage";case "ContextualPurchase":return "Achats en situation";default:return raw==""?"Autre":raw;}}

 async Task LoadStats(CancellationToken ct){
  await LoadRobux(ct);if(ct.IsCancellationRequested)return;
  await LoadEconomy(ct);if(ct.IsCancellationRequested)return;
  await LoadProgress(ct);if(ct.IsCancellationRequested)return;
  await LoadNewcomers(ct);}

 async Task LoadEconomy(CancellationToken ct){
  var end=DateTime.UtcNow.Date;
  try{
   var res=await FunnelCall<Discovery>("dimension-values",new{metric="EconomyTransactionAmount",dimensions=new[]{"CurrencyType"},startTime=Stamp(end.AddDays(-30)),endTime=Stamp(end)},ct);
   var names=(res.response.values??new List<DimensionGroup>()).SelectMany(x=>x.values??new Dim[0]).Select(x=>x.value).Where(x=>!String.IsNullOrEmpty(x)).Distinct().ToList();
   var fresh=new List<Economy>();
   // Trois monnaies au plus : quatre requêtes chacune, l’API limite le débit.
   foreach(var c in names.Take(3)){
    var e=new Economy{currency=c};
    foreach(var s in All(await FunnelCall<Op>("metrics",Ask("EconomyTransactionAmount","OneDay",30,new[]{"FlowType"},"CurrencyType",c),ct))){
     if(s.breakdowns==null||s.breakdowns.Length==0)continue;
     if(IsSink(DimValue(s,"FlowType",0)))e.spent=Points(s);else e.earned=Points(s);}
    foreach(var s in All(await FunnelCall<Op>("metrics",Ask("EconomyTransactionAmount","None",7,new[]{"FlowType","TransactionType"},"CurrencyType",c),ct))){
     double n=Total(s);if(n<0||s.breakdowns==null)continue;
     (IsSink(DimValue(s,"FlowType",0))?e.sinks:e.sources).Add(Tuple.Create(DimValue(s,"TransactionType",1),n));}
    foreach(var s in All(await FunnelCall<Op>("metrics",Ask("EconomyTransactionAmount","None",7,new[]{"FlowType","ItemSku"},"CurrencyType",c),ct))){
     double n=Total(s);if(n<0||s.breakdowns==null||!IsSink(DimValue(s,"FlowType",0)))continue;
     var item=DimValue(s,"ItemSku",1);if(item!="")e.items.Add(Tuple.Create(item,n));}
    e.items=e.items.OrderByDescending(x=>x.Item2).ToList();
    var wallet=All(await FunnelCall<Op>("metrics",Ask("EconomyAverageWalletBalance","OneDay",30,null,"CurrencyType",c),ct)).FirstOrDefault();
    if(wallet!=null)e.wallet=Points(wallet);
    fresh.Add(e);}
   ct.ThrowIfCancellationRequested();
   economies=fresh;
   economyStatus=names.Count==0?"Aucune transaction reçue.":(names.Count>3?"3 premières monnaies sur "+names.Count+"   ·   ":"")+"30 derniers jours   ·   données quotidiennes Roblox en UTC";
   if(!economies.Any(x=>x.currency==economyPick))economyPick=economies.Count>0?economies[0].currency:null;
  }catch(Exception e){if(ct.IsCancellationRequested)return;economies.Clear();economyStatus=Explain(e);}}

 async Task LoadProgress(CancellationToken ct){
  try{
   var res=await FunnelCall<Op>("metrics",EventQuery("BPLevel","CustomEventCountUser","None",7,"IsNewUser"),ct);
   ct.ThrowIfCancellationRequested();
   var all=new Dictionary<int,double>();var fresh=new Dictionary<int,double>();
   foreach(var s in All(res)){
    double n=Total(s);int level;
    if(n<0||s.breakdowns==null||!Int32.TryParse(DimValue(s,"CustomField1",0),out level))continue;
    double before;all.TryGetValue(level,out before);all[level]=before+n;
    if(NewUser(DimValue(s,"IsNewUser",1))==true){fresh.TryGetValue(level,out before);fresh[level]=before+n;}}
   levelsAll=all.OrderBy(x=>x.Key).Select(x=>Tuple.Create(x.Key,x.Value)).ToList();
   levelsNew=fresh.OrderBy(x=>x.Key).Select(x=>Tuple.Create(x.Key,x.Value)).ToList();
   progressStatus=all.Count==0?"Aucun niveau reçu.":"7 derniers jours   ·   joueurs uniques par niveau";
  }catch(Exception e){if(ct.IsCancellationRequested)return;levelsAll.Clear();levelsNew.Clear();progressStatus=Explain(e);}}

 async Task LoadNewcomers(CancellationToken ct){
  try{
   var fresh=new List<PointData>();var back=new List<PointData>();
   foreach(var s in All(await FunnelCall<Op>("metrics",Ask("DailyActiveUsers","OneDay",30,new[]{"IsNewUser"}),ct))){
    if(s.breakdowns==null||s.breakdowns.Length==0)continue;
    var kind=NewUser(DimValue(s,"IsNewUser",0));if(kind==true)fresh=Points(s);else if(kind==false)back=Points(s);}
   double young=-1,old=-1;
   foreach(var s in All(await FunnelCall<Op>("metrics",Ask("AverageSessionLengthMinutes","None",7,new[]{"IsNewUser"}),ct))){
    if(s.breakdowns==null||s.breakdowns.Length==0)continue;
    var kind=NewUser(DimValue(s,"IsNewUser",0));if(kind==true)young=Total(s);else if(kind==false)old=Total(s);}
   // Ordre des tranches conservé tel que Roblox le renvoie.
   var buckets=All(await FunnelCall<Op>("metrics",Ask("TotalSessionsEndedInBucket","None",7,new[]{"SessionTimeBucket"}),ct))
    .Where(s=>s.breakdowns!=null&&s.breakdowns.Length>0&&Total(s)>=0).Select(s=>Tuple.Create(Label(s),Total(s))).ToList();
   ct.ThrowIfCancellationRequested();
   newDaily=fresh;returningDaily=back;newSession=young;oldSession=old;firstSessions=buckets;
   newcomerStatus=fresh.Count==0&&buckets.Count==0?"Pas encore de nouveaux joueurs mesurés.":"30 derniers jours   ·   « nouveau » au sens de Roblox : première visite du jeu";
  }catch(Exception e){if(ct.IsCancellationRequested)return;newDaily.Clear();returningDaily.Clear();firstSessions.Clear();newcomerStatus=Explain(e);}}

 // ---------- Calculs (testés sans interface) ----------

 static List<string> EconomyAdvice(Economy e){
  var tips=new List<string>();
  double earned=Sum(e.earned,7,0),spent=Sum(e.spent,7,0);
  if(earned<=0){tips.Add("Aucun gain mesuré sur 7 jours : vérifie que Pulse.Earn est appelé quand un joueur reçoit de la monnaie.");return tips;}
  double ratio=spent/earned;
  if(ratio<.5)tips.Add("Les joueurs ne dépensent que "+Num(ratio," %")+" de ce qu’ils gagnent : la monnaie s’accumule et perd de sa valeur. Ajoute des achats utiles ou réduis certains gains.");
  else if(ratio>1.1)tips.Add("Les joueurs dépensent plus qu’ils ne gagnent ("+Num(ratio," %")+") : ils vident leurs réserves. Si ça dure, ils risquent de se retrouver bloqués.");
  else tips.Add("Gains et dépenses sont proches ("+Num(ratio," %")+" de la monnaie gagnée est dépensée) : l’économie tourne.");
  var w=e.wallet;
  if(w.Count>=8){
   double now=w[w.Count-1].value.Value,before=w[w.Count-8].value.Value;
   if(before>0&&now/before>=1.3)tips.Add("Le solde moyen a pris "+Change(now,before)+" en 7 jours : les joueurs épargnent sans trouver quoi acheter.");
   else if(before>0&&now/before<=.7)tips.Add("Le solde moyen a perdu "+Change(now,before).TrimStart('-')+" en 7 jours : vérifie qu’un prix n’a pas trop augmenté.");}
  double sources=e.sources.Sum(x=>x.Item2),paid=e.sources.Where(x=>x.Item1=="IAP").Sum(x=>x.Item2);
  if(sources>0&&paid/sources>=.5)tips.Add(Num(paid/sources," %")+" de cette monnaie vient d’achats en Robux : la progression gratuite est peut-être trop lente.");
  double items=e.items.Sum(x=>x.Item2);
  if(e.items.Count>=3&&items>0&&e.items[0].Item2/items>=.5)tips.Add(e.items[0].Item1+" représente "+Num(e.items[0].Item2/items," %")+" des achats d’objets : les autres attirent peu ou coûtent trop cher.");
  return tips;}

 // Passage le plus faible d’un niveau au suivant (au moins 20 joueurs avant) : index du niveau non atteint, -1 sinon.
 static int Wall(List<Tuple<int,double>> levels){
  int wall=-1;double rate=.9;
  for(int i=1;i<levels.Count;i++){
   double a=levels[i-1].Item2;
   if(a<20||levels[i].Item1!=levels[i-1].Item1+1)continue;
   double r=levels[i].Item2/a;if(r<rate){rate=r;wall=i;}}
  return wall;}
 static double ReachLevel(List<Tuple<int,double>> levels,int level){
  if(levels.Count==0||levels[0].Item2<=0)return -1;
  var l=levels.FirstOrDefault(x=>x.Item1==level);return l==null?-1:l.Item2/levels[0].Item2;}

 List<string> NewcomerAdvice(){
  var tips=new List<string>();
  if(newSession>0&&oldSession>0&&newSession<oldSession*.5)tips.Add("Les nouveaux jouent "+Num(Math.Round(newSession,1))+" min par session, contre "+Num(Math.Round(oldSession,1))+" pour les habitués : le début du jeu retient mal. Travaille les cinq premières minutes.");
  double all=firstSessions.Sum(x=>x.Item2);
  if(all>0&&firstSessions[0].Item2/all>=.35)tips.Add(Num(firstSessions[0].Item2/all," %")+" des premières sessions s’arrêtent dans la tranche « "+firstSessions[0].Item1+" » : vérifie le chargement, le tutoriel et que l’objectif est clair dès l’arrivée.");
  double week=Sum(newDaily,7,0),before=Sum(newDaily,14,7);
  if(before>0&&week<before*.75)tips.Add("Moins de nouveaux joueurs que la semaine d’avant ("+Change(week,before)+") : regarde la miniature, l’icône et les sources de trafic (page Audience).");
  else if(before>0&&week>before*1.25)tips.Add("Plus de nouveaux joueurs que la semaine d’avant ("+Change(week,before)+") : c’est le moment de vérifier que le début du jeu les garde.");
  var d1=metrics[3].points.LastOrDefault();
  if(d1!=null&&d1.value<.08)tips.Add("Seulement "+Num(d1.value.Value," %")+" des nouveaux reviennent le lendemain : donne une raison de revenir (récompense quotidienne, objectif inachevé).");
  return tips;}

 IEnumerable<string> StatLines(){
  foreach(var e in economies){
   double earned=Sum(e.earned,7,0),spent=Sum(e.spent,7,0);
   yield return "Économie "+e.currency+" · 7 jours   ·   gagné "+Num(Math.Round(earned))+", dépensé "+Num(Math.Round(spent))+(earned>0?" ("+Num(spent/earned," %")+")":"");}
  var levels=levelsNew.Count>0?levelsNew:levelsAll;int wall=Wall(levels);
  if(levels.Count>0)yield return "Progression · 7 jours   ·   "+levels.Count+" niveaux mesurés"+(wall<0?", pas de mur net":", plus forte perte au passage niveau "+levels[wall-1].Item1+" → "+levels[wall].Item1+" ("+Num(levels[wall].Item2/levels[wall-1].Item2," %")+" passent)");
  foreach(var line in RobuxLines())yield return line;
  if(newDaily.Count>0)yield return "Nouveaux joueurs · 7 jours   ·   "+Num(Sum(newDaily,7,0))+(newSession>0?", session moyenne "+Num(Math.Round(newSession,1))+" min":"");}

 // ---------- Composants ----------

 static FrameworkElement Bar(double share,string color){
  share=Math.Max(0,Math.Min(1,share));
  var bar=new Grid{Height=6,Margin=new Thickness(0,6,0,0)};
  bar.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(Math.Max(.001,share),GridUnitType.Star)});
  bar.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(Math.Max(.001,1-share),GridUnitType.Star)});
  var track=new Border{Background=B(bg),CornerRadius=new CornerRadius(3)};Grid.SetColumnSpan(track,2);bar.Children.Add(track);
  bar.Children.Add(new Border{Background=B(color),CornerRadius=new CornerRadius(3)});
  return bar;}
 static FrameworkElement Shares(string title,IEnumerable<Tuple<string,double>> rows,string color,Func<string,string> name=null,bool sorted=true){
  var list=(sorted?rows.OrderByDescending(x=>x.Item2):rows).Take(8).ToList();
  var v=V(T(title,15,white,true));double all=list.Sum(x=>x.Item2);
  if(all<=0){v.Children.Add(Gap(10));v.Children.Add(T("Rien de mesuré sur 7 jours.",13,muted));return Box(v);}
  foreach(var r in list){
   v.Children.Add(Gap(12));
   v.Children.Add(Row(T(name==null?r.Item1:name(r.Item1),13,white),T(Num(Math.Round(r.Item2))+"   ·   "+Num(r.Item2/all," %"),13,muted)));
   v.Children.Add(Bar(r.Item2/all,color));}
  return Box(v);}
 static FrameworkElement Advice(string title,List<string> tips){
  var v=V(T(title,15,white,true));
  foreach(var t in tips){v.Children.Add(Gap(10));v.Children.Add(Bullet(accent,T(t,13,white)));}
  v.Children.Add(Gap(12));v.Children.Add(T("Repères indicatifs : chaque jeu a son rythme, compare surtout tes semaines entre elles.",12,muted));
  return Box(v);}
 // Puce suivie d’un texte qui revient à la ligne (un StackPanel horizontal l’empêcherait).
 static Grid Bullet(string color,TextBlock text){
  var g=new Grid();g.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});g.ColumnDefinitions.Add(new ColumnDefinition());
  var dot=new System.Windows.Shapes.Ellipse{Width=7,Height=7,Fill=B(color),Margin=new Thickness(2,7,10,0),VerticalAlignment=VerticalAlignment.Top};
  g.Children.Add(dot);text.VerticalAlignment=VerticalAlignment.Top;Grid.SetColumn(text,1);g.Children.Add(text);return g;}
 static FrameworkElement Empty(string title,string how){return Box(V(T(title,16,white,true),Gap(8),T(how,13,muted)));}
 static Border Fact(string caption,string value,UIElement extra=null){return Box(V(Caption(caption),Gap(8),extra==null?(UIElement)Big(value,24):Row(Big(value,24),extra)));}
 static Metric Trend(string code,string label,List<PointData> pts,string unit=""){var m=new Metric(code,label,unit);m.points.AddRange(pts);return m;}

 static FrameworkElement Columns(List<Tuple<int,double>> levels,int wall){
  var shown=levels.Take(60).ToList();double max=Math.Max(1,shown.Max(l=>l.Item2));
  var g=new Grid{Height=160};
  for(int i=0;i<shown.Count;i++){
   var l=shown[i];g.ColumnDefinitions.Add(new ColumnDefinition());
   var hit=new Border{Background=Brushes.Transparent,ToolTip="Niveau "+l.Item1+"   ·   "+Num(l.Item2)+" joueurs"};
   ToolTipService.SetInitialShowDelay(hit,0);
   hit.Child=new Border{Height=Math.Max(2,150*l.Item2/max),VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(1,0,1,0),CornerRadius=new CornerRadius(2,2,0,0),Background=B(i==wall?accent:blue)};
   Grid.SetColumn(hit,i);g.Children.Add(hit);}
  return V(g,Gap(6),Row(T("Niveau "+shown[0].Item1,11,muted),T("Niveau "+shown[shown.Count-1].Item1+(levels.Count>shown.Count?"   ·   "+(levels.Count-shown.Count)+" niveaux de plus":""),11,muted)));}

 // ---------- Pages ----------

 FrameworkElement EconomyView(){
  var v=V(T("Économie",22,white,true),Gap(6),T(economyStatus,13,muted),Gap());
  if(economies.Count==0){
   v.Children.Add(Empty("Aucune monnaie suivie pour l’instant",
    "Depuis un script serveur : Pulse.Earn(player, \"Coins\", 50, soldeApres) quand un joueur gagne, et Pulse.Spend(player, \"Coins\", 200, soldeApres, \"Shop\", \"EpeeFeu\") quand il dépense. Roblox publie les chiffres le lendemain."));
   return v;}
  var e=economies.FirstOrDefault(x=>x.currency==economyPick)??economies[0];
  if(economies.Count>1){
   var tabs=H();foreach(var x in economies){var k=x.currency;tabs.Children.Add(Tab(k,k==e.currency,()=>{economyPick=k;Draw();}));tabs.Children.Add(Gap(6));}
   v.Children.Add(tabs);v.Children.Add(Gap());}
  double earned=Sum(e.earned,7,0),spent=Sum(e.spent,7,0),earnedBefore=Sum(e.earned,14,7),spentBefore=Sum(e.spent,14,7);
  var wallet=e.wallet.LastOrDefault();var walletBefore=e.wallet.Count>=8?e.wallet[e.wallet.Count-8]:null;
  double ratio=earned>0?spent/earned:-1;
  var ratioPill=ratio<0?null:Pill(ratio<.5?"s’accumule":ratio>1.1?"se vide":"équilibré",ratio<.5||ratio>1.1?orange:green);
  if(ratioPill!=null)ratioPill.ToolTip="Part de la monnaie gagnée qui est dépensée sur 7 jours. Autour de 50 à 110 %, l’économie tourne.";
  v.Children.Add(Tiles(Compact()?2:4,
   Fact("Gagné · 7 j",Num(Math.Round(earned)),earnedBefore>0?Pill(Change(earned,earnedBefore),Tone(earned,earnedBefore)):null),
   Fact("Dépensé · 7 j",Num(Math.Round(spent)),spentBefore>0?Pill(Change(spent,spentBefore),Tone(spent,spentBefore)):null),
   Fact("Dépensé / gagné",ratio<0?"—":Num(ratio," %"),ratioPill),
   Fact("Solde moyen",wallet==null?"—":Num(Math.Round(wallet.value.Value)),walletBefore!=null&&walletBefore.value>0?Pill(Change(wallet.value.Value,walletBefore.value.Value),muted):null)));
  v.Children.Add(Gap());
  v.Children.Add(Advice("Équilibre de "+e.currency,EconomyAdvice(e)));v.Children.Add(Gap());
  v.Children.Add(Tiles(Compact()?1:2,Chart(Trend("Earned","Gagné par jour",e.earned),30),Chart(Trend("Spent","Dépensé par jour",e.spent),30)));v.Children.Add(Gap());
  v.Children.Add(Tiles(Compact()?1:2,Shares("D’où vient la monnaie · 7 j",e.sources,green,Kind),Shares("Où elle part · 7 j",e.sinks,orange,Kind)));v.Children.Add(Gap());
  v.Children.Add(Tiles(Compact()?1:2,Shares("Objets les plus achetés · 7 j",e.items,blue),Chart(Trend("Wallet","Solde moyen par joueur",e.wallet),30)));
  return v;}

 FrameworkElement ProgressView(){
  var v=V(T("Progression",22,white,true),Gap(6),T(progressStatus,13,muted),Gap());
  if(levelsAll.Count==0){
   v.Children.Add(Empty("Aucun niveau reçu pour l’instant",
    "Depuis un script serveur : Pulse.Level(player, niveau) à chaque montée de niveau (de 1 à 500). Seul le niveau le plus haut de la session est envoyé, les appels en double sont ignorés."));
   return v;}
  bool onlyNew=levelsNewOnly&&levelsNew.Count>0;var levels=onlyNew?levelsNew:levelsAll;
  if(levelsNew.Count>0){v.Children.Add(H(Tab("Nouveaux joueurs",onlyNew,()=>{levelsNewOnly=true;Draw();}),Gap(6),Tab("Tous les joueurs",!onlyNew,()=>{levelsNewOnly=false;Draw();})));v.Children.Add(Gap());}
  int wall=Wall(levels);double five=ReachLevel(levels,5),ten=ReachLevel(levels,10);
  v.Children.Add(Tiles(Compact()?2:4,
   Fact("Niveau "+levels[0].Item1+" · 7 j",Num(levels[0].Item2)+" joueurs"),
   Fact("Atteignent le niveau 5",five<0?"—":Num(five," %")),
   Fact("Atteignent le niveau 10",ten<0?"—":Num(ten," %")),
   Box(V(Caption("Mur de difficulté"),Gap(8),T(wall<0?"Aucun":"Niveau "+levels[wall-1].Item1+" → "+levels[wall].Item1,18,wall<0?muted:white,true),Gap(3),
    T(wall<0?"tous les passages gardent au moins 90 %":"seulement "+Num(levels[wall].Item2/levels[wall-1].Item2," %")+" passent",12,wall<0?muted:red)))));
  v.Children.Add(Gap());
  v.Children.Add(Box(V(T("Joueurs par niveau · 7 jours",15,white,true),Gap(6),
   T(onlyNew?"Joueurs comptés comme nouveaux par Roblox. Chaque barre compte les joueurs passés par ce niveau : la courbe se lit comme un entonnoir.":"Un joueur déjà avancé n’apparaît qu’à partir de son niveau actuel : cette vue n’est pas un entonnoir, préfère « Nouveaux joueurs » pour repérer un mur.",12,muted),Gap(16),
   Columns(levels,wall))));
  var passes=new List<Tuple<int,double>>();
  for(int i=1;i<levels.Count;i++){double a=levels[i-1].Item2;if(a>=20&&levels[i].Item1==levels[i-1].Item1+1)passes.Add(Tuple.Create(levels[i-1].Item1,levels[i].Item2/a));}
  var rows=passes.OrderBy(x=>x.Item2).Take(3).Select(x=>"Niveau "+x.Item1+" → "+(x.Item1+1)+"   ·   "+Num(x.Item2," %")+" passent");
  v.Children.Add(Gap());v.Children.Add(Listing("Passages les plus difficiles",rows,"Pas assez de joueurs par niveau pour comparer (20 minimum)."));
  if(wall>=0){v.Children.Add(Gap());v.Children.Add(Advice("Que faire au niveau "+levels[wall-1].Item1,new List<string>{
   "Rejoue ce niveau comme un nouveau joueur : l’objectif est-il clair, la difficulté monte-t-elle d’un coup ?",
   "Compare la récompense de ce niveau à celle des précédents : un palier sans récompense fait souvent décrocher.",
   "Ajoute un Pulse.Event au début et à la fin du niveau pour savoir si les joueurs abandonnent pendant ou juste après."}));}
  return v;}

 FrameworkElement NewcomersView(){
  var v=V(T("Nouveaux joueurs",22,white,true),Gap(6),T(newcomerStatus,13,muted),Gap());
  if(newDaily.Count==0&&firstSessions.Count==0){
   v.Children.Add(Empty("Rien à afficher pour l’instant","Ces chiffres viennent directement de Roblox, sans code à ajouter. Ils apparaissent dès que de nouveaux joueurs arrivent sur un jeu publié."));
   return v;}
  double week=Sum(newDaily,7,0),before=Sum(newDaily,14,7),back=Sum(returningDaily,7,0);
  var d1=metrics[3].points.LastOrDefault();
  var share=Fact("Part des actifs",week+back>0?Num(week/(week+back)," %"):"—");
  share.ToolTip="Joueurs à leur première visite / joueurs actifs, sur 7 jours.";
  var d1Tile=Fact("Reviennent le lendemain",d1==null?"—":Num(d1.value.Value," %"));
  d1Tile.ToolTip="Rétention J1 : part des nouveaux joueurs qui reviennent le lendemain de leur première visite.";
  v.Children.Add(Tiles(Compact()?2:4,
   Fact("Nouveaux · 7 j",Num(week),before>0?Pill(Change(week,before),Tone(week,before)):null),share,d1Tile,
   Box(V(Caption("Session des nouveaux"),Gap(8),Big(newSession<0?"—":Num(Math.Round(newSession,1))+" min",24),Gap(3),T(oldSession>0?"habitués : "+Num(Math.Round(oldSession,1))+" min":"",12,muted)))));
  v.Children.Add(Gap());
  var tips=NewcomerAdvice();
  if(tips.Count>0){v.Children.Add(Advice("À regarder",tips));v.Children.Add(Gap());}
  v.Children.Add(Tiles(Compact()?1:2,Chart(Trend("NewUsers","Nouveaux joueurs par jour",newDaily),30),
   Shares("Durée de la première session · 7 j",firstSessions,blue,null,false)));
  return v;}

 void DemoStats(){
  ClearStats();
  var rng=new Random(7);var end=DateTime.UtcNow.Date;
  Func<double,double,double,List<PointData>> days=(start,growth,noise)=>{
   var pts=new List<PointData>();
   for(int d=30;d>=1;d--)pts.Add(new PointData{time=end.AddDays(-d),value=Math.Round(start*Math.Pow(growth,30-d)*(1+noise*(rng.NextDouble()-.5)))});
   return pts;};
  var coins=new Economy{currency="Coins",earned=days(51000,1.004,.12),spent=days(21500,1.002,.16),wallet=days(1850,1.011,.03)};
  coins.sources.Add(Tuple.Create("Gameplay",228000.0));coins.sources.Add(Tuple.Create("TimedReward",66000.0));coins.sources.Add(Tuple.Create("IAP",43000.0));coins.sources.Add(Tuple.Create("Onboarding",29000.0));
  coins.sinks.Add(Tuple.Create("Shop",109000.0));coins.sinks.Add(Tuple.Create("Gameplay",31000.0));coins.sinks.Add(Tuple.Create("ContextualPurchase",14000.0));
  coins.items.Add(Tuple.Create("EpeeFeu",48000.0));coins.items.Add(Tuple.Create("OeufDragon",31000.0));coins.items.Add(Tuple.Create("Potion",19000.0));coins.items.Add(Tuple.Create("CapeRouge",11000.0));
  var gems=new Economy{currency="Gems",earned=days(940,1,.2),spent=days(860,1,.25),wallet=days(42,1,.05)};
  gems.sources.Add(Tuple.Create("IAP",4700.0));gems.sources.Add(Tuple.Create("TimedReward",1500.0));gems.sources.Add(Tuple.Create("Gameplay",400.0));
  gems.sinks.Add(Tuple.Create("Shop",5300.0));gems.sinks.Add(Tuple.Create("ContextualPurchase",700.0));
  gems.items.Add(Tuple.Create("PasseVIP",2600.0));gems.items.Add(Tuple.Create("OeufDragon",1900.0));gems.items.Add(Tuple.Create("Boost x2",800.0));
  economies.Add(coins);economies.Add(gems);economyPick="Coins";
  economyStatus="Exemple fictif   ·   30 derniers jours";
  double fresh=1400,all=3300;
  for(int level=1;level<=28;level++){
   levelsNew.Add(Tuple.Create(level,Math.Round(fresh)));levelsAll.Add(Tuple.Create(level,Math.Round(all)));
   double keep=level==8?.54:level<4?.93:.9-level*.004;
   fresh*=keep;all=all*(level==8?.7:.95)+60;}
  progressStatus="Exemple fictif   ·   7 derniers jours";
  foreach(var p in Dau.points.Where(p=>p.time>=end.AddDays(-30)&&p.time<end)){
   double share=.16+.03*Math.Sin(p.time.DayOfYear*.7);
   newDaily.Add(new PointData{time=p.time,value=Math.Round(p.value.Value*share)});returningDaily.Add(new PointData{time=p.time,value=Math.Round(p.value.Value*(1-share))});}
  newSession=6.4;oldSession=17.8;
  firstSessions.Add(Tuple.Create("Moins d’1 min",1630.0));firstSessions.Add(Tuple.Create("1 à 5 min",1210.0));firstSessions.Add(Tuple.Create("5 à 15 min",840.0));
  firstSessions.Add(Tuple.Create("15 à 30 min",390.0));firstSessions.Add(Tuple.Create("Plus de 30 min",260.0));
  newcomerStatus="Exemple fictif   ·   30 derniers jours";}
}
