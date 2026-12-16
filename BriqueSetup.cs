using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Security.Cryptography;
using System.Reflection;
using System.Web.Script.Serialization;
using Microsoft.Win32;
[assembly:AssemblyVersion("3.2.0.0")]
[assembly:AssemblyProduct("Brique Pulse")]
class Setup{
 // Version unique : lue depuis AssemblyVersion pour éviter les oublis entre le titre, le dossier et l'assembly.
 static readonly string Version=Assembly.GetExecutingAssembly().GetName().Version.ToString(3);
 // Même clé que Release.cs, qui met à jour la version affichée après une mise à jour intégrée.
 const string UninstallKey=@"Software\Microsoft\Windows\CurrentVersion\Uninstall\BriquePulse";
 static string Root(){return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"BriquePulse");}
 static string Destination(){return Path.Combine(Root(),"v"+Version,"BriquePulse.exe");}
 static string Uninstaller(){return Path.Combine(Root(),"BriqueSetup.exe");}

 static byte[] Read(string name){
  using(var input=Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
  using(var b=new MemoryStream()){input.CopyTo(b);return b.ToArray();}}

 static bool Verify(byte[] data){
  using(var rsa=new RSACryptoServiceProvider()){
   rsa.PersistKeyInCsp=false;
   rsa.FromXmlString(Encoding.UTF8.GetString(Read("ReleaseKey.xml")));
   return rsa.VerifyData(data,"SHA256",Read("BriquePulse.sig"));}}

 // Erreur avec un message destiné à l'utilisateur.
 class SetupException:Exception{public SetupException(string m,Exception inner=null):base(m,inner){}}

 static void WriteProgram(string path,byte[] exe){
  Directory.CreateDirectory(Path.GetDirectoryName(path));
  // Déjà installé et intact (l'application peut être ouverte) : rien à réécrire.
  if(File.Exists(path)&&File.ReadAllBytes(path).SequenceEqual(exe))return;
  // Écriture dans un fichier temporaire vérifié, puis remplacement. Une copie abîmée
  // par une installation précédente est ainsi réparée au lieu de bloquer l'installation.
  var temp=path+".tmp";
  try{
   File.WriteAllBytes(temp,exe);
   if(!Verify(File.ReadAllBytes(temp)))throw new SetupException("Le fichier écrit sur le disque ne correspond pas à la signature. Un antivirus l'a peut-être modifié.");
   if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);}
  catch(IOException e){throw new SetupException("Impossible d'écrire "+path+". Ferme Brique Pulse s'il est ouvert, puis réessaie.",e);}
  catch(UnauthorizedAccessException e){throw new SetupException("Accès refusé à "+path+". Vérifie les droits du dossier ou ton antivirus.",e);}
  finally{try{if(File.Exists(temp))File.Delete(temp);}catch{}}
  if(!Verify(File.ReadAllBytes(path)))throw new SetupException("La copie installée ne correspond pas à la signature.");}

 static IEnumerable<string> ShortcutPaths(bool desktop){
  yield return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),"Brique Pulse.lnk");
  if(desktop)yield return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),"Brique Pulse.lnk");}

 // Vrai si le raccourci existant pointe vers Brique Pulse. Un raccourci du même nom vers autre chose n'est jamais touché.
 static bool Ours(dynamic shortcut){return ((string)shortcut.TargetPath).StartsWith(Root()+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase);}

 static void CreateShortcuts(string path,bool desktop){
  dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
  foreach(var link in ShortcutPaths(desktop)){
   dynamic shortcut=shell.CreateShortcut(link);
   if(File.Exists(link)&&!Ours(shortcut))continue;
   shortcut.TargetPath=path;shortcut.WorkingDirectory=Path.GetDirectoryName(path);shortcut.IconLocation=path+",0";shortcut.Save();}}

 // Inscription dans « Applications installées » de Windows, avec une copie de l'installateur qui sert de désinstallateur.
 static void Register(string path){
  var self=Path.GetFullPath(Assembly.GetExecutingAssembly().Location);
  if(!String.Equals(self,Path.GetFullPath(Uninstaller()),StringComparison.OrdinalIgnoreCase))File.Copy(self,Uninstaller(),true);
  using(var key=Registry.CurrentUser.CreateSubKey(UninstallKey)){
   key.SetValue("DisplayName","Brique Pulse");
   key.SetValue("DisplayVersion",Version);
   key.SetValue("Publisher","Brique");
   key.SetValue("DisplayIcon",path+",0");
   key.SetValue("InstallLocation",Root());
   key.SetValue("UninstallString","\""+Uninstaller()+"\" --uninstall");
   key.SetValue("NoModify",1,RegistryValueKind.DWord);
   key.SetValue("NoRepair",1,RegistryValueKind.DWord);
   key.SetValue("EstimatedSize",(int)(new FileInfo(path).Length/1024),RegistryValueKind.DWord);}}

 static string Install(bool desktop){
  var exe=Read("BriquePulse.exe");
  if(!Verify(exe))throw new SetupException("Le programme intégré à l'installateur n'a pas une signature valide. Télécharge à nouveau l'installateur depuis GitHub.");
  var path=Destination();
  WriteProgram(path,exe);
  try{CreateShortcuts(path,desktop);}
  catch(Exception e){throw new SetupException("Brique Pulse est installé dans "+path+", mais les raccourcis n'ont pas pu être créés.",e);}
  // Non bloquant : sans cette inscription, l'application fonctionne, seule l'entrée de désinstallation manque.
  try{Register(path);}catch{}
  return path;}

 // Invalide chez Roblox la session enregistrée par Brique Pulse (même format que Connect.cs), avant d'effacer les données.
 static void RevokeSavedSession(){
  try{
   var file=Path.Combine(Root(),"session.bin");
   if(!File.Exists(file))return;
   var json=Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(file),null,DataProtectionScope.CurrentUser));
   var session=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(json);
   object client,refresh;
   if(session==null||!session.TryGetValue("client",out client)||!session.TryGetValue("refresh",out refresh)||client==null||refresh==null)return;
   using(var http=new HttpClient{Timeout=TimeSpan.FromSeconds(10)})
   using(var form=new FormUrlEncodedContent(new Dictionary<string,string>{{"token",refresh.ToString()},{"client_id",client.ToString()}}))
    http.PostAsync("https://apis.roblox.com/oauth/v1/token/revoke",form).Wait();
  }catch{}}

 static int Uninstall(){
  if(MessageBox.Show("Désinstaller Brique Pulse de ce compte Windows ?","Désinstallation de Brique Pulse",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return 1;
  var removeData=MessageBox.Show("Supprimer aussi tes données sur ce PC (historique, rapports, connexion Roblox enregistrée) ?\n\nNon : elles restent dans "+Root()+" pour une prochaine installation.","Désinstallation de Brique Pulse",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes;
  var self=Path.GetFullPath(Assembly.GetExecutingAssembly().Location);
  try{
   dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
   foreach(var link in ShortcutPaths(true))if(File.Exists(link)&&Ours(shell.CreateShortcut(link)))File.Delete(link);
   if(Directory.Exists(Root())){
    foreach(var dir in Directory.GetDirectories(Root()))
     if(Regex.IsMatch(Path.GetFileName(dir),@"^v\d+\.\d+\.\d+$"))Directory.Delete(dir,true);
    if(removeData){
     RevokeSavedSession();
     foreach(var dir in Directory.GetDirectories(Root()))Directory.Delete(dir,true);
     foreach(var file in Directory.GetFiles(Root()))if(!String.Equals(Path.GetFullPath(file),self,StringComparison.OrdinalIgnoreCase))File.Delete(file);}}
   Registry.CurrentUser.DeleteSubKey(UninstallKey,false);}
  catch(Exception e){
   MessageBox.Show("Désinstallation incomplète : "+e.Message+"\n\nFerme Brique Pulse s'il est ouvert, puis relance la désinstallation.","Désinstallation de Brique Pulse",MessageBoxButton.OK,MessageBoxImage.Error);
   return 1;}
  // Le désinstallateur ne peut pas se supprimer pendant qu'il tourne : Windows le fait juste après sa fermeture.
  if(String.Equals(self,Path.GetFullPath(Uninstaller()),StringComparison.OrdinalIgnoreCase)){
   try{Process.Start(new ProcessStartInfo("cmd.exe","/c ping 127.0.0.1 -n 3 >nul & del /f /q \""+self+"\" & rmdir \""+Root()+"\""){CreateNoWindow=true,UseShellExecute=false,WindowStyle=ProcessWindowStyle.Hidden});}catch{}}
  MessageBox.Show("Brique Pulse est désinstallé."+(removeData?"\n\nTu peux aussi vérifier dans les paramètres de ton compte Roblox que Brique n'a plus d'accès.":""),"Désinstallation de Brique Pulse",MessageBoxButton.OK,MessageBoxImage.Information);
  return 0;}

 [STAThread]static int Main(string[] args){
  if(args.Length==1&&args[0]=="--verify")return Verify(Read("BriquePulse.exe"))?0:1;
  if(args.Length==1&&args[0]=="--uninstall")return Uninstall();
  var app=new Application();
  var win=new Window{Title="Installation de Brique Pulse",Width=540,Height=390,WindowStartupLocation=WindowStartupLocation.CenterScreen,Background=new SolidColorBrush(Color.FromRgb(19,18,17)),ResizeMode=ResizeMode.NoResize};
  var v=new StackPanel{Margin=new Thickness(30)};
  v.Children.Add(new TextBlock{Text="Brique Pulse  /  "+Version,FontSize=29,Foreground=Brushes.White,FontWeight=FontWeights.Bold});
  v.Children.Add(new TextBlock{Text="Installation pour ton compte Windows avec raccourci dans le menu Démarrer.\n\n"+Destination(),Foreground=new SolidColorBrush(Color.FromRgb(156,150,141)),FontSize=14,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,20,0,18)});
  var desktop=new CheckBox{Content="Ajouter un raccourci sur le bureau",Foreground=Brushes.White};
  v.Children.Add(desktop);
  var run=new Button{Content="Installer et ouvrir Brique Pulse   →",Padding=new Thickness(16),Margin=new Thickness(0,24,0,0),FontSize=15,FontWeight=FontWeights.Bold,Background=new SolidColorBrush(Color.FromRgb(217,98,59)),Foreground=new SolidColorBrush(Color.FromRgb(255,246,240)),BorderThickness=new Thickness(0)};
  run.Click+=delegate{
   string path;
   try{path=Install(desktop.IsChecked==true);}
   catch(SetupException e){MessageBox.Show(win,e.Message,"Installation interrompue",MessageBoxButton.OK,MessageBoxImage.Error);return;}
   catch(Exception e){MessageBox.Show(win,"Installation interrompue : "+e.Message+"\n\nTu peux utiliser la version portable officielle.","Installation interrompue",MessageBoxButton.OK,MessageBoxImage.Error);return;}
   // L'installation est terminée : un échec au lancement ne doit pas être présenté comme un échec d'installation.
   try{Process.Start(path);}
   catch(Exception e){MessageBox.Show(win,"Brique Pulse est installé, mais n'a pas pu être ouvert : "+e.Message+"\n\nLance-le depuis le menu Démarrer.","Installation terminée",MessageBoxButton.OK,MessageBoxImage.Warning);}
   win.Close();};
  v.Children.Add(run);win.Content=v;app.Run(win);return 0;}}
