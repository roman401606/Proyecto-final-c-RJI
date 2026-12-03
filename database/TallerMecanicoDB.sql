/* =====================================================================
   Sistema de Gestión para Taller Mecánico - Equipo RJI
   Script de creación de base de datos, tablas, llaves foráneas,
   índices y datos de prueba para Microsoft SQL Server.

   ADVERTENCIA: el script RECREA las tablas (borra los datos existentes).
   Ejecutar en SSMS / Azure Data Studio / sqlcmd:
       sqlcmd -S "(localdb)\MSSQLLocalDB" -i TallerMecanicoDB.sql
   ===================================================================== */

IF DB_ID(N'TallerMecanicoDB') IS NULL
    CREATE DATABASE TallerMecanicoDB;
GO

USE TallerMecanicoDB;
GO

/* ---------- Borrado en orden inverso de dependencias ---------- */
IF OBJECT_ID(N'dbo.DetalleOrden', N'U') IS NOT NULL DROP TABLE dbo.DetalleOrden;
IF OBJECT_ID(N'dbo.OrdenesServicio', N'U') IS NOT NULL DROP TABLE dbo.OrdenesServicio;
IF OBJECT_ID(N'dbo.BitacoraImportacion', N'U') IS NOT NULL DROP TABLE dbo.BitacoraImportacion;
IF OBJECT_ID(N'dbo.CatalogoItems', N'U') IS NOT NULL DROP TABLE dbo.CatalogoItems;
IF OBJECT_ID(N'dbo.Vehiculos', N'U') IS NOT NULL DROP TABLE dbo.Vehiculos;
IF OBJECT_ID(N'dbo.Tecnicos', N'U') IS NOT NULL DROP TABLE dbo.Tecnicos;
IF OBJECT_ID(N'dbo.Clientes', N'U') IS NOT NULL DROP TABLE dbo.Clientes;
GO

/* ---------- Clientes (propietarios) ---------- */
CREATE TABLE dbo.Clientes
(
    Id             INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Clientes PRIMARY KEY,
    Nombre         NVARCHAR(100)     NOT NULL,
    Telefono       NVARCHAR(20)      NOT NULL,
    Email          NVARCHAR(120)     NULL,
    EsMiembro      BIT               NOT NULL CONSTRAINT DF_Clientes_EsMiembro DEFAULT (0),
    Activo         BIT               NOT NULL CONSTRAINT DF_Clientes_Activo DEFAULT (1),
    FechaRegistro  DATETIME2(0)      NOT NULL CONSTRAINT DF_Clientes_FechaRegistro DEFAULT (SYSDATETIME())
);
GO

/* ---------- Vehículos (sujetos de atención) ---------- */
CREATE TABLE dbo.Vehiculos
(
    Id         INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Vehiculos PRIMARY KEY,
    ClienteId  INT               NOT NULL CONSTRAINT FK_Vehiculos_Clientes REFERENCES dbo.Clientes(Id),
    Placa      NVARCHAR(15)      NOT NULL CONSTRAINT UQ_Vehiculos_Placa UNIQUE,
    Marca      NVARCHAR(50)      NOT NULL,
    Modelo     NVARCHAR(50)      NOT NULL,
    Anio       INT               NOT NULL CONSTRAINT CK_Vehiculos_Anio CHECK (Anio BETWEEN 1950 AND 2100),
    Color      NVARCHAR(30)      NULL,
    Activo     BIT               NOT NULL CONSTRAINT DF_Vehiculos_Activo DEFAULT (1)
);
GO

/* ---------- Técnicos ---------- */
CREATE TABLE dbo.Tecnicos
(
    Id            INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Tecnicos PRIMARY KEY,
    Nombre        NVARCHAR(100)     NOT NULL,
    Especialidad  NVARCHAR(80)      NOT NULL,
    Activo        BIT               NOT NULL CONSTRAINT DF_Tecnicos_Activo DEFAULT (1)
);
GO

