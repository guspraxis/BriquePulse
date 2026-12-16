using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
public partial class Pulse {

 // Robux : revenus par source et par type de solde (DailyRevenue), Robux dépensés heure par heure
 // (ItemMonetizationRevenue, « temps réel » selon Roblox) et valeur estimée au taux DevEx.

 // Taux DevEx publiés par Roblox (documentation Developer Exchange, en vigueur depuis le 5 septembre 2025).
 const double DevExRate=.0038,DevExUs18=.0054,DevExOld=.0035,DevExMinimum=30000;

 List<Tuple<string,List<PointData>>> robuxSources=new List<Tuple<string,List<PointData>>>();
 List<Tuple<string,double>> robuxBalance=new List<Tuple<string,double>>(),robuxProducts=new List<Tuple<string,double>>();
 List<PointData> robuxHourly=new List<PointData>();
 string robuxStatus=StatsWaiting,realtimeStatus="";
 DateTime realtimeAt;
 static double eurPerUsd=-1;static DateTime eurDay;

 void ClearRobux(){robuxSources.Clear();robuxBalance.Clear();robuxProducts.Clear();robuxHourly.Clear();robuxStatus=StatsWaiting;realtimeStatus="";realtimeAt=DateTime.MinValue;}

 // Noms lisibles des sources de revenus, quel que soit le libellé exact renvoyé par Roblox.
 static string RobuxLabel(string raw){
  var v=(raw??"").ToLowerInvariant().Replace(" ","").Replace("_","");
  if(v=="")return "Autre";
  if(v.Contains("reward")||v.Contains("engagement"))return "Creator Rewards";
  if(v.Contains("premium"))return "Paiements Premium";
  if(v.Contains("pass"))return "Passes";
  if(v.Contains("subscription"))return "Abonnements";
  if(v.Contains("privateserver")||v.Contains("vipserver"))return "Serveurs privés";
  if(v.Contains("commission")||v.Contains("affiliate"))return "Commissions";
  if(v.Contains("avatar")||v.Contains("ugc")||v.Contains("asset")||v.Contains("collectible"))return "Objets avatar";
  if(v.Contains("product"))return "Produits développeur";
  if(v=="ad"||v=="ads"||v.Contains("advert")||v.Contains("rewardedvideo"))return "Publicités";
  if(v.Contains("pending"))return "En attente";
  if(v.Contains("available")||v.Contains("earned")||v.Contains("cleared"))return "Disponible";
  return raw;}

 static string Dollars(double usd){return (usd>=100?Math.Round(usd):Math.Round(usd,2)).ToString(usd>=100?"#,##0":"#,##0.00",fr)+" $";}
 static string Euros(double eur){return (eur>=100?Math.Round(eur):Math.Round(eur,2)).ToString(eur>=100?"#,##0":"#,##0.00",fr)+" €";}

 async Task LoadRobux(CancellationToken ct){
  try{
   var sources=new List<Tuple<string,List<PointData>>>();
   foreach(var s in All(await FunnelCall<Op>("metrics",Ask("DailyRevenue","OneDay",30,new[]{"RevenueSource"}),ct))){
    if(s.breakdowns==null||s.breakdowns.Length==0)continue;
    var pts=Points(s);if(pts.Count>0)sources.Add(Tuple.Create(DimValue(s,"RevenueSource",0),pts));}
   var balance=new List<Tuple<string,double>>();
   foreach(var s in All(await FunnelCall<Op>("metrics",Ask("DailyRevenue","None",30,new[]{"BalanceType"}),ct))){
    double n=Total(s);if(n>=0&&s.breakdowns!=null&&s.breakdowns.Length>0)balance.Add(Tuple.Create(DimValue(s,"BalanceType",0),n));}
   ct.ThrowIfCancellationRequested();
   robuxSources=sources;robuxBalance=balance;
   robuxStatus=sources.Count==0?"Aucun revenu détaillé sur 30 jours.":"30 derniers jours   ·   Robux gagnés selon Roblox, jours UTC";
  }catch(Exception e){if(ct.IsCancellationRequested)return;robuxSources.Clear();robuxBalance.Clear();robuxStatus=Explain(e);}
  await LoadEuro(ct);}

