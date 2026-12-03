using TallerMecanico.Dominio.Entidades;
using TallerMecanico.Dominio.Enumeraciones;
using TallerMecanico.Dominio.Registros;

namespace TallerMecanico.Dominio.Interfaces;

/// <summary>
/// Contrato del repositorio de clientes. La capa de servicios depende de esta interfaz y no
/// de SQL Server directamente (inversión de dependencias), lo que permite probarla con dobles.
/// </summary>
public interface IClienteRepositorio
{
    /// <summary>Obtiene los clientes.</summary>
    /// <param name="incluirInactivos">Si es <c>true</c> también devuelve los dados de baja.</param>
    /// <returns>Lista de clientes ordenada por nombre.</returns>
    List<Cliente> ObtenerTodos(bool incluirInactivos = false);

    /// <summary>Busca clientes por nombre, teléfono, correo o placa de alguno de sus vehículos.</summary>
    /// <param name="texto">Texto a buscar.</param>
    /// <param name="incluirInactivos">Incluir clientes dados de baja.</param>
    /// <returns>Clientes que coinciden.</returns>
    List<Cliente> Buscar(string texto, bool incluirInactivos = false);

    /// <summary>Obtiene un cliente por Id.</summary>
    /// <param name="id">Id del cliente.</param>
    /// <returns>El cliente o <c>null</c>.</returns>
    Cliente? ObtenerPorId(int id);

    /// <summary>Inserta un cliente y devuelve su Id.</summary>
    /// <param name="cliente">Cliente a insertar.</param>
    /// <returns>Id generado.</returns>
    int Insertar(Cliente cliente);

    /// <summary>Actualiza un cliente existente.</summary>
    /// <param name="cliente">Cliente con los datos nuevos.</param>
    void Actualizar(Cliente cliente);

    /// <summary>Baja lógica (o reactivación) del cliente y sus vehículos.</summary>
    /// <param name="id">Id del cliente.</param>
    /// <param name="activo">Nuevo estado.</param>
    void CambiarEstado(int id, bool activo);

    /// <summary>Indica si el cliente tiene órdenes registradas.</summary>
    /// <param name="id">Id del cliente.</param>
    /// <returns><c>true</c> si tiene órdenes.</returns>
    bool TieneOrdenes(int id);

    /// <summary>Elimina físicamente al cliente y sus vehículos (solo si no tiene órdenes).</summary>
    /// <param name="id">Id del cliente.</param>
    void EliminarFisico(int id);
}

/// <summary>
/// Contrato del repositorio de vehículos.
/// </summary>
public interface IVehiculoRepositorio
{
    /// <summary>Obtiene los vehículos de un cliente.</summary>
    /// <param name="clienteId">Id del cliente.</param>
    /// <param name="incluirInactivos">Incluir vehículos dados de baja.</param>
    /// <returns>Lista de vehículos.</returns>
    List<Vehiculo> ObtenerPorCliente(int clienteId, bool incluirInactivos = false);

    /// <summary>Obtiene un vehículo por Id.</summary>
    /// <param name="id">Id del vehículo.</param>
    /// <returns>El vehículo o <c>null</c>.</returns>
    Vehiculo? ObtenerPorId(int id);

    /// <summary>Indica si ya existe otro vehículo con la misma placa.</summary>
    /// <param name="placa">Placa a verificar.</param>
    /// <param name="excluirId">Id del vehículo que se está editando (se ignora).</param>
    /// <returns><c>true</c> si la placa ya existe.</returns>
    bool ExistePlaca(string placa, int excluirId = 0);

    /// <summary>Inserta un vehículo y devuelve su Id.</summary>
    /// <param name="vehiculo">Vehículo a insertar.</param>
    /// <returns>Id generado.</returns>
    int Insertar(Vehiculo vehiculo);

    /// <summary>Actualiza un vehículo.</summary>
    /// <param name="vehiculo">Vehículo con los datos nuevos.</param>
    void Actualizar(Vehiculo vehiculo);

    /// <summary>Baja lógica o reactivación del vehículo.</summary>
    /// <param name="id">Id del vehículo.</param>
    /// <param name="activo">Nuevo estado.</param>
    void CambiarEstado(int id, bool activo);
}

/// <summary>
/// Contrato del repositorio de técnicos.
/// </summary>
public interface ITecnicoRepositorio
{
    /// <summary>Obtiene los técnicos.</summary>
    /// <param name="incluirInactivos">Incluir técnicos dados de baja.</param>
    /// <returns>Lista de técnicos.</returns>
    List<Tecnico> ObtenerTodos(bool incluirInactivos = false);

    /// <summary>Inserta un técnico y devuelve su Id.</summary>
    /// <param name="tecnico">Técnico a insertar.</param>
    /// <returns>Id generado.</returns>
    int Insertar(Tecnico tecnico);

    /// <summary>Actualiza un técnico.</summary>
    /// <param name="tecnico">Técnico con los datos nuevos.</param>
    void Actualizar(Tecnico tecnico);

    /// <summary>Baja lógica o reactivación del técnico.</summary>
    /// <param name="id">Id del técnico.</param>
    /// <param name="activo">Nuevo estado.</param>
    void CambiarEstado(int id, bool activo);
}

