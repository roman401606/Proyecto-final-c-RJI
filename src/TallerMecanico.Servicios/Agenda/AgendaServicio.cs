using TallerMecanico.Dominio.Configuracion;
using TallerMecanico.Dominio.Excepciones;
using TallerMecanico.Dominio.Interfaces;
using TallerMecanico.Dominio.Registros;

namespace TallerMecanico.Servicios.Agenda;

/// <summary>
/// Resultado de verificar la disponibilidad de un técnico.
/// </summary>
/// <param name="Conflictos">Citas que se traslapan con el horario solicitado.</param>
/// <param name="FueraDeHorario">Si el horario solicitado está fuera del horario de atención.</param>
public sealed record ResultadoDisponibilidad(IReadOnlyList<CitaAgendada> Conflictos, bool FueraDeHorario)
{
    /// <summary>Indica si el técnico está libre (no hay traslapes).</summary>
    public bool Disponible => Conflictos.Count == 0;
}

/// <summary>
/// Servicio de agenda que implementa el algoritmo de validación de no-solapamiento.
/// </summary>
public class AgendaServicio
{
    private readonly IOrdenRepositorio _ordenRepositorio;
    private readonly Func<ConfiguracionNegocio> _obtenerConfiguracion;

    /// <summary>
    /// Crea el servicio de agenda.
    /// </summary>
    /// <param name="ordenRepositorio">Repositorio de órdenes.</param>
    /// <param name="obtenerConfiguracion">Función que devuelve la configuración vigente.</param>
    public AgendaServicio(IOrdenRepositorio ordenRepositorio, Func<ConfiguracionNegocio> obtenerConfiguracion)
    {
        _ordenRepositorio = ordenRepositorio;
        _obtenerConfiguracion = obtenerConfiguracion;
    }

    /// <summary>
    /// Consulta las citas del técnico en la(s) fecha(s) del intervalo y verifica que el nuevo
    /// horario no se traslape con ninguna.
    /// </summary>
    /// <param name="tecnicoId">Técnico.</param>
    /// <param name="inicio">Inicio solicitado.</param>
    /// <param name="fin">Fin solicitado.</param>
    /// <param name="ordenExcluidaId">Orden que se está reprogramando (se ignora a sí misma).</param>
    /// <returns>Resultado con los conflictos encontrados.</returns>
    /// <exception cref="ReglaNegocioException">Si el intervalo no es válido.</exception>
    public ResultadoDisponibilidad VerificarDisponibilidad(int tecnicoId, DateTime inicio, DateTime fin, int ordenExcluidaId = 0)
    {
        var intervalo = new IntervaloTiempo(inicio, fin);
        if (!intervalo.EsValido)
        {
            throw new ReglaNegocioException("Error.HorarioInvalido");
        }

        if (tecnicoId <= 0)
        {
            throw new ReglaNegocioException("Error.TecnicoRequerido");
        }

        // Se consultan todas las fechas que abarca el intervalo (normalmente solo una).
        var citas = new Dictionary<int, CitaAgendada>();
        for (var dia = inicio.Date; dia <= fin.Date; dia = dia.AddDays(1))
        {
            foreach (var cita in _ordenRepositorio.ObtenerCitasDelTecnico(tecnicoId, dia))
            {
                citas[cita.OrdenId] = cita;
            }
        }

        var conflictos = BuscarTraslapes(intervalo, citas.Values, ordenExcluidaId);
        var fueraHorario = _obtenerConfiguracion().EstaFueraDeHorario(inicio, fin);
        return new ResultadoDisponibilidad(conflictos, fueraHorario);
    }

    /// <summary>
    /// Algoritmo de no-solapamiento.
    /// <para>
    /// 1. Ordena las citas existentes por hora de inicio (O(n log n)).<br/>
    /// 2. Recorre la lista: dos intervalos [a, b) y [c, d) se traslapan si a &lt; d y c &lt; b.<br/>
    /// 3. Poda: como la lista está ordenada, en cuanto una cita empieza a la hora de fin del
    ///    nuevo intervalo o después, ninguna de las siguientes puede traslaparse y se detiene.
    /// </para>
    /// Las citas canceladas y la propia orden (en una reprogramación) se ignoran.
    /// </summary>
    /// <param name="nuevo">Intervalo solicitado.</param>
    /// <param name="existentes">Citas registradas.</param>
    /// <param name="ordenExcluidaId">Id de la orden que se reprograma (0 si es nueva).</param>
    /// <returns>Citas en conflicto.</returns>
    public static List<CitaAgendada> BuscarTraslapes(IntervaloTiempo nuevo, IEnumerable<CitaAgendada> existentes, int ordenExcluidaId = 0)
    {
        var conflictos = new List<CitaAgendada>();
        var ordenadas = existentes
            .Where(c => c.OrdenId != ordenExcluidaId && c.Estatus != Dominio.Enumeraciones.EstatusOrden.Cancelada)
            .OrderBy(c => c.Intervalo.Inicio);

        foreach (var cita in ordenadas)
        {
            if (cita.Intervalo.Inicio >= nuevo.Fin)
            {
                break; // Poda: las siguientes empiezan aún más tarde.
            }

            if (nuevo.SeTraslapaCon(cita.Intervalo))
            {
                conflictos.Add(cita);
            }
        }

        return conflictos;
    }
}
