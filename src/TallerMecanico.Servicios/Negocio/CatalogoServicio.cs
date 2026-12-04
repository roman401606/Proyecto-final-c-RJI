using System.Text.RegularExpressions;
using TallerMecanico.Dominio.Entidades;
using TallerMecanico.Dominio.Excepciones;
using TallerMecanico.Dominio.Interfaces;

namespace TallerMecanico.Servicios.Negocio;

/// <summary>
/// Lógica de negocio del catálogo de servicios y refacciones, y de los técnicos.
/// </summary>
public class CatalogoServicio
{
    private static readonly Regex PatronCodigo = new("^[A-Z0-9_-]{2,20}$", RegexOptions.Compiled);

    private readonly ICatalogoRepositorio _catalogoRepositorio;
    private readonly ITecnicoRepositorio _tecnicoRepositorio;

    /// <summary>
    /// Crea el servicio.
    /// </summary>
    /// <param name="catalogoRepositorio">Repositorio del catálogo.</param>
    /// <param name="tecnicoRepositorio">Repositorio de técnicos.</param>
    public CatalogoServicio(ICatalogoRepositorio catalogoRepositorio, ITecnicoRepositorio tecnicoRepositorio)
    {
        _catalogoRepositorio = catalogoRepositorio;
        _tecnicoRepositorio = tecnicoRepositorio;
    }

    /// <summary>Busca en el catálogo; texto vacío devuelve todo.</summary>
    /// <param name="texto">Texto a buscar.</param>
    /// <param name="incluirInactivos">Incluir elementos dados de baja.</param>
    /// <returns>Elementos encontrados.</returns>
    public List<ItemCatalogo> Buscar(string? texto, bool incluirInactivos = false)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return _catalogoRepositorio.ObtenerTodos(incluirInactivos);
        }

        return _catalogoRepositorio.Buscar(texto)
            .Where(i => incluirInactivos || i.Activo)
            .ToList();
    }

    /// <summary>Elementos activos (para agregar a una orden).</summary>
    /// <returns>Catálogo activo.</returns>
    public List<ItemCatalogo> ObtenerActivos() => _catalogoRepositorio.ObtenerTodos();

    /// <summary>
    /// Valida un elemento del catálogo.
    /// </summary>
    /// <param name="item">Elemento.</param>
    /// <returns>Claves de error.</returns>
    public static List<string> Validar(ItemCatalogo item)
    {
        var errores = new List<string>();
        if (!PatronCodigo.IsMatch(item.Codigo))
        {
            errores.Add("Error.CodigoInvalido");
        }

        if (string.IsNullOrWhiteSpace(item.Descripcion) || item.Descripcion.Length > 150)
        {
            errores.Add("Error.DescripcionRequerida");
        }

        if (item.Precio < 0)
        {
            errores.Add("Error.PrecioInvalido");
        }

        if (item.Existencia < 0)
        {
            errores.Add("Error.ExistenciaInvalida");
        }

        return errores;
    }

    /// <summary>
    /// Inserta o actualiza el elemento verificando que el código sea único.
    /// </summary>
    /// <param name="item">Elemento.</param>
    /// <returns>Id del elemento.</returns>
    /// <exception cref="ReglaNegocioException">Si no es válido o el código ya existe.</exception>
    public int Guardar(ItemCatalogo item)
    {
        ClienteServicio.LanzarSiHayErrores(Validar(item));

        var existente = _catalogoRepositorio.ObtenerPorCodigo(item.Codigo);
        if (existente is not null && existente.Id != item.Id)
        {
            throw new ReglaNegocioException("Error.CodigoDuplicado", item.Codigo);
        }

        if (item.EsNueva)
        {
            return _catalogoRepositorio.Insertar(item);
        }

        _catalogoRepositorio.Actualizar(item);
        return item.Id;
    }

    /// <summary>Baja lógica o reactivación de un elemento.</summary>
    /// <param name="id">Id del elemento.</param>
    /// <param name="activo">Nuevo estado.</param>
    public void CambiarEstado(int id, bool activo) => _catalogoRepositorio.CambiarEstado(id, activo);

    /// <summary>Obtiene los técnicos.</summary>
    /// <param name="incluirInactivos">Incluir dados de baja.</param>
    /// <returns>Técnicos.</returns>
    public List<Tecnico> ObtenerTecnicos(bool incluirInactivos = false) => _tecnicoRepositorio.ObtenerTodos(incluirInactivos);

    /// <summary>
    /// Inserta o actualiza un técnico.
    /// </summary>
    /// <param name="tecnico">Técnico.</param>
    /// <returns>Id del técnico.</returns>
    /// <exception cref="ReglaNegocioException">Si faltan datos.</exception>
    public int GuardarTecnico(Tecnico tecnico)
    {
        if (string.IsNullOrWhiteSpace(tecnico.Nombre) || tecnico.Nombre.Trim().Length < 3)
        {
            throw new ReglaNegocioException("Error.NombreRequerido");
        }

        if (string.IsNullOrWhiteSpace(tecnico.Especialidad))
        {
            throw new ReglaNegocioException("Error.EspecialidadRequerida");
        }

        if (tecnico.EsNueva)
        {
            return _tecnicoRepositorio.Insertar(tecnico);
        }

        _tecnicoRepositorio.Actualizar(tecnico);
        return tecnico.Id;
    }

    /// <summary>Baja lógica o reactivación de un técnico.</summary>
    /// <param name="id">Id.</param>
    /// <param name="activo">Nuevo estado.</param>
    public void CambiarEstadoTecnico(int id, bool activo) => _tecnicoRepositorio.CambiarEstado(id, activo);
}
