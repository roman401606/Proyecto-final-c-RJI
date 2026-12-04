using System.Globalization;
using System.Text;
using TallerMecanico.Dominio.Entidades;
using TallerMecanico.Dominio.Registros;

namespace TallerMecanico.Servicios.Csv;

/// <summary>
/// Exporta reportes a CSV (UTF-8 con BOM para que Excel muestre bien los acentos).
/// Los números se escriben con cultura invariable (punto decimal).
/// </summary>
public static class ExportadorCsv
{
    private static readonly CultureInfo Invariable = CultureInfo.InvariantCulture;

    /// <summary>
    /// Exporta las órdenes de servicio cerradas.
    /// </summary>
    /// <param name="ordenes">Órdenes a exportar.</param>
    /// <param name="rutaArchivo">Ruta destino.</param>
    /// <param name="traducir">Función de traducción para los encabezados y textos.</param>
    /// <returns>Número de órdenes exportadas.</returns>
    public static int ExportarOrdenesCerradas(IEnumerable<OrdenServicio> ordenes, string rutaArchivo, Func<string, string> traducir)
    {
        var total = 0;
        using var escritor = CrearEscritor(rutaArchivo);
        escritor.WriteLine(CsvUtilidades.UnirLinea(new[]
        {
            traducir("Csv.Col.Folio"), traducir("Csv.Col.FechaCierre"), traducir("Csv.Col.Cliente"),
            traducir("Csv.Col.Vehiculo"), traducir("Csv.Col.Tecnico"), traducir("Csv.Col.Tipo"),
            traducir("Csv.Col.Subtotal"), traducir("Csv.Col.Descuento"), traducir("Csv.Col.Recargo"),
            traducir("Csv.Col.Impuesto"), traducir("Csv.Col.Total")
        }));

        foreach (var orden in ordenes)
        {
            escritor.WriteLine(CsvUtilidades.UnirLinea(new[]
            {
                orden.Id.ToString(Invariable),
                orden.FechaCierre?.ToString("yyyy-MM-dd HH:mm", Invariable) ?? string.Empty,
                orden.ClienteNombre,
                orden.VehiculoDescripcion,
                orden.TecnicoNombre,
                traducir($"Tipo.{orden.TipoServicio}"),
                orden.Subtotal.ToString("0.00", Invariable),
                orden.Descuento.ToString("0.00", Invariable),
                orden.Recargo.ToString("0.00", Invariable),
                orden.Impuesto.ToString("0.00", Invariable),
                orden.Total.ToString("0.00", Invariable)
            }));
            total++;
        }

        return total;
    }

    /// <summary>
    /// Exporta el corte de caja del día agrupado por tipo de servicio, con un renglón de total.
    /// </summary>
    /// <param name="renglones">Renglones del corte.</param>
    /// <param name="fecha">Fecha del corte.</param>
    /// <param name="nombreNegocio">Nombre comercial.</param>
    /// <param name="rutaArchivo">Ruta destino.</param>
    /// <param name="traducir">Función de traducción.</param>
    public static void ExportarCorteCaja(IReadOnlyCollection<RenglonCorteCaja> renglones, DateTime fecha, string nombreNegocio,
        string rutaArchivo, Func<string, string> traducir)
    {
        using var escritor = CrearEscritor(rutaArchivo);
        escritor.WriteLine(CsvUtilidades.UnirLinea(new[] { nombreNegocio, traducir("Csv.CorteCaja"), fecha.ToString("yyyy-MM-dd", Invariable) }));
        escritor.WriteLine(CsvUtilidades.UnirLinea(new[]
        {
            traducir("Csv.Col.Tipo"), traducir("Csv.Col.Ordenes"), traducir("Csv.Col.Subtotal"),
            traducir("Csv.Col.Descuento"), traducir("Csv.Col.Recargo"), traducir("Csv.Col.Impuesto"), traducir("Csv.Col.Total")
        }));

        foreach (var r in renglones)
        {
            escritor.WriteLine(CsvUtilidades.UnirLinea(new[]
            {
                traducir($"Tipo.{r.TipoServicio}"), r.NumeroOrdenes.ToString(Invariable),
                r.Subtotal.ToString("0.00", Invariable), r.Descuento.ToString("0.00", Invariable),
                r.Recargo.ToString("0.00", Invariable), r.Impuesto.ToString("0.00", Invariable),
                r.Total.ToString("0.00", Invariable)
            }));
        }

        escritor.WriteLine(CsvUtilidades.UnirLinea(new[]
        {
            traducir("Csv.TotalGeneral"),
            renglones.Sum(r => r.NumeroOrdenes).ToString(Invariable),
            renglones.Sum(r => r.Subtotal).ToString("0.00", Invariable),
            renglones.Sum(r => r.Descuento).ToString("0.00", Invariable),
            renglones.Sum(r => r.Recargo).ToString("0.00", Invariable),
            renglones.Sum(r => r.Impuesto).ToString("0.00", Invariable),
            renglones.Sum(r => r.Total).ToString("0.00", Invariable)
        }));
    }

    /// <summary>
    /// Exporta la bitácora de errores de una importación.
    /// </summary>
    /// <param name="errores">Errores y advertencias.</param>
    /// <param name="rutaArchivo">Ruta destino.</param>
    /// <param name="traducir">Función que recibe (clave, detalle) y devuelve el mensaje.</param>
    /// <param name="traducirClave">Función de traducción simple para los encabezados.</param>
    public static void ExportarBitacora(IEnumerable<ErrorImportacion> errores, string rutaArchivo,
        Func<string, string, string> traducir, Func<string, string> traducirClave)
    {
        using var escritor = CrearEscritor(rutaArchivo);
        escritor.WriteLine(CsvUtilidades.UnirLinea(new[]
        {
            traducirClave("Csv.Col.Linea"), traducirClave("Csv.Col.Nivel"), traducirClave("Csv.Col.Mensaje"), traducirClave("Csv.Col.Contenido")
        }));
        foreach (var error in errores)
        {
            escritor.WriteLine(CsvUtilidades.UnirLinea(new[]
            {
                error.NumeroLinea.ToString(Invariable),
                traducirClave(error.EsAdvertencia ? "Csv.Advertencia" : "Csv.Error"),
                traducir(error.Clave, error.Detalle),
                error.Contenido
            }));
        }
    }

    /// <summary>Crea un escritor UTF-8 con BOM. El llamador lo envuelve en using.</summary>
    /// <param name="rutaArchivo">Ruta destino.</param>
    /// <returns>Escritor.</returns>
    private static StreamWriter CrearEscritor(string rutaArchivo) => new(rutaArchivo, false, new UTF8Encoding(true));
}
