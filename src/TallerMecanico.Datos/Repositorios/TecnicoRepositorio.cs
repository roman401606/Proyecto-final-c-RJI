using Microsoft.Data.SqlClient;
using TallerMecanico.Dominio.Entidades;
using TallerMecanico.Dominio.Interfaces;

namespace TallerMecanico.Datos.Repositorios;

/// <summary>
/// Repositorio de técnicos con ADO.NET y consultas parametrizadas.
/// </summary>
public class TecnicoRepositorio : RepositorioBase, ITecnicoRepositorio
{
    /// <summary>
    /// Crea el repositorio.
    /// </summary>
    /// <param name="cadenaConexion">Cadena de conexión a SQL Server.</param>
    public TecnicoRepositorio(string cadenaConexion) : base(cadenaConexion)
    {
    }

    /// <inheritdoc />
    public List<Tecnico> ObtenerTodos(bool incluirInactivos = false) => Ejecutar(() =>
    {
        using var conexion = AbrirConexion();
        using var comando = new SqlCommand(
            "SELECT Id, Nombre, Especialidad, Activo FROM dbo.Tecnicos WHERE (@todos = 1 OR Activo = 1) ORDER BY Nombre",
            conexion);
        comando.Parameters.AddWithValue("@todos", incluirInactivos);

        var tecnicos = new List<Tecnico>();
        using var lector = comando.ExecuteReader();
        while (lector.Read())
        {
            tecnicos.Add(new Tecnico
            {
                Id = lector.GetInt32(0),
                Nombre = lector.GetString(1),
                Especialidad = lector.GetString(2),
                Activo = lector.GetBoolean(3)
            });
        }

        return tecnicos;
    });

    /// <inheritdoc />
    public int Insertar(Tecnico tecnico) => Ejecutar(() =>
    {
        using var conexion = AbrirConexion();
        using var comando = new SqlCommand(
            "INSERT INTO dbo.Tecnicos (Nombre, Especialidad, Activo) OUTPUT INSERTED.Id VALUES (@nombre, @especialidad, @activo)",
            conexion);
        comando.Parameters.AddWithValue("@nombre", tecnico.Nombre.Trim());
        comando.Parameters.AddWithValue("@especialidad", tecnico.Especialidad.Trim());
        comando.Parameters.AddWithValue("@activo", tecnico.Activo);
        tecnico.Id = Convert.ToInt32(comando.ExecuteScalar());
        return tecnico.Id;
    });

    /// <inheritdoc />
    public void Actualizar(Tecnico tecnico) => Ejecutar(() =>
    {
        using var conexion = AbrirConexion();
        using var comando = new SqlCommand(
            "UPDATE dbo.Tecnicos SET Nombre = @nombre, Especialidad = @especialidad, Activo = @activo WHERE Id = @id",
            conexion);
        comando.Parameters.AddWithValue("@nombre", tecnico.Nombre.Trim());
        comando.Parameters.AddWithValue("@especialidad", tecnico.Especialidad.Trim());
        comando.Parameters.AddWithValue("@activo", tecnico.Activo);
        comando.Parameters.AddWithValue("@id", tecnico.Id);
        comando.ExecuteNonQuery();
    });

    /// <inheritdoc />
    public void CambiarEstado(int id, bool activo) => Ejecutar(() =>
    {
        using var conexion = AbrirConexion();
        using var comando = new SqlCommand("UPDATE dbo.Tecnicos SET Activo = @activo WHERE Id = @id", conexion);
        comando.Parameters.AddWithValue("@activo", activo);
        comando.Parameters.AddWithValue("@id", id);
        comando.ExecuteNonQuery();
    });
}
