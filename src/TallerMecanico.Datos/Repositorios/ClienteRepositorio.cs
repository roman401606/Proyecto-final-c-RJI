using Microsoft.Data.SqlClient;
using TallerMecanico.Dominio.Entidades;
using TallerMecanico.Dominio.Interfaces;

namespace TallerMecanico.Datos.Repositorios;

/// <summary>
/// Repositorio de clientes con ADO.NET y consultas parametrizadas.
/// </summary>
public class ClienteRepositorio : RepositorioBase, IClienteRepositorio
{
    private const string ColumnasCliente = "c.Id, c.Nombre, c.Telefono, c.Email, c.EsMiembro, c.Activo, c.FechaRegistro";

    /// <summary>
    /// Crea el repositorio.
    /// </summary>
    /// <param name="cadenaConexion">Cadena de conexión a SQL Server.</param>
    public ClienteRepositorio(string cadenaConexion) : base(cadenaConexion)
    {
    }

    /// <inheritdoc />
    public List<Cliente> ObtenerTodos(bool incluirInactivos = false) => Ejecutar(() =>
    {
        using var conexion = AbrirConexion();
        using var comando = new SqlCommand(
            $"SELECT {ColumnasCliente} FROM dbo.Clientes c WHERE (@todos = 1 OR c.Activo = 1) ORDER BY c.Nombre",
            conexion);
        comando.Parameters.AddWithValue("@todos", incluirInactivos);
        return LeerClientes(comando);
    });

    /// <inheritdoc />
    public List<Cliente> Buscar(string texto, bool incluirInactivos = false) => Ejecutar(() =>
    {
        using var conexion = AbrirConexion();
        using var comando = new SqlCommand(
            $@"SELECT {ColumnasCliente}
               FROM dbo.Clientes c
               WHERE (@todos = 1 OR c.Activo = 1)
                 AND (c.Nombre LIKE @patron OR c.Telefono LIKE @patron OR c.Email LIKE @patron
                      OR EXISTS (SELECT 1 FROM dbo.Vehiculos v WHERE v.ClienteId = c.Id AND v.Placa LIKE @patron))
               ORDER BY c.Nombre",
            conexion);
        comando.Parameters.AddWithValue("@todos", incluirInactivos);
        comando.Parameters.AddWithValue("@patron", PatronLike(texto));
        return LeerClientes(comando);
    });

    /// <inheritdoc />
    public Cliente? ObtenerPorId(int id) => Ejecutar(() =>
    {
        using var conexion = AbrirConexion();
        using var comando = new SqlCommand($"SELECT {ColumnasCliente} FROM dbo.Clientes c WHERE c.Id = @id", conexion);
        comando.Parameters.AddWithValue("@id", id);
        return LeerClientes(comando).FirstOrDefault();
    });

    /// <inheritdoc />
    public int Insertar(Cliente cliente) => Ejecutar(() =>
    {
        using var conexion = AbrirConexion();
        using var comando = new SqlCommand(
            @"INSERT INTO dbo.Clientes (Nombre, Telefono, Email, EsMiembro, Activo)
              OUTPUT INSERTED.Id
              VALUES (@nombre, @telefono, @email, @miembro, @activo)",
            conexion);
        AgregarParametros(comando, cliente);
        cliente.Id = Convert.ToInt32(comando.ExecuteScalar());
        return cliente.Id;
    });

    /// <inheritdoc />
    public void Actualizar(Cliente cliente) => Ejecutar(() =>
    {
        using var conexion = AbrirConexion();
        using var comando = new SqlCommand(
            @"UPDATE dbo.Clientes
              SET Nombre = @nombre, Telefono = @telefono, Email = @email, EsMiembro = @miembro, Activo = @activo
              WHERE Id = @id",
            conexion);
        AgregarParametros(comando, cliente);
        comando.Parameters.AddWithValue("@id", cliente.Id);
        comando.ExecuteNonQuery();
    });

