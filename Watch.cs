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

 class Goal{public int metric;public double target;public bool lower;}
 class Milestone{public string label;public string date;public string note;public bool inferred;}
 class Desk{
 public List<Goal> goals=new List<Goal>();
 public List<Milestone> builds=new List<Milestone>();
 public Dictionary<string,double> history=new Dictionary<string,double>();
 public Dictionary<string,string> reports=new Dictionary<string,string>();
 public List<string> actions=new List<string>();
 public List<string> completed=new List<string>();
 public List<Layout> boards=new List<Layout>();
 public List<string> reached=new List<string>();
 public Dictionary<string,double> hourly=new Dictionary<string,double>();
 public Dictionary<string,int> hourlyN=new Dictionary<string,int>();
 public List<string> eventFunnels=new List<string>();
 public int lastPage,lastDays=7;
 public bool hideStart;
 public int board;
}
 Desk desk;
 string space,storageProblem="";
 bool autoAgent,thinking;
 string agentState="";
 DateTime nextAgent;
 CancellationTokenSource generation;
 bool PrivateGame(){return demo||key!="";}
 void ResetDesk(){
 StopSharing();if(generation!=null)generation.Cancel();autoAgent=thinking=false;agentState="";nextAgent=DateTime.MinValue;
 space=null;desk=null;storageProblem="";servers.Clear();pulses.Clear();hourLines.Clear();serverStatus="Recherche des serveurs…";serverAt=DateTime.MinValue;}
 void Enter(){
 if(desk!=null)return;
 space="desk3/"+(demo?"demo":(key==""?"public/":"private/")+id);
 try{desk=Vault.Get<Desk>(space);}catch{storageProblem="Historique illisible. Session en mémoire seulement.";}
 if(desk==null){
 desk=new Desk();
 if(demo){desk.goals.Add(new Goal{metric=12,target=500});desk.goals.Add(new Goal{metric=3,target=25});
 desk.actions.Add("Tester un tutoriel plus court et suivre la rétention J1.");
 desk.builds.Add(new Milestone{date=DateKey(change),label="Version 42",note="Tutoriel simplifié · exemple"});DemoPeaks();}}
 if(desk.boards.Count==0)desk.boards.Add(DefaultBoard());
 RestorePage();
 if(demo&&pulses.Count==0){
 hourLines.Add("Exemple • 635 entrées, 421 départs en zone, 152 événements");
 pulses.AddRange(live.points.Select(p=>new Tick{stamp=p.time,value=p.value.Value}));
 servers.AddRange(Enumerable.Range(1,10).Select(i=>new Instance{playing=40-i,maxPlayers=40,fps=60-i*.8,ping=30+i*6}));
 serverStatus="Échantillon fictif";serverAt=DateTime.UtcNow;Archive();}}
 void StoreDesk(){
 if(desk==null||storageProblem!="")return;
 try{Vault.Put(space,desk);}catch{storageProblem="Écriture locale indisponible. Session en mémoire seulement.";}}
 static string DateKey(DateTime dt){return dt.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);}
 static DateTime ParseDay(string day){return DateTime.SpecifyKind(DateTime.ParseExact(day,"yyyy-MM-dd",CultureInfo.InvariantCulture),DateTimeKind.Utc);}
 void Archive(){
 if(desk==null)return;
 for(int k=0;k<12;k++){
 var m=metrics[k];if(m.err!=null)continue;
 foreach(var p in m.points.Where(p=>p.time<DateTime.UtcNow.Date.AddDays(-Lag(m))))desk.history[DateKey(p.time)+"/"+k]=p.value.Value;}
 foreach(var row in versions.groups.Where(x=>x.dataPoints.Length>0)){
 var name="Version "+Label(row);var date=DateKey(row.dataPoints.First().time);
 var found=desk.builds.FirstOrDefault(b=>b.label==name);
 if(found==null)desk.builds.Add(new Milestone{label=name,date=date,inferred=true,note=""});
 else if(found.inferred&&String.CompareOrdinal(date,found.date)<0)found.date=date;}
 foreach(var k in desk.history.Keys.Where(k=>String.CompareOrdinal(k.Substring(0,10),DateKey(DateTime.UtcNow.AddDays(-365)))<0).ToArray())desk.history.Remove(k);
 if(PrivateGame()&&Dau.points.Count>0)desk.reports[DateKey(DateTime.UtcNow)]=LocalReport();
 TrimReports();StoreDesk();CheckGoals();MorningSummary();WeeklyReport();RunDay();}
 void TrimReports(){
 foreach(var day in desk.reports.Keys.OrderByDescending(x=>x).Skip(90).ToArray())desk.reports.Remove(day);}
 string GoalName(int i){return i==12?"Joueurs en ligne":metrics[i].label;}
 double? GoalValue(int i){
 if(i==12)return game==null||!String.IsNullOrEmpty(warning)?(double?)null:game.playing;
 var m=metrics[i];if(m.err!=null)return null;
 var p=m.points.LastOrDefault(x=>x.time<DateTime.UtcNow.Date.AddDays(-Lag(m)));
 return p==null?null:p.value*(m.unit==" %"?100:1);}
 string GoalText(Goal g){
 var v=GoalValue(g.metric);string unit=g.metric==12?"":metrics[g.metric].unit;
 return GoalName(g.metric)+"   •   "+(v.HasValue?Num(v.Value)+unit:"—")+"   /   "+(g.lower?"≤ ":"≥ ")+Num(g.target)+unit+
 (v.HasValue&&(g.lower?v<=g.target:v>=g.target)?"    ✓ Atteint":"");}
 IEnumerable<string> GoalLines(){return desk.goals.Select(GoalText);}
 FrameworkElement Goals(){
 var v=V(T("Objectifs",23,white,true),Gap(6),T("Compare la dernière mesure disponible à ton seuil. Les taux s’expriment en pourcentage. Une alerte est envoyée quand un objectif est atteint.",13,muted),Gap());
 var choices=(PrivateGame()?Enumerable.Range(0,13):new[]{12}).ToList();
 var metric=new ComboBox{ItemsSource=choices.Select(GoalName).ToList(),SelectedIndex=0,Padding=new Thickness(9)};
 var direction=new ComboBox{ItemsSource=new[]{"Au moins","Au plus"},SelectedIndex=0,Padding=new Thickness(9)};
 var value=Field("1000");var msg=T("",13,red);
 var add=Btn("Enregistrer",()=>{
 double x;int k=choices[metric.SelectedIndex];
 if(!Double.TryParse(value.Text.Replace(',','.'),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out x)||x<0||x>1e14||(k<12&&metrics[k].unit==" %"&&x>100)){msg.Text="Seuil invalide.";return;}
 desk.goals.RemoveAll(g=>g.metric==k);desk.goals.Add(new Goal{metric=k,target=x,lower=direction.SelectedIndex==1});SaveView();},true);
 v.Children.Add(Box(V(Tiles(Compact()?2:4,metric,direction,value,add),msg)));v.Children.Add(Gap());
 foreach(var goal in desk.goals){
 var g=goal;var x=GoalValue(g.metric);
 var ratio=x==null?0:g.lower?(x.Value<=g.target?1:g.target/x.Value):g.target==0?1:x.Value/g.target;
 var line=Row(T(GoalText(g),15,white,true),Btn("Retirer",()=>{desk.goals.Remove(g);SaveView();}));
 var card=V(line,Gap(),new ProgressBar{Maximum=1,Value=Math.Min(1,ratio),Background=B(bg),Foreground=B(ratio>=1?green:blue),Height=8,BorderThickness=new Thickness(0)});
 var forecast=GoalForecast(g);if(forecast!=null){card.Children.Add(Gap(6));card.Children.Add(T(forecast,13,muted));}
 v.Children.Add(Box(card));
 v.Children.Add(Gap());}
 v.Children.Add(Gap());v.Children.Add(AlertSettings());
 return v;}
 void SaveView(){StoreDesk();ShareIfActive();Draw();}
 IEnumerable<string> Compare(DateTime day){
 for(int i=0;i<12;i++){
 var a=new List<double>();var b=new List<double>();
 for(int j=1;j<=7;j++){
 double n;if(desk.history.TryGetValue(DateKey(day.AddDays(-j))+"/"+i,out n))a.Add(n);
 if(desk.history.TryGetValue(DateKey(day.AddDays(j))+"/"+i,out n))b.Add(n);}
 if(a.Count<7||b.Count<7)continue;
 double left=a.Average(),right=b.Average();var m=metrics[i];
 var delta=m.unit==" %"?Num((right-left)*100)+" pts":left>0?Num(right/left-1," %"):"";
 yield return m.label+"    "+Num(left,m.unit)+"   →   "+Num(right,m.unit)+"    "+(right>left&&delta!=""?"+":"")+delta;
 }}
 IEnumerable<string> VersionSummaries(){
 foreach(var build in desk.builds.OrderByDescending(x=>x.date).Take(20)){
 var lines=Compare(ParseDay(build.date)).ToList();
 yield return build.date+"  ·  "+build.label+(build.inferred?" (première observation)":"")+"\n"+(lines.Count==0?"Fenêtre de comparaison incomplète":String.Join("\n",lines));}}
 FrameworkElement HistoryView(){
 var v=V(T("Journal des versions",22,white,true),Gap(6),T("Données quotidiennes archivées sur ce PC pendant 365 jours. Une première observation peut être postérieure à la publication.",13,muted),Gap());
 var label=Field("");var picker=new DatePicker{SelectedDate=change,DisplayDateEnd=DateTime.UtcNow.Date,Padding=new Thickness(6)};
 var memo=Field(note);memo.MaxLength=450;label.MaxLength=60;
 var msg=T("",13,red);
 var save=Btn("Enregistrer et comparer",()=>{
 if(!picker.SelectedDate.HasValue||label.Text.Trim()==""||Regex.IsMatch(label.Text,@"[\r\n]")){msg.Text="Choisis une date et un nom.";return;}
 if(key!=""&&(memo.Text.Contains(key)||label.Text.Contains(key))){msg.Text="Retire la clé.";return;}
 change=DateTime.SpecifyKind(picker.SelectedDate.Value,DateTimeKind.Utc);note=memo.Text;
 desk.builds.RemoveAll(x=>x.label==label.Text.Trim());desk.builds.Add(new Milestone{label=label.Text.Trim(),date=DateKey(change),note=note});SaveView();},true);
 v.Children.Add(Box(V(T("Version et date UTC",14,white,true),Gap(8),Tiles(2,label,picker),Gap(),T("Changements à expliquer à l’assistant   ·   sans secret",13,muted),Gap(6),memo,Gap(),save,msg)));
 v.Children.Add(Gap());v.Children.Add(Listing("7 jours avant et après le "+DateKey(change)+"   ·   jour de sortie exclu",Compare(change),"Il faut 7 jours complets de chaque côté."));v.Children.Add(Gap());
 if(note!="")v.Children.Add(T(note,14,muted));
 foreach(var build in desk.builds.OrderByDescending(x=>x.date).Take(40)){
 var entry=build;
 v.Children.Add(Gap(8));v.Children.Add(Box(Row(T(entry.label+"   ·   "+entry.date+(entry.inferred?"   ·   observée":""),14),H(Btn("Comparer",()=>{change=ParseDay(entry.date);note=entry.note;Draw();scroll.ScrollToTop();}),Gap(6),Btn("Modifier",()=>{label.Text=entry.label;picker.SelectedDate=ParseDay(entry.date);memo.Text=entry.note;scroll.ScrollToTop();}))),12));}
 v.Children.Add(Gap());v.Children.Add(Tiles(Compact()?1:2,Listing("FPS par version",Breakdowns(versions)),Listing("Versions du plugin",Lines("BPBuild"))));return v;}
 class Tick{public DateTime stamp;public double value;}
 class Instance{public int playing{get;set;}public int maxPlayers{get;set;}public double? fps{get;set;}public double? ping{get;set;}}
 class Fleet{public Instance[] data{get;set;}}
 readonly List<Instance> servers=new List<Instance>();
 readonly List<Tick> pulses=new List<Tick>();
 string serverStatus="";
 DateTime serverAt;
 static async Task<Instance[]> GetFleet(long place,CancellationToken ct){
 return (await Fetch<Fleet>("https://games.roblox.com/v1/games/"+place+"/servers/Public?limit=100","",ct)).data??new Instance[0];}
 async Task Observe(CancellationToken ct){
 if(game!=null&&warning==""&&game.playing.HasValue){
 if(pulses.Count==0||(last-pulses.Last().stamp).TotalSeconds>5){pulses.Add(new Tick{stamp=last,value=game.playing.Value});RecordHour(game.playing.Value);}
 pulses.RemoveAll(x=>x.stamp<last.AddHours(-1));}
 if(game!=null&&game.rootPlaceId>0&&DateTime.UtcNow-serverAt>TimeSpan.FromSeconds(50)){
 try{var data=await GetFleet(game.rootPlaceId,ct);ct.ThrowIfCancellationRequested();
 servers.Clear();servers.AddRange(data);serverAt=DateTime.UtcNow;serverStatus="Serveurs publics de la place principale • "+serverAt.ToLocalTime().ToString("HH:mm:ss");}
 catch{if(ct.IsCancellationRequested)return;serverStatus="Liste indisponible";servers.Clear();}}
 else if(game==null||game.rootPlaceId<=0){servers.Clear();serverStatus="Aucun serveur public accessible.";}
 if(!PrivateGame()&&game!=null&&warning==""&&!desk.reports.ContainsKey(DateKey(DateTime.UtcNow))){
 desk.reports[DateKey(DateTime.UtcNow)]=LocalReport();TrimReports();StoreDesk();}
 CheckLive();CheckGoals();ShareIfActive();RunDay();}
 IEnumerable<string> Movement(){
 for(int i=pulses.Count-1;i>=1&&i>=pulses.Count-12;i--){
 var diff=pulses[i].value-pulses[i-1].value;
 yield return pulses[i].stamp.ToLocalTime().ToString("HH:mm:ss")+"   ·   "+Num(pulses[i].value)+" en ligne    "+(diff>=0?"+":"")+Num(diff);}}
 readonly List<string> hourLines=new List<string>();
 async Task RecentSignals(CancellationToken ct){
 var end=DateTime.UtcNow;end=end.Date.AddHours(end.Hour);
 var result=new List<string>();
 var titles=new[]{"Entrées (versions)","Départs en zone","Événements","Erreurs signalées"};
 var codes=new[]{"BPBuild","BPExit","BPEvent","BPError"};
 for(int i=0;i<codes.Length;i++){
 try{
 var op=await FunnelCall<Op>("metrics",new{metric="CustomEventCount",granularity="OneHour",filter=new[]{new{dimension="CustomEventName",values=new[]{codes[i]},operation="In"}},startTime=Stamp(end.AddHours(-24)),endTime=Stamp(end)},ct);
 ct.ThrowIfCancellationRequested();
 var lastPoint=op.response.values.SelectMany(x=>x.dataPoints).Where(p=>p.value!=null&&p.status!="NotStatisticallySignificant").OrderBy(p=>p.time).LastOrDefault();
 if(lastPoint!=null)result.Add(titles[i]+"   ·   "+Num(lastPoint.value.Value)+"   ·   "+lastPoint.time.ToUniversalTime().ToString("dd/MM HH:mm")+" UTC");
 }catch{if(ct.IsCancellationRequested)return;}}
 hourLines.Clear();hourLines.AddRange(result);}
 string LiveText(){
 return "Dernier relevé UTC "+(last==DateTime.MinValue?"—":Stamp(last))+" · "+warning+"\n"+(game==null?"—":game.playing+" en ligne")+"\n"+serverStatus+" · échantillon "+servers.Count+"\n"+String.Join("\n",servers.Take(20).Select(ServerLine))+"\nVariations nettes, heure locale\n"+String.Join("\n",Movement())+"\nPlugin · dernières heures disponibles\n"+String.Join("\n",hourLines);}
 static string ServerLine(Instance s){return s.playing+" / "+s.maxPlayers+"     "+(s.fps.HasValue?Num(s.fps.Value):"—")+" FPS    "+(s.ping.HasValue?Num(s.ping.Value):"—")+" ms";}
 FrameworkElement Monitor(){
 var v=V(T("Live Monitor",22,white,true),Gap(6),T(serverStatus+"   ·   "+servers.Count+" observés, limite 100",13,muted),Gap(),Chart(live),Gap());
 v.Children.Add(T(Timing(),14,blue));v.Children.Add(Gap());
 if(PrivateGame()){v.Children.Add(Gap());v.Children.Add(Listing("Plugin   ·   dernière heure disponible par événement",hourLines,"Aucun relevé horaire du plugin sur 24 h."));v.Children.Add(Gap());}
 v.Children.Add(Tiles(Compact()?1:2,Listing("Variation nette   ·   heure locale",Movement(),"En attente du prochain relevé"),Listing("Charge   /   FPS   /   latence",servers.Select(ServerLine))));
 v.Children.Add(Gap());v.Children.Add(Listing("Codes d’erreur   ·   7 jours",Lines("BPError")));v.Children.Add(Gap());v.Children.Add(PeakView());return v;}
 string Timing(){
 return "Occupation observée   "+servers.Sum(s=>s.playing)+" / "+servers.Sum(s=>s.maxPlayers)+"   •   Variation nette sans identification des joueurs."; }
 void ShareIfActive(){if(channel!=null)try{PublishShare();}catch{StopSharing();storageProblem="Partage interrompu. Vérifie le stockage local.";}}

}
