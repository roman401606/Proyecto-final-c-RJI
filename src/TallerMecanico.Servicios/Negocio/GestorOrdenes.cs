using TallerMecanico.Dominio.Configuracion;
using TallerMecanico.Dominio.Entidades;
using TallerMecanico.Dominio.Enumeraciones;
using TallerMecanico.Dominio.Excepciones;
using TallerMecanico.Dominio.Interfaces;
using TallerMecanico.Dominio.Registros;
using TallerMecanico.Servicios.Agenda;
using TallerMecanico.Servicios.Calculo;

namespace TallerMecanico.Servicios.Negocio;

/// <summary>
/// Argumentos del evento <see cref="GestorOrdenes.OrdenModificada"/>.
/// </summary>
public class OrdenEventArgs : EventArgs
{
    /// <summary>
    /// Crea los argumentos.
    /// </summary>
    /// <param name="orden">Orden modificada.</param>
    public OrdenEventArgs(OrdenServicio orden) => Orden = orden;

    /// <summary>Orden que se creó, actualizó o cambió de estatus.</summary>
    public OrdenServicio Orden { get; }
}

/// <summary>
/// Lógica de negocio de las órdenes de servicio: validación, agenda, cálculo y estatus.
/// </summary>
public class GestorOrdenes
{
    /// <summary>Longitud máxima del diagnóstico (igual que en SQL Server).</summary>
    public const int LongitudMaximaDiagnostico = 500;

    private readonly IOrdenRepositorio _ordenRepositorio;
    private readonly AgendaServicio _agenda;
    private readonly Func<ConfiguracionNegocio> _obtenerConfiguracion;

    /// <summary>
    /// Crea el gestor.
    /// </summary>
    /// <param name="ordenRepositorio">Repositorio de órdenes.</param>
    /// <param name="agenda">Servicio de agenda.</param>
    /// <param name="obtenerConfiguracion">Función que devuelve la configuración vigente.</param>
    public GestorOrdenes(IOrdenRepositorio ordenRepositorio, AgendaServicio agenda, Func<ConfiguracionNegocio> obtenerConfiguracion)
    {
        _ordenRepositorio = ordenRepositorio;
        _agenda = agenda;
        _obtenerConfiguracion = obtenerConfiguracion;
    }

    /// <summary>Evento propio: se dispara cada vez que una orden se guarda o cambia de estatus.</summary>
    public event EventHandler<OrdenEventArgs>? OrdenModificada;

    /// <summary>Servicio de agenda utilizado.</summary>
    public AgendaServicio Agenda => _agenda;

    /// <summary>Obtiene órdenes filtradas por estatus.</summary>
    /// <param name="estatus">Estatus a incluir (null = todos).</param>
    /// <returns>Órdenes.</returns>
    public List<OrdenServicio> Obtener(IEnumerable<EstatusOrden>? estatus = null) => _ordenRepositorio.Obtener(estatus);

    /// <summary>Obtiene una orden con sus detalles.</summary>
    /// <param name="id">Id.</param>
    /// <returns>Orden o null.</returns>
    public OrdenServicio? ObtenerPorId(int id) => _ordenRepositorio.ObtenerPorId(id);

    /// <summary>
    /// Calcula los importes de la orden con la calculadora polimórfica de su tipo de servicio.
    /// </summary>
    /// <param name="orden">Orden (usa sus detalles, horario y si el cliente es miembro).</param>
    /// <returns>Resultado del cálculo.</returns>
    public ResultadoCalculo Calcular(OrdenServicio orden)
    {
        var calculadora = FabricaCalculadoras.Crear(orden.TipoServicio);
        var contexto = new ContextoCalculo(orden.Detalles, orden.ClienteEsMiembro, orden.FechaInicio, orden.FechaFin, _obtenerConfiguracion());
        return calculadora.Calcular(contexto);
    }

