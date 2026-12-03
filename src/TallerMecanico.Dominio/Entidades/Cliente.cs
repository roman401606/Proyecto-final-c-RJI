namespace TallerMecanico.Dominio.Entidades;

/// <summary>
/// Cliente (propietario) del taller. Puede tener uno o varios vehículos asociados.
/// </summary>
public class Cliente : EntidadBase
{
    private string _nombre = string.Empty;
    private string _telefono = string.Empty;

    /// <summary>Nombre completo del cliente. Se guarda sin espacios sobrantes.</summary>
    public string Nombre
    {
        get => _nombre;
        set => _nombre = (value ?? string.Empty).Trim();
    }

    /// <summary>Teléfono de contacto (solo dígitos).</summary>
    public string Telefono
    {
        get => _telefono;
        set => _telefono = new string((value ?? string.Empty).Where(char.IsDigit).ToArray());
    }

    /// <summary>Correo electrónico opcional.</summary>
    public string? Email { get; set; }

    /// <summary>Indica si el cliente cuenta con membresía (obtiene descuento en mano de obra).</summary>
    public bool EsMiembro { get; set; }

    /// <summary>Baja lógica: un cliente inactivo no aparece en las búsquedas normales.</summary>
    public bool Activo { get; set; } = true;

    /// <summary>Fecha en que se registró el cliente.</summary>
    public DateTime FechaRegistro { get; set; } = DateTime.Now;

    /// <summary>Vehículos del cliente (relación uno a muchos).</summary>
    public List<Vehiculo> Vehiculos { get; } = new();

    /// <summary>Texto que se muestra en listas desplegables.</summary>
    /// <returns>Nombre del cliente.</returns>
    public override string ToString() => Nombre;
}
