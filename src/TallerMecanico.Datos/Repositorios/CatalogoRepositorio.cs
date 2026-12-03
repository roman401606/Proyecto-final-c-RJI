using System.Data;
using Microsoft.Data.SqlClient;
using TallerMecanico.Dominio.Entidades;
using TallerMecanico.Dominio.Enumeraciones;
using TallerMecanico.Dominio.Interfaces;
using TallerMecanico.Dominio.Registros;

namespace TallerMecanico.Datos.Repositorios;

/// <summary>
/// Repositorio del catálogo de servicios y refacciones.
/// </summary>
public class CatalogoRepositorio : RepositorioBase, ICatalogoRepositorio
{
    private const string Columnas = "Id, Codigo, Descripcion, Tipo, Precio, Existencia, Activo";

    /// <summary>
    /// Crea el repositorio.
    /// </summary>
    /// <param name="cadenaConexion">Cadena de conexión a SQL Server.</param>
    public CatalogoRepositorio(string cadenaConexion) : base(cadenaConexion)
    {
    }

    /// <inheritdoc />
    public List<ItemCatalogo> ObtenerTodos(bool incluirInactivos = false) => Ejecutar(() =>
    {
        using var conexion = AbrirConexion();
        using var comando = new SqlCommand(
            $"SELECT {Columnas} FROM dbo.CatalogoItems WHERE (@todos = 1 OR Activo = 1) ORDER BY Codigo", conexion);
        comando.Parameters.AddWithValue("@todos", incluirInactivos);
        return LeerItems(comando);
    });

    /// <inheritdoc />
    public List<ItemCatalogo> Buscar(string texto) => Ejecutar(() =>
    {
        using var conexion = AbrirConexion();
        using var comando = new SqlCommand(
            $"SELECT {Columnas} FROM dbo.CatalogoItems WHERE Codigo LIKE @patron OR Descripcion LIKE @patron ORDER BY Codigo",
            conexion);
        comando.Parameters.AddWithValue("@patron", PatronLike(texto));
        return LeerItems(comando);
    });

    /// <inheritdoc />
    public ItemCatalogo? ObtenerPorCodigo(string codigo) => Ejecutar(() =>
    {
        using var conexion = AbrirConexion();
        using var comando = new SqlCommand($"SELECT {Columnas} FROM dbo.CatalogoItems WHERE Codigo = @codigo", conexion);
        comando.Parameters.AddWithValue("@codigo", codigo.Trim().ToUpperInvariant());
        return LeerItems(comando).FirstOrDefault();
    });

    /// <inheritdoc />
    public Dictionary<string, decimal> ObtenerPreciosPorCodigo() => Ejecutar(() =>
    {
        var precios = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        using var conexion = AbrirConexion();
        using var comando = new SqlCommand("SELECT Codigo, Precio FROM dbo.CatalogoItems", conexion);
        using var lector = comando.ExecuteReader();
        while (lector.Read())
        {
            precios[lector.GetString(0)] = lector.GetDecimal(1);
        }

        return precios;
    });

    /// <inheritdoc />
    public int Insertar(ItemCatalogo item) => Ejecutar(() =>
    {
        using var conexion = AbrirConexion();
        using var comando = CrearComandoInsertar(conexion, null, item.Codigo, item.Descripcion, item.Tipo, item.Precio, item.Existencia);
        comando.Parameters.AddWithValue("@activo", item.Activo);
        item.Id = Convert.ToInt32(comando.ExecuteScalar());
        return item.Id;
    });

    /// <inheritdoc />
    public void Actualizar(ItemCatalogo item) => Ejecutar(() =>
    {
        using var conexion = AbrirConexion();
        using var comando = new SqlCommand(
            @"UPDATE dbo.CatalogoItems
              SET Codigo = @codigo, Descripcion = @descripcion, Tipo = @tipo, Precio = @precio,
                  Existencia = @existencia, Activo = @activo, FechaActualizacion = SYSDATETIME()
              WHERE Id = @id",
            conexion);
        comando.Parameters.AddWithValue("@codigo", item.Codigo);
        comando.Parameters.AddWithValue("@descripcion", item.Descripcion.Trim());
        comando.Parameters.AddWithValue("@tipo", (byte)item.Tipo);
        comando.Parameters.Add("@precio", SqlDbType.Decimal).Value = item.Precio;
        comando.Parameters["@precio"].Precision = 12;
        comando.Parameters["@precio"].Scale = 2;
        comando.Parameters.AddWithValue("@existencia", item.Existencia);
        comando.Parameters.AddWithValue("@activo", item.Activo);
        comando.Parameters.AddWithValue("@id", item.Id);
        comando.ExecuteNonQuery();
    });

