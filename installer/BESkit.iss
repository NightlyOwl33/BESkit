#define AppVersion "4.4.0"
[Setup]
AppId=BESkit.Desktop
AppName=BESkit
AppVersion={#AppVersion}
DefaultDirName={localappdata}\Programs\BESkit
DefaultGroupName=BESkit
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\dist
OutputBaseFilename=BESkit-Setup-win-x64
Compression=lzma2/fast
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
RestartApplications=no
ChangesEnvironment=yes
ChangesAssociations=yes
UninstallDisplayIcon={app}\BESkit.Desktop.exe
[Tasks]
Name: explorer; Description: "Add BESkit to Explorer context menu"; Flags: checkedonce
Name: desktopicon; Description: "Create desktop shortcut"; Flags: unchecked
[Files]
Source: "..\publish\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion
[Icons]
Name: "{userprograms}\BESkit"; Filename: "{app}\BESkit.Desktop.exe"; WorkingDir: "{userdocs}"
Name: "{userdesktop}\BESkit"; Filename: "{app}\BESkit.Desktop.exe"; WorkingDir: "{userdocs}"; Tasks: desktopicon
[Registry]
Root: HKCU; Subkey: "Software\Classes\Directory\shell\BESkit"; ValueType: string; ValueData: "Open in BESkit"; Flags: uninsdeletekey; Tasks: explorer
Root: HKCU; Subkey: "Software\Classes\Directory\shell\BESkit"; ValueType: string; ValueName: "Icon"; ValueData: "{app}\BESkit.Desktop.exe"; Tasks: explorer
Root: HKCU; Subkey: "Software\Classes\Directory\shell\BESkit\command"; ValueType: string; ValueData: """{app}\BESkit.Desktop.exe"" ""%1\."""; Tasks: explorer
Root: HKCU; Subkey: "Software\Classes\Directory\Background\shell\BESkit"; ValueType: string; ValueData: "Open in BESkit"; Flags: uninsdeletekey; Tasks: explorer
Root: HKCU; Subkey: "Software\Classes\Directory\Background\shell\BESkit\command"; ValueType: string; ValueData: """{app}\BESkit.Desktop.exe"" ""%V\."""; Tasks: explorer
[Run]
Filename: "{app}\BESkit.Desktop.exe"; Description: "Launch BESkit"; Flags: nowait postinstall skipifsilent
[Code]
procedure CurStepChanged(CurStep: TSetupStep);
var P, A: string;
begin
 if CurStep = ssPostInstall then begin
  A := ExpandConstant('{app}');
  if not RegQueryStringValue(HKCU, 'Environment', 'Path', P) then P := '';
  if Pos(';' + Lowercase(A) + ';', ';' + Lowercase(P) + ';') = 0 then begin
   if (P <> '') and (P[Length(P)] <> ';') then P := P + ';';
   RegWriteExpandStringValue(HKCU, 'Environment', 'Path', P + A);
  end;
 end;
end;
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var P, A, Q: string; I: Integer;
begin
 if CurUninstallStep = usUninstall then begin
  A := ExpandConstant('{app}');
  if RegQueryStringValue(HKCU, 'Environment', 'Path', P) then begin
   Q := ';' + P + ';';
   I := Pos(';' + Lowercase(A) + ';', Lowercase(Q));
   if I > 0 then begin
    Delete(Q, I, Length(A)+1);
    P := Copy(Q, 2, Length(Q)-2);
    RegWriteExpandStringValue(HKCU, 'Environment', 'Path', P);
   end;
  end;
 end;
end;
