using Microsoft.Data.SqlClient;
using TallerMecanico.Datos;
using TallerMecanico.Datos.Repositorios;
using TallerMecanico.Dominio.Configuracion;
using TallerMecanico.Dominio.Entidades;
using TallerMecanico.Dominio.Enumeraciones;
using TallerMecanico.Dominio.Excepciones;
using TallerMecanico.Servicios.Agenda;
using TallerMecanico.Servicios.Negocio;

namespace TallerMecanico.Pruebas.Integracion;

/// <summary>
/// Pruebas de integración que verifican la persistencia real en SQL Server
/// (CRUD, transacciones, consultas parametrizadas y algoritmos con datos reales).
/// </summary>
[TestClass]
[TestCategory("Integracion")]
public class RepositoriosSqlTests
{
    private static string Cadena => BaseDatosPruebas.CadenaConexion;

    /// <summary>Omite las pruebas si no hay servidor.</summary>
    [TestInitialize]
    public void Preparar() => BaseDatosPruebas.RequerirServidor();

    [TestMethod]
    public void BaseDatos_ExisteConDatosDePrueba()
    {
        Assert.IsTrue(InicializadorBaseDatos.ExisteBaseDatos(Cadena));
        Assert.IsTrue(new TecnicoRepositorio(Cadena).ObtenerTodos().Count >= 3);
        Assert.IsTrue(new CatalogoRepositorio(Cadena).ObtenerTodos().Count >= 13);
    }

    [TestMethod]
    public void Cliente_CrudCompleto()
    {
        var repositorio = new ClienteRepositorio(Cadena);
        var cliente = new Cliente { Nombre = "Prueba CRUD " + Guid.NewGuid().ToString("N")[..6], Telefono = "6620000001", Email = "crud@prueba.com" };

        var id = repositorio.Insertar(cliente);
        var leido = repositorio.ObtenerPorId(id);
        Assert.IsNotNull(leido);
        Assert.AreEqual(cliente.Nombre, leido.Nombre);

        leido.EsMiembro = true;
        leido.Email = null;
        repositorio.Actualizar(leido);
        var actualizado = repositorio.ObtenerPorId(id)!;
        Assert.IsTrue(actualizado.EsMiembro);
        Assert.IsNull(actualizado.Email);

        repositorio.CambiarEstado(id, false);
        Assert.IsFalse(repositorio.ObtenerTodos().Any(c => c.Id == id));
        Assert.IsTrue(repositorio.ObtenerTodos(incluirInactivos: true).Any(c => c.Id == id));

        repositorio.EliminarFisico(id);
        Assert.IsNull(repositorio.ObtenerPorId(id));
    }

    [TestMethod]
    public void Cliente_BusquedaPorPlacaYComodinesEscapados()
    {
        var repositorio = new ClienteRepositorio(Cadena);

        var porPlaca = repositorio.Buscar("ABC123A");
        var conComodin = repositorio.Buscar("%");

        Assert.AreEqual("Juan Pérez López", porPlaca.Single().Nombre);
        Assert.AreEqual(0, conComodin.Count, "El % del usuario debe tratarse como texto literal.");
    }

    [TestMethod]
    public void Consulta_ParametrizadaNoPermiteInyeccionSql()
    {
        var repositorio = new ClienteRepositorio(Cadena);
        var antes = repositorio.ObtenerTodos(true).Count;

        var resultado = repositorio.Buscar("'; DROP TABLE dbo.Clientes; --");

        Assert.AreEqual(0, resultado.Count);
        Assert.AreEqual(antes, repositorio.ObtenerTodos(true).Count);
    }

