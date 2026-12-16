# -Test : version d'autotest (console) dans work\, qui exécute les vérifications intégrées et enregistre des captures des pages.
param([switch]$Test)
$framework = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
$flags = @('/nologo','/optimize+','/codepage:65001',"/lib:$framework\WPF",'/r:PresentationCore.dll,PresentationFramework.dll,WindowsBase.dll,System.Xaml.dll,System.Net.Http.dll,System.Security.dll,System.Windows.Forms.dll,System.Drawing.dll,System.Web.Extensions.dll')
$out = "$PSScriptRoot\BriquePulse.exe"
$target = '/target:winexe'
if ($Test) {
  New-Item -ItemType Directory -Force -Path "$PSScriptRoot\work" | Out-Null
  $out = "$PSScriptRoot\work\BriquePulseTest.exe"
  $target = '/target:exe'
  $flags += '/define:TEST'
}
& $compiler @flags $target "/win32icon:$PSScriptRoot\Brique.ico" "/resource:$PSScriptRoot\ReleaseKey.xml,ReleaseKey.xml" "/resource:$PSScriptRoot\BriqueStudio.lua,BriqueStudio.lua" "/out:$out" "$PSScriptRoot\BriquePulse.cs" "$PSScriptRoot\Dashboard.cs" "$PSScriptRoot\Connect.cs" "$PSScriptRoot\Onboarding.cs" "$PSScriptRoot\Release.cs" "$PSScriptRoot\Analysis.cs" "$PSScriptRoot\Bridge.cs" "$PSScriptRoot\Watch.cs" "$PSScriptRoot\Agent.cs" "$PSScriptRoot\Workspace.cs" "$PSScriptRoot\Alerts.cs" "$PSScriptRoot\Report.cs" "$PSScriptRoot\Features.cs" "$PSScriptRoot\Theme.cs" "$PSScriptRoot\Events.cs" "$PSScriptRoot\Stats.cs" "$PSScriptRoot\Ease.cs" "$PSScriptRoot\Simulation.cs" "$PSScriptRoot\Robux.cs"
if ($LASTEXITCODE) {exit 1}
