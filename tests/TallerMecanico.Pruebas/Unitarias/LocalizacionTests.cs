using System.Globalization;
using TallerMecanico.Servicios.Localizacion;

namespace TallerMecanico.Pruebas.Unitarias;

/// <summary>
/// Pruebas unitarias de la internacionalización dinámica.
/// </summary>
[TestClass]
[TestCategory("Unitaria")]
public class LocalizacionTests
{
    /// <summary>Deja el idioma en español después de cada prueba.</summary>
    [TestCleanup]
    public void Limpiar() => Localizador.CambiarIdioma("es");

    [TestMethod]
    public void AmbosIdiomas_TienenExactamenteLasMismasClaves()
    {
        var espanol = Traducciones.Textos["es"].Keys.ToHashSet();
        var ingles = Traducciones.Textos["en"].Keys.ToHashSet();

        var faltanEnIngles = espanol.Except(ingles).ToList();
        var faltanEnEspanol = ingles.Except(espanol).ToList();

        Assert.AreEqual(0, faltanEnIngles.Count, "Faltan en inglés: " + string.Join(", ", faltanEnIngles));
        Assert.AreEqual(0, faltanEnEspanol.Count, "Faltan en español: " + string.Join(", ", faltanEnEspanol));
    }

    [TestMethod]
    public void NingunTextoEstaVacio()
    {
        var vacios = Traducciones.Textos.SelectMany(i => i.Value.Where(t => string.IsNullOrWhiteSpace(t.Value)).Select(t => $"{i.Key}:{t.Key}")).ToList();

        Assert.AreEqual(0, vacios.Count, string.Join(", ", vacios));
    }

    [TestMethod]
    public void CambiarIdioma_DisparaEventoYTraduce()
    {
        IdiomaCambiadoEventArgs? argumentos = null;
        void Manejador(object? s, IdiomaCambiadoEventArgs e) => argumentos = e;
        Localizador.CambiarIdioma("es");
        Localizador.IdiomaCambiado += Manejador;
        try
        {
            Localizador.CambiarIdioma("en");

            Assert.IsNotNull(argumentos);
            Assert.AreEqual("es", argumentos.IdiomaAnterior);
            Assert.AreEqual("en", argumentos.IdiomaNuevo);
            Assert.AreEqual("Save (Ctrl+S)", Localizador.T("btnGuardarCliente"));
            Assert.AreEqual("en-US", CultureInfo.CurrentCulture.Name);
        }
        finally
        {
            Localizador.IdiomaCambiado -= Manejador;
        }
    }

    [TestMethod]
    public void CambiarAlMismoIdioma_NoDisparaEvento()
    {
        Localizador.CambiarIdioma("es");
        var veces = 0;
        void Manejador(object? s, IdiomaCambiadoEventArgs e) => veces++;
        Localizador.IdiomaCambiado += Manejador;

        Localizador.CambiarIdioma("es");
        Localizador.IdiomaCambiado -= Manejador;

        Assert.AreEqual(0, veces);
    }

    [TestMethod]
    public void TraduccionConArgumentos_TraduceTambienLosArgumentosQueSonClaves()
    {
        Localizador.CambiarIdioma("en");

        var texto = Localizador.T("Error.TransicionInvalida", "Estatus.Finalizada", "Estatus.Pendiente");

        Assert.AreEqual("An order cannot go from “Completed” to “Pending”.", texto);
    }

    [TestMethod]
    public void ClaveInexistente_DevuelveLaMismaClave()
    {
        Assert.AreEqual("No.Existe", Localizador.T("No.Existe"));
    }

    [TestMethod]
    public void IdiomaNoSoportado_Lanza()
    {
        Assert.ThrowsExactly<ArgumentException>(() => Localizador.CambiarIdioma("fr"));
    }
}
