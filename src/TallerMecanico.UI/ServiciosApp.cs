using System.Globalization;
using TallerMecanico.Datos.Repositorios;
using TallerMecanico.Dominio.Configuracion;
using TallerMecanico.Servicios.Configuracion;
using TallerMecanico.Servicios.Csv;
using TallerMecanico.Servicios.Negocio;

namespace TallerMecanico.UI;

/// <summary>
/// Raíz de composición: crea los repositorios (capa de datos) y los inyecta en los servicios
/// (capa de negocio). Los formularios solo consumen los servicios expuestos aquí.
/// </summary>
public static class ServiciosApp
{
    private static ConfiguracionServicio? _configuracion;

    /// <summary>Evento propio: una orden se creó, modificó o cambió de estatus.</summary>
    public static event EventHandler<OrdenEventArgs>? OrdenModificada;

    /// <summary>Evento propio: el catálogo cambió (importación CSV o edición).</summary>
    public static event EventHandler? CatalogoActualizado;

    /// <summary>Servicio de configuración (appsettings.json).</summary>
    public static ConfiguracionServicio Configuracion =>
        _configuracion ?? throw new InvalidOperationException("ServiciosApp no se ha inicializado.");

    /// <summary>Configuración vigente.</summary>
    public static ConfiguracionNegocio Config => Configuracion.Actual;

    /// <summary>Servicio de clientes y vehículos.</summary>
    public static ClienteServicio Clientes { get; private set; } = null!;

    /// <summary>Servicio de catálogo y técnicos.</summary>
    public static CatalogoServicio Catalogo { get; private set; } = null!;

    /// <summary>Gestor de órdenes de servicio.</summary>
    public static GestorOrdenes Ordenes { get; private set; } = null!;

    /// <summary>Servicio de reportes.</summary>
    public static ReporteServicio Reportes { get; private set; } = null!;

    /// <summary>Importador CSV del catálogo.</summary>
    public static ImportadorCatalogoCsv Importador { get; private set; } = null!;

    /// <summary>
    /// Inicializa los servicios y se suscribe a los cambios de configuración (si cambia la
    /// cadena de conexión los repositorios se vuelven a crear).
    /// </summary>
    /// <param name="configuracion">Servicio de configuración ya cargado.</param>
    public static void Inicializar(ConfiguracionServicio configuracion)
    {
        if (_configuracion is not null)
        {
            _configuracion.ConfiguracionGuardada -= AlGuardarConfiguracion;
        }

        _configuracion = configuracion;
        CrearServicios();
        configuracion.ConfiguracionGuardada += AlGuardarConfiguracion;
    }

    /// <summary>Notifica a los formularios que el catálogo cambió.</summary>
    /// <param name="origen">Quien lo notifica.</param>
    public static void NotificarCatalogoActualizado(object origen) => CatalogoActualizado?.Invoke(origen, EventArgs.Empty);

    /// <summary>Formatea un importe con la moneda configurada.</summary>
    /// <param name="valor">Importe.</param>
    /// <returns>Texto, ej. "1,234.50 MXN".</returns>
    public static string Moneda(decimal valor) => $"{valor.ToString("N2", CultureInfo.CurrentCulture)} {Config.Moneda}";

    /// <summary>Al guardar la configuración se vuelven a crear los servicios (posible nueva cadena).</summary>
    /// <param name="origen">Origen.</param>
    /// <param name="config">Configuración guardada.</param>
    private static void AlGuardarConfiguracion(object? origen, ConfiguracionNegocio config) => CrearServicios();

    /// <summary>Crea repositorios y servicios con la cadena de conexión vigente.</summary>
    private static void CrearServicios()
    {
        var cadena = Config.CadenaConexion;
        var ordenRepositorio = new OrdenRepositorio(cadena);
        var catalogoRepositorio = new CatalogoRepositorio(cadena);

        Clientes = new ClienteServicio(new ClienteRepositorio(cadena), new VehiculoRepositorio(cadena));
        Catalogo = new CatalogoServicio(catalogoRepositorio, new TecnicoRepositorio(cadena));
        Reportes = new ReporteServicio(ordenRepositorio);
        Importador = new ImportadorCatalogoCsv(catalogoRepositorio);

        var agenda = new Servicios.Agenda.AgendaServicio(ordenRepositorio, () => Config);
        Ordenes = new GestorOrdenes(ordenRepositorio, agenda, () => Config);
        Ordenes.OrdenModificada += (origen, e) => OrdenModificada?.Invoke(origen, e);
    }
}
