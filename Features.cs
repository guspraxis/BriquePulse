using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
public partial class Pulse {

 // ───── Carte : détail des cases et zones de départ ─────

 double Count(string code,string cell){Dictionary<string,double> d;double n;return custom.TryGetValue(code,out d)&&d.TryGetValue(cell,out n)?n:0;}

 string CellTip(int x,int z){
  var cell=x+"_"+z;double seen=Count("BPZone",cell),left=Count("BPExit",cell);
  var tip="Case X "+x+" / Z "+z+"\n"+Num(seen)+" relevés de présence   ·   "+Num(left)+" départs";
  if(seen>0)tip+="\nRatio départs / présence : "+(left/seen).ToString("0.00",CultureInfo.GetCultureInfo("fr-FR"));
  return tip;}

 // Cases où l’on quitte le plus le jeu par rapport à la présence. Les cases peu fréquentées sont écartées :
 // trois départs sur cinq relevés ne disent rien.
 IEnumerable<string> ZoneRisks(){
  Dictionary<string,double> zone,exit;
  if(!custom.TryGetValue("BPZone",out zone)||!custom.TryGetValue("BPExit",out exit)||zone.Count==0)yield break;
  double floor=Math.Max(20,.05*zone.Values.Max());
  foreach(var c in zone.Where(p=>p.Value>=floor).Select(p=>new{cell=p.Key,seen=p.Value,rate=Count("BPExit",p.Key)/p.Value}).Where(c=>c.rate>0).OrderByDescending(c=>c.rate).Take(5)){
   var xz=c.cell.Split('_');
   yield return "Case X "+xz[0]+" / Z "+xz[1]+"     ratio "+c.rate.ToString("0.00",CultureInfo.GetCultureInfo("fr-FR"))+"     "+Num(Count("BPExit",c.cell))+" départs pour "+Num(c.seen)+" relevés de présence";}}

 // ───── Erreurs : hausse brutale d’un code ─────

 readonly List<string> errorTrends=new List<string>();
 readonly HashSet<string> errorAlerted=new HashSet<string>();

 // Dernier jour publié face à la moyenne des 6 jours précédents (jours sans mesure comptés à 0).
 static string ErrorJump(string code,IList<PointData> days){
  var ordered=days.Where(p=>p.value.HasValue).OrderBy(p=>p.time).ToList();
  if(ordered.Count==0)return null;
  var last=ordered.Last();
  double before=ordered.Where(p=>p.time<last.time&&p.time>=last.time.AddDays(-6)).Sum(p=>p.value.Value)/6;
  if(last.value.Value<10||last.value.Value<2*Math.Max(before,1))return null;
  return code+"   ·   "+Num(last.value.Value)+" le "+Day(last)+" contre "+Num(before)+" par jour en moyenne avant";}

 async Task LoadErrorTrends(CancellationToken ct){
  try{
   var end=DateTime.UtcNow.Date;
   var res=await FunnelCall<Op>("metrics",new{metric="CustomEventCount",granularity="OneDay",breakdown=new[]{"CustomField1"},filter=new[]{new{dimension="CustomEventName",values=new[]{"BPError"},operation="In"}},startTime=Stamp(end.AddDays(-8)),endTime=Stamp(end)},ct);
   ct.ThrowIfCancellationRequested();
   errorTrends.Clear();
   foreach(var s in res.response.values??new Series[0]){
    if(s.breakdowns==null||s.breakdowns.Length==0)continue;
    var line=ErrorJump(Label(s),(s.dataPoints??new PointData[0]).Where(p=>p.status!="NotStatisticallySignificant").Select(p=>new PointData{time=p.time.ToUniversalTime(),value=p.value}).ToList());
    if(line==null)continue;
    errorTrends.Add(line);
    if(errorAlerted.Add(line))Alert("Hausse d’erreurs",line);}
  }catch{if(ct.IsCancellationRequested)return;}}

 // ───── Résumé quotidien sur Discord ─────

 static bool Setting(string name){return Recall<string>(name)=="on";}
 static void SetSetting(string name,bool on){try{Keep(name,on?"on":"");}catch{}}
 static bool QuietNow(){var h=DateTime.Now.Hour;return Setting("quiet-hours")&&(h>=22||h<8);}

 void MorningSummary(){
  #if !TEST
  if(demo||desk==null||DateTime.Now.Hour<8||!Setting("discord-summary"))return;
  var hook=Webhook();if(hook==null)return;
  var mark="summary-"+(key==""?"public-":"private-")+id;
  var today=DateTime.Now.ToString("yyyy-MM-dd");
  if(Recall<string>(mark)==today)return;
  try{Keep(mark,today);}catch{return;}
  var name=game!=null&&!String.IsNullOrEmpty(game.name)?game.name:"Univers "+id;
  var sending=PostDiscord(hook,"**Résumé du jour** · "+name+"\n"+LocalReport());
  #endif
 }

