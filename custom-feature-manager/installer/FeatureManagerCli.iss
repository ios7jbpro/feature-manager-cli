#define MyAppName "MSI Feature Manager CLI"
#ifndef PackageVersion
  #define PackageVersion "1.0.0"
#endif
#define MyAppPublisher "Local build"

#ifdef TestMode
  #define MyAppId "{{8F5E9D52-3C07-4C8C-9F43-9B61C3B91A10}"
  #define BackupDir "{localappdata}\Temp\MsiProfileCliTestBackup"
  #define UninstallDir "{localappdata}\Temp\MsiProfileCliTestUninstall"
  #define OutputDirPath "..\artifacts\test"
  #define OutputBaseName "MsiFeatureManagerCliTestSetup"
#else
  #define MyAppId "{{4C5A0F5E-4B5A-4C64-A5C8-FE0F2C8A78D1}"
  #define BackupDir "{commonappdata}\MsiProfileCli"
  #define UninstallDir "{commonappdata}\MsiProfileCli\uninstall"
  #define OutputDirPath "..\dist"
  #define OutputBaseName "MsiFeatureManagerCliSetup-" + PackageVersion
#endif
#define BackupExe BackupDir + "\Feature_Manager.original.exe"

[Setup]
AppId={#MyAppId}
AppName={#MyAppName}
AppVersion={#PackageVersion}
AppVerName={#MyAppName} {#PackageVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={pf}\Feature Manager
DisableDirPage=yes
DisableProgramGroupPage=yes
AllowNoIcons=yes
#ifdef TestMode
PrivilegesRequired=lowest
#else
PrivilegesRequired=admin
#endif
ArchitecturesAllowed=x64compatible
OutputDir={#OutputDirPath}
OutputBaseFilename={#OutputBaseName}
SetupIconFile=..\app.ico
Compression=lzma2/fast
SolidCompression=yes
WizardStyle=modern
UninstallDisplayName={#MyAppName}
UninstallFilesDir={#UninstallDir}
ChangesAssociations=no

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Files]
Source: "..\artifacts\install\*"; DestDir: "{app}"; Flags: ignoreversion

[Run]
Filename: "{app}\Feature_Manager.exe"; Description: "Launch Feature Manager"; Flags: nowait postinstall skipifsilent runasoriginaluser

[Code]
function BackupPath: String;
begin
  Result := ExpandConstant('{#BackupExe}');
end;

function StopFeatureManager: Boolean;
var
  Code: Integer;
  Attempt: Integer;
begin
  Result := True;
#ifdef TestMode
  Log('TestMode: not stopping the real Feature Manager process.');
#else
  // Only the desktop Feature Manager is replaced. The MSI Foundation Service and
  // its helper files are left untouched.
  for Attempt := 1 to 15 do
  begin
    Exec(ExpandConstant('{sys}\taskkill.exe'), '/F /IM Feature_Manager.exe /T', '', SW_HIDE, ewWaitUntilTerminated, Code);
    if Code = 128 then
    begin
      Log('Feature_Manager.exe is not running.');
      exit;
    end;
    Log('taskkill attempt ' + IntToStr(Attempt) + ' returned ' + IntToStr(Code));
    Sleep(200);
  end;
  Result := False;
#endif
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Dir: String;
  Backup: String;
begin
  Result := '';
  Dir := RemoveBackslashUnlessRoot(WizardDirValue);
  if (not FileExists(AddBackslash(Dir) + 'Feature_Manager.exe')) or
     (not FileExists(AddBackslash(Dir) + 'MSIAPService.exe')) or
     (not FileExists(AddBackslash(Dir) + 'NamedPipeClientLib.dll')) then
  begin
    Result := 'Install this on top of an existing MSI Feature Manager installation in ' + Dir + '. ' +
              'The vendor Feature_Manager.exe, MSIAPService.exe and NamedPipeClientLib.dll must be present.';
    exit;
  end;

  if not StopFeatureManager then
  begin
    Result := 'Could not stop Feature Manager. Choose Exit from its tray menu and retry the install.';
    exit;
  end;
  Sleep(250);

  Backup := BackupPath;
  if not FileExists(Backup) then
  begin
    if not ForceDirectories(ExpandConstant('{#BackupDir}')) then
    begin
      Result := 'Cannot create the backup directory for the original Feature Manager.';
      exit;
    end;
    if not CopyFile(AddBackslash(Dir) + 'Feature_Manager.exe', Backup, False) then
    begin
      Result := 'Cannot back up the original Feature Manager before replacing it.';
      exit;
    end;
    Log('Backed up the original Feature Manager to ' + Backup);
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Target: String;
  Backup: String;
begin
  if CurUninstallStep = usPostUninstall then
  begin
    Backup := BackupPath;
    Target := AddBackslash(ExpandConstant('{app}')) + 'Feature_Manager.exe';
    if FileExists(Backup) and DirExists(ExpandConstant('{app}')) then
    begin
      if CopyFile(Backup, Target, False) then
        Log('Restored the original Feature Manager from ' + Backup)
      else
        MsgBox('The original Feature Manager backup could not be restored to ' + Target + '.', mbError, MB_OK);
    end;
  end;
end;
