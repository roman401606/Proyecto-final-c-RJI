using TallerMecanico.Dominio.Entidades;
using TallerMecanico.Dominio.Enumeraciones;
using TallerMecanico.Pruebas.Dobles;
using TallerMecanico.Servicios.Calculo;

namespace TallerMecanico.Pruebas.Unitarias;

/// <summary>
/// Pruebas unitarias del motor de cálculo polimórfico y los descuentos escalonados.
/// </summary>
[TestClass]
[TestCategory("Unitaria")]
public class MotorCalculoTests
{
    /// <summary>Contexto en horario normal (10:00 a 11:00).</summary>
    private static ContextoCalculo Contexto(bool miembro, params DetalleOrden[] lineas) =>
        new(lineas, miembro, Fabricas.Dia.AddHours(10), Fabricas.Dia.AddHours(11), Fabricas.Configuracion());

    [TestMethod]
    public void Estandar_SinDescuentos_CalculaImpuestoYTotal()
    {
        var resultado = new ServicioEstandar().Calcular(Contexto(false, Fabricas.Servicio(1000m)));

        Assert.AreEqual(1000m, resultado.Subtotal);
        Assert.AreEqual(0m, resultado.Descuento);
        Assert.AreEqual(0m, resultado.Recargo);
        Assert.AreEqual(160m, resultado.Impuesto);
        Assert.AreEqual(1160m, resultado.Total);
    }

    [TestMethod]
    public void Estandar_ClienteMiembro_DescuentaDiezPorCientoDeManoObra()
    {
        var resultado = new ServicioEstandar().Calcular(Contexto(true, Fabricas.Servicio(1000m), Fabricas.Refaccion(500m)));

        // La membresía solo aplica a la mano de obra (1000 × 10 % = 100).
        Assert.AreEqual(100m, resultado.Descuento);
        Assert.AreEqual(1400m * 1.16m, resultado.Total);
        Assert.IsTrue(resultado.ReglasAplicadas.Any(r => r.Clave == "Regla.Membresia"));
    }

    [TestMethod]
    [DataRow(4, 0.00)]
    [DataRow(5, 0.05)]
    [DataRow(9, 0.05)]
    [DataRow(10, 0.10)]
    [DataRow(19, 0.10)]
    [DataRow(20, 0.15)]
    [DataRow(50, 0.15)]
    public void DescuentoEscalonado_AplicaElNivelMasAltoAlcanzado(int piezas, double porcentaje)
    {
        var resultado = new ServicioEstandar().Calcular(Contexto(false, Fabricas.Refaccion(100m, piezas)));

        var esperado = Math.Round(piezas * 100m * (decimal)porcentaje, 2);
        Assert.AreEqual(esperado, resultado.Descuento);
    }

    [TestMethod]
    public void Urgente_AgregaRecargoSobreManoObra()
    {
        var resultado = new ServicioUrgente().Calcular(Contexto(false, Fabricas.Servicio(500m), Fabricas.Refaccion(850m)));

        Assert.AreEqual(125m, resultado.Recargo); // 500 × 25 %
        Assert.AreEqual(1711m, resultado.Total);  // (1350 + 125) × 1.16
    }

    [TestMethod]
    public void Estandar_FueraDeHorario_AgregaRecargo()
    {
        var contexto = new ContextoCalculo(new[] { Fabricas.Servicio(1000m) }, false,
            Fabricas.Dia.AddHours(7), Fabricas.Dia.AddHours(8), Fabricas.Configuracion());

        var resultado = new ServicioEstandar().Calcular(contexto);

        Assert.AreEqual(150m, resultado.Recargo); // 1000 × 15 %
    }

    [TestMethod]
    public void Urgente_FueraDeHorario_AcumulaAmbosRecargos()
    {
        var contexto = new ContextoCalculo(new[] { Fabricas.Servicio(1000m) }, false,
            Fabricas.Dia.AddHours(18), Fabricas.Dia.AddHours(20), Fabricas.Configuracion());

        var resultado = new ServicioUrgente().Calcular(contexto);

        Assert.AreEqual(400m, resultado.Recargo); // 25 % + 15 %
        Assert.AreEqual(2, resultado.ReglasAplicadas.Count);
    }

