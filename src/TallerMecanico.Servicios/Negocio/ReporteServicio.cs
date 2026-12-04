using TallerMecanico.Dominio.Entidades;
using TallerMecanico.Dominio.Excepciones;
using TallerMecanico.Dominio.Interfaces;
using TallerMecanico.Dominio.Registros;
using TallerMecanico.Servicios.Csv;

namespace TallerMecanico.Servicios.Negocio;

/// <summary>
/// Consultas de reportes (órdenes cerradas y corte de caja) y su exportación a CSV.
/// </summary>
public class ReporteServicio
{
    private readonly IOrdenRepositorio _ordenRepositorio;

    /// <summary>
    /// Crea el servicio.
    /// </summary>
    /// <param name="ordenRepositorio">Repositorio de órdenes.</param>
    public ReporteServicio(IOrdenRepositorio ordenRepositorio) => _ordenRepositorio = ordenRepositorio;

    /// <summary>
    /// Órdenes finalizadas en el rango de fechas.
    /// </summary>
    /// <param name="desde">Fecha inicial.</param>
    /// <param name="hasta">Fecha final.</param>
    /// <returns>Órdenes cerradas.</returns>
    /// <exception cref="ReglaNegocioException">Si el rango es inválido.</exception>
    public List<OrdenServicio> ObtenerOrdenesCerradas(DateTime desde, DateTime hasta)
    {
        if (hasta.Date < desde.Date)
        {
            throw new ReglaNegocioException("Error.RangoFechasInvalido");
        }

        return _ordenRepositorio.ObtenerCerradas(desde, hasta);
    }

    /// <summary>Corte de caja de un día.</summary>
    /// <param name="fecha">Día.</param>
    /// <returns>Renglones por tipo de servicio.</returns>
    public List<RenglonCorteCaja> ObtenerCorteCaja(DateTime fecha) => _ordenRepositorio.ObtenerCorteCaja(fecha);

    /// <summary>Exporta las órdenes cerradas a CSV.</summary>
    /// <param name="ordenes">Órdenes.</param>
    /// <param name="ruta">Archivo destino.</param>
    /// <param name="traducir">Función de traducción.</param>
    /// <returns>Número de órdenes exportadas.</returns>
    /// <exception cref="ReglaNegocioException">Si no hay datos.</exception>
    public int ExportarOrdenesCerradas(IReadOnlyCollection<OrdenServicio> ordenes, string ruta, Func<string, string> traducir)
    {
        if (ordenes.Count == 0)
        {
            throw new ReglaNegocioException("Error.SinDatosExportar");
        }

        return ExportadorCsv.ExportarOrdenesCerradas(ordenes, ruta, traducir);
    }

    /// <summary>Exporta el corte de caja a CSV.</summary>
    /// <param name="renglones">Renglones del corte.</param>
    /// <param name="fecha">Fecha del corte.</param>
    /// <param name="nombreNegocio">Nombre comercial.</param>
    /// <param name="ruta">Archivo destino.</param>
    /// <param name="traducir">Función de traducción.</param>
    /// <exception cref="ReglaNegocioException">Si no hay datos.</exception>
    public void ExportarCorteCaja(IReadOnlyCollection<RenglonCorteCaja> renglones, DateTime fecha, string nombreNegocio, string ruta,
        Func<string, string> traducir)
    {
        if (renglones.Count == 0)
        {
            throw new ReglaNegocioException("Error.SinDatosExportar");
        }

        ExportadorCsv.ExportarCorteCaja(renglones, fecha, nombreNegocio, ruta, traducir);
    }
}
