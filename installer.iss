; Prime Extractor setup. Installs for the current user, so no administrator is needed.
[Setup]
AppId={{8E0B6C52-2F1B-4E0E-9B3A-7C5D4A1F9E21}
AppName=Prime Extractor
AppVersion=1.0.1
AppPublisher=Dilshad
DefaultDirName={autopf}\Prime Extractor
DefaultGroupName=Prime Extractor
PrivilegesRequired=lowest
OutputDir=release
OutputBaseFilename=PrimeExtractor-Setup-1.0.1
SetupIconFile=src\app.ico
UninstallDisplayIcon={app}\PrimeExtractor.exe
Compression=lzma2
SolidCompression=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
ChangesAssociations=yes

[Files]
Source: "publish\PrimeExtractor.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "publish\*.dll"; DestDir: "{app}"; Flags: ignoreversion skipifsourcedoesntexist
Source: "publish\engine\*"; DestDir: "{app}\engine"; Flags: ignoreversion

[Icons]
Name: "{group}\Prime Extractor"; Filename: "{app}\PrimeExtractor.exe"
Name: "{autodesktop}\Prime Extractor"; Filename: "{app}\PrimeExtractor.exe"; Tasks: desktopicon

[Tasks]
Name: desktopicon; Description: "Desktop icon"
Name: assoc; Description: "Open ZIP, RAR, 7z, ISO and other archives with Prime Extractor"
Name: shell; Description: "Add Prime Extractor to the right-click menu"

[Registry]
Root: HKA; Subkey: "Software\Classes\PrimeExtractor.Menu"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\PrimeExtractor.DiskMenu"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\PrimeExtractor"; Flags: uninsdeletekey; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\PrimeExtractor.Archive"; ValueType: string; ValueData: "Archive (Prime Extractor)"; Flags: uninsdeletekey; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\PrimeExtractor.Archive\DefaultIcon"; ValueType: string; ValueData: "{app}\PrimeExtractor.exe,0"; Flags: uninsdeletekey; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\PrimeExtractor.Archive\shell\open\command"; ValueType: string; ValueData: """{app}\PrimeExtractor.exe"" ""%1"""; Flags: uninsdeletekey; Tasks: assoc
Root: HKA; Subkey: "Software\PrimeExtractor\Capabilities"; ValueType: string; ValueName: "ApplicationName"; ValueData: "Prime Extractor"; Flags: uninsdeletekey; Tasks: assoc
Root: HKA; Subkey: "Software\PrimeExtractor\Capabilities"; ValueType: string; ValueName: "ApplicationDescription"; ValueData: "Opens and makes archives and disk images"; Flags: uninsdeletekey; Tasks: assoc
Root: HKA; Subkey: "Software\RegisteredApplications"; ValueType: string; ValueName: "Prime Extractor"; ValueData: "Software\PrimeExtractor\Capabilities"; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\PrimeExtractor.Menu\shell\1open"; ValueType: string; ValueData: "Open with Prime Extractor"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\PrimeExtractor.Menu\shell\1open\command"; ValueType: string; ValueData: """{app}\PrimeExtractor.exe"" ""%1"""; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\PrimeExtractor.Menu\shell\2extract"; ValueType: string; ValueData: "Extract files..."; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\PrimeExtractor.Menu\shell\2extract\command"; ValueType: string; ValueData: """{app}\PrimeExtractor.exe"" --extract ""%1"""; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\PrimeExtractor.Menu\shell\3here"; ValueType: string; ValueData: "Extract here"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\PrimeExtractor.Menu\shell\3here\command"; ValueType: string; ValueData: """{app}\PrimeExtractor.exe"" --here ""%1"""; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\PrimeExtractor.Menu\shell\4folder"; ValueType: string; ValueData: "Extract to a new folder"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\PrimeExtractor.Menu\shell\4folder\command"; ValueType: string; ValueData: """{app}\PrimeExtractor.exe"" --folder ""%1"""; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\PrimeExtractor.Menu\shell\5add"; ValueType: string; ValueData: "Add to archive..."; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\PrimeExtractor.Menu\shell\5add\command"; ValueType: string; ValueData: """{app}\PrimeExtractor.exe"" --add ""%1"""; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\PrimeExtractor.DiskMenu\shell\1open"; ValueType: string; ValueData: "Open with Prime Extractor"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\PrimeExtractor.DiskMenu\shell\1open\command"; ValueType: string; ValueData: """{app}\PrimeExtractor.exe"" ""%1"""; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\PrimeExtractor.DiskMenu\shell\2mount"; ValueType: string; ValueData: "Mount as a drive"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\PrimeExtractor.DiskMenu\shell\2mount\command"; ValueType: string; ValueData: """{app}\PrimeExtractor.exe"" --mount ""%1"""; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\PrimeExtractor.DiskMenu\shell\3extract"; ValueType: string; ValueData: "Extract files..."; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\PrimeExtractor.DiskMenu\shell\3extract\command"; ValueType: string; ValueData: """{app}\PrimeExtractor.exe"" --extract ""%1"""; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\PrimeExtractor.DiskMenu\shell\4folder"; ValueType: string; ValueData: "Extract to a new folder"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\PrimeExtractor.DiskMenu\shell\4folder\command"; ValueType: string; ValueData: """{app}\PrimeExtractor.exe"" --folder ""%1"""; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\.zip"; ValueType: string; ValueData: "PrimeExtractor.Archive"; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\.zip\OpenWithProgids"; ValueType: string; ValueName: "PrimeExtractor.Archive"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\PrimeExtractor\Capabilities\FileAssociations"; ValueType: string; ValueName: ".zip"; ValueData: "PrimeExtractor.Archive"; Flags: uninsdeletekey; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.zip\shell\PrimeExtractor"; ValueType: string; ValueName: "MUIVerb"; ValueData: "Prime Extractor"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.zip\shell\PrimeExtractor"; ValueType: string; ValueName: "Icon"; ValueData: "{app}\PrimeExtractor.exe,0"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.zip\shell\PrimeExtractor"; ValueType: string; ValueName: "ExtendedSubCommandsKey"; ValueData: "PrimeExtractor.Menu"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\.rar"; ValueType: string; ValueData: "PrimeExtractor.Archive"; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\.rar\OpenWithProgids"; ValueType: string; ValueName: "PrimeExtractor.Archive"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\PrimeExtractor\Capabilities\FileAssociations"; ValueType: string; ValueName: ".rar"; ValueData: "PrimeExtractor.Archive"; Flags: uninsdeletekey; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.rar\shell\PrimeExtractor"; ValueType: string; ValueName: "MUIVerb"; ValueData: "Prime Extractor"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.rar\shell\PrimeExtractor"; ValueType: string; ValueName: "Icon"; ValueData: "{app}\PrimeExtractor.exe,0"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.rar\shell\PrimeExtractor"; ValueType: string; ValueName: "ExtendedSubCommandsKey"; ValueData: "PrimeExtractor.Menu"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\.7z"; ValueType: string; ValueData: "PrimeExtractor.Archive"; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\.7z\OpenWithProgids"; ValueType: string; ValueName: "PrimeExtractor.Archive"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\PrimeExtractor\Capabilities\FileAssociations"; ValueType: string; ValueName: ".7z"; ValueData: "PrimeExtractor.Archive"; Flags: uninsdeletekey; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.7z\shell\PrimeExtractor"; ValueType: string; ValueName: "MUIVerb"; ValueData: "Prime Extractor"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.7z\shell\PrimeExtractor"; ValueType: string; ValueName: "Icon"; ValueData: "{app}\PrimeExtractor.exe,0"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.7z\shell\PrimeExtractor"; ValueType: string; ValueName: "ExtendedSubCommandsKey"; ValueData: "PrimeExtractor.Menu"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\.iso"; ValueType: string; ValueData: "PrimeExtractor.Archive"; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\.iso\OpenWithProgids"; ValueType: string; ValueName: "PrimeExtractor.Archive"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\PrimeExtractor\Capabilities\FileAssociations"; ValueType: string; ValueName: ".iso"; ValueData: "PrimeExtractor.Archive"; Flags: uninsdeletekey; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.iso\shell\PrimeExtractor"; ValueType: string; ValueName: "MUIVerb"; ValueData: "Prime Extractor"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.iso\shell\PrimeExtractor"; ValueType: string; ValueName: "Icon"; ValueData: "{app}\PrimeExtractor.exe,0"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.iso\shell\PrimeExtractor"; ValueType: string; ValueName: "ExtendedSubCommandsKey"; ValueData: "PrimeExtractor.DiskMenu"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\.tar"; ValueType: string; ValueData: "PrimeExtractor.Archive"; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\.tar\OpenWithProgids"; ValueType: string; ValueName: "PrimeExtractor.Archive"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\PrimeExtractor\Capabilities\FileAssociations"; ValueType: string; ValueName: ".tar"; ValueData: "PrimeExtractor.Archive"; Flags: uninsdeletekey; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.tar\shell\PrimeExtractor"; ValueType: string; ValueName: "MUIVerb"; ValueData: "Prime Extractor"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.tar\shell\PrimeExtractor"; ValueType: string; ValueName: "Icon"; ValueData: "{app}\PrimeExtractor.exe,0"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.tar\shell\PrimeExtractor"; ValueType: string; ValueName: "ExtendedSubCommandsKey"; ValueData: "PrimeExtractor.Menu"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\.gz"; ValueType: string; ValueData: "PrimeExtractor.Archive"; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\.gz\OpenWithProgids"; ValueType: string; ValueName: "PrimeExtractor.Archive"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\PrimeExtractor\Capabilities\FileAssociations"; ValueType: string; ValueName: ".gz"; ValueData: "PrimeExtractor.Archive"; Flags: uninsdeletekey; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.gz\shell\PrimeExtractor"; ValueType: string; ValueName: "MUIVerb"; ValueData: "Prime Extractor"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.gz\shell\PrimeExtractor"; ValueType: string; ValueName: "Icon"; ValueData: "{app}\PrimeExtractor.exe,0"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.gz\shell\PrimeExtractor"; ValueType: string; ValueName: "ExtendedSubCommandsKey"; ValueData: "PrimeExtractor.Menu"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\.tgz"; ValueType: string; ValueData: "PrimeExtractor.Archive"; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\.tgz\OpenWithProgids"; ValueType: string; ValueName: "PrimeExtractor.Archive"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\PrimeExtractor\Capabilities\FileAssociations"; ValueType: string; ValueName: ".tgz"; ValueData: "PrimeExtractor.Archive"; Flags: uninsdeletekey; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.tgz\shell\PrimeExtractor"; ValueType: string; ValueName: "MUIVerb"; ValueData: "Prime Extractor"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.tgz\shell\PrimeExtractor"; ValueType: string; ValueName: "Icon"; ValueData: "{app}\PrimeExtractor.exe,0"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.tgz\shell\PrimeExtractor"; ValueType: string; ValueName: "ExtendedSubCommandsKey"; ValueData: "PrimeExtractor.Menu"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\.bz2"; ValueType: string; ValueData: "PrimeExtractor.Archive"; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\.bz2\OpenWithProgids"; ValueType: string; ValueName: "PrimeExtractor.Archive"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\PrimeExtractor\Capabilities\FileAssociations"; ValueType: string; ValueName: ".bz2"; ValueData: "PrimeExtractor.Archive"; Flags: uninsdeletekey; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.bz2\shell\PrimeExtractor"; ValueType: string; ValueName: "MUIVerb"; ValueData: "Prime Extractor"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.bz2\shell\PrimeExtractor"; ValueType: string; ValueName: "Icon"; ValueData: "{app}\PrimeExtractor.exe,0"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.bz2\shell\PrimeExtractor"; ValueType: string; ValueName: "ExtendedSubCommandsKey"; ValueData: "PrimeExtractor.Menu"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\.xz"; ValueType: string; ValueData: "PrimeExtractor.Archive"; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\.xz\OpenWithProgids"; ValueType: string; ValueName: "PrimeExtractor.Archive"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\PrimeExtractor\Capabilities\FileAssociations"; ValueType: string; ValueName: ".xz"; ValueData: "PrimeExtractor.Archive"; Flags: uninsdeletekey; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.xz\shell\PrimeExtractor"; ValueType: string; ValueName: "MUIVerb"; ValueData: "Prime Extractor"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.xz\shell\PrimeExtractor"; ValueType: string; ValueName: "Icon"; ValueData: "{app}\PrimeExtractor.exe,0"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.xz\shell\PrimeExtractor"; ValueType: string; ValueName: "ExtendedSubCommandsKey"; ValueData: "PrimeExtractor.Menu"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\.cab"; ValueType: string; ValueData: "PrimeExtractor.Archive"; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\.cab\OpenWithProgids"; ValueType: string; ValueName: "PrimeExtractor.Archive"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\PrimeExtractor\Capabilities\FileAssociations"; ValueType: string; ValueName: ".cab"; ValueData: "PrimeExtractor.Archive"; Flags: uninsdeletekey; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.cab\shell\PrimeExtractor"; ValueType: string; ValueName: "MUIVerb"; ValueData: "Prime Extractor"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.cab\shell\PrimeExtractor"; ValueType: string; ValueName: "Icon"; ValueData: "{app}\PrimeExtractor.exe,0"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.cab\shell\PrimeExtractor"; ValueType: string; ValueName: "ExtendedSubCommandsKey"; ValueData: "PrimeExtractor.Menu"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\.img"; ValueType: string; ValueData: "PrimeExtractor.Archive"; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\.img\OpenWithProgids"; ValueType: string; ValueName: "PrimeExtractor.Archive"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\PrimeExtractor\Capabilities\FileAssociations"; ValueType: string; ValueName: ".img"; ValueData: "PrimeExtractor.Archive"; Flags: uninsdeletekey; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.img\shell\PrimeExtractor"; ValueType: string; ValueName: "MUIVerb"; ValueData: "Prime Extractor"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.img\shell\PrimeExtractor"; ValueType: string; ValueName: "Icon"; ValueData: "{app}\PrimeExtractor.exe,0"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.img\shell\PrimeExtractor"; ValueType: string; ValueName: "ExtendedSubCommandsKey"; ValueData: "PrimeExtractor.DiskMenu"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\.001"; ValueType: string; ValueData: "PrimeExtractor.Archive"; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\.001\OpenWithProgids"; ValueType: string; ValueName: "PrimeExtractor.Archive"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\PrimeExtractor\Capabilities\FileAssociations"; ValueType: string; ValueName: ".001"; ValueData: "PrimeExtractor.Archive"; Flags: uninsdeletekey; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.001\shell\PrimeExtractor"; ValueType: string; ValueName: "MUIVerb"; ValueData: "Prime Extractor"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.001\shell\PrimeExtractor"; ValueType: string; ValueName: "Icon"; ValueData: "{app}\PrimeExtractor.exe,0"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.001\shell\PrimeExtractor"; ValueType: string; ValueName: "ExtendedSubCommandsKey"; ValueData: "PrimeExtractor.Menu"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\*\shell\PrimeExtractorAdd"; ValueType: string; ValueData: "Add to archive (Prime Extractor)..."; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\*\shell\PrimeExtractorAdd"; ValueType: string; ValueName: "Icon"; ValueData: "{app}\PrimeExtractor.exe,0"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\*\shell\PrimeExtractorAdd\command"; ValueType: string; ValueData: """{app}\PrimeExtractor.exe"" --add ""%1"""; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\Directory\shell\PrimeExtractorAdd"; ValueType: string; ValueData: "Add to archive (Prime Extractor)..."; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\Directory\shell\PrimeExtractorAdd"; ValueType: string; ValueName: "Icon"; ValueData: "{app}\PrimeExtractor.exe,0"; Flags: uninsdeletekey; Tasks: shell
Root: HKA; Subkey: "Software\Classes\Directory\shell\PrimeExtractorAdd\command"; ValueType: string; ValueData: """{app}\PrimeExtractor.exe"" --add ""%1"""; Flags: uninsdeletekey; Tasks: shell

[Run]
; Windows lets only the person change a choice already made (for example another archiver), so take them straight to that page.
Filename: "ms-settings:defaultapps?registeredAppUser=Prime%20Extractor"; Description: "Open ZIP files with Prime Extractor (choose it on the Windows page that opens)"; Flags: shellexec postinstall skipifsilent nowait; Tasks: assoc; Check: ZipChosenElsewhere
Filename: "{app}\PrimeExtractor.exe"; Description: "Open Prime Extractor"; Flags: nowait postinstall skipifsilent

[Code]
function ZipChosenElsewhere: Boolean;
var id: String;
begin
  Result := RegQueryStringValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Explorer\FileExts\.zip\UserChoice', 'ProgId', id) and (id <> 'PrimeExtractor.Archive');
end;
