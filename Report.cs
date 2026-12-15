using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Windows;
public partial class Pulse {

 // Rapport HTML autonome (aucune ressource externe), lisible dans un navigateur, imprimable en PDF et facile à partager.
 // Il ne contient que des valeurs agrégées : jamais de clé, de jeton ni d’identifiant de joueur.

 static string Esc(string s){return WebUtility.HtmlEncode(s??"");}

 static string Section(string title,IEnumerable<string> rows,string empty){
  var list=rows.ToList();
  var b=new StringBuilder("<section><h2>"+Esc(title)+"</h2>");
  if(list.Count==0)b.Append("<p class=muted>"+Esc(empty)+"</p>");
  else{b.Append("<ul>");foreach(var r in list)b.Append("<li>"+Esc(r).Replace("\n","<br>")+"</li>");b.Append("</ul>");}
  return b.Append("</section>").ToString();}

 // Moyenne des 7 derniers jours publiés face aux 7 précédents.
 string MetricRows(){
  var b=new StringBuilder();
  foreach(var m in metrics.Take(12)){
   if(m.err!=null)continue;
   var pts=m.points.Where(p=>p.time<DateTime.UtcNow.Date.AddDays(-Lag(m))).OrderByDescending(p=>p.time).ToList();
   if(pts.Count==0)continue;
   var recent=pts.Take(7).ToList();var before=pts.Skip(7).Take(7).ToList();
   double a=recent.Average(p=>p.value.Value);
   string trend="—",css="";
   if(before.Count==7&&recent.Count==7){
    double c=before.Average(p=>p.value.Value);
    if(m.unit==" %"){trend=((a-c)*100).ToString("+0.0;-0.0;0.0",CultureInfo.GetCultureInfo("fr-FR"))+" pts";css=a>=c?"up":"down";}
    else if(c>0){trend=Num(a/c-1," %");if(a>=c)trend="+"+trend;css=a>=c?"up":"down";}
    if(m.code=="ClientCrashCount"&&css!="")css=css=="up"?"down":"up";}
   b.Append("<tr><td>"+Esc(m.label)+"</td><td>"+Esc(Format(pts[0],m))+"<span class=muted> · "+Esc(Day(pts[0]))+"</span></td><td>"+Esc(Num(a,m.unit))+"</td><td class="+css+">"+Esc(trend)+"</td></tr>");}
  return b.ToString();}

 string HeatTable(string code,string title,string rgb){
  if(!custom.ContainsKey(code)||custom[code].Count==0)return "";
  var data=custom[code];double max=Math.Max(1,data.Values.Max());
  var b=new StringBuilder("<div class=map><h3>"+Esc(title)+"</h3><table class=heat>");
  for(int z=0;z<8;z++){
   b.Append("<tr>");
   for(int x=0;x<8;x++){
    double n;bool found=data.TryGetValue(x+"_"+z,out n);
    var alpha=found?(.12+.88*Math.Sqrt(n/max)).ToString("0.00",CultureInfo.InvariantCulture):"0";
    b.Append("<td style=\"background:rgba("+rgb+","+alpha+")\" title=\"X "+x+" / Z "+z+" · "+(found?Esc(Num(n)):"—")+"\"></td>");}
   b.Append("</tr>");}
  return b.Append("</table><p class=muted>Maximum "+Esc(Num(max))+"</p></div>").ToString();}

 string FunnelHtml(){return FunnelHtml(funnels);}
 string FunnelHtml(IEnumerable<Funnel> list){
  var b=new StringBuilder();
  foreach(var f in list.Where(x=>x.steps.Count>0)){
   double top=Math.Max(1,f.steps.Max(s=>s.Item2));
   b.Append("<div class=funnel><h3>"+Esc(f.name)+"</h3><p class=warn>"+Esc(f.Loss())+"</p>");
   foreach(var s in f.steps)
    b.Append("<div class=step><span>"+Esc(s.Item1)+"</span><div class=bar><i style=\"width:"+(100*s.Item2/top).ToString("0.#",CultureInfo.InvariantCulture)+"%\"></i></div><b>"+Esc(Num(s.Item2))+"</b></div>");
   b.Append("</div>");}
  return b.ToString();}

