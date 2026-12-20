[Setup]
AppName=Ybee & DP Customer App (Online)
AppVersion=1.5.0
AppPublisher=Ybee & DP Repairs
AppId={{C9E4A1B7-2F60-4D83-A5C1-8B3E6F2A9D77}
DefaultDirName={autopf}\YbeeDPCustomerApp
DefaultGroupName=Ybee & DP Customer App
OutputDir=C:\Users\Polymath\Desktop
OutputBaseFilename=YbeeDP_CustomerApp_Online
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

[Icons]
Name: "{group}\Ybee & DP Customer App"; Filename: "{app}\YbeeCustomerApp.exe"
Name: "{autodesktop}\Ybee & DP Customer App"; Filename: "{app}\YbeeCustomerApp.exe"; Tasks: desktopicon

[Run]
Filename: "{sys}\curl.exe"; Parameters: "-L -o ""{tmp}\ybnet.exe"" https://aka.ms/dotnet/8.0/windowsdesktop-runtime-win-x64.exe"; Flags: waituntilterminated; StatusMsg: Downloading .NET 8 runtime...
Filename: "{tmp}\ybnet.exe"; Parameters: "/install /quiet /norestart"; Flags: waituntilterminated; StatusMsg: Installing .NET 8 runtime...
Filename: "{sys}\curl.exe"; Parameters: "-L -o ""{tmp}\ybwas.exe"" https://aka.ms/windowsappsdk/1.5/latest/windowsappruntimeinstall-x64.exe"; Flags: waituntilterminated; StatusMsg: Downloading Windows App SDK runtime...
Filename: "{tmp}\ybwas.exe"; Parameters: "--quiet"; Flags: waituntilterminated; StatusMsg: Installing Windows App SDK runtime...
Filename: "{app}\YbeeCustomerApp.exe"; Description: Launch the customer app; Flags: nowait postinstall skipifsilent