    [TestMethod]
    public void Cliente_BajaLogicaPropagaAVehiculos()
    {
        var servicio = new ClienteServicio(new ClienteRepositorio(Cadena), new VehiculoRepositorio(Cadena));
        var cliente = new Cliente { Nombre = "Cliente Con Auto", Telefono = "6620000002" };
        servicio.Guardar(cliente);
        servicio.GuardarVehiculo(new Vehiculo { ClienteId = cliente.Id, Placa = "TST" + Random.Shared.Next(1000, 9999), Marca = "Kia", Modelo = "Rio", Anio = 2022 });

        servicio.DarDeBaja(cliente.Id);

        Assert.AreEqual(0, servicio.ObtenerVehiculos(cliente.Id).Count);
        Assert.AreEqual(1, servicio.ObtenerVehiculos(cliente.Id, incluirInactivos: true).Count);
    }

    [TestMethod]
    public void Vehiculo_PlacaDuplicada_SeRechaza()
    {
        var servicio = new ClienteServicio(new ClienteRepositorio(Cadena), new VehiculoRepositorio(Cadena));

        var excepcion = Assert.ThrowsExactly<ReglaNegocioException>(() =>
            servicio.GuardarVehiculo(new Vehiculo { ClienteId = 2, Placa = "ABC123A", Marca = "X", Modelo = "Y", Anio = 2020 }));

        Assert.AreEqual("Error.PlacaDuplicada", excepcion.Clave);
    }

    [TestMethod]
    public void Cliente_ConOrdenes_NoSePuedeEliminarFisicamente()
    {
        var servicio = new ClienteServicio(new ClienteRepositorio(Cadena), new VehiculoRepositorio(Cadena));

        var excepcion = Assert.ThrowsExactly<ReglaNegocioException>(() => servicio.EliminarDefinitivo(1));

        Assert.AreEqual("Error.ClienteConOrdenes", excepcion.Clave);
    }

    [TestMethod]
    public void Orden_InsertarConDetalles_YLeerConJoins()
    {
        var repositorio = new OrdenRepositorio(Cadena);
        var orden = NuevaOrden(tecnicoId: 1, dias: 40, horaInicio: 9, horaFin: 10);

        var id = repositorio.Insertar(orden);
        var leida = repositorio.ObtenerPorId(id)!;

        Assert.AreEqual(2, leida.Detalles.Count);
        Assert.AreEqual("Juan Pérez López", leida.ClienteNombre);
        StringAssert.Contains(leida.VehiculoDescripcion, "ABC123A");
        Assert.AreEqual(orden.Total, leida.Total);
        Assert.AreEqual(TipoItem.Refaccion, leida.Detalles.Single(d => d.Codigo == "REF-002").Tipo);
    }

    [TestMethod]
    public void Orden_DetalleInvalido_RevierteLaTransaccionCompleta()
    {
        var repositorio = new OrdenRepositorio(Cadena);
        var antes = repositorio.Obtener().Count;
        var orden = NuevaOrden(tecnicoId: 2, dias: 41, horaInicio: 9, horaFin: 10);
        orden.Detalles.Add(new DetalleOrden { ItemCatalogoId = 999_999, Cantidad = 1, PrecioUnitario = 1 }); // FK inválida

        Assert.ThrowsExactly<AccesoDatosException>(() => repositorio.Insertar(orden));

        Assert.AreEqual(antes, repositorio.Obtener().Count, "La orden no debe quedar guardada si falla un detalle.");
        Assert.AreEqual(0, orden.Id);
    }

    [TestMethod]
    public void Orden_Actualizar_ReemplazaDetalles()
    {
        var repositorio = new OrdenRepositorio(Cadena);
        var orden = NuevaOrden(tecnicoId: 3, dias: 42, horaInicio: 9, horaFin: 10);
        repositorio.Insertar(orden);

        orden.Detalles.RemoveAt(1);
        orden.Diagnostico = "Diagnóstico modificado";
        repositorio.Actualizar(orden);
        var leida = repositorio.ObtenerPorId(orden.Id)!;

        Assert.AreEqual(1, leida.Detalles.Count);
        Assert.AreEqual("Diagnóstico modificado", leida.Diagnostico);
    }

