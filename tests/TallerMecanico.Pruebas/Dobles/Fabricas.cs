using TallerMecanico.Dominio.Configuracion;
using TallerMecanico.Dominio.Entidades;
using TallerMecanico.Dominio.Enumeraciones;
using TallerMecanico.Dominio.Interfaces;
using TallerMecanico.Dominio.Registros;

namespace TallerMecanico.Pruebas.Dobles;

/// <summary>
/// Métodos de apoyo para construir datos de prueba.
/// </summary>
internal static class Fabricas
{
    /// <summary>Fecha fija para que las pruebas no dependan del día en que se ejecutan.</summary>
    public static readonly DateTime Dia = new(2026, 11, 30);

    /// <summary>Configuración por defecto (16 % IVA, 8:00 a 19:00).</summary>
    /// <returns>Configuración.</returns>
    public static ConfiguracionNegocio Configuracion() => new();

    /// <summary>Crea un renglón de servicio (mano de obra).</summary>
    /// <param name="precio">Precio unitario.</param>
    /// <param name="cantidad">Cantidad.</param>
    /// <returns>Detalle.</returns>
    public static DetalleOrden Servicio(decimal precio, int cantidad = 1) =>
        new() { ItemCatalogoId = 1, Codigo = "SRV", Descripcion = "Servicio", Tipo = TipoItem.Servicio, PrecioUnitario = precio, Cantidad = cantidad };

    /// <summary>Crea un renglón de refacción.</summary>
    /// <param name="precio">Precio unitario.</param>
    /// <param name="cantidad">Cantidad.</param>
    /// <returns>Detalle.</returns>
    public static DetalleOrden Refaccion(decimal precio, int cantidad = 1) =>
        new() { ItemCatalogoId = 2, Codigo = "REF", Descripcion = "Refacción", Tipo = TipoItem.Refaccion, PrecioUnitario = precio, Cantidad = cantidad };

    /// <summary>Crea una cita existente en la agenda.</summary>
    /// <param name="id">Id de la orden.</param>
    /// <param name="horaInicio">Hora de inicio (decimal: 9.5 = 9:30).</param>
    /// <param name="horaFin">Hora de fin.</param>
    /// <param name="estatus">Estatus.</param>
    /// <returns>Cita.</returns>
    public static CitaAgendada Cita(int id, double horaInicio, double horaFin, EstatusOrden estatus = EstatusOrden.Pendiente) =>
        new(id, 1, new IntervaloTiempo(Dia.AddHours(horaInicio), Dia.AddHours(horaFin)), estatus, $"Cliente {id}");

    /// <summary>Intervalo en el día de prueba.</summary>
    /// <param name="horaInicio">Hora de inicio.</param>
    /// <param name="horaFin">Hora de fin.</param>
    /// <returns>Intervalo.</returns>
    public static IntervaloTiempo Intervalo(double horaInicio, double horaFin) => new(Dia.AddHours(horaInicio), Dia.AddHours(horaFin));
}

/// <summary>
/// Doble de prueba (fake) del repositorio de órdenes que guarda todo en memoria.
/// Permite probar la lógica de negocio sin SQL Server.
/// </summary>
internal sealed class OrdenRepositorioEnMemoria : IOrdenRepositorio
{
    private int _siguienteId = 1;

    /// <summary>Órdenes almacenadas.</summary>
    public List<OrdenServicio> Ordenes { get; } = new();

    /// <summary>Último cambio de estatus solicitado.</summary>
    public (int Id, EstatusOrden Estatus, DateTime? Cierre)? UltimoCambio { get; private set; }

    /// <inheritdoc />
    public List<OrdenServicio> Obtener(IEnumerable<EstatusOrden>? estatus = null) =>
        estatus is null ? Ordenes.ToList() : Ordenes.Where(o => estatus.Contains(o.Estatus)).ToList();

    /// <inheritdoc />
    public OrdenServicio? ObtenerPorId(int id) => Ordenes.FirstOrDefault(o => o.Id == id);

    /// <inheritdoc />
    public List<CitaAgendada> ObtenerCitasDelTecnico(int tecnicoId, DateTime fecha) => Ordenes
        .Where(o => o.TecnicoId == tecnicoId && o.Estatus != EstatusOrden.Cancelada
                    && o.FechaInicio < fecha.Date.AddDays(1) && o.FechaFin > fecha.Date)
        .Select(o => new CitaAgendada(o.Id, o.TecnicoId, o.Intervalo, o.Estatus, o.ClienteNombre))
        .ToList();

    /// <inheritdoc />
    public int Insertar(OrdenServicio orden)
    {
        orden.Id = _siguienteId++;
        Ordenes.Add(orden);
        return orden.Id;
    }

    /// <inheritdoc />
    public void Actualizar(OrdenServicio orden)
    {
        Ordenes.RemoveAll(o => o.Id == orden.Id);
        Ordenes.Add(orden);
    }

    /// <inheritdoc />
    public void CambiarEstatus(int id, EstatusOrden estatus, DateTime? fechaCierre) => UltimoCambio = (id, estatus, fechaCierre);

    /// <inheritdoc />
    public List<OrdenServicio> ObtenerCerradas(DateTime desde, DateTime hasta) =>
        Ordenes.Where(o => o.Estatus == EstatusOrden.Finalizada).ToList();

    /// <inheritdoc />
    public List<RenglonCorteCaja> ObtenerCorteCaja(DateTime fecha) => new();
}
