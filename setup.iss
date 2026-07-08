[Setup]
AppName=Battery Regulator
AppVersion=1.0
DefaultDirName={commonpf}\Battery Regulator
DefaultGroupName=Battery Regulator
UninstallDisplayIcon={app}\AndroidBatteryRegulator.exe
OutputDir=D:\Codes\AndroidBatteryRegulator\AndroidBatteryRegulator\bin\Release\Installer
OutputBaseFilename=BatteryRegulatorSetup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=admin
SetupIconFile=D:\Codes\AndroidBatteryRegulator\AndroidBatteryRegulator\Resources\AppIcon\appicon.ico

[Files]
Source: "D:\Codes\AndroidBatteryRegulator\AndroidBatteryRegulator\bin\Release\net10.0-windows10.0.19041.0\win-x64\publish\*"; DestDir: "{app}"; Flags: recursesubdirs createallsubdirs

[Icons]
Name: "{group}\Battery Regulator"; Filename: "{app}\AndroidBatteryRegulator.exe"
Name: "{autodesktop}\Battery Regulator"; Filename: "{app}\AndroidBatteryRegulator.exe"

[Run]
Filename: "{app}\AndroidBatteryRegulator.exe"; Description: "Launch Battery Regulator"; Flags: nowait postinstall skipifsilent
