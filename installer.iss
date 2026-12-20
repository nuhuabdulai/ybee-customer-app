[Setup]
AppName=Ybee & DP Customer App
AppVersion=1.5.0
AppPublisher=Ybee & DP Repairs
AppId={{B4D2F7C1-8E35-4A91-B6C2-7A9D1E4F8B33}
DefaultDirName={autopf}\YbeeDPCustomerApp
DefaultGroupName=Ybee & DP Customer App
OutputDir=C:\Users\Polymath\Desktop
OutputBaseFilename=YbeeDP_CustomerApp_Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=lowest
UninstallDisplayIcon={app}\YbeeCustomerApp.exe
DisableProgramGroupPage=yes

[Tasks]
Name: desktopicon; Description: Create a desktop shortcut; GroupDescription: Shortcuts

[Files]
Source: "C:\Users\Polymath\Documents\Default Project\YbeeShopCustomer\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "C:\Users\Polymath\Documents\Default Project\YbeeShopManager\runtime\*"; DestDir: "{app}\runtime"; Flags: ignoreversion

[Icons]
Name: "{group}\Ybee & DP Customer App"; Filename: "{app}\YbeeCustomerApp.exe"
Name: "{autodesktop}\Ybee & DP Customer App"; Filename: "{app}\YbeeCustomerApp.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\runtime\dotnet8-desktop-runtime.exe"; Parameters: "/install /quiet /norestart"; Flags: waituntilterminated; StatusMsg: Installing .NET 8 Desktop Runtime...
Filename: "{app}\runtime\windowsapp-runtime.exe"; Parameters: "--quiet"; Flags: waituntilterminated; StatusMsg: Installing Windows App SDK runtime...
Filename: "{app}\YbeeCustomerApp.exe"; Description: Launch the customer app; Flags: nowait postinstall skipifsilent
