# Manual de Instalación y Descripción Técnica

**Sistema de Gestión para Taller Mecánico** · Versión 1.0.0 · Equipo RJI (Roman, Isaac, Josué)

Documento dirigido al personal de TI responsable de instalar, configurar y mantener el sistema.

---

## 1. Requisitos

### 1.1 Hardware

| Recurso | Mínimo | Recomendado |
|---|---|---|
| Procesador | x64 de 2 núcleos, 1.6 GHz | 4 núcleos |
| Memoria RAM | 4 GB | 8 GB |
| Disco | 500 MB libres (app + LocalDB) | 2 GB |
| Pantalla | 1366 × 768 | 1920 × 1080 |

### 1.2 Software

| Componente | Versión | Uso |
|---|---|---|
| Windows | 10 (21H2) u 11, 64 bits | Sistema operativo |
| .NET Desktop Runtime | 10.0 | Ejecutar la aplicación (el SDK solo es necesario para compilar) |
| .NET SDK / Visual Studio | .NET 10 SDK / Visual Studio 2026 (carga "Desarrollo de escritorio de .NET") | Compilar y ejecutar pruebas |
| Microsoft SQL Server | LocalDB 2019+, Express, Developer o Standard | Base de datos |
| SSMS o Azure Data Studio | Cualquier versión reciente | Restaurar / consultar la BD (opcional) |
| Git | 2.40+ | Control de versiones |

Paquete NuGet utilizado: `Microsoft.Data.SqlClient 5.2.2` (acceso a datos) y `MSTest 4.0.2` (pruebas).

---

## 2. Arquitectura del sistema

La solución está separada en **cuatro capas**, cada una en su propio proyecto. Las dependencias
apuntan hacia el dominio; la capa de servicios no conoce SQL Server, solo las **interfaces** de los
repositorios (inversión de dependencias), lo que permite probarla con dobles en memoria.

```mermaid
flowchart TB
    UI["TallerMecanico.UI<br/>Capa de Presentación<br/>(formularios WinForms)"]
    SRV["TallerMecanico.Servicios<br/>Capa de Servicios<br/>(reglas, cálculo, agenda, CSV, JSON, idiomas)"]
    DAT["TallerMecanico.Datos<br/>Capa de Acceso a Datos<br/>(repositorios ADO.NET)"]
    DOM["TallerMecanico.Dominio<br/>Capa de Dominio<br/>(entidades, records, enums, interfaces)"]
    DB[("SQL Server<br/>TallerMecanicoDB")]
    JSON[/"appsettings.json"/]
    CSV[/"archivos .csv"/]

    UI --> SRV
    UI --> DAT
    SRV --> DOM
    DAT --> DOM
    UI --> DOM
    DAT --> DB
    SRV --> JSON
    SRV --> CSV
```

| Capa | Proyecto | Responsabilidad | Ejemplos |
|---|---|---|---|
| Presentación | `TallerMecanico.UI` | Capturar entradas y mostrar información. Sin SQL ni reglas de negocio. | `FrmTablero`, `FrmOrden`, `FormularioBase`, `ServiciosApp` (raíz de composición) |
| Dominio | `TallerMecanico.Dominio` | Modelo del negocio fuertemente tipado. | `Cliente`, `OrdenServicio`, `IntervaloTiempo` (record struct), `ResultadoCalculo` (record), `IOrdenRepositorio` |
| Servicios | `TallerMecanico.Servicios` | Validaciones, cálculos, algoritmos y manejo de archivos JSON / CSV. | `GestorOrdenes`, `AgendaServicio`, `CalculadoraServicioBase`, `ImportadorCatalogoCsv`, `ConfiguracionServicio`, `Localizador` |
| Acceso a datos | `TallerMecanico.Datos` | Comunicación exclusiva con SQL Server. | `ClienteRepositorio`, `OrdenRepositorio`, `CatalogoRepositorio`, `InicializadorBaseDatos` |

