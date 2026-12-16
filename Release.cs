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

 const string version="3.2.0";
 const string github="https://github.com/guspraxis/BriquePulse/releases";
 class Package{public string name{get;set;}public string digest{get;set;}public string browser_download_url{get;set;}}
 class Release{public string tag_name{get;set;}public string body{get;set;}public Package[] assets{get;set;}}
 static Release[] releases;
 static bool Newer(string tag){
 Version v;return tag!=null&&Regex.IsMatch(tag,@"^v\d+\.\d+\.\d+$")&&Version.TryParse(tag.Substring(1),out v)&&v>new Version(version);}
 static bool ValidDigest(byte[] bytes,string digest){
 using(var hash=SHA256.Create())return digest=="sha256:"+BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();}
 static async Task ReadReleases(){
 using(var req=new HttpRequestMessage(HttpMethod.Get,"https://api.github.com/repos/guspraxis/BriquePulse/releases?per_page=10")){
 req.Headers.UserAgent.ParseAdd("BriquePulse/"+version);
 using(var response=await http.SendAsync(req)){
 response.EnsureSuccessStatusCode();releases=Json().Deserialize<Release[]>(await response.Content.ReadAsStringAsync());}}}
 async void CheckRelease(object sender,RoutedEventArgs e){
 #if !TEST
 if(releases!=null)return;
 try{await ReadReleases();if(IsVisible&&releases.Any(r=>Newer(r.tag_name)))Title="Brique Pulse   •   Mise à jour disponible dans Plus › Mises à jour";}catch{}
 #else
 await Task.Yield();
 #endif
 }
 static bool VerifyRelease(byte[] exe,byte[] signature){
 using(var rsa=new RSACryptoServiceProvider())
 using(var file=typeof(Pulse).Assembly.GetManifestResourceStream("ReleaseKey.xml"))
 using(var reader=new StreamReader(file)){
 rsa.PersistKeyInCsp=false;rsa.FromXmlString(reader.ReadToEnd());return rsa.VerifyData(exe,"SHA256",signature);}}
 static async Task<string> Install(Release release){
 var bytes=await Download(release,"BriquePulse.exe");
 var signature=await Download(release,"BriquePulse.sig");
 if(!VerifyRelease(bytes,signature))throw new InvalidDataException();
 var dir=Directory.CreateDirectory(Path.Combine(Path.GetDirectoryName(Local("updates")),release.tag_name)).FullName;
 var path=Path.Combine(dir,"BriquePulse.exe");
 // Une copie absente ou abîmée par un essai précédent est réécrite au lieu de bloquer la mise à jour.
 if(!File.Exists(path)||!VerifyRelease(File.ReadAllBytes(path),signature))File.WriteAllBytes(path,bytes);
 if(!VerifyRelease(File.ReadAllBytes(path),signature))throw new InvalidDataException();
 // Sans cela, le menu Démarrer relancerait l’ancienne version après la mise à jour.
 try{Retarget(path,release.tag_name.Substring(1));}catch{}
 return path;}
 const string UninstallKey=@"Software\Microsoft\Windows\CurrentVersion\Uninstall\BriquePulse";
 static void Retarget(string path,string newVersion){
 var root=Path.GetDirectoryName(Local("session"))+Path.DirectorySeparatorChar;
 var type=Type.GetTypeFromProgID("WScript.Shell");
 if(type!=null){
 var shell=Activator.CreateInstance(type);
 try{
 foreach(var where in new[]{Environment.SpecialFolder.Programs,Environment.SpecialFolder.DesktopDirectory}){
 var link=Path.Combine(Environment.GetFolderPath(where),"Brique Pulse.lnk");
 if(!File.Exists(link))continue;
 var shortcut=type.InvokeMember("CreateShortcut",System.Reflection.BindingFlags.InvokeMethod,null,shell,new object[]{link});
 var kind=shortcut.GetType();
 Func<string,object> get=name=>kind.InvokeMember(name,System.Reflection.BindingFlags.GetProperty,null,shortcut,null);
 Action<string,object> set=(name,value)=>kind.InvokeMember(name,System.Reflection.BindingFlags.SetProperty,null,shortcut,new[]{value});
 var target=get("TargetPath") as string;
 // Uniquement les raccourcis de Brique Pulse : un raccourci du même nom vers autre chose n’est pas touché.
 if(target==null||!target.StartsWith(root,StringComparison.OrdinalIgnoreCase))continue;
 set("TargetPath",path);set("WorkingDirectory",Path.GetDirectoryName(path));set("IconLocation",path+",0");
 kind.InvokeMember("Save",System.Reflection.BindingFlags.InvokeMethod,null,shortcut,null);}
 }finally{System.Runtime.InteropServices.Marshal.ReleaseComObject(shell);}}
 using(var key=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(UninstallKey,true)){
 if(key!=null){key.SetValue("DisplayVersion",newVersion);key.SetValue("DisplayIcon",path+",0");}}}
 static async Task<byte[]> Download(Release release,string name){
 var asset=release.assets.First(x=>x.name==name);
 if(!Newer(release.tag_name)||asset.browser_download_url!=github+"/download/"+release.tag_name+"/"+name)throw new InvalidDataException();
 using(var client=new HttpClient(new HttpClientHandler{UseCookies=false,AllowAutoRedirect=false}){MaxResponseContentBufferSize=16000000}){
 var uri=new Uri(asset.browser_download_url);
 for(int i=0;i<5;i++){
 using(var response=await client.GetAsync(uri)){
 if((int)response.StatusCode>=300&&(int)response.StatusCode<400){
 uri=new Uri(uri,response.Headers.Location);
 if(uri.Scheme!="https"||!uri.Host.EndsWith(".githubusercontent.com",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();continue;}
 response.EnsureSuccessStatusCode();
 var bytes=await response.Content.ReadAsByteArrayAsync();
 if(!ValidDigest(bytes,asset.digest))throw new InvalidDataException();
 return bytes;}}}
 throw new InvalidDataException();}
 void SavePlugin(){
 var plugins=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Roblox","Plugins");
 var dialog=new Microsoft.Win32.SaveFileDialog{FileName="BriqueStudio.lua",Filter="Plugin Roblox Studio|*.lua",Title="Enregistrer dans le dossier Plugins de Roblox Studio"};
 if(Directory.Exists(plugins))dialog.InitialDirectory=plugins;
 if(dialog.ShowDialog()!=true)return;
 try{
 using(var stream=typeof(Pulse).Assembly.GetManifestResourceStream("BriqueStudio.lua"))
 using(var target=File.Create(dialog.FileName))stream.CopyTo(target);
 MessageBox.Show("Place le fichier dans le dossier Plugins de Studio si nécessaire, puis redémarre Studio. Clique sur Brique Pulse et vérifie les événements avant de confirmer l’ajout au jeu.");
 }catch{MessageBox.Show("Impossible d’enregistrer le plugin.");}}
 async void ReleasePage(){
 var content=V(T("Brique Pulse   /   "+version,22,white,true),Gap(),Btn("Enregistrer le plugin Roblox Studio",SavePlugin,true),Gap(),Btn("Voir les publications GitHub   ↗",()=>Link(github)),Gap(6),Btn("Confidentialité et conditions   ↗",()=>Link("https://guspraxis.github.io/brique-pulse/confidentialite.html")),Gap(6),Btn("Exporter un diagnostic",SaveDiagnostic),Gap());
 var status=T("Vérification…",14,muted);content.Children.Add(status);
 content.Margin=new Thickness(22);
 var win=new Window{Title="Versions et mises à jour",Width=570,Height=510,Owner=IsVisible?this:null,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=B(bg),Content=new ScrollViewer{Content=content}};
 win.Show();
 try{
 await ReadReleases();var next=releases.FirstOrDefault(x=>Newer(x.tag_name));
 status.Text=next==null?"Tu utilises la dernière version connue.":"Nouvelle version disponible "+next.tag_name;
 if(next!=null){
 var button=Btn("Installer et ouvrir la nouvelle version",delegate{},true);
 button.Click+=async delegate{button.IsEnabled=false;try{
 var path=await Install(next);status.Text="Nouvelle version installée dans "+path;Process.Start(path);
 }catch{status.Text="Installation interrompue. Vérifie la connexion et l’empreinte sur GitHub.";button.IsEnabled=true;}};
 content.Children.Add(Gap());content.Children.Add(button);}
 foreach(var r in releases){content.Children.Add(Gap());content.Children.Add(Box(V(T(r.tag_name,16,blue,true),Gap(),T(r.body??"",14))));}}
 catch{status.Text="Historique indisponible. Réessaie plus tard.";}}

 // Diagnostic pour le support : versions, état des chargements et erreurs. Jamais de clé, de jeton, de webhook ni de chiffre du jeu.
 string Diagnostic(){
  var sb=new StringBuilder();
  sb.AppendLine("Diagnostic Brique Pulse "+version+"   ·   "+DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm")+" UTC");
  sb.AppendLine("Windows "+Environment.OSVersion.Version+(Environment.Is64BitOperatingSystem?" 64 bits":" 32 bits")+"   ·   CLR "+Environment.Version+"   ·   "+System.Globalization.CultureInfo.CurrentUICulture.Name);
  sb.AppendLine("Mode : "+(demo?"démonstration":id==""?"aucun jeu":key!=""?"statistiques privées":"données publiques")+(id!=""&&!demo?"   ·   jeu "+id:""));
  sb.AppendLine("Discord : "+(Webhook()!=null?"configuré":"non configuré")+"   ·   démarrage avec Windows : "+(ReadAutostart()!=null?"oui":"non")+"   ·   page "+page);
  if(warning!="")sb.AppendLine("Avertissement : "+warning);
  sb.AppendLine();sb.AppendLine("Chargements");
  foreach(var line in new[]{"Événements : "+eventStatus,"Tunnels : "+funnelStatus,"Économie : "+economyStatus,"Progression : "+progressStatus,"Nouveaux joueurs : "+newcomerStatus,"Robux : "+robuxStatus,"Robux temps réel : "+(realtimeStatus==""?"—":realtimeStatus)})
   sb.AppendLine("  "+line);
  var errors=metrics.Where(m=>m.err!=null).ToList();
  sb.AppendLine();sb.AppendLine(errors.Count==0?"Aucune erreur sur les séries Roblox.":"Séries en erreur");
  foreach(var m in errors)sb.AppendLine("  "+m.label+" ("+m.code+(m.dim!=null?" / "+m.dim:"")+") : "+m.err);
  return Regex.Replace(sb.ToString(),@"(?i)(bearer\s+|key=|token=)[^\s&]+","$1[masqué]");}

 void SaveDiagnostic(){
  var d=new Microsoft.Win32.SaveFileDialog{FileName="Diagnostic-Brique-Pulse.txt",Filter="Texte|*.txt"};
  if(d.ShowDialog()!=true)return;
  try{File.WriteAllText(d.FileName,Diagnostic(),new UTF8Encoding(true));}
  catch{MessageBox.Show("Enregistrement impossible à cet endroit.","Brique Pulse");}}

}

