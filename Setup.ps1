$framework = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
& $compiler /nologo /optimize+ /codepage:65001 "/lib:$framework\WPF" /r:PresentationCore.dll,PresentationFramework.dll,WindowsBase.dll,System.Xaml.dll,Microsoft.CSharp.dll /target:winexe "/win32icon:$PSScriptRoot\Brique.ico" "/resource:$PSScriptRoot\ReleaseKey.xml,ReleaseKey.xml" "/resource:$PSScriptRoot\BriquePulse.exe,BriquePulse.exe" "/resource:$PSScriptRoot\BriquePulse.sig,BriquePulse.sig" "/out:$PSScriptRoot\BriqueSetup.exe" "$PSScriptRoot\BriqueSetup.cs"
if ($LASTEXITCODE) {exit 1}
$check=Start-Process -FilePath "$PSScriptRoot\BriqueSetup.exe" -ArgumentList '--verify' -WindowStyle Hidden -PassThru -Wait
if ($check.ExitCode -ne 0) {throw 'Signature incorrecte'}
