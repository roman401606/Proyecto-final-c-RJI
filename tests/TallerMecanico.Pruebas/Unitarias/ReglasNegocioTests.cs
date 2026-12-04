using TallerMecanico.Dominio.Entidades;
using TallerMecanico.Dominio.Enumeraciones;
using TallerMecanico.Dominio.Excepciones;
using TallerMecanico.Pruebas.Dobles;
using TallerMecanico.Servicios.Agenda;
using TallerMecanico.Servicios.Negocio;

namespace TallerMecanico.Pruebas.Unitarias;

/// <summary>
/// Pruebas unitarias de validaciones, encapsulamiento de entidades y reglas de las órdenes.
/// </summary>
[TestClass]
[TestCategory("Unitaria")]
public class ReglasNegocioTests
{
    [TestMethod]
    public void Cliente_Valido_SinErrores()
    {
        var cliente = new Cliente { Nombre = "Juan Pérez", Telefono = "662-123-4567", Email = "juan@correo.com" };

        Assert.AreEqual(0, ClienteServicio.Validar(cliente).Count);
        Assert.AreEqual("6621234567", cliente.Telefono); // el setter deja solo dígitos
    }

    [TestMethod]
    [DataRow("Jo", "6621234567", null, "Error.NombreRequerido")]
    [DataRow("Juan Pérez", "12345", null, "Error.TelefonoInvalido")]
    [DataRow("Juan Pérez", "6621234567", "no-es-correo", "Error.EmailInvalido")]
    public void Cliente_Invalido_DevuelveLaClaveDeError(string nombre, string telefono, string? email, string claveEsperada)
    {
        var cliente = new Cliente { Nombre = nombre, Telefono = telefono, Email = email };

        CollectionAssert.Contains(ClienteServicio.Validar(cliente), claveEsperada);
    }

    [TestMethod]
    public void Vehiculo_PlacaSeNormalizaYValida()
    {
        var vehiculo = new Vehiculo { ClienteId = 1, Placa = " abc 123a ", Marca = "Nissan", Modelo = "Versa", Anio = 2019 };

        Assert.AreEqual("ABC123A", vehiculo.Placa);
        Assert.AreEqual(0, ClienteServicio.ValidarVehiculo(vehiculo).Count);
    }

    [TestMethod]
    [DataRow("AB", 2019, "Error.PlacaInvalida")]
    [DataRow("ABC123", 1900, "Error.AnioInvalido")]
    public void Vehiculo_Invalido(string placa, int anio, string clave)
    {
        var vehiculo = new Vehiculo { ClienteId = 1, Placa = placa, Marca = "X", Modelo = "Y", Anio = anio };

        CollectionAssert.Contains(ClienteServicio.ValidarVehiculo(vehiculo), clave);
    }

    [TestMethod]
    public void ItemCatalogo_CodigoInvalidoYPrecioNegativo()
    {
        var item = new ItemCatalogo { Codigo = "A", Descripcion = "", Precio = -1, Existencia = -2 };

        var errores = CatalogoServicio.Validar(item);

        CollectionAssert.IsSubsetOf(new[] { "Error.CodigoInvalido", "Error.DescripcionRequerida", "Error.PrecioInvalido", "Error.ExistenciaInvalida" }, errores);
    }

    [TestMethod]
    [DataRow(EstatusOrden.Pendiente, EstatusOrden.EnProceso, true)]
    [DataRow(EstatusOrden.Pendiente, EstatusOrden.Cancelada, true)]
    [DataRow(EstatusOrden.Pendiente, EstatusOrden.Finalizada, false)]
    [DataRow(EstatusOrden.EnProceso, EstatusOrden.Finalizada, true)]
    [DataRow(EstatusOrden.Finalizada, EstatusOrden.Cancelada, false)]
    [DataRow(EstatusOrden.Cancelada, EstatusOrden.Pendiente, false)]
    public void Orden_MaquinaDeEstados(EstatusOrden actual, EstatusOrden destino, bool permitido)
    {
        var orden = new OrdenServicio { Estatus = actual };

        Assert.AreEqual(permitido, orden.PuedeCambiarA(destino));
    }

    [TestMethod]
    public void Orden_EstaRetrasada_SoloSiEstaActivaYYaPasoSuFin()
    {
        var orden = new OrdenServicio { FechaInicio = Fabricas.Dia.AddHours(9), FechaFin = Fabricas.Dia.AddHours(10) };

        Assert.IsTrue(orden.EstaRetrasada(Fabricas.Dia.AddHours(11)));
        Assert.IsFalse(orden.EstaRetrasada(Fabricas.Dia.AddHours(9.5)));
        orden.Estatus = EstatusOrden.Finalizada;
        Assert.IsFalse(orden.EstaRetrasada(Fabricas.Dia.AddHours(11)));
    }

