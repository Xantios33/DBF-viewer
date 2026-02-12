[Setup]
AppName=DBF Viewer
AppVersion=1.0
AppPublisher=Althemis
DefaultDirName={autopf}\DBF Viewer
DefaultGroupName=DBF Viewer
UninstallDisplayIcon={app}\DbfViewer.UI.exe
OutputDir=installer_output
OutputBaseFilename=DbfViewer_Setup
Compression=lzma2
SolidCompression=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
SetupIconFile=DbfViewer.UI\app.ico

[Files]
Source: "publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs

[Icons]
Name: "{group}\DBF Viewer"; Filename: "{app}\DbfViewer.UI.exe"
Name: "{autodesktop}\DBF Viewer"; Filename: "{app}\DbfViewer.UI.exe"; Tasks: desktopicon

[Tasks]
Name: "desktopicon"; Description: "Créer un raccourci sur le bureau"; GroupDescription: "Raccourcis:"

[Registry]
Root: HKCR; Subkey: ".dbf"; ValueType: string; ValueData: "DbfViewer.File"; Flags: uninsdeletevalue
Root: HKCR; Subkey: "DbfViewer.File"; ValueType: string; ValueData: "Fichier dBASE"; Flags: uninsdeletekey
Root: HKCR; Subkey: "DbfViewer.File\DefaultIcon"; ValueType: string; ValueData: "{app}\DbfViewer.UI.exe,0"
Root: HKCR; Subkey: "DbfViewer.File\shell\open\command"; ValueType: string; ValueData: """{app}\DbfViewer.UI.exe"" ""%1"""
