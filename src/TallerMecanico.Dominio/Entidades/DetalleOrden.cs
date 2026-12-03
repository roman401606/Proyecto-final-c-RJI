using TallerMecanico.Dominio.Enumeraciones;

namespace TallerMecanico.Dominio.Entidades;

/// <summary>
/// Renglón de una orden de servicio: un servicio o refacción con cantidad y precio aplicado.
/// </summary>
public class DetalleOrden : EntidadBase
{
    /// <summary>Id de la orden a la que pertenece.</summary>
    public int OrdenId { get; set; }

    /// <summary>Id del elemento del catálogo.</summary>
    public int ItemCatalogoId { get; set; }

    /// <summary>Código del elemento (dato de solo lectura obtenido por JOIN).</summary>
    public string Codigo { get; set; } = string.Empty;

    /// <summary>Descripción del elemento (dato de solo lectura obtenido por JOIN).</summary>
    public string Descripcion { get; set; } = string.Empty;

    /// <summary>Tipo de elemento, necesario para el motor de cálculo.</summary>
    public TipoItem Tipo { get; set; }

    /// <summary>Cantidad aplicada (mayor a cero).</summary>
    public int Cantidad { get; set; } = 1;

    /// <summary>Precio unitario congelado al momento de crear la orden.</summary>
    public decimal PrecioUnitario { get; set; }

    /// <summary>Importe del renglón (cantidad × precio unitario).</summary>
    public decimal Importe => Cantidad * PrecioUnitario;

    /// <summary>
    /// Crea un renglón a partir de un elemento del catálogo.
    /// </summary>
    /// <param name="item">Elemento del catálogo.</param>
    /// <param name="cantidad">Cantidad aplicada.</param>
    /// <returns>Nuevo detalle con el precio vigente del catálogo.</returns>
    public static DetalleOrden DesdeCatalogo(ItemCatalogo item, int cantidad) => new()
    {
        ItemCatalogoId = item.Id,
        Codigo = item.Codigo,
        Descripcion = item.Descripcion,
        Tipo = item.Tipo,
        Cantidad = cantidad,
        PrecioUnitario = item.Precio
    };
}