### 2.1 Diagrama de clases

```mermaid
classDiagram
    direction LR
    class EntidadBase {
        <<abstract>>
        +int Id
        +bool EsNueva
        +Equals(obj) bool
    }
    class Cliente {
        +string Nombre
        +string Telefono
        +string Email
        +bool EsMiembro
        +bool Activo
        +List~Vehiculo~ Vehiculos
    }
    class Vehiculo {
        +int ClienteId
        +string Placa
        +string Marca
        +string Modelo
        +int Anio
        +string Descripcion
    }
    class Tecnico {
        +string Nombre
        +string Especialidad
    }
    class ItemCatalogo {
        +string Codigo
        +string Descripcion
        +TipoItem Tipo
        +decimal Precio
        +int Existencia
    }
    class OrdenServicio {
        +DateTime FechaInicio
        +DateTime FechaFin
        +TipoServicio TipoServicio
        +EstatusOrden Estatus
        +decimal Total
        +List~DetalleOrden~ Detalles
        +PuedeCambiarA(estatus) bool
        +EstaRetrasada(ahora) bool
        +AplicarCalculo(resultado)
    }
    class DetalleOrden {
        +int ItemCatalogoId
        +int Cantidad
        +decimal PrecioUnitario
        +decimal Importe
    }
    EntidadBase <|-- Cliente
    EntidadBase <|-- Vehiculo
    EntidadBase <|-- Tecnico
    EntidadBase <|-- ItemCatalogo
    EntidadBase <|-- OrdenServicio
    EntidadBase <|-- DetalleOrden
    Cliente "1" o-- "*" Vehiculo
    OrdenServicio "1" *-- "*" DetalleOrden

    class CalculadoraServicioBase {
        <<abstract>>
        +TipoServicio Tipo*
        +Calcular(ContextoCalculo) ResultadoCalculo
        #ObtenerDescuentos(Desglose, ContextoCalculo)
        #ObtenerRecargos(Desglose, ContextoCalculo)
        #DescuentoPorVolumen(Desglose, ReglasPrecio)$
    }
    class ServicioEstandar
    class ServicioUrgente {
        #ObtenerRecargos()
    }
    class ServicioGarantia {
        #ObtenerDescuentos()
        #ObtenerRecargos()
    }
    class FabricaCalculadoras {
        <<static>>
        +Crear(TipoServicio) CalculadoraServicioBase$
    }
    CalculadoraServicioBase <|-- ServicioEstandar
    CalculadoraServicioBase <|-- ServicioUrgente
    CalculadoraServicioBase <|-- ServicioGarantia
    FabricaCalculadoras ..> CalculadoraServicioBase

    class IOrdenRepositorio {
        <<interface>>
        +ObtenerCitasDelTecnico(id, fecha)
        +Insertar(orden) int
        +CambiarEstatus(id, estatus, cierre)
    }
    class RepositorioBase {
        <<abstract>>
        #AbrirConexion() SqlConnection
        #Ejecutar(operacion)
    }
    class OrdenRepositorio
    RepositorioBase <|-- OrdenRepositorio
    IOrdenRepositorio <|.. OrdenRepositorio

    class GestorOrdenes {
        +event OrdenModificada
        +Guardar(orden) int
        +CambiarEstatus(orden, estatus)
        +Calcular(orden) ResultadoCalculo
    }
    class AgendaServicio {
        +VerificarDisponibilidad(tecnico, inicio, fin, excluir)
        +BuscarTraslapes(nuevo, citas, excluir)$
    }
    GestorOrdenes --> IOrdenRepositorio
    GestorOrdenes --> AgendaServicio
    GestorOrdenes ..> FabricaCalculadoras
    AgendaServicio --> IOrdenRepositorio
```

### 2.2 Diagrama entidad-relación (SQL Server)

