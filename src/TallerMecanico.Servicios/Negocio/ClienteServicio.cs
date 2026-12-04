using System.Text.RegularExpressions;
using TallerMecanico.Dominio.Entidades;
using TallerMecanico.Dominio.Excepciones;
using TallerMecanico.Dominio.Interfaces;

namespace TallerMecanico.Servicios.Negocio;

/// <summary>
/// Lógica de negocio de clientes y sus vehículos: validaciones, búsqueda y bajas.
/// </summary>
public class ClienteServicio
{
    private static readonly Regex PatronEmail = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);
    private static readonly Regex PatronPlaca = new("^[A-Z0-9-]{5,10}$", RegexOptions.Compiled);

    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly IVehiculoRepositorio _vehiculoRepositorio;

    /// <summary>
    /// Crea el servicio.
    /// </summary>
    /// <param name="clienteRepositorio">Repositorio de clientes.</param>
    /// <param name="vehiculoRepositorio">Repositorio de vehículos.</param>
    public ClienteServicio(IClienteRepositorio clienteRepositorio, IVehiculoRepositorio vehiculoRepositorio)
    {
        _clienteRepositorio = clienteRepositorio;
        _vehiculoRepositorio = vehiculoRepositorio;
    }

    /// <summary>
    /// Búsqueda en tiempo real: si el texto está vacío devuelve todos.
    /// </summary>
    /// <param name="texto">Texto a buscar.</param>
    /// <param name="incluirInactivos">Incluir clientes dados de baja.</param>
    /// <returns>Clientes encontrados.</returns>
    public List<Cliente> Buscar(string? texto, bool incluirInactivos = false) =>
        string.IsNullOrWhiteSpace(texto)
            ? _clienteRepositorio.ObtenerTodos(incluirInactivos)
            : _clienteRepositorio.Buscar(texto, incluirInactivos);

    /// <summary>Obtiene los clientes activos (para listas desplegables).</summary>
    /// <returns>Clientes activos.</returns>
    public List<Cliente> ObtenerActivos() => _clienteRepositorio.ObtenerTodos();

    /// <summary>Obtiene un cliente por Id.</summary>
    /// <param name="id">Id.</param>
    /// <returns>Cliente o null.</returns>
    public Cliente? ObtenerPorId(int id) => _clienteRepositorio.ObtenerPorId(id);

    /// <summary>
    /// Valida un cliente y devuelve las claves de error.
    /// </summary>
    /// <param name="cliente">Cliente a validar.</param>
    /// <returns>Lista de claves de error.</returns>
    public static List<string> Validar(Cliente cliente)
    {
        var errores = new List<string>();
        if (cliente.Nombre.Length < 3)
        {
            errores.Add("Error.NombreRequerido");
        }
        else if (cliente.Nombre.Length > 100)
        {
            errores.Add("Error.NombreLargo");
        }

        if (cliente.Telefono.Length != 10)
        {
            errores.Add("Error.TelefonoInvalido");
        }

        if (!string.IsNullOrWhiteSpace(cliente.Email) && !PatronEmail.IsMatch(cliente.Email.Trim()))
        {
            errores.Add("Error.EmailInvalido");
        }

        return errores;
    }

    /// <summary>
    /// Inserta o actualiza el cliente después de validarlo.
    /// </summary>
    /// <param name="cliente">Cliente.</param>
    /// <returns>Id del cliente.</returns>
    /// <exception cref="ReglaNegocioException">Si no es válido.</exception>
    public int Guardar(Cliente cliente)
    {
        LanzarSiHayErrores(Validar(cliente));
        if (cliente.EsNueva)
        {
            return _clienteRepositorio.Insertar(cliente);
        }

        _clienteRepositorio.Actualizar(cliente);
        return cliente.Id;
    }

    /// <summary>Baja lógica del cliente (y sus vehículos).</summary>
    /// <param name="id">Id del cliente.</param>
    public void DarDeBaja(int id) => _clienteRepositorio.CambiarEstado(id, false);

    /// <summary>Reactiva un cliente dado de baja.</summary>
    /// <param name="id">Id del cliente.</param>
    public void Reactivar(int id) => _clienteRepositorio.CambiarEstado(id, true);

    /// <summary>
    /// Baja física: solo se permite si el cliente no tiene historial de órdenes.
    /// </summary>
    /// <param name="id">Id del cliente.</param>
    /// <exception cref="ReglaNegocioException">Si tiene órdenes.</exception>
    public void EliminarDefinitivo(int id)
    {
        if (_clienteRepositorio.TieneOrdenes(id))
        {
            throw new ReglaNegocioException("Error.ClienteConOrdenes");
        }

        _clienteRepositorio.EliminarFisico(id);
    }

    /// <summary>Vehículos de un cliente.</summary>
    /// <param name="clienteId">Id del cliente.</param>
    /// <param name="incluirInactivos">Incluir vehículos dados de baja.</param>
    /// <returns>Vehículos.</returns>
    public List<Vehiculo> ObtenerVehiculos(int clienteId, bool incluirInactivos = false) =>
        _vehiculoRepositorio.ObtenerPorCliente(clienteId, incluirInactivos);

    /// <summary>
    /// Valida un vehículo.
    /// </summary>
    /// <param name="vehiculo">Vehículo.</param>
    /// <returns>Claves de error.</returns>
    public static List<string> ValidarVehiculo(Vehiculo vehiculo)
    {
        var errores = new List<string>();
        if (vehiculo.ClienteId <= 0)
        {
            errores.Add("Error.ClienteRequerido");
        }

        if (!PatronPlaca.IsMatch(vehiculo.Placa))
        {
            errores.Add("Error.PlacaInvalida");
        }

        if (string.IsNullOrWhiteSpace(vehiculo.Marca) || string.IsNullOrWhiteSpace(vehiculo.Modelo))
        {
            errores.Add("Error.MarcaModeloRequeridos");
        }

        if (vehiculo.Anio < 1950 || vehiculo.Anio > DateTime.Today.Year + 1)
        {
            errores.Add("Error.AnioInvalido");
        }

        return errores;
    }

    /// <summary>
    /// Inserta o actualiza un vehículo verificando que la placa no esté repetida.
    /// </summary>
    /// <param name="vehiculo">Vehículo.</param>
    /// <returns>Id del vehículo.</returns>
    /// <exception cref="ReglaNegocioException">Si no es válido o la placa ya existe.</exception>
    public int GuardarVehiculo(Vehiculo vehiculo)
    {
        LanzarSiHayErrores(ValidarVehiculo(vehiculo));
        if (_vehiculoRepositorio.ExistePlaca(vehiculo.Placa, vehiculo.Id))
        {
            throw new ReglaNegocioException("Error.PlacaDuplicada", vehiculo.Placa);
        }

        if (vehiculo.EsNueva)
        {
            return _vehiculoRepositorio.Insertar(vehiculo);
        }

        _vehiculoRepositorio.Actualizar(vehiculo);
        return vehiculo.Id;
    }

    /// <summary>Baja lógica de un vehículo.</summary>
    /// <param name="id">Id del vehículo.</param>
    public void DarDeBajaVehiculo(int id) => _vehiculoRepositorio.CambiarEstado(id, false);

    /// <summary>Lanza la primera regla violada.</summary>
    /// <param name="errores">Errores.</param>
    internal static void LanzarSiHayErrores(List<string> errores)
    {
        if (errores.Count > 0)
        {
            throw new ReglaNegocioException(errores[0]);
        }
    }
}
