; Inno Setup script for Dziennik awarii (.NET Framework 4.8)
; Build with Inno Setup 6+ (ISCC.exe)

#define MyAppName "Dziennik awarii"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "Twoja firma"
#define MyAppExeName "Dziennik awarii.exe"

[Setup]
AppId={{8C6DE641-9E8B-4E9C-8F72-6E7B6F8F6A9B}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\Dziennik awarii
DefaultGroupName={#MyAppName}
DisableDirPage=no
DisableProgramGroupPage=no
OutputDir=out\installer
OutputBaseFilename=DziennikAwariiSetup
Compression=lzma2
SolidCompression=yes
; Install 64-bit to Program Files on 64-bit OS
ArchitecturesInstallIn64BitMode=x64
WizardStyle=modern
SetupLogging=yes

[Languages]
Name: "pl"; MessagesFile: "compiler:Languages\Polish.isl"

[Tasks]
Name: "desktopicon"; Description: "Utwórz ikonê na pulpicie"; GroupDescription: "Dodatkowe zadania:"; Flags: unchecked

[Files]
; Include everything from Release output folder except debug symbols
Source: "..\bin\Release\*"; DestDir: "{app}"; Excludes: "*.pdb"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{commondesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Uruchom {#MyAppName}"; Flags: nowait postinstall skipifsilent

[Code]
// .NET Framework 4.8 detection
function IsDotNet48Installed: Boolean;
var
  Success: Boolean;
  Release: Cardinal;
begin
  Result := False;
  Success := RegQueryDWordValue(HKLM, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', 'Release', Release);
  if Success then
  begin
    // .NET 4.8: 528040 (Win10 1903+) or higher
    if Release >= 528040 then
      Result := True;
  end;
end;

function InitializeSetup: Boolean;
begin
  if not IsDotNet48Installed then
  begin
    MsgBox('Wymagany jest .NET Framework 4.8. Zainstaluj go przed uruchomieniem instalatora.'#13#10+
           'Pobierz z: https://dotnet.microsoft.com/download/dotnet-framework/net48', mbError, MB_OK);
    Result := False;
  end
  else
    Result := True;
end