```mermaid
erDiagram
    Clientes ||--o{ Vehiculos : "posee"
    Clientes ||--o{ OrdenesServicio : "solicita"
    Vehiculos ||--o{ OrdenesServicio : "es atendido en"
    Tecnicos ||--o{ OrdenesServicio : "atiende"
    OrdenesServicio ||--|{ DetalleOrden : "contiene"
    CatalogoItems ||--o{ DetalleOrden : "se aplica en"

    Clientes {
        int Id PK
        nvarchar100 Nombre
        nvarchar20 Telefono
        nvarchar120 Email "NULL"
        bit EsMiembro
        bit Activo
        datetime2 FechaRegistro
    }
    Vehiculos {
        int Id PK
        int ClienteId FK
        nvarchar15 Placa UK
        nvarchar50 Marca
        nvarchar50 Modelo
        int Anio "CHECK 1950-2100"
        nvarchar30 Color "NULL"
        bit Activo
    }
    Tecnicos {
        int Id PK
        nvarchar100 Nombre
        nvarchar80 Especialidad
        bit Activo
    }
    CatalogoItems {
        int Id PK
        nvarchar20 Codigo UK
        nvarchar150 Descripcion
        tinyint Tipo "0 servicio, 1 refaccion"
        decimal Precio "CHECK >= 0"
        int Existencia
        bit Activo
        datetime2 FechaActualizacion
    }
    OrdenesServicio {
        int Id PK
        int ClienteId FK
        int VehiculoId FK
        int TecnicoId FK
        datetime2 FechaInicio
        datetime2 FechaFin "CHECK Fin > Inicio"
        nvarchar500 Diagnostico
        tinyint TipoServicio
        tinyint Estatus
        decimal Subtotal
        decimal Descuento
        decimal Recargo
        decimal Impuesto
        decimal Total
        datetime2 FechaCierre "NULL"
    }
    DetalleOrden {
        int Id PK
        int OrdenId FK "ON DELETE CASCADE"
        int ItemCatalogoId FK
        int Cantidad "CHECK > 0"
        decimal PrecioUnitario
    }
    BitacoraImportacion {
        int Id PK
        datetime2 Fecha
        nvarchar260 Archivo
        int Insertados
        int Actualizados
        int Errores
    }
```

Índice `IX_Ordenes_Tecnico_Fecha (TecnicoId, FechaInicio) INCLUDE (FechaFin, Estatus)` para acelerar
la consulta de la agenda.

---

## 3. Instalación

### 3.1 Opción A — Paquete de instalación (usuario final)

1. Descomprima `TallerMecanico_Instalador.zip` (se genera con `instalador\CrearPaquete.ps1`).
2. Doble clic en **`Instalar.bat`**. El script:
   - verifica el **.NET 10 Desktop Runtime** (si falta, abre la página de descarga);
   - copia la aplicación a `%LOCALAPPDATA%\Programs\TallerMecanicoRJI` (no requiere administrador);
   - inicia LocalDB y crea la base `TallerMecanicoDB` con datos de prueba si no existe;
   - crea accesos directos en el Escritorio y el menú Inicio.
3. Para otro servidor SQL:
   ```powershell
   .\Instalar.ps1 -CadenaConexion "Server=.\SQLEXPRESS;Database=TallerMecanicoDB;Trusted_Connection=True;TrustServerCertificate=True;"
   ```
4. Desinstalar: `.\Desinstalar.ps1` (agregue `-BorrarBaseDatos` para eliminar también la base).