 string ReportHtml(){
  var name=demo?"Démonstration (données fictives)":game!=null&&!String.IsNullOrEmpty(game.name)?game.name:"Univers "+id;
  var b=new StringBuilder();
  b.Append("<!DOCTYPE html><html lang=fr><head><meta charset=utf-8><meta name=viewport content=\"width=device-width,initial-scale=1\"><title>Rapport Brique Pulse · "+Esc(name)+"</title><style>");
  b.Append("body{font-family:'Segoe UI',system-ui,sans-serif;background:#101116;color:#F5F6FA;margin:0;padding:32px;line-height:1.45}main{max-width:980px;margin:auto}");
  b.Append("h1{margin:0 0 4px;font-size:30px}h2{font-size:19px;margin:0 0 10px;color:#60A6FF}h3{font-size:15px;margin:10px 0 6px}section{background:#191C24;border:1px solid #2B303D;border-radius:12px;padding:18px 20px;margin:14px 0}");
  b.Append(".muted{color:#A1A9BD;font-size:13px}.warn{color:#FF9657}.up{color:#4BD5A0}.down{color:#FF778B}table{border-collapse:collapse;width:100%}th,td{text-align:left;padding:7px 8px;border-bottom:1px solid #2B303D;font-size:14px}th{color:#A1A9BD;font-weight:600}");
  b.Append("ul{margin:0;padding-left:18px}li{margin:5px 0}.maps{display:flex;gap:24px;flex-wrap:wrap}.heat{width:auto}.heat td{width:30px;height:30px;border:2px solid #191C24;border-radius:5px;padding:0}");
  b.Append(".step{display:grid;grid-template-columns:180px 1fr 90px;gap:10px;align-items:center;margin:6px 0;font-size:14px}.bar{background:#101116;border-radius:5px;height:10px}.bar i{display:block;height:10px;border-radius:5px;background:#60A6FF}.step b{text-align:right}");
  b.Append("@media print{body{background:#fff;color:#000}section{background:#fff;border-color:#ccc}h2{color:#1a56b0}.muted{color:#555}}</style></head><body><main>");
  b.Append("<p class=muted>BRIQUE PULSE · RAPPORT</p><h1>"+Esc(name)+"</h1>");
  b.Append("<p class=muted>Généré le "+Esc(DateTime.Now.ToString("dd/MM/yyyy à HH:mm"))+" · données Roblox en UTC, publiées avec un délai · "+Esc(demo?"démonstration":key==""?"suivi public":"statistiques privées")+"</p>");
  if(game!=null)b.Append("<section><h2>En ce moment</h2><p>"+Esc(game.playing.HasValue?Num(game.playing.Value)+" joueurs en ligne":"Joueurs en ligne indisponibles")+(game.visits.HasValue?" · "+Esc(Num(game.visits.Value))+" visites cumulées":"")+(game.favoritedCount.HasValue?" · "+Esc(Num(game.favoritedCount.Value))+" favoris":"")+"</p></section>");
  var rows=PrivateGame()?MetricRows():"";
  if(rows!="")b.Append("<section><h2>Indicateurs</h2><table><tr><th>Mesure</th><th>Dernière valeur</th><th>Moyenne 7 j</th><th>Face aux 7 j précédents</th></tr>"+rows+"</table></section>");
  if(desk!=null){
   b.Append(Section("Points d’attention",Alerts().Concat(Outliers()),"Aucun écart important détecté sur les séries disponibles."));
   b.Append(Section("Objectifs",GoalLines(),"Aucun objectif défini."));}
  if(PrivateGame()){
   if(funnels.Count>0)b.Append("<section><h2>Parcours des joueurs · 7 jours</h2>"+FunnelHtml()+"</section>");
   b.Append(Section("Offres en jeu · conversion sur 7 jours",Offers(),"Aucune offre mesurée par le plugin."));
   var verdict=TrialVerdict();
   b.Append(Section("Tests A/B · 7 jours",verdict==null?Trial():Trial().Concat(new[]{verdict}),"Aucune variante mesurée."));
   var maps=HeatTable("BPZone","Fréquentation","70,152,255")+HeatTable("BPExit","Départs","255,123,83");
   if(maps!="")b.Append("<section><h2>Carte du jeu · 7 jours</h2><p class=muted>Grille X/Z de 8 × 8 cases réglée dans le plugin.</p><div class=maps>"+maps+"</div>"+Section("Zones où les joueurs quittent le plus",ZoneRisks(),"—").Replace("<section>","<div>").Replace("</section>","</div>")+"</section>");
   b.Append(Section("Événements · 7 jours",EventLines(),"Aucun événement Pulse.Event reçu."));
   var eventFunnels=SavedEventFunnels().Select(EventFunnel).ToList();
   if(eventFunnels.Count>0)b.Append("<section><h2>Entonnoirs d’événements · joueurs uniques sur 7 jours</h2><p class=muted>Approximation : Roblox ne donne pas l’ordre des actions d’un joueur.</p>"+FunnelHtml(eventFunnels)+"</section>");
   b.Append(Section("Erreurs signalées par le jeu · 7 jours",errorTrends.Concat(Lines("BPError")),"Aucun code d’erreur reçu."));
   if(desk!=null)b.Append(Section("Versions du jeu",VersionSummaries().Take(5),"Aucune version archivée."));}
  b.Append("<p class=muted>Les variations décrivent des corrélations, pas des causes. Vérifie les conclusions dans le Creator Dashboard avant de décider.</p></main></body></html>");
  return b.ToString();}

 void ExportReport(){
  var d=new Microsoft.Win32.SaveFileDialog{FileName="Rapport-Brique-"+(demo?"demo":id)+"-"+DateTime.Now.ToString("yyyy-MM-dd")+".html",Filter="Page web|*.html"};
  if(d.ShowDialog()!=true)return;
  try{File.WriteAllText(d.FileName,ReportHtml(),new UTF8Encoding(false));}
  catch{MessageBox.Show("Impossible d’enregistrer le rapport.");return;}
  try{Process.Start(new ProcessStartInfo(d.FileName){UseShellExecute=true});}catch{}}

}
