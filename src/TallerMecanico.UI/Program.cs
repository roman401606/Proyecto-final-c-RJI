using TallerMecanico.Datos;
using TallerMecanico.Dominio.Excepciones;
using TallerMecanico.Servicios.Configuracion;
using TallerMecanico.Servicios.Localizacion;
using TallerMecanico.UI.Comun;
using TallerMecanico.UI.Formularios;

namespace TallerMecanico.UI;

/// <summary>
/// Punto de entrada de la aplicación.
/// </summary>
internal static class Program
{
    /// <summary>
    /// Inicia la aplicación. Argumentos opcionales (los usa el instalador):
    /// <c>--instalar-bd</c> crea la base si no existe y termina;
    /// <c>--recrear-bd</c> la recrea con datos de prueba y termina.
    /// </summary>
    /// <param name="argumentos">Argumentos de línea de comandos.</param>
    /// <returns>Código de salida (0 = correcto).</returns>
    [STAThread]
    private static int Main(string[] argumentos)
    {
        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => Mensajes.MostrarExcepcion(null, e.Exception);

        var configuracion = new ConfiguracionServicio(Path.Combine(AppContext.BaseDirectory, ConfiguracionServicio.NombreArchivo));
        if (!CargarConfiguracion(configuracion))
        {
            return 1;
        }

        Localizador.CambiarIdioma(configuracion.Actual.Idioma);

        if (argumentos.Contains("--instalar-bd") || argumentos.Contains("--recrear-bd"))
        {
            return InstalarBaseDatos(configuracion.Actual.CadenaConexion, argumentos.Contains("--recrear-bd"));
        }

        if (!PrepararBaseDatos(configuracion))
        {
            return 2;
        }

        ServiciosApp.Inicializar(configuracion);
        Application.Run(new FrmPrincipal());
        return 0;
    }

    /// <summary>Carga appsettings.json; si está dañado ofrece restaurarlo.</summary>
    /// <param name="configuracion">Servicio de configuración.</param>
    /// <returns><c>true</c> si hay configuración válida.</returns>
    private static bool CargarConfiguracion(ConfiguracionServicio configuracion)
    {
        try
        {
            configuracion.Cargar();
            return true;
        }
        catch (ReglaNegocioException ex)
        {
            var respuesta = MessageBox.Show(
                $"{Localizador.T(ex.Clave, ex.Argumentos)}\n\n{Localizador.T("Mensaje.RestaurarConfiguracion")}",
                Localizador.T("Titulo.Error"), MessageBoxButtons.YesNo, MessageBoxIcon.Error);
            if (respuesta != DialogResult.Yes)
            {
                return false;
            }

            configuracion.RestaurarPredeterminada();
            return true;
        }
    }

    /// <summary>
    /// Verifica el servidor y la base de datos. Si la base no existe ofrece crearla con datos
    /// de prueba; si el servidor no responde ofrece abrir la configuración.
    /// </summary>
    /// <param name="configuracion">Servicio de configuración.</param>
    /// <returns><c>true</c> si se puede continuar.</returns>
    private static bool PrepararBaseDatos(ConfiguracionServicio configuracion)
    {
        while (true)
        {
            var cadena = configuracion.Actual.CadenaConexion;
            if (!InicializadorBaseDatos.ProbarServidor(cadena, out var error))
            {
                var respuesta = MessageBox.Show(Localizador.T("Mensaje.ServidorNoDisponible", error),
                    Localizador.T("Titulo.Error"), MessageBoxButtons.YesNo, MessageBoxIcon.Error);
                if (respuesta != DialogResult.Yes)
                {
                    return false;
                }

                // Abre la configuración para corregir la cadena de conexión y reintenta.
                ServiciosApp.Inicializar(configuracion);
                using var frmConfiguracion = new FrmConfiguracion();
                frmConfiguracion.ShowDialog();
                continue;
            }

            if (InicializadorBaseDatos.ExisteBaseDatos(cadena))
            {
                return true;
            }

            if (MessageBox.Show(Localizador.T("Mensaje.CrearBaseDatos"), Localizador.T("Titulo.Confirmar"),
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return false;
            }

            try
            {
                Cursor.Current = Cursors.WaitCursor;
                InicializadorBaseDatos.CrearBaseDatos(cadena);
                Cursor.Current = Cursors.Default;
                MessageBox.Show(Localizador.T("Mensaje.BaseDatosCreada"), Localizador.T("Titulo.Informacion"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return true;
            }
            catch (Exception ex)
            {
                Cursor.Current = Cursors.Default;
                MessageBox.Show(Localizador.T("Error.BaseDatos", ex.Message), Localizador.T("Titulo.Error"),
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }
    }

    /// <summary>Modo instalador: crea (o recrea) la base sin abrir la interfaz.</summary>
    /// <param name="cadena">Cadena de conexión.</param>
    /// <param name="recrear">Si se recrea aunque ya exista.</param>
    /// <returns>Código de salida.</returns>
    private static int InstalarBaseDatos(string cadena, bool recrear)
    {
        try
        {
            if (!recrear && InicializadorBaseDatos.ExisteBaseDatos(cadena))
            {
                Console.WriteLine("La base de datos ya existe; no se modificó.");
                return 0;
            }

            InicializadorBaseDatos.CrearBaseDatos(cadena);
            Console.WriteLine("Base de datos creada correctamente.");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 3;
        }
    }
}
