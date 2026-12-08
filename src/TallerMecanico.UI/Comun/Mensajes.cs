using TallerMecanico.Dominio.Excepciones;
using TallerMecanico.Servicios.Localizacion;

namespace TallerMecanico.UI.Comun;

/// <summary>
/// Cuadros de diálogo (MessageBox) traducidos al idioma activo.
/// </summary>
public static class Mensajes
{
    /// <summary>Muestra un mensaje informativo.</summary>
    /// <param name="dueno">Ventana dueña.</param>
    /// <param name="clave">Clave del mensaje.</param>
    /// <param name="argumentos">Argumentos de formato.</param>
    public static void Info(IWin32Window? dueno, string clave, params object?[] argumentos) =>
        MessageBox.Show(dueno, Localizador.T(clave, argumentos), Localizador.T("Titulo.Informacion"),
            MessageBoxButtons.OK, MessageBoxIcon.Information);

    /// <summary>Muestra una advertencia.</summary>
    /// <param name="dueno">Ventana dueña.</param>
    /// <param name="clave">Clave del mensaje.</param>
    /// <param name="argumentos">Argumentos de formato.</param>
    public static void Advertencia(IWin32Window? dueno, string clave, params object?[] argumentos) =>
        MessageBox.Show(dueno, Localizador.T(clave, argumentos), Localizador.T("Titulo.Advertencia"),
            MessageBoxButtons.OK, MessageBoxIcon.Warning);

    /// <summary>Muestra un error.</summary>
    /// <param name="dueno">Ventana dueña.</param>
    /// <param name="clave">Clave del mensaje.</param>
    /// <param name="argumentos">Argumentos de formato.</param>
    public static void Error(IWin32Window? dueno, string clave, params object?[] argumentos) =>
        MessageBox.Show(dueno, Localizador.T(clave, argumentos), Localizador.T("Titulo.Error"),
            MessageBoxButtons.OK, MessageBoxIcon.Error);

    /// <summary>Pide confirmación Sí / No.</summary>
    /// <param name="dueno">Ventana dueña.</param>
    /// <param name="clave">Clave del mensaje.</param>
    /// <param name="argumentos">Argumentos de formato.</param>
    /// <returns><c>true</c> si el usuario elige Sí.</returns>
    public static bool Confirmar(IWin32Window? dueno, string clave, params object?[] argumentos) =>
        MessageBox.Show(dueno, Localizador.T(clave, argumentos), Localizador.T("Titulo.Confirmar"),
            MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;

    /// <summary>
    /// Muestra una excepción con el mensaje adecuado según su tipo, sin cerrar la aplicación.
    /// </summary>
    /// <param name="dueno">Ventana dueña.</param>
    /// <param name="excepcion">Excepción capturada.</param>
    public static void MostrarExcepcion(IWin32Window? dueno, Exception excepcion)
    {
        switch (excepcion)
        {
            case ReglaNegocioException regla:
                Advertencia(dueno, regla.Clave, regla.Argumentos);
                break;
            case AccesoDatosException datos:
                Error(dueno, "Error.BaseDatos", datos.Message);
                break;
            case IOException or UnauthorizedAccessException:
                Error(dueno, "Error.Archivo", excepcion.Message);
                break;
            default:
                Error(dueno, "Error.Inesperado", excepcion.Message);
                break;
        }
    }
}
