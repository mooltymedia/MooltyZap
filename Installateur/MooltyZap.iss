#ifndef AppVersion
  #error AppVersion is required
#endif
#ifndef InstanceName
  #define InstanceName "MooltyMedia.MooltyZap"
#endif
#ifndef SourceDir
  #error SourceDir is required
#endif

[Setup]
AppId={{8B0D789F-00B1-45AD-84C3-2FB23FFC41BD}
AppName=MooltyZap
AppVersion={#AppVersion}
AppVerName=MooltyZap {#AppVersion}
AppPublisher=MooltyMedia
AppPublisherURL=https://github.com/mooltymedia/MooltyZap
AppSupportURL=https://github.com/mooltymedia/MooltyZap
AppUpdatesURL=https://github.com/mooltymedia/MooltyZap/releases/latest
AppMutex={#InstanceName}
VersionInfoVersion={#AppVersion}
DefaultDirName={autopf}\MooltyMedia\MooltyZap
DisableProgramGroupPage=yes
DisableDirPage=no
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog commandline
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
OutputBaseFilename=MooltyZap-{#AppVersion}-setup
SetupIconFile=..\Sources\MooltyZap\Assets\mooltyzap.ico
UninstallDisplayIcon={app}\MooltyZap.exe
UninstallDisplayName=MooltyZap
WizardStyle=modern dynamic
ShowLanguageDialog=no
Compression=lzma2/max
SolidCompression=yes

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "fr"; MessagesFile: "compiler:Languages\French.isl"
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "pt"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"
Name: "de"; MessagesFile: "compiler:Languages\German.isl"
Name: "it"; MessagesFile: "compiler:Languages\Italian.isl"

[Messages]
en.UninstalledAll=%1 was removed. Your profiles and scores are kept in AppData\Local\MooltyMedia\MooltyZap.
fr.UninstalledAll=%1 a été désinstallé. Tes profils et tes scores sont gardés dans AppData\Local\MooltyMedia\MooltyZap.
es.UninstalledAll=%1 se ha desinstalado. Tus perfiles y puntuaciones se conservan en AppData\Local\MooltyMedia\MooltyZap.
pt.UninstalledAll=%1 foi desinstalado. Seus perfis e pontuações continuam em AppData\Local\MooltyMedia\MooltyZap.
de.UninstalledAll=%1 wurde entfernt. Deine Profile und Punkte bleiben in AppData\Local\MooltyMedia\MooltyZap erhalten.
it.UninstalledAll=%1 è stato disinstallato. I tuoi profili e punteggi restano in AppData\Local\MooltyMedia\MooltyZap.

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[InstallDelete]
Type: files; Name: "{app}\Images\*.jpg"

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs
Source: "config.json"; DestDir: "{app}"; Flags: onlyifdoesntexist

[Icons]
Name: "{autoprograms}\MooltyZap"; Filename: "{app}\MooltyZap.exe"
Name: "{autodesktop}\MooltyZap"; Filename: "{app}\MooltyZap.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\MooltyZap.exe"; Description: "{cm:LaunchProgram,MooltyZap}"; Flags: nowait postinstall skipifsilent
Filename: "{app}\MooltyZap.exe"; Flags: nowait runasoriginaluser skipifnotsilent; Check: MustRelaunch

[Code]
function MustRelaunch: Boolean;
begin
  Result := ExpandConstant('{param:RELAUNCH|0}') = '1';
end;