    /// <inheritdoc />
    public void CambiarEstado(int id, bool activo) => Ejecutar(() =>
    {
        using var conexion = AbrirConexion();
        using var transaccion = conexion.BeginTransaction();
        try
        {
            // La baja del cliente se propaga a sus vehículos (operación crítica: transacción).
            using (var comando = new SqlCommand("UPDATE dbo.Clientes SET Activo = @activo WHERE Id = @id", conexion, transaccion))
            {
                comando.Parameters.AddWithValue("@activo", activo);
                comando.Parameters.AddWithValue("@id", id);
                comando.ExecuteNonQuery();
            }

            if (!activo)
            {
                using var comandoVehiculos = new SqlCommand(
                    "UPDATE dbo.Vehiculos SET Activo = 0 WHERE ClienteId = @id", conexion, transaccion);
                comandoVehiculos.Parameters.AddWithValue("@id", id);
                comandoVehiculos.ExecuteNonQuery();
            }

            transaccion.Commit();
        }
        catch
        {
            transaccion.Rollback();
            throw;
        }
    });

    /// <inheritdoc />
    public bool TieneOrdenes(int id) => Ejecutar(() =>
    {
        using var conexion = AbrirConexion();
        using var comando = new SqlCommand("SELECT COUNT(1) FROM dbo.OrdenesServicio WHERE ClienteId = @id", conexion);
        comando.Parameters.AddWithValue("@id", id);
        return Convert.ToInt32(comando.ExecuteScalar()) > 0;
    });

    /// <inheritdoc />
    public void EliminarFisico(int id) => Ejecutar(() =>
    {
        using var conexion = AbrirConexion();
        using var transaccion = conexion.BeginTransaction();
        try
        {
            using (var comandoVehiculos = new SqlCommand("DELETE FROM dbo.Vehiculos WHERE ClienteId = @id", conexion, transaccion))
            {
                comandoVehiculos.Parameters.AddWithValue("@id", id);
                comandoVehiculos.ExecuteNonQuery();
            }

            using (var comando = new SqlCommand("DELETE FROM dbo.Clientes WHERE Id = @id", conexion, transaccion))
            {
                comando.Parameters.AddWithValue("@id", id);
                comando.ExecuteNonQuery();
            }

            transaccion.Commit();
        }
        catch
        {
            transaccion.Rollback();
            throw;
        }
    });

    /// <summary>Agrega los parámetros comunes de inserción y actualización.</summary>
    /// <param name="comando">Comando destino.</param>
    /// <param name="cliente">Cliente origen.</param>
    private static void AgregarParametros(SqlCommand comando, Cliente cliente)
    {
        comando.Parameters.AddWithValue("@nombre", cliente.Nombre);
        comando.Parameters.AddWithValue("@telefono", cliente.Telefono);
        comando.Parameters.AddWithValue("@email", ValorDb(string.IsNullOrWhiteSpace(cliente.Email) ? null : cliente.Email.Trim()));
        comando.Parameters.AddWithValue("@miembro", cliente.EsMiembro);
        comando.Parameters.AddWithValue("@activo", cliente.Activo);
    }

    /// <summary>Ejecuta el comando y mapea cada fila a un <see cref="Cliente"/>.</summary>
    /// <param name="comando">Comando SELECT.</param>
    /// <returns>Lista de clientes.</returns>
    private static List<Cliente> LeerClientes(SqlCommand comando)
    {
        var clientes = new List<Cliente>();
        using var lector = comando.ExecuteReader();
        while (lector.Read())
        {
            clientes.Add(new Cliente
            {
                Id = lector.GetInt32(0),
                Nombre = lector.GetString(1),
                Telefono = lector.GetString(2),
                Email = lector.IsDBNull(3) ? null : lector.GetString(3),
                EsMiembro = lector.GetBoolean(4),
                Activo = lector.GetBoolean(5),
                FechaRegistro = lector.GetDateTime(6)
            });
        }

        return clientes;
    }
}