/* ---------- Catálogo de servicios y refacciones ---------- */
/* Tipo: 0 = Servicio (mano de obra), 1 = Refacción */
CREATE TABLE dbo.CatalogoItems
(
    Id                  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CatalogoItems PRIMARY KEY,
    Codigo              NVARCHAR(20)      NOT NULL CONSTRAINT UQ_CatalogoItems_Codigo UNIQUE,
    Descripcion         NVARCHAR(150)     NOT NULL,
    Tipo                TINYINT           NOT NULL CONSTRAINT CK_CatalogoItems_Tipo CHECK (Tipo IN (0, 1)),
    Precio              DECIMAL(12,2)     NOT NULL CONSTRAINT CK_CatalogoItems_Precio CHECK (Precio >= 0),
    Existencia          INT               NOT NULL CONSTRAINT DF_CatalogoItems_Existencia DEFAULT (0),
    Activo              BIT               NOT NULL CONSTRAINT DF_CatalogoItems_Activo DEFAULT (1),
    FechaActualizacion  DATETIME2(0)      NOT NULL CONSTRAINT DF_CatalogoItems_Fecha DEFAULT (SYSDATETIME())
);
GO

/* ---------- Órdenes de servicio ---------- */
/* TipoServicio: 0 = Estándar, 1 = Urgente, 2 = Garantía
   Estatus:      0 = Pendiente, 1 = En proceso, 2 = Finalizada, 3 = Cancelada */
CREATE TABLE dbo.OrdenesServicio
(
    Id             INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_OrdenesServicio PRIMARY KEY,
    ClienteId      INT               NOT NULL CONSTRAINT FK_Ordenes_Clientes  REFERENCES dbo.Clientes(Id),
    VehiculoId     INT               NOT NULL CONSTRAINT FK_Ordenes_Vehiculos REFERENCES dbo.Vehiculos(Id),
    TecnicoId      INT               NOT NULL CONSTRAINT FK_Ordenes_Tecnicos  REFERENCES dbo.Tecnicos(Id),
    FechaInicio    DATETIME2(0)      NOT NULL,
    FechaFin       DATETIME2(0)      NOT NULL,
    Diagnostico    NVARCHAR(500)     NOT NULL,
    TipoServicio   TINYINT           NOT NULL CONSTRAINT CK_Ordenes_Tipo CHECK (TipoServicio IN (0, 1, 2)),
    Estatus        TINYINT           NOT NULL CONSTRAINT CK_Ordenes_Estatus CHECK (Estatus IN (0, 1, 2, 3)),
    Subtotal       DECIMAL(12,2)     NOT NULL,
    Descuento      DECIMAL(12,2)     NOT NULL,
    Recargo        DECIMAL(12,2)     NOT NULL,
    Impuesto       DECIMAL(12,2)     NOT NULL,
    Total          DECIMAL(12,2)     NOT NULL,
    FechaCreacion  DATETIME2(0)      NOT NULL CONSTRAINT DF_Ordenes_FechaCreacion DEFAULT (SYSDATETIME()),
    FechaCierre    DATETIME2(0)      NULL,
    CONSTRAINT CK_Ordenes_Horario CHECK (FechaFin > FechaInicio)
);
GO

/* Índice para acelerar la validación de no-solapamiento de agenda */
CREATE INDEX IX_Ordenes_Tecnico_Fecha ON dbo.OrdenesServicio (TecnicoId, FechaInicio) INCLUDE (FechaFin, Estatus);
CREATE INDEX IX_Ordenes_Estatus ON dbo.OrdenesServicio (Estatus);
GO

/* ---------- Detalle de órdenes ---------- */
CREATE TABLE dbo.DetalleOrden
(
    Id              INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_DetalleOrden PRIMARY KEY,
    OrdenId         INT               NOT NULL CONSTRAINT FK_Detalle_Ordenes REFERENCES dbo.OrdenesServicio(Id) ON DELETE CASCADE,
    ItemCatalogoId  INT               NOT NULL CONSTRAINT FK_Detalle_Catalogo REFERENCES dbo.CatalogoItems(Id),
    Cantidad        INT               NOT NULL CONSTRAINT CK_Detalle_Cantidad CHECK (Cantidad > 0),
    PrecioUnitario  DECIMAL(12,2)     NOT NULL CONSTRAINT CK_Detalle_Precio CHECK (PrecioUnitario >= 0)
);
GO

