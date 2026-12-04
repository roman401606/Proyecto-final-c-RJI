using TallerMecanico.Servicios.Csv;

namespace TallerMecanico.Pruebas.Unitarias;

/// <summary>
/// Pruebas unitarias de las utilidades CSV de bajo nivel.
/// </summary>
[TestClass]
[TestCategory("Unitaria")]
public class CsvUtilidadesTests
{
    [TestMethod]
    public void DividirLinea_RespetaComillasYComillasEscapadas()
    {
        var campos = CsvUtilidades.DividirLinea("A,\"Hola, mundo\",\"Dice \"\"hola\"\"\",");

        CollectionAssert.AreEqual(new[] { "A", "Hola, mundo", "Dice \"hola\"", "" }, campos);
    }

    [TestMethod]
    public void DividirLinea_ComillasSinCerrar_Lanza()
    {
        Assert.ThrowsExactly<FormatException>(() => CsvUtilidades.DividirLinea("A,\"B"));
    }

    [TestMethod]
    [DataRow("simple", "simple")]
    [DataRow("con,coma", "\"con,coma\"")]
    [DataRow("con \"comillas\"", "\"con \"\"comillas\"\"\"")]
    public void Escapar_GeneraCamposValidos(string valor, string esperado)
    {
        Assert.AreEqual(esperado, CsvUtilidades.Escapar(valor));
    }

    [TestMethod]
    public void Escapar_YDividir_SonOperacionesInversas()
    {
        var originales = new[] { "a,b", "x\"y", "normal", "" };

        var campos = CsvUtilidades.DividirLinea(CsvUtilidades.UnirLinea(originales));

        CollectionAssert.AreEqual(originales, campos);
    }

    [TestMethod]
    [DataRow("1250.50", 1250.50)]
    [DataRow("$1,250.50", 1250.50)]
    [DataRow("1.250,50", 1250.50)]
    [DataRow("1250,5", 1250.5)]
    [DataRow("1,500", 1500)]
    [DataRow(" 99 ", 99)]
    [DataRow("-15", -15)]
    public void IntentarConvertirDecimal_AceptaFormatosComunes(string texto, double esperado)
    {
        Assert.IsTrue(CsvUtilidades.IntentarConvertirDecimal(texto, out var valor));
        Assert.AreEqual((decimal)esperado, valor);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("abc")]
    [DataRow("$")]
    public void IntentarConvertirDecimal_RechazaTextoNoNumerico(string texto)
    {
        Assert.IsFalse(CsvUtilidades.IntentarConvertirDecimal(texto, out _));
    }

    [TestMethod]
    public void Normalizar_QuitaAcentosYMayusculas()
    {
        Assert.AreEqual("refaccion", CsvUtilidades.Normalizar(" Refacción "));
    }
}
