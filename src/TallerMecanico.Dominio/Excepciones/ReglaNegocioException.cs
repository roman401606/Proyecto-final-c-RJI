namespace TallerMecanico.Dominio.Excepciones;

/// <summary>
/// Excepción que representa la violación de una regla de negocio.
/// En lugar de un texto fijo guarda una <see cref="Clave"/> de traducción, para que la
/// interfaz pueda mostrar el mensaje en el idioma seleccionado.
/// </summary>
public class ReglaNegocioException : Exception
{
    /// <summary>
    /// Crea la excepción con una clave de traducción y argumentos de formato.
    /// </summary>
    /// <param name="clave">Clave de traducción del mensaje (ej. "Error.NombreRequerido").</param>
    /// <param name="argumentos">Valores para el formato del mensaje.</param>
    public ReglaNegocioException(string clave, params object[] argumentos)
        : base(clave)
    {
        Clave = clave;
        Argumentos = argumentos;
    }

    /// <summary>Clave de traducción del mensaje.</summary>
    public string Clave { get; }

    /// <summary>Argumentos para formatear el mensaje traducido.</summary>
    public object[] Argumentos { get; }
}

/// <summary>
/// Excepción que envuelve errores de acceso a datos (SQL Server) con un mensaje entendible.
/// </summary>
public class AccesoDatosException : Exception
{
    /// <summary>
    /// Crea la excepción.
    /// </summary>
    /// <param name="mensaje">Descripción del error.</param>
    /// <param name="interna">Excepción original.</param>
    public AccesoDatosException(string mensaje, Exception? interna = null)
        : base(mensaje, interna)
    {
    }
}
