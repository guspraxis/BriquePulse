#if TEST
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
public partial class Pulse {

 // Autotest approfondi, compilé seulement avec TEST :
 // 1. une fausse API Roblox (format de la documentation Open Cloud) alimente un vrai cycle d’actualisation ;
 // 2. chaque bouton de chaque page est cliqué, les dialogues sont fermés automatiquement.

 static Func<string,string,string> fake;
 static readonly List<string> fakeLog=new List<string>();
 static readonly Dictionary<string,string> fakeOps=new Dictionary<string,string>();
 static string fakeMode="normal";   // normal, empty, denied, limited, economy-denied

 static void DoEvents(){
  var f=new DispatcherFrame();
  Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background,new DispatcherOperationCallback(o=>{((DispatcherFrame)o).Continue=false;return null;}),f);
  Dispatcher.PushFrame(f);}
 static bool WaitFor(Func<bool> done,int seconds){
  var sw=Stopwatch.StartNew();
  while(!done()){if(sw.Elapsed>TimeSpan.FromSeconds(seconds))return false;DoEvents();Thread.Sleep(5);}
  return true;}

 static string Str(object o){return o==null?"":o.ToString();}
 static List<string> Strings(object o){var list=o as ArrayList;return list==null?new List<string>():list.Cast<object>().Select(Str).ToList();}

 static string FakeRoblox(string url,string body){
  lock(fakeLog)fakeLog.Add((body==null?"GET  ":"POST ")+url);
  var js=new JavaScriptSerializer();
  if(url.StartsWith("https://games.roblox.com/v1/games?universeIds="))
   return "{\"data\":[{\"id\":123,\"rootPlaceId\":456,\"name\":\"Jeu de test\",\"playing\":42,\"visits\":9000,\"favoritedCount\":77}]}";
  if(url.StartsWith("https://games.roblox.com/v1/games/456/servers/Public"))
   return "{\"data\":[{\"playing\":12,\"maxPlayers\":20,\"fps\":59.5,\"ping\":80},{\"playing\":30,\"maxPlayers\":30,\"fps\":41,\"ping\":140}]}";
  if(!url.StartsWith("https://apis.roblox.com/"))return "HTTP 404";
  if(fakeMode=="limited")return "HTTP 429";
  if(fakeMode=="denied")return "HTTP 403";
  if(url.Contains("/analytics-benchmark/"))return FakeBenchmark(js.Deserialize<Dictionary<string,object>>(body));
  if(body==null){
   // Lecture d’une opération longue : la requête d’origine est rejouée.
   string pending;var opId=url.Substring(url.LastIndexOf('/')+1);
   lock(fakeOps)if(!fakeOps.TryGetValue(opId,out pending))return "HTTP 404";
   return FakeMetric(js.Deserialize<Dictionary<string,object>>(pending),js);}
  var q=js.Deserialize<Dictionary<string,object>>(body);
  if(fakeMode=="economy-denied"&&Str(q.ContainsKey("metric")?q["metric"]:"").StartsWith("Economy"))return "HTTP 403";
  if(url.EndsWith("/dimension-values"))return FakeDimensions(q,js);
  if(url.EndsWith("/metrics")){
   // Les joueurs actifs sans découpage passent par une opération longue, comme le fait parfois Roblox.
   if(Str(q["metric"])=="DailyActiveUsers"&&!q.ContainsKey("breakdown")){
    var opId="op"+fakeOps.Count;lock(fakeOps)fakeOps[opId]=body;
    var path="v1/universes/123/operations/metrics/"+opId;
    return "{\"path\":\""+path+"\",\"done\":false}";}
   return FakeMetric(q,js);}
  return "HTTP 404";}

 static string FilterValue(Dictionary<string,object> q,string dimension){
  if(!q.ContainsKey("filter"))return "";
  foreach(var f in ((ArrayList)q["filter"]).Cast<Dictionary<string,object>>())if(Str(f["dimension"])==dimension)return Strings(f["values"]).FirstOrDefault()??"";
  return "";}

 static string[] FakeValues(string dimension,string eventName){
  switch(dimension){
   case "CustomField1":
    switch(eventName){
     case "BPEvent":return new[]{"QuestStarted","QuestCompleted","CoinsCollected"};
     case "BPError":return new[]{"SyncFailed"};
     case "BPLevel":return Enumerable.Range(1,12).Select(i=>i.ToString()).ToArray();
     case "BPZone":case "BPExit":return new[]{"3_4","4_4","5_2"};
     case "BPOffer":case "BPPurchase":return new[]{"StarterPack","Pass 99"};
     case "BPExposure":case "BPSuccess":return new[]{"A","B"};
     case "BPBuild":return new[]{"456/42"};
     default:return new[]{"X"};}
   case "Platform":return new[]{"Computer","Phone","Tablet"};
   case "RevenueSource":return new[]{"DeveloperProduct","GamePass","CreatorRewards"};
   case "BalanceType":return new[]{"Available","Pending"};
   case "ProductType":return new[]{"DeveloperProduct","GamePass"};
   case "FlowType":return new[]{"Source","Sink"};
   case "TransactionType":return new[]{"Gameplay","Shop","IAP"};
   case "ItemSku":return new[]{"EpeeFeu","OeufDragon",""};
   case "IsNewUser":return new[]{"true","false"};
   case "SessionTimeBucket":return new[]{"0-1 min","1-5 min","5-15 min"};
   case "PlaceVersion":return new[]{"41","42"};
   case "CohortDay":return new[]{"1","2","3","4","5","6","7"};
   case "FunnelStep":return new[]{"1","2","3"};
   case "OperatingSystem":return new[]{"Windows","iOS","Android"};
   case "Country":return new[]{"FR","US","BR"};
   case "AcquisitionSource":return new[]{"Home","Search"};
   default:return new[]{"A","B"};}}

 static double FakeValue(string metric,List<Tuple<string,string>> combo,int day){
  double v;
  if(metric.Contains("Retention")||metric.Contains("CVR"))v=.2;
  else if(metric.Contains("Fps")||metric.Contains("FrameRate"))v=55;
  else if(metric.Contains("Crash"))v=4;
  else if(metric=="AveragePlayTimeMinutesPerDAU")v=14;
  else if(metric=="AverageSessionLengthMinutes")v=10;
  else if(metric=="EconomyAverageWalletBalance")v=1500;
  else if(metric.StartsWith("Economy"))v=5000;
  else if(metric=="DailyRevenue")v=800;
  else if(metric=="AverageRevenuePerPayingUser")v=120;
  else if(metric.StartsWith("Funnel"))v=500;
  else v=1000;
  foreach(var c in combo){
   int n;
   if(c.Item1=="CustomField1"&&Int32.TryParse(c.Item2,out n))v*=Math.Pow(.85,n-1)*(n>=7?.5:1);
   if(c.Item1=="FunnelStep"&&Int32.TryParse(c.Item2,out n))v*=Math.Pow(.7,n-1);
   if(c.Item1=="IsNewUser")v*=metric=="AverageSessionLengthMinutes"?(c.Item2=="true"?.5:1.5):(c.Item2=="true"?.3:.7);
   if(c.Item1=="FlowType"&&c.Item2=="Sink")v*=.45;
   if(c.Item1=="SessionTimeBucket"&&c.Item2=="0-1 min")v*=2;}
  // Somme des valeurs sur 7 jours : égale au nombre de déclenchements pour un compteur, 25 par pièce ramassée.
  if(metric=="CustomEventSumValue")v*=7*(combo.Any(c=>c.Item2=="CoinsCollected")?25:1);
  return Math.Round(v*(1+.05*Math.Sin(day*.7)),metric.Contains("Retention")||metric.Contains("CVR")?4:1);}

 static string FakeMetric(Dictionary<string,object> q,JavaScriptSerializer js){
  string metric=Str(q["metric"]),granularity=Str(q["granularity"]),eventName=FilterValue(q,"CustomEventName");
  if(fakeMode=="empty")return "{\"done\":true,\"response\":{\"values\":[]}}";
  var start=DateTime.Parse(Str(q["startTime"]),CultureInfo.InvariantCulture,DateTimeStyles.AdjustToUniversal);
  var end=DateTime.Parse(Str(q["endTime"]),CultureInfo.InvariantCulture,DateTimeStyles.AdjustToUniversal);
  var dims=q.ContainsKey("breakdown")?Strings(q["breakdown"]):new List<string>();
  var combos=new List<List<Tuple<string,string>>>{new List<Tuple<string,string>>()};
  foreach(var d in dims){var dim=d;combos=combos.SelectMany(c=>FakeValues(dim,eventName).Select(v=>c.Concat(new[]{Tuple.Create(dim,v)}).ToList())).ToList();}
  var step=granularity=="OneMinute"?TimeSpan.FromMinutes(1):granularity=="OneHour"?TimeSpan.FromHours(1):granularity=="OneWeek"?TimeSpan.FromDays(7):TimeSpan.FromDays(1);
  var series=new List<object>();
  foreach(var c in combos){
   var points=new List<object>();int i=0;
   if(granularity=="None")points.Add(new{time=Stamp(start),value=FakeValue(metric,c,0)});
   else for(var t=start;t<end;t=t.Add(step),i++)
    points.Add(i==0?(object)new{time=Stamp(t),value=1,status="NotStatisticallySignificant"}:new{time=Stamp(t),value=FakeValue(metric,c,i)});
   series.Add(new{breakdowns=c.Select(x=>new{dimension=x.Item1,value=x.Item2}).ToArray(),dataPoints=points});}
  return js.Serialize(new{done=true,response=new{values=series}});}

 static string FakeDimensions(Dictionary<string,object> q,JavaScriptSerializer js){
  var dim=Strings(q["dimensions"]).FirstOrDefault();
  string[] values=fakeMode=="empty"?new string[0]:dim=="CurrencyType"?new[]{"Coins","Gems"}:dim=="FunnelName"?new[]{"Tutorial"}:dim=="CustomEventName"?new[]{"BPEvent","BPLevel","DailyLogin","ShopVisit"}:new string[0];
  return js.Serialize(new{done=true,response=new{values=new[]{new{values=values.Select(v=>new{dimension=dim,value=v}).ToArray()}}}});}

 static string FakeBenchmark(Dictionary<string,object> q){
  var js=new JavaScriptSerializer();var end=DateTime.UtcNow.Date;
  var rows=new[]{"25","50","75"}.Select(p=>new{breakdownValue=new[]{new{dimension="Percentile",value=p}},dataPoints=Enumerable.Range(1,40).Select(d=>new{time=Stamp(end.AddDays(-d)),value=.1+Int32.Parse(p)/500.0}).ToArray()}).ToArray();
  return js.Serialize(new{result=new{values=rows}});}

 // ---------- Cycle complet sur la fausse API ----------

 // Remet l’appli dans l’état d’un jeu privé fraîchement ouvert, sans passer par l’écran de connexion.
 void FakeGame(){
  timer.Stop();session.Cancel();session=new CancellationTokenSource();
  ResetAnalysis();ClearDetails();ResetDesk();
  demo=busy=updating=false;id="123";key="test-fake-key";game=null;page=0;selected=0;warning=notice="";
  last=cloud=DateTime.MinValue;
  live=new Metric("PeakConcurrentPlayers","Pic par minute");
  foreach(var m in metrics){m.points.Clear();m.groups.Clear();m.err=null;}}

 bool FullRefresh(int seconds){
  cloud=DateTime.MinValue;updating=false;busy=false;
  Refresh();
  return WaitFor(()=>!busy&&!updating&&cloud!=DateTime.MinValue,seconds);}

 static List<string> SimulatedRoblox(Pulse win,Application app){
  var problems=new List<string>();
  Action<bool,string> expect=(ok,what)=>{if(!ok)problems.Add(what);};
  fake=FakeRoblox;
  try{
   // 1. Jeu complet : toutes les données présentes.
   fakeMode="normal";win.FakeGame();
   expect(win.FullRefresh(240),"actualisation complète trop longue");
   expect(win.warning=="","avertissement inattendu : "+win.warning);
   foreach(var m in win.metrics)expect(m.err==null&&m.points.Count>0,"indicateur vide ou en erreur : "+m.label+" "+m.err);
   expect(win.game!=null&&win.game.name=="Jeu de test","jeu public non lu");
   expect(win.servers.Count==2,"serveurs publics non lus");
   expect(win.funnels.Count==1&&win.funnels[0].steps.Count==3,"tunnel non lu");
   expect(win.custom.ContainsKey("BPZone")&&win.custom["BPZone"].Count==3,"carte du jeu non lue");
   expect(win.benchmarks.Count>0,"repères Roblox non lus");
   expect(win.hourLines.Count>0,"relevés horaires non lus");
   expect(win.eventStats.Count==3,"événements : "+win.eventStats.Count+" au lieu de 3");
   var coins=win.eventStats.FirstOrDefault(s=>s.name=="CoinsCollected");
   expect(coins!=null&&coins.platforms.Count==3,"répartition par appareil absente");
   expect(coins!=null&&coins.HasValue&&win.eventStats.Count(s=>s.HasValue)==1,"valeurs : seul CoinsCollected doit avoir une valeur");
   expect(win.nativeEvents.SequenceEqual(new[]{"DailyLogin","ShopVisit"}),"autres événements : "+String.Join(",",win.nativeEvents));
   expect(win.economies.Count==2,"monnaies : "+win.economies.Count);
   if(win.economies.Count>0){
    var e=win.economies[0];
    expect(e.earned.Count>20&&e.spent.Count>20&&e.wallet.Count>20,"économie : séries quotidiennes incomplètes");
    expect(e.sources.Count==3&&e.sinks.Count==3,"économie : catégories "+e.sources.Count+"/"+e.sinks.Count);
    expect(e.items.Count==2,"économie : objets "+e.items.Count+" (les objets sans nom doivent être ignorés)");
    var ratio=Sum(e.spent,7,0)/Math.Max(1,Sum(e.earned,7,0));
    expect(Math.Abs(ratio-.45)<.05,"économie : part dépensée "+ratio);}
   expect(win.levelsAll.Count==12&&win.levelsNew.Count==12,"progression : "+win.levelsAll.Count+"/"+win.levelsNew.Count+" niveaux");
   int wall=Wall(win.levelsNew);
   expect(wall>0&&win.levelsNew[wall].Item1==7,"progression : mur attendu au niveau 6 → 7");
   expect(win.newDaily.Count>20&&win.returningDaily.Count>20,"nouveaux joueurs : séries absentes");
   expect(Math.Abs(win.newSession-5)<.5&&Math.Abs(win.oldSession-15)<1,"nouveaux joueurs : durées de session "+win.newSession+"/"+win.oldSession);
   expect(win.firstSessions.Count==3,"nouveaux joueurs : tranches de première session");
   expect(win.StatLines().Count()==6,"résumé des statistiques : "+win.StatLines().Count());
   expect(win.robuxSources.Count==3&&win.robuxBalance.Count==2,"Robux : sources "+win.robuxSources.Count+", soldes "+win.robuxBalance.Count+" · "+win.robuxStatus);
   expect(win.key!=""&&!win.Diagnostic().Contains(win.key)&&win.Diagnostic().Contains("statistiques privées"),"diagnostic sans clé");
   expect(win.robuxHourly.Count>=20&&win.robuxProducts.Count==2,"Robux temps réel : "+win.robuxHourly.Count+" heures · "+win.realtimeStatus);
   expect(win.SinceYesterday()!=null,"changements de la veille");
   expect(win.StartSteps().Count(s=>s.done)>=3,"démarrage : étapes cochées "+win.StartSteps().Count(s=>s.done));
   expect(fakeLog.Any(x=>x.StartsWith("GET  https://apis.roblox.com/analytics-query-api/v1/universes/123/operations/metrics/")),"opération longue non suivie");
   problems.AddRange(DrawAll(win,app,"vrai"));
   var html=win.ReportHtml();
   expect(html.Contains("Coins")&&!html.Contains(win.key),"rapport");
   expect(!win.Snapshot().Contains(win.key),"instantané contient la clé");

   // 2. Accès refusé à l’économie seulement : la page l’explique, le reste fonctionne.
   fakeMode="economy-denied";
   win.economies.Clear();Pump(win.LoadEconomy(win.session.Token),60);
   expect(win.economies.Count==0&&win.economyStatus.Contains("Accès refusé"),"économie refusée : "+win.economyStatus);
   win.page=18;problems.AddRange(Draw(win,"économie refusée"));

   // 3. Jeu sans aucune donnée (plugin absent) : toutes les pages affichent leur état vide.
   fakeMode="empty";win.FakeGame();
   expect(win.FullRefresh(240),"actualisation (jeu vide) trop longue");
   expect(win.eventStats.Count==0&&win.economies.Count==0&&win.levelsAll.Count==0,"jeu vide : données inattendues");
   expect(win.economyStatus=="Aucune transaction reçue."&&win.progressStatus=="Aucun niveau reçu.","jeu vide : messages "+win.economyStatus+" / "+win.progressStatus);
   problems.AddRange(DrawAll(win,app,"vide"));

   // 4. Clé refusée puis limite atteinte : un message clair, pas de plantage.
   fakeMode="denied";win.FakeGame();
   win.FullRefresh(120);
   expect(win.warning.Contains("Accès refusé"),"clé refusée : "+win.warning);
   problems.AddRange(DrawAll(win,app,"refus"));
   fakeMode="limited";win.FakeGame();
   win.FullRefresh(120);
   expect(win.warning.Contains("Limite"),"limite Roblox : "+win.warning);
  }catch(Exception e){problems.Add("exception : "+e);}
  finally{fake=null;fakeMode="normal";}
  return problems;}

 static void Pump(Task t,int seconds){if(!WaitFor(()=>t.IsCompleted,seconds))throw new TimeoutException("tâche trop longue");if(t.IsFaulted)throw t.Exception.InnerException;}

 static List<string> Draw(Pulse win,string label){
  var problems=new List<string>();
  try{win.Draw();Lay(win.scroll,1080,810);DoEvents();Lay(win.scroll,1080,810);
   if(((FrameworkElement)win.scroll.Content).ActualWidth<500)problems.Add(label+" · page "+win.page+" : mise en page vide");}
  catch(Exception e){problems.Add(label+" · page "+win.page+" : "+e.GetType().Name+" "+e.Message);}
  return problems;}
 static List<string> DrawAll(Pulse win,Application app,string label){
  var problems=new List<string>();
  for(int p=0;p<PageNames.Length;p++){
   win.page=p;win.selected=p==5?9:Math.Max(0,(p-1)*3);
   problems.AddRange(Draw(win,label));
   if(label=="vrai"&&(p==0||p>=17))Shot(win.scroll,1080,810,"work/sim-"+p+".png");}
  return problems;}

 // ---------- Clic sur tous les boutons ----------

 [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc proc,IntPtr data);
 delegate bool EnumProc(IntPtr hwnd,IntPtr data);
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint pid);
 [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr hwnd,StringBuilder text,int max);
 [DllImport("user32.dll")] static extern bool PostMessage(IntPtr hwnd,uint msg,IntPtr w,IntPtr l);

 // Ferme toute fenêtre visible de ce processus (boîte de message, dialogue d’enregistrement…) et la note.
 static readonly List<string> closedDialogs=new List<string>();
 static volatile string clicking="";
 static Thread StartDialogCloser(Func<bool> running){
  var t=new Thread(()=>{
   uint me=(uint)Process.GetCurrentProcess().Id;
   while(running()){
    EnumWindows((h,d)=>{uint pid;GetWindowThreadProcessId(h,out pid);
     if(pid==me&&IsWindowVisible(h)){var sb=new StringBuilder(256);GetWindowText(h,sb,256);var title=sb.ToString();
      if(!title.StartsWith("Brique Pulse   •")){lock(closedDialogs)closedDialogs.Add((title==""?"(sans titre)":title)+" ← "+clicking);PostMessage(h,0x0010,IntPtr.Zero,IntPtr.Zero);}}
     return true;},IntPtr.Zero);
    Thread.Sleep(300);}});
  t.IsBackground=true;t.Start();return t;}

 static string ButtonName(ButtonBase b){
  var tb=b.Content as TextBlock;if(tb!=null)return tb.Text;
  var s=b.Content as string;if(s!=null)return s;
  var texts=Elements(b).OfType<TextBlock>().Select(x=>x.Text).Where(x=>!String.IsNullOrWhiteSpace(x)).ToList();
  if(texts.Count>0)return String.Join(" ",texts);
  return b.ToolTip!=null?b.ToolTip.ToString():b.GetType().Name;}

 // Boutons qui quittent le jeu, ouvrent le navigateur ou lancent un programme externe.
 static readonly string[] skipped={"Changer de jeu","Autoriser","↗","Connecter","Codex","Assistant","Envoyer","Explorer la démo"};

 static List<string> ClickEverything(Pulse win,Application app,out int clicked,out int pages){
  var problems=new List<string>();clicked=0;pages=0;
  string current="";
  DispatcherUnhandledExceptionEventHandler handler=(s,e)=>{problems.Add(current+" : erreur différée "+e.Exception.GetType().Name+" "+e.Exception.Message);e.Handled=true;};
  app.DispatcherUnhandledException+=handler;
  bool running=true;var closer=StartDialogCloser(()=>running);
  try{
   win.demo=true;
   for(int p=0;p<PageNames.Length;p++){
    pages++;
    for(int i=0;;i++){
     win.demo=true;win.page=p;win.selected=p==5?9:Math.Max(0,(p-1)*3);win.editing=false;
     try{win.Draw();Lay(win.scroll,1080,810);}catch(Exception e){problems.Add(PageNames[p]+" : dessin "+e.Message);break;}
     var buttons=Elements(win.scroll).OfType<ButtonBase>().Where(x=>x.IsEnabled&&x.Visibility==Visibility.Visible).ToList();
     if(i>=buttons.Count)break;
     var b=buttons[i];var name=ButtonName(b);
     if(skipped.Any(x=>name.Contains(x)))continue;
     current=PageNames[p]+" › « "+name+" »";clicking=current;
     try{
      b.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
      var cmd=b.Command;if(cmd!=null&&cmd.CanExecute(b.CommandParameter))cmd.Execute(b.CommandParameter);
      for(int k=0;k<4;k++){DoEvents();Thread.Sleep(10);}
      clicked++;}
     catch(Exception e){problems.Add(current+" : "+e.GetType().Name+" "+e.Message);}
     try{win.Draw();Lay(win.scroll,1080,810);}catch(Exception e){problems.Add(current+" : redessin impossible après le clic, "+e.Message);}
     if(win.side.Visibility==Visibility.Visible)win.side.Visibility=Visibility.Collapsed;}}
  }finally{running=false;closer.Join(1000);app.DispatcherUnhandledException-=handler;}
  return problems;}
}
#endif
