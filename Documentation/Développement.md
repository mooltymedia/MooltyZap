# Développer MooltyZap

MooltyZap est un jeu : une image de film, un nuage de mots où le titre est mélangé à ceux de films du même genre, et trente secondes pour le retrouver. Il se compose d'une application Windows et d'une application mobile (Android et iPhone) qui partagent les mêmes règles, les mêmes textes et la même base. Tout se passe sur l'appareil, sans compte. Un petit serveur, facultatif, sert seulement à relier plusieurs appareils.

## Organisation

| Dossier | Contenu |
|---|---|
| `Sources/MooltyZap.Core` | Catalogue des films, règles du jeu, profils, scores, base SQLite, textes dans les six langues, sons et modèles de vue des écrans |
| `Sources/MooltyZap.Core/Catalog` | `catalog.json` : les films, leurs titres dans les six langues, leur pays et leur notoriété |
| `Sources/MooltyZap.Core/Game` | Le choix des films, le nuage de mots, la vérification de la réponse et les points |
| `Sources/MooltyZap.Core/Updates` | La mise à jour de l'application Windows : recherche sur GitHub, téléchargement vérifié, remplacement des fichiers |
| `Sources/MooltyZap.Core/Sync` | La liaison entre appareils : invitation, chiffrement, fusion |
| `Sources/MooltyZap.Core/Cloud` | La copie dans iCloud, chiffrée avec une clé du trousseau iCloud, pour retrouver ses scores après une réinstallation sur iPhone, et son effacement depuis les réglages |
| `Sources/MooltyZap.Server` | Le serveur de synchronisation, qui ne garde que des données chiffrées |
| `Sources/MooltyZap` | L'application Windows (WPF) |
| `Sources/MooltyZap.Mobile` | L'application mobile (.NET MAUI) |
| `Installateur` | L'installateur Windows (Inno Setup) et le script qui fabrique les fichiers d'une version |
| `Tests/MooltyZap.Tests` | Tests de la logique, de la base, des mises à jour et des modèles de vue |

L'application existe en français, anglais, espagnol, portugais, allemand et italien.

## Les images des films

Les images ne sont pas dans le dépôt. Sans elles, tout compile et les tests passent, mais l'application indique qu'aucune image n'est installée et ne propose pas de partie.

Pour jouer, préparer un dossier d'images au format JPEG, une par film, nommées avec le numéro Wikidata du film donné par `catalog.json` (par exemple `Q151599.jpg`). Un film sans image n'est jamais proposé, mais son titre peut servir dans les nuages de mots. À l'inverse, l'image d'un film absent de `catalog.json` peut rester dans le dossier : `Sources/CatalogPictures.props` la laisse hors des applications.

Donner ensuite ce dossier dans un fichier `Local.props`, à la racine du dépôt. Ce fichier est ignoré par git :

```xml
<Project>
  <PropertyGroup>
    <MooltyZapPictures>D:\Images\MooltyZap</MooltyZapPictures>
    <MooltyZapPublishDir>D:\Applications\MooltyZap\</MooltyZapPublishDir>
  </PropertyGroup>
</Project>
```

| Propriété | Rôle |
|---|---|
| `MooltyZapPictures` | Le dossier des images, copiées à côté de l'application Windows et embarquées dans l'application mobile |
| `MooltyZapMobilePictures` | Facultatif : un autre dossier d'images pour l'application mobile, en `.jpg` ou en `.webp`, plus léger |
| `MooltyZapPublishDir` | Facultatif : le dossier où publier l'application Windows |

Les images restent la propriété de leurs ayants droit : ne pas les ajouter au dépôt.

## Compiler, tester, lancer

Il faut le SDK .NET 11 et, pour le projet mobile, les outils MAUI (`dotnet workload restore` à la racine du dépôt). Sans eux, compiler les projets un par un (`dotnet build Sources/MooltyZap`).

```
dotnet build MooltyZap.slnx
dotnet run --project Tests/MooltyZap.Tests
dotnet run --project Sources/MooltyZap
```

