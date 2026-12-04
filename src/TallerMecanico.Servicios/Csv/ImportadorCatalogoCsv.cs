using System.Globalization;
using System.Text;
using TallerMecanico.Dominio.Enumeraciones;
using TallerMecanico.Dominio.Excepciones;
using TallerMecanico.Dominio.Interfaces;
using TallerMecanico.Dominio.Registros;

namespace TallerMecanico.Servicios.Csv;

/// <summary>
/// Algoritmo de auditoría, sanitización y reconciliación CSV ↔ SQL Server para el catálogo.
/// Formato esperado (con o sin encabezado): Codigo,Descripcion,Tipo,Precio[,Existencia]
/// </summary>
public class ImportadorCatalogoCsv
{
    /// <summary>Longitud máxima del código (igual que la columna en SQL Server).</summary>
    public const int LongitudMaximaCodigo = 20;

    /// <summary>Longitud máxima de la descripción.</summary>
    public const int LongitudMaximaDescripcion = 150;

    private readonly ICatalogoRepositorio _catalogoRepositorio;

    /// <summary>
    /// Crea el importador.
    /// </summary>
    /// <param name="catalogoRepositorio">Repositorio del catálogo.</param>
    public ImportadorCatalogoCsv(ICatalogoRepositorio catalogoRepositorio)
    {
        _catalogoRepositorio = catalogoRepositorio;
    }

    /// <summary>
    /// Lee el archivo línea por línea (con <c>using</c>) y lo audita contra los precios actuales
    /// de la base de datos. No modifica la base: solo genera la vista previa.
    /// </summary>
    /// <param name="rutaArchivo">Ruta del archivo CSV.</param>
    /// <returns>Resultado del análisis.</returns>
    /// <exception cref="ReglaNegocioException">Si el archivo no existe.</exception>
    public ResultadoAnalisisCsv AnalizarArchivo(string rutaArchivo)
    {
        if (!File.Exists(rutaArchivo))
        {
            throw new ReglaNegocioException("Error.ArchivoNoEncontrado", rutaArchivo);
        }

        var lineas = new List<string>();
        using (var lector = new StreamReader(rutaArchivo, Encoding.UTF8, detectEncodingFromByteOrderMarks: true))
        {
            string? linea;
            while ((linea = lector.ReadLine()) is not null)
            {
                lineas.Add(linea);
            }
        }

        return AnalizarLineas(lineas, _catalogoRepositorio.ObtenerPreciosPorCodigo());
    }

    /// <summary>
    /// Sincroniza con SQL Server (en una transacción) las filas analizadas.
    /// </summary>
    /// <param name="analisis">Resultado del análisis.</param>
    /// <param name="nombreArchivo">Nombre del archivo (para la bitácora).</param>
    /// <returns>Conteo de insertados y actualizados.</returns>
    /// <exception cref="ReglaNegocioException">Si no hay nada que sincronizar.</exception>
    public ResultadoSincronizacion Sincronizar(ResultadoAnalisisCsv analisis, string nombreArchivo)
    {
        var pendientes = analisis.Filas.Where(f => f.Accion != AccionImportacion.SinCambios).ToList();
        if (pendientes.Count == 0)
        {
            throw new ReglaNegocioException("Error.NadaQueSincronizar");
        }

        return _catalogoRepositorio.SincronizarImportacion(pendientes, Path.GetFileName(nombreArchivo), analisis.Descartadas);
    }

