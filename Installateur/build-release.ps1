param(
    [Parameter(Mandatory)] [string]$OutputDirectory,
    [Parameter(Mandatory)] [string]$InnoSetupCompiler
)

$ErrorActionPreference = 'Stop'
$repository = Split-Path $PSScriptRoot -Parent
$version = ([xml](Get-Content "$repository\Directory.Build.props" -Raw)).SelectSingleNode('//Version').InnerText
$work = Join-Path ([IO.Path]::GetTempPath()) "mooltyzap-release-$([guid]::NewGuid().ToString('N'))"
$setup = Join-Path $OutputDirectory "MooltyZap-$version-setup.exe"
$complete = Join-Path $OutputDirectory "MooltyZap-$version-portable.zip"
$light = Join-Path $OutputDirectory "MooltyZap-$version-portable-no-dotnet.zip"

foreach ($file in $setup, $complete, $light) {
    if (Test-Path $file) { throw "Le fichier existe déjà : $file" }
}

function Invoke-Checked([string]$Program, [string[]]$Arguments) {
    & $Program @Arguments
    if ($LASTEXITCODE -ne 0) { throw "$Program a échoué (code $LASTEXITCODE)." }
}

New-Item -ItemType Directory -Force $OutputDirectory, "$work\light", "$work\complete" | Out-Null

try {
    Invoke-Checked 'dotnet' @('publish', "$repository\Sources\MooltyZap", '-p:PublishProfile=Portable', "-p:MooltyZapPublishDir=$work/light/", '--artifacts-path', "$work\artifacts-light", '-nologo', '-v', 'q')
    Invoke-Checked 'dotnet' @('publish', "$repository\Sources\MooltyZap", '-p:PublishProfile=Complete', "-p:MooltyZapCompletePublishDir=$work/complete/", '--artifacts-path', "$work\artifacts-complete", '-nologo', '-v', 'q')

    foreach ($directory in "$work\light", "$work\complete") {
        if (Get-ChildItem $directory | Where-Object { ($_.PSIsContainer -and $_.Name -ne 'Images') -or $_.Name -eq 'config.json' -or $_.Name -like 'mooltyzap.db*' -or $_.Name -eq 'MooltyZap.dll' }) { throw "Fichier inattendu dans $directory" }
        $pictures = @(Get-ChildItem "$directory\Images" -Filter '*.jpg' -ErrorAction SilentlyContinue)
        if ($pictures.Count -eq 0) { throw "Aucune image de film dans $directory : renseigner MooltyZapPictures dans Local.props." }
    }

    Compress-Archive -Path "$work\light\*" -DestinationPath $light
    Compress-Archive -Path "$work\complete\*" -DestinationPath $complete
    Invoke-Checked $InnoSetupCompiler @('/Qp', "/DAppVersion=$version", "/DSourceDir=$work\complete", "/O$OutputDirectory", "$PSScriptRoot\MooltyZap.iss")
}
finally {
    Remove-Item $work -Recurse -Force
}

"$($pictures.Count) images de films"
Get-Item $setup, $complete, $light | ForEach-Object {
    [pscustomobject]@{ Name = $_.Name; Megabytes = [math]::Round($_.Length / 1MB, 1); Sha256 = (Get-FileHash $_.FullName).Hash.ToLowerInvariant() }
} | Format-Table -AutoSize -Wrap
