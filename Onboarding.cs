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

 const string AppPage="https://create.roblox.com/dashboard/credentials?activeTab=OAuthTab";
 const string KeyPage="https://create.roblox.com/dashboard/credentials?activeTab=ApiKeysTab";
 const string Creations="https://create.roblox.com/dashboard/creations";
 const string AnalyticsScope="universe.analytics:read";
 class Shortcut{public string uid{get;set;}public string title{get;set;}public bool personal{get;set;}}
 class SearchList{public Game[] data{get;set;}public string nextPageCursor{get;set;}}
 class GroupList{public Membership[] data{get;set;}}
 class Membership{public Game group{get;set;}}
 class UniverseInfo{public long universeId{get;set;}}
 static List<Shortcut> Recent(){return Recall<List<Shortcut>>("recent-games")??new List<Shortcut>();}
 static string ClientId(){
 using(var config=typeof(Pulse).Assembly.GetManifestResourceStream("RobloxClient.txt")){
 if(config!=null)using(var reader=new StreamReader(config)){
 var shared=reader.ReadToEnd().Trim();if(Regex.IsMatch(shared,"^[0-9]{1,40}$"))return shared;}}
 return Recall<string>("client-id")??account.client??"";}
 static bool ValidId(string value){return value!=null&&Regex.IsMatch(value,@"^[1-9][0-9]{0,18}$");}
 static string LinkPart(string raw){
 var match=Regex.Match(raw.Trim(),@"^https://(?:www\.)?roblox\.com/(?:[a-zA-Z-]+/)?games/([1-9][0-9]{0,18})(?:[/?#].*)?$",RegexOptions.IgnoreCase);
 return match.Success?match.Groups[1].Value:"";}
 static string UrlFor(Shortcut pick){return pick==null?Creations:Creations+"/experiences/"+pick.uid+"/overview";}
 static async Task<long> FindUser(string name,CancellationToken ct){
 var users=await Fetch<Games>("https://users.roblox.com/v1/usernames/users","",ct,Json().Serialize(new{usernames=new[]{name},excludeBannedUsers=true}));
 if(users.data==null||users.data.Length==0)throw new ApplicationException("Pseudo introuvable. Essaie le nom qui suit @ sur ton profil.");
 return users.data[0].id;}
 static Task<SearchList> FindGames(long creator,bool group,string cursor,CancellationToken ct){
 return Fetch<SearchList>("https://games.roblox.com/v2/"+(group?"groups/":"users/")+creator+"/games?accessFilter=Public&sortOrder=Desc&limit=10"+(String.IsNullOrEmpty(cursor)?"":"&cursor="+Uri.EscapeDataString(cursor)),"",ct);}
 static Task<GroupList> Memberships(long creator,CancellationToken ct){return Fetch<GroupList>("https://groups.roblox.com/v2/users/"+creator+"/groups/roles","",ct);}
 static string Friendly(Exception e){
 if(e is HttpListenerException)return "Le retour vers l’application est occupé. Ferme les autres fenêtres de connexion et réessaie.";
 if(e is ApplicationException)return e.Message;
 if(e is OperationCanceledException)return "La connexion a expiré. Tu peux réessayer.";
 return "Roblox ne répond pas. Vérifie ta connexion et réessaie.";}
 CancellationTokenSource flow;
 bool guided;
 #if !TEST
 Rect savedBounds;
 WindowState savedState;
 bool savedTop;
 #endif
 void Guide(bool enabled){
 if(enabled==guided)return;
 #if !TEST
 if(enabled){
 savedState=WindowState;savedTop=Topmost;var screen=SystemParameters.WorkArea;
 savedBounds=WindowState==WindowState.Normal?new Rect(Left,Top,Width,Height):RestoreBounds;
 WindowState=WindowState.Normal;MinWidth=405;MinHeight=420;
 Width=Math.Min(480,screen.Width*.45);Height=Math.Min(660,screen.Height-32);
 Left=screen.Right-Width-10;Top=screen.Top+Math.Max(0,(screen.Height-Height)/2);Topmost=true;
 }else{
 Topmost=savedTop;MinWidth=920;MinHeight=660;
 Width=savedBounds.Width;Height=savedBounds.Height;Left=savedBounds.Left;Top=savedBounds.Top;WindowState=savedState;}
 #endif
 guided=enabled;}

 CancellationToken Step(string title,string sub,StackPanel body,bool canBack=true){
 if(flow!=null)flow.Cancel();
 flow=CancellationTokenSource.CreateLinkedTokenSource(session.Token);
 var pin=Btn("Épinglé",delegate{});
 pin.Click+=delegate{Topmost=!Topmost;((TextBlock)pin.Content).Text=Topmost?"Épinglé":"Épingler";};
 var view=V(Row(Brand(),guided?(UIElement)H(pin,Gap(4),Btn("Retour",Login)):canBack?Btn("Retour",Login):Btn("Versions",ReleasePage)),Gap(guided?12:25),
 Box(V(T(title,26,white,true),Gap(8),T(sub,14,muted),Gap(20),body),26));
 view.MaxWidth=620;view.Margin=guided?new Thickness(10):new Thickness(0,32,0,40);scroll.Content=view;scroll.ScrollToTop();return flow.Token;}
 void Welcome(){
 Guide(false);
 var body=V();
 var ct=Step("Retrouve ton jeu","Connecte ton compte pour voir les statistiques privées, ou cherche un jeu public avec ton pseudo.",body,false);
 bool signed=account.refresh!=null&&account.subject!=null&&account.client==ClientId();
 var saved=Recent().Where(g=>ValidId(g.uid)).Take(4).ToList();
 var primary=Btn(signed?"@"+account.username+"   •   Mes comptes Roblox":"Mes comptes Roblox   →",Accounts,true);
 body.Children.Add(primary);body.Children.Add(Gap(7));
 body.Children.Add(T(signed?"Session de @"+account.username+" sur ce PC.":"Retrouve tes profils, tes jeux et tes autorisations au même endroit.",13,muted));
 var recent=saved;
 if(recent.Count>0){
 body.Children.Add(Gap(20));body.Children.Add(T("Sur ce PC",13,blue,true));
 foreach(var item in recent){
 var selectedGame=item;
 body.Children.Add(Gap(6));var text=T(item.title,15,white,true);text.TextTrimming=TextTrimming.CharacterEllipsis;text.TextWrapping=TextWrapping.NoWrap;
 body.Children.Add(Box(Row(text,H(Btn("Ouvrir",()=>{if(selectedGame.personal)Private(selectedGame);else StartGame(selectedGame,"");},true),Gap(6),Btn("Retirer",()=>{try{Keep("recent-games",Recent().Where(g=>g.uid!=selectedGame.uid).ToList());Login();}catch{MessageBox.Show("Enregistrement local indisponible.");}}))),9,bg));}}
 body.Children.Add(Gap(22));body.Children.Add(T("Ton pseudo Roblox",14,white,true));body.Children.Add(Gap(6));
 var name=Field("");name.MaxLength=512;name.ToolTip="Pseudo, lien Roblox ou identifiant d’univers";
 var find=Btn("Rechercher",()=>Search(name.Text));find.IsDefault=true;
 body.Children.Add(Row(name,find));body.Children.Add(Gap(5));body.Children.Add(T("Jeux publics et groupes   ·   un lien de jeu fonctionne aussi.",12,muted));
 body.Children.Add(Gap(18));body.Children.Add(Row(Btn("Explorer la démo",()=>{if(ct.IsCancellationRequested)return;flow.Cancel();demo=true;Sample();DemoFunnels();Draw();timer.Start();}),Btn("Autres options",()=>Options(null))));
 if(signed){body.Children.Add(Gap());body.Children.Add(Btn("Mes jeux autorisés",Authorized));}}
 void Private(Shortcut pick){if(IsLinked(account)&&linkedNow)StartGame(pick,"oauth/"+account.client);else PreviewAccess(pick);}
 void Options(Shortcut pick){
 Guide(false);
 var body=V();
 Step("Autres options",pick==null?"Tu peux aussi ouvrir un jeu à partir de son adresse.":pick.title,body);
 var input=Field(pick==null?"":pick.uid);var msg=T("",13,orange);
 body.Children.Add(T("Adresse du jeu ou numéro de l’univers",14,white,true));body.Children.Add(Gap(6));body.Children.Add(input);body.Children.Add(msg);
 body.Children.Add(Gap());body.Children.Add(Btn("Ouvrir le jeu public",()=>Search(input.Text)));
 body.Children.Add(Gap());body.Children.Add(Btn("Utiliser ma clé personnelle",()=>{
 var uid=ParseId(input.Text);if(uid==""){msg.Text="Indique le numéro ou l’adresse Creator Dashboard du jeu.";return;}
 ExistingKey(pick!=null&&pick.uid==uid?pick:new Shortcut{uid=uid,title="Univers "+uid});}));
 body.Children.Add(Gap());body.Children.Add(Btn("Mes expériences sur Roblox   ↗",()=>Link(UrlFor(pick))));
 }
 void ExistingKey(Shortcut pick){
 Guide(false);
 var password=new PasswordBox{Background=B(bg),Foreground=B(white),CaretBrush=B(blue),Padding=new Thickness(10),MaxLength=8192};
 var msg=T("",13,orange);
 var open=Btn("Ouvrir mes statistiques",()=>{var k=password.Password.Trim();password.Clear();
 if(k.Length==0||k.Any(c=>c<33||c>126)||k.StartsWith("oauth/")){msg.Text="Vérifie ta clé personnelle de lecture.";return;}StartGame(pick,k);},true);
 open.IsDefault=true;
 Step("Ma clé de lecture",pick.title+"   ·   Réservé à tes propres jeux. Ne partage jamais cette clé.",V(T("Clé personnelle Roblox   ·   lecture des statistiques",14,white,true),Gap(),password,Gap(),msg,open,Gap(),T("La clé est utilisée pour cette session seulement. Permission requise : "+AnalyticsScope+".",13,muted),Gap(),Btn("Mes clés dans Roblox   ↗",()=>Link(KeyPage))));}
 async void Search(string raw){
 var name=raw.Trim().TrimStart('@');
 var results=V();var info=T("Recherche en cours…",14,blue);
 var ct=Step("Choisis un jeu","Recherche publique sur Roblox",V(info,Gap(),results));
 try{
 var uid=ParseId(name);string place=LinkPart(name);
 if(place!="")uid=(await Fetch<UniverseInfo>("https://apis.roblox.com/universes/v1/places/"+place+"/universe","",ct)).universeId.ToString();
 ct.ThrowIfCancellationRequested();
 if(ValidId(uid)){
 var pick=new Shortcut{uid=uid,title="Univers "+uid};
 try{var g=await Public(uid,ct);pick.title=g.name;}catch{}
 ct.ThrowIfCancellationRequested();info.Text="Jeu sélectionné";GameRow(results,pick,false,ct);return;}
 if(!Regex.IsMatch(name,@"^[a-zA-Z0-9_]{3,20}$"))throw new ApplicationException("Entre ton pseudo exact, par exemple @Roblox, ou l’adresse d’un jeu.");
 long user=await FindUser(name,ct);ct.ThrowIfCancellationRequested();
 var list=V();var groupButtons=V();results.Children.Add(groupButtons);results.Children.Add(list);
 int generation=0;
 Action<long,bool,string> display=null;
 display=async (owner,group,cursor)=>{
 int request=++generation;info.Text="Jeux publics en cours de chargement…";
 if(cursor==null)list.Children.Clear();
 try{
 var games=await FindGames(owner,group,cursor,ct);if(ct.IsCancellationRequested||request!=generation)return;
 foreach(var g in games.data.Where(x=>x.id>0))GameRow(list,new Shortcut{uid=g.id.ToString(),title=g.name},false,ct);
 info.Text=list.Children.Count==0?"Aucun jeu public trouvé. Pour un jeu privé, connecte ton compte.":"Clique sur Ouvrir pour voir le direct.";
 if(!String.IsNullOrEmpty(games.nextPageCursor)){
 var more=Btn("Afficher plus",delegate{});more.Click+=delegate{list.Children.Remove(more);display(owner,group,games.nextPageCursor);};list.Children.Add(more);}
 }catch(Exception e){if(!ct.IsCancellationRequested&&request==generation)info.Text=Friendly(e);}};
 display(user,false,null);
 groupButtons.Children.Add(Btn("Accéder à mes jeux privés",()=>{if(IsLinked(account))Authorized();else PreviewAccess(null);}));
 var follow=Btn("Suivre @"+name,()=>{Follow(name,true);Accounts();});
 groupButtons.Children.Add(Gap(5));groupButtons.Children.Add(follow);groupButtons.Children.Add(Gap(12));
 try{
 var memberships=await Memberships(user,ct);if(ct.IsCancellationRequested)return;
 var groups=memberships.data.Where(x=>x.group!=null&&x.group.id>0).Select(x=>x.group).ToList();
 if(groups.Count>0){groupButtons.Children.Add(Choose(new[]{"@"+name+"   ·   Jeux personnels"}.Concat(groups.Select(g=>"Groupe   ·   "+g.name)),0,k=>{if(k==0)display(user,false,null);else display(groups[k-1].id,true,null);}));groupButtons.Children.Add(Gap());}
 }catch{if(!ct.IsCancellationRequested)groupButtons.Children.Add(T("Liste des groupes indisponible.",13,muted));}
 }catch(Exception e){if(!ct.IsCancellationRequested){info.Text=Friendly(e);results.Children.Add(Btn("Revenir à la recherche",Login));}}}
 void GameRow(StackPanel list,Shortcut pick,bool authed,CancellationToken ct){
 var img=new Image{Width=46,Height=46};
 #if !TEST
 var loading=LoadIcon(img,pick.uid);
 #endif
 var title=T(pick.title,14,white,true);title.MaxWidth=265;
 var buttons=H(Btn("Ouvrir",()=>{if(ct.IsCancellationRequested)return;if(authed)Private(pick);else StartGame(pick,"");},true));
 if(!authed){buttons.Children.Add(Gap(6));buttons.Children.Add(Btn("Stats privées",()=>Private(pick)));}
 list.Children.Add(Box(Row(H(img,Gap(8),title),buttons),10,bg));list.Children.Add(Gap(7));}
 async void StartGame(Shortcut pick,string auth){
 Guide(false);
 var actions=V();var caption=T("Connexion à Roblox…",14,blue);
 var ct=Step("Ouverture du jeu",pick.title,V(caption,Gap(),actions));
 try{
 if(auth==""){
 var g=await Public(pick.uid,ct);ct.ThrowIfCancellationRequested();game=g;pick.title=g.name;Record();}
 else{
 var rows=await Query(pick.uid,auth,new Metric("DailyActiveUsers","Joueurs actifs"),ct);ct.ThrowIfCancellationRequested();
 metrics[0].groups=rows;metrics[0].points=rows.SelectMany(x=>x.dataPoints).OrderBy(p=>p.time).ToList();
 live=new Metric("PeakConcurrentPlayers","Pic par minute");
 if(auth.StartsWith("oauth/")&&!account.ids.Contains(pick.uid)){account.ids.Add(pick.uid);Keep("session",account);}}
 id=pick.uid;key=auth;pick.personal=auth!="";
 try{var items=Recent();items.RemoveAll(g=>g.uid==id);items.Insert(0,pick);Keep("recent-games",items.Take(6).ToList());}catch{}
 Draw();timer.Start();Refresh();
 }catch(Exception e){
 if(ct.IsCancellationRequested)return;
 caption.Foreground=B(orange);caption.Text=auth==""?"Ce jeu ne fournit pas de statistiques publiques ou Roblox ne répond pas.":Friendly(e);
 actions.Children.Add(Btn("Autoriser ce jeu sur Roblox   ↗",()=>{Login();PreviewAccess(pick);},true));
 actions.Children.Add(Gap());actions.Children.Add(Btn("Autres options",()=>Options(pick)));}}


 static List<Account> savedAccounts=Recall<List<Account>>("profiles")??new List<Account>();
 static List<string> following=Recall<List<string>>("following")??new List<string>();
 static bool IsLinked(Account a){return a!=null&&!String.IsNullOrEmpty(a.refresh)&&ValidId(a.subject)&&a.client==ClientId();}
 static string AccountBucket(string credential,Account a){
 if(!credential.StartsWith("oauth/")||!ValidId(a.subject))return "";
 using(var sha=SHA256.Create())return Encode(sha.ComputeHash(Encoding.ASCII.GetBytes("pulse-account-"+a.subject)))+"-";}
 static bool linkedNow;
 static void CacheAccount(Account next){
 if(IsLinked(account)&&account.subject!=next.subject){
 savedAccounts.RemoveAll(a=>a.subject==account.subject);
 savedAccounts.Add(account);}
 savedAccounts.RemoveAll(a=>a.subject==next.subject);
 Keep("profiles",savedAccounts);Keep("session",next);}
 static void ClosePrivateViews(Pulse active){
 foreach(var w in Application.Current.Windows.OfType<Pulse>().ToArray())
 if(w!=active&&(w.key.StartsWith("oauth/")||w.key==""))w.Login();}
 async void SwitchProfile(Account chosen){
 if(!IsLinked(chosen)){PreviewAccess(null);return;}
 var msg=T("Vérification de la session sur Roblox…",14,muted);
 var ct=Step("Changer de compte","@"+chosen.username,V(msg));
 await gate.WaitAsync();
 try{
 ct.ThrowIfCancellationRequested();
 var token=await PostForm<Tokens>("token",new Dictionary<string,string>{{"client_id",chosen.client},{"grant_type","refresh_token"},{"refresh_token",chosen.refresh}},ct);
 if(!savedAccounts.Contains(chosen))return;
 if(!String.IsNullOrEmpty(token.refresh_token))chosen.refresh=token.refresh_token;
 Keep("profiles",savedAccounts);
 var profile=await Who(token.access_token,ct);ct.ThrowIfCancellationRequested();if(!savedAccounts.Contains(chosen))return;
 Identify(chosen,profile);SetTokens(token,chosen);linkedNow=true;ClosePrivateViews(this);Accounts();
 }catch{if(!ct.IsCancellationRequested)Step("Session expirée","Autorise à nouveau ce compte sur Roblox.",V(Btn("Reconnecter",()=>PreviewAccess(null),true),Gap(),Btn("Mes comptes",Accounts)));}
 finally{gate.Release();}}
 void RemoveAccount(Account a){
 try{
 savedAccounts.RemoveAll(x=>x.subject==a.subject);Keep("profiles",savedAccounts);
 if(a==account){linkedNow=false;Forget();ClosePrivateViews(this);}
 Accounts();}catch{MessageBox.Show("Impossible d’enregistrer le changement sur ce PC.");}}
 void Accounts(){
 Guide(false);
 var body=V();
 var ct=Step("Comptes Roblox","Gère les connexions de ce PC et vérifie les accès accordés à Brique Pulse.",body);
 bool signed=IsLinked(account);
 var state=signed?(linkedNow?"●  Connecté":"●  À vérifier"):"○  Non connecté";
 var card=V(Row(T(signed?"@"+account.username:"Roblox",19,white,true),T(state,13,linkedNow&&signed?green:muted,true)),Gap());
 if(signed){
 card.Children.Add(T("Profil   •   "+(linkedNow?"confirmé":"session enregistrée")+"\nStatistiques   •   lecture seule sur les jeux autorisés\nModifier ou publier un jeu   •   aucun accès",14,muted));
 card.Children.Add(Gap());
 card.Children.Add(Row(Btn("Voir mes jeux",Authorized,true),Btn("Actualiser les accès",()=>PreviewAccess(null))));
 card.Children.Add(Gap(8));card.Children.Add(Btn("Déconnecter ce compte du PC",()=>RemoveAccount(account)));
 }else{
 card.Children.Add(T("Retrouve tes expériences et leurs statistiques privées avec ton compte Roblox.",14,muted));
 card.Children.Add(Gap());card.Children.Add(Btn("Lier mon compte Roblox",()=>PreviewAccess(null),true));}
 body.Children.Add(Box(card,17,bg));
 foreach(var p in savedAccounts.Where(x=>IsLinked(x)&&x.subject!=account.subject).ToList()){
 var profile=p;body.Children.Add(Gap(8));
 body.Children.Add(Box(Row(T("@"+p.username,15,white,true),H(Btn("Utiliser",()=>SwitchProfile(profile)),Gap(6),Btn("Retirer",()=>RemoveAccount(profile)))),12,bg));}
 if(signed){body.Children.Add(Gap());body.Children.Add(Btn("+   Ajouter un autre compte",()=>PreviewAccess(null)));}
 body.Children.Add(Gap(14));
 body.Children.Add(Btn("Ouvrir Roblox Creator   ↗",()=>Link(Creations)));
 body.Children.Add(Gap(7));body.Children.Add(T("Creator utilise le compte de ton navigateur. La déconnexion locale ne révoque pas les autorisations chez Roblox.",12,muted));
 body.Children.Add(Gap(22));body.Children.Add(T("Profils publics suivis",16,white,true));body.Children.Add(Gap(6));
 body.Children.Add(T("Le suivi public donne accès aux jeux et groupes visibles. Il ne valide pas l’identité du propriétaire.",13,muted));body.Children.Add(Gap());
 foreach(var n in following.ToArray()){
 var user=n;
 body.Children.Add(Row(Btn("@"+n+"   →",()=>Search(user)),Btn("Retirer",()=>{Follow(user,false);Accounts();})));
 body.Children.Add(Gap(5));}
 var field=Field("");field.MaxLength=21;var hint=T("Pseudo exact du joueur",12,muted);
 var add=Btn("Suivre",delegate{});
 add.Click+=async delegate{
 var n=field.Text.Trim().TrimStart('@');
 if(!Regex.IsMatch(n,@"^[a-zA-Z0-9_]{3,20}$")){hint.Text="Entre un pseudo valide.";return;}
 add.IsEnabled=false;hint.Text="Recherche…";
 try{await FindUser(n,ct);ct.ThrowIfCancellationRequested();Follow(n,true);Accounts();}
 catch(Exception e){if(!ct.IsCancellationRequested){hint.Text=Friendly(e);add.IsEnabled=true;}}};
 add.IsDefault=true;body.Children.Add(Row(field,add));body.Children.Add(Gap(6));body.Children.Add(hint);}
 static void Follow(string name,bool enable){
 var updated=following.Where(x=>!String.Equals(x,name,StringComparison.OrdinalIgnoreCase)).ToList();
 if(enable)updated.Insert(0,name);
 try{Keep("following",updated);following=updated;}catch{MessageBox.Show("Enregistrement local indisponible.");}}
 void PreviewAccess(Shortcut pick){
 Guide(false);
 var choices=V(T("1   Choisis ton compte",16,white,true),Gap(5),T("Si le pseudo affiché par Roblox est incorrect, utilise « Change Account ».",14,muted),Gap(17),
 T("2   Sélectionne tes jeux",16,white,true),Gap(5),T(pick==null?"Coche les expériences que tu veux analyser.":"Choisis « "+pick.title+" » dans Roblox.",14,muted),
 Gap(17),T("3   Vérifie et autorise",16,white,true),Gap(5),T("Brique Pulse demande ton profil et la lecture des statistiques. Aucun droit de publication, d’achat ou de modification.",14,muted),Gap(18));
 if(ClientId()==""){
 choices.Children.Add(Box(V(T("Connexion privée en attente",15,orange,true),Gap(6),T("L’accès de Brique Pulse n’est pas encore enregistré chez Roblox. Tu n’as rien à créer. Le suivi public et ton tableau de bord Roblox restent accessibles.",13,muted),Gap(),Btn("Ouvrir Roblox Creator   ↗",()=>Link(UrlFor(pick)))),16,bg));
 }else choices.Children.Add(Btn("Continuer sur Roblox   ↗",()=>LoginBrowser(pick),true));
 choices.Children.Add(Gap(8));choices.Children.Add(Btn("Mes comptes",Accounts));
 Step("Autoriser Brique Pulse","Roblox affichera les permissions avant de te connecter.",choices);}
 async void LoginBrowser(Shortcut pick){
 string client=ClientId();
 if(String.IsNullOrEmpty(client)){
 Step("Connexion Roblox en attente","L’autorisation de Brique Pulse n’est pas encore activée pour cette version. Tu n’as rien à créer.",V(Btn("Voir les jeux publics",Login),Gap(),Btn("Vérifier les mises à jour",ReleasePage)));return;}
 Guide(true);
 var msg=T("Sélectionne "+(pick==null?"les jeux à suivre":"« "+pick.title+" »")+" et accepte la lecture des statistiques. Cette fenêtre reprendra automatiquement.",15);
 var actions=V(Btn("Annuler",Login));
 var ct=Step("Confirme sur Roblox","Connexion sécurisée dans ton navigateur",V(msg,Gap(),actions));
 using(var timeout=CancellationTokenSource.CreateLinkedTokenSource(ct)){
 timeout.CancelAfter(TimeSpan.FromMinutes(5));
 try{await Authorize(client,timeout.Token);ct.ThrowIfCancellationRequested();
 try{Keep("client-id",client);}catch{}
 if(WindowState==WindowState.Minimized)WindowState=WindowState.Normal;Activate();
 if(pick!=null)StartGame(pick,"oauth/"+client);else Accounts();
 }catch(Exception e){
 if(ct.IsCancellationRequested)return;
 actions.Children.Clear();msg.Foreground=B(orange);msg.Text=timeout.IsCancellationRequested?"Délai dépassé. Rouvre Roblox pour terminer.":Friendly(e);
 actions.Children.Add(Btn("Réessayer   ↗",()=>LoginBrowser(pick),true));actions.Children.Add(Gap());
 actions.Children.Add(Btn("Retour à l’accueil",Login));}}}
 async void Authorized(){
 Guide(false);
 var list=V();var msg=T("Recherche de tes expériences…",14,muted);
 var ct=Step("Tes jeux",String.IsNullOrEmpty(account.username)?"Statistiques privées   ·   lecture seule":"@"+account.username+"   ·   accès en lecture seule",V(msg,Gap(),list));
 var a=account;var ids=new List<string>();
 try{
 var bearer=await Bearer("oauth/"+a.client,ct);
 var result=await PostForm<Grants>("token/resources",new Dictionary<string,string>{{"client_id",a.client},{"token",bearer}},ct);
 ids=result.resource_infos.Where(x=>x.resources!=null&&x.resources.universe!=null).SelectMany(x=>x.resources.universe.ids).Where(ValidId).Distinct().ToList();
 if(ct.IsCancellationRequested||account!=a)return;
 a.ids=ids;Keep("session",a);
 }catch{if(ct.IsCancellationRequested||a!=account)return;}
 var recent=Recent();
 if(ids.Count>0)msg.Text=ids.Count+" jeu(x) autorisé(s)";
 var actual=ids.Count>0?ids:a.ids.Concat(recent.Where(g=>g.personal).Select(g=>g.uid)).Where(ValidId).Distinct().ToList();
 msg.Text=ids.Count>0?"Sélectionne un jeu.":actual.Count>0?"Roblox ne renvoie pas la liste complète. Voici tes jeux récents.":"Roblox ne fournit pas la liste. Retrouve ton jeu avec ton pseudo.";
 var search=Field(a.username??"");search.ToolTip="Pseudo Roblox ou lien du jeu";
 list.Children.Add(Row(search,Btn("Rechercher par pseudo",()=>Search(search.Text))));list.Children.Add(Gap(8));
 list.Children.Add(Btn("Modifier mes autorisations   ↗",()=>PreviewAccess(null)));list.Children.Add(Gap());
 list.Children.Add(Btn("Autres options",()=>Options(null)));
 if(ids.Count==0&&ValidId(a.subject)){
 try{var games=await FindGames(Int64.Parse(a.subject),false,null,ct);
 if(ct.IsCancellationRequested||account!=a)return;
 foreach(var x in games.data.Where(x=>x.id>0&&!actual.Contains(x.id.ToString())))GameRow(list,new Shortcut{uid=x.id.ToString(),title=x.name},false,ct);
 }catch{if(ct.IsCancellationRequested)return;}}
 foreach(var uid in actual){
 if(ct.IsCancellationRequested||account!=a)return;
 var pick=recent.FirstOrDefault(x=>x.uid==uid)??new Shortcut{uid=uid,title="Univers "+uid};
 try{var g=await Public(uid,ct);pick.title=g.name+(g.creator==null?"":"   ·   "+g.creator.name);}catch{}
 if(!ct.IsCancellationRequested)GameRow(list,pick,true,ct);}}

}
