using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Security.Cryptography;
using System.Reflection;
[assembly:AssemblyVersion("3.1.0.0")]
[assembly:AssemblyProduct("Brique Pulse")]
class Setup{
 // Version unique : lue depuis AssemblyVersion pour éviter les oublis entre le titre, le dossier et l'assembly.
 static readonly string Version=Assembly.GetExecutingAssembly().GetName().Version.ToString(3);
 static string Root(){return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"BriquePulse");}
 static string Destination(){return Path.Combine(Root(),"v"+Version,"BriquePulse.exe");}

 static byte[] Read(string name){
  using(var input=Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
  using(var b=new MemoryStream()){input.CopyTo(b);return b.ToArray();}}

 static bool Verify(byte[] data){
  using(var rsa=new RSACryptoServiceProvider()){
   rsa.PersistKeyInCsp=false;
   rsa.FromXmlString(System.Text.Encoding.UTF8.GetString(Read("ReleaseKey.xml")));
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

 static void CreateShortcuts(string path,bool desktop){
  dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
  foreach(var where in new[]{Environment.SpecialFolder.Programs,Environment.SpecialFolder.DesktopDirectory}){
   if(!desktop&&where==Environment.SpecialFolder.DesktopDirectory)continue;
   var link=Path.Combine(Environment.GetFolderPath(where),"Brique Pulse.lnk");
   dynamic shortcut=shell.CreateShortcut(link);
   // Ne jamais remplacer un raccourci du même nom qui pointe vers autre chose que Brique Pulse.
   if(File.Exists(link)&&!((string)shortcut.TargetPath).StartsWith(Root()+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))continue;
   shortcut.TargetPath=path;shortcut.WorkingDirectory=Path.GetDirectoryName(path);shortcut.IconLocation=path+",0";shortcut.Save();}}

 static string Install(bool desktop){
  var exe=Read("BriquePulse.exe");
  if(!Verify(exe))throw new SetupException("Le programme intégré à l'installateur n'a pas une signature valide. Télécharge à nouveau l'installateur depuis GitHub.");
  var path=Destination();
  WriteProgram(path,exe);
  try{CreateShortcuts(path,desktop);}
  catch(Exception e){throw new SetupException("Brique Pulse est installé dans "+path+", mais les raccourcis n'ont pas pu être créés.",e);}
  return path;}

 [STAThread]static int Main(string[] args){
  if(args.Length==1&&args[0]=="--verify")return Verify(Read("BriquePulse.exe"))?0:1;
  var app=new Application();
  var win=new Window{Title="Installation de Brique Pulse",Width=540,Height=390,WindowStartupLocation=WindowStartupLocation.CenterScreen,Background=new SolidColorBrush(Color.FromRgb(17,21,30)),ResizeMode=ResizeMode.NoResize};
  var v=new StackPanel{Margin=new Thickness(30)};
  v.Children.Add(new TextBlock{Text="Brique Pulse  /  "+Version,FontSize=29,Foreground=Brushes.White,FontWeight=FontWeights.Bold});
  v.Children.Add(new TextBlock{Text="Installation pour ton compte Windows avec raccourci dans le menu Démarrer.\n\n"+Destination(),Foreground=Brushes.LightSteelBlue,FontSize=14,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,20,0,18)});
  var desktop=new CheckBox{Content="Ajouter un raccourci sur le bureau",Foreground=Brushes.White};
  v.Children.Add(desktop);
  var run=new Button{Content="Installer et ouvrir Brique Pulse   →",Padding=new Thickness(16),Margin=new Thickness(0,24,0,0),FontSize=15,FontWeight=FontWeights.Bold,Background=Brushes.LightSkyBlue};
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
