using TallerMecanico.Dominio.Enumeraciones;

namespace TallerMecanico.UI.Comun;

/// <summary>
/// Paleta de colores y fuentes de la aplicación (ergonomía visual consistente).
/// </summary>
public static class Tema
{
    /// <summary>Color principal (barra de navegación, botones primarios).</summary>
    public static readonly Color Primario = Color.FromArgb(31, 78, 121);

    /// <summary>Color principal al pasar el mouse.</summary>
    public static readonly Color PrimarioClaro = Color.FromArgb(46, 104, 158);

    /// <summary>Fondo general de los formularios.</summary>
    public static readonly Color Fondo = Color.FromArgb(244, 246, 249);

    /// <summary>Fondo de paneles y tarjetas.</summary>
    public static readonly Color Panel = Color.White;

    /// <summary>Texto secundario.</summary>
    public static readonly Color TextoSecundario = Color.FromArgb(90, 98, 110);

    /// <summary>Color de peligro (eliminar, retrasos).</summary>
    public static readonly Color Peligro = Color.FromArgb(192, 57, 43);

    /// <summary>Fuente base.</summary>
    public static readonly Font FuenteBase = new("Segoe UI", 10F);

    /// <summary>Fuente base en negrita (se reutiliza para no crear objetos GDI en cada celda).</summary>
    public static readonly Font FuenteNegrita = new("Segoe UI", 10F, FontStyle.Bold);

    /// <summary>Fuente de títulos.</summary>
    public static readonly Font FuenteTitulo = new("Segoe UI Semibold", 16F);

    /// <summary>Fuente de subtítulos.</summary>
    public static readonly Font FuenteSubtitulo = new("Segoe UI Semibold", 11F);

    /// <summary>Fuente de cifras grandes (KPIs y total).</summary>
    public static readonly Font FuenteCifra = new("Segoe UI", 20F, FontStyle.Bold);

    /// <summary>Fondo de fila de orden retrasada.</summary>
    public static readonly Color FilaRetrasada = Color.FromArgb(250, 210, 207);

    /// <summary>
    /// Color de fondo de una fila según el estatus de la orden (código de colores del tablero).
    /// </summary>
    /// <param name="estatus">Estatus.</param>
    /// <returns>Color de fondo.</returns>
    public static Color ColorEstatus(EstatusOrden estatus) => estatus switch
    {
        EstatusOrden.Pendiente => Color.FromArgb(255, 243, 205),
        EstatusOrden.EnProceso => Color.FromArgb(207, 226, 255),
        EstatusOrden.Finalizada => Color.FromArgb(209, 231, 221),
        EstatusOrden.Cancelada => Color.FromArgb(226, 227, 229),
        _ => Color.White
    };

    /// <summary>
    /// Color de la acción de importación en la vista previa del CSV.
    /// </summary>
    /// <param name="accion">Acción.</param>
    /// <returns>Color de fondo.</returns>
    public static Color ColorAccion(AccionImportacion accion) => accion switch
    {
        AccionImportacion.Insertar => Color.FromArgb(209, 231, 221),
        AccionImportacion.ActualizarPrecio => Color.FromArgb(255, 243, 205),
        _ => Color.White
    };
}
