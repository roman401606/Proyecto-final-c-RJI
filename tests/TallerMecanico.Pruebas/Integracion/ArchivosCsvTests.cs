using System.Text;
using TallerMecanico.Datos.Repositorios;
using TallerMecanico.Dominio.Entidades;
using TallerMecanico.Dominio.Enumeraciones;
using TallerMecanico.Dominio.Registros;
using TallerMecanico.Servicios.Csv;
using TallerMecanico.Servicios.Localizacion;

namespace TallerMecanico.Pruebas.Integracion;

/// <summary>
/// Pruebas de integración de lectura y escritura de archivos CSV en disco, incluida la
/// importación completa archivo → auditoría → SQL Server.
/// </summary>
[TestClass]
[TestCategory("Integracion")]
public class ArchivosCsvTests
{
    private string _carpeta = string.Empty;

    /// <summary>Carpeta temporal por prueba.</summary>
    [TestInitialize]
    public void Preparar()
    {
        _carpeta = Path.Combine(Path.GetTempPath(), "TallerCsv_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_carpeta);
        Localizador.CambiarIdioma("es");
    }

    /// <summary>Borra la carpeta temporal.</summary>
    [TestCleanup]
    public void Limpiar()
    {
        if (Directory.Exists(_carpeta))
        {
            Directory.Delete(_carpeta, true);
        }
    }

    [TestMethod]
    public void ImportacionCompleta_DesdeArchivoHastaSqlServer()
    {
        BaseDatosPruebas.RequerirServidor();
        var codigo = "CSV-" + Random.Shared.Next(1000, 9999);
        var ruta = Path.Combine(_carpeta, "catalogo.csv");
        File.WriteAllText(ruta,
            "Codigo,Descripcion,Tipo,Precio,Existencia\r\n" +
            $"{codigo},Refacción importada,Refaccion,123.45,9\r\n" +
            "SRV-004,Diagnóstico por computadora,Servicio,480.00,0\r\n" +
            "MAL-1,Precio corrupto,Servicio,doce,0\r\n",
            new UTF8Encoding(true));
        var repositorio = new CatalogoRepositorio(BaseDatosPruebas.CadenaConexion);
        var importador = new ImportadorCatalogoCsv(repositorio);

        var analisis = importador.AnalizarArchivo(ruta);
        var resultado = importador.Sincronizar(analisis, ruta);

        Assert.AreEqual(1, analisis.PorInsertar);
        Assert.AreEqual(1, analisis.PorActualizar);
        Assert.AreEqual(4, analisis.Errores.Single().NumeroLinea);
        Assert.AreEqual(new ResultadoSincronizacion(1, 1), resultado);
        Assert.AreEqual(123.45m, repositorio.ObtenerPorCodigo(codigo)!.Precio);
        Assert.AreEqual("Refacción importada", repositorio.ObtenerPorCodigo(codigo)!.Descripcion);

        // Re-importar el mismo archivo ya no debe generar cambios.
        var segundo = importador.AnalizarArchivo(ruta);
        Assert.AreEqual(2, segundo.SinCambios);
    }

    [TestMethod]
    public void ArchivoDeEjemploDelRepositorio_SeAuditaSinExcepciones()
    {
        var ruta = BuscarArchivoEjemplo("catalogo_actualizacion.csv");
        if (ruta is null)
        {
            Assert.Inconclusive("No se encontró la carpeta ejemplos del repositorio.");
        }

        var lineas = File.ReadAllLines(ruta, Encoding.UTF8);
        var analisis = ImportadorCatalogoCsv.AnalizarLineas(lineas, new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase) { ["SRV-001"] = 350m });

        Assert.IsTrue(analisis.Filas.Count > 0);
        Assert.IsTrue(analisis.Descartadas > 0, "El archivo de ejemplo incluye filas corruptas a propósito.");
        Assert.IsTrue(analisis.Errores.Any(e => e.EsAdvertencia), "El archivo de ejemplo incluye un código duplicado.");
    }