Para obtener un **`TallerMecanico_Setup.exe`** abra `instalador\TallerMecanico.iss` con
[Inno Setup 6](https://jrsoftware.org/isinfo.php) después de ejecutar `CrearPaquete.ps1` y pulse *Compile*.

### 3.2 Opción B — Desde el código fuente (desarrolladores)

```powershell
git clone https://github.com/roman401606/Proyecto-final-c-RJI.git
cd Proyecto-final-c-RJI
dotnet build
dotnet run --project src/TallerMecanico.UI
```

O bien abra `TallerMecanico.sln` en Visual Studio, establezca **TallerMecanico.UI** como proyecto de
inicio y presione **F5**.

---

## 4. Base de datos

### 4.1 Crear desde el script

El archivo `database/TallerMecanicoDB.sql` crea la base, las 7 tablas, llaves primarias y foráneas,
restricciones `CHECK`/`UNIQUE`, índices y los datos de prueba (3 técnicos, 5 clientes, 6 vehículos,
13 elementos de catálogo y 8 órdenes con fechas relativas al día de ejecución).

- **SSMS:** Archivo → Abrir → `TallerMecanicoDB.sql` → Ejecutar (F5).
- **sqlcmd:** `sqlcmd -S "(localdb)\MSSQLLocalDB" -i database\TallerMecanicoDB.sql`
- **Automático:** al abrir la aplicación, si la base no existe se ofrece crearla (usa el mismo script, embebido en `TallerMecanico.Datos`).
- **Línea de comandos:** `TallerMecanico.exe --instalar-bd` (crea si no existe) o `--recrear-bd` (recrea).

> El script **recrea** las tablas: borra los datos existentes.

### 4.2 Restaurar el respaldo `.bak`

`database/TallerMecanicoDB.bak` es un respaldo completo de la base con los datos de prueba.

**SSMS:** clic derecho en *Bases de datos* → *Restaurar base de datos…* → *Dispositivo* →
seleccione el `.bak` → en *Archivos* marque *Reubicar todos los archivos en la carpeta* → Aceptar.

**T-SQL:**

```sql
RESTORE FILELISTONLY FROM DISK = N'C:\ruta\TallerMecanicoDB.bak';  -- consulta los nombres lógicos

RESTORE DATABASE TallerMecanicoDB
FROM DISK = N'C:\ruta\TallerMecanicoDB.bak'
WITH MOVE N'TallerMecanicoDB'     TO N'C:\SQLData\TallerMecanicoDB.mdf',
     MOVE N'TallerMecanicoDB_log' TO N'C:\SQLData\TallerMecanicoDB_log.ldf',
     REPLACE, RECOVERY;
```

**Generar un nuevo respaldo:**

```sql
BACKUP DATABASE TallerMecanicoDB TO DISK = N'C:\ruta\TallerMecanicoDB.bak' WITH INIT, FORMAT;
```

### 4.3 Seguridad del acceso a datos

- Todas las consultas usan **parámetros** (`Parameters.AddWithValue` / `SqlParameter`). Incluso el filtro
  `IN (...)` del tablero genera un parámetro por valor. Las búsquedas `LIKE` escapan los comodines
  `%`, `_` y `[` que escriba el usuario.
- Toda `SqlConnection`, `SqlCommand`, `SqlDataReader`, `StreamReader` y `StreamWriter` está dentro de
  bloques `using`.
- Operaciones críticas con `SqlTransaction`: alta/edición de orden con sus detalles, cierre de orden con
  descuento de inventario, baja de cliente con sus vehículos y sincronización de la importación CSV
  (incluido el registro en `BitacoraImportacion`). Ante cualquier error se ejecuta `Rollback`.
- Los errores de SQL Server se traducen a `AccesoDatosException` con mensajes entendibles (llave
  duplicada, integridad referencial, servidor inaccesible…) para que la interfaz nunca colapse.

---

## 5. Configuración (`appsettings.json`)

El archivo se encuentra junto al ejecutable (en desarrollo: `src/TallerMecanico.UI/appsettings.json`).
Se lee al iniciar y se puede editar desde **Archivo → Configuración**.

```json
{
  "NombreComercial": "Taller Mecánico RJI",
  "TasaImpuesto": 0.16,
  "HoraApertura": "08:00:00",
  "HoraCierre": "19:00:00",
  "Moneda": "MXN",
  "Idioma": "es",
  "CadenaConexion": "Server=(localdb)\\MSSQLLocalDB;Database=TallerMecanicoDB;Trusted_Connection=True;TrustServerCertificate=True;",
  "ReglasPrecio": {
    "RecargoUrgente": 0.25,
    "RecargoFueraHorario": 0.15,
    "DescuentoMembresia": 0.10,
    "CoberturaGarantia": 1.00,
    "DescuentosVolumen": [
      { "CantidadMinima": 5,  "Porcentaje": 0.05 },
      { "CantidadMinima": 10, "Porcentaje": 0.10 },
      { "CantidadMinima": 20, "Porcentaje": 0.15 }
    ]
  }
}
```

| Clave | Descripción |
|---|---|
| `TasaImpuesto` y porcentajes | Fracciones (0.16 = 16 %). En la pantalla se capturan de 0 a 100. |
| `HoraApertura` / `HoraCierre` | Formato `hh:mm:ss`. Fuera de este horario se aplica recargo. |
| `Idioma` | `es` o `en`: idioma con el que arranca la aplicación. |
| `CadenaConexion` | En JSON la barra invertida se escribe doble: `(localdb)\\MSSQLLocalDB`. |

Ejemplos de cadena de conexión:

| Servidor | Cadena |
|---|---|
| LocalDB | `Server=(localdb)\\MSSQLLocalDB;Database=TallerMecanicoDB;Trusted_Connection=True;TrustServerCertificate=True;` |
| SQL Express | `Server=.\\SQLEXPRESS;Database=TallerMecanicoDB;Trusted_Connection=True;TrustServerCertificate=True;` |
| Usuario SQL | `Server=servidor;Database=TallerMecanicoDB;User Id=usuario;Password=***;TrustServerCertificate=True;` |

Si el JSON se daña, la aplicación lo detecta al iniciar y ofrece restaurar los valores por defecto.

---

## 6. Algoritmos principales

### 6.1 Validación de no-solapamiento de agenda (`AgendaServicio`)

1. Se consultan en SQL Server las citas **no canceladas** del técnico en la(s) fecha(s) que abarca el intervalo.
2. Se ordenan por hora de inicio (O(n log n)).
3. Se recorre la lista aplicando la regla de intervalos semiabiertos `[inicio, fin)`:
   **A y B se traslapan si `A.Inicio < B.Fin` y `B.Inicio < A.Fin`**. Una cita que termina a las 10:00 no
   choca con otra que empieza a las 10:00.
4. **Poda:** en cuanto una cita empieza a la hora de fin solicitada o después, se detiene el recorrido.
5. En una reprogramación se excluye la propia orden. Las canceladas no bloquean.

### 6.2 Auditoría, sanitización y reconciliación CSV (`ImportadorCatalogoCsv`)

1. Lectura línea por línea con `StreamReader` (detecta BOM); ignora líneas vacías y el encabezado; detecta separador `,` o `;`.
2. División respetando comillas (`"Texto, con coma"`) y comillas escapadas (`""`).
3. Sanitización: elimina caracteres de control y símbolos no permitidos, compacta espacios, normaliza el código a mayúsculas.
4. Validación de tipos (precio decimal con `$`, separador de miles o coma decimal; existencia entera ≥ 0; tipo en español o inglés). **Una fila corrupta no detiene el proceso**: se registra en la bitácora con su número de línea.
5. Duplicados dentro del archivo con un `Dictionary` en memoria (O(1)): gana la última aparición y se genera una advertencia.
6. Reconciliación con un diccionario `código → precio` leído de SQL Server: **Insertar**, **Actualizar precio** o **Sin cambios**.
7. Sincronización en una sola `SqlTransaction` + registro en `BitacoraImportacion`.

### 6.3 Motor de cálculo polimórfico (`CalculadoraServicioBase`)

Patrón *Template Method*: la clase base define el algoritmo (desglose → descuentos → recargos →
impuesto → total) y cada subclase redefine sus reglas. `FabricaCalculadoras` elige la subclase.

| Regla | Estándar | Urgente | Garantía |
|---|---|---|---|
| Descuento escalonado por volumen de refacciones (5/10/20 piezas → 5/10/15 %) | ✔ | ✔ | ✔ |
| Descuento de membresía sobre mano de obra (10 %) | ✔ | ✔ | Solo sobre la parte no cubierta |
| Recargo fuera de horario sobre mano de obra (15 %) | ✔ | ✔ | ✖ |
| Recargo urgente sobre mano de obra (25 %) | ✖ | ✔ | ✖ |
| Cobertura de mano de obra (100 %) | ✖ | ✖ | ✔ |

Todos los porcentajes provienen de `appsettings.json`. El descuento nunca supera el subtotal y los
importes se redondean a 2 decimales (`MidpointRounding.AwayFromZero`).

---

## 7. Conceptos de programación aplicados

| Concepto | Dónde |
|---|---|
| Herencia | `EntidadBase` → entidades; `RepositorioBase` → repositorios; `FormularioBase` → formularios; `CalculadoraServicioBase` → tipos de servicio |
| Polimorfismo | `ObtenerDescuentos` / `ObtenerRecargos` sobrescritos; `FabricaCalculadoras` |
| Encapsulamiento | Setters que normalizan (`Cliente.Telefono`, `Vehiculo.Placa`), máquina de estados privada en `OrdenServicio` |
| Abstracción / interfaces | `IClienteRepositorio`, `IOrdenRepositorio`… |
| Records | `IntervaloTiempo` (record struct), `ResultadoCalculo`, `FilaImportacion`, `ErrorImportacion`, `CitaAgendada` |
| Colecciones y LINQ | `List<T>`, `Dictionary<K,V>`, `HashSet<T>`, `BindingList<T>`, consultas LINQ en filtros y reportes |
| Eventos propios | `Localizador.IdiomaCambiado`, `GestorOrdenes.OrdenModificada`, `ConfiguracionServicio.ConfiguracionGuardada`, `ServiciosApp.CatalogoActualizado` |
| Eventos de WinForms | Teclado (`KeyDown`, `KeyPress`), tabla (`CellFormatting`, `CurrentCellChanged`, `CellDoubleClick`), ciclo de vida (`OnLoad`, `OnFormClosing`, `OnFormClosed`, `OnActivated`), `Timer.Tick`, arrastrar y soltar (`DragEnter`, `DragDrop`) |
| Excepciones | `ReglaNegocioException` (con clave de traducción), `AccesoDatosException`, manejo global en `Program` |

Convenciones de Microsoft: PascalCase en clases, métodos y propiedades; camelCase en variables y
parámetros; `_camelCase` en campos privados; prefijos de controles `btn`, `txt`, `lbl`, `dgv`, `cmb`,
`dtp`, `chk`, `nud`, `grp`, `rdb`, `mnu`. Todo el código tiene comentarios XML (`///`) y la
compilación genera el archivo de documentación de cada proyecto.

---

## 8. Proyecto de pruebas

`tests/TallerMecanico.Pruebas` (MSTest) contiene **121 pruebas**:

| Categoría | Clase | Qué verifica |
|---|---|---|
| Unitaria | `MotorCalculoTests` | Reglas de cada tipo de servicio, niveles de descuento escalonado, redondeo, fábrica polimórfica |
| Unitaria | `AgendaTests` | Bordes contiguos, traslapes parciales/contenidos, poda, reprogramación, canceladas, medianoche |
| Unitaria | `ImportadorCsvTests`, `CsvUtilidadesTests` | Reconciliación, bitácora por línea, duplicados, sanitización, separadores y formatos numéricos |
| Unitaria | `ReglasNegocioTests` | Validaciones, máquina de estados, gestor de órdenes con repositorio en memoria |
| Unitaria | `LocalizacionTests` | Mismas claves en ambos idiomas, evento de cambio, traducción de argumentos |
| Integración | `RepositoriosSqlTests` | CRUD real, inyección SQL, rollback de transacciones, inventario, agenda con BD, reportes |
| Integración | `ArchivosCsvTests`, `ConfiguracionJsonTests` | Importación archivo → SQL Server, exportación CSV, lectura/escritura de JSON |

Las pruebas de integración crean automáticamente la base **`TallerMecanicoDB_Pruebas`** (cadena en
`tests/TallerMecanico.Pruebas/appsettings.pruebas.json` o en la variable de entorno
`TALLER_PRUEBAS_CONEXION`). Si no hay SQL Server se marcan como *no concluyentes* en lugar de fallar.

**Ejecución en Visual Studio:** Prueba → Explorador de pruebas → *Ejecutar todas* (Ctrl+R, A).
Agrupe por *Rasgo* para ver las categorías *Unitaria* e *Integracion*.

**Línea de comandos:**

```powershell
dotnet test
dotnet test --filter TestCategory=Unitaria
dotnet test --filter TestCategory=Integracion
```

### 8.1 Evidencia de pruebas automatizadas

Resultado de la ejecución (28/11/2026):

```
Correctas! - Con error: 0, Superado: 121, Omitido: 0, Total: 121 - TallerMecanico.Pruebas.dll (net10.0)
```

Capturas del **explorador de pruebas** (panel *Testing* de Visual Studio Code con la extensión
C# Dev Kit) después de *Run Tests*. En el panel inferior *Test Results* se ve el resumen
**Total 121 · Passed 121 · Failed 0**. El árbol muestra 119 nodos porque algunas pruebas con
`[DataRow]` se agrupan bajo un mismo nodo.

**Pruebas unitarias** (espacio de nombres `TallerMecanico.Pruebas.Unitarias`):

![Explorador de pruebas - unitarias](capturas/test_explorer_unitarias.png)

**Pruebas de integración** (espacio de nombres `TallerMecanico.Pruebas.Integracion`, contra SQL Server y archivos):

![Explorador de pruebas - integración](capturas/test_explorer_integracion.png)

> En Visual Studio se obtiene la misma vista con **Prueba → Explorador de pruebas → Ejecutar todas**.

---

## 9. Control de versiones

- Repositorio: <https://github.com/roman401606/Proyecto-final-c-RJI>
- Una rama por integrante y funcionalidad (`feature/roman-dominio-datos`, `feature/isaac-servicios-pruebas`, `feature/josue-interfaz-documentacion`) integradas a `main` con *merge* `--no-ff`.
- Commits descriptivos con prefijos (`feat`, `test`, `docs`, `chore`).
- `.gitignore` para .NET (excluye `bin/`, `obj/`, `.vs/`, resultados de pruebas y el paquete del instalador).

## 10. Solución de problemas

| Síntoma | Causa probable | Solución |
|---|---|---|
| "No se pudo conectar con SQL Server" al abrir | LocalDB detenido o cadena incorrecta | `sqllocaldb start MSSQLLocalDB` o corregir la cadena en Configuración |
| "La base de datos del sistema no existe" | Primera ejecución | Aceptar para crearla, o ejecutar el script / restaurar el `.bak` |
| "El archivo appsettings.json está dañado" | JSON editado a mano con error de sintaxis | Aceptar para restaurar los valores por defecto |
| Pruebas de integración *no concluyentes* | No hay SQL Server disponible | Iniciar LocalDB o definir `TALLER_PRUEBAS_CONEXION` |
| No abre la aplicación | Falta .NET 10 Desktop Runtime | Instalarlo desde dotnet.microsoft.com |
