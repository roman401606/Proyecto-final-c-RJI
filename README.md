# Sistema de Gestión para Taller Mecánico — Proyecto Final C#

Aplicación de escritorio **Windows Forms (.NET 10, C#)** que centraliza la operación diaria de un
**taller mecánico automotriz**: clientes y sus vehículos, agenda y órdenes de servicio, catálogo de
servicios y refacciones (importación CSV), configuración en JSON, persistencia en **Microsoft SQL
Server** (ADO.NET) e interfaz bilingüe **Español / Inglés** que cambia en tiempo real.

**Equipo RJI:** Roman · Isaac · Josué

## Funcionalidades

| Módulo | Qué hace |
|---|---|
| Configuración (JSON) | Lee `appsettings.json` al iniciar (nombre comercial, IVA, horario, moneda, idioma, cadena de conexión y reglas de precio) y lo guarda desde el panel de configuración. |
| Multi-idioma | Selector Español / English en la barra superior. Todas las ventanas abiertas, menús, columnas, ayudas y `MessageBox` se traducen al instante. |
| Clientes y vehículos | CRUD con búsqueda en tiempo real (nombre, teléfono, correo o placa), baja lógica / reactivación y eliminación física protegida. |
| Catálogo CSV | Importación con vista previa auditada, bitácora de errores por línea y sincronización transaccional. Exportación de órdenes cerradas y corte de caja a CSV. |
| Órdenes y agenda | Orden con cliente, vehículo, técnico, horario, diagnóstico y renglones; cálculo automático y máquina de estados (Pendiente → En proceso → Finalizada / Cancelada). |
| Tablero | Órdenes activas con código de colores (estatus, retraso, urgencia) y panel lateral de detalle. |

### Retos de lógica resueltos

1. **No-solapamiento de agenda** — `AgendaServicio.BuscarTraslapes` (intervalos semiabiertos, ordenamiento y poda).
2. **Auditoría, sanitización y reconciliación CSV ↔ SQL Server** — `ImportadorCatalogoCsv.AnalizarLineas`.
3. **Motor de cálculo polimórfico con descuentos escalonados** — `CalculadoraServicioBase` → `ServicioEstandar`, `ServicioUrgente`, `ServicioGarantia`.

## Estructura de la solución

```
TallerMecanico.sln
├── src/
│   ├── TallerMecanico.Dominio     Capa de dominio: entidades, records, enums, interfaces de repositorio
│   ├── TallerMecanico.Datos       Capa de acceso a datos: repositorios ADO.NET (Microsoft.Data.SqlClient)
│   ├── TallerMecanico.Servicios   Capa de servicios: reglas de negocio, cálculo, agenda, CSV, JSON, idiomas
│   └── TallerMecanico.UI          Capa de presentación: formularios Windows Forms
├── tests/TallerMecanico.Pruebas   Pruebas unitarias e integración (MSTest)
├── database/                      Script .sql (tablas, FK, datos de prueba) y respaldo .bak
├── ejemplos/                      Archivos CSV de ejemplo para la importación
├── instalador/                    Scripts de instalación (PowerShell e Inno Setup)
└── docs/                          Manual técnico, manual de usuario, capturas y entregables
```

## Inicio rápido

Requisitos: Windows 10/11, **.NET 10 SDK** (o Visual Studio 2026) y **SQL Server** (LocalDB, Express o superior).

```powershell
git clone https://github.com/roman401606/Proyecto-final-c-RJI.git
cd Proyecto-final-c-RJI
dotnet run --project src/TallerMecanico.UI
```

Al primer inicio, si la base `TallerMecanicoDB` no existe, la aplicación ofrece crearla con datos de
prueba. La cadena de conexión se cambia en `src/TallerMecanico.UI/appsettings.json` o desde
**Archivo → Configuración**.

Pruebas:

```powershell
dotnet test                                   # todas (121)
dotnet test --filter TestCategory=Unitaria    # solo unitarias
dotnet test --filter TestCategory=Integracion # solo integración (requiere SQL Server)
```

## Documentación

- [Manual técnico](docs/ManualTecnico.md) — arquitectura, diagramas, base de datos, configuración y pruebas.
- [Manual de usuario](docs/ManualUsuario.md) — guía ilustrada de cada módulo.
- [Reporte de participación](docs/ReporteParticipacion.md) y [Reflexiones](docs/Reflexiones.md).
- [Guion del video](docs/GuionVideo.md).
