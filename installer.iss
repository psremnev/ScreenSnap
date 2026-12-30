[Setup]
AppName=ScreenSnap
AppVersion=1.0.0
DefaultDirName={autopf}\ScreenSnap
DefaultGroupName=ScreenSnap
OutputDir=installer_output
OutputBaseFilename=ScreenSnap-Setup
SetupIconFile=app.ico
UninstallDisplayIcon={app}\ScreenSnap.exe
Compression=lzma2
SolidCompression=yes
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=lowest

[Languages]
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"

[Tasks]
Name: "desktopicon"; Description: "Создать ярлык на рабочем столе"; GroupDescription: "Дополнительные значки:"

[Files]
Source: "publish\ScreenSnap.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\ScreenSnap"; Filename: "{app}\ScreenSnap.exe"
Name: "{autodesktop}\ScreenSnap"; Filename: "{app}\ScreenSnap.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\ScreenSnap.exe"; Description: "Запустить ScreenSnap"; Flags: nowait postinstall skipifsilent