    /// <summary>
    /// Núcleo del algoritmo (función pura, fácil de probar):
    /// <list type="number">
    /// <item>Recorre cada línea; ignora vacías y detecta el encabezado y el separador (, o ;).</item>
    /// <item>Divide los campos respetando comillas y sanitiza cada uno.</item>
    /// <item>Valida tipos de datos; si una fila es corrupta la registra en la bitácora con su
    /// número de línea y CONTINÚA con la siguiente.</item>
    /// <item>Detecta códigos duplicados dentro del archivo con un diccionario en memoria
    /// (O(1) por búsqueda): la última aparición sustituye a la anterior y se genera una advertencia.</item>
    /// <item>Compara contra el diccionario de precios de la base para decidir Insertar,
    /// ActualizarPrecio o SinCambios.</item>
    /// </list>
    /// </summary>
    /// <param name="lineas">Líneas del archivo.</param>
    /// <param name="preciosExistentes">Diccionario código → precio actual en SQL Server.</param>
    /// <returns>Resultado del análisis.</returns>
    public static ResultadoAnalisisCsv AnalizarLineas(IEnumerable<string> lineas, IReadOnlyDictionary<string, decimal> preciosExistentes)
    {
        var errores = new List<ErrorImportacion>();
        var filasPorCodigo = new Dictionary<string, FilaImportacion>(StringComparer.OrdinalIgnoreCase);
        var ordenAparicion = new List<string>();
        var separador = ',';
        var numeroLinea = 0;
        var lineasDatos = 0;
        var primeraLineaConDatos = true;

        foreach (var lineaOriginal in lineas)
        {
            numeroLinea++;
            var linea = lineaOriginal.Replace("﻿", string.Empty); // BOM
            if (string.IsNullOrWhiteSpace(linea))
            {
                continue;
            }

            if (primeraLineaConDatos)
            {
                primeraLineaConDatos = false;
                separador = linea.Contains(';') && !linea.Contains(',') ? ';' : ',';
                if (EsEncabezado(linea))
                {
                    continue;
                }
            }

            lineasDatos++;

            List<string> campos;
            try
            {
                campos = CsvUtilidades.DividirLinea(linea, separador);
            }
            catch (FormatException)
            {
                errores.Add(new ErrorImportacion(numeroLinea, "Csv.ComillasSinCerrar", string.Empty, linea));
                continue;
            }

            if (campos.Count is < 4 or > 5)
            {
                errores.Add(new ErrorImportacion(numeroLinea, "Csv.NumeroColumnas", campos.Count.ToString(CultureInfo.InvariantCulture), linea));
                continue;
            }

            if (!IntentarCrearFila(numeroLinea, campos, linea, errores, out var fila))
            {
                continue; // fila corrupta: ya quedó en la bitácora, se sigue con la siguiente
            }

            // Detección de duplicados dentro del archivo usando el diccionario en memoria.
            if (filasPorCodigo.TryGetValue(fila.Codigo, out var anterior))
            {
                errores.Add(new ErrorImportacion(numeroLinea, "Csv.Duplicado",
                    anterior.NumeroLinea.ToString(CultureInfo.InvariantCulture), linea, EsAdvertencia: true));
            }
            else
            {
                ordenAparicion.Add(fila.Codigo);
            }

            filasPorCodigo[fila.Codigo] = fila;
        }

        // Reconciliación contra la base de datos.
        var filas = new List<FilaImportacion>(ordenAparicion.Count);
        foreach (var codigo in ordenAparicion)
        {
            var fila = filasPorCodigo[codigo];
            if (preciosExistentes.TryGetValue(codigo, out var precioActual))
            {
                var accion = precioActual == fila.Precio ? AccionImportacion.SinCambios : AccionImportacion.ActualizarPrecio;
                filas.Add(fila with { Accion = accion, PrecioAnterior = precioActual });
            }
            else
            {
                filas.Add(fila with { Accion = AccionImportacion.Insertar, PrecioAnterior = null });
            }
        }

        return new ResultadoAnalisisCsv(filas, errores.OrderBy(e => e.NumeroLinea).ToList(), lineasDatos);
    }

