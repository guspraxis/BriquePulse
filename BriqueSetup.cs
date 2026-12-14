using System;
using System.IO;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Security.Cryptography;
using System.Reflection;
[assembly:AssemblyVersion("3.2.0.0")]
[assembly:AssemblyProduct("Brique Pulse")]
class Setup{
 static byte[] Read(string name){
 using(var input=Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
 using(var b=new MemoryStream()){input.CopyTo(b);return b.ToArray();}}
 static bool Verify(byte[] data){
 using(var rsa=new RSACryptoServiceProvider()){
 rsa.PersistKeyInCsp=false;
 rsa.FromXmlString(System.Text.Encoding.UTF8.GetString(Read("ReleaseKey.xml")));
 return rsa.VerifyData(data,"SHA256",Read("BriquePulse.sig"));}}
 static string Destination(){return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"BriquePulse","v3.2.0","BriquePulse.exe");}
 static void Install(bool desktop){
 var path=Destination();var exe=Read("BriquePulse.exe");
 if(!Verify(exe))throw new InvalidDataException();
 Directory.CreateDirectory(Path.GetDirectoryName(path));
 if(!File.Exists(path)){using(var file=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))file.Write(exe,0,exe.Length);}
 if(!Verify(File.ReadAllBytes(path)))throw new InvalidDataException();
 dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
 foreach(var where in new[]{Environment.SpecialFolder.Programs,Environment.SpecialFolder.DesktopDirectory}){
 if(!desktop&&where==Environment.SpecialFolder.DesktopDirectory)continue;
 var dir=Environment.GetFolderPath(where);
 var link=Path.Combine(dir,"Brique Pulse.lnk");
 dynamic shortcut=shell.CreateShortcut(link);
 if(File.Exists(link)&&!((string)shortcut.TargetPath).StartsWith(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"BriquePulse")+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))continue;
 shortcut.TargetPath=path;shortcut.WorkingDirectory=Path.GetDirectoryName(path);shortcut.IconLocation=path+",0";shortcut.Save();}
 Process.Start(path);}
 [STAThread]static int Main(string[] args){
 if(args.Length==1&&args[0]=="--verify")return Verify(Read("BriquePulse.exe"))?0:1;
 var app=new Application();
 var win=new Window{Title="Installation de Brique Pulse",Width=540,Height=390,WindowStartupLocation=WindowStartupLocation.CenterScreen,Background=new SolidColorBrush(Color.FromRgb(17,21,30)),ResizeMode=ResizeMode.NoResize};
 var v=new StackPanel{Margin=new Thickness(30)};
 v.Children.Add(new TextBlock{Text="Brique Pulse  /  3.2",FontSize=29,Foreground=Brushes.White,FontWeight=FontWeights.Bold});
 v.Children.Add(new TextBlock{Text="Installation pour ton compte Windows avec raccourci dans le menu Démarrer.\n\n"+Destination(),Foreground=Brushes.LightSteelBlue,FontSize=14,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,20,0,18)});
 var desktop=new CheckBox{Content="Ajouter un raccourci sur le bureau",Foreground=Brushes.White};
 v.Children.Add(desktop);
 var run=new Button{Content="Installer et ouvrir Brique Pulse   →",Padding=new Thickness(16),Margin=new Thickness(0,24,0,0),FontSize=15,FontWeight=FontWeights.Bold,Background=Brushes.LightSkyBlue};
 run.Click+=delegate{try{Install(desktop.IsChecked==true);win.Close();}catch{MessageBox.Show("Installation interrompue. Vérifie le dossier de destination ou utilise la version portable officielle.");}};
 v.Children.Add(run);win.Content=v;app.Run(win);return 0;}}
