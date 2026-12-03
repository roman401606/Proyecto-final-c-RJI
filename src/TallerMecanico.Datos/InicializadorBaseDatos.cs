using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace TallerMecanico.Datos;

/// <summary>
/// Utilidades para comprobar la conexión y crear la base de datos a partir del script SQL
/// incluido como recurso embebido. Lo usan el instalador, la primera ejecución de la
/// aplicación y las pruebas de integración.
/// </summary>
public static class InicializadorBaseDatos
{
    /// <summary>Nombre de la base de datos que aparece dentro del script original.</summary>
    public const string NombreBaseDatosScript = "TallerMecanicoDB";

    private const string NombreRecurso = "TallerMecanicoDB.sql";

    /// <summary>
    /// Intenta abrir una conexión para verificar que la cadena sea válida.
    /// </summary>
    /// <param name="cadenaConexion">Cadena de conexión.</param>
    /// <param name="mensajeError">Mensaje del error si la conexión falla.</param>
    /// <returns><c>true</c> si la conexión se abrió correctamente.</returns>
    public static bool ProbarConexion(string cadenaConexion, out string mensajeError)
    {
        mensajeError = string.Empty;
        try
        {
            var constructor = new SqlConnectionStringBuilder(cadenaConexion) { ConnectTimeout = 5 };
            using var conexion = new SqlConnection(constructor.ConnectionString);
            conexion.Open();
            return true;
        }
        catch (Exception ex) when (ex is SqlException or ArgumentException or InvalidOperationException)
        {
            mensajeError = ex.Message;
            return false;
        }
    }

    /// <summary>
    /// Verifica que el servidor responda conectándose a la base <c>master</c> (sirve para
    /// distinguir "servidor inaccesible" de "base de datos aún no creada").
    /// </summary>
    /// <param name="cadenaConexion">Cadena de conexión.</param>
    /// <param name="mensajeError">Mensaje del error si falla.</param>
    /// <returns><c>true</c> si el servidor responde.</returns>
    public static bool ProbarServidor(string cadenaConexion, out string mensajeError)
    {
        try
        {
            var constructor = new SqlConnectionStringBuilder(cadenaConexion) { InitialCatalog = "master" };
            return ProbarConexion(constructor.ConnectionString, out mensajeError);
        }
        catch (ArgumentException ex)
        {
            mensajeError = ex.Message;
            return false;
        }
    }

    /// <summary>
    /// Indica si la base de datos de la cadena existe y ya tiene las tablas del sistema.
    /// </summary>
    /// <param name="cadenaConexion">Cadena de conexión.</param>
    /// <returns><c>true</c> si la base y la tabla de órdenes existen.</returns>
    public static bool ExisteBaseDatos(string cadenaConexion)
    {
        try
        {
            var constructor = new SqlConnectionStringBuilder(cadenaConexion);
            var nombreBase = constructor.InitialCatalog;
            constructor.InitialCatalog = "master";
            constructor.ConnectTimeout = 5;

            using var conexion = new SqlConnection(constructor.ConnectionString);
            conexion.Open();
            using var comando = new SqlCommand(
                "SELECT CASE WHEN DB_ID(@nombre) IS NULL THEN 0 ELSE 1 END",
                conexion);
            comando.Parameters.AddWithValue("@nombre", nombreBase);
            if (Convert.ToInt32(comando.ExecuteScalar()) == 0)
            {
                return false;
            }

            // Verifica que el esquema exista (la base podría estar vacía).
            constructor.InitialCatalog = nombreBase;
            using var conexionBase = new SqlConnection(constructor.ConnectionString);
            conexionBase.Open();
            using var comandoTabla = new SqlCommand("SELECT OBJECT_ID(N'dbo.OrdenesServicio', N'U')", conexionBase);
            return comandoTabla.ExecuteScalar() is not DBNull and not null;
        }
        catch (SqlException)
        {
            return false;
        }
    }

    /// <summary>
    /// Obtiene el texto del script SQL incluido como recurso embebido en este ensamblado.
    /// </summary>
    /// <returns>Contenido del script.</returns>
    public static string ObtenerScriptEmbebido()
    {
        var ensamblado = Assembly.GetExecutingAssembly();
        using var flujo = ensamblado.GetManifestResourceStream(NombreRecurso)
            ?? throw new InvalidOperationException($"No se encontró el recurso {NombreRecurso}.");
        using var lector = new StreamReader(flujo, Encoding.UTF8);
        return lector.ReadToEnd();
    }

    /// <summary>
    /// Crea (o recrea) la base de datos indicada en la cadena de conexión ejecutando el script
    /// por lotes separados por <c>GO</c>. El nombre de la base se sustituye por el de la cadena,
    /// lo que permite crear bases distintas para pruebas.
    /// </summary>
    /// <param name="cadenaConexion">Cadena de conexión con la base destino en Initial Catalog.</param>
    /// <param name="script">Script a ejecutar; si es <c>null</c> se usa el embebido.</param>
    public static void CrearBaseDatos(string cadenaConexion, string? script = null)
    {
        var constructor = new SqlConnectionStringBuilder(cadenaConexion);
        var nombreBase = string.IsNullOrWhiteSpace(constructor.InitialCatalog)
            ? NombreBaseDatosScript
            : constructor.InitialCatalog;

        if (!Regex.IsMatch(nombreBase, "^[A-Za-z0-9_]+$"))
        {
            // El nombre de una base no se puede parametrizar; se valida para evitar inyección.
            throw new ArgumentException("El nombre de la base de datos solo puede contener letras, números y guion bajo.");
        }

        var textoScript = (script ?? ObtenerScriptEmbebido()).Replace(NombreBaseDatosScript, nombreBase);

        constructor.InitialCatalog = "master";
        using var conexion = new SqlConnection(constructor.ConnectionString);
        conexion.Open();

        foreach (var lote in DividirEnLotes(textoScript))
        {
            using var comando = new SqlCommand(lote, conexion) { CommandTimeout = 120 };
            comando.ExecuteNonQuery();
        }
    }

    /// <summary>
    /// Divide un script en lotes usando las líneas que solo contienen <c>GO</c>.
    /// </summary>
    /// <param name="script">Script completo.</param>
    /// <returns>Lotes no vacíos.</returns>
    public static IEnumerable<string> DividirEnLotes(string script)
    {
        var lotes = Regex.Split(script, @"^\s*GO\s*;?\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);
        return lotes.Where(l => !string.IsNullOrWhiteSpace(l)).Select(l => l.Trim());
    }
}
