using TallerMecanico.Dominio.Configuracion;
using TallerMecanico.Dominio.Entidades;
using TallerMecanico.Dominio.Enumeraciones;
using TallerMecanico.Dominio.Registros;

namespace TallerMecanico.Servicios.Calculo;

/// <summary>
/// Datos de entrada del motor de cálculo.
/// </summary>
/// <param name="Lineas">Renglones de la orden.</param>
/// <param name="ClienteEsMiembro">Si el cliente tiene membresía.</param>
/// <param name="Inicio">Inicio programado (para saber si es fuera de horario).</param>
/// <param name="Fin">Fin programado.</param>
/// <param name="Configuracion">Parámetros leídos de appsettings.json.</param>
public sealed record ContextoCalculo(
    IReadOnlyList<DetalleOrden> Lineas,
    bool ClienteEsMiembro,
    DateTime Inicio,
    DateTime Fin,
    ConfiguracionNegocio Configuracion);

/// <summary>
/// Desglose de importes por tipo de renglón, compartido por todas las reglas.
/// </summary>
/// <param name="ManoObra">Importe de servicios (mano de obra).</param>
/// <param name="Refacciones">Importe de refacciones.</param>
/// <param name="PiezasRefaccion">Número total de piezas de refacción.</param>
public sealed record Desglose(decimal ManoObra, decimal Refacciones, int PiezasRefaccion)
{
    /// <summary>Suma de mano de obra y refacciones.</summary>
    public decimal Subtotal => ManoObra + Refacciones;
}

/// <summary>
/// Motor de cálculo polimórfico (patrón Template Method). La clase base define el algoritmo
/// general: desglosar → obtener descuentos → obtener recargos → impuesto → total.
/// Cada subclase redefine qué descuentos y recargos aplican para su tipo de servicio.
/// </summary>
public abstract class CalculadoraServicioBase
{
    /// <summary>Tipo de servicio que atiende la calculadora.</summary>
    public abstract TipoServicio Tipo { get; }

    /// <summary>
    /// Calcula los importes de una orden.
    /// </summary>
    /// <param name="contexto">Datos de entrada.</param>
    /// <returns>Resultado con subtotal, descuentos, recargos, impuesto, total y reglas aplicadas.</returns>
    /// <exception cref="ArgumentNullException">Si el contexto es nulo.</exception>
    public ResultadoCalculo Calcular(ContextoCalculo contexto)
    {
        ArgumentNullException.ThrowIfNull(contexto);

        var desglose = Desglosar(contexto.Lineas);
        var reglas = new List<ReglaAplicada>();

        // 1) Descuentos (montos negativos) y 2) recargos (montos positivos) definidos por la subclase.
        reglas.AddRange(ObtenerDescuentos(desglose, contexto).Where(r => r.Monto != 0));
        reglas.AddRange(ObtenerRecargos(desglose, contexto).Where(r => r.Monto != 0));

        var descuento = -reglas.Where(r => r.Monto < 0).Sum(r => r.Monto);
        var recargo = reglas.Where(r => r.Monto > 0).Sum(r => r.Monto);

        // El descuento nunca puede superar el subtotal (no hay totales negativos).
        descuento = Math.Min(descuento, desglose.Subtotal);

        var baseGravable = desglose.Subtotal - descuento + recargo;
        var impuesto = Redondear(baseGravable * contexto.Configuracion.TasaImpuesto);
        var total = baseGravable + impuesto;

        return new ResultadoCalculo(desglose.Subtotal, descuento, recargo, impuesto, total, reglas);
    }

    /// <summary>
    /// Reglas de descuento. Por defecto: descuento escalonado por volumen de refacciones y
    /// descuento por membresía sobre la mano de obra.
    /// </summary>
    /// <param name="desglose">Importes desglosados.</param>
    /// <param name="contexto">Datos de entrada.</param>
    /// <returns>Reglas de descuento (montos negativos).</returns>
    protected virtual IEnumerable<ReglaAplicada> ObtenerDescuentos(Desglose desglose, ContextoCalculo contexto)
    {
        yield return DescuentoPorVolumen(desglose, contexto.Configuracion.ReglasPrecio);

        if (contexto.ClienteEsMiembro)
        {
            yield return new ReglaAplicada("Regla.Membresia",
                -Redondear(desglose.ManoObra * contexto.Configuracion.ReglasPrecio.DescuentoMembresia));
        }
    }

    /// <summary>
    /// Reglas de recargo. Por defecto: recargo por trabajar fuera del horario de atención.
    /// </summary>
    /// <param name="desglose">Importes desglosados.</param>
    /// <param name="contexto">Datos de entrada.</param>
    /// <returns>Reglas de recargo (montos positivos).</returns>
    protected virtual IEnumerable<ReglaAplicada> ObtenerRecargos(Desglose desglose, ContextoCalculo contexto)
    {
        if (contexto.Configuracion.EstaFueraDeHorario(contexto.Inicio, contexto.Fin))
        {
            yield return new ReglaAplicada("Regla.FueraHorario",
                Redondear(desglose.ManoObra * contexto.Configuracion.ReglasPrecio.RecargoFueraHorario));
        }
    }