 // ───── Comparer deux périodes ─────

 DateTime periodA=DateTime.UtcNow.Date.AddDays(-14),periodB=DateTime.UtcNow.Date.AddDays(-7);
 int periodLen=7;

 // Moyennes quotidiennes archivées sur ce PC (365 jours) ; une période doit être couverte à 70 % au moins.
 IEnumerable<string> ComparePeriods(DateTime a,DateTime b,int len){
  foreach(var r in CompareRows(a,b,len))yield return r.Item1+"     "+r.Item2+"   →   "+r.Item3+"     "+r.Item4;}
 // Ligne de comparaison : indicateur, moyenne A, moyenne B, écart, sens (1 mieux, -1 moins bien, 0 stable).
 IEnumerable<Tuple<string,string,string,string,int>> CompareRows(DateTime a,DateTime b,int len){
  for(int k=0;k<12;k++){
   var m=metrics[k];var left=new List<double>();var right=new List<double>();
   for(int j=0;j<len;j++){
    double n;
    if(desk.history.TryGetValue(DateKey(a.AddDays(j))+"/"+k,out n))left.Add(n);
    if(desk.history.TryGetValue(DateKey(b.AddDays(j))+"/"+k,out n))right.Add(n);}
   if(left.Count<Math.Ceiling(len*.7)||right.Count<Math.Ceiling(len*.7))continue;
   double x=left.Average(),y=right.Average();
   if(m.unit!=" %"&&Math.Max(x,y)>=100){x=Math.Round(x);y=Math.Round(y);}
   var delta=m.unit==" %"?((y-x)*100).ToString("+0.0;-0.0;0.0",CultureInfo.GetCultureInfo("fr-FR"))+" pts":x>0?(y>=x?"+":"")+Num(y/x-1," %"):"";
   double change=m.unit==" %"?(y-x)*100:x>0?(y/x-1)*100:0;int sense=Math.Abs(change)<.5?0:(change>0)==(m.code!="ClientCrashCount")?1:-1;
   yield return Tuple.Create(m.label,Num(x,m.unit),Num(y,m.unit),delta,sense);}}

