namespace TallerMecanico.Dominio.Entidades;

/// <summary>
/// Vehículo (sujeto de atención) que pertenece a un cliente.
/// </summary>
public class Vehiculo : EntidadBase
{
    private string _placa = string.Empty;

    /// <summary>Id del cliente propietario (llave foránea).</summary>
    public int ClienteId { get; set; }

    /// <summary>Placa del vehículo, siempre en mayúsculas y sin espacios.</summary>
    public string Placa
    {
        get => _placa;
        set => _placa = (value ?? string.Empty).Trim().ToUpperInvariant().Replace(" ", string.Empty);
    }

    /// <summary>Marca (ej. Nissan).</summary>
    public string Marca { get; set; } = string.Empty;

    /// <summary>Modelo (ej. Versa).</summary>
    public string Modelo { get; set; } = string.Empty;

    /// <summary>Año del modelo.</summary>
    public int Anio { get; set; } = DateTime.Today.Year;

    /// <summary>Color del vehículo (opcional).</summary>
    public string? Color { get; set; }

    /// <summary>Baja lógica del vehículo.</summary>
    public bool Activo { get; set; } = true;

    /// <summary>Descripción corta para mostrar en pantallas y reportes.</summary>
    public string Descripcion => $"{Marca} {Modelo} {Anio} ({Placa})";

    /// <summary>Texto que se muestra en listas desplegables.</summary>
    /// <returns>Descripción del vehículo.</returns>
    public override string ToString() => Descripcion;
}
