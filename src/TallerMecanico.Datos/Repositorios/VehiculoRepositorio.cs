using Microsoft.Data.SqlClient;
using TallerMecanico.Dominio.Entidades;
using TallerMecanico.Dominio.Interfaces;

namespace TallerMecanico.Datos.Repositorios;

/// <summary>
/// Repositorio de vehículos con ADO.NET y consultas parametrizadas.
/// </summary>
public class VehiculoRepositorio : RepositorioBase, IVehiculoRepositorio
{
    private const string Columnas = "Id, ClienteId, Placa, Marca, Modelo, Anio, Color, Activo";

    /// <summary>
    /// Crea el repositorio.
    /// </summary>
    /// <param name="cadenaConexion">Cadena de conexión a SQL Server.</param>
    public VehiculoRepositorio(string cadenaConexion) : base(cadenaConexion)
    {
    }

    /// <inheritdoc />
    public List<Vehiculo> ObtenerPorCliente(int clienteId, bool incluirInactivos = false) => Ejecutar(() =>
    {
        using var conexion = AbrirConexion();
        using var comando = new SqlCommand(
            $"SELECT {Columnas} FROM dbo.Vehiculos WHERE ClienteId = @cliente AND (@todos = 1 OR Activo = 1) ORDER BY Marca, Modelo",
            conexion);
        comando.Parameters.AddWithValue("@cliente", clienteId);
        comando.Parameters.AddWithValue("@todos", incluirInactivos);
        return LeerVehiculos(comando);
    });

    /// <inheritdoc />
    public Vehiculo? ObtenerPorId(int id) => Ejecutar(() =>
    {
        using var conexion = AbrirConexion();
        using var comando = new SqlCommand($"SELECT {Columnas} FROM dbo.Vehiculos WHERE Id = @id", conexion);
        comando.Parameters.AddWithValue("@id", id);
        return LeerVehiculos(comando).FirstOrDefault();
    });

    /// <inheritdoc />
    public bool ExistePlaca(string placa, int excluirId = 0) => Ejecutar(() =>
    {
        using var conexion = AbrirConexion();
        using var comando = new SqlCommand("SELECT COUNT(1) FROM dbo.Vehiculos WHERE Placa = @placa AND Id <> @id", conexion);
        comando.Parameters.AddWithValue("@placa", placa);
        comando.Parameters.AddWithValue("@id", excluirId);
        return Convert.ToInt32(comando.ExecuteScalar()) > 0;
    });

    /// <inheritdoc />
    public int Insertar(Vehiculo vehiculo) => Ejecutar(() =>
    {
        using var conexion = AbrirConexion();
        using var comando = new SqlCommand(
            @"INSERT INTO dbo.Vehiculos (ClienteId, Placa, Marca, Modelo, Anio, Color, Activo)
              OUTPUT INSERTED.Id
              VALUES (@cliente, @placa, @marca, @modelo, @anio, @color, @activo)",
            conexion);
        AgregarParametros(comando, vehiculo);
        vehiculo.Id = Convert.ToInt32(comando.ExecuteScalar());
        return vehiculo.Id;
    });

    /// <inheritdoc />
    public void Actualizar(Vehiculo vehiculo) => Ejecutar(() =>
    {
        using var conexion = AbrirConexion();
        using var comando = new SqlCommand(
            @"UPDATE dbo.Vehiculos
              SET ClienteId = @cliente, Placa = @placa, Marca = @marca, Modelo = @modelo,
                  Anio = @anio, Color = @color, Activo = @activo
              WHERE Id = @id",
            conexion);
        AgregarParametros(comando, vehiculo);
        comando.Parameters.AddWithValue("@id", vehiculo.Id);
        comando.ExecuteNonQuery();
    });

    /// <inheritdoc />
    public void CambiarEstado(int id, bool activo) => Ejecutar(() =>
    {
        using var conexion = AbrirConexion();
        using var comando = new SqlCommand("UPDATE dbo.Vehiculos SET Activo = @activo WHERE Id = @id", conexion);
        comando.Parameters.AddWithValue("@activo", activo);
        comando.Parameters.AddWithValue("@id", id);
        comando.ExecuteNonQuery();
    });

    /// <summary>Agrega los parámetros comunes.</summary>
    /// <param name="comando">Comando destino.</param>
    /// <param name="vehiculo">Vehículo origen.</param>
    private static void AgregarParametros(SqlCommand comando, Vehiculo vehiculo)
    {
        comando.Parameters.AddWithValue("@cliente", vehiculo.ClienteId);
        comando.Parameters.AddWithValue("@placa", vehiculo.Placa);
        comando.Parameters.AddWithValue("@marca", vehiculo.Marca.Trim());
        comando.Parameters.AddWithValue("@modelo", vehiculo.Modelo.Trim());
        comando.Parameters.AddWithValue("@anio", vehiculo.Anio);
        comando.Parameters.AddWithValue("@color", ValorDb(string.IsNullOrWhiteSpace(vehiculo.Color) ? null : vehiculo.Color.Trim()));
        comando.Parameters.AddWithValue("@activo", vehiculo.Activo);
    }

    /// <summary>Mapea las filas a vehículos.</summary>
    /// <param name="comando">Comando SELECT.</param>
    /// <returns>Lista de vehículos.</returns>
    private static List<Vehiculo> LeerVehiculos(SqlCommand comando)
    {
        var vehiculos = new List<Vehiculo>();
        using var lector = comando.ExecuteReader();
        while (lector.Read())
        {
            vehiculos.Add(new Vehiculo
            {
                Id = lector.GetInt32(0),
                ClienteId = lector.GetInt32(1),
                Placa = lector.GetString(2),
                Marca = lector.GetString(3),
                Modelo = lector.GetString(4),
                Anio = lector.GetInt32(5),
                Color = lector.IsDBNull(6) ? null : lector.GetString(6),
                Activo = lector.GetBoolean(7)
            });
        }

        return vehiculos;
    }
}