    /// <summary>
    /// Valida y convierte los campos de una línea. Registra el primer error encontrado.
    /// </summary>
    /// <param name="numeroLinea">Número de línea.</param>
    /// <param name="campos">Campos sin sanitizar.</param>
    /// <param name="linea">Línea original.</param>
    /// <param name="errores">Bitácora de errores.</param>
    /// <param name="fila">Fila resultante.</param>
    /// <returns><c>true</c> si la fila es válida.</returns>
    private static bool IntentarCrearFila(int numeroLinea, List<string> campos, string linea,
        List<ErrorImportacion> errores, out FilaImportacion fila)
    {
        fila = null!;
        var codigo = CsvUtilidades.SanitizarCodigo(campos[0]);
        var descripcion = CsvUtilidades.SanitizarTexto(campos[1]);
        var textoTipo = CsvUtilidades.SanitizarTexto(campos[2]);
        var textoPrecio = campos[3].Trim();
        var textoExistencia = campos.Count == 5 ? campos[4].Trim() : string.Empty;

        if (codigo.Length == 0)
        {
            errores.Add(new ErrorImportacion(numeroLinea, "Csv.CodigoVacio", campos[0], linea));
            return false;
        }

        if (codigo.Length > LongitudMaximaCodigo)
        {
            errores.Add(new ErrorImportacion(numeroLinea, "Csv.CodigoLargo", codigo, linea));
            return false;
        }

        if (descripcion.Length == 0)
        {
            errores.Add(new ErrorImportacion(numeroLinea, "Csv.DescripcionVacia", codigo, linea));
            return false;
        }

        if (descripcion.Length > LongitudMaximaDescripcion)
        {
            descripcion = descripcion[..LongitudMaximaDescripcion];
        }

        if (!IntentarConvertirTipo(textoTipo, out var tipo))
        {
            errores.Add(new ErrorImportacion(numeroLinea, "Csv.TipoInvalido", textoTipo, linea));
            return false;
        }

        if (!CsvUtilidades.IntentarConvertirDecimal(textoPrecio, out var precio))
        {
            errores.Add(new ErrorImportacion(numeroLinea, "Csv.PrecioInvalido", textoPrecio, linea));
            return false;
        }

        if (precio < 0 || precio > 9_999_999_999m)
        {
            errores.Add(new ErrorImportacion(numeroLinea, "Csv.PrecioFueraRango", textoPrecio, linea));
            return false;
        }

        var existencia = 0;
        if (textoExistencia.Length > 0
            && (!int.TryParse(textoExistencia, NumberStyles.Integer, CultureInfo.InvariantCulture, out existencia) || existencia < 0))
        {
            errores.Add(new ErrorImportacion(numeroLinea, "Csv.ExistenciaInvalida", textoExistencia, linea));
            return false;
        }

        fila = new FilaImportacion(numeroLinea, codigo, descripcion, tipo,
            Math.Round(precio, 2, MidpointRounding.AwayFromZero), existencia, AccionImportacion.Insertar, null);
        return true;
    }

    /// <summary>Convierte el texto del tipo aceptando español, inglés, abreviaturas y números.</summary>
    /// <param name="texto">Texto del tipo.</param>
    /// <param name="tipo">Tipo convertido.</param>
    /// <returns><c>true</c> si se reconoció.</returns>
    private static bool IntentarConvertirTipo(string texto, out TipoItem tipo)
    {
        switch (CsvUtilidades.Normalizar(texto))
        {
            case "servicio":
            case "service":
            case "s":
            case "0":
                tipo = TipoItem.Servicio;
                return true;
            case "refaccion":
            case "refacciones":
            case "insumo":
            case "part":
            case "r":
            case "1":
                tipo = TipoItem.Refaccion;
                return true;
            default:
                tipo = default;
                return false;
        }
    }

    /// <summary>Determina si la línea es el encabezado (contiene la palabra código o code).</summary>
    /// <param name="linea">Primera línea con datos.</param>
    /// <returns><c>true</c> si es encabezado.</returns>
    private static bool EsEncabezado(string linea)
    {
        var normalizada = CsvUtilidades.Normalizar(linea);
        return normalizada.StartsWith("codigo", StringComparison.Ordinal)
               || normalizada.StartsWith("code", StringComparison.Ordinal)
               || normalizada.StartsWith("\"codigo", StringComparison.Ordinal);
    }
}
