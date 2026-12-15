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
  var subject=game!=null&&!String.IsNullOrEmpty(game.name)?game.name:"Univers "+id;
  Toast("Brique Pulse • "+title,subject+"\n"+text);
  #if !TEST
  var hook=Webhook();
  if(hook!=null){var sending=PostDiscord(hook,"**"+title+"** · "+subject+"\n"+text);}
  #endif
 }

 // Chute brutale en direct : dernière mesure au moins 30 % sous la médiane relevée entre 10 et 60 minutes plus tôt.
 // Ignorée sous 20 joueurs, où quelques départs suffisent à créer un faux signal.
 static string LiveDrop(IList<Tick> ticks){
  if(ticks.Count<6)return null;
  var now=ticks[ticks.Count-1];
  var prior=ticks.Where(t=>t.stamp<=now.stamp.AddMinutes(-10)&&t.stamp>=now.stamp.AddMinutes(-60)).Select(t=>t.value).ToList();
  if(prior.Count<5)return null;
  var baseline=Median(prior);
  if(baseline<20||now.value>baseline*.7)return null;
  return "Chute de joueurs en direct : "+Num(now.value)+" en ligne contre "+Num(baseline)+" en médiane sur l’heure précédente ("+Num(now.value/baseline-1," %")+").";}

 void CheckLive(){
  if(demo||DateTime.UtcNow-liveAlertAt<TimeSpan.FromMinutes(30))return;
  var text=LiveDrop(pulses);
  if(text==null)return;
  var prior=pulses.Where(t=>t.stamp<=pulses.Last().stamp.AddMinutes(-10)&&t.stamp>=pulses.Last().stamp.AddMinutes(-60)).Select(t=>t.value).ToList();
  bool severe=prior.Count>0&&pulses.Last().value<=Median(prior)*.5;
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
  var status=T(Webhook()==null?"Discord : non configuré":"Discord : alertes envoyées sur ton salon",14,Webhook()==null?muted:green,true);
  var input=new PasswordBox{Background=B(bg),Foreground=B(white),CaretBrush=B(accent),BorderBrush=B(edge),Padding=new Thickness(10),MaxLength=300};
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
  v.Children.Add(Gap(8));
  v.Children.Add(T("Le message contient le nom du jeu et les chiffres de l’alerte. L’adresse du webhook est chiffrée sur ce PC : garde-la privée, elle permet d’écrire sur ton salon.",12,muted));
  return Box(v);}

}
