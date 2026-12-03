using TallerMecanico.Dominio.Enumeraciones;

namespace TallerMecanico.Dominio.Entidades;

/// <summary>
/// Elemento del catálogo: un servicio (mano de obra) o una refacción / insumo.
/// </summary>
public class ItemCatalogo : EntidadBase
{
    private string _codigo = string.Empty;

    /// <summary>Código único del elemento (ej. SRV-001, REF-010). Siempre en mayúsculas.</summary>
    public string Codigo
    {
        get => _codigo;
        set => _codigo = (value ?? string.Empty).Trim().ToUpperInvariant();
    }

    /// <summary>Descripción del servicio o refacción.</summary>
    public string Descripcion { get; set; } = string.Empty;

    /// <summary>Tipo: servicio o refacción.</summary>
    public TipoItem Tipo { get; set; }

    /// <summary>Precio unitario antes de impuestos.</summary>
    public decimal Precio { get; set; }

    /// <summary>Existencia en almacén (solo aplica a refacciones).</summary>
    public int Existencia { get; set; }

    /// <summary>Baja lógica del elemento.</summary>
    public bool Activo { get; set; } = true;

    /// <summary>Texto que se muestra en listas desplegables.</summary>
    /// <returns>Código y descripción.</returns>
    public override string ToString() => $"{Codigo} - {Descripcion}";
}