/// <summary>
/// Contrato del repositorio del catálogo de servicios y refacciones.
/// </summary>
public interface ICatalogoRepositorio
{
    /// <summary>Obtiene los elementos del catálogo.</summary>
    /// <param name="incluirInactivos">Incluir elementos dados de baja.</param>
    /// <returns>Lista ordenada por código.</returns>
    List<ItemCatalogo> ObtenerTodos(bool incluirInactivos = false);

    /// <summary>Busca por código o descripción.</summary>
    /// <param name="texto">Texto a buscar.</param>
    /// <returns>Elementos que coinciden.</returns>
    List<ItemCatalogo> Buscar(string texto);

    /// <summary>Obtiene un elemento por su código.</summary>
    /// <param name="codigo">Código.</param>
    /// <returns>El elemento o <c>null</c>.</returns>
    ItemCatalogo? ObtenerPorCodigo(string codigo);

    /// <summary>
    /// Devuelve un diccionario código → precio de todo el catálogo. Lo usa el algoritmo de
    /// reconciliación CSV para decidir en memoria si inserta o actualiza.
    /// </summary>
    /// <returns>Diccionario sin distinción de mayúsculas.</returns>
    Dictionary<string, decimal> ObtenerPreciosPorCodigo();

    /// <summary>Inserta un elemento y devuelve su Id.</summary>
    /// <param name="item">Elemento a insertar.</param>
    /// <returns>Id generado.</returns>
    int Insertar(ItemCatalogo item);

    /// <summary>Actualiza un elemento.</summary>
    /// <param name="item">Elemento con los datos nuevos.</param>
    void Actualizar(ItemCatalogo item);

    /// <summary>Baja lógica o reactivación.</summary>
    /// <param name="id">Id del elemento.</param>
    /// <param name="activo">Nuevo estado.</param>
    void CambiarEstado(int id, bool activo);

    /// <summary>
    /// Aplica en una sola transacción las inserciones y actualizaciones de precio decididas
    /// por la importación CSV. Si algo falla se revierte todo.
    /// </summary>
    /// <param name="filas">Filas a sincronizar.</param>
    /// <param name="nombreArchivo">Nombre del archivo importado (para la bitácora).</param>
    /// <param name="errores">Número de líneas con error (para la bitácora).</param>
    /// <returns>Conteo de insertados y actualizados.</returns>
    ResultadoSincronizacion SincronizarImportacion(IEnumerable<FilaImportacion> filas, string nombreArchivo, int errores);
}

/// <summary>
/// Contrato del repositorio de órdenes de servicio.
/// </summary>
public interface IOrdenRepositorio
{
    /// <summary>Obtiene órdenes filtrando opcionalmente por estatus.</summary>
    /// <param name="estatus">Estatus a incluir; <c>null</c> o vacío para todos.</param>
    /// <returns>Órdenes con datos de cliente, vehículo y técnico.</returns>
    List<OrdenServicio> Obtener(IEnumerable<EstatusOrden>? estatus = null);

    /// <summary>Obtiene una orden con sus detalles.</summary>
    /// <param name="id">Id de la orden.</param>
    /// <returns>La orden o <c>null</c>.</returns>
    OrdenServicio? ObtenerPorId(int id);

    /// <summary>
    /// Obtiene las citas (no canceladas) del técnico registradas en una fecha determinada.
    /// </summary>
    /// <param name="tecnicoId">Id del técnico.</param>
    /// <param name="fecha">Fecha (se ignora la hora).</param>
    /// <returns>Citas del técnico ese día.</returns>
    List<CitaAgendada> ObtenerCitasDelTecnico(int tecnicoId, DateTime fecha);

    /// <summary>Inserta una orden y sus detalles en una transacción, devolviendo el Id.</summary>
    /// <param name="orden">Orden a insertar.</param>
    /// <returns>Id generado.</returns>
    int Insertar(OrdenServicio orden);

    /// <summary>Actualiza la orden y reemplaza sus detalles en una transacción.</summary>
    /// <param name="orden">Orden con los datos nuevos.</param>
    void Actualizar(OrdenServicio orden);

    /// <summary>
    /// Cambia el estatus de la orden. Al finalizar descuenta del inventario las refacciones
    /// utilizadas, todo dentro de una transacción.
    /// </summary>
    /// <param name="id">Id de la orden.</param>
    /// <param name="estatus">Nuevo estatus.</param>
    /// <param name="fechaCierre">Fecha de cierre (si finaliza o se cancela).</param>
    void CambiarEstatus(int id, EstatusOrden estatus, DateTime? fechaCierre);

    /// <summary>Obtiene las órdenes finalizadas cuya fecha de cierre está en el rango.</summary>
    /// <param name="desde">Fecha inicial (incluida).</param>
    /// <param name="hasta">Fecha final (incluida).</param>
    /// <returns>Órdenes cerradas.</returns>
    List<OrdenServicio> ObtenerCerradas(DateTime desde, DateTime hasta);

    /// <summary>Corte de caja del día agrupado por tipo de servicio.</summary>
    /// <param name="fecha">Día del corte.</param>
    /// <returns>Renglones del corte.</returns>
    List<RenglonCorteCaja> ObtenerCorteCaja(DateTime fecha);
}
