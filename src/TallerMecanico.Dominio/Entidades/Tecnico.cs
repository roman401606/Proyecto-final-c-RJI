namespace TallerMecanico.Dominio.Entidades;

/// <summary>
/// Técnico / especialista del taller al que se le asignan órdenes de servicio.
/// </summary>
public class Tecnico : EntidadBase
{
    /// <summary>Nombre del técnico.</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Especialidad (motor, frenos, transmisión, etc.).</summary>
    public string Especialidad { get; set; } = string.Empty;

    /// <summary>Baja lógica del técnico.</summary>
    public bool Activo { get; set; } = true;

    /// <summary>Texto que se muestra en listas desplegables.</summary>
    /// <returns>Nombre y especialidad.</returns>
    public override string ToString() => $"{Nombre} - {Especialidad}";
}