/* ---------- Bitácora de importaciones CSV (auditoría) ---------- */
CREATE TABLE dbo.BitacoraImportacion
(
    Id            INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_BitacoraImportacion PRIMARY KEY,
    Fecha         DATETIME2(0)      NOT NULL CONSTRAINT DF_Bitacora_Fecha DEFAULT (SYSDATETIME()),
    Archivo       NVARCHAR(260)     NOT NULL,
    Insertados    INT               NOT NULL,
    Actualizados  INT               NOT NULL,
    Errores       INT               NOT NULL
);
GO

/* =====================================================================
   DATOS DE PRUEBA
   ===================================================================== */

INSERT INTO dbo.Tecnicos (Nombre, Especialidad) VALUES
 (N'Roberto Martínez', N'Motor y afinación'),
 (N'Sofía Castillo',   N'Frenos y suspensión'),
 (N'Miguel Ángel Ortiz', N'Transmisión y clutch');

INSERT INTO dbo.Clientes (Nombre, Telefono, Email, EsMiembro) VALUES
 (N'Juan Pérez López',     N'6621234567', N'juan.perez@correo.com',   1),
 (N'María González Ruiz',  N'6622345678', N'maria.gonzalez@correo.com', 0),
 (N'Carlos Ramírez Soto',  N'6623456789', N'carlos.ramirez@correo.com', 1),
 (N'Ana Torres Medina',    N'6624567890', N'ana.torres@correo.com',   0),
 (N'Luis Hernández Vega',  N'6625678901', NULL,                       0);

INSERT INTO dbo.Vehiculos (ClienteId, Placa, Marca, Modelo, Anio, Color) VALUES
 (1, N'ABC123A', N'Nissan',    N'Versa',   2019, N'Blanco'),
 (2, N'DEF456B', N'Toyota',    N'Corolla', 2020, N'Gris'),
 (3, N'GHI789C', N'Volkswagen', N'Jetta',  2018, N'Negro'),
 (4, N'JKL012D', N'Honda',     N'CR-V',    2021, N'Rojo'),
 (5, N'MNO345E', N'Chevrolet', N'Aveo',    2017, N'Azul'),
 (1, N'PQR678F', N'Ford',      N'Ranger',  2015, N'Plata');

INSERT INTO dbo.CatalogoItems (Codigo, Descripcion, Tipo, Precio, Existencia) VALUES
 (N'SRV-001', N'Cambio de aceite y filtro (mano de obra)', 0,  350.00,   0),
 (N'SRV-002', N'Afinación mayor',                          0, 1200.00,   0),
 (N'SRV-003', N'Alineación y balanceo',                    0,  600.00,   0),
 (N'SRV-004', N'Diagnóstico por computadora',              0,  450.00,   0),
 (N'SRV-005', N'Revisión y cambio de frenos',              0,  500.00,   0),
 (N'SRV-006', N'Cambio de clutch (mano de obra)',          0, 2500.00,   0),
 (N'REF-001', N'Aceite sintético 5W-30 (litro)',           1,  180.00, 100),
 (N'REF-002', N'Filtro de aceite',                         1,  150.00,  40),
 (N'REF-003', N'Bujía de iridio',                          1,  220.00,  60),
 (N'REF-004', N'Balatas delanteras (juego)',               1,  850.00,  20),
 (N'REF-005', N'Filtro de aire',                           1,  260.00,  30),
 (N'REF-006', N'Anticongelante (galón)',                   1,  320.00,  25),
 (N'REF-007', N'Kit de clutch',                            1, 4200.00,   5);
GO

/* Órdenes con fechas relativas al día en que se ejecuta el script.
   Los importes fueron calculados con las reglas por defecto de appsettings.json
   (IVA 16 %, membresía 10 %, volumen 5/10/15 %, urgente 25 %, fuera de horario 15 %). */
DECLARE @hoy DATETIME2(0) = CAST(CAST(SYSDATETIME() AS DATE) AS DATETIME2(0));
DECLARE @ayer DATETIME2(0) = DATEADD(DAY, -1, @hoy);
DECLARE @manana DATETIME2(0) = DATEADD(DAY, 1, @hoy);

