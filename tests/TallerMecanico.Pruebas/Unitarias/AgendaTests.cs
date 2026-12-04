using TallerMecanico.Dominio.Entidades;
using TallerMecanico.Dominio.Enumeraciones;
using TallerMecanico.Dominio.Excepciones;
using TallerMecanico.Pruebas.Dobles;
using TallerMecanico.Servicios.Agenda;

namespace TallerMecanico.Pruebas.Unitarias;

/// <summary>
/// Pruebas unitarias del algoritmo de validación de no-solapamiento de agenda.
/// </summary>
[TestClass]
[TestCategory("Unitaria")]
public class AgendaTests
{
    private static readonly List<Dominio.Registros.CitaAgendada> Agenda = new()
    {
        Fabricas.Cita(1, 9, 10),
        Fabricas.Cita(2, 12, 13),
        Fabricas.Cita(3, 15, 17)
    };

    [TestMethod]
    [DataRow(10, 12, DisplayName = "Hueco exacto entre citas")]
    [DataRow(8, 9, DisplayName = "Termina justo cuando empieza otra")]
    [DataRow(13, 15, DisplayName = "Empieza justo cuando termina otra")]
    [DataRow(17, 19, DisplayName = "Después de todas")]
    public void SinTraslape_NoHayConflictos(double inicio, double fin)
    {
        var conflictos = AgendaServicio.BuscarTraslapes(Fabricas.Intervalo(inicio, fin), Agenda);

        Assert.AreEqual(0, conflictos.Count);
    }

    [TestMethod]
    [DataRow(9.5, 10.5, 1, DisplayName = "Traslape parcial al final")]
    [DataRow(11.5, 12.5, 2, DisplayName = "Traslape parcial al inicio")]
    [DataRow(15.5, 16, 3, DisplayName = "Contenido dentro de otra cita")]
    [DataRow(14, 18, 3, DisplayName = "Contiene a otra cita")]
    [DataRow(9, 10, 1, DisplayName = "Mismo horario exacto")]
    public void ConTraslape_DetectaLaCitaCorrecta(double inicio, double fin, int ordenEsperada)
    {
        var conflictos = AgendaServicio.BuscarTraslapes(Fabricas.Intervalo(inicio, fin), Agenda);

        Assert.AreEqual(1, conflictos.Count);
        Assert.AreEqual(ordenEsperada, conflictos[0].OrdenId);
    }

    [TestMethod]
    public void IntervaloLargo_DetectaVariosConflictos()
    {
        var conflictos = AgendaServicio.BuscarTraslapes(Fabricas.Intervalo(8, 16), Agenda);

        CollectionAssert.AreEqual(new[] { 1, 2, 3 }, conflictos.Select(c => c.OrdenId).ToArray());
    }

    [TestMethod]
    public void Reprogramacion_IgnoraLaPropiaOrden()
    {
        var conflictos = AgendaServicio.BuscarTraslapes(Fabricas.Intervalo(9, 11), Agenda, ordenExcluidaId: 1);

        Assert.AreEqual(0, conflictos.Count);
    }

    [TestMethod]
    public void CitasCanceladas_NoBloquean()
    {
        var agenda = new[] { Fabricas.Cita(7, 9, 10, EstatusOrden.Cancelada) };

        var conflictos = AgendaServicio.BuscarTraslapes(Fabricas.Intervalo(9, 10), agenda);

        Assert.AreEqual(0, conflictos.Count);
    }

    [TestMethod]
    public void CitasDesordenadas_SeOrdenanAntesDeComparar()
    {
        var desordenadas = Agenda.AsEnumerable().Reverse().ToList();

        var conflictos = AgendaServicio.BuscarTraslapes(Fabricas.Intervalo(12.5, 15.5), desordenadas);

        CollectionAssert.AreEqual(new[] { 2, 3 }, conflictos.Select(c => c.OrdenId).ToArray());
    }

    [TestMethod]
    public void VerificarDisponibilidad_HorarioInvertido_LanzaReglaNegocio()
    {
        var agenda = new AgendaServicio(new OrdenRepositorioEnMemoria(), Fabricas.Configuracion);

        var excepcion = Assert.ThrowsExactly<ReglaNegocioException>(() =>
            agenda.VerificarDisponibilidad(1, Fabricas.Dia.AddHours(11), Fabricas.Dia.AddHours(10)));
        Assert.AreEqual("Error.HorarioInvalido", excepcion.Clave);
    }

    [TestMethod]
    public void VerificarDisponibilidad_ConsultaSoloAlTecnicoIndicado()
    {
        var repositorio = new OrdenRepositorioEnMemoria();
        repositorio.Insertar(new OrdenServicio { TecnicoId = 2, FechaInicio = Fabricas.Dia.AddHours(9), FechaFin = Fabricas.Dia.AddHours(10) });
        var agenda = new AgendaServicio(repositorio, Fabricas.Configuracion);

        var libre = agenda.VerificarDisponibilidad(1, Fabricas.Dia.AddHours(9), Fabricas.Dia.AddHours(10));
        var ocupado = agenda.VerificarDisponibilidad(2, Fabricas.Dia.AddHours(9), Fabricas.Dia.AddHours(10));

        Assert.IsTrue(libre.Disponible);
        Assert.IsFalse(ocupado.Disponible);
    }

    [TestMethod]
    public void VerificarDisponibilidad_IndicaFueraDeHorario()
    {
        var agenda = new AgendaServicio(new OrdenRepositorioEnMemoria(), Fabricas.Configuracion);

        var resultado = agenda.VerificarDisponibilidad(1, Fabricas.Dia.AddHours(18.5), Fabricas.Dia.AddHours(20));

        Assert.IsTrue(resultado.Disponible);
        Assert.IsTrue(resultado.FueraDeHorario);
    }

    [TestMethod]
    public void VerificarDisponibilidad_CitaQueCruzaMedianoche_SeDetecta()
    {
        var repositorio = new OrdenRepositorioEnMemoria();
        repositorio.Insertar(new OrdenServicio { TecnicoId = 1, FechaInicio = Fabricas.Dia.AddHours(22), FechaFin = Fabricas.Dia.AddHours(26) });
        var agenda = new AgendaServicio(repositorio, Fabricas.Configuracion);

        var resultado = agenda.VerificarDisponibilidad(1, Fabricas.Dia.AddDays(1).AddHours(1), Fabricas.Dia.AddDays(1).AddHours(3));

        Assert.IsFalse(resultado.Disponible);
    }
}