Les données (base `mooltyzap.db`, réglages `config.json`, dossiers `Sauvegardes` et `Journaux`) se rangent à côté de l'exécutable, sauf si `config.json` ou la variable d'environnement `MooltyZap__DataDirectory` donne un autre dossier. Lancée avec `dotnet run` ou depuis Visual Studio, l'application les range dans un dossier `Données` placé deux niveaux au-dessus du dépôt.

Pour enregistrer une capture de chaque écran, sans toucher aux données :

```
MooltyZap.exe --capture=<dossier> --language=fr
```

Langues possibles : `fr`, `en`, `es`, `pt`, `de`, `it`. `--size=1920x1080` choisit la taille des images.

Un seul MooltyZap peut être ouvert par session Windows, quel que soit son dossier : installateur, version portable ou Microsoft Store. Un second lancement ramène au premier plan la fenêtre ouverte, ou prévient si elle ne répond pas. Le verrou s'appelle `MooltyMedia.MooltyZap` ; l'installateur (`AppMutex`) attend le même. Une version compilée en `Debug` a son propre verrou, et n'est donc pas gênée par un MooltyZap installé. Pour essayer une version publiée à côté d'une autre, lui donner un autre nom : `-p:MooltyZapInstanceName=<nom>`. Les captures d'écran n'utilisent pas le verrou.

## Publier l'application Windows

```
dotnet publish Sources/MooltyZap -p:PublishProfile=Portable
```

Le profil `Portable` publie une version légère, pour un PC qui a déjà .NET 11. Le profil `Complete` publie une version qui contient .NET ; il sert à l'installateur et au zip portable.

### Microsoft Store

`Installateur/Store/build-store-package.ps1` fabrique le paquet MSIX, non signé : le magasin le signe. L'identité vient de Partner Center :

```powershell
.\Installateur\Store\build-store-package.ps1 -OutputDirectory D:\Releases -IdentityName <nom> -Publisher <éditeur>
```

La version du magasin ne cherche pas de mise à jour. Comme Windows efface ses données à la désinstallation, elle garde une copie des profils et des scores dans `Documents\MooltyZap`, sans la clé de liaison des appareils. La variable `MooltyZap__BackupDirectory` active cette copie dans une version ordinaire, pour l'essayer.

La tâche GitHub `MooltyZap Microsoft Store` (`.github/workflows/windows-store.yml`), lancée à la main, installe un paquet d'essai, joue, le met à jour, le réinstalle (`Tests/Store/check-store-package.ps1`), puis lance le contrôle de Microsoft. Ses images sont de simples aplats.

### Sortir une version

Le numéro est le même sur Windows, Microsoft Store, Android et iPhone. Il monte dès qu'un paquet modifié est donné à quelqu'un, même pour un essai : un même numéro veut dire le même contenu partout. Tant que rien n'est public, le `CHANGELOG.md` garde une seule partie "en préparation", qui prend le numéro en cours.

