<#
.SYNOPSIS
    Compila la aplicación en modo Release y arma el paquete de instalación.

.DESCRIPTION
    1. Publica TallerMecanico.UI (Release, win-x64) en instalador\paquete\app
    2. Copia los scripts de instalación, el script SQL y el respaldo .bak
    3. Genera instalador\TallerMecanico_Instalador.zip listo para entregar

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\instalador\CrearPaquete.ps1
    powershell -ExecutionPolicy Bypass -File .\instalador\CrearPaquete.ps1 -Autocontenido
#>
param(
    # Incluye el runtime de .NET dentro del paquete (no requiere instalar .NET, pero pesa ~150 MB).
    [switch]$Autocontenido
)

$ErrorActionPreference = 'Stop'
$raiz = Split-Path -Parent $PSScriptRoot
$paquete = Join-Path $PSScriptRoot 'paquete'
$app = Join-Path $paquete 'app'
$zip = Join-Path $PSScriptRoot 'TallerMecanico_Instalador.zip'

Write-Host '== Limpiando paquete anterior ==' -ForegroundColor Cyan
if (Test-Path $paquete) { Remove-Item $paquete -Recurse -Force }
if (Test-Path $zip) { Remove-Item $zip -Force }
New-Item -ItemType Directory -Path $app | Out-Null

Write-Host '== Publicando la aplicación (Release) ==' -ForegroundColor Cyan
$proyecto = Join-Path $raiz 'src\TallerMecanico.UI\TallerMecanico.UI.csproj'
$argumentos = @('publish', $proyecto, '-c', 'Release', '-r', 'win-x64', '-o', $app, '-p:DebugType=None')
if ($Autocontenido) { $argumentos += '--self-contained', 'true' } else { $argumentos += '--self-contained', 'false' }
& dotnet @argumentos
if ($LASTEXITCODE -ne 0) { throw 'La publicación falló.' }

Write-Host '== Copiando scripts y base de datos ==' -ForegroundColor Cyan
Copy-Item (Join-Path $PSScriptRoot 'Instalar.ps1') $paquete
Copy-Item (Join-Path $PSScriptRoot 'Instalar.bat') $paquete
Copy-Item (Join-Path $PSScriptRoot 'Desinstalar.ps1') $paquete
New-Item -ItemType Directory -Path (Join-Path $paquete 'database') | Out-Null
Copy-Item (Join-Path $raiz 'database\TallerMecanicoDB.sql') (Join-Path $paquete 'database')
$respaldo = Join-Path $raiz 'database\TallerMecanicoDB.bak'
if (Test-Path $respaldo) { Copy-Item $respaldo (Join-Path $paquete 'database') }

Write-Host '== Comprimiendo ==' -ForegroundColor Cyan
Compress-Archive -Path (Join-Path $paquete '*') -DestinationPath $zip
Write-Host "Paquete listo: $zip" -ForegroundColor Green
