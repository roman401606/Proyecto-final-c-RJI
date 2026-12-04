; =====================================================================
;  Script de Inno Setup para generar TallerMecanico_Setup.exe
;  1. Ejecute primero instalador\CrearPaquete.ps1 (genera instalador\paquete\app)
;  2. Abra este archivo con Inno Setup 6 (https://jrsoftware.org/isinfo.php) y pulse Compile
; =====================================================================

#define MiApp "Taller Mecánico RJI"
#define MiVersion "1.0.0"
#define MiExe "TallerMecanico.exe"

[Setup]
AppId={{5B1F3C2E-7A4D-4E8B-9C61-2D7F0A9E4B13}
AppName={#MiApp}
AppVersion={#MiVersion}
AppPublisher=Equipo RJI (Roman, Isaac, Josué)
DefaultDirName={localappdata}\Programs\TallerMecanicoRJI
DefaultGroupName={#MiApp}
PrivilegesRequired=lowest
OutputDir=.
OutputBaseFilename=TallerMecanico_Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesInstallIn64BitMode=x64compatible

[Languages]
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "escritorio"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "paquete\app\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
; No se sobrescribe la configuración si ya existe (conserva la cadena de conexión del usuario)
Source: "paquete\app\appsettings.json"; DestDir: "{app}"; Flags: onlyifdoesntexist
Source: "paquete\database\*"; DestDir: "{app}\database"; Flags: ignoreversion

[Icons]
Name: "{group}\{#MiApp}"; Filename: "{app}\{#MiExe}"
Name: "{autodesktop}\{#MiApp}"; Filename: "{app}\{#MiExe}"; Tasks: escritorio

[Run]
; Crea la base de datos con datos de prueba si todavía no existe
Filename: "{app}\{#MiExe}"; Parameters: "--instalar-bd"; StatusMsg: "Creando la base de datos..."; Flags: waituntilterminated runhidden
Filename: "{app}\{#MiExe}"; Description: "{cm:LaunchProgram,{#MiApp}}"; Flags: nowait postinstall skipifsilent