Changer `Version` dans `Directory.Build.props`, mettre à jour le `CHANGELOG.md`, puis, avec [Inno Setup 6](https://jrsoftware.org/isinfo.php) :

```powershell
.\Installateur\build-release.ps1 -OutputDirectory D:\Releases -InnoSetupCompiler "<dossier d'Inno Setup>\ISCC.exe"
```

| Fichier | Pour qui |
|---|---|
| `MooltyZap-<version>-setup.exe` | Tout le monde : contient .NET. Les données vont dans `%LOCALAPPDATA%\MooltyMedia\MooltyZap` et restent après une désinstallation |
| `MooltyZap-<version>-portable.zip` | À décompresser où l'on veut, contient .NET. Les données restent à côté de l'exécutable |
| `MooltyZap-<version>-portable-no-dotnet.zip` | La même chose en léger, pour un PC qui a déjà .NET 11 |

Le script s'arrête s'il n'y a aucune image ou si un fichier de cette version existe déjà.

Joindre les trois fichiers, sans changer leur nom, à une version GitHub étiquetée `v<version>`. Au démarrage, l'application demande à GitHub la dernière version publiée. Si elle est plus récente, un bandeau propose de l'installer. Le fichier téléchargé est comparé à l'empreinte donnée par GitHub. Les données ne sont jamais remplacées ; le dossier `Images` est renouvelé. La recherche se coupe dans les réglages.

## La synchronisation

Relier deux appareils partage les profils et les manches jouées. Les données sont chiffrées sur l'appareil ; le serveur ne reçoit jamais la clé. Sans adresse de serveur, tout ce qui concerne la liaison est caché dans l'application.

Les versions jusqu'à la 1.0.4 avaient un profil enfant et refusent un profil ou une manche sans le champ `isChild`. Ce champ est donc toujours envoyé : `false` pour un profil, et la valeur de la partie pour une manche. Une manche marquée `true` compte dans les scores, pas dans la cote.

L'adresse se donne à la compilation, dans `Local.props` :

```xml
<MooltyZapSyncServer>https://sync.example.com</MooltyZapSyncServer>
```

Sur Windows, la variable d'environnement `MooltyZap__SyncServer` la remplace pour un essai :

```powershell
$env:ASPNETCORE_URLS = 'http://127.0.0.1:5082'
dotnet run --project Sources/MooltyZap.Server
```

Pour l'installer, publier `Sources/MooltyZap.Server` dans un dossier `app`, à côté d'un dossier `data` et du fichier `docker-compose.yml` du projet. Le serveur écoute seulement sur la machine : placer devant lui un accès https.

## L'application mobile

| Cible | Usage |
|---|---|
| `net11.0-android` | L'application Android (Android 8 au minimum) |
| `net11.0-windows10.0.19041.0` | La même application dans une fenêtre, pour l'essayer sur le PC sans émulateur |
| `net11.0-ios` | L'application iPhone, à construire sur un Mac |

```
dotnet build Sources/MooltyZap.Mobile -f net11.0-android -c Release -r android-arm64 -p:AndroidPackageFormats=apk
```

Sur un PC, le code iPhone peut être vérifié sans fabriquer l'application :

```
dotnet build Sources/MooltyZap.Mobile -f net11.0-ios -p:MooltyZapIos=true
```

`Installateur/build-android-bundle.ps1` fabrique le paquet signé `.aab` pour Google Play. Il demande le mot de passe de la clé d'envoi, qui reste hors du dépôt, et prend l'adresse du serveur et les images dans `Local.props` :

```powershell
.\Installateur\build-android-bundle.ps1 -KeyStore D:\Cles\mooltyzap-upload.jks -OutputDirectory D:\Releases
```

La tâche GitHub `MooltyZap iPhone` (`.github/workflows/mobile-ios.yml`), lancée à la main, construit l'application sur un Mac, l'ouvre dans un simulateur d'iPhone et parcourt ses écrans avec [Maestro](https://maestro.dev). Les étapes sont dans `Tests/Mobile` ; les captures sont jointes au résultat. La seule image du jeu y est un dégradé dessiné par `picture.mjs`.

La tâche `MooltyZap iPhone pictures` (`.github/workflows/mobile-ios-pictures.yml`) prend les captures de l'App Store en six langues. Elle compile avec `-p:MooltyZapTour=true` : l'application joue alors une partie toute seule et s'arrête sur chaque écran (`ScreenTour`). Ce code n'est pas dans les versions distribuées. Le même réglage sert aux captures Android.

La tâche `MooltyZap TestFlight` (`.github/workflows/mobile-testflight.yml`), lancée à la main depuis `main`, fabrique l'application signée, contrôle le paquet et l'envoie à Apple. Le numéro interne est celui du passage de la tâche. Deux scripts la préparent :

- `Installateur/ios-keys.ps1` envoie dans les secrets GitHub le certificat, le profil, la clé App Store Connect et l'adresse du serveur. Ces fichiers restent hors du dépôt.
- `Installateur/create-pictures-repository.ps1` crée le dépôt privé des images du jeu, que la tâche lit avec une clé en lecture seule. Les images se déposent ensuite à la racine de ce dépôt.

L'accès à internet et à l'appareil photo ne servent qu'à relier des appareils. L'application mobile ne cherche pas de mise à jour : les magasins s'en chargent. Son numéro interne est calculé à partir de `Version`. Son identifiant est `com.mooltymedia.mooltyzap` sur Android et `com.mooltymedia.mooltyzap.app` sur iPhone.
