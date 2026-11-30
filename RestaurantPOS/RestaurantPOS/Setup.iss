[Setup]
AppName=مطعم السعيد
AppVersion=1.0.0
AppPublisher=مطعم السعيد
DefaultDirName={autopf}\SaeedRestaurant
DefaultGroupName=مطعم السعيد
OutputDir=installer_output
OutputBaseFilename=SaeedRestaurant_Setup
Compression=lzma2
SolidCompression=yes
ArchitecturesInstallIn64BitMode=x64
SetupIconFile=Assets\app_icon.ico
UninstallDisplayIcon={app}\AlSaeedRestaurantPOS.exe
WizardStyle=modern

[Languages]
Name: "arabic"; MessagesFile: "compiler:Languages\Arabic.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: checkedonce

[Files]
Source: "bin\Release\net10.0-windows\win-x64\publish\AlSaeedRestaurantPOS.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\مطعم السعيد"; Filename: "{app}\AlSaeedRestaurantPOS.exe"
Name: "{group}\إلغاء تثبيت مطعم السعيد"; Filename: "{uninstallexe}"
Name: "{autodesktop}\مطعم السعيد"; Filename: "{app}\AlSaeedRestaurantPOS.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\AlSaeedRestaurantPOS.exe"; Description: "{cm:LaunchProgram,مطعم السعيد}"; Flags: nowait postinstall skipifsilent
