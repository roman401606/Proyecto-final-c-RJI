using System.Globalization;

namespace TallerMecanico.Servicios.Localizacion;

/// <summary>
/// Argumentos del evento <see cref="Localizador.IdiomaCambiado"/>.
/// </summary>
public class IdiomaCambiadoEventArgs : EventArgs
{
    /// <summary>
    /// Crea los argumentos.
    /// </summary>
    /// <param name="idiomaAnterior">Código del idioma anterior.</param>
    /// <param name="idiomaNuevo">Código del nuevo idioma.</param>
    public IdiomaCambiadoEventArgs(string idiomaAnterior, string idiomaNuevo)
    {
        IdiomaAnterior = idiomaAnterior;
        IdiomaNuevo = idiomaNuevo;
    }

    /// <summary>Idioma anterior ("es" / "en").</summary>
    public string IdiomaAnterior { get; }

    /// <summary>Idioma nuevo ("es" / "en").</summary>
    public string IdiomaNuevo { get; }
}

/// <summary>
/// Servicio de internacionalización en tiempo de ejecución. Guarda el idioma activo y avisa a
/// todos los formularios suscritos mediante el evento propio <see cref="IdiomaCambiado"/>, para
/// que actualicen sus textos sin reiniciar la aplicación.
/// </summary>
public static class Localizador
{
    private static readonly Dictionary<string, string> Culturas = new()
    {
        ["es"] = "es-MX",
        ["en"] = "en-US"
    };

    /// <summary>Evento propio que se dispara cuando cambia el idioma.</summary>
    public static event EventHandler<IdiomaCambiadoEventArgs>? IdiomaCambiado;

    /// <summary>Código del idioma activo.</summary>
    public static string IdiomaActual { get; private set; } = "es";

    /// <summary>Idiomas disponibles: código → nombre nativo.</summary>
    public static IReadOnlyDictionary<string, string> IdiomasDisponibles { get; } = new Dictionary<string, string>
    {
        ["es"] = "Español",
        ["en"] = "English"
    };

    /// <summary>
    /// Cambia el idioma y la cultura (formatos de fecha y número) y dispara el evento.
    /// </summary>
    /// <param name="codigo">"es" o "en".</param>
    /// <exception cref="ArgumentException">Si el idioma no está soportado.</exception>
    public static void CambiarIdioma(string codigo)
    {
        if (!Culturas.TryGetValue(codigo, out var nombreCultura))
        {
            throw new ArgumentException($"Idioma no soportado: {codigo}", nameof(codigo));
        }

        var anterior = IdiomaActual;
        var cultura = CultureInfo.GetCultureInfo(nombreCultura);
        CultureInfo.CurrentCulture = cultura;
        CultureInfo.CurrentUICulture = cultura;
        CultureInfo.DefaultThreadCurrentCulture = cultura;
        CultureInfo.DefaultThreadCurrentUICulture = cultura;
        IdiomaActual = codigo;

        if (anterior != codigo)
        {
            IdiomaCambiado?.Invoke(null, new IdiomaCambiadoEventArgs(anterior, codigo));
        }
    }

    /// <summary>
    /// Traduce una clave al idioma activo. Si no existe devuelve la clave (fácil de detectar).
    /// </summary>
    /// <param name="clave">Clave de traducción.</param>
    /// <returns>Texto traducido.</returns>
    public static string T(string clave) =>
        Traducciones.Textos.TryGetValue(IdiomaActual, out var textos) && textos.TryGetValue(clave, out var texto)
            ? texto
            : clave;

    /// <summary>
    /// Traduce y aplica formato. Los argumentos de texto que también sean claves se traducen
    /// (ej. "Estatus.Pendiente").
    /// </summary>
    /// <param name="clave">Clave de traducción.</param>
    /// <param name="argumentos">Valores del formato.</param>
    /// <returns>Texto traducido y formateado.</returns>
    public static string T(string clave, params object?[] argumentos)
    {
        var plantilla = T(clave);
        if (argumentos.Length == 0)
        {
            return plantilla;
        }

        var traducidos = argumentos.Select(a => a is string s && Existe(s) ? T(s) : a).ToArray();
        try
        {
            return string.Format(CultureInfo.CurrentCulture, plantilla, traducidos);
        }
        catch (FormatException)
        {
            return plantilla;
        }
    }

    /// <summary>Indica si una clave existe en el idioma activo.</summary>
    /// <param name="clave">Clave.</param>
    /// <returns><c>true</c> si existe.</returns>
    public static bool Existe(string clave) =>
        Traducciones.Textos.TryGetValue(IdiomaActual, out var textos) && textos.ContainsKey(clave);
}
