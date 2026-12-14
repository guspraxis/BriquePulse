$framework = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
$flags = @('/nologo','/optimize+','/codepage:65001',"/lib:$framework\WPF",'/r:PresentationCore.dll,PresentationFramework.dll,WindowsBase.dll,System.Xaml.dll,System.Net.Http.dll,System.Security.dll,System.Windows.Forms.dll,System.Drawing.dll,System.Web.Extensions.dll')
$clientFile=Join-Path $PSScriptRoot 'RobloxClient.txt'
if (Test-Path -LiteralPath $clientFile) {
    $clientNumber=(Get-Content -Raw -LiteralPath $clientFile).Trim()
    if ($clientNumber -notmatch '^[0-9]{1,40}$') { throw 'Seul le Client ID numérique public est accepté.' }
    $flags += "/resource:$clientFile,RobloxClient.txt"
}
& $compiler @flags /target:winexe "/win32icon:$PSScriptRoot\Brique.ico" "/resource:$PSScriptRoot\ReleaseKey.xml,ReleaseKey.xml" "/resource:$PSScriptRoot\BriqueStudio.lua,BriqueStudio.lua" "/out:$PSScriptRoot\BriquePulse.exe" "$PSScriptRoot\BriquePulse.cs" "$PSScriptRoot\Dashboard.cs" "$PSScriptRoot\Connect.cs" "$PSScriptRoot\Onboarding.cs" "$PSScriptRoot\Release.cs" "$PSScriptRoot\Analysis.cs" "$PSScriptRoot\Bridge.cs" "$PSScriptRoot\Watch.cs" "$PSScriptRoot\Agent.cs" "$PSScriptRoot\Workspace.cs"
if ($LASTEXITCODE) {exit 1}