    /// <summary>
    /// Valida los datos obligatorios de la orden.
    /// </summary>
    /// <param name="orden">Orden.</param>
    /// <returns>Claves de error.</returns>
    public static List<string> Validar(OrdenServicio orden)
    {
        var errores = new List<string>();
        if (orden.ClienteId <= 0)
        {
            errores.Add("Error.ClienteRequerido");
        }

        if (orden.VehiculoId <= 0)
        {
            errores.Add("Error.VehiculoRequerido");
        }

        if (orden.TecnicoId <= 0)
        {
            errores.Add("Error.TecnicoRequerido");
        }

        if (!orden.Intervalo.EsValido)
        {
            errores.Add("Error.HorarioInvalido");
        }

        if (string.IsNullOrWhiteSpace(orden.Diagnostico))
        {
            errores.Add("Error.DiagnosticoRequerido");
        }
        else if (orden.Diagnostico.Length > LongitudMaximaDiagnostico)
        {
            errores.Add("Error.DiagnosticoLargo");
        }

        if (orden.Detalles.Count == 0)
        {
            errores.Add("Error.SinDetalles");
        }
        else if (orden.Detalles.Any(d => d.Cantidad <= 0 || d.PrecioUnitario < 0))
        {
            errores.Add("Error.CantidadInvalida");
        }

        return errores;
    }

    /// <summary>
    /// Guarda (inserta o actualiza) la orden: valida, verifica que el técnico no tenga citas
    /// traslapadas, recalcula los importes y persiste en una transacción.
    /// </summary>
    /// <param name="orden">Orden a guardar.</param>
    /// <returns>Id de la orden.</returns>
    /// <exception cref="ReglaNegocioException">Si la orden no es válida o hay traslape.</exception>
    public int Guardar(OrdenServicio orden)
    {
        if (!orden.EsNueva && !orden.EstaActiva)
        {
            throw new ReglaNegocioException("Error.OrdenCerrada");
        }

        ClienteServicio.LanzarSiHayErrores(Validar(orden));

        var disponibilidad = _agenda.VerificarDisponibilidad(orden.TecnicoId, orden.FechaInicio, orden.FechaFin, orden.Id);
        if (!disponibilidad.Disponible)
        {
            var conflicto = disponibilidad.Conflictos[0];
            throw new ReglaNegocioException("Error.Traslape",
                conflicto.OrdenId, conflicto.ClienteNombre,
                conflicto.Intervalo.Inicio.ToString("HH:mm"), conflicto.Intervalo.Fin.ToString("HH:mm"));
        }

        orden.AplicarCalculo(Calcular(orden));

        if (orden.EsNueva)
        {
            orden.FechaCreacion = DateTime.Now;
            _ordenRepositorio.Insertar(orden);
        }
        else
        {
            _ordenRepositorio.Actualizar(orden);
        }

        OrdenModificada?.Invoke(this, new OrdenEventArgs(orden));
        return orden.Id;
    }

    /// <summary>
    /// Cambia el estatus de la orden respetando la máquina de estados.
    /// </summary>
    /// <param name="orden">Orden.</param>
    /// <param name="nuevoEstatus">Estatus destino.</param>
    /// <exception cref="ReglaNegocioException">Si la transición no está permitida.</exception>
    public void CambiarEstatus(OrdenServicio orden, EstatusOrden nuevoEstatus)
    {
        if (!orden.PuedeCambiarA(nuevoEstatus))
        {
            throw new ReglaNegocioException("Error.TransicionInvalida", $"Estatus.{orden.Estatus}", $"Estatus.{nuevoEstatus}");
        }

        DateTime? cierre = nuevoEstatus is EstatusOrden.Finalizada or EstatusOrden.Cancelada ? DateTime.Now : null;
        _ordenRepositorio.CambiarEstatus(orden.Id, nuevoEstatus, cierre);
        orden.Estatus = nuevoEstatus;
        orden.FechaCierre = cierre;
        OrdenModificada?.Invoke(this, new OrdenEventArgs(orden));
    }
}
