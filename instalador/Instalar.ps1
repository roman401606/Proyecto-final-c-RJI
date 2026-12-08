<#
.SYNOPSIS
    Instala el Sistema de Gestión para Taller Mecánico y su base de datos.

.DESCRIPTION
    - Verifica que exista el runtime .NET 10 (Windows Desktop) si el paquete no es autocontenido.
    - Copia la aplicación a %LOCALAPPDATA%\Programs\TallerMecanicoRJI (no requiere administrador).
    - Ajusta la cadena de conexión en appsettings.json (opcional).
    - Crea la base de datos TallerMecanicoDB con datos de prueba (si no existe).
    - Crea accesos directos en el Escritorio y en el menú Inicio.

.EXAMPLE
    .\Instalar.ps1
    .\Instalar.ps1 -CadenaConexion "Server=.\SQLEXPRESS;Database=TallerMecanicoDB;Trusted_Connection=True;TrustServerCertificate=True;"
    .\Instalar.ps1 -RecrearBaseDatos
#>
param(
    # Cadena de conexión a SQL Server. Si se omite se usa LocalDB: (localdb)\MSSQLLocalDB
    [string]$CadenaConexion,
    # Carpeta de instalación.
    [string]$Destino = (Join-Path $env:LOCALAPPDATA 'Programs\TallerMecanicoRJI'),
    # Borra y vuelve a crear la base de datos aunque ya exista.
    [switch]$RecrearBaseDatos,
    # No crea accesos directos (útil para pruebas del instalador).
    [switch]$SinAccesosDirectos
)

$ErrorActionPreference = 'Stop'
$origen = Join-Path $PSScriptRoot 'app'
$exe = 'TallerMecanico.exe'

function Escribir-Paso([string]$texto) { Write-Host "`n>> $texto" -ForegroundColor Cyan }

if (-not (Test-Path (Join-Path $origen $exe))) {
    throw "No se encontró $exe en '$origen'. Ejecute primero CrearPaquete.ps1 o descomprima el paquete completo."
}

# 1. Runtime de .NET (solo si el paquete no incluye el runtime)
Escribir-Paso 'Verificando .NET 10 Desktop Runtime'
$autocontenido = Test-Path (Join-Path $origen 'coreclr.dll')
if (-not $autocontenido) {
    $runtimes = & dotnet --list-runtimes 2>$null
    if (-not ($runtimes -match 'Microsoft\.WindowsDesktop\.App 10\.')) {
        Write-Host 'No se encontró .NET 10 Desktop Runtime.' -ForegroundColor Yellow
        Write-Host 'Descárguelo de https://dotnet.microsoft.com/download/dotnet/10.0 (".NET Desktop Runtime 10 - Windows x64"), instálelo y vuelva a ejecutar este script.'
        Start-Process 'https://dotnet.microsoft.com/download/dotnet/10.0'
        exit 1
    }
}
Write-Host 'OK'

# 2. Copia de archivos (se conserva el appsettings.json de una instalación previa)
Escribir-Paso "Copiando la aplicación a $Destino"
$configuracionPrevia = Join-Path $Destino 'appsettings.json'
$respaldoConfiguracion = $null
if (Test-Path $configuracionPrevia) {
    $respaldoConfiguracion = Get-Content $configuracionPrevia -Raw -Encoding UTF8
}
New-Item -ItemType Directory -Path $Destino -Force | Out-Null
Copy-Item (Join-Path $origen '*') $Destino -Recurse -Force
if ($respaldoConfiguracion) {
    Set-Content -Path $configuracionPrevia -Value $respaldoConfiguracion -Encoding UTF8
    Write-Host 'Se conservó la configuración anterior (appsettings.json).'
}

# 3. Cadena de conexión
if ($CadenaConexion) {
    Escribir-Paso 'Actualizando la cadena de conexión en appsettings.json'
    $json = Get-Content $configuracionPrevia -Raw -Encoding UTF8 | ConvertFrom-Json
    $json.CadenaConexion = $CadenaConexion
    $json | ConvertTo-Json -Depth 5 | Set-Content $configuracionPrevia -Encoding UTF8
}

# 4. LocalDB (si se usa) y base de datos
$cadenaActual = (Get-Content $configuracionPrevia -Raw -Encoding UTF8 | ConvertFrom-Json).CadenaConexion
if ($cadenaActual -match 'localdb') {
    Escribir-Paso 'Iniciando SQL Server LocalDB'
    if (Get-Command sqllocaldb -ErrorAction SilentlyContinue) {
        & sqllocaldb start MSSQLLocalDB | Out-Null
        Write-Host 'OK'
    } else {
        Write-Host 'No se encontró SqlLocalDB. Instale "SQL Server Express LocalDB" o indique otra cadena con -CadenaConexion.' -ForegroundColor Yellow
    }
}

Escribir-Paso 'Creando la base de datos TallerMecanicoDB'
$argumento = if ($RecrearBaseDatos) { '--recrear-bd' } else { '--instalar-bd' }
$proceso = Start-Process -FilePath (Join-Path $Destino $exe) -ArgumentList $argumento -Wait -PassThru
switch ($proceso.ExitCode) {
    0 { Write-Host 'Base de datos lista.' -ForegroundColor Green }
    default {
        Write-Host "No se pudo crear la base de datos (código $($proceso.ExitCode))." -ForegroundColor Yellow
        Write-Host 'Puede crearla manualmente ejecutando database\TallerMecanicoDB.sql en SSMS o restaurando database\TallerMecanicoDB.bak.'
    }
}

# 5. Accesos directos
if (-not $SinAccesosDirectos) {
Escribir-Paso 'Creando accesos directos'
$shell = New-Object -ComObject WScript.Shell
foreach ($carpeta in @([Environment]::GetFolderPath('Desktop'), (Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs'))) {
    $acceso = $shell.CreateShortcut((Join-Path $carpeta 'Taller Mecánico RJI.lnk'))
    $acceso.TargetPath = Join-Path $Destino $exe
    $acceso.WorkingDirectory = $Destino
    $acceso.Description = 'Sistema de Gestión para Taller Mecánico'
    $acceso.Save()
}
}

Write-Host "`nInstalación completada. Abra 'Taller Mecánico RJI' desde el Escritorio o el menú Inicio." -ForegroundColor Green
