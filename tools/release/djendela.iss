; Installer djendela. Dijalankan oleh build-release.ps1, yang mengisi Version, Files, dan Out.
#define AppName "djendela"
#define FirewallRule "djendela (mesin iPhone)"

[Setup]
AppId={{B0D5B1C4-6D0B-4E0C-9B3D-5A7C7E3F1D26}
AppName={#AppName}
AppVersion={#Version}
AppVerName={#AppName} {#Version}
AppPublisher=vysanss
AppPublisherURL=https://github.com/vysanss/djendela
AppSupportURL=https://github.com/vysanss/djendela/issues
VersionInfoVersion={#Version}
DefaultDirName={autopf}\{#AppName}
DisableProgramGroupPage=yes
DisableDirPage=auto
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
AppMutex=Local\djendela-single-instance
SetupIconFile={#SourcePath}\..\..\assets\logo\djendela.ico
UninstallDisplayIcon={app}\djendela.exe
WizardStyle=modern
Compression=lzma2/max
SolidCompression=yes
OutputDir={#Out}
OutputBaseFilename=djendela-{#Version}-setup

[Languages]
Name: "id"; MessagesFile: "{#Languages}\Indonesian.isl"

[Tasks]
Name: "desktopicon"; Description: "Buat ikon di desktop"
Name: "firewall"; Description: "Izinkan djendela di Windows Firewall (perlu supaya iPhone bisa nyambung)"

[InstallDelete]
; Sisa file versi lama di folder mesin bisa bentrok dengan versi baru.
Type: filesandordirs; Name: "{app}\engine"
Type: filesandordirs; Name: "{app}\scrcpy"
Type: filesandordirs; Name: "{app}\licenses"

[Files]
Source: "{#Files}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\djendela.exe"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\djendela.exe"; Tasks: desktopicon

[Run]
; Aturan lama untuk program yang sama dihapus dulu, karena aturan "blokir" selalu menang.
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall delete rule name=all dir=in program=""{app}\engine\uxplay.exe"""; Flags: runhidden; Tasks: firewall
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall add rule name=""{#FirewallRule}"" dir=in action=allow program=""{app}\engine\uxplay.exe"" profile=any enable=yes"; Flags: runhidden; Tasks: firewall
Filename: "{app}\djendela.exe"; Description: "Buka djendela sekarang"; Flags: nowait postinstall skipifsilent

[UninstallRun]
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall delete rule name=all dir=in program=""{app}\engine\uxplay.exe"""; Flags: runhidden; RunOnceId: "HapusAturanFirewall"
