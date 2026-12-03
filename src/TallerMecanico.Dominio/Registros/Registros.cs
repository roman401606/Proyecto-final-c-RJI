using TallerMecanico.Dominio.Enumeraciones;

namespace TallerMecanico.Dominio.Registros;

/// <summary>
/// Intervalo de tiempo semiabierto [Inicio, Fin). Dos intervalos que solo se tocan en el
/// borde (uno termina a las 10:00 y otro empieza a las 10:00) NO se traslapan.
/// </summary>
/// <param name="Inicio">Inicio del intervalo (incluido).</param>
/// <param name="Fin">Fin del intervalo (excluido).</param>
public readonly record struct IntervaloTiempo(DateTime Inicio, DateTime Fin)
{
    /// <summary>Indica si el intervalo es válido (el fin es posterior al inicio).</summary>
    public bool EsValido => Fin > Inicio;

    /// <summary>Duración del intervalo.</summary>
    public TimeSpan Duracion => Fin - Inicio;

    /// <summary>
    /// Determina si este intervalo se traslapa con otro.
    /// Regla: A y B se traslapan si A.Inicio &lt; B.Fin y B.Inicio &lt; A.Fin.
    /// </summary>
    /// <param name="otro">Intervalo a comparar.</param>
    /// <returns><c>true</c> si comparten al menos un instante.</returns>
    public bool SeTraslapaCon(IntervaloTiempo otro) => Inicio < otro.Fin && otro.Inicio < Fin;
}

/// <summary>
/// Cita existente en la agenda de un técnico (proyección ligera de una orden).
/// </summary>
/// <param name="OrdenId">Id de la orden.</param>
/// <param name="TecnicoId">Id del técnico.</param>
/// <param name="Intervalo">Horario ocupado.</param>
/// <param name="Estatus">Estatus de la orden.</param>
/// <param name="ClienteNombre">Nombre del cliente (para mostrar el conflicto).</param>
public sealed record CitaAgendada(int OrdenId, int TecnicoId, IntervaloTiempo Intervalo, EstatusOrden Estatus, string ClienteNombre);

/// <summary>
/// Resultado del motor de cálculo de costos.
/// </summary>
/// <param name="Subtotal">Suma de importes.</param>
/// <param name="Descuento">Descuentos totales.</param>
/// <param name="Recargo">Recargos totales.</param>
/// <param name="Impuesto">Impuesto.</param>
/// <param name="Total">Total a pagar.</param>
/// <param name="ReglasAplicadas">Claves de traducción de las reglas que se aplicaron (para mostrarlas al usuario).</param>
public sealed record ResultadoCalculo(
    decimal Subtotal,
    decimal Descuento,
    decimal Recargo,
    decimal Impuesto,
    decimal Total,
    IReadOnlyList<ReglaAplicada> ReglasAplicadas)
{
    /// <summary>Base gravable sobre la que se calcula el impuesto.</summary>
    public decimal BaseGravable => Subtotal - Descuento + Recargo;
}

/// <summary>
/// Regla de precio aplicada por el motor de cálculo.
/// </summary>
/// <param name="Clave">Clave de traducción de la regla (ej. "Regla.Membresia").</param>
/// <param name="Monto">Monto de la regla (negativo si es descuento).</param>
public sealed record ReglaAplicada(string Clave, decimal Monto);

/// <summary>
/// Error detectado al importar un archivo CSV (bitácora de auditoría).
/// </summary>
/// <param name="NumeroLinea">Número de línea en el archivo (comenzando en 1).</param>
/// <param name="Clave">Clave de traducción que describe el problema (ej. "Csv.PrecioInvalido").</param>
/// <param name="Detalle">Dato adicional que se inserta en el mensaje traducido (valor inválido, línea original, etc.).</param>
/// <param name="Contenido">Contenido original de la línea.</param>
/// <param name="EsAdvertencia">Si es <c>true</c> la fila no se descartó (ej. duplicado sustituido).</param>
public sealed record ErrorImportacion(int NumeroLinea, string Clave, string Detalle, string Contenido, bool EsAdvertencia = false);

/// <summary>
/// Fila válida y sanitizada del CSV, junto con la acción decidida por la reconciliación.
/// </summary>
/// <param name="NumeroLinea">Línea de origen en el archivo.</param>
/// <param name="Codigo">Código único.</param>
/// <param name="Descripcion">Descripción.</param>
/// <param name="Tipo">Tipo de elemento.</param>
/// <param name="Precio">Precio leído del archivo.</param>
/// <param name="Existencia">Existencia leída del archivo.</param>
/// <param name="Accion">Acción que se ejecutará en la base de datos.</param>
/// <param name="PrecioAnterior">Precio actual en la base de datos (si existe).</param>
public sealed record FilaImportacion(
    int NumeroLinea,
    string Codigo,
    string Descripcion,
    TipoItem Tipo,
    decimal Precio,
    int Existencia,
    AccionImportacion Accion,
    decimal? PrecioAnterior);

/// <summary>
/// Resultado del análisis (auditoría) de un CSV antes de sincronizarlo.
/// </summary>
/// <param name="Filas">Filas válidas con su acción.</param>
/// <param name="Errores">Bitácora de errores y advertencias por línea.</param>
/// <param name="LineasLeidas">Total de líneas de datos leídas (sin encabezado ni vacías).</param>
public sealed record ResultadoAnalisisCsv(
    IReadOnlyList<FilaImportacion> Filas,
    IReadOnlyList<ErrorImportacion> Errores,
    int LineasLeidas)
{
    /// <summary>Número de filas que se insertarán.</summary>
    public int PorInsertar => Filas.Count(f => f.Accion == AccionImportacion.Insertar);

    /// <summary>Número de filas que actualizarán su precio.</summary>
    public int PorActualizar => Filas.Count(f => f.Accion == AccionImportacion.ActualizarPrecio);

    /// <summary>Número de filas sin cambios.</summary>
    public int SinCambios => Filas.Count(f => f.Accion == AccionImportacion.SinCambios);

    /// <summary>Número de filas descartadas por error (no cuenta advertencias).</summary>
    public int Descartadas => Errores.Count(e => !e.EsAdvertencia);
}

/// <summary>
/// Resultado de sincronizar la importación con SQL Server.
/// </summary>
/// <param name="Insertados">Registros nuevos.</param>
/// <param name="Actualizados">Registros cuyo precio cambió.</param>
public sealed record ResultadoSincronizacion(int Insertados, int Actualizados);

/// <summary>
/// Renglón del corte de caja agrupado por tipo de servicio.
/// </summary>
/// <param name="TipoServicio">Tipo de servicio.</param>
/// <param name="NumeroOrdenes">Órdenes finalizadas.</param>
/// <param name="Subtotal">Suma de subtotales.</param>
/// <param name="Descuento">Suma de descuentos.</param>
/// <param name="Recargo">Suma de recargos.</param>
/// <param name="Impuesto">Suma de impuestos.</param>
/// <param name="Total">Suma de totales.</param>
public sealed record RenglonCorteCaja(
    TipoServicio TipoServicio,
    int NumeroOrdenes,
    decimal Subtotal,
    decimal Descuento,
    decimal Recargo,
    decimal Impuesto,
    decimal Total);
