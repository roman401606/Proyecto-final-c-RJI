using TallerMecanico.Dominio.Enumeraciones;
using TallerMecanico.Dominio.Registros;

namespace TallerMecanico.Dominio.Entidades;

/// <summary>
/// Orden de servicio: vincula cliente, vehículo, técnico, horario, diagnóstico y los
/// servicios / refacciones aplicados, junto con los importes calculados.
/// </summary>
public class OrdenServicio : EntidadBase
{
    /// <summary>
    /// Transiciones de estatus permitidas. Una orden finalizada o cancelada ya no puede cambiar.
    /// </summary>
    private static readonly Dictionary<EstatusOrden, EstatusOrden[]> TransicionesPermitidas = new()
    {
        [EstatusOrden.Pendiente] = new[] { EstatusOrden.EnProceso, EstatusOrden.Cancelada },
        [EstatusOrden.EnProceso] = new[] { EstatusOrden.Finalizada, EstatusOrden.Cancelada, EstatusOrden.Pendiente },
        [EstatusOrden.Finalizada] = Array.Empty<EstatusOrden>(),
        [EstatusOrden.Cancelada] = Array.Empty<EstatusOrden>()
    };

    /// <summary>Id del cliente.</summary>
    public int ClienteId { get; set; }

    /// <summary>Id del vehículo atendido.</summary>
    public int VehiculoId { get; set; }

    /// <summary>Id del técnico asignado.</summary>
    public int TecnicoId { get; set; }

    /// <summary>Fecha y hora programada de inicio.</summary>
    public DateTime FechaInicio { get; set; }

    /// <summary>Fecha y hora programada de término.</summary>
    public DateTime FechaFin { get; set; }

    /// <summary>Diagnóstico o descripción del problema.</summary>
    public string Diagnostico { get; set; } = string.Empty;

    /// <summary>Tipo de servicio (define la regla de cálculo).</summary>
    public TipoServicio TipoServicio { get; set; } = TipoServicio.Estandar;

    /// <summary>Estatus actual de la orden.</summary>
    public EstatusOrden Estatus { get; set; } = EstatusOrden.Pendiente;

    /// <summary>Suma de importes antes de descuentos y recargos.</summary>
    public decimal Subtotal { get; set; }

    /// <summary>Total de descuentos aplicados.</summary>
    public decimal Descuento { get; set; }

    /// <summary>Total de recargos aplicados.</summary>
    public decimal Recargo { get; set; }

    /// <summary>Impuesto calculado sobre la base gravable.</summary>
    public decimal Impuesto { get; set; }

    /// <summary>Total a cobrar.</summary>
    public decimal Total { get; set; }

    /// <summary>Fecha de creación del registro.</summary>
    public DateTime FechaCreacion { get; set; } = DateTime.Now;

    /// <summary>Fecha en que la orden se finalizó o canceló.</summary>
    public DateTime? FechaCierre { get; set; }

    /// <summary>Nombre del cliente (solo lectura, obtenido por JOIN).</summary>
    public string ClienteNombre { get; set; } = string.Empty;

    /// <summary>Indica si el cliente tiene membresía (solo lectura, obtenido por JOIN).</summary>
    public bool ClienteEsMiembro { get; set; }

    /// <summary>Descripción del vehículo (solo lectura, obtenido por JOIN).</summary>
    public string VehiculoDescripcion { get; set; } = string.Empty;

    /// <summary>Nombre del técnico (solo lectura, obtenido por JOIN).</summary>
    public string TecnicoNombre { get; set; } = string.Empty;

    /// <summary>Renglones de servicios y refacciones.</summary>
    public List<DetalleOrden> Detalles { get; set; } = new();

    /// <summary>Intervalo de tiempo programado de la orden.</summary>
    public IntervaloTiempo Intervalo => new(FechaInicio, FechaFin);

    /// <summary>Indica si la orden sigue activa (pendiente o en proceso).</summary>
    public bool EstaActiva => Estatus is EstatusOrden.Pendiente or EstatusOrden.EnProceso;

    /// <summary>
    /// Indica si la orden está retrasada: sigue activa y su hora de término ya pasó.
    /// </summary>
    /// <param name="ahora">Fecha y hora de referencia.</param>
    /// <returns><c>true</c> si está retrasada.</returns>
    public bool EstaRetrasada(DateTime ahora) => EstaActiva && FechaFin < ahora;

    /// <summary>
    /// Verifica si la orden puede pasar al estatus indicado según la máquina de estados.
    /// </summary>
    /// <param name="nuevoEstatus">Estatus destino.</param>
    /// <returns><c>true</c> si la transición es válida.</returns>
    public bool PuedeCambiarA(EstatusOrden nuevoEstatus) =>
        TransicionesPermitidas.TryGetValue(Estatus, out var destinos) && destinos.Contains(nuevoEstatus);

    /// <summary>
    /// Copia en la orden los importes calculados por el motor de cálculo.
    /// </summary>
    /// <param name="resultado">Resultado del cálculo.</param>
    public void AplicarCalculo(ResultadoCalculo resultado)
    {
        Subtotal = resultado.Subtotal;
        Descuento = resultado.Descuento;
        Recargo = resultado.Recargo;
        Impuesto = resultado.Impuesto;
        Total = resultado.Total;
    }
}
