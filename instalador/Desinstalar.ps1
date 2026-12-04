<#
.SYNOPSIS
    Desinstala la aplicación (la base de datos se conserva salvo que se indique -BorrarBaseDatos).
#>
param(
    [string]$Destino = (Join-Path $env:LOCALAPPDATA 'Programs\TallerMecanicoRJI'),
    [switch]$BorrarBaseDatos
)

$ErrorActionPreference = 'Stop'

if ($BorrarBaseDatos) {
    $cadena = (Get-Content (Join-Path $Destino 'appsettings.json') -Raw -Encoding UTF8 | ConvertFrom-Json).CadenaConexion
    $constructor = New-Object System.Data.SqlClient.SqlConnectionStringBuilder $cadena
    $nombreBase = $constructor.InitialCatalog
    $constructor.InitialCatalog = 'master'
    $conexion = New-Object System.Data.SqlClient.SqlConnection $constructor.ConnectionString
    $conexion.Open()
    $comando = $conexion.CreateCommand()
    # El nombre de una base no se puede parametrizar: se valida antes de usarlo.
    if ($nombreBase -notmatch '^[A-Za-z0-9_]+$') { throw 'Nombre de base de datos no válido.' }
    $comando.CommandText = "IF DB_ID('$nombreBase') IS NOT NULL BEGIN ALTER DATABASE [$nombreBase] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$nombreBase]; END"
    [void]$comando.ExecuteNonQuery()
    $conexion.Close()
    Write-Host "Base de datos $nombreBase eliminada."
}

Remove-Item (Join-Path ([Environment]::GetFolderPath('Desktop')) 'Taller Mecánico RJI.lnk') -ErrorAction SilentlyContinue
Remove-Item (Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs\Taller Mecánico RJI.lnk') -ErrorAction SilentlyContinue
if (Test-Path $Destino) { Remove-Item $Destino -Recurse -Force }
Write-Host 'Aplicación desinstalada.' -ForegroundColor Green