    [TestMethod]
    public void ExportarOrdenesCerradas_GeneraCsvLegibleConEncabezadosTraducidos()
    {
        var ruta = Path.Combine(_carpeta, "ordenes.csv");
        var ordenes = new[]
        {
            new OrdenServicio
            {
                Id = 7, ClienteNombre = "Pérez, Juan", VehiculoDescripcion = "Nissan Versa", TecnicoNombre = "Roberto",
                TipoServicio = TipoServicio.Urgente, Subtotal = 1350m, Recargo = 125m, Impuesto = 236m, Total = 1711m,
                FechaCierre = new DateTime(2026, 11, 28, 12, 30, 0)
            }
        };

        Localizador.CambiarIdioma("en");
        var exportadas = ExportadorCsv.ExportarOrdenesCerradas(ordenes, ruta, Localizador.T);
        var lineas = File.ReadAllLines(ruta, Encoding.UTF8);

        Assert.AreEqual(1, exportadas);
        Assert.AreEqual(2, lineas.Length);
        StringAssert.StartsWith(lineas[0], "Order #,Closing date,Customer");
        var campos = CsvUtilidades.DividirLinea(lineas[1]);
        Assert.AreEqual("Pérez, Juan", campos[2]); // la coma se escapó entre comillas
        Assert.AreEqual("Rush / Express", campos[5]);
        Assert.AreEqual("1711.00", campos[10]);
        CollectionAssert.AreEqual(new byte[] { 0xEF, 0xBB, 0xBF }, File.ReadAllBytes(ruta).Take(3).ToArray(), "Debe llevar BOM para Excel.");
    }

    [TestMethod]
    public void ExportarCorteCaja_IncluyeRenglonDeTotal()
    {
        var ruta = Path.Combine(_carpeta, "corte.csv");
        var renglones = new[]
        {
            new RenglonCorteCaja(TipoServicio.Estandar, 2, 3000m, 100m, 50m, 472m, 3422m),
            new RenglonCorteCaja(TipoServicio.Garantia, 1, 920m, 600m, 0m, 51.2m, 371.2m)
        };

        ExportadorCsv.ExportarCorteCaja(renglones, new DateTime(2026, 11, 28), "Taller RJI", ruta, Localizador.T);
        var lineas = File.ReadAllLines(ruta, Encoding.UTF8);

        Assert.AreEqual(5, lineas.Length);
        StringAssert.StartsWith(lineas[^1], "TOTAL,3,3920.00");
        StringAssert.EndsWith(lineas[^1], "3793.20");
    }

    [TestMethod]
    public void ExportarBitacora_EscribeUnRenglonPorError()
    {
        var ruta = Path.Combine(_carpeta, "bitacora.csv");
        var errores = new[]
        {
            new ErrorImportacion(4, "Csv.PrecioInvalido", "doce", "MAL-1,x,Servicio,doce"),
            new ErrorImportacion(6, "Csv.Duplicado", "2", "A,b,Servicio,1", EsAdvertencia: true)
        };

        ExportadorCsv.ExportarBitacora(errores, ruta, (c, d) => Localizador.T(c, d), Localizador.T);
        var lineas = File.ReadAllLines(ruta, Encoding.UTF8);

        Assert.AreEqual(3, lineas.Length);
        StringAssert.Contains(lineas[1], "Precio no numérico: 'doce'.");
        StringAssert.Contains(lineas[2], "Advertencia");
    }

    /// <summary>Busca un archivo de la carpeta ejemplos subiendo desde la carpeta de salida.</summary>
    private static string? BuscarArchivoEjemplo(string nombre)
    {
        var carpeta = new DirectoryInfo(AppContext.BaseDirectory);
        while (carpeta is not null)
        {
            var ruta = Path.Combine(carpeta.FullName, "ejemplos", nombre);
            if (File.Exists(ruta))
            {
                return ruta;
            }

            carpeta = carpeta.Parent;
        }

        return null;
    }
}
