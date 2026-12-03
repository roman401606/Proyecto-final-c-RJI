using Microsoft.Data.SqlClient;
using TallerMecanico.Dominio.Excepciones;

namespace TallerMecanico.Datos;

/// <summary>
/// Clase base de los repositorios. Encapsula la cadena de conexión y ofrece utilidades
/// comunes para abrir conexiones, convertir valores nulos y traducir errores de SQL Server.
/// </summary>
public abstract class RepositorioBase
{
    private readonly string _cadenaConexion;

    /// <summary>
    /// Inicializa el repositorio con la cadena de conexión.
    /// </summary>
    /// <param name="cadenaConexion">Cadena de conexión a SQL Server.</param>
    /// <exception cref="ArgumentException">Si la cadena está vacía.</exception>
    protected RepositorioBase(string cadenaConexion)
    {
        if (string.IsNullOrWhiteSpace(cadenaConexion))
        {
            throw new ArgumentException("La cadena de conexión es obligatoria.", nameof(cadenaConexion));
        }

        _cadenaConexion = cadenaConexion;
    }

    /// <summary>
    /// Crea y abre una conexión. El llamador DEBE envolverla en un bloque <c>using</c>.
    /// </summary>
    /// <returns>Conexión abierta.</returns>
    protected SqlConnection AbrirConexion()
    {
        var conexion = new SqlConnection(_cadenaConexion);
        conexion.Open();
        return conexion;
    }

    /// <summary>
    /// Ejecuta una operación de datos y convierte las <see cref="SqlException"/> en
    /// <see cref="AccesoDatosException"/> para que la interfaz no colapse.
    /// </summary>
    /// <typeparam name="T">Tipo del resultado.</typeparam>
    /// <param name="operacion">Operación a ejecutar.</param>
    /// <returns>Resultado de la operación.</returns>
    protected static T Ejecutar<T>(Func<T> operacion)
    {
        try
        {
            return operacion();
        }
        catch (SqlException ex)
        {
            throw new AccesoDatosException(TraducirError(ex), ex);
        }
        catch (InvalidOperationException ex)
        {
            throw new AccesoDatosException(ex.Message, ex);
        }
    }

    /// <summary>
    /// Versión sin valor de retorno de <see cref="Ejecutar{T}(Func{T})"/>.
    /// </summary>
    /// <param name="operacion">Operación a ejecutar.</param>
    protected static void Ejecutar(Action operacion) => Ejecutar(() =>
    {
        operacion();
        return true;
    });

    /// <summary>Convierte un valor nulo de C# a <see cref="DBNull.Value"/>.</summary>
    /// <param name="valor">Valor a convertir.</param>
    /// <returns>El valor o DBNull.</returns>
    protected static object ValorDb(object? valor) => valor ?? DBNull.Value;

    /// <summary>
    /// Construye un patrón seguro para LIKE escapando los comodines que escriba el usuario.
    /// </summary>
    /// <param name="texto">Texto capturado.</param>
    /// <returns>Patrón del tipo %texto%.</returns>
    protected static string PatronLike(string texto)
    {
        var escapado = (texto ?? string.Empty).Trim()
            .Replace("[", "[[]")
            .Replace("%", "[%]")
            .Replace("_", "[_]");
        return $"%{escapado}%";
    }

    /// <summary>
    /// Traduce los números de error más comunes de SQL Server a mensajes entendibles.
    /// </summary>
    /// <param name="ex">Excepción original.</param>
    /// <returns>Mensaje descriptivo.</returns>
    private static string TraducirError(SqlException ex) => ex.Number switch
    {
        2627 or 2601 => "Ya existe un registro con ese valor único (código o placa duplicados).",
        547 => "La operación viola una regla de integridad (registro relacionado o valor fuera de rango).",
        4060 => "No se encontró la base de datos indicada en la cadena de conexión.",
        18456 => "Usuario o contraseña de SQL Server incorrectos.",
        -1 or 2 or 53 => "No se pudo conectar con el servidor SQL Server. Verifique la cadena de conexión.",
        _ => $"Error de SQL Server ({ex.Number}): {ex.Message}"
    };
}