    [TestMethod]
    public void Orden_Finalizar_DescuentaInventarioEnTransaccion()
    {
        var ordenes = new OrdenRepositorio(Cadena);
        var catalogo = new CatalogoRepositorio(Cadena);
        var existenciaAntes = catalogo.ObtenerPorCodigo("REF-002")!.Existencia;
        var orden = NuevaOrden(tecnicoId: 1, dias: 43, horaInicio: 9, horaFin: 10);
        ordenes.Insertar(orden);

        ordenes.CambiarEstatus(orden.Id, EstatusOrden.Finalizada, DateTime.Now);

        Assert.AreEqual(existenciaAntes - 2, catalogo.ObtenerPorCodigo("REF-002")!.Existencia);
        Assert.AreEqual(EstatusOrden.Finalizada, ordenes.ObtenerPorId(orden.Id)!.Estatus);
    }

    [TestMethod]
    public void Agenda_ConDatosReales_DetectaTraslapeYPermiteHorarioContiguo()
    {
        var repositorio = new OrdenRepositorio(Cadena);
        repositorio.Insertar(NuevaOrden(tecnicoId: 2, dias: 44, horaInicio: 10, horaFin: 11));
        var agenda = new AgendaServicio(repositorio, () => new ConfiguracionNegocio());
        var dia = DateTime.Today.AddDays(44);

        var traslape = agenda.VerificarDisponibilidad(2, dia.AddHours(10.5), dia.AddHours(11.5));
        var contiguo = agenda.VerificarDisponibilidad(2, dia.AddHours(11), dia.AddHours(12));
        var otroTecnico = agenda.VerificarDisponibilidad(3, dia.AddHours(10.5), dia.AddHours(11.5));

        Assert.IsFalse(traslape.Disponible);
        Assert.IsTrue(contiguo.Disponible);
        Assert.IsTrue(otroTecnico.Disponible);
    }

    [TestMethod]
    public void Gestor_ConSqlServer_GuardaYRechazaTraslape()
    {
        var repositorio = new OrdenRepositorio(Cadena);
        var configuracion = new ConfiguracionNegocio();
        var gestor = new GestorOrdenes(repositorio, new AgendaServicio(repositorio, () => configuracion), () => configuracion);
        var primera = NuevaOrden(tecnicoId: 3, dias: 45, horaInicio: 14, horaFin: 16);

        gestor.Guardar(primera);
        var excepcion = Assert.ThrowsExactly<ReglaNegocioException>(() => gestor.Guardar(NuevaOrden(tecnicoId: 3, dias: 45, horaInicio: 15, horaFin: 17)));

        Assert.IsTrue(primera.Id > 0);
        Assert.AreEqual("Error.Traslape", excepcion.Clave);
    }

    [TestMethod]
    public void DatosDePrueba_TotalesCoincidenConElMotorDeCalculo()
    {
        // Los importes del script SQL se recalculan con el motor polimórfico y deben coincidir.
        var repositorio = new OrdenRepositorio(Cadena);
        var configuracion = new ConfiguracionNegocio();
        var gestor = new GestorOrdenes(repositorio, new AgendaServicio(repositorio, () => configuracion), () => configuracion);

        for (var id = 1; id <= 8; id++)
        {
            var orden = repositorio.ObtenerPorId(id)!;
            var calculo = gestor.Calcular(orden);
            Assert.AreEqual(orden.Total, calculo.Total, $"Orden {id}");
            Assert.AreEqual(orden.Descuento, calculo.Descuento, $"Orden {id}");
            Assert.AreEqual(orden.Recargo, calculo.Recargo, $"Orden {id}");
        }
    }

    [TestMethod]
    public void Reportes_OrdenesCerradasYCorteDeCaja()
    {
        var repositorio = new OrdenRepositorio(Cadena);

        var cerradasAyer = repositorio.ObtenerCerradas(DateTime.Today.AddDays(-1), DateTime.Today.AddDays(-1));
        var corteAyer = repositorio.ObtenerCorteCaja(DateTime.Today.AddDays(-1));

        Assert.AreEqual(2, cerradasAyer.Count);
        Assert.AreEqual(371.20m + 2085.10m, corteAyer.Sum(r => r.Total));
        Assert.AreEqual(2, corteAyer.Count); // estándar y garantía
    }

