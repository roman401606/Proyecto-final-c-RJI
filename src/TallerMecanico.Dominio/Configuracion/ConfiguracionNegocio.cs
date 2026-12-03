namespace TallerMecanico.Dominio.Configuracion;

/// <summary>
/// Parámetros del negocio leídos y guardados en <c>appsettings.json</c>.
/// </summary>
public class ConfiguracionNegocio
{
    /// <summary>Nombre comercial que se muestra en la aplicación y reportes.</summary>
    public string NombreComercial { get; set; } = "Taller Mecánico RJI";

    /// <summary>Tasa de impuesto vigente expresada como fracción (0.16 = 16 %).</summary>
    public decimal TasaImpuesto { get; set; } = 0.16m;

    /// <summary>Hora de apertura del taller.</summary>
    public TimeSpan HoraApertura { get; set; } = new(8, 0, 0);

    /// <summary>Hora de cierre del taller.</summary>
    public TimeSpan HoraCierre { get; set; } = new(19, 0, 0);

    /// <summary>Moneda (código ISO, ej. MXN).</summary>
    public string Moneda { get; set; } = "MXN";

    /// <summary>Idioma por defecto de la interfaz ("es" o "en").</summary>
    public string Idioma { get; set; } = "es";

    /// <summary>Cadena de conexión a Microsoft SQL Server.</summary>
    public string CadenaConexion { get; set; } =
        @"Server=(localdb)\MSSQLLocalDB;Database=TallerMecanicoDB;Trusted_Connection=True;TrustServerCertificate=True;";

    /// <summary>Reglas dinámicas que usa el motor de cálculo polimórfico.</summary>
    public ReglasPrecio ReglasPrecio { get; set; } = new();

    /// <summary>
    /// Indica si un horario cae fuera del horario de atención (antes de abrir o después de cerrar).
    /// </summary>
    /// <param name="inicio">Inicio de la cita.</param>
    /// <param name="fin">Fin de la cita.</param>
    /// <returns><c>true</c> si alguna parte del horario está fuera del horario de atención.</returns>
    public bool EstaFueraDeHorario(DateTime inicio, DateTime fin) =>
        inicio.TimeOfDay < HoraApertura
        || fin.Date > inicio.Date
        || fin.TimeOfDay > HoraCierre;
}

/// <summary>
/// Porcentajes usados por las reglas de precio. Todos se expresan como fracción (0.10 = 10 %).
/// </summary>
public class ReglasPrecio
{
    /// <summary>Recargo sobre la mano de obra para servicios urgentes / express.</summary>
    public decimal RecargoUrgente { get; set; } = 0.25m;

    /// <summary>Recargo sobre la mano de obra cuando el trabajo cae fuera del horario.</summary>
    public decimal RecargoFueraHorario { get; set; } = 0.15m;

    /// <summary>Descuento sobre la mano de obra para clientes con membresía.</summary>
    public decimal DescuentoMembresia { get; set; } = 0.10m;

    /// <summary>Porcentaje de la mano de obra que cubre la garantía.</summary>
    public decimal CoberturaGarantia { get; set; } = 1.00m;

    /// <summary>
    /// Descuentos escalonados por volumen de refacciones. Se aplica el nivel más alto alcanzado.
    /// </summary>
    public List<NivelDescuentoVolumen> DescuentosVolumen { get; set; } = new()
    {
        new NivelDescuentoVolumen { CantidadMinima = 5, Porcentaje = 0.05m },
        new NivelDescuentoVolumen { CantidadMinima = 10, Porcentaje = 0.10m },
        new NivelDescuentoVolumen { CantidadMinima = 20, Porcentaje = 0.15m }
    };
}

/// <summary>
/// Nivel (escalón) de descuento por volumen de refacciones.
/// </summary>
public class NivelDescuentoVolumen
{
    /// <summary>Cantidad mínima de piezas de refacción para alcanzar el nivel.</summary>
    public int CantidadMinima { get; set; }

    /// <summary>Porcentaje de descuento sobre el importe de refacciones.</summary>
    public decimal Porcentaje { get; set; }
}
