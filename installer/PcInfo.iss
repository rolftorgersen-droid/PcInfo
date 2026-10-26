; =====================================================================
;  Installationsprogram för PcInfo (Inno Setup 6)
;  Byggs automatiskt av GitHub Actions. Lokalt:
;    iscc /DAppVersion=1.0.1 /DSourceDir=..\publish installer\PcInfo.iss
; =====================================================================

#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\publish"
#endif

#define AppName "PcInfo"
#define AppPublisher "Rolf Torgersen"
#define AppUrl "https://github.com/rolftorgersen-droid/PcInfo"
#define AppExe "PcInfo.exe"

[Setup]
; AppId får aldrig ändras – Windows använder det för att känna igen uppdateringar.
AppId={{6B1E3F2A-8C4D-4E7B-9A51-2F0C7D9E4B13}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher={#AppPublisher}
AppPublisherURL={#AppUrl}
AppSupportURL={#AppUrl}/issues
AppUpdatesURL={#AppUrl}/releases
VersionInfoVersion={#AppVersion}
VersionInfoDescription={#AppName} installationsprogram
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
; Installera för alla användare (kräver admin) eller bara för mig – användaren väljer.
PrivilegesRequired=admin
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
OutputDir=..\installer-output
OutputBaseFilename=PcInfo-Setup-{#AppVersion}
SetupIconFile=..\src\PcInfo\Assets\PcInfo.ico
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
WizardStyle=modern
WizardImageFile=WizardImage.bmp,WizardImage@2x.bmp
WizardSmallImageFile=WizardSmallImage.bmp,WizardSmallImage@2x.bmp
Compression=lzma2/max
SolidCompression=yes
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "swedish"; MessagesFile: "compiler:Languages\Swedish.isl"

[Tasks]
Name: "desktopicon"; Description: "Skapa en genväg på skrivbordet"; GroupDescription: "Genvägar:"

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"; Comment: "Systeminformation och förbättringstips"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "Starta {#AppName} nu"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
; Ikonfilen som programmet sparar för aktivitetsfältet.
Type: filesandordirs; Name: "{localappdata}\{#AppName}"
