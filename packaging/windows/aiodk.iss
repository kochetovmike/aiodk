; Inno Setup 6 script for the aiodk Windows installer.
;
; Build (after `dotnet publish src/Aiodk.App -c Release -r win-x64 -o artifacts/win-x64`):
;   ISCC.exe /DAppVersion=0.3.2 /DSourceDir=..\..\artifacts\win-x64 /DOutputDir=..\..\artifacts\installer packaging\windows\aiodk.iss
; Paths are relative to this script. Output: aiodk-<version>-win-x64-setup.exe

#ifndef AppVersion
  #error Pass the version: /DAppVersion=X.Y.Z
#endif
; Numeric X.Y.Z for the Windows file version (AppVersion may carry a pre-release suffix such as -beta.1).
#ifndef NumericVersion
  #define NumericVersion AppVersion
#endif
#ifndef SourceDir
  #define SourceDir "..\..\artifacts\win-x64"
#endif
#ifndef OutputDir
  #define OutputDir "..\..\artifacts\installer"
#endif

#define AppName "aiodk"
#define AppFullName "aiodk - All-in-One Device Kit"
#define AppPublisher "Michael Kochetov"
#define AppUrl "https://github.com/kochetovmike/aiodk"
#define AppExe "aiodk.exe"

[Setup]
; Never change AppId: Windows uses it to recognise upgrades and the uninstaller.
AppId={{7427FDBF-2E9D-45F6-BA6B-24A445CC5175}
AppName={#AppFullName}
AppVersion={#AppVersion}
AppVerName={#AppFullName} {#AppVersion}
AppPublisher={#AppPublisher}
AppPublisherURL={#AppUrl}
AppSupportURL={#AppUrl}/issues
AppUpdatesURL={#AppUrl}/releases
AppCopyright=Copyright (c) 2026 {#AppPublisher}
VersionInfoVersion={#NumericVersion}
VersionInfoProductVersion={#NumericVersion}
VersionInfoDescription={#AppFullName} Setup
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
LicenseFile=..\..\LICENSE
OutputDir={#OutputDir}
OutputBaseFilename=aiodk-{#AppVersion}-win-x64-setup
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppFullName}
SetupIconFile=..\..\src\Aiodk.App\Assets\aiodk.ico
; The app runs as a normal user, so install per-user by default (no UAC); "all users" is offered as an option.
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "de"; MessagesFile: "compiler:Languages\German.isl"
Name: "ru"; MessagesFile: "compiler:Languages\Russian.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#SourceDir}\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\..\LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion
Source: "..\..\THIRD_PARTY.md"; DestDir: "{app}"; DestName: "THIRD_PARTY.md"; Flags: ignoreversion
; Tells the app it is installed, so settings go to %APPDATA%\aiodk instead of next to the exe.
Source: "installed.txt"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"; Comment: "{#AppFullName}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent
; In-app update (aiodk runs this setup with /SILENT after verifying its SHA-256, then exits): start aiodk again.
; Only silent per-user installs, so admin/system-wide silent deployments never launch the app.
Filename: "{app}\{#AppExe}"; Flags: nowait; Check: WizardSilent and not IsAdminInstallMode
