param(
    [string]$Repository = 'mooltymedia/MooltyZap',
    [string]$PicturesRepository = 'mooltymedia/MooltyZap-Images'
)

$ErrorActionPreference = 'Stop'

function Assert-Success([string]$Message) { if ($LASTEXITCODE -ne 0) { throw $Message } }

$owner, $name = $PicturesRepository -split '/'
$found = @(gh repo list $owner --limit 200 --json 'name,visibility' | ConvertFrom-Json | ForEach-Object { $_ } | Where-Object name -eq $name)
Assert-Success 'GitHub ne répond pas.'
if ($found.Count -eq 0) {
    gh repo create $PicturesRepository --private
    Assert-Success "Le dépôt privé des images n'a pas pu être créé."
}
elseif ($found[0].visibility -ne 'PRIVATE') { throw "$PicturesRepository doit être privé." }

$work = Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString('N'))
$null = New-Item -ItemType Directory $work
try {
    $key = Join-Path $work 'key'
    cmd /c ('ssh-keygen -q -t ed25519 -N "" -C mooltyzap-pictures -f "{0}"' -f $key)
    Assert-Success "La clé de lecture n'a pas pu être créée."
    gh repo deploy-key add "$key.pub" --repo $PicturesRepository --title 'MooltyZap TestFlight'
    Assert-Success "La clé de lecture n'a pas pu être ajoutée."
    cmd /c ('gh secret set PICTURES_KEY --repo {0} < "{1}"' -f $Repository, $key)
    Assert-Success "La clé de lecture n'a pas pu être envoyée à GitHub."
}
finally { Remove-Item $work -Recurse -Force }

Write-Host "Dépôt privé $PicturesRepository prêt, avec une clé en lecture seule pour TestFlight."
