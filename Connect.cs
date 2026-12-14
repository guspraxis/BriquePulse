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
 class Identity{public string sub{get;set;}public string preferred_username{get;set;}public string nickname{get;set;}}
 class Account {public string subject{get;set;}public string username{get;set;}public string client{get;set;}public string refresh{get;set;}public List<string> ids{get;set;} }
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
 const string ProfileScope="openid profile universe.analytics:read";
 static string ConsentUrl(string client,string state,string verifier){
 if(!Regex.IsMatch(client??"","^[0-9]{1,40}$"))throw new ApplicationException("Configuration de connexion indisponible.");
 return oauth+"authorize?response_type=code&client_id="+client+"&redirect_uri="+Uri.EscapeDataString(callback)+"&scope="+Uri.EscapeDataString(ProfileScope)+"&state="+Uri.EscapeDataString(state)+"&code_challenge_method=S256&code_challenge="+Challenge(verifier);}
 static async Task<Identity> Who(string bearer,CancellationToken ct){
 using(var req=new HttpRequestMessage(HttpMethod.Get,oauth+"userinfo")){
 req.Headers.Authorization=new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer",bearer);
 using(var response=await http.SendAsync(req,ct)){
 if(!response.IsSuccessStatusCode)throw new ApplicationException("Profil Roblox indisponible. Reconnecte ton compte.");
 var profile=Json().Deserialize<Identity>(await response.Content.ReadAsStringAsync());
 if(profile==null||!ValidId(profile.sub))throw new ApplicationException("Identité Roblox non confirmée.");
 return profile;}}}
 static void Identify(Account a,Identity profile){
 if(!String.IsNullOrEmpty(a.subject)&&a.subject!=profile.sub)throw new ApplicationException("Le compte Roblox a changé. Reconnecte-toi.");
 a.subject=profile.sub;a.username=profile.preferred_username??profile.nickname??"Roblox";}
 async Task RestoreLogin(){
 if(account.refresh==null||account.subject==null||account.client!=ClientId())return;
 var a=account;var ct=flow.Token;
 try{
 var profile=await Who(await Bearer("oauth/"+a.client,ct),ct);
 if(ct.IsCancellationRequested||account!=a)return;Identify(a,profile);
 Keep("session",a);Authorized();
 }catch{if(ct.IsCancellationRequested||a!=account)return;
 Step("Retrouve ta session","Roblox n’a pas pu confirmer la connexion enregistrée.",V(Btn("Continuer avec Roblox   ↗",()=>LoginBrowser(null),true),Gap(),Btn("Oublier cette session",()=>{Forget();Login();})));}}
 async Task Authorize(string client,CancellationToken ct){
 if(!Regex.IsMatch(client,"^[0-9]{1,40}$"))throw new ApplicationException("Indique uniquement le Client ID numérique de l’application.");
 string state=RandomCode(),verifier=RandomCode(),code;
 using(var server=new HttpListener()){
 server.Prefixes.Add(callback);server.Start();
 Link(ConsentUrl(client,state,verifier));
 using(ct.Register(server.Stop)){
 var ctx=await server.GetContextAsync();
 var q=ctx.Request.QueryString;code=q["code"];
 bool ok=ctx.Request.IsLocal&&ctx.Request.Url.AbsolutePath=="/brique/"&&q["state"]==state&&!String.IsNullOrEmpty(code);
 var bytes=Encoding.UTF8.GetBytes(ok?"Tu peux fermer cet onglet. Brique Pulse vérifie ton accès.":"Autorisation annulée. Reviens dans Brique Pulse.");
 ctx.Response.ContentType="text/plain; charset=utf-8";ctx.Response.Close(bytes,false);
 if(!ok)throw new ApplicationException("Connexion annulée. Aucun accès supplémentaire accordé.");}}
 var token=await PostForm<Tokens>("token",new Dictionary<string,string>{{"client_id",client},{"grant_type","authorization_code"},{"redirect_uri",callback},{"code",code},{"code_verifier",verifier}},ct);
 ct.ThrowIfCancellationRequested();
 var profile=await Who(token.access_token,ct);ct.ThrowIfCancellationRequested();
 var next=new Account{client=client,ids=new List<string>()};Identify(next,profile);
 if(account.subject!=next.subject)foreach(var window in Application.Current.Windows.OfType<Pulse>().ToArray())
 if(window!=this&&window.key.StartsWith("oauth/"))window.Login();
 SetTokens(token,next);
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
 static TextBox Field(string text,bool read=false){return new TextBox{Text=text,IsReadOnly=read,Background=B(bg),Foreground=B(white),CaretBrush=B(blue),Padding=new Thickness(10),BorderBrush=B(edge),FontSize=14};}

}
