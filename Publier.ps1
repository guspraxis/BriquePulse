# Publie une version officielle de Brique Pulse depuis ton PC Windows.
#
#   ./Publier.ps1 -Cle "D:\Coffre\BriquePulse-prive.xml"            compile, signe, vérifie, fabrique l'installateur
#   ./Publier.ps1 -Cle "D:\Coffre\BriquePulse-prive.xml" -GitHub    fait la même chose puis crée la publication GitHub (outil gh requis)
#   ./Publier.ps1 -NouvelleCle "D:\Coffre\BriquePulse-prive.xml"    crée une nouvelle paire de clés (à faire une seule fois)
#
# La clé privée ne doit jamais être dans le dossier du projet, ni envoyée à qui que ce soit.
# Elle sert uniquement sur ton PC. GitHub ne reçoit que le programme, sa signature et l'installateur.
# -DejaTeste sert uniquement à la répétition dans GitHub Actions, où les autotests viennent de passer.
param([string]$Cle, [string]$NouvelleCle, [switch]$GitHub, [switch]$DejaTeste)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

function Dans-Le-Projet([string]$chemin) {
  $complet = [IO.Path]::GetFullPath($chemin)
  return $complet.StartsWith([IO.Path]::GetFullPath($PSScriptRoot), [StringComparison]::OrdinalIgnoreCase)
}

if ($NouvelleCle) {
  if (Dans-Le-Projet $NouvelleCle) { throw "Range la clé privée hors du dossier du projet (par exemple sur une clé USB ou dans un coffre)." }
  if (Test-Path $NouvelleCle) { throw "$NouvelleCle existe déjà : rien n'est remplacé." }
  $rsa = New-Object Security.Cryptography.RSACryptoServiceProvider 3072
  $rsa.PersistKeyInCsp = $false
  [IO.File]::WriteAllText($NouvelleCle, $rsa.ToXmlString($true))
  [IO.File]::WriteAllText("$PSScriptRoot\ReleaseKey.xml", $rsa.ToXmlString($false))
  Write-Output "Clé privée enregistrée dans $NouvelleCle (garde une copie de secours hors ligne)."
  Write-Output "Clé publique écrite dans ReleaseKey.xml : commite-la avant de publier."
  Write-Output "Attention : les copies déjà installées avec l'ancienne clé ne pourront pas se mettre à jour toutes seules. Elles devront réinstaller avec le nouvel installateur."
  exit 0
}

if (-not $Cle) { throw "Indique la clé privée : ./Publier.ps1 -Cle 'chemin\vers\cle-privee.xml'" }
if (Dans-Le-Projet $Cle) { throw "La clé privée ne doit pas être dans le dossier du projet." }
if (-not (Test-Path $Cle)) { throw "Clé introuvable : $Cle" }

# 1. Une seule version partout.
$version = [regex]::Match((Get-Content Release.cs -Raw), 'const string version="([0-9.]+)"').Groups[1].Value
$setup = [regex]::Match((Get-Content BriqueSetup.cs -Raw), 'AssemblyVersion\("([0-9]+\.[0-9]+\.[0-9]+)').Groups[1].Value
$plugin = [regex]::Match((Get-Content BriqueStudio.lua -TotalCount 1), 'Brique Pulse ([0-9.]+)').Groups[1].Value
if ($version -ne $setup -or $version -ne $plugin) { throw "Versions différentes : appli $version, installateur $setup, plugin $plugin." }
$tag = "v$version"
Write-Output "Version $tag"

# 2. Autotests complets avant de publier quoi que ce soit.
if (-not $DejaTeste) {
  ./Compiler.ps1 -Test; if ($LASTEXITCODE) { throw "Compilation de test impossible" }
  & .\work\BriquePulseTest.exe | Write-Output
  if ($LASTEXITCODE) { throw "Les autotests ont échoué : rien n'est publié." }
}
New-Item -ItemType Directory -Force -Path "$PSScriptRoot\work" | Out-Null

# 3. Programme officiel et signature (RSA PKCS#1 v1.5, SHA-256), vérifiée avec la clé publique du dépôt.
./Compiler.ps1; if ($LASTEXITCODE) { throw "Compilation impossible" }
$exe = [IO.File]::ReadAllBytes("$PSScriptRoot\BriquePulse.exe")
$prive = New-Object Security.Cryptography.RSACryptoServiceProvider
$prive.PersistKeyInCsp = $false
$prive.FromXmlString([IO.File]::ReadAllText($Cle))
$signature = $prive.SignData($exe, 'SHA256')
$prive.Clear()
$public = New-Object Security.Cryptography.RSACryptoServiceProvider
$public.PersistKeyInCsp = $false
$public.FromXmlString([IO.File]::ReadAllText("$PSScriptRoot\ReleaseKey.xml"))
if (-not $public.VerifyData($exe, 'SHA256', $signature)) { throw "Cette clé privée ne correspond pas à ReleaseKey.xml." }
[IO.File]::WriteAllBytes("$PSScriptRoot\BriquePulse.sig", $signature)
Write-Output "Programme signé."

# 4. Installateur, qui revérifie lui-même la signature intégrée.
./Setup.ps1; if ($LASTEXITCODE) { throw "Installateur impossible" }
Write-Output "Installateur prêt : BriqueSetup.exe"

$sha = { param($f) (Get-FileHash $f -Algorithm SHA256).Hash.ToLower() }
$notes = @"
Brique Pulse $tag

Installation : télécharge BriqueSetup.exe et ouvre-le. Windows peut afficher « Windows a protégé votre ordinateur » tant que le programme n'a pas de certificat Authenticode : clique sur « Informations complémentaires » puis « Exécuter quand même ».

Empreintes SHA-256 :
- BriqueSetup.exe  $(& $sha BriqueSetup.exe)
- BriquePulse.exe  $(& $sha BriquePulse.exe)
- BriquePulse.sig  $(& $sha BriquePulse.sig)
"@
[IO.File]::WriteAllText("$PSScriptRoot\work\notes-$tag.md", $notes)
Write-Output $notes

if (-not $GitHub) {
  Write-Output "Pour publier : commite BriquePulse.exe, BriquePulse.sig et BriqueSetup.exe, puis relance avec -GitHub."
  exit 0
}
if (-not (Get-Command gh -ErrorAction SilentlyContinue)) { throw "Installe GitHub CLI (winget install GitHub.cli) puis lance « gh auth login »." }
if (git status --porcelain -- BriquePulse.exe BriquePulse.sig BriqueSetup.exe) { throw "Commite et pousse d'abord BriquePulse.exe, BriquePulse.sig et BriqueSetup.exe : le dépôt doit contenir exactement ce qui est publié." }
gh release create $tag BriqueSetup.exe BriquePulse.exe BriquePulse.sig --title "Brique Pulse $tag" --notes-file "work\notes-$tag.md"
if ($LASTEXITCODE) { throw "Publication GitHub impossible" }
Write-Output "Publication $tag créée. Les copies installées la proposeront dans Plus › Mises à jour."
