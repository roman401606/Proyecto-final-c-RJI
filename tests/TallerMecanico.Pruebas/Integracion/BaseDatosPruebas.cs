using TallerMecanico.Datos;
using TallerMecanico.Servicios.Configuracion;

namespace TallerMecanico.Pruebas.Integracion;

/// <summary>
/// Prepara la base de datos de pruebas una sola vez antes de ejecutar el ensamblado.
/// La cadena se toma de <c>appsettings.pruebas.json</c> o de la variable de entorno
/// <c>TALLER_PRUEBAS_CONEXION</c> (útil para otro servidor o para CI).
/// </summary>
[TestClass]
public static class BaseDatosPruebas
{
    /// <summary>Nombre del archivo de configuración de pruebas.</summary>
    public const string ArchivoConfiguracion = "appsettings.pruebas.json";

    private static string? _cadenaConexion;
    private static string? _errorInicializacion;

    /// <summary>Cadena de conexión de la base de pruebas (se crea en el primer uso).</summary>
    public static string CadenaConexion => _cadenaConexion ?? throw new InvalidOperationException("La base de pruebas no se inicializó.");

    /// <summary>
    /// Se ejecuta una vez: recrea la base TallerMecanicoDB_Pruebas con el script oficial
    /// (tablas, llaves foráneas y datos de prueba).
    /// </summary>
    /// <param name="contexto">Contexto de pruebas.</param>
    [AssemblyInitialize]
    public static void Inicializar(TestContext contexto)
    {
        // Un fallo aquí no debe impedir que corran las pruebas unitarias: se guarda el error y
        // las pruebas de integración lo reportan como no concluyentes.
        try
        {
            var cadena = Environment.GetEnvironmentVariable("TALLER_PRUEBAS_CONEXION");
            if (string.IsNullOrWhiteSpace(cadena))
            {
                var ruta = Path.Combine(AppContext.BaseDirectory, ArchivoConfiguracion);
                cadena = new ConfiguracionServicio(ruta).Cargar().CadenaConexion;
            }

            _cadenaConexion = cadena;
            if (InicializadorBaseDatos.ProbarServidor(cadena, out var error))
            {
                InicializadorBaseDatos.CrearBaseDatos(cadena);
            }
            else
            {
                _errorInicializacion = error;
            }
        }
        catch (Exception ex)
        {
            _errorInicializacion = ex.Message;
        }
    }

    /// <summary>
    /// Marca la prueba como no concluyente si no hay SQL Server disponible (en lugar de fallar).
    /// </summary>
    public static void RequerirServidor()
    {
        if (_errorInicializacion is not null || _cadenaConexion is null)
        {
            Assert.Inconclusive($"SQL Server no disponible para pruebas de integración: {_errorInicializacion}");
        }
    }
}