INSERT INTO dbo.OrdenesServicio
 (ClienteId, VehiculoId, TecnicoId, FechaInicio, FechaFin, Diagnostico, TipoServicio, Estatus,
  Subtotal, Descuento, Recargo, Impuesto, Total, FechaCierre)
VALUES
 -- 1: estándar, cliente miembro, 5 refacciones (descuento por volumen 5 %)
 (1, 1, 1, DATEADD(HOUR, 9, @hoy),  DATEADD(HOUR, 10, @hoy), N'Servicio de mantenimiento de 20,000 km', 0, 0,
  1220.00,  78.50,   0.00,  182.64, 1324.14, NULL),
 -- 2: urgente, recargo 25 % sobre mano de obra
 (2, 2, 2, DATEADD(HOUR, 10, @hoy), DATEADD(HOUR, 12, @hoy), N'Rechinido y baja respuesta al frenar', 1, 1,
  1350.00,   0.00, 125.00,  236.00, 1711.00, NULL),
 -- 3: estándar, cliente miembro, 5 refacciones
 (3, 3, 1, DATEADD(HOUR, 11, @hoy), DATEADD(HOUR, 13, @hoy), N'Falla de encendido en frío', 0, 1,
  2340.00, 177.00,   0.00,  346.08, 2509.08, NULL),
 -- 4: garantía, la mano de obra la cubre la garantía
 (4, 4, 3, DATEADD(HOUR, 15, @ayer), DATEADD(HOUR, 16, @ayer), N'Vibración en volante después de alineación previa', 2, 2,
   920.00, 600.00,   0.00,   51.20,  371.20, DATEADD(MINUTE, 970, @ayer)),
 -- 5: estándar finalizada ayer, 6 refacciones
 (5, 5, 2, DATEADD(HOUR, 9, @ayer), DATEADD(HOUR, 11, @ayer), N'Testigo de motor encendido', 0, 2,
  1850.00,  52.50,   0.00,  287.60, 2085.10, DATEADD(MINUTE, 690, @ayer)),
 -- 6: estándar mañana, cliente miembro
 (1, 6, 3, DATEADD(HOUR, 8, @manana), DATEADD(HOUR, 12, @manana), N'El clutch patina en subidas', 0, 0,
  6700.00, 250.00,   0.00, 1032.00, 7482.00, NULL),
 -- 7: cancelada
 (2, 2, 1, DATEADD(HOUR, 14, @hoy), DATEADD(HOUR, 15, @hoy), N'Revisión general (cliente canceló)', 0, 3,
   450.00,   0.00,   0.00,   72.00,  522.00, DATEADD(HOUR, 8, @hoy)),
 -- 8: estándar fuera de horario (antes de abrir), finalizada hoy
 (4, 4, 2, DATEADD(HOUR, 7, @hoy), DATEADD(HOUR, 8, @hoy), N'Cambio de aceite a primera hora', 0, 2,
  1220.00,  43.50,  52.50,  196.64, 1425.64, DATEADD(MINUTE, 485, @hoy));

INSERT INTO dbo.DetalleOrden (OrdenId, ItemCatalogoId, Cantidad, PrecioUnitario) VALUES
 (1, 1, 1,  350.00), (1, 7, 4, 180.00), (1, 8, 1, 150.00),
 (2, 5, 1,  500.00), (2, 10, 1, 850.00),
 (3, 2, 1, 1200.00), (3, 9, 4, 220.00), (3, 11, 1, 260.00),
 (4, 3, 1,  600.00), (4, 12, 1, 320.00),
 (5, 4, 1,  450.00), (5, 1, 1, 350.00), (5, 7, 5, 180.00), (5, 8, 1, 150.00),
 (6, 6, 1, 2500.00), (6, 13, 1, 4200.00),
 (7, 4, 1,  450.00),
 (8, 1, 1,  350.00), (8, 7, 4, 180.00), (8, 8, 1, 150.00);
GO

PRINT N'Base de datos TallerMecanicoDB creada correctamente.';
GO
