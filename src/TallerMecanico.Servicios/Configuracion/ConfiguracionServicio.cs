using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using TallerMecanico.Dominio.Configuracion;
using TallerMecanico.Dominio.Excepciones;

namespace TallerMecanico.Servicios.Configuracion;

/// <summary>
/// Lee, valida y guarda la configuración del negocio en el archivo <c>appsettings.json</c>.
/// </summary>
public class ConfiguracionServicio
{
    /// <summary>Nombre del archivo de configuración.</summary>
    public const string NombreArchivo = "appsettings.json";

    private static readonly JsonSerializerOptions OpcionesJson = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        // Permite guardar acentos y la barra invertida de (localdb)\MSSQLLocalDB de forma legible.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        // Metadatos generados en compilación (más rápido y compatible con recorte / AOT).
        TypeInfoResolver = ContextoJsonConfiguracion.Default
    };

    private readonly string _rutaArchivo;

    /// <summary>
    /// Crea el servicio para un archivo de configuración específico.
    /// </summary>
    /// <param name="rutaArchivo">Ruta completa del archivo JSON.</param>
    public ConfiguracionServicio(string rutaArchivo)
    {
        _rutaArchivo = rutaArchivo;
        Actual = new ConfiguracionNegocio();
    }

    /// <summary>Evento propio que se dispara después de guardar la configuración.</summary>
    public event EventHandler<ConfiguracionNegocio>? ConfiguracionGuardada;

    /// <summary>Ruta del archivo de configuración.</summary>
    public string RutaArchivo => _rutaArchivo;

    /// <summary>Configuración cargada actualmente en memoria.</summary>
    public ConfiguracionNegocio Actual { get; private set; }

    /// <summary>
    /// Carga la configuración. Si el archivo no existe se crea con valores por defecto.
    /// </summary>
    /// <returns>Configuración leída.</returns>
    /// <exception cref="ReglaNegocioException">Si el JSON está dañado o tiene valores inválidos.</exception>
    public ConfiguracionNegocio Cargar()
    {
        if (!File.Exists(_rutaArchivo))
        {
            Actual = new ConfiguracionNegocio();
            Escribir(Actual);
            return Actual;
        }

        try
        {
            using var lector = new StreamReader(_rutaArchivo, Encoding.UTF8);
            var json = lector.ReadToEnd();
            var configuracion = JsonSerializer.Deserialize<ConfiguracionNegocio>(json, OpcionesJson)
                                ?? new ConfiguracionNegocio();
            configuracion.ReglasPrecio ??= new ReglasPrecio();
            configuracion.ReglasPrecio.DescuentosVolumen ??= new List<NivelDescuentoVolumen>();

            var errores = Validar(configuracion);
            if (errores.Count > 0)
            {
                throw new ReglaNegocioException(errores[0]);
            }

            Actual = configuracion;
            return Actual;
        }
        catch (JsonException ex)
        {
            throw new ReglaNegocioException("Error.ConfiguracionDanada", ex.Message);
        }
    }

    /// <summary>
    /// Restaura la configuración por defecto (útil si el archivo se dañó).
    /// </summary>
    /// <returns>Configuración por defecto guardada.</returns>
    public ConfiguracionNegocio RestaurarPredeterminada()
    {
        Actual = new ConfiguracionNegocio();
        Escribir(Actual);
        return Actual;
    }

    /// <summary>
    /// Valida la configuración y devuelve las claves de los errores encontrados.
    /// </summary>
    /// <param name="configuracion">Configuración a validar.</param>
    /// <returns>Lista de claves de error (vacía si es válida).</returns>
    public static List<string> Validar(ConfiguracionNegocio configuracion)
    {
        var errores = new List<string>();
        var reglas = configuracion.ReglasPrecio ?? new ReglasPrecio();

        if (string.IsNullOrWhiteSpace(configuracion.NombreComercial))
        {
            errores.Add("Error.NombreComercialRequerido");
        }

        if (configuracion.TasaImpuesto is < 0 or > 1)
        {
            errores.Add("Error.TasaImpuestoInvalida");
        }

        if (configuracion.HoraCierre <= configuracion.HoraApertura)
        {
            errores.Add("Error.HorarioNegocioInvalido");
        }

        if (string.IsNullOrWhiteSpace(configuracion.Moneda))
        {
            errores.Add("Error.MonedaRequerida");
        }

        if (configuracion.Idioma is not ("es" or "en"))
        {
            errores.Add("Error.IdiomaInvalido");
        }

        if (string.IsNullOrWhiteSpace(configuracion.CadenaConexion))
        {
            errores.Add("Error.CadenaConexionRequerida");
        }

        var porcentajes = new[] { reglas.RecargoUrgente, reglas.RecargoFueraHorario, reglas.DescuentoMembresia, reglas.CoberturaGarantia };
        if (porcentajes.Any(p => p is < 0 or > 1)
            || reglas.DescuentosVolumen.Any(n => n.Porcentaje is < 0 or > 1 || n.CantidadMinima <= 0))
        {
            errores.Add("Error.PorcentajeInvalido");
        }

        if (reglas.DescuentosVolumen.GroupBy(n => n.CantidadMinima).Any(g => g.Count() > 1))
        {
            errores.Add("Error.NivelesDuplicados");
        }

        return errores;
    }

    /// <summary>
    /// Valida y guarda la configuración en el archivo JSON, y dispara <see cref="ConfiguracionGuardada"/>.
    /// </summary>
    /// <param name="configuracion">Configuración a guardar.</param>
    /// <exception cref="ReglaNegocioException">Si la configuración no es válida.</exception>
    public void Guardar(ConfiguracionNegocio configuracion)
    {
        var errores = Validar(configuracion);
        if (errores.Count > 0)
        {
            throw new ReglaNegocioException(errores[0]);
        }

        // Los niveles de descuento se guardan ordenados para que el archivo sea legible.
        configuracion.ReglasPrecio.DescuentosVolumen = configuracion.ReglasPrecio.DescuentosVolumen
            .OrderBy(n => n.CantidadMinima)
            .ToList();

        Escribir(configuracion);
        Actual = configuracion;
        ConfiguracionGuardada?.Invoke(this, configuracion);
    }

    /// <summary>Serializa la configuración en el archivo usando un bloque using.</summary>
    /// <param name="configuracion">Configuración a escribir.</param>
    private void Escribir(ConfiguracionNegocio configuracion)
    {
        var carpeta = Path.GetDirectoryName(_rutaArchivo);
        if (!string.IsNullOrEmpty(carpeta))
        {
            Directory.CreateDirectory(carpeta);
        }

        using var escritor = new StreamWriter(_rutaArchivo, false, new UTF8Encoding(false));
        escritor.Write(JsonSerializer.Serialize(configuracion, OpcionesJson));
    }
}

/// <summary>
/// Contexto de System.Text.Json generado en tiempo de compilación para la configuración.
/// </summary>
[JsonSerializable(typeof(ConfiguracionNegocio))]
internal partial class ContextoJsonConfiguracion : JsonSerializerContext
{
}
