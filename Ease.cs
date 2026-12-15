using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
public partial class Pulse {

 // Facilité d’utilisation : étapes de démarrage, résumé en phrases simples,
 // explication de chaque indicateur et retour sur la dernière page consultée.

 // ---------- Démarrage ----------

 class StartStep { public string label,hint,button; public bool done,optional; public Action act; }

 List<StartStep> StartSteps(){
  bool plugin=custom.Values.Any(d=>d.Count>0)||eventCounts.Count>0||levelsAll.Count>0||economies.Count>0;
  return new List<StartStep>{
   new StartStep{label="Autoriser l’accès aux statistiques",hint="Rétention, revenus, événements : il faut l’accord de ton compte Roblox.",done=key!=""||demo,button="Autoriser",
    act=()=>{var chosen=new Shortcut{uid=id,title=GameName()};Login();Private(chosen);}},
   new StartStep{label="Installer le plugin dans Roblox Studio",hint="Il ajoute le module de mesure à ton jeu. Coche dès que les premières données arrivent (le lendemain de la publication).",done=plugin,button="Installer le plugin",act=SavePlugin},
   new StartStep{label="Envoyer tes propres événements",hint="Pulse.Event(player, \"Code\") dans un script serveur. Le bouton « Détecter dans mes scripts » du plugin trouve les codes.",done=eventCounts.Count>0,button="Voir Événements",act=()=>Open(17)},
   new StartStep{label="Fixer un objectif",hint="Par exemple 500 joueurs actifs par jour : l’appli te prévient quand il est atteint.",done=desk!=null&&desk.goals.Count>0,button="Fixer un objectif",act=()=>Open(13)},
   new StartStep{label="Recevoir les alertes sur Discord",hint="Facultatif : chute de joueurs, objectif atteint, résumé du matin.",done=Webhook()!=null,optional=true,button="Configurer",act=()=>Open(13)}};}

