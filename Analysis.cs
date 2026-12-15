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

 class BenchReply{public BenchValues result{get;set;}}
 class BenchValues{public BenchRow[] values{get;set;}}
 class BenchRow{public Dim[] breakdownValue{get;set;}public PointData[] dataPoints{get;set;}}
 Dictionary<string,Dictionary<string,double>> custom=new Dictionary<string,Dictionary<string,double>>();
 List<string> benchmarks=new List<string>();
 Metric versions=new Metric("ClientFpsAvg","Versions"," FPS","PlaceVersion");
 Metric devices=new Metric("ClientFpsAvg","Appareils"," FPS","OperatingSystem");
 Metric crashes=new Metric("ClientCrashCount","Crashs par système","","OperatingSystem");
 string note="";
 DateTime change=DateTime.UtcNow.Date.AddDays(-8);
 string[] signals={"BPZone","BPExit","BPError","BPExposure","BPSuccess","BPEvent","BPBuild","BPOffer","BPPurchase"};
 static bool UniqueUsers(string code){return code=="BPExposure"||code=="BPSuccess"||code=="BPOffer"||code=="BPPurchase";}
 void ClearDetails(){
 custom.Clear();benchmarks.Clear();memory.Clear();errorTrends.Clear();errorAlerted.Clear();note="";avatar=null;lastAlert="";
 foreach(var m in new[]{versions,devices,crashes}){m.groups.Clear();m.points.Clear();m.err=null;}
 change=DateTime.UtcNow.Date.AddDays(-8);}
 void DemoDetails(){
 foreach(var code in signals)custom[code]=new Dictionary<string,double>();
 for(int x=0;x<8;x++)for(int y=0;y<8;y++){
 custom["BPZone"][x+"_"+y]=Math.Round(850*Math.Exp(-.12*((x-3)*(x-3)+(y-4)*(y-4))));
 custom["BPExit"][x+"_"+y]=Math.Round(100*Math.Exp(-.22*((x-6)*(x-6)+(y-2)*(y-2))));}
 custom["BPError"]["TutorialTimeout"]=18;errorTrends.Clear();errorTrends.Add("TutorialTimeout   ·   14 hier contre 1 par jour en moyenne avant   ·   exemple");custom["BPEvent"]["FirstMission"]=842;custom["BPBuild"]["42"]=1240;
 custom["BPExposure"]["A"]=1160;custom["BPExposure"]["B"]=1200;
 custom["BPSuccess"]["A"]=420;custom["BPSuccess"]["B"]=516;
 custom["BPOffer"]["StarterPack"]=2140;custom["BPPurchase"]["StarterPack"]=96;custom["BPOffer"]["VIP"]=860;custom["BPPurchase"]["VIP"]=21;custom["BPOffer"]["Boost2x"]=1530;
 benchmarks.Add("J1   ·   médiane 15 %   ·   90e percentile 27 %   ·   exemple");
 foreach(var m in new[]{versions,devices,crashes})for(int i=0;i<2;i++){
 var p=new PointData{value=m==crashes?18-10*i:47+10*i,time=DateTime.UtcNow.Date.AddDays(-1)};
 m.groups.Add(new Series{breakdowns=new[]{new Dim{value=m==versions?(41+i).ToString():i==0?"Android":"Windows"}},dataPoints=new[]{p}});}
 metrics[2].points.Last().value*=.68;}
 async Task Details(CancellationToken ct){
 Notify();
 foreach(var m in new[]{versions,devices,crashes}){
 try{await Load(m,ct);}catch{if(ct.IsCancellationRequested)return;m.err="Série indisponible.";}}
 benchmarks.Clear();
 foreach(var m in metrics.Skip(3).Take(3)){
 try{
 var end=DateTime.UtcNow.Date;
 var b=await Fetch<BenchReply>("https://apis.roblox.com/analytics-benchmark/v1/universes/"+id+"/benchmarks",key,ct,Json().Serialize(new{metric=m.code,startTime=Stamp(end.AddDays(-45)),endTime=Stamp(end)}));
 ct.ThrowIfCancellationRequested();
 foreach(var row in b.result.values){
 var pairs=from p in row.dataPoints where p.value.HasValue join q in m.points on p.time.ToUniversalTime().Date equals q.time.Date where q.time<end.AddDays(-Lag(m)) orderby q.time descending select new{p,q};
 var pair=pairs.FirstOrDefault();if(pair==null)continue;
 benchmarks.Add(m.label+"   ·   "+Day(pair.q)+"   ·   jeu "+Format(pair.q,m)+"   /   P"+row.breakdownValue.First().value+"   "+Format(pair.p,m));}
 }catch{if(ct.IsCancellationRequested)return;}}
 custom.Clear();
 foreach(var code in signals){
 try{
 var end=DateTime.UtcNow.Date;
 var res=await FunnelCall<Op>("metrics",new{metric=UniqueUsers(code)?"CustomEventCountUser":"CustomEventCount",granularity="None",breakdown=new[]{"CustomField1"},filter=new[]{new{dimension="CustomEventName",values=new[]{code},operation="In"}},startTime=Stamp(end.AddDays(-7)),endTime=Stamp(end)},ct);
 ct.ThrowIfCancellationRequested();
 var map=new Dictionary<string,double>();
 foreach(var s in res.response.values){
 var p=s.dataPoints.FirstOrDefault(x=>x.value.HasValue&&x.status!="NotStatisticallySignificant");
 if(p!=null)map[s.breakdowns.First().value]=p.value.Value;}
 custom[code]=map;
 }catch{if(ct.IsCancellationRequested)return;}}
 }
 IEnumerable<string> BeforeAfter(){
 foreach(var m in metrics.Take(12)){
 if(m.err!=null)continue;
 var before=m.points.Where(p=>p.time>=change.AddDays(-7)&&p.time<change).ToList();
 var after=m.points.Where(p=>p.time>change&&p.time<=change.AddDays(7)&&p.time<DateTime.UtcNow.Date.AddDays(-Lag(m))).ToList();
 if(before.Count!=7||after.Count!=7)continue;
 var a=before.Average(p=>p.value.Value);var b=after.Average(p=>p.value.Value);
 yield return m.label+"    "+Num(a,m.unit)+"    →    "+Num(b,m.unit)+(a>0?"      "+(b>a?"+":"")+Num(b/a-1," %"):"");}}
 IEnumerable<string> Breakdowns(Metric m){
 if(m.err!=null)yield break;
 foreach(var s in m.groups.Where(s=>s.dataPoints.Length>0).OrderByDescending(s=>s.dataPoints.Last().time).Take(12)){
 var p=s.dataPoints.Last();yield return Label(s)+"   ·   "+Format(p,m)+"   ·   "+Day(p);}}
 IEnumerable<string> Lines(string code){
 if(custom.ContainsKey(code))foreach(var pair in custom[code].OrderByDescending(p=>p.Value).Take(12))yield return pair.Key+"   ·   "+Num(pair.Value);}
 string InsightText(){
 var s=new StringBuilder("Écarts et priorités\n");
 foreach(var a in Alerts())s.AppendLine(a);
 if(note!="")s.AppendLine("Notes de version du créateur : "+note);
 s.AppendLine("Moyennes 7 jours avant et après le "+Day(new PointData{time=change})+" (date choisie)");foreach(var line in BeforeAfter())s.AppendLine(line);
 foreach(var m in new[]{versions,devices,crashes})s.AppendLine(m.label+" "+String.Join(", ",Breakdowns(m)));
 foreach(var line in benchmarks)s.AppendLine(line);
 foreach(var signal in signals)s.AppendLine(signal+" (7 jours) "+String.Join(", ",Lines(signal)));
 return s.ToString();}
 static FrameworkElement Listing(string title,IEnumerable<string> rows,string empty="Aucune mesure disponible."){
 var v=V(T(title,16,white,true));int count=0;
 foreach(var s in rows){v.Children.Add(Gap(10));v.Children.Add(T(s,14,count++==0?blue:white));}
 if(count==0){v.Children.Add(Gap());v.Children.Add(T(empty,13,muted));}return Box(v);}
 FrameworkElement Map(string code,string title){
 if(!custom.ContainsKey(code)||custom[code].Count==0)return Listing(title,new string[0],"En attente des événements "+code+" du plugin.");
 var data=custom[code];double max=Math.Max(1,data.Values.Max());var grid=new Grid();
 for(int i=0;i<8;i++){grid.RowDefinitions.Add(new RowDefinition());grid.ColumnDefinitions.Add(new ColumnDefinition());}
 for(int z=0;z<8;z++)for(int x=0;x<8;x++){
 double n;bool found=data.TryGetValue(x+"_"+z,out n);
 var c=code=="BPExit"?Color.FromRgb(255,123,83):Color.FromRgb(70,152,255);
 var cell=new Border{Margin=new Thickness(2),Height=36,CornerRadius=new CornerRadius(5),Background=found?new SolidColorBrush(c){Opacity=.12+.88*Math.Sqrt(n/max)}:B(bg),ToolTip=CellTip(x,z)};
 Grid.SetRow(cell,z);Grid.SetColumn(cell,x);grid.Children.Add(cell);}
 return Box(V(T(title,17,white,true),Gap(),grid,Gap(),T("Maximum   "+Num(max)+"    ·    survole une case",12,muted)));}
 // Conversion par produit : joueurs uniques ayant acheté / joueurs uniques ayant vu l’offre, sur 7 jours.
 IEnumerable<string> Offers(){
 if(!custom.ContainsKey("BPOffer"))yield break;
 Dictionary<string,double> bought;custom.TryGetValue("BPPurchase",out bought);
 foreach(var pair in custom["BPOffer"].Where(p=>p.Value>0).OrderByDescending(p=>p.Value).Take(12)){
 double n=0;if(bought!=null)bought.TryGetValue(pair.Key,out n);
 yield return pair.Key+"     "+Num(n)+" acheteurs / "+Num(pair.Value)+" joueurs exposés     "+Num(n/pair.Value," %");}}
 FrameworkElement OfferPanel(){
 return V(Listing("Offres en jeu   ·   conversion sur 7 jours UTC",Offers(),"Aucune offre mesurée. Appelle Pulse.Offer quand le joueur voit une offre, puis Pulse.Purchase après un achat validé."),Gap(6),
 T("Joueurs uniques sur la période. Une offre vue mais jamais achetée apparaît à 0 %. Les petits effectifs varient beaucoup d’une semaine à l’autre.",12,muted));}
 IEnumerable<string> Trial(){
 if(!custom.ContainsKey("BPExposure")||!custom.ContainsKey("BPSuccess"))yield break;
 foreach(string arm in new[]{"A","B"}){
 double count,success;
 if(custom["BPExposure"].TryGetValue(arm,out count)&&count>0&&custom["BPSuccess"].TryGetValue(arm,out success))
 yield return "Variante "+arm+"     "+Num(success)+" / "+Num(count)+"     "+Num(success/count," %");}}
 FrameworkElement Explore(){
 var v=V();Action<UIElement> add=e=>{v.Children.Add(e);v.Children.Add(Gap());};
 if(page==7){
 add(T("Carte des zones   /   7 jours UTC",21,white,true));add(T("Grille X/Z de 8 × 8 cases. Taille et centre réglés dans le plugin (64 studs par case et origine par défaut). Survole une case pour son détail. Un relevé par minute. Les départs utilisent la dernière position connue. Les cases sombres sont sans mesure.",13,muted));
 add(Tiles(Compact()?1:2,Map("BPZone","Fréquentation"),Map("BPExit","Départs")));
 add(Listing("Zones où les joueurs quittent le plus le jeu",ZoneRisks(),"Il faut des relevés de présence et de départ."));
 add(Listing("Événements personnalisés",Lines("BPEvent")));}
 if(page==8){
 var picker=new DatePicker{SelectedDate=change,DisplayDateEnd=DateTime.UtcNow.Date.AddDays(-1),Width=160,Padding=new Thickness(5)};
 picker.SelectedDateChanged+=delegate{if(picker.SelectedDate.HasValue){change=DateTime.SpecifyKind(picker.SelectedDate.Value,DateTimeKind.Utc);note="";Draw();}};
 add(Row(T("Date de mise à jour",20,white,true),picker));
 add(T("Moyennes des 7 jours complets avant et après la date choisie, jour de sortie exclu. Seules les séries complètes sont comparées.",13,muted));
 var edits=Field(note);edits.MaxLength=450;
 var save=Btn("Associer à l’analyse",()=>{note=edits.Text.Trim();Draw();});
 add(V(T("Modifications du jeu à expliquer à Codex   ·   sans code privé ni secret",13,muted),Gap(6),Row(edits,save)));
 var releases=V();
 foreach(var row in versions.groups.Where(x=>x.dataPoints.Length>0).OrderByDescending(x=>x.dataPoints.First().time).Take(5)){
 var first=row.dataPoints.First().time;var name=Label(row);
 releases.Children.Add(Btn("Version "+name+"   ·   première observation "+first.ToString("dd MMM")+"   →",()=>{change=first;note="";Draw();}));
 releases.Children.Add(Gap(4));}
 add(releases);
 add(Listing("Avant   →   Après",BeforeAfter(),"Choisis une date disposant de sept jours complets de chaque côté."));
 add(Tiles(Compact()?1:2,Listing("FPS par version publiée",Breakdowns(versions)),Listing("Versions vues par le plugin",Lines("BPBuild"))));}
 if(page==9){
 add(T("Expérience A/B   /   7 jours UTC",21,white,true));
 add(Listing("Objectif atteint / joueurs exposés",Trial(),"Aucune variante mesurée. Configure PulseVariant et les points d’exposition et de réussite du plugin."));
 var verdict=TrialVerdict();if(verdict!=null)add(Box(V(T("Conclusion",16,white,true),Gap(8),T(verdict,15,verdict.StartsWith("Écart")?green:orange,true))));
 add(T("Ces ratios descriptifs utilisent des joueurs uniques sur la période. Vérifie la répartition et la significativité dans Roblox avant de choisir une variante.",14,muted));
 add(Btn("Ouvrir le Creator Dashboard   ↗",()=>Link("https://create.roblox.com/dashboard/creations")));
 add(Listing("Références Roblox  ·  P50 médiane, P90 90e percentile",benchmarks));}
 if(page==10){
 add(AlertPanel());add(Tiles(Compact()?1:2,Listing("FPS par système",Breakdowns(devices)),Listing("Crashs par système",Breakdowns(crashes))));
 add(Listing("Hausses brutales d’erreurs   ·   dernier jour publié",errorTrends,"Aucune hausse : chaque code reste sous le double de sa moyenne."));
 add(Listing("Erreurs signalées par le jeu   ·   7 jours",Lines("BPError"),"Aucun code d’erreur reçu via le plugin."));}
 return v;}

}