 FrameworkElement PeriodView(){
  var v=V(T("Comparer deux périodes",22,white,true),Gap(6),T("Moyennes quotidiennes archivées sur ce PC. Compare par exemple cette semaine à la même semaine du mois dernier.",13,muted),Gap());
  Func<DateTime,Action<DateTime>,DatePicker> picker=(value,set)=>{
   var p=new DatePicker{SelectedDate=value,DisplayDateEnd=DateTime.UtcNow.Date.AddDays(-1),Padding=new Thickness(6)};
   p.SelectedDateChanged+=delegate{if(p.SelectedDate.HasValue){set(DateTime.SpecifyKind(p.SelectedDate.Value.Date,DateTimeKind.Utc));Draw();}};return p;};
  var lengths=new[]{7,14,30};
  var len=Choose(lengths.Select(n=>n+" jours"),Array.IndexOf(lengths,periodLen),i=>{periodLen=lengths[i];Draw();});
  v.Children.Add(Box(Tiles(Compact()?1:3,V(T("Période A   ·   début",13,muted),Gap(6),picker(periodA,d=>periodA=d)),V(T("Période B   ·   début",13,muted),Gap(6),picker(periodB,d=>periodB=d)),V(T("Durée",13,muted),Gap(6),len))));
  v.Children.Add(Gap());
  var title="A : "+periodA.ToString("dd MMM")+" → "+periodA.AddDays(periodLen-1).ToString("dd MMM")+"     B : "+periodB.ToString("dd MMM")+" → "+periodB.AddDays(periodLen-1).ToString("dd MMM");
  var rows=CompareRows(periodA,periodB,periodLen).ToList();
  if(rows.Count==0)v.Children.Add(Listing(title,new string[0],"Pas assez de jours archivés sur l’une des deux périodes. L’historique se remplit à chaque ouverture de Brique Pulse."));
  else{
   var g=new Grid();
   foreach(var w in new[]{2.2,1,1,1})g.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(w,GridUnitType.Star)});
   Action<int,int,UIElement> put=(r,c,e)=>{Grid.SetRow(e,r);Grid.SetColumn(e,c);g.Children.Add(e);};
   g.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
   var heads=new[]{"Indicateur","Période A","Période B","Écart"};
   for(int c=0;c<4;c++){var h=Caption(heads[c]);h.Margin=new Thickness(0,0,0,10);if(c>0)h.HorizontalAlignment=HorizontalAlignment.Right;put(0,c,h);}
   int i=1;
   foreach(var r in rows){
    g.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
    var line=new Border{BorderBrush=B(edge),BorderThickness=new Thickness(0,1,0,0)};Grid.SetColumnSpan(line,4);put(i,0,line);
    var name=T(r.Item1,14,white);name.Margin=new Thickness(0,11,0,11);name.VerticalAlignment=VerticalAlignment.Center;put(i,0,name);
    var left=Big(r.Item2,15,muted);left.FontWeight=FontWeights.Normal;left.HorizontalAlignment=HorizontalAlignment.Right;left.VerticalAlignment=VerticalAlignment.Center;put(i,1,left);
    var right=Big(r.Item3,15,white);right.HorizontalAlignment=HorizontalAlignment.Right;right.VerticalAlignment=VerticalAlignment.Center;put(i,2,right);
    if(r.Item4!="")put(i,3,Pill(r.Item4,r.Item5>0?green:r.Item5<0?red:muted));
    i++;}
   v.Children.Add(Box(V(T(title,15,white,true),Gap(14),g)));}
  v.Children.Add(Gap(6));v.Children.Add(T("Une différence entre deux périodes peut venir des vacances, d’un événement Roblox ou d’une mise à jour : vérifie le contexte avant de conclure.",12,muted));
  return v;}

 // ───── Heures de pointe ─────

 static readonly string[] DayNames={"lundi","mardi","mercredi","jeudi","vendredi","samedi","dimanche"};
 string hourMark="";

 // Moyenne des joueurs en ligne par heure locale, relevée tant que l’application est ouverte.
 void RecordHour(double online){
  if(desk==null||demo)return;
  var slot=DateTime.Now.ToString("yyyy-MM-dd'T'HH",CultureInfo.InvariantCulture);
  double avg;int n;
  desk.hourly.TryGetValue(slot,out avg);desk.hourlyN.TryGetValue(slot,out n);
  desk.hourly[slot]=(avg*n+online)/(n+1);desk.hourlyN[slot]=n+1;
  if(slot!=hourMark){
   hourMark=slot;
   var limit=DateTime.Now.AddDays(-35).ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);
   foreach(var k in desk.hourly.Keys.Where(k=>String.CompareOrdinal(k,limit)<0).ToArray()){desk.hourly.Remove(k);desk.hourlyN.Remove(k);}
   StoreDesk();}}

 double?[,] PeakGrid(){
  var sums=new double[7,24];var counts=new int[7,24];
  var limit=DateTime.Now.AddDays(-28).ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);
  foreach(var pair in desk.hourly){
   if(String.CompareOrdinal(pair.Key,limit)<0)continue;
   DateTime at;
   if(!DateTime.TryParseExact(pair.Key,"yyyy-MM-dd'T'HH",CultureInfo.InvariantCulture,DateTimeStyles.None,out at))continue;
   int d=((int)at.DayOfWeek+6)%7;sums[d,at.Hour]+=pair.Value;counts[d,at.Hour]++;}
  var grid=new double?[7,24];
  for(int d=0;d<7;d++)for(int h=0;h<24;h++)if(counts[d,h]>0)grid[d,h]=sums[d,h]/counts[d,h];
  return grid;}

 FrameworkElement PeakView(){
  var grid=PeakGrid();double max=1;int bd=-1,bh=-1;
  for(int d=0;d<7;d++)for(int h=0;h<24;h++)if(grid[d,h].HasValue&&grid[d,h].Value>=max){max=grid[d,h].Value;bd=d;bh=h;}
  var g=new Grid();
  for(int h=0;h<=24;h++)g.ColumnDefinitions.Add(new ColumnDefinition{Width=h==0?new GridLength(46):new GridLength(1,GridUnitType.Star)});
  for(int d=0;d<=7;d++)g.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
  for(int h=0;h<24;h+=3){var t=T(h+" h",11,muted);Grid.SetColumn(t,h+1);Grid.SetColumnSpan(t,3);g.Children.Add(t);}
  for(int d=0;d<7;d++){
   var name=T(DayNames[d].Substring(0,3),12,muted);Grid.SetRow(name,d+1);g.Children.Add(name);
   for(int h=0;h<24;h++){
    var value=grid[d,h];
    var cell=new Border{Height=20,Margin=new Thickness(1),CornerRadius=new CornerRadius(3),
     Background=value.HasValue?(Brush)new SolidColorBrush(C(blue)){Opacity=.12+.88*value.Value/max}:B(bg),
     ToolTip=DayNames[d]+" "+h+" h   ·   "+(value.HasValue?Num(Math.Round(value.Value))+" joueurs en moyenne":"pas de relevé")};
    Grid.SetRow(cell,d+1);Grid.SetColumn(cell,h+1);g.Children.Add(cell);}}
  var best=bd<0?"Pas encore de relevé : laisse Brique Pulse ouvert (même réduit) pour remplir la grille.":"Pic habituel : "+DayNames[bd]+" vers "+bh+" h, environ "+Num(Math.Round(max))+" joueurs. Publie tes mises à jour et événements juste avant.";
  return Box(V(T("Heures de pointe   ·   28 derniers jours, heure locale",17,white,true),Gap(6),T(best,14,blue),Gap(),g,Gap(8),
   T("Mesuré uniquement quand Brique Pulse est ouvert : les heures sans relevé restent vides.",12,muted)));}

 void DemoPeaks(){
  var start=DateTime.Now.Date.AddDays(-27);
  for(int i=0;i<28*24;i++){
   var at=start.AddHours(i);if(at>DateTime.Now)break;
   double weekend=at.DayOfWeek==DayOfWeek.Saturday||at.DayOfWeek==DayOfWeek.Sunday?1.45:1;
   double curve=Math.Max(.08,Math.Sin(Math.PI*Math.Max(0,at.Hour-6)/18.0));
   var slot=at.ToString("yyyy-MM-dd'T'HH",CultureInfo.InvariantCulture);
   desk.hourly[slot]=Math.Round(360*curve*weekend);desk.hourlyN[slot]=1;}}

 // ───── Tests A/B : la différence est-elle fiable ? ─────

 static double Phi(double z){
  // Approximation d’Abramowitz et Stegun (7.1.26), précise à 1e-7 près.
  double t=1/(1+.3275911*Math.Abs(z)/Math.Sqrt(2));
  double erf=1-t*(.254829592+t*(-.284496736+t*(1.421413741+t*(-1.453152027+t*1.061405429))))*Math.Exp(-z*z/2);
  return .5*(1+Math.Sign(z)*erf);}

 static string Verdict(double sa,double na,double sb,double nb){
  if(na<30||nb<30)return "Pas assez de joueurs exposés pour conclure (30 au minimum par variante).";
  double pa=sa/na,pb=sb/nb,pool=(sa+sb)/(na+nb);
  double se=Math.Sqrt(pool*(1-pool)*(1/na+1/nb));
  if(se==0)return "Les deux variantes donnent exactement le même résultat.";
  double z=(pb-pa)/se,p=2*(1-Phi(Math.Abs(z)));
  var gap=((pb-pa)*100).ToString("+0.0;-0.0;0.0",CultureInfo.GetCultureInfo("fr-FR"))+" pts";
  var ps=p<.001?"< 0,001":"= "+p.ToString("0.000",CultureInfo.GetCultureInfo("fr-FR"));
  if(p<.05)return "Écart probablement réel : la variante "+(pb>pa?"B":"A")+" fait mieux ("+gap+" pour B, p "+ps+", confiance 95 %).";
  double diff=Math.Abs(pb-pa);
  if(diff<.0001)return "Aucun écart mesurable entre A et B pour l’instant (p "+ps+").";
  double need=Math.Pow(1.96+.84,2)*(pa*(1-pa)+pb*(1-pb))/(diff*diff);
  return "Pas encore concluant ("+gap+" pour B, p "+ps+"). Si cet écart se confirme, il faudrait environ "+Num(Math.Ceiling(need))+" joueurs par variante.";}

 string TrialVerdict(){
  Dictionary<string,double> seen,won;double na,nb,sa,sb;
  if(!custom.TryGetValue("BPExposure",out seen)||!custom.TryGetValue("BPSuccess",out won))return null;
  if(!seen.TryGetValue("A",out na)||!seen.TryGetValue("B",out nb))return null;
  won.TryGetValue("A",out sa);won.TryGetValue("B",out sb);
  return Verdict(sa,na,sb,nb);}

 // ───── Recherche rapide (Ctrl+K) ─────

 bool inDashboard;

 void QuickSearch(){
  if(!inDashboard)return;
  var actions=new List<Tuple<string,Action>>();
  foreach(var group in Sections())foreach(var p in group.Item3.Where(Available)){var k=p;actions.Add(Tuple.Create(group.Item1+"  ›  "+PageNames[k],(Action)(()=>Open(k))));}
  actions.Add(Tuple.Create("Exporter le rapport",(Action)ExportReport));
  actions.Add(Tuple.Create("Exporter les données (CSV)",(Action)Export));
  actions.Add(Tuple.Create("Suivre un autre jeu",(Action)(()=>new Pulse().Show())));
  actions.Add(Tuple.Create("Installer le plugin Roblox Studio",(Action)SavePlugin));
  actions.Add(Tuple.Create("Mises à jour et versions",(Action)ReleasePage));
  actions.Add(Tuple.Create("Changer de jeu",(Action)Login));
  var win=new Window{Owner=this,Title="Rechercher",Width=520,Height=430,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=B(bg),WindowStyle=WindowStyle.ToolWindow,ShowInTaskbar=false};
  var box=Field("");box.FontSize=16;
  var list=new ListBox{Background=B(panel),Foreground=B(white),BorderBrush=B(edge),Margin=new Thickness(0,10,0,0),FontSize=14,Height=300};
  Action fill=()=>{
   var cmp=CultureInfo.GetCultureInfo("fr-FR").CompareInfo;
   list.ItemsSource=actions.Where(a=>box.Text.Trim()==""||cmp.IndexOf(a.Item1,box.Text.Trim(),CompareOptions.IgnoreCase|CompareOptions.IgnoreNonSpace)>=0).Select(a=>a.Item1).ToList();
   if(list.Items.Count>0)list.SelectedIndex=0;};
  Action run=()=>{var label=list.SelectedItem as string;if(label==null)return;win.Close();actions.First(a=>a.Item1==label).Item2();};
  box.TextChanged+=delegate{fill();};
  win.PreviewKeyDown+=(s,e)=>{
   if(e.Key==System.Windows.Input.Key.Escape){win.Close();e.Handled=true;}
   else if(e.Key==System.Windows.Input.Key.Enter){run();e.Handled=true;}
   else if(e.Key==System.Windows.Input.Key.Down&&list.SelectedIndex<list.Items.Count-1){list.SelectedIndex++;e.Handled=true;}
   else if(e.Key==System.Windows.Input.Key.Up&&list.SelectedIndex>0){list.SelectedIndex--;e.Handled=true;}};
  list.MouseDoubleClick+=delegate{run();};
  fill();
  win.Content=V(T("Tape le nom d’une page ou d’une action",13,muted),Gap(8),box,list);((FrameworkElement)win.Content).Margin=new Thickness(16);
  win.Loaded+=delegate{box.Focus();};
  win.ShowDialog();}

 // ───── Rapport automatique chaque semaine ─────

 void WeeklyReport(){
  #if !TEST
  if(demo||!PrivateGame()||metrics[0].points.Count==0)return;
  var folder=Recall<string>("report-folder");
  if(String.IsNullOrEmpty(folder)||!Directory.Exists(folder))return;
  var mark="report-week-"+id;var last=Recall<string>(mark);DateTime previous;
  if(last!=null&&DateTime.TryParseExact(last,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out previous)&&(DateTime.Now.Date-previous).TotalDays<7)return;
  try{
   File.WriteAllText(Path.Combine(folder,"Rapport-Brique-"+id+"-"+DateTime.Now.ToString("yyyy-MM-dd")+".html"),ReportHtml(),new UTF8Encoding(false));
   Keep(mark,DateTime.Now.ToString("yyyy-MM-dd"));
   Toast("Brique Pulse • rapport de la semaine","Enregistré dans "+folder);
  }catch{}
  #endif
 }

 void ChooseReportFolder(){
  var current=Recall<string>("report-folder");
  if(!String.IsNullOrEmpty(current)){
   if(MessageBox.Show("Le rapport est enregistré chaque semaine dans :\n"+current+"\n\nArrêter le rapport automatique ?","Rapport automatique",MessageBoxButton.YesNo)==MessageBoxResult.Yes)try{Keep("report-folder","");}catch{}
   return;}
  using(var dialog=new System.Windows.Forms.FolderBrowserDialog{Description="Dossier où enregistrer le rapport chaque semaine (Brique Pulse doit être ouvert)"}){
   if(dialog.ShowDialog()!=System.Windows.Forms.DialogResult.OK)return;
   try{Keep("report-folder",dialog.SelectedPath);WeeklyReport();
    MessageBox.Show("Un rapport sera enregistré chaque semaine dans ce dossier, à la première actualisation quand Brique Pulse est ouvert.","Rapport automatique");}
   catch{MessageBox.Show("Enregistrement local indisponible.");}}}

}
