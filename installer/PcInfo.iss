; =====================================================================
;  Installationsprogram för PcInfo (Inno Setup 6)
;  Byggs automatiskt av GitHub Actions. Versionen skickas in med
;  /DAppVersion=x.y.z och läses från Directory.Build.props. Lokalt:
;    iscc /DAppVersion=1.1.0 /DPublishDir=..\publish installer\PcInfo.iss
; =====================================================================

#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif
#ifndef PublishDir
  #define PublishDir "..\publish"
#endif

#define AppName "PcInfo"
#define AppPublisher "Rolf Torgersen"
#define AppUrl "https://rolfit.se/program/pcinfo/"
#define AppExe "PcInfo.exe"

[Setup]
; AppId får aldrig ändras – Windows använder det för att känna igen uppdateringar.
AppId={{6B1E3F2A-8C4D-4E7B-9A51-2F0C7D9E4B13}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher={#AppPublisher}
AppPublisherURL={#AppUrl}
AppSupportURL={#AppUrl}
AppUpdatesURL={#AppUrl}
VersionInfoVersion={#AppVersion}
VersionInfoProductName={#AppName}
VersionInfoDescription={#AppName} installationsprogram
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
; Installeras för den egna användaren – inga administratörsrättigheter behövs (samma som CaptureScreen och Looper2).
; Den som vill kan välja "för alla användare" i guiden.
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
; Vid uppdatering installeras programmet på samma ställe och för samma användare som förra gången.
UsePreviousPrivileges=yes
UsePreviousAppDir=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
OutputDir=..\installer-output
OutputBaseFilename=PcInfo-Setup-{#AppVersion}
SetupIconFile=..\src\PcInfo\Assets\PcInfo.ico
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
WizardStyle=modern
ShowLanguageDialog=auto
WizardImageFile=WizardImage.bmp,WizardImage@2x.bmp
WizardSmallImageFile=WizardSmallImage.bmp,WizardSmallImage@2x.bmp
Compression=lzma2/max
SolidCompression=yes
CloseApplications=yes
RestartApplications=no

[Languages]
; Windows språk avgör; engelska används om det varken är svenska eller engelska.
Name: "english"; MessagesFile: "compiler:Default.isl"
; Svenska följer med Inno Setup sedan version 6.3 (annars hämtas filen vid bygget).
#ifexist "Swedish.isl"
Name: "swedish"; MessagesFile: "Swedish.isl"
#define HasSwedish
#elif FileExists(AddBackslash(CompilerPath) + "Languages\Swedish.isl")
Name: "swedish"; MessagesFile: "compiler:Languages\Swedish.isl"
#define HasSwedish
#endif

[CustomMessages]
english.DesktopIcon=Create a desktop shortcut
english.Shortcuts=Shortcuts:
english.LaunchApp=Start PcInfo now
english.AppComment=System information and suggestions for improvement
#ifdef HasSwedish
swedish.DesktopIcon=Skapa en genväg på skrivbordet
swedish.Shortcuts=Genvägar:
swedish.LaunchApp=Starta PcInfo nu
swedish.AppComment=Systeminformation och förbättringstips
#endif

[Tasks]
Name: "desktopicon"; Description: "{cm:DesktopIcon}"; GroupDescription: "{cm:Shortcuts}"

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"; Comment: "{cm:AppComment}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchApp}"; Flags: nowait postinstall skipifsilent
; Uppdatering inifrån programmet (tyst installation): starta PcInfo igen när den är klar.
Filename: "{app}\{#AppExe}"; Flags: nowait runasoriginaluser; Check: WizardSilent

[UninstallDelete]
; Inställningar, ikonfil och nedladdade uppdateringar. Sparade rapporter lämnas kvar.
Type: filesandordirs; Name: "{localappdata}\{#AppName}"
