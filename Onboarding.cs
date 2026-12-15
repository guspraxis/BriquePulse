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
 // Client ID public de l’application OAuth officielle « Brique » (Creator Dashboard > OAuth 2.0 Apps).
 // Ce n’est pas un secret : le flux PKCE n’utilise jamais le Client Secret, qui ne doit pas figurer ici.
 // Vide = chaque utilisateur configure sa propre application avec le guide en quatre étapes.
 const string OfficialClient="";
 static bool HasOfficial(){return ValidId(OfficialClient);}
 class Shortcut{public string uid{get;set;}public string title{get;set;}public bool personal{get;set;}}
 class SearchList{public Game[] data{get;set;}public string nextPageCursor{get;set;}}
 class GroupList{public Membership[] data{get;set;}}
 class Membership{public Game group{get;set;}}
 class UniverseInfo{public long universeId{get;set;}}
 static List<Shortcut> Recent(){return Recall<List<Shortcut>>("recent-games")??new List<Shortcut>();}
 static string ClientId(){return account.client??Recall<string>("client-id")??(HasOfficial()?OfficialClient:"");}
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
 bool signed=account.refresh!=null;
 var saved=Recent().Where(g=>ValidId(g.uid)).Take(4).ToList();
 var primary=Btn(signed?"Mes jeux autorisés   →":"Connecter mon compte Roblox   ↗",()=>{if(signed)Authorized();else LoginBrowser(saved.Count==1&&saved[0].personal?saved[0]:null);},true);
 body.Children.Add(primary);body.Children.Add(Gap(7));
 body.Children.Add(T(signed?"Session enregistrée sur ce PC.":ClientId()==""?"Première connexion guidée dans ton navigateur.":"Roblox te demandera d’autoriser Brique à lire les statistiques de ton jeu.",13,muted));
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
 if(signed){body.Children.Add(Gap());body.Children.Add(Btn("Se déconnecter de Roblox sur ce PC",()=>{Forget();Login();}));}}
 void Private(Shortcut pick){if(account.refresh!=null)StartGame(pick,"oauth/"+account.client);else LoginBrowser(pick);}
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
 body.Children.Add(Gap());body.Children.Add(Btn("Configurer la connexion Roblox",()=>SetupLogin(pick,0)));}
 void ExistingKey(Shortcut pick){
 Guide(false);
 var password=new PasswordBox{Background=B(bg),Foreground=B(white),CaretBrush=B(accent),BorderBrush=B(edge),Padding=new Thickness(10),MaxLength=8192};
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
 groupButtons.Children.Add(Btn("Accéder à mes jeux privés",()=>{if(account.refresh!=null)Authorized();else LoginBrowser(null);}));
 groupButtons.Children.Add(Gap(12));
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
 actions.Children.Add(Btn("Autoriser ce jeu sur Roblox   ↗",()=>LoginBrowser(pick),true));
 actions.Children.Add(Gap());actions.Children.Add(Btn("Autres options",()=>Options(pick)));}}

 static FrameworkElement CopyRow(string value){
 var b=Btn("Copier",delegate{});var input=Field(value,true);
 b.Click+=delegate{try{Clipboard.SetText(value);((TextBlock)b.Content).Text="Copié ✓";}catch{input.Focus();input.SelectAll();}};
 return Row(input,b);}
 string setupId="";
 string setupName="Brique Pulse "+Guid.NewGuid().ToString("N").Substring(0,8);
 void SetupLogin(Shortcut pick,int index){
 Guide(true);
 var body=V();
 var title=new[]{"Créer l’accès sur Roblox","Récupérer le numéro de l’application","Autoriser la lecture","Revenir dans Brique Pulse"};
 Step(title[index],"Configuration unique   •   "+(index+1)+" / 4"+(pick==null?"":"   •   "+pick.title),body);
 var dots=new List<FrameworkElement>();
 for(int i=0;i<4;i++)dots.Add(new Border{Height=4,Background=B(i<=index?blue:edge),CornerRadius=new CornerRadius(2)});
 body.Children.Add(Tiles(4,dots.ToArray()));body.Children.Add(Gap(20));
 var error=T("",13,orange);
 Action<string> hint=text=>{body.Children.Add(T(text,15,white));body.Children.Add(Gap());};
 if(index==0){
 hint("Dans la fenêtre Roblox, connecte-toi puis clique sur « Create App ». Copie ce nom dans le champ « Application Name ».");
 body.Children.Add(CopyRow(setupName));body.Children.Add(Gap());
 hint("Lis les conditions. Si tu es d’accord, accepte-les sur Roblox puis clique sur « Create ».");
 body.Children.Add(Btn("Rouvrir la page des applications   ↗",()=>Link(AppPage)));body.Children.Add(Gap());}
 var client=Field(setupId==""?ClientId():setupId);
 if(index==1){
 hint("Roblox affiche deux valeurs. Copie uniquement le numéro « Client ID » et colle-le ici.");
 client.MaxLength=64;
 body.Children.Add(client);body.Children.Add(Gap());
 body.Children.Add(T("Ne colle jamais le « Client Secret ». Conserve-le dans un endroit sûr.",14,orange,true));body.Children.Add(Gap());}
 if(index==2){
 hint("Clique sur « Continue to Edit ». Choisis la catégorie « Analytics & Insights Tools ».");
 hint("Dans « Permission Scopes », cherche et sélectionne uniquement cette permission de lecture.");
 body.Children.Add(CopyRow(AnalyticsScope));body.Children.Add(Gap());}
 if(index==3){
 hint("Dans « Redirect URLs », ajoute cette adresse de retour pour ce PC, puis enregistre avec « Save ».");
 body.Children.Add(CopyRow(callback));body.Children.Add(Gap());
 hint("Clique ensuite ci-dessous. Sur Roblox, sélectionne ton jeu et confirme avec « Autoriser ».");}
 var next=Btn(new[]{"C’est créé   →","Continuer   →","C’est fait   →","Autoriser   ↗"}[index],()=>{
 if(index==1){if(!Regex.IsMatch(client.Text.Trim(),"^[0-9]{1,40}$")){error.Text="Le Client ID contient uniquement des chiffres.";return;}setupId=client.Text.Trim();}
 if(index==3)LoginBrowser(pick,setupId);else SetupLogin(pick,index+1);},true);
 body.Children.Add(error);body.Children.Add(Gap(6));
 body.Children.Add(next);body.Children.Add(Gap(6));body.Children.Add(Btn(index==0?"J’ai déjà une application":"Précédent",()=>SetupLogin(pick,index==0?1:index-1)));
 if(index==0){body.Children.Add(Gap());body.Children.Add(Btn("J’ai déjà une clé de lecture",()=>{if(pick==null)Options(null);else ExistingKey(pick);}));}
 }
 async void LoginBrowser(Shortcut pick,string explicitId=null){
 string client=explicitId??ClientId();
 if(String.IsNullOrEmpty(client)){SetupLogin(pick,0);Link(AppPage);return;}
 Guide(true);
 var msg=T("Connecte-toi à Roblox si besoin, sélectionne "+(pick==null?"les jeux à suivre":"« "+pick.title+" »")+" puis clique sur « Autoriser ». Cette fenêtre reprendra automatiquement.",15);
 var official=client==OfficialClient&&HasOfficial();
 var actions=V(T("Brique demande uniquement la lecture des statistiques ("+AnalyticsScope+"). Aucun mot de passe ni accès en écriture. Tu peux retirer l’accès à tout moment dans les paramètres Roblox.",13,muted));
 if(!official){actions.Children.Add(Gap());actions.Children.Add(Btn("Corriger ma configuration",()=>{setupId=client;SetupLogin(pick,1);Link(AppPage);}));}
 var ct=Step("Confirme sur Roblox","Connexion sécurisée dans ton navigateur",V(msg,Gap(),actions));
 using(var timeout=CancellationTokenSource.CreateLinkedTokenSource(ct)){
 timeout.CancelAfter(TimeSpan.FromMinutes(5));
 try{await Authorize(client,timeout.Token);ct.ThrowIfCancellationRequested();
 try{Keep("client-id",client);}catch{}
 if(WindowState==WindowState.Minimized)WindowState=WindowState.Normal;Activate();
 if(pick!=null)StartGame(pick,"oauth/"+client);else Authorized();
 }catch(Exception e){
 if(ct.IsCancellationRequested)return;
 actions.Children.Clear();msg.Foreground=B(orange);msg.Text=timeout.IsCancellationRequested?"Délai dépassé. Rouvre Roblox pour terminer.":Friendly(e);
 actions.Children.Add(Btn("Réessayer   ↗",()=>LoginBrowser(pick,client),true));actions.Children.Add(Gap());
 if(!official)actions.Children.Add(Btn("Vérifier la configuration",()=>{setupId=client;SetupLogin(pick,1);Link(AppPage);}));}}}
 async void Authorized(){
 Guide(false);
 var list=V();var msg=T("Recherche de tes expériences…",14,muted);
 var ct=Step("Tes jeux","Statistiques privées   ·   lecture seule",V(msg,Gap(),list));
 var a=account;var ids=new List<string>();
 try{
 var bearer=await Bearer("oauth/"+a.client,ct);
 var result=await PostForm<Grants>("token/resources",new Dictionary<string,string>{{"client_id",a.client},{"token",bearer}},ct);
 ids=result.resource_infos.Where(x=>x.resources!=null&&x.resources.universe!=null).SelectMany(x=>x.resources.universe.ids).Where(ValidId).Distinct().ToList();
 if(ct.IsCancellationRequested||account!=a)return;
 if(ids.Count>0){a.ids=ids;Keep("session",a);}
 }catch{if(ct.IsCancellationRequested||a!=account)return;}
 var recent=Recent();
 if(ids.Count==1){var uid=ids[0];StartGame(recent.FirstOrDefault(x=>x.uid==uid)??new Shortcut{uid=uid,title="Ton jeu Roblox"},"oauth/"+a.client);return;}
 var actual=ids.Count>0?ids:a.ids.Concat(recent.Where(g=>g.personal).Select(g=>g.uid)).Where(ValidId).Distinct().ToList();
 msg.Text=ids.Count>0?"Sélectionne un jeu.":actual.Count>0?"Roblox ne renvoie pas la liste complète. Voici tes jeux récents.":"Roblox ne fournit pas la liste. Retrouve ton jeu avec ton pseudo.";
 var search=Field("");search.ToolTip="Pseudo Roblox ou lien du jeu";
 list.Children.Add(Row(search,Btn("Rechercher par pseudo",()=>Search(search.Text))));list.Children.Add(Gap(8));
 list.Children.Add(Btn("Modifier mes autorisations   ↗",()=>LoginBrowser(null)));list.Children.Add(Gap());
 list.Children.Add(Btn("Autres options",()=>Options(null)));
 foreach(var uid in actual){
 if(ct.IsCancellationRequested||account!=a)return;
 var pick=recent.FirstOrDefault(x=>x.uid==uid)??new Shortcut{uid=uid,title="Univers "+uid};
 try{var g=await Public(uid,ct);pick.title=g.name+(g.creator==null?"":"   ·   "+g.creator.name);}catch{}
 if(!ct.IsCancellationRequested)GameRow(list,pick,true,ct);}}

}
