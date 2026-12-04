using TallerMecanico.Dominio.Excepciones;
using TallerMecanico.Servicios.Configuracion;

namespace TallerMecanico.Pruebas.Integracion;

/// <summary>
/// Pruebas de integración de lectura / escritura del archivo appsettings.json en disco.
/// </summary>
[TestClass]
[TestCategory("Integracion")]
public class ConfiguracionJsonTests
{
    private string _carpeta = string.Empty;

    /// <summary>Crea una carpeta temporal por prueba.</summary>
    [TestInitialize]
    public void Preparar()
    {
        _carpeta = Path.Combine(Path.GetTempPath(), "TallerPruebas_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_carpeta);
    }

    /// <summary>Elimina la carpeta temporal.</summary>
    [TestCleanup]
    public void Limpiar()
    {
        if (Directory.Exists(_carpeta))
        {
            Directory.Delete(_carpeta, true);
        }
    }

    [TestMethod]
    public void ArchivoInexistente_SeCreaConValoresPorDefecto()
    {
        var ruta = Path.Combine(_carpeta, "appsettings.json");
        var servicio = new ConfiguracionServicio(ruta);

        var configuracion = servicio.Cargar();

        Assert.IsTrue(File.Exists(ruta));
        Assert.AreEqual(0.16m, configuracion.TasaImpuesto);
        Assert.AreEqual(3, configuracion.ReglasPrecio.DescuentosVolumen.Count);
    }

    [TestMethod]
    public void GuardarYCargar_ConservaTodosLosValores()
    {
        var ruta = Path.Combine(_carpeta, "appsettings.json");
        var servicio = new ConfiguracionServicio(ruta);
        var configuracion = servicio.Cargar();
        configuracion.NombreComercial = "Taller Ñandú & Cía";
        configuracion.TasaImpuesto = 0.08m;
        configuracion.HoraApertura = new TimeSpan(7, 30, 0);
        configuracion.Idioma = "en";
        configuracion.ReglasPrecio.RecargoUrgente = 0.30m;
        var eventoDisparado = false;
        servicio.ConfiguracionGuardada += (_, _) => eventoDisparado = true;

        servicio.Guardar(configuracion);
        var leida = new ConfiguracionServicio(ruta).Cargar();

        Assert.IsTrue(eventoDisparado);
        Assert.AreEqual("Taller Ñandú & Cía", leida.NombreComercial);
        Assert.AreEqual(0.08m, leida.TasaImpuesto);
        Assert.AreEqual(new TimeSpan(7, 30, 0), leida.HoraApertura);
        Assert.AreEqual("en", leida.Idioma);
        Assert.AreEqual(0.30m, leida.ReglasPrecio.RecargoUrgente);
        StringAssert.Contains(File.ReadAllText(ruta), "Ñandú"); // el JSON se guarda legible (sin Ñ)
    }

    [TestMethod]
    public void JsonDanado_LanzaReglaNegocio()
    {
        var ruta = Path.Combine(_carpeta, "appsettings.json");
        File.WriteAllText(ruta, "{ \"NombreComercial\": ");

        var excepcion = Assert.ThrowsExactly<ReglaNegocioException>(() => new ConfiguracionServicio(ruta).Cargar());
        Assert.AreEqual("Error.ConfiguracionDanada", excepcion.Clave);
    }

    [TestMethod]
    public void ValoresInvalidos_NoSeGuardan()
    {
        var ruta = Path.Combine(_carpeta, "appsettings.json");
        var servicio = new ConfiguracionServicio(ruta);
        var configuracion = servicio.Cargar();
        configuracion.HoraCierre = new TimeSpan(6, 0, 0);

        var excepcion = Assert.ThrowsExactly<ReglaNegocioException>(() => servicio.Guardar(configuracion));
        Assert.AreEqual("Error.HorarioNegocioInvalido", excepcion.Clave);
    }

    [TestMethod]
    public void ArchivoDePruebas_EsValido()
    {
        // El archivo de configuración de las pruebas de integración debe leerse sin errores.
        var ruta = Path.Combine(AppContext.BaseDirectory, BaseDatosPruebas.ArchivoConfiguracion);
        Assert.IsTrue(File.Exists(ruta), "No se copió appsettings.pruebas.json a la carpeta de salida.");

        var configuracion = new ConfiguracionServicio(ruta).Cargar();

        Assert.AreEqual(0, ConfiguracionServicio.Validar(configuracion).Count);
    }
}