    /// <inheritdoc />
    public void CambiarEstado(int id, bool activo) => Ejecutar(() =>
    {
        using var conexion = AbrirConexion();
        using var comando = new SqlCommand("UPDATE dbo.CatalogoItems SET Activo = @activo WHERE Id = @id", conexion);
        comando.Parameters.AddWithValue("@activo", activo);
        comando.Parameters.AddWithValue("@id", id);
        comando.ExecuteNonQuery();
    });

    /// <inheritdoc />
    public ResultadoSincronizacion SincronizarImportacion(IEnumerable<FilaImportacion> filas, string nombreArchivo, int errores) => Ejecutar(() =>
    {
        var insertados = 0;
        var actualizados = 0;

        using var conexion = AbrirConexion();
        using var transaccion = conexion.BeginTransaction();
        try
        {
            foreach (var fila in filas)
            {
                switch (fila.Accion)
                {
                    case AccionImportacion.Insertar:
                        using (var comando = CrearComandoInsertar(conexion, transaccion, fila.Codigo, fila.Descripcion, fila.Tipo, fila.Precio, fila.Existencia))
                        {
                            comando.Parameters.AddWithValue("@activo", true);
                            comando.ExecuteScalar();
                        }

                        insertados++;
                        break;

                    case AccionImportacion.ActualizarPrecio:
                        using (var comando = new SqlCommand(
                                   "UPDATE dbo.CatalogoItems SET Precio = @precio, FechaActualizacion = SYSDATETIME() WHERE Codigo = @codigo",
                                   conexion, transaccion))
                        {
                            comando.Parameters.AddWithValue("@precio", fila.Precio);
                            comando.Parameters.AddWithValue("@codigo", fila.Codigo);
                            comando.ExecuteNonQuery();
                        }

                        actualizados++;
                        break;
                }
            }

            // Registro de auditoría de la importación dentro de la misma transacción.
            using (var bitacora = new SqlCommand(
                       "INSERT INTO dbo.BitacoraImportacion (Archivo, Insertados, Actualizados, Errores) VALUES (@archivo, @ins, @act, @err)",
                       conexion, transaccion))
            {
                bitacora.Parameters.AddWithValue("@archivo", nombreArchivo);
                bitacora.Parameters.AddWithValue("@ins", insertados);
                bitacora.Parameters.AddWithValue("@act", actualizados);
                bitacora.Parameters.AddWithValue("@err", errores);
                bitacora.ExecuteNonQuery();
            }

            transaccion.Commit();
        }
        catch
        {
            transaccion.Rollback();
            throw;
        }

        return new ResultadoSincronizacion(insertados, actualizados);
    });

    /// <summary>Crea el comando INSERT parametrizado (sin el parámetro @activo).</summary>
    /// <param name="conexion">Conexión abierta.</param>
    /// <param name="transaccion">Transacción opcional.</param>
    /// <param name="codigo">Código.</param>
    /// <param name="descripcion">Descripción.</param>
    /// <param name="tipo">Tipo.</param>
    /// <param name="precio">Precio.</param>
    /// <param name="existencia">Existencia.</param>
    /// <returns>Comando listo para agregar @activo y ejecutar.</returns>
    private static SqlCommand CrearComandoInsertar(SqlConnection conexion, SqlTransaction? transaccion, string codigo,
        string descripcion, TipoItem tipo, decimal precio, int existencia)
    {
        var comando = new SqlCommand(
            @"INSERT INTO dbo.CatalogoItems (Codigo, Descripcion, Tipo, Precio, Existencia, Activo)
              OUTPUT INSERTED.Id
              VALUES (@codigo, @descripcion, @tipo, @precio, @existencia, @activo)",
            conexion, transaccion);
        comando.Parameters.AddWithValue("@codigo", codigo.Trim().ToUpperInvariant());
        comando.Parameters.AddWithValue("@descripcion", descripcion.Trim());
        comando.Parameters.AddWithValue("@tipo", (byte)tipo);
        comando.Parameters.AddWithValue("@precio", precio);
        comando.Parameters.AddWithValue("@existencia", existencia);
        return comando;
    }

    /// <summary>Mapea filas a elementos del catálogo.</summary>
    /// <param name="comando">Comando SELECT.</param>
    /// <returns>Lista de elementos.</returns>
    private static List<ItemCatalogo> LeerItems(SqlCommand comando)
    {
        var items = new List<ItemCatalogo>();
        using var lector = comando.ExecuteReader();
        while (lector.Read())
        {
            items.Add(new ItemCatalogo
            {
                Id = lector.GetInt32(0),
                Codigo = lector.GetString(1),
                Descripcion = lector.GetString(2),
                Tipo = (TipoItem)lector.GetByte(3),
                Precio = lector.GetDecimal(4),
                Existencia = lector.GetInt32(5),
                Activo = lector.GetBoolean(6)
            });
        }

        return items;
    }
}
