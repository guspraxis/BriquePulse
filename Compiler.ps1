$framework = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
$flags = @('/nologo','/optimize+','/codepage:65001',"/lib:$framework\WPF",'/r:PresentationCore.dll,PresentationFramework.dll,WindowsBase.dll,System.Xaml.dll,System.Net.Http.dll,System.Web.Extensions.dll')
& $compiler @flags /target:winexe "/out:$PSScriptRoot\BriquePulse.exe" "$PSScriptRoot\BriquePulse.cs"
if ($LASTEXITCODE) {exit 1}