 // « Temps réel » : Robux dépensés par les joueurs, par heure, sur les 24 dernières heures.
 async Task LoadRealtime(CancellationToken ct){
  var now=DateTime.UtcNow;var end=now.Date.AddHours(now.Hour);var start=end.AddHours(-24);
  Func<string,string[],Dictionary<string,object>> ask=(granularity,breakdown)=>{
   var q=new Dictionary<string,object>{{"metric","ItemMonetizationRevenue"},{"granularity",granularity},{"startTime",Stamp(start)},{"endTime",Stamp(end)}};
   if(breakdown!=null)q["breakdown"]=breakdown;return q;};
  try{
   var hours=new Dictionary<DateTime,double>();
   foreach(var s in All(await FunnelCall<Op>("metrics",ask("OneHour",null),ct)))
    foreach(var p in (s.dataPoints??new PointData[0]).Where(x=>x.value.HasValue)){var t=p.time.ToUniversalTime();double n;hours.TryGetValue(t,out n);hours[t]=n+Math.Round(p.value.Value);}
   var products=new List<Tuple<string,double>>();
   foreach(var s in All(await FunnelCall<Op>("metrics",ask("None",new[]{"ProductType"}),ct))){
    double n=Total(s);if(n>0&&s.breakdowns!=null&&s.breakdowns.Length>0)products.Add(Tuple.Create(DimValue(s,"ProductType",0),n));}
   ct.ThrowIfCancellationRequested();
   robuxHourly=hours.OrderBy(x=>x.Key).Select(x=>new PointData{time=x.Key,value=x.Value}).ToList();robuxProducts=products;
   realtimeAt=DateTime.UtcNow;realtimeStatus="24 dernières heures complètes   ·   vérifié à "+realtimeAt.ToLocalTime().ToString("HH:mm")+", puis toutes les 5 minutes";
  }catch(Exception e){if(ct.IsCancellationRequested)return;realtimeAt=DateTime.UtcNow;realtimeStatus=Explain(e);}}

 // Cours de référence de la Banque centrale européenne, une fois par jour, pour afficher l’équivalent en euros.
 async Task LoadEuro(CancellationToken ct){
  #if TEST
  if(fake!=null)return;
  #endif
  if(eurPerUsd>0&&eurDay==DateTime.UtcNow.Date)return;
  try{
   var xml=await http.GetStringAsync("https://www.ecb.europa.eu/stats/eurofxref/eurofxref-daily.xml");
   var m=Regex.Match(xml,"currency='USD'\\s+rate='([0-9.]+)'");
   double usd;
   if(m.Success&&Double.TryParse(m.Groups[1].Value,NumberStyles.Float,CultureInfo.InvariantCulture,out usd)&&usd>0){eurPerUsd=1/usd;eurDay=DateTime.UtcNow.Date;}
  }catch{}}

 double RobuxWeek(){return Math.Round(Sum(metrics[6].points,7,0));}

 IEnumerable<string> RobuxLines(){
  var rev=metrics[6].points;if(rev.Count==0)yield break;
  double week=RobuxWeek();
  yield return "Robux · 7 jours   ·   "+Num(week)+" gagnés, environ "+Dollars(week*DevExRate)+" au taux DevEx standard";
  if(robuxHourly.Count>0)yield return "Robux · 24 heures   ·   "+Num(robuxHourly.Sum(p=>p.value.Value))+" dépensés par les joueurs";}

