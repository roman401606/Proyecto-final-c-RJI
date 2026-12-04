using System.Globalization;
using System.Text;

namespace TallerMecanico.Servicios.Csv;

/// <summary>
/// Funciones de bajo nivel para leer y escribir campos CSV (RFC 4180) y sanitizar texto.
/// </summary>
public static class CsvUtilidades
{
    /// <summary>Caracteres de puntuación permitidos en descripciones además de letras y dígitos.</summary>
    private const string PuntuacionPermitida = " .,-()/#&+%:'\"°";

    /// <summary>
    /// Divide una línea CSV respetando campos entre comillas y comillas escapadas ("").
    /// </summary>
    /// <param name="linea">Línea a dividir.</param>
    /// <param name="separador">Separador de campos.</param>
    /// <returns>Campos de la línea.</returns>
    /// <exception cref="FormatException">Si hay comillas sin cerrar.</exception>
    public static List<string> DividirLinea(string linea, char separador = ',')
    {
        var campos = new List<string>();
        var actual = new StringBuilder();
        var dentroComillas = false;

        for (var i = 0; i < linea.Length; i++)
        {
            var c = linea[i];
            if (dentroComillas)
            {
                if (c == '"')
                {
                    if (i + 1 < linea.Length && linea[i + 1] == '"')
                    {
                        actual.Append('"'); // comilla escapada
                        i++;
                    }
                    else
                    {
                        dentroComillas = false;
                    }
                }
                else
                {
                    actual.Append(c);
                }
            }
            else if (c == '"')
            {
                dentroComillas = true;
            }
            else if (c == separador)
            {
                campos.Add(actual.ToString());
                actual.Clear();
            }
            else
            {
                actual.Append(c);
            }
        }

        if (dentroComillas)
        {
            throw new FormatException("Comillas sin cerrar.");
        }

        campos.Add(actual.ToString());
        return campos;
    }

    /// <summary>
    /// Escapa un campo para escribirlo en CSV (lo encierra en comillas si es necesario).
    /// </summary>
    /// <param name="valor">Valor del campo.</param>
    /// <param name="separador">Separador usado en el archivo.</param>
    /// <returns>Campo listo para escribirse.</returns>
    public static string Escapar(string? valor, char separador = ',')
    {
        var texto = valor ?? string.Empty;
        var requiereComillas = texto.IndexOfAny(new[] { separador, '"', '\r', '\n' }) >= 0;
        return requiereComillas ? $"\"{texto.Replace("\"", "\"\"")}\"" : texto;
    }

    /// <summary>
    /// Escribe una fila CSV a partir de valores.
    /// </summary>
    /// <param name="valores">Valores de la fila.</param>
    /// <returns>Línea CSV.</returns>
    public static string UnirLinea(IEnumerable<string?> valores) => string.Join(",", valores.Select(v => Escapar(v)));

    /// <summary>
    /// Limpia texto libre: quita caracteres de control, BOM y símbolos no permitidos, y
    /// compacta espacios repetidos.
    /// </summary>
    /// <param name="texto">Texto original.</param>
    /// <returns>Texto sanitizado.</returns>
    public static string SanitizarTexto(string? texto)
    {
        if (string.IsNullOrEmpty(texto))
        {
            return string.Empty;
        }

        var limpio = new StringBuilder(texto.Length);
        var espacioPrevio = false;
        foreach (var c in texto)
        {
            if (char.IsWhiteSpace(c))
            {
                if (!espacioPrevio)
                {
                    limpio.Append(' ');
                }

                espacioPrevio = true;
                continue;
            }

            espacioPrevio = false;
            if (char.IsLetterOrDigit(c) || PuntuacionPermitida.Contains(c))
            {
                limpio.Append(c);
            }
        }

        return limpio.ToString().Trim();
    }

    /// <summary>
    /// Limpia un código: solo letras, dígitos, guion y guion bajo, en mayúsculas.
    /// </summary>
    /// <param name="codigo">Código original.</param>
    /// <returns>Código sanitizado.</returns>
    public static string SanitizarCodigo(string? codigo) =>
        new string((codigo ?? string.Empty)
                .Where(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_')
                .ToArray())
            .ToUpperInvariant();

    /// <summary>
    /// Convierte un texto a decimal aceptando símbolo de moneda, espacios, separador de miles
    /// y coma decimal (ej. "$1,250.50", "1250,5", " 99 ").
    /// </summary>
    /// <param name="texto">Texto a convertir.</param>
    /// <param name="valor">Valor convertido.</param>
    /// <returns><c>true</c> si se pudo convertir.</returns>
    public static bool IntentarConvertirDecimal(string? texto, out decimal valor)
    {
        valor = 0;
        if (string.IsNullOrWhiteSpace(texto))
        {
            return false;
        }

        var limpio = new string(texto.Where(c => char.IsDigit(c) || c is '.' or ',' or '-').ToArray());
        if (limpio.Length == 0)
        {
            return false;
        }

        var ultimaComa = limpio.LastIndexOf(',');
        var ultimoPunto = limpio.LastIndexOf('.');
        if (ultimaComa >= 0 && ultimoPunto >= 0)
        {
            // Ambos presentes: el último que aparece es el separador decimal.
            limpio = ultimaComa > ultimoPunto
                ? limpio.Replace(".", string.Empty).Replace(',', '.')
                : limpio.Replace(",", string.Empty);
        }
        else if (ultimaComa >= 0)
        {
            // Solo coma: si le siguen exactamente 3 dígitos es separador de miles, si no, decimal.
            var digitosDespues = limpio.Length - ultimaComa - 1;
            limpio = digitosDespues == 3 && limpio.Count(c => c == ',') >= 1 && limpio.IndexOf(',') != 0
                ? limpio.Replace(",", string.Empty)
                : limpio.Replace(',', '.');
        }

        return decimal.TryParse(limpio, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
            CultureInfo.InvariantCulture, out valor);
    }

    /// <summary>
    /// Quita los acentos de un texto (para comparar valores como "Refacción" y "refaccion").
    /// </summary>
    /// <param name="texto">Texto original.</param>
    /// <returns>Texto sin acentos en minúsculas.</returns>
    public static string Normalizar(string texto)
    {
        var descompuesto = texto.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sinAcentos = descompuesto.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark);
        return new string(sinAcentos.ToArray()).Normalize(NormalizationForm.FormC);
    }
}