    [TestMethod]
    public void Orden_SinDatos_DevuelveTodosLosErrores()
    {
        var errores = GestorOrdenes.Validar(new OrdenServicio());

        CollectionAssert.IsSubsetOf(
            new[] { "Error.ClienteRequerido", "Error.VehiculoRequerido", "Error.TecnicoRequerido", "Error.HorarioInvalido",
                    "Error.DiagnosticoRequerido", "Error.SinDetalles" },
            errores);
    }

    [TestMethod]
    public void Gestor_Guardar_CalculaTotalesYDisparaEvento()
    {
        var (gestor, repositorio) = CrearGestor();
        OrdenServicio? notificada = null;
        gestor.OrdenModificada += (_, e) => notificada = e.Orden;

        var orden = OrdenValida(9, 10);
        orden.ClienteEsMiembro = true;
        var id = gestor.Guardar(orden);

        Assert.AreEqual(1, id);
        Assert.AreEqual(1, repositorio.Ordenes.Count);
        Assert.AreEqual(1324.14m, orden.Total); // mismo caso que la orden 1 de los datos de prueba
        Assert.AreSame(orden, notificada);
    }

    [TestMethod]
    public void Gestor_Guardar_RechazaTraslapeConOtraOrdenDelTecnico()
    {
        var (gestor, _) = CrearGestor();
        gestor.Guardar(OrdenValida(9, 10));

        var excepcion = Assert.ThrowsExactly<ReglaNegocioException>(() => gestor.Guardar(OrdenValida(9.5, 11)));

        Assert.AreEqual("Error.Traslape", excepcion.Clave);
        Assert.AreEqual(1, excepcion.Argumentos[0]);
    }

    [TestMethod]
    public void Gestor_Reprogramar_LaMismaOrdenNoChocaConsigoMisma()
    {
        var (gestor, _) = CrearGestor();
        var orden = OrdenValida(9, 10);
        gestor.Guardar(orden);

        orden.FechaFin = Fabricas.Dia.AddHours(10.5);
        gestor.Guardar(orden);

        Assert.AreEqual(Fabricas.Dia.AddHours(10.5), orden.FechaFin);
    }

    [TestMethod]
    public void Gestor_NoPermiteEditarOrdenCerrada()
    {
        var (gestor, _) = CrearGestor();
        var orden = OrdenValida(9, 10);
        gestor.Guardar(orden);
        orden.Estatus = EstatusOrden.Finalizada;

        var excepcion = Assert.ThrowsExactly<ReglaNegocioException>(() => gestor.Guardar(orden));
        Assert.AreEqual("Error.OrdenCerrada", excepcion.Clave);
    }

    [TestMethod]
    public void Gestor_CambiarEstatus_FinalizarAsignaFechaDeCierre()
    {
        var (gestor, repositorio) = CrearGestor();
        var orden = OrdenValida(9, 10);
        gestor.Guardar(orden);

        gestor.CambiarEstatus(orden, EstatusOrden.EnProceso);
        gestor.CambiarEstatus(orden, EstatusOrden.Finalizada);

        Assert.AreEqual(EstatusOrden.Finalizada, orden.Estatus);
        Assert.IsNotNull(orden.FechaCierre);
        Assert.AreEqual(EstatusOrden.Finalizada, repositorio.UltimoCambio?.Estatus);
    }

    [TestMethod]
    public void Gestor_CambiarEstatus_TransicionInvalidaLanza()
    {
        var (gestor, _) = CrearGestor();
        var orden = OrdenValida(9, 10);
        gestor.Guardar(orden);

        var excepcion = Assert.ThrowsExactly<ReglaNegocioException>(() => gestor.CambiarEstatus(orden, EstatusOrden.Finalizada));
        Assert.AreEqual("Error.TransicionInvalida", excepcion.Clave);
    }

    /// <summary>Crea el gestor con un repositorio en memoria.</summary>
    private static (GestorOrdenes Gestor, OrdenRepositorioEnMemoria Repositorio) CrearGestor()
    {
        var repositorio = new OrdenRepositorioEnMemoria();
        var agenda = new AgendaServicio(repositorio, Fabricas.Configuracion);
        return (new GestorOrdenes(repositorio, agenda, Fabricas.Configuracion), repositorio);
    }

    /// <summary>Orden válida para el técnico 1 en el día de prueba.</summary>
    private static OrdenServicio OrdenValida(double inicio, double fin) => new()
    {
        ClienteId = 1,
        VehiculoId = 1,
        TecnicoId = 1,
        ClienteNombre = "Cliente",
        FechaInicio = Fabricas.Dia.AddHours(inicio),
        FechaFin = Fabricas.Dia.AddHours(fin),
        Diagnostico = "Mantenimiento",
        Detalles = new List<DetalleOrden> { Fabricas.Servicio(350m), Fabricas.Refaccion(180m, 4), Fabricas.Refaccion(150m) }
    };
}