 FrameworkElement RobuxView(){
  var v=V(T("Robux",22,white,true),Gap(6),T(robuxStatus,13,muted),Gap());
  var rev=metrics[6].points;
  if(rev.Count==0&&robuxHourly.Count==0&&robuxSources.Count==0){
   v.Children.Add(Empty("Aucun revenu pour l’instant","Les Robux apparaissent ici dès qu’un joueur achète un passe, un produit développeur ou un abonnement dans ton jeu. Aucun code à ajouter."));
   return v;}
  double week=Math.Round(Sum(rev,7,0)),before=Math.Round(Sum(rev,14,7)),dau=Sum(Dau.points,7,0),day=robuxHourly.Sum(p=>p.value.Value);
  var live=Pill("temps réel",green);live.ToolTip="Robux dépensés par les joueurs sur les 24 dernières heures, heure par heure.";
  var dollars=Box(V(Caption("Valeur DevEx · 7 j"),Gap(8),Big(Dollars(week*DevExRate),24),Gap(3),T(eurPerUsd>0?"≈ "+Euros(week*DevExRate*eurPerUsd)+"   ·   taux 0,0038 $":"au taux standard de 0,0038 $",12,muted)));
  dollars.ToolTip="Estimation si ces Robux étaient échangés via DevEx au taux standard. Ce n’est pas un montant garanti : conditions, délais et impôts s’appliquent.";
  v.Children.Add(Tiles(Compact()?2:4,
   Fact("Robux gagnés · 7 j",Num(week),before>0?Pill(Change(week,before),Tone(week,before)):null),
   dollars,
   Fact("Dépensés · 24 h",robuxHourly.Count==0?"—":Num(day),live),
   Fact("Par joueur actif · 7 j",dau>0?(week/dau).ToString("0.00",fr)+" R$":"—")));
  v.Children.Add(Gap());

  // Temps réel.
  if(robuxHourly.Count>0||realtimeStatus!=""){
   var hourly=Trend("RealtimeRobux","Robux dépensés par heure",robuxHourly);hourly.hourly=true;
   var left=V(Chart(hourly));
   v.Children.Add(T("Temps réel   ·   "+realtimeStatus,13,muted));v.Children.Add(Gap(8));
   v.Children.Add(Tiles(Compact()?1:2,left,Shares("Par type d’achat · 24 h",robuxProducts,accent,RobuxLabel)));
   v.Children.Add(Gap(6));v.Children.Add(T("Montant payé par les joueurs. Ta part est plus faible : Roblox garde en général 30 % sur les passes et produits.",12,muted));
   v.Children.Add(Gap());}

  // Sources.
  var totals=robuxSources.Select(s=>Tuple.Create(s.Item1,s.Item2.Sum(p=>p.value.Value))).Where(s=>s.Item2>0).ToList();
  var byName=totals.ToDictionary(x=>x.Item1,x=>x.Item2);
  Func<string,string> withValue=raw=>{double n;return RobuxLabel(raw)+(byName.TryGetValue(raw,out n)?"   ·   ≈ "+Dollars(n*DevExRate):"");};
  var sourceBox=Shares("D’où viennent tes Robux · 30 j",totals,green,withValue);
  if(robuxBalance.Count>0)v.Children.Add(Tiles(Compact()?1:2,sourceBox,Shares("Solde · 30 j",robuxBalance,blue,RobuxLabel)));
  else v.Children.Add(sourceBox);
  v.Children.Add(Gap());

  // Projection et repères DevEx.
  double perDay=week/7,month=perDay*30;
  var tips=new List<string>{
   "À ce rythme (moyenne des 7 derniers jours) : environ "+Num(Math.Round(month))+" Robux par mois, soit "+Dollars(month*DevExRate)+(eurPerUsd>0?" (≈ "+Euros(month*DevExRate*eurPerUsd)+")":"")+" au taux standard.",
   month>0?"Retrait DevEx possible à partir de "+Num(DevExMinimum)+" Robux gagnés : "+(month>=DevExMinimum?"atteint en moins d’un mois à ce rythme.":"environ "+Math.Ceiling(DevExMinimum/Math.Max(1,perDay))+" jours à ce rythme."):"Retrait DevEx possible à partir de "+Num(DevExMinimum)+" Robux gagnés.",
   "Taux majoré de 0,0054 $ pour certains achats (produits, passes, abonnements, serveurs privés) faits par des joueurs américains vérifiés de 18 ans et plus : jusqu’à "+Dollars(month*DevExUs18)+" par mois si tous tes Robux en relevaient.",
   "Les Robux gagnés avant le 5 septembre 2025 s’échangent à l’ancien taux de 0,0035 $. Les Creator Rewards sont versés en Robux gagnés avec 60 jours de blocage."};
  v.Children.Add(Advice("Ce que valent tes Robux",tips));
  v.Children.Add(Gap(6));v.Children.Add(T("Estimations : conditions DevEx, délais et impôts s’appliquent. Taux publiés par Roblox, à vérifier sur la page Developer Exchange avant un retrait.",12,muted));
  return v;}

 void DemoRobux(){
  ClearRobux();
  var rng=new Random(5);
  var shares=new[]{Tuple.Create("DeveloperProduct",.46),Tuple.Create("GamePass",.31),Tuple.Create("CreatorRewards",.12),Tuple.Create("Subscription",.08),Tuple.Create("Commission",.03)};
  foreach(var s in shares)robuxSources.Add(Tuple.Create(s.Item1,metrics[6].points.Where(p=>p.time>=DateTime.UtcNow.Date.AddDays(-30)).Select(p=>new PointData{time=p.time,value=Math.Round(p.value.Value*s.Item2)}).ToList()));
  double month=robuxSources.Sum(s=>s.Item2.Sum(p=>p.value.Value));
  robuxBalance.Add(Tuple.Create("Available",Math.Round(month*.83)));robuxBalance.Add(Tuple.Create("Pending",Math.Round(month*.17)));
  var now=DateTime.UtcNow;var hour=now.Date.AddHours(now.Hour);
  for(int h=24;h>=1;h--){var t=hour.AddHours(-h);double local=(t.Hour+1)%24;robuxHourly.Add(new PointData{time=t,value=Math.Round(520+430*Math.Sin((local-9)/24*2*Math.PI)+rng.Next(120))});}
  double day=robuxHourly.Sum(p=>p.value.Value);
  robuxProducts.Add(Tuple.Create("DeveloperProduct",Math.Round(day*.55)));robuxProducts.Add(Tuple.Create("GamePass",Math.Round(day*.33)));robuxProducts.Add(Tuple.Create("Subscription",Math.Round(day*.12)));
  robuxStatus="Exemple fictif   ·   30 derniers jours";realtimeAt=DateTime.UtcNow;realtimeStatus="exemple fictif";}
}
