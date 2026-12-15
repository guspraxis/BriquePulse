# -SkipVerify : compile seulement (intégration continue, sans signature officielle).
param([switch]$SkipVerify)
$framework = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
& $compiler /nologo /optimize+ /codepage:65001 "/lib:$framework\WPF" /r:PresentationCore.dll,PresentationFramework.dll,WindowsBase.dll,System.Xaml.dll,Microsoft.CSharp.dll,System.Net.Http.dll,System.Security.dll,System.Web.Extensions.dll /target:winexe "/win32icon:$PSScriptRoot\Brique.ico" "/resource:$PSScriptRoot\ReleaseKey.xml,ReleaseKey.xml" "/resource:$PSScriptRoot\BriquePulse.exe,BriquePulse.exe" "/resource:$PSScriptRoot\BriquePulse.sig,BriquePulse.sig" "/out:$PSScriptRoot\BriqueSetup.exe" "$PSScriptRoot\BriqueSetup.cs"
if ($LASTEXITCODE) {exit 1}
if ($SkipVerify) {exit 0}
$check=Start-Process -FilePath "$PSScriptRoot\BriqueSetup.exe" -ArgumentList '--verify' -WindowStyle Hidden -PassThru -Wait
if ($check.ExitCode -ne 0) {throw 'Signature incorrecte'}
