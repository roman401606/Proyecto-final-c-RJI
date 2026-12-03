namespace TallerMecanico.Dominio.Entidades;

/// <summary>
/// Clase base abstracta de todas las entidades persistidas en SQL Server.
/// Centraliza el identificador y la igualdad por Id (herencia y encapsulamiento).
/// </summary>
public abstract class EntidadBase
{
    /// <summary>Identificador único (llave primaria IDENTITY en SQL Server).</summary>
    public int Id { get; set; }

    /// <summary>Indica si la entidad todavía no se ha guardado en la base de datos.</summary>
    public bool EsNueva => Id == 0;

    /// <summary>
    /// Dos entidades del mismo tipo son iguales si comparten el mismo Id (y no son nuevas).
    /// </summary>
    /// <param name="obj">Objeto a comparar.</param>
    /// <returns><c>true</c> si representan el mismo registro.</returns>
    public override bool Equals(object? obj)
    {
        if (obj is not EntidadBase otra || otra.GetType() != GetType())
        {
            return false;
        }

        if (ReferenceEquals(this, otra))
        {
            return true;
        }

        return !EsNueva && Id == otra.Id;
    }

    /// <summary>Código hash basado en el tipo y el Id.</summary>
    /// <returns>Hash de la entidad.</returns>
    public override int GetHashCode() => HashCode.Combine(GetType(), Id);
}