    /// <summary>
    /// Algoritmo de descuento escalonado: se busca el nivel más alto cuya cantidad mínima sea
    /// menor o igual al número de piezas de refacción, y se aplica su porcentaje al importe de
    /// refacciones. Ej.: 4 piezas → 0 %, 5 → 5 %, 12 → 10 %, 25 → 15 %.
    /// </summary>
    /// <param name="desglose">Importes desglosados.</param>
    /// <param name="reglas">Reglas de precio.</param>
    /// <returns>Regla aplicada (monto 0 si no alcanza ningún nivel).</returns>
    protected static ReglaAplicada DescuentoPorVolumen(Desglose desglose, ReglasPrecio reglas)
    {
        var nivel = reglas.DescuentosVolumen
            .Where(n => desglose.PiezasRefaccion >= n.CantidadMinima)
            .OrderByDescending(n => n.CantidadMinima)
            .FirstOrDefault();

        var monto = nivel is null ? 0m : Redondear(desglose.Refacciones * nivel.Porcentaje);
        return new ReglaAplicada("Regla.DescuentoVolumen", -monto);
    }

    /// <summary>Redondea a 2 decimales con redondeo comercial (0.005 → 0.01).</summary>
    /// <param name="valor">Valor.</param>
    /// <returns>Valor redondeado.</returns>
    protected static decimal Redondear(decimal valor) => Math.Round(valor, 2, MidpointRounding.AwayFromZero);

    /// <summary>Separa los importes de mano de obra y de refacciones.</summary>
    /// <param name="lineas">Renglones.</param>
    /// <returns>Desglose.</returns>
    private static Desglose Desglosar(IEnumerable<DetalleOrden> lineas)
    {
        decimal manoObra = 0, refacciones = 0;
        var piezas = 0;
        foreach (var linea in lineas)
        {
            if (linea.Tipo == TipoItem.Servicio)
            {
                manoObra += linea.Importe;
            }
            else
            {
                refacciones += linea.Importe;
                piezas += linea.Cantidad;
            }
        }

        return new Desglose(manoObra, refacciones, piezas);
    }
}

/// <summary>
/// Servicio estándar: aplica las reglas por defecto de la clase base.
/// </summary>
public sealed class ServicioEstandar : CalculadoraServicioBase
{
    /// <inheritdoc />
    public override TipoServicio Tipo => TipoServicio.Estandar;
}

/// <summary>
/// Servicio urgente / express: además de las reglas estándar agrega un recargo fijo
/// (configurable) sobre la mano de obra.
/// </summary>
public sealed class ServicioUrgente : CalculadoraServicioBase
{
    /// <inheritdoc />
    public override TipoServicio Tipo => TipoServicio.Urgente;

    /// <inheritdoc />
    protected override IEnumerable<ReglaAplicada> ObtenerRecargos(Desglose desglose, ContextoCalculo contexto)
    {
        foreach (var recargoBase in base.ObtenerRecargos(desglose, contexto))
        {
            yield return recargoBase;
        }

        yield return new ReglaAplicada("Regla.Urgente",
            Redondear(desglose.ManoObra * contexto.Configuracion.ReglasPrecio.RecargoUrgente));
    }
}

/// <summary>
/// Servicio con garantía: la garantía cubre la mano de obra (porcentaje configurable), las
/// refacciones conservan el descuento por volumen y no se cobran recargos.
/// </summary>
public sealed class ServicioGarantia : CalculadoraServicioBase
{
    /// <inheritdoc />
    public override TipoServicio Tipo => TipoServicio.Garantia;

    /// <inheritdoc />
    protected override IEnumerable<ReglaAplicada> ObtenerDescuentos(Desglose desglose, ContextoCalculo contexto)
    {
        var reglas = contexto.Configuracion.ReglasPrecio;
        var cubierto = Redondear(desglose.ManoObra * reglas.CoberturaGarantia);
        yield return new ReglaAplicada("Regla.Garantia", -cubierto);

        yield return DescuentoPorVolumen(desglose, reglas);

        // La membresía solo aplica a la parte de mano de obra que la garantía no cubre.
        if (contexto.ClienteEsMiembro)
        {
            yield return new ReglaAplicada("Regla.Membresia",
                -Redondear((desglose.ManoObra - cubierto) * reglas.DescuentoMembresia));
        }
    }

    /// <inheritdoc />
    protected override IEnumerable<ReglaAplicada> ObtenerRecargos(Desglose desglose, ContextoCalculo contexto) =>
        Enumerable.Empty<ReglaAplicada>();
}

/// <summary>
/// Fábrica que devuelve la calculadora adecuada para cada tipo de servicio.
/// </summary>
public static class FabricaCalculadoras
{
    private static readonly Dictionary<TipoServicio, Func<CalculadoraServicioBase>> Creadores = new()
    {
        [TipoServicio.Estandar] = () => new ServicioEstandar(),
        [TipoServicio.Urgente] = () => new ServicioUrgente(),
        [TipoServicio.Garantia] = () => new ServicioGarantia()
    };

    /// <summary>
    /// Crea la calculadora correspondiente al tipo de servicio.
    /// </summary>
    /// <param name="tipo">Tipo de servicio.</param>
    /// <returns>Instancia de la subclase correspondiente.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Si el tipo no está registrado.</exception>
    public static CalculadoraServicioBase Crear(TipoServicio tipo) =>
        Creadores.TryGetValue(tipo, out var crear)
            ? crear()
            : throw new ArgumentOutOfRangeException(nameof(tipo), tipo, "Tipo de servicio no soportado.");
}