    [TestMethod]
    public void Garantia_CubreManoObraYCobraRefacciones()
    {
        var resultado = new ServicioGarantia().Calcular(Contexto(false, Fabricas.Servicio(600m), Fabricas.Refaccion(320m)));

        Assert.AreEqual(600m, resultado.Descuento);
        Assert.AreEqual(51.20m, resultado.Impuesto);
        Assert.AreEqual(371.20m, resultado.Total);
    }

    [TestMethod]
    public void Garantia_NoAplicaRecargosAunqueSeaFueraDeHorario()
    {
        var contexto = new ContextoCalculo(new[] { Fabricas.Servicio(600m) }, true,
            Fabricas.Dia.AddHours(6), Fabricas.Dia.AddHours(7), Fabricas.Configuracion());

        var resultado = new ServicioGarantia().Calcular(contexto);

        Assert.AreEqual(0m, resultado.Recargo);
        Assert.AreEqual(0m, resultado.Total);
    }

    [TestMethod]
    public void Garantia_CoberturaParcial_MembresiaSoloSobreLoNoCubierto()
    {
        var configuracion = Fabricas.Configuracion();
        configuracion.ReglasPrecio.CoberturaGarantia = 0.50m;
        var contexto = new ContextoCalculo(new[] { Fabricas.Servicio(1000m) }, true,
            Fabricas.Dia.AddHours(10), Fabricas.Dia.AddHours(11), configuracion);

        var resultado = new ServicioGarantia().Calcular(contexto);

        Assert.AreEqual(550m, resultado.Descuento); // 500 cubierto + 10 % de 500
    }

    [TestMethod]
    public void Descuento_NuncaSuperaElSubtotal()
    {
        var configuracion = Fabricas.Configuracion();
        configuracion.ReglasPrecio.DescuentoMembresia = 1m;
        configuracion.ReglasPrecio.CoberturaGarantia = 1m;
        var contexto = new ContextoCalculo(new[] { Fabricas.Servicio(100m) }, true,
            Fabricas.Dia.AddHours(10), Fabricas.Dia.AddHours(11), configuracion);

        var resultado = FabricaCalculadoras.Crear(TipoServicio.Estandar).Calcular(contexto);

        Assert.IsTrue(resultado.Total >= 0);
        Assert.IsTrue(resultado.Descuento <= resultado.Subtotal);
    }

    [TestMethod]
    public void OrdenVacia_TotalCero()
    {
        var resultado = new ServicioEstandar().Calcular(Contexto(true));

        Assert.AreEqual(0m, resultado.Total);
        Assert.AreEqual(0, resultado.ReglasAplicadas.Count);
    }

    [TestMethod]
    public void Redondeo_ComercialADosDecimales()
    {
        var resultado = new ServicioEstandar().Calcular(Contexto(false, Fabricas.Servicio(10.03m)));

        Assert.AreEqual(1.60m, resultado.Impuesto); // 10.03 × 0.16 = 1.6048
    }

    [TestMethod]
    [DataRow(TipoServicio.Estandar, typeof(ServicioEstandar))]
    [DataRow(TipoServicio.Urgente, typeof(ServicioUrgente))]
    [DataRow(TipoServicio.Garantia, typeof(ServicioGarantia))]
    public void Fabrica_DevuelveLaSubclaseCorrecta(TipoServicio tipo, Type esperado)
    {
        CalculadoraServicioBase calculadora = FabricaCalculadoras.Crear(tipo);

        Assert.IsInstanceOfType(calculadora, esperado);
        Assert.AreEqual(tipo, calculadora.Tipo);
    }

    [TestMethod]
    public void Polimorfismo_MismaOrdenDistintoTotalSegunTipo()
    {
        var contexto = Contexto(false, Fabricas.Servicio(1000m));

        var totales = Enum.GetValues<TipoServicio>()
            .Select(t => FabricaCalculadoras.Crear(t).Calcular(contexto).Total)
            .ToList();

        Assert.AreEqual(3, totales.Distinct().Count());
    }

    [TestMethod]
    public void Fabrica_TipoNoSoportado_LanzaExcepcion()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => FabricaCalculadoras.Crear((TipoServicio)99));
    }
}
