using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
public partial class Pulse {

 // Alertes : notification Windows et, si configuré, message sur un salon Discord.
 // Elles fonctionnent tant que Brique Pulse est ouvert (fenêtre ou zone de notification).

 const string WebhookName="discord-webhook";
 DateTime liveAlertAt=DateTime.MinValue;

 static bool ValidWebhook(string url){
  return url!=null&&Regex.IsMatch(url,@"^https://(?:(?:ptb|canary)\.)?discord(?:app)?\.com/api/webhooks/[0-9]{5,25}/[A-Za-z0-9_-]{20,120}$");}
 static string Webhook(){var url=Recall<string>(WebhookName);return ValidWebhook(url)?url:null;}

 static async Task<bool> PostDiscord(string url,string text){
  try{
   if(text.Length>1900)text=text.Substring(0,1900)+"…";
   // allowed_mentions vide : un nom de jeu ou de version ne peut jamais déclencher @everyone.
   var body=Json().Serialize(new{username="Brique Pulse",content=text,allowed_mentions=new{parse=new string[0]}});
   using(var content=new StringContent(body,Encoding.UTF8,"application/json"))
   using(var res=await http.PostAsync(url,content))return res.IsSuccessStatusCode;
  }catch{return false;}}

 static void Toast(string title,string text){
  #if !TEST
  try{
   var icon=new System.Windows.Forms.NotifyIcon{Icon=System.Drawing.SystemIcons.Information,Visible=true};
   icon.ShowBalloonTip(6000,title,text.Length>250?text.Substring(0,250)+"…":text,System.Windows.Forms.ToolTipIcon.Info);
   var delay=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(9)};
   delay.Tick+=delegate{delay.Stop();icon.Dispose();};delay.Start();}catch{}
  #endif
 }

 // Heures calmes (22 h – 8 h, si activées) : seules les alertes urgentes passent.
 void Alert(string title,string text,bool urgent=false){
  if(demo||(!urgent&&QuietNow()))return;
  var subject=GameName();
  Toast("Brique Pulse • "+title,subject+"\n"+text);
  #if !TEST
  var hook=Webhook();
  if(hook!=null){var sending=PostDiscord(hook,"**"+title+"** · "+subject+"\n"+text);}
  #endif
 }

 // Chute brutale en direct : dernière mesure au moins 30 % sous la médiane relevée entre 10 et 60 minutes plus tôt.
 // Ignorée sous 20 joueurs, où quelques départs suffisent à créer un faux signal.
 static string LiveDrop(IList<Tick> ticks){double baseline;return LiveDrop(ticks,out baseline);}
 // baseline : médiane des relevés pris entre 10 et 60 minutes avant le dernier (0 si la chute n’est pas retenue).
 static string LiveDrop(IList<Tick> ticks,out double baseline){
  baseline=0;
  if(ticks.Count<6)return null;
  var now=ticks[ticks.Count-1];
  var prior=ticks.Where(t=>t.stamp<=now.stamp.AddMinutes(-10)&&t.stamp>=now.stamp.AddMinutes(-60)).Select(t=>t.value).ToList();
  if(prior.Count<5)return null;
  var median=Median(prior);
  if(median<20||now.value>median*.7)return null;
  baseline=median;
  return "Chute de joueurs en direct : "+Num(now.value)+" en ligne contre "+Num(median)+" en médiane sur l’heure précédente ("+Num(now.value/median-1," %")+").";}

 void CheckLive(){
  if(demo||DateTime.UtcNow-liveAlertAt<TimeSpan.FromMinutes(30))return;
  double baseline;var text=LiveDrop(pulses,out baseline);
  if(text==null)return;
  bool severe=pulses[pulses.Count-1].value<=baseline*.5;
  liveAlertAt=DateTime.UtcNow;Alert(severe?"Chute grave de joueurs":"Chute de joueurs",text,severe);}

 static string GoalTag(Goal g){return g.metric+(g.lower?"≤":"≥")+g.target.ToString(CultureInfo.InvariantCulture);}

 // Une seule alerte par objectif : un seuil qui oscille ne renvoie pas de message à chaque relevé.
 void CheckGoals(){
  if(desk==null||demo)return;
  var tags=desk.goals.Select(GoalTag).ToList();
  bool changed=desk.reached.RemoveAll(t=>!tags.Contains(t))>0;
  foreach(var g in desk.goals){
   var v=GoalValue(g.metric);
   if(!v.HasValue||!(g.lower?v<=g.target:v>=g.target))continue;
   var tag=GoalTag(g);
   if(desk.reached.Contains(tag))continue;
   desk.reached.Add(tag);changed=true;
   Alert("Objectif atteint",GoalText(g));}
  if(changed)StoreDesk();}

 FrameworkElement AlertSettings(){
  var v=V(T("Alertes",20,white,true),Gap(6),
   T("Tant que Brique Pulse est ouvert, même réduit dans la zone de notification, tu es prévenu par Windows en cas de chute brutale de joueurs en direct (−30 % face à l’heure précédente), de variation quotidienne d’au moins 20 % ou d’objectif atteint.",13,muted),Gap());
  bool linked=Webhook()!=null;
  var status=T(linked?"Discord : alertes envoyées sur ton salon":"Discord : non configuré",14,linked?green:muted,true);
  var input=new PasswordBox{MaxLength=300};
  var msg=T("",13,orange);
  var save=Btn("Enregistrer",()=>{
   var url=input.Password.Trim();input.Clear();
   if(!ValidWebhook(url)){msg.Text="Adresse invalide. Copie l’URL du webhook depuis Discord : Paramètres du salon > Intégrations > Webhooks.";return;}
   try{Keep(WebhookName,url);msg.Text="";status.Text="Discord : alertes envoyées sur ton salon";status.Foreground=B(green);}
   catch{msg.Text="Enregistrement local indisponible.";}},true);
  var test=Btn("Envoyer un test",async()=>{
   var hook=Webhook();if(hook==null){msg.Text="Enregistre d’abord l’adresse du webhook.";return;}
   msg.Text="Envoi…";
   msg.Text=await PostDiscord(hook,"Test de Brique Pulse : les alertes arriveront sur ce salon.")?"Message envoyé. Vérifie ton salon Discord.":"Discord a refusé le message. Vérifie que le webhook existe encore.";});
  var remove=Btn("Retirer",()=>{try{Keep(WebhookName,"");}catch{}status.Text="Discord : non configuré";status.Foreground=B(muted);msg.Text="";});
  v.Children.Add(status);v.Children.Add(Gap(8));
  v.Children.Add(T("Adresse du webhook Discord",14,white,true));v.Children.Add(Gap(6));
  v.Children.Add(Row(input,H(Gap(6),save)));v.Children.Add(Gap(8));
  v.Children.Add(H(test,Gap(6),remove));v.Children.Add(msg);v.Children.Add(Gap(8));
  Func<string,string,CheckBox> option=(name,label)=>{
   var c=new CheckBox{IsChecked=Setting(name),Content=T(label,14,white),Margin=new Thickness(0,4,0,4)};
   c.Click+=delegate{SetSetting(name,c.IsChecked==true);};return c;};
  v.Children.Add(option("quiet-hours","Heures calmes de 22 h à 8 h : seules les chutes graves (−50 %) sont signalées"));
  v.Children.Add(option("discord-summary","Résumé quotidien sur Discord, à partir de 8 h, quand Brique Pulse est ouvert"));
  v.Children.Add(AutostartOption());
  v.Children.Add(Gap(8));
  v.Children.Add(T("Le message contient le nom du jeu et les chiffres de l’alerte. L’adresse du webhook est chiffrée sur ce PC : garde-la privée, elle permet d’écrire sur ton salon.",12,muted));
  return Box(v);}

 // ---------- Alertes sur les statistiques du jour (économie, nouveaux joueurs) ----------

 readonly HashSet<string> statAlerted=new HashSet<string>();

 // Monnaie du jeu : alerte si les joueurs dépensent moins de 30 % ou plus de 150 % de ce qu’ils gagnent sur 7 jours.
 static string EconomyAlert(Economy e){
  double earned=Sum(e.earned,7,0),spent=Sum(e.spent,7,0);
  if(earned<1000)return null;
  double ratio=spent/earned;
  if(ratio<.3)return e.currency+" : les joueurs ne dépensent que "+Num(ratio," %")+" de ce qu’ils gagnent sur 7 jours. La monnaie s’accumule.";
  if(ratio>1.5)return e.currency+" : les joueurs dépensent "+Num(ratio," %")+" de ce qu’ils gagnent sur 7 jours. Leurs réserves fondent.";
  return null;}

 // Nouveaux joueurs : dernier jour au moins 30 % sous la moyenne des 7 jours précédents (20 nouveaux par jour minimum).
 static string NewcomerDrop(IList<PointData> daily){
  var pts=daily.Where(p=>p.value.HasValue).OrderBy(p=>p.time).ToList();
  if(pts.Count<8)return null;
  var last=pts[pts.Count-1];
  double mean=pts.Skip(pts.Count-8).Take(7).Average(p=>p.value.Value);
  if(mean<20||last.value.Value>mean*.7)return null;
  return Num(last.value.Value)+" nouveaux joueurs le "+Day(last)+" contre "+Num(mean)+" par jour en moyenne la semaine d’avant ("+Change(last.value.Value,mean)+").";}

 void CheckStats(){
  if(demo||desk==null)return;
  var day=id+"/"+DateTime.UtcNow.ToString("yyyy-MM-dd")+"/";
  foreach(var e in economies){
   var text=EconomyAlert(e);
   // Une fois par semaine et par monnaie : un déséquilibre dure, inutile de le répéter chaque jour.
   if(text!=null&&statAlerted.Add(id+"/eco/"+e.currency+"/"+CultureInfo.InvariantCulture.Calendar.GetWeekOfYear(DateTime.UtcNow,CalendarWeekRule.FirstFourDayWeek,DayOfWeek.Monday)))Alert("Économie déséquilibrée",text);}
  var drop=NewcomerDrop(newDaily);
  if(drop!=null&&statAlerted.Add(day+"new"))Alert("Moins de nouveaux joueurs",drop);}

 // ---------- Prévision d’objectif ----------

 // Pente des 14 dernières mesures (moindres carrés, par jour). Renvoie null si la tendance ne permet pas de conclure.
 static string Forecast(IList<PointData> points,double target,bool lower,double scale){
  var pts=points.Where(p=>p.value.HasValue).OrderBy(p=>p.time).ToList();
  if(pts.Count<7)return null;
  pts=pts.Skip(Math.Max(0,pts.Count-14)).ToList();
  var t0=pts[0].time;
  var xs=pts.Select(p=>(p.time-t0).TotalDays).ToList();var ys=pts.Select(p=>p.value.Value*scale).ToList();
  double mx=xs.Average(),my=ys.Average(),sxx=0,sxy=0;
  for(int i=0;i<xs.Count;i++){sxx+=(xs[i]-mx)*(xs[i]-mx);sxy+=(xs[i]-mx)*(ys[i]-my);}
  if(sxx<=0)return null;
  double slope=sxy/sxx,now=ys[ys.Count-1];
  if(lower?now<=target:now>=target)return null;
  double gap=target-now;
  if(Math.Abs(slope)<1e-9||Math.Sign(slope)!=Math.Sign(gap))return "Tendance des 14 derniers jours : tu t’en éloignes.";
  double days=gap/slope;
  if(days>365)return "À ce rythme, plus d’un an.";
  var when=pts[pts.Count-1].time.AddDays(Math.Ceiling(days));
  return "À ce rythme : atteint vers le "+when.ToString("d MMMM",fr)+" (≈ "+Math.Ceiling(days)+" j).";}

 string GoalForecast(Goal g){
  if(g.metric>=12||g.metric>=metrics.Length)return null;
  var m=metrics[g.metric];if(m.err!=null)return null;
  return Forecast(m.points.Where(x=>x.time<DateTime.UtcNow.Date.AddDays(-Lag(m))).ToList(),g.target,g.lower,m.unit==" %"?100:1);}

 // ---------- Démarrage avec Windows ----------

 const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
 #if TEST
 static string fakeAutostart;
 #endif
 static string AutostartCommand(){return "\""+typeof(Pulse).Assembly.Location+"\" --tray";}
 static string ReadAutostart(){
  #if TEST
  return fakeAutostart;
  #else
  try{using(var k=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKey))return k==null?null:k.GetValue("BriquePulse") as string;}catch{return null;}
  #endif
 }
 static void WriteAutostart(bool on){
  #if TEST
  fakeAutostart=on?AutostartCommand():null;
  #else
  using(var k=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RunKey)){if(on)k.SetValue("BriquePulse",AutostartCommand());else k.DeleteValue("BriquePulse",false);}
  #endif
 }
 // Après une mise à jour, le démarrage automatique suit la nouvelle version au lieu de relancer l’ancienne.
 static void SyncAutostart(){var cmd=ReadAutostart();if(cmd!=null&&cmd!=AutostartCommand())try{WriteAutostart(true);}catch{}}

 FrameworkElement AutostartOption(){
  var c=new CheckBox{IsChecked=ReadAutostart()!=null,Content=T("Démarrer avec Windows, réduit dans la zone de notification : les alertes arrivent sans ouvrir l’appli",14,white),Margin=new Thickness(0,4,0,4)};
  c.Click+=delegate{try{WriteAutostart(c.IsChecked==true);}catch{c.IsChecked=ReadAutostart()!=null;}};
  return c;}

}
