[Setup]
AppName=DGVisualizer
AppVersion=1.0.0
AppId={{8F4B2E1A-9C3D-4E5F-A1B2-C3D4E5F60718}}
DefaultDirName={autopf}\DGVisualizer
DefaultGroupName=DGVisualizer
OutputDir=..\..\installer
OutputBaseFilename=DGVisualizer-Setup
Compression=lzma2/ultra64
SolidCompression=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
WizardStyle=modern
DisableProgramGroupPage=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "..\..\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\DGVisualizer"; Filename: "{app}\DGVisualizer.UI.exe"
Name: "{group}\{cm:UninstallProgram,DGVisualizer}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\DGVisualizer"; Filename: "{app}\DGVisualizer.UI.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\DGVisualizer.UI.exe"; Description: "{cm:LaunchProgram,DGVisualizer}"; Flags: nowait postinstall skipifsilent