    [TestMethod]
    public void Catalogo_SincronizarImportacion_InsertaActualizaYRegistraBitacora()
    {
        var repositorio = new CatalogoRepositorio(Cadena);
        var codigoNuevo = "TST-" + Random.Shared.Next(1000, 9999);
        var filas = new[]
        {
            new Dominio.Registros.FilaImportacion(2, codigoNuevo, "Nuevo de prueba", TipoItem.Refaccion, 50m, 5, AccionImportacion.Insertar, null),
            new Dominio.Registros.FilaImportacion(3, "SRV-003", "Alineación", TipoItem.Servicio, 650m, 0, AccionImportacion.ActualizarPrecio, 600m)
        };

        var resultado = repositorio.SincronizarImportacion(filas, "prueba.csv", 1);

        Assert.AreEqual(1, resultado.Insertados);
        Assert.AreEqual(1, resultado.Actualizados);
        Assert.AreEqual(50m, repositorio.ObtenerPorCodigo(codigoNuevo)!.Precio);
        Assert.AreEqual(650m, repositorio.ObtenerPorCodigo("SRV-003")!.Precio);
        Assert.AreEqual(1, ContarBitacora("prueba.csv"));
    }

    [TestMethod]
    public void Catalogo_SincronizacionConError_NoDejaCambiosParciales()
    {
        var repositorio = new CatalogoRepositorio(Cadena);
        var codigo = "TST-R" + Random.Shared.Next(100, 999);
        var filas = new[]
        {
            new Dominio.Registros.FilaImportacion(2, codigo, "Primero", TipoItem.Refaccion, 10m, 1, AccionImportacion.Insertar, null),
            new Dominio.Registros.FilaImportacion(3, "SRV-001", "Duplicado", TipoItem.Servicio, 10m, 1, AccionImportacion.Insertar, null) // viola UNIQUE
        };

        Assert.ThrowsExactly<AccesoDatosException>(() => repositorio.SincronizarImportacion(filas, "fallido.csv", 0));

        Assert.IsNull(repositorio.ObtenerPorCodigo(codigo), "El rollback debe deshacer la primera inserción.");
        Assert.AreEqual(0, ContarBitacora("fallido.csv"));
    }

    /// <summary>Cuenta registros de la bitácora de importación para un archivo.</summary>
    private static int ContarBitacora(string archivo)
    {
        using var conexion = new SqlConnection(Cadena);
        conexion.Open();
        using var comando = new SqlCommand("SELECT COUNT(*) FROM dbo.BitacoraImportacion WHERE Archivo = @archivo", conexion);
        comando.Parameters.AddWithValue("@archivo", archivo);
        return (int)comando.ExecuteScalar()!;
    }

    /// <summary>Crea una orden para el cliente 1 / vehículo 1 en una fecha futura.</summary>
    private static OrdenServicio NuevaOrden(int tecnicoId, int dias, double horaInicio, double horaFin)
    {
        var dia = DateTime.Today.AddDays(dias);
        return new OrdenServicio
        {
            ClienteId = 1,
            VehiculoId = 1,
            TecnicoId = tecnicoId,
            FechaInicio = dia.AddHours(horaInicio),
            FechaFin = dia.AddHours(horaFin),
            Diagnostico = "Orden de prueba de integración",
            TipoServicio = TipoServicio.Estandar,
            Subtotal = 650m,
            Impuesto = 104m,
            Total = 754m,
            Detalles = new List<DetalleOrden>
            {
                new() { ItemCatalogoId = 1, Cantidad = 1, PrecioUnitario = 350m, Tipo = TipoItem.Servicio },
                new() { ItemCatalogoId = 8, Cantidad = 2, PrecioUnitario = 150m, Tipo = TipoItem.Refaccion }
            }
        };
    }
}