 FrameworkElement Checklist(){
  if(demo||desk==null||desk.hideStart)return null;
  var steps=StartSteps();int done=steps.Count(s=>s.done);
  if(steps.Where(s=>!s.optional).All(s=>s.done))return null;
  var v=V(Row(T("Pour bien démarrer   ·   "+done+" sur "+steps.Count,16,white,true),Btn("Masquer",()=>{desk.hideStart=true;StoreDesk();Draw();})),Bar((double)done/steps.Count,green),Gap(6));
  foreach(var s in steps){
   var st=s;v.Children.Add(Gap(12));
   var mark=new Border{Width=20,Height=20,CornerRadius=new CornerRadius(10),Background=B(st.done?green:bg),BorderBrush=B(st.done?green:edge),BorderThickness=new Thickness(1.5),
    Child=T(st.done?"✓":"",12,bg,true),Margin=new Thickness(0,0,12,0),VerticalAlignment=VerticalAlignment.Top};
   ((TextBlock)mark.Child).HorizontalAlignment=HorizontalAlignment.Center;
   var text=V(T(st.label+(st.optional?"   ·   facultatif":""),14,st.done?muted:white,!st.done),Gap(2),T(st.hint,12,muted));
   var line=new Grid();line.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});line.ColumnDefinitions.Add(new ColumnDefinition());line.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
   line.Children.Add(mark);Grid.SetColumn(text,1);line.Children.Add(text);
   if(!st.done){var b=Btn(st.button,st.act);b.Margin=new Thickness(12,0,0,0);b.VerticalAlignment=VerticalAlignment.Center;Grid.SetColumn(b,2);line.Children.Add(b);}
   v.Children.Add(line);}
  return Box(v);}

 // ---------- Ce qui a changé depuis hier ----------

 // Phrases simples : (texte, couleur). Indicateurs principaux qui bougent d’au moins 5 % (1 point pour un taux).
 List<Tuple<string,string>> SinceYesterday(){
  var lines=new List<Tuple<string,string>>();
  foreach(int k in new[]{0,1,2,3,6,7}){
   var m=metrics[k];var pts=m.points;if(pts.Count<2)continue;
   var a=pts[pts.Count-2];var b=pts[pts.Count-1];
   if(b.time-a.time!=TimeSpan.FromDays(1)||!a.value.HasValue||!b.value.HasValue)continue;
   double x=a.value.Value,y=b.value.Value;bool rate=m.unit==" %";
   if(rate?Math.Abs(y-x)<.01:x<=0||Math.Abs(y/x-1)<.05)continue;
   string move=rate?((y-x)*100).ToString("+0.0;-0.0",fr)+" point(s)":Change(y,x);
   lines.Add(Tuple.Create((y>x?"En hausse":"En baisse")+"   ·   "+m.label+" : "+Num(y,m.unit)+" le "+Day(b)+", "+move+" par rapport à la veille ("+Num(x,m.unit)+").",y>x?green:red));}
  foreach(var s in eventStats.Where(s=>s.shift!=null))lines.Add(Tuple.Create((s.drop?"En baisse":"En hausse")+"   ·   Événement "+s.shift,s.drop?red:green));
  if(newDaily.Count>=2){
   var a=newDaily[newDaily.Count-2];var b=newDaily[newDaily.Count-1];
   if(a.value>0&&Math.Abs(b.value.Value/a.value.Value-1)>=.15)lines.Add(Tuple.Create((b.value>a.value?"En hausse":"En baisse")+"   ·   Nouveaux joueurs : "+Num(b.value.Value)+" le "+Day(b)+", "+Change(b.value.Value,a.value.Value)+" par rapport à la veille.",b.value>a.value?green:red));}
  return lines;}

 FrameworkElement ChangesBox(){
  var lines=SinceYesterday();
  var v=V(T("Ce qui a changé depuis la veille",16,white,true),Gap(4),T("Dernier jour publié par Roblox, comparé au jour d’avant.",12,muted));
  if(lines.Count==0){v.Children.Add(Gap(10));v.Children.Add(T("Rien de notable : les indicateurs principaux bougent de moins de 5 %.",14,muted));}
  foreach(var l in lines.Take(6)){v.Children.Add(Gap(10));v.Children.Add(H(new System.Windows.Shapes.Ellipse{Width=7,Height=7,Fill=B(l.Item2),Margin=new Thickness(2,0,10,0)},T(l.Item1,14,white)));}
  return Box(v);}

 // ---------- Explications des indicateurs ----------

 string Meaning(Metric m){
  string what;
  switch(m.code){
   case "DailyActiveUsers":what=m.dim==null?"Joueurs différents venus dans la journée (jour UTC).":"Joueurs actifs de la journée, répartis par catégorie.";break;
   case "AveragePlayTimeMinutesPerDAU":what="Temps de jeu moyen d’un joueur actif sur la journée, toutes sessions confondues.";break;
   case "Visits":what="Sessions lancées dans la journée. Un joueur peut en lancer plusieurs.";break;
   case "ForwardD1Retention":what="Part des nouveaux joueurs d’un jour qui reviennent le lendemain. Le chiffre arrive avec un jour de décalage.";break;
   case "ForwardD7Retention":what="Part des nouveaux joueurs qui reviennent 7 jours après leur première visite.";break;
   case "ForwardD30Retention":what="Part des nouveaux joueurs qui reviennent 30 jours après leur première visite.";break;
   case "DailyRevenue":what="Robux gagnés dans la journée selon Roblox (passes, produits, abonnements).";break;
   case "PayingUsersCVR":what="Part des joueurs actifs qui ont acheté quelque chose dans la journée.";break;
   case "AverageRevenuePerPayingUser":what="Robux dépensés en moyenne par joueur payeur dans la journée.";break;
   case "ClientFpsAvg":what="Images par seconde chez les joueurs. En dessous de 30, le jeu paraît saccadé.";break;
   case "ServerFrameRateAvg":what="Fréquence des serveurs. Roblox vise 60 : une baisse durable signale des serveurs surchargés.";break;
   case "ClientCrashCount":what="Plantages chez les joueurs. Compare-le au nombre de joueurs actifs.";break;
   case "DailyCohortRetention":what="Part des joueurs de chaque jour d’arrivée encore présents après N jours.";break;
   default:return null;}
  var end=DateTime.UtcNow.Date;
  var month=m.points.Where(p=>p.time>=end.AddDays(-30)&&p.value.HasValue).Select(p=>p.value.Value).ToList();
  if(m.dim==null&&month.Count>=7)what+="\nTa moyenne sur 30 jours : "+Num(month.Average(),m.unit)+".";
  int k=Array.IndexOf(metrics,m);
  if(k>=0&&k<9)what+="\nLe Creator Hub compare ce chiffre à des jeux similaires (Analytics).";
  return what;}

 // ---------- Dernière page ----------

 void RememberPage(){if(desk==null||demo)return;desk.lastPage=page;desk.lastDays=days;StoreDesk();}
 void RestorePage(){
  if(desk==null||demo||page!=0||desk.lastPage<=0||desk.lastPage>=PageNames.Length||!Available(desk.lastPage))return;
  page=desk.lastPage;selected=page==5?9:Math.Max(0,(page-1)*3);if(desk.lastDays==7||desk.lastDays==30)days=desk.lastDays;}
}
