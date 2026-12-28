param(
    [Parameter(Mandatory)][string]$KeyStore,
    [Parameter(Mandatory)][string]$OutputDirectory,
    [string]$KeyAlias = 'mooltyzap'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$project = Join-Path $root 'Sources\MooltyZap.Mobile\MooltyZap.Mobile.csproj'
$keyPath = (Resolve-Path $KeyStore).Path

if ($keyPath.StartsWith($root + '\', [StringComparison]::OrdinalIgnoreCase)) { throw 'La clé doit rester hors du dépôt.' }

$localProps = Join-Path $root 'Local.props'
if (-not (Test-Path $localProps)) { throw 'Local.props manque.' }
$local = [xml](Get-Content $localProps -Raw -Encoding UTF8)
if (-not $local.SelectSingleNode('//MooltyZapSyncServer').InnerText) { throw 'MooltyZapSyncServer manque dans Local.props.' }
if (-not $local.SelectSingleNode('//MooltyZapMobilePictures | //MooltyZapPictures').InnerText) { throw 'MooltyZapMobilePictures manque dans Local.props.' }

$version = ([xml](Get-Content "$root\Directory.Build.props" -Raw)).SelectSingleNode('//Version').InnerText
$output = (New-Item -ItemType Directory -Force $OutputDirectory).FullName
$target = Join-Path $output "MooltyZap-$version-android.aab"
if (Test-Path $target) { throw "Le fichier existe déjà : $target" }

if (-not $env:MOOLTYZAP_KEY_PASSWORD) {
    $secret = Read-Host 'Mot de passe de la clé' -AsSecureString
    $env:MOOLTYZAP_KEY_PASSWORD = (New-Object Net.NetworkCredential '', $secret).Password
    $clear = $true
}

$work = Join-Path $env:TEMP ('mooltyzap-aab-' + [guid]::NewGuid().ToString('N').Substring(0, 8))
try {
    dotnet publish $project -f net11.0-android -c Release -p:AndroidPackageFormat=aab -p:AndroidKeyStore=true "-p:AndroidSigningKeyStore=$keyPath" "-p:AndroidSigningKeyAlias=$KeyAlias" -p:AndroidSigningStorePass=env:MOOLTYZAP_KEY_PASSWORD -p:AndroidSigningKeyPass=env:MOOLTYZAP_KEY_PASSWORD --artifacts-path $work -nologo -v q
    if ($LASTEXITCODE -ne 0) { throw 'La fabrication a échoué.' }
    $bundle = Get-ChildItem (Join-Path $work 'publish') -Recurse -Filter '*-Signed.aab' | Select-Object -First 1
    if (-not $bundle) { throw 'Aucun fichier signé.' }

    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $archive = [IO.Compression.ZipFile]::OpenRead($bundle.FullName)
    try { $pictures = @($archive.Entries | Where-Object FullName -match '^base/assets/Images/[^/]+\.(jpg|webp)$').Count }
    finally { $archive.Dispose() }
    if ($pictures -eq 0) { throw 'Aucune image de film dans le paquet.' }

    Copy-Item $bundle.FullName $target
}
finally {
    if ($clear) { Remove-Item Env:MOOLTYZAP_KEY_PASSWORD }
    if (Test-Path $work) { Remove-Item $work -Recurse -Force }
}

"$pictures images de films"
Get-Item $target | Select-Object Name, Length
