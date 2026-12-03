namespace TallerMecanico.Dominio.Enumeraciones;

/// <summary>
/// Estados posibles de una orden de servicio dentro de su ciclo de vida.
/// </summary>
public enum EstatusOrden
{
    /// <summary>La orden fue agendada pero aún no se trabaja en ella.</summary>
    Pendiente = 0,

    /// <summary>El técnico ya está trabajando en el vehículo.</summary>
    EnProceso = 1,

    /// <summary>El trabajo terminó y la orden se cobró (orden cerrada).</summary>
    Finalizada = 2,

    /// <summary>La orden se canceló y no genera cobro.</summary>
    Cancelada = 3
}

/// <summary>
/// Tipos de servicio que determinan la regla de cálculo de costo (motor polimórfico).
/// </summary>
public enum TipoServicio
{
    /// <summary>Servicio normal con tarifas estándar.</summary>
    Estandar = 0,

    /// <summary>Servicio urgente / express con recargo sobre la mano de obra.</summary>
    Urgente = 1,

    /// <summary>Servicio cubierto por garantía: la mano de obra no se cobra.</summary>
    Garantia = 2
}

/// <summary>
/// Clasificación de los elementos del catálogo.
/// </summary>
public enum TipoItem
{
    /// <summary>Mano de obra o servicio (no maneja inventario físico).</summary>
    Servicio = 0,

    /// <summary>Refacción o insumo físico con existencia en almacén.</summary>
    Refaccion = 1
}

/// <summary>
/// Acción que decide el algoritmo de reconciliación CSV ↔ SQL Server para cada fila importada.
/// </summary>
public enum AccionImportacion
{
    /// <summary>El código no existe en la base de datos: se insertará.</summary>
    Insertar = 0,

    /// <summary>El código existe y el precio es diferente: se actualizará el precio.</summary>
    ActualizarPrecio = 1,

    /// <summary>El código existe con el mismo precio: no se hace nada.</summary>
    SinCambios = 2
}
