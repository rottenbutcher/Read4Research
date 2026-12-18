; Only public build output is packaged. User-created data is never installed or deleted.
#ifndef AppVersion
  #error AppVersion is required
#endif
#ifndef PublishDir
  #error PublishDir is required
#endif
#ifndef ReleaseDir
  #error ReleaseDir is required
#endif

[Setup]
AppId={{67D40A26-BE87-4B1B-9416-CC622EF1ECF1}
AppName=Read4Research
AppVersion={#AppVersion}
AppPublisher=rottenbutcher
AppPublisherURL=https://github.com/rottenbutcher/Read4Research
AppSupportURL=https://github.com/rottenbutcher/Read4Research/issues
AppUpdatesURL=https://github.com/rottenbutcher/Read4Research/releases
DefaultDirName={localappdata}\Programs\Read4Research
DefaultGroupName=Read4Research
DisableProgramGroupPage=yes
DisableDirPage=no
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.19041
OutputDir={#ReleaseDir}
OutputBaseFilename=Read4Research-Setup-x64
SetupIconFile=..\src\Read4Research.Desktop\Assets\read4research.ico
UninstallDisplayIcon={app}\Read4Research.exe
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
CloseApplicationsFilter=Read4Research.exe
RestartApplications=no
SetupLogging=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "korean"; MessagesFile: "compiler:Languages\Korean.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#PublishDir}\Read4Research.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PublishDir}\Freesentation-OFL.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PublishDir}\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PublishDir}\THIRD_PARTY_NOTICES.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PublishDir}\README.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PublishDir}\licenses\*"; DestDir: "{app}\licenses"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#PublishDir}\docs\*"; DestDir: "{app}\docs"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\Read4Research"; Filename: "{app}\Read4Research.exe"; WorkingDir: "{app}"
Name: "{autodesktop}\Read4Research"; Filename: "{app}\Read4Research.exe"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\Read4Research.exe"; Description: "{cm:LaunchProgram,Read4Research}"; Flags: nowait postinstall skipifsilent
