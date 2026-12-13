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

 const string callback="http://localhost:49321/brique/";
 const string oauth="https://apis.roblox.com/oauth/v1/";
 static JavaScriptSerializer Json(){return new JavaScriptSerializer();}
 static string Local(string name){return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"BriquePulse",name+".bin");}
 static void Keep(string name,object value){
 #if !TEST
 var file=Local(name);
 Directory.CreateDirectory(Path.GetDirectoryName(file));
 var data=ProtectedData.Protect(Encoding.UTF8.GetBytes(Json().Serialize(value)),null,DataProtectionScope.CurrentUser);
 var tmp=file+"."+Guid.NewGuid().ToString("N");File.WriteAllBytes(tmp,data);
 if(File.Exists(file))File.Replace(tmp,file,null);else File.Move(tmp,file);
 #endif
 }
 static A Recall<A>(string name) where A:class{
 #if TEST
 return null;
 #else
 try{return Json().Deserialize<A>(Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(Local(name)),null,DataProtectionScope.CurrentUser)));}catch{return null;}
 #endif
 }
 class Tokens {public string access_token{get;set;}public string refresh_token{get;set;}public int expires_in{get;set;}}
 class Account {public string client{get;set;}public string refresh{get;set;}public List<string> ids{get;set;} }
 static Account account=Recall<Account>("session")??new Account{ids=new List<string>()};
 static string access;
 static DateTime expiry;
 static SemaphoreSlim gate=new SemaphoreSlim(1);
 static string Encode(byte[] b){return Convert.ToBase64String(b).TrimEnd('=').Replace('+','-').Replace('/','_');}
 static string RandomCode(){var bytes=new byte[48];using(var r=RandomNumberGenerator.Create())r.GetBytes(bytes);return Encode(bytes);}
 static string Challenge(string code){using(var h=SHA256.Create())return Encode(h.ComputeHash(Encoding.ASCII.GetBytes(code)));}
 static async Task<A> PostForm<A>(string path,Dictionary<string,string> body,CancellationToken ct){
 using(var form=new FormUrlEncodedContent(body))
 using(var res=await http.PostAsync(oauth+path,form,ct)){
 if(!res.IsSuccessStatusCode)throw new ApplicationException("Autorisation Roblox refusée. Vérifie le Client ID, le retour local et les permissions.");
 return Json().Deserialize<A>(await res.Content.ReadAsStringAsync());}}
 static async Task<string> Bearer(string handle,CancellationToken ct){
 await gate.WaitAsync(ct);
 try{
 if(handle!="oauth/"+account.client||String.IsNullOrEmpty(account.refresh))throw new ApplicationException("Reconnecte ton compte Roblox.");
 if(DateTime.UtcNow>=expiry){
 var a=account;
 var t=await PostForm<Tokens>("token",new Dictionary<string,string>{{"client_id",a.client},{"grant_type","refresh_token"},{"refresh_token",a.refresh}},ct);
 if(a!=account)throw new OperationCanceledException();
 SetTokens(t,a);}
 return access;
 }finally{gate.Release();}}
 static void SetTokens(Tokens t,Account a){
 if(String.IsNullOrEmpty(t.access_token))throw new ApplicationException("Session Roblox invalide.");
 access=t.access_token;expiry=DateTime.UtcNow.AddSeconds(Math.Max(10,t.expires_in-90));
 if(!String.IsNullOrEmpty(t.refresh_token))a.refresh=t.refresh_token;
 account=a;Keep("session",a);}
 async Task Authorize(string client,CancellationToken ct){
 if(!Regex.IsMatch(client,"^[0-9]{1,40}$"))throw new ApplicationException("Indique uniquement le Client ID numérique de l’application.");
 string state=RandomCode(),verifier=RandomCode(),code;
 using(var server=new HttpListener()){
 server.Prefixes.Add(callback);server.Start();
 Link(oauth+"authorize?response_type=code&client_id="+client+"&redirect_uri="+Uri.EscapeDataString(callback)+"&scope=universe.analytics%3Aread&state="+state+"&code_challenge_method=S256&code_challenge="+Challenge(verifier));
 using(ct.Register(server.Stop)){
 var ctx=await server.GetContextAsync();
 var q=ctx.Request.QueryString;code=q["code"];
 bool ok=ctx.Request.IsLocal&&ctx.Request.Url.AbsolutePath=="/brique/"&&q["state"]==state&&!String.IsNullOrEmpty(code);
 var bytes=Encoding.UTF8.GetBytes(ok?"Autorisation recue. Retourne dans Brique Pulse.":"Connexion annulee.");
 ctx.Response.ContentType="text/plain";ctx.Response.Close(bytes,false);
 if(!ok)throw new ApplicationException("Connexion annulée ou réponse invalide.");}}
 var token=await PostForm<Tokens>("token",new Dictionary<string,string>{{"client_id",client},{"grant_type","authorization_code"},{"redirect_uri",callback},{"code",code},{"code_verifier",verifier}},ct);
 ct.ThrowIfCancellationRequested();
 SetTokens(token,new Account{client=client,ids=new List<string>()});
 }
 class Grants{public ResourceInfo[] resource_infos{get;set;}}
 class ResourceInfo{public GrantResources resources{get;set;}}
 class GrantResources{public Ids universe{get;set;}}
 class Ids{public string[] ids{get;set;}}
 public class GameOwner{public string name{get;set;}public string type{get;set;}}
 class Icons{public IconInfo[] data{get;set;}}
 class IconInfo{public string imageUrl{get;set;}}
 static async Task LoadIcon(Image pic,string universe){
 try{
 var list=await Fetch<Icons>("https://thumbnails.roblox.com/v1/games/icons?universeIds="+universe+"&size=150x150&format=Png&isCircular=false","",CancellationToken.None);
 var uri=new Uri(list.data.First().imageUrl);
 if(uri.Scheme!="https"||!uri.Host.EndsWith(".rbxcdn.com",StringComparison.OrdinalIgnoreCase))return;
 var bytes=await http.GetByteArrayAsync(uri);
 using(var ms=new MemoryStream(bytes)){var img=new BitmapImage();img.BeginInit();img.CacheOption=BitmapCacheOption.OnLoad;img.DecodePixelWidth=100;img.StreamSource=ms;img.EndInit();img.Freeze();pic.Source=img;}
 }catch{}}
 static void Forget(){
 access=null;expiry=DateTime.MinValue;account=new Account{ids=new List<string>()};Keep("session",account);
 foreach(var w in Application.Current.Windows.OfType<Pulse>().ToArray())if(w.key.StartsWith("oauth/"))w.Login();}
 void AccountPage(bool resume=false){
 var token=session.Token;
 var input=Field(account.client??"");var address=Field("");var info=T("",13,orange);
 var games=V();var connect=Btn("Autoriser avec Roblox   ↗",delegate{},true);
 var list=Btn("Mes expériences",delegate{});
 var add=Btn("Ouvrir",delegate{});
 Action<string> open=async universe=>{
 if(universe==""||account.refresh==null){info.Text="Connecte Roblox, puis indique ton expérience.";return;}
 info.Text="Vérification de l’accès…";
 try{
 var auth="oauth/"+account.client;
 var rows=await Query(universe,auth,new Metric("DailyActiveUsers","DAU"),token);
 token.ThrowIfCancellationRequested();
 if(!account.ids.Contains(universe)){account.ids.Add(universe);Keep("session",account);}
 id=universe;key=auth;metrics[0].points=rows.SelectMany(x=>x.dataPoints).ToList();
 live=new Metric("PeakConcurrentPlayers","Pic par minute");Draw();timer.Start();Refresh();
 }catch(Exception e){info.Text=Explain(e);}};
 add.Click+=delegate{open(ParseId(address.Text));};
 Func<Task> load=async delegate{
 info.Text="Recherche des jeux autorisés…";games.Children.Clear();
 var a=account;
 try{
 var bearer=await Bearer("oauth/"+a.client,token);
 var result=await PostForm<Grants>("token/resources",new Dictionary<string,string>{{"client_id",a.client},{"token",bearer}},token);
 var ids=result.resource_infos.Where(x=>x.resources!=null&&x.resources.universe!=null).SelectMany(x=>x.resources.universe.ids).Where(x=>ParseId(x)==x&&x!="").Distinct().ToList();
 if(a!=account||token.IsCancellationRequested)return;
 if(ids.Count>0){a.ids=ids;Keep("session",a);}
 info.Text=ids.Count==0?"Colle le lien d’un jeu autorisé ci-dessous.":"Choisis un jeu personnel ou de groupe.";
 }catch{info.Text="Liste indisponible. Essaie un lien autorisé ou reconnecte Roblox.";}
 foreach(var uid in a.ids.ToArray()){
 if(token.IsCancellationRequested||account!=a)return;
 var universe=uid;
 var pic=new Image{Width=46,Height=46};
 var caption=T("Univers "+uid,14,white,true);
 games.Children.Add(Box(Row(H(pic,Gap(9),caption),Btn("Ouvrir",()=>open(universe))),9,bg));
 var iconTask=LoadIcon(pic,uid);
 try{var g=await Public(uid,token);caption.Text=g.name+(g.creator==null?"":"\n"+(g.creator.type=="Group"?"Groupe · ":"")+g.creator.name);caption.MaxWidth=360;}catch{}
 await iconTask;
 }};
 list.Click+=async delegate{await load();};
 connect.Click+=async delegate{
 connect.IsEnabled=false;info.Text="Valide la demande dans le navigateur…";
 using(var limit=CancellationTokenSource.CreateLinkedTokenSource(token)){
 limit.CancelAfter(TimeSpan.FromMinutes(3));
 try{await Authorize(input.Text.Trim(),limit.Token);await load();}
 catch(HttpListenerException){info.Text="Retour local indisponible ou délai dépassé. Ferme les autres connexions et réessaie.";}
 catch(Exception e){info.Text=Explain(e);}finally{connect.IsEnabled=true;}}};
 var main=V(Row(Brand(),Btn("Retour",Login)),Gap(22),Box(V(T("Roblox   /   Connexion OAuth",23,white,true),Gap(),T("Première utilisation • Enregistre une application publique PKCE avec la permission universe.analytics:read. Indique cette adresse de retour de test.",13,muted),Gap(8),Field(callback,true),Gap(),Btn("Applications OAuth Roblox  ↗",()=>Link("https://create.roblox.com/dashboard/credentials?activeTab=OAuthTab")),Gap(),T("Client ID uniquement • ne colle jamais le secret",13,muted),Gap(6),input,Gap(),Row(connect,list),Gap(),T("Reconnexion chiffrée pour ton compte Windows",12,muted),Gap(),info,Gap(),games,Gap(),T("Lien du Creator Dashboard ou Universe ID"),Gap(6),Row(address,add),Gap(),Btn("Oublier la session sur ce PC",()=>{Forget();Login();}))));
 main.Width=620;main.Margin=new Thickness(0,20,0,20);scroll.Content=main;scroll.ScrollToTop();
 if(resume){var pending=load();}
 }
 static TextBox Field(string text,bool read=false){return new TextBox{Text=text,IsReadOnly=read,Background=B(bg),Foreground=B(white),CaretBrush=B(blue),Padding=new Thickness(10),BorderBrush=B(edge),FontSize=14};}

}
