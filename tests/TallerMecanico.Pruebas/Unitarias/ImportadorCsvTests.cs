using TallerMecanico.Dominio.Enumeraciones;
using TallerMecanico.Servicios.Csv;

namespace TallerMecanico.Pruebas.Unitarias;

/// <summary>
/// Pruebas unitarias del algoritmo de auditoría, sanitización y reconciliación CSV.
/// </summary>
[TestClass]
[TestCategory("Unitaria")]
public class ImportadorCsvTests
{
    private static readonly Dictionary<string, decimal> PreciosBd = new(StringComparer.OrdinalIgnoreCase)
    {
        ["SRV-001"] = 350m,
        ["REF-001"] = 180m
    };

    [TestMethod]
    public void Reconciliacion_DecideInsertarActualizarOSinCambios()
    {
        var lineas = new[]
        {
            "Codigo,Descripcion,Tipo,Precio,Existencia",
            "SRV-001,Cambio de aceite,Servicio,350.00,0",
            "REF-001,Aceite 5W-30,Refaccion,195.50,10",
            "REF-099,Filtro nuevo,Refaccion,99,3"
        };

        var resultado = ImportadorCatalogoCsv.AnalizarLineas(lineas, PreciosBd);

        Assert.AreEqual(3, resultado.LineasLeidas);
        Assert.AreEqual(AccionImportacion.SinCambios, resultado.Filas.Single(f => f.Codigo == "SRV-001").Accion);
        var actualizar = resultado.Filas.Single(f => f.Codigo == "REF-001");
        Assert.AreEqual(AccionImportacion.ActualizarPrecio, actualizar.Accion);
        Assert.AreEqual(180m, actualizar.PrecioAnterior);
        Assert.AreEqual(AccionImportacion.Insertar, resultado.Filas.Single(f => f.Codigo == "REF-099").Accion);
        Assert.AreEqual(0, resultado.Errores.Count);
    }

    [TestMethod]
    public void FilasCorruptas_SeRegistranConNumeroDeLineaYNoDetienenLaImportacion()
    {
        var lineas = new[]
        {
            "Codigo,Descripcion,Tipo,Precio",
            "A-1,Valida uno,Servicio,10",
            "A-2,Precio malo,Servicio,abc",
            "A-3,Tipo malo,Herramienta,10",
            ",Sin codigo,Servicio,10",
            "A-5,Negativo,Servicio,-5",
            "A-6,Columnas,Servicio",
            "A-7,Existencia mala,Refaccion,10,diez",
            "A-8,Valida dos,Refaccion,20"
        };

        var resultado = ImportadorCatalogoCsv.AnalizarLineas(lineas, PreciosBd);

        CollectionAssert.AreEqual(new[] { "A-1", "A-8" }, resultado.Filas.Select(f => f.Codigo).ToArray());
        CollectionAssert.AreEqual(new[] { 3, 4, 5, 6, 7, 8 }, resultado.Errores.Select(e => e.NumeroLinea).ToArray());
        Assert.AreEqual("Csv.PrecioInvalido", resultado.Errores[0].Clave);
        Assert.AreEqual("Csv.TipoInvalido", resultado.Errores[1].Clave);
        Assert.AreEqual("Csv.CodigoVacio", resultado.Errores[2].Clave);
        Assert.AreEqual("Csv.PrecioFueraRango", resultado.Errores[3].Clave);
        Assert.AreEqual("Csv.NumeroColumnas", resultado.Errores[4].Clave);
        Assert.AreEqual("Csv.ExistenciaInvalida", resultado.Errores[5].Clave);
        Assert.AreEqual(6, resultado.Descartadas);
    }

    [TestMethod]
    public void CodigosDuplicadosEnArchivo_GananLaUltimaAparicionYGeneranAdvertencia()
    {
        var lineas = new[]
        {
            "X-1,Primero,Servicio,100",
            "X-2,Otro,Servicio,50",
            "x-1,Segundo,Servicio,120"
        };

        var resultado = ImportadorCatalogoCsv.AnalizarLineas(lineas, PreciosBd);

        Assert.AreEqual(2, resultado.Filas.Count);
        var fila = resultado.Filas.Single(f => f.Codigo == "X-1");
        Assert.AreEqual(120m, fila.Precio);
        Assert.AreEqual(3, fila.NumeroLinea);
        var advertencia = resultado.Errores.Single();
        Assert.IsTrue(advertencia.EsAdvertencia);
        Assert.AreEqual("Csv.Duplicado", advertencia.Clave);
        Assert.AreEqual("1", advertencia.Detalle);
        Assert.AreEqual(0, resultado.Descartadas);
    }

    [TestMethod]
    public void Sanitizacion_LimpiaCaracteresInvalidosYNormalizaCodigo()
    {
        var lineas = new[] { " ref 0\t10 ,\"Filtro   de\u0007 cabina®™ <script>\",Refacción,\"$1,250.50\",7" };

        var fila = ImportadorCatalogoCsv.AnalizarLineas(lineas, PreciosBd).Filas.Single();

        Assert.AreEqual("REF010", fila.Codigo);
        Assert.AreEqual("Filtro de cabina script", fila.Descripcion);
        Assert.AreEqual(TipoItem.Refaccion, fila.Tipo);
        Assert.AreEqual(1250.50m, fila.Precio);
        Assert.AreEqual(7, fila.Existencia);
    }

    [TestMethod]
    public void SeparadorPuntoYComa_ConComaDecimal()
    {
        var lineas = new[] { "Codigo;Descripcion;Tipo;Precio;Existencia", "B-1;Bomba de agua;Refaccion;1890,50;6" };

        var fila = ImportadorCatalogoCsv.AnalizarLineas(lineas, PreciosBd).Filas.Single();

        Assert.AreEqual(1890.50m, fila.Precio);
    }

    [TestMethod]
    public void LineasVacias_YEncabezado_SeIgnoran()
    {
        var lineas = new[] { "", "\uFEFFCódigo,Descripción,Tipo,Precio", "   ", "C-1,Algo,S,1", "" };

        var resultado = ImportadorCatalogoCsv.AnalizarLineas(lineas, PreciosBd);

        Assert.AreEqual(1, resultado.LineasLeidas);
        Assert.AreEqual(1, resultado.Filas.Count);
        Assert.AreEqual(TipoItem.Servicio, resultado.Filas[0].Tipo);
    }

    [TestMethod]
    public void ComillasSinCerrar_SeReportanComoError()
    {
        var resultado = ImportadorCatalogoCsv.AnalizarLineas(new[] { "D-1,\"Sin cerrar,Servicio,10" }, PreciosBd);

        Assert.AreEqual("Csv.ComillasSinCerrar", resultado.Errores.Single().Clave);
    }

    [TestMethod]
    public void ArchivoInexistente_LanzaReglaNegocio()
    {
        var importador = new ImportadorCatalogoCsv(null!);

        Assert.ThrowsExactly<Dominio.Excepciones.ReglaNegocioException>(() => importador.AnalizarArchivo(@"C:\no\existe.csv"));
    }
}
