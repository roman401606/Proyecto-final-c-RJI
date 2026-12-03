using Microsoft.Data.SqlClient;
using TallerMecanico.Dominio.Entidades;
using TallerMecanico.Dominio.Enumeraciones;
using TallerMecanico.Dominio.Interfaces;
using TallerMecanico.Dominio.Registros;

namespace TallerMecanico.Datos.Repositorios;

/// <summary>
/// Repositorio de órdenes de servicio. Las operaciones que tocan varias tablas
/// (orden + detalles, cierre + inventario) se ejecutan dentro de <see cref="SqlTransaction"/>.
/// </summary>
public class OrdenRepositorio : RepositorioBase, IOrdenRepositorio
{
    /// <summary>Consulta base con los JOIN necesarios para mostrar la orden.</summary>
    private const string ConsultaBase = @"
        SELECT o.Id, o.ClienteId, o.VehiculoId, o.TecnicoId, o.FechaInicio, o.FechaFin, o.Diagnostico,
               o.TipoServicio, o.Estatus, o.Subtotal, o.Descuento, o.Recargo, o.Impuesto, o.Total,
               o.FechaCreacion, o.FechaCierre,
               c.Nombre AS ClienteNombre, c.EsMiembro,
               v.Marca, v.Modelo, v.Anio, v.Placa,
               t.Nombre AS TecnicoNombre
        FROM dbo.OrdenesServicio o
        INNER JOIN dbo.Clientes  c ON c.Id = o.ClienteId
        INNER JOIN dbo.Vehiculos v ON v.Id = o.VehiculoId
        INNER JOIN dbo.Tecnicos  t ON t.Id = o.TecnicoId";

    /// <summary>
    /// Crea el repositorio.
    /// </summary>
    /// <param name="cadenaConexion">Cadena de conexión a SQL Server.</param>
    public OrdenRepositorio(string cadenaConexion) : base(cadenaConexion)
    {
    }

    /// <inheritdoc />
    public List<OrdenServicio> Obtener(IEnumerable<EstatusOrden>? estatus = null) => Ejecutar(() =>
    {
        using var conexion = AbrirConexion();
        using var comando = new SqlCommand { Connection = conexion };

        var lista = estatus?.Distinct().ToList() ?? new List<EstatusOrden>();
        var filtro = string.Empty;
        if (lista.Count > 0)
        {
            // Se genera un parámetro por estatus: IN (@e0, @e1, ...) sigue siendo parametrizado.
            var nombres = new List<string>();
            for (var i = 0; i < lista.Count; i++)
            {
                var nombre = $"@e{i}";
                nombres.Add(nombre);
                comando.Parameters.AddWithValue(nombre, (byte)lista[i]);
            }

            filtro = $" WHERE o.Estatus IN ({string.Join(", ", nombres)})";
        }

        comando.CommandText = ConsultaBase + filtro + " ORDER BY o.FechaInicio";
        return LeerOrdenes(comando);
    });

    /// <inheritdoc />
    public OrdenServicio? ObtenerPorId(int id) => Ejecutar(() =>
    {
        using var conexion = AbrirConexion();
        OrdenServicio? orden;
        using (var comando = new SqlCommand(ConsultaBase + " WHERE o.Id = @id", conexion))
        {
            comando.Parameters.AddWithValue("@id", id);
            orden = LeerOrdenes(comando).FirstOrDefault();
        }

        if (orden is null)
        {
            return null;
        }

        using var comandoDetalle = new SqlCommand(
            @"SELECT d.Id, d.OrdenId, d.ItemCatalogoId, i.Codigo, i.Descripcion, i.Tipo, d.Cantidad, d.PrecioUnitario
              FROM dbo.DetalleOrden d
              INNER JOIN dbo.CatalogoItems i ON i.Id = d.ItemCatalogoId
              WHERE d.OrdenId = @id
              ORDER BY d.Id",
            conexion);
        comandoDetalle.Parameters.AddWithValue("@id", id);
        using var lector = comandoDetalle.ExecuteReader();
        while (lector.Read())
        {
            orden.Detalles.Add(new DetalleOrden
            {
                Id = lector.GetInt32(0),
                OrdenId = lector.GetInt32(1),
                ItemCatalogoId = lector.GetInt32(2),
                Codigo = lector.GetString(3),
                Descripcion = lector.GetString(4),
                Tipo = (TipoItem)lector.GetByte(5),
                Cantidad = lector.GetInt32(6),
                PrecioUnitario = lector.GetDecimal(7)
            });
        }

        return orden;
    });

    /// <inheritdoc />
    public List<CitaAgendada> ObtenerCitasDelTecnico(int tecnicoId, DateTime fecha) => Ejecutar(() =>
    {
        using var conexion = AbrirConexion();
        // Citas del día (las que empiezan ese día o vienen del día anterior y terminan ese día).
        using var comando = new SqlCommand(
            @"SELECT o.Id, o.TecnicoId, o.FechaInicio, o.FechaFin, o.Estatus, c.Nombre
              FROM dbo.OrdenesServicio o
              INNER JOIN dbo.Clientes c ON c.Id = o.ClienteId
              WHERE o.TecnicoId = @tecnico
                AND o.Estatus <> @cancelada
                AND o.FechaInicio < @finDia
                AND o.FechaFin > @inicioDia
              ORDER BY o.FechaInicio",
            conexion);
        comando.Parameters.AddWithValue("@tecnico", tecnicoId);
        comando.Parameters.AddWithValue("@cancelada", (byte)EstatusOrden.Cancelada);
        comando.Parameters.AddWithValue("@inicioDia", fecha.Date);
        comando.Parameters.AddWithValue("@finDia", fecha.Date.AddDays(1));

        var citas = new List<CitaAgendada>();
        using var lector = comando.ExecuteReader();
        while (lector.Read())
        {
            citas.Add(new CitaAgendada(
                lector.GetInt32(0),
                lector.GetInt32(1),
                new IntervaloTiempo(lector.GetDateTime(2), lector.GetDateTime(3)),
                (EstatusOrden)lector.GetByte(4),
                lector.GetString(5)));
        }

        return citas;
    });

    /// <inheritdoc />
    public int Insertar(OrdenServicio orden) => Ejecutar(() =>
    {
        using var conexion = AbrirConexion();
        using var transaccion = conexion.BeginTransaction();
        try
        {
            using (var comando = new SqlCommand(
                       @"INSERT INTO dbo.OrdenesServicio
                         (ClienteId, VehiculoId, TecnicoId, FechaInicio, FechaFin, Diagnostico, TipoServicio, Estatus,
                          Subtotal, Descuento, Recargo, Impuesto, Total, FechaCierre)
                         OUTPUT INSERTED.Id
                         VALUES (@cliente, @vehiculo, @tecnico, @inicio, @fin, @diagnostico, @tipo, @estatus,
                                 @subtotal, @descuento, @recargo, @impuesto, @total, @cierre)",
                       conexion, transaccion))
            {
                AgregarParametrosOrden(comando, orden);
                orden.Id = Convert.ToInt32(comando.ExecuteScalar());
            }

            InsertarDetalles(conexion, transaccion, orden);
            transaccion.Commit();
            return orden.Id;
        }
        catch
        {
            transaccion.Rollback();
            orden.Id = 0;
            throw;
        }
    });

    /// <inheritdoc />
    public void Actualizar(OrdenServicio orden) => Ejecutar(() =>
    {
        using var conexion = AbrirConexion();
        using var transaccion = conexion.BeginTransaction();
        try
        {
            using (var comando = new SqlCommand(
                       @"UPDATE dbo.OrdenesServicio
                         SET ClienteId = @cliente, VehiculoId = @vehiculo, TecnicoId = @tecnico,
                             FechaInicio = @inicio, FechaFin = @fin, Diagnostico = @diagnostico,
                             TipoServicio = @tipo, Estatus = @estatus, Subtotal = @subtotal,
                             Descuento = @descuento, Recargo = @recargo, Impuesto = @impuesto,
                             Total = @total, FechaCierre = @cierre
                         WHERE Id = @id",
                       conexion, transaccion))
            {
                AgregarParametrosOrden(comando, orden);
                comando.Parameters.AddWithValue("@id", orden.Id);
                comando.ExecuteNonQuery();
            }

            // Se reemplazan los detalles completos para mantener la consistencia.
            using (var borrar = new SqlCommand("DELETE FROM dbo.DetalleOrden WHERE OrdenId = @id", conexion, transaccion))
            {
                borrar.Parameters.AddWithValue("@id", orden.Id);
                borrar.ExecuteNonQuery();
            }

            InsertarDetalles(conexion, transaccion, orden);
            transaccion.Commit();
        }
        catch
        {
            transaccion.Rollback();
            throw;
        }
    });

    /// <inheritdoc />
    public void CambiarEstatus(int id, EstatusOrden estatus, DateTime? fechaCierre) => Ejecutar(() =>
    {
        using var conexion = AbrirConexion();
        using var transaccion = conexion.BeginTransaction();
        try
        {
            using (var comando = new SqlCommand(
                       "UPDATE dbo.OrdenesServicio SET Estatus = @estatus, FechaCierre = @cierre WHERE Id = @id",
                       conexion, transaccion))
            {
                comando.Parameters.AddWithValue("@estatus", (byte)estatus);
                comando.Parameters.AddWithValue("@cierre", ValorDb(fechaCierre));
                comando.Parameters.AddWithValue("@id", id);
                comando.ExecuteNonQuery();
            }

            if (estatus == EstatusOrden.Finalizada)
            {
                // Al cerrar la orden se descuentan del inventario las refacciones utilizadas.
                using var inventario = new SqlCommand(
                    @"UPDATE i
                      SET i.Existencia = CASE WHEN i.Existencia >= u.Cantidad THEN i.Existencia - u.Cantidad ELSE 0 END,
                          i.FechaActualizacion = SYSDATETIME()
                      FROM dbo.CatalogoItems i
                      INNER JOIN (SELECT ItemCatalogoId, SUM(Cantidad) AS Cantidad
                                  FROM dbo.DetalleOrden WHERE OrdenId = @id GROUP BY ItemCatalogoId) u
                              ON u.ItemCatalogoId = i.Id
                      WHERE i.Tipo = @refaccion",
                    conexion, transaccion);
                inventario.Parameters.AddWithValue("@id", id);
                inventario.Parameters.AddWithValue("@refaccion", (byte)TipoItem.Refaccion);
                inventario.ExecuteNonQuery();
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
    public List<OrdenServicio> ObtenerCerradas(DateTime desde, DateTime hasta) => Ejecutar(() =>
    {
        using var conexion = AbrirConexion();
        using var comando = new SqlCommand(
            ConsultaBase + " WHERE o.Estatus = @finalizada AND o.FechaCierre >= @desde AND o.FechaCierre < @hasta ORDER BY o.FechaCierre",
            conexion);
        comando.Parameters.AddWithValue("@finalizada", (byte)EstatusOrden.Finalizada);
        comando.Parameters.AddWithValue("@desde", desde.Date);
        comando.Parameters.AddWithValue("@hasta", hasta.Date.AddDays(1));
        return LeerOrdenes(comando);
    });

    /// <inheritdoc />
    public List<RenglonCorteCaja> ObtenerCorteCaja(DateTime fecha) => Ejecutar(() =>
    {
        using var conexion = AbrirConexion();
        using var comando = new SqlCommand(
            @"SELECT TipoServicio, COUNT(*), SUM(Subtotal), SUM(Descuento), SUM(Recargo), SUM(Impuesto), SUM(Total)
              FROM dbo.OrdenesServicio
              WHERE Estatus = @finalizada AND FechaCierre >= @desde AND FechaCierre < @hasta
              GROUP BY TipoServicio
              ORDER BY TipoServicio",
            conexion);
        comando.Parameters.AddWithValue("@finalizada", (byte)EstatusOrden.Finalizada);
        comando.Parameters.AddWithValue("@desde", fecha.Date);
        comando.Parameters.AddWithValue("@hasta", fecha.Date.AddDays(1));

        var renglones = new List<RenglonCorteCaja>();
        using var lector = comando.ExecuteReader();
        while (lector.Read())
        {
            renglones.Add(new RenglonCorteCaja(
                (TipoServicio)lector.GetByte(0),
                lector.GetInt32(1),
                lector.GetDecimal(2),
                lector.GetDecimal(3),
                lector.GetDecimal(4),
                lector.GetDecimal(5),
                lector.GetDecimal(6)));
        }

        return renglones;
    });

    /// <summary>Agrega los parámetros de la orden (sin @id).</summary>
    /// <param name="comando">Comando destino.</param>
    /// <param name="orden">Orden origen.</param>
    private static void AgregarParametrosOrden(SqlCommand comando, OrdenServicio orden)
    {
        comando.Parameters.AddWithValue("@cliente", orden.ClienteId);
        comando.Parameters.AddWithValue("@vehiculo", orden.VehiculoId);
        comando.Parameters.AddWithValue("@tecnico", orden.TecnicoId);
        comando.Parameters.AddWithValue("@inicio", orden.FechaInicio);
        comando.Parameters.AddWithValue("@fin", orden.FechaFin);
        comando.Parameters.AddWithValue("@diagnostico", orden.Diagnostico.Trim());
        comando.Parameters.AddWithValue("@tipo", (byte)orden.TipoServicio);
        comando.Parameters.AddWithValue("@estatus", (byte)orden.Estatus);
        comando.Parameters.AddWithValue("@subtotal", orden.Subtotal);
        comando.Parameters.AddWithValue("@descuento", orden.Descuento);
        comando.Parameters.AddWithValue("@recargo", orden.Recargo);
        comando.Parameters.AddWithValue("@impuesto", orden.Impuesto);
        comando.Parameters.AddWithValue("@total", orden.Total);
        comando.Parameters.AddWithValue("@cierre", ValorDb(orden.FechaCierre));
    }

    /// <summary>Inserta los detalles de la orden dentro de la transacción recibida.</summary>
    /// <param name="conexion">Conexión abierta.</param>
    /// <param name="transaccion">Transacción activa.</param>
    /// <param name="orden">Orden con sus detalles.</param>
    private static void InsertarDetalles(SqlConnection conexion, SqlTransaction transaccion, OrdenServicio orden)
    {
        foreach (var detalle in orden.Detalles)
        {
            using var comando = new SqlCommand(
                @"INSERT INTO dbo.DetalleOrden (OrdenId, ItemCatalogoId, Cantidad, PrecioUnitario)
                  OUTPUT INSERTED.Id
                  VALUES (@orden, @item, @cantidad, @precio)",
                conexion, transaccion);
            comando.Parameters.AddWithValue("@orden", orden.Id);
            comando.Parameters.AddWithValue("@item", detalle.ItemCatalogoId);
            comando.Parameters.AddWithValue("@cantidad", detalle.Cantidad);
            comando.Parameters.AddWithValue("@precio", detalle.PrecioUnitario);
            detalle.Id = Convert.ToInt32(comando.ExecuteScalar());
            detalle.OrdenId = orden.Id;
        }
    }

    /// <summary>Mapea filas de la consulta base a órdenes.</summary>
    /// <param name="comando">Comando SELECT basado en <see cref="ConsultaBase"/>.</param>
    /// <returns>Lista de órdenes.</returns>
    private static List<OrdenServicio> LeerOrdenes(SqlCommand comando)
    {
        var ordenes = new List<OrdenServicio>();
        using var lector = comando.ExecuteReader();
        while (lector.Read())
        {
            ordenes.Add(new OrdenServicio
            {
                Id = lector.GetInt32(0),
                ClienteId = lector.GetInt32(1),
                VehiculoId = lector.GetInt32(2),
                TecnicoId = lector.GetInt32(3),
                FechaInicio = lector.GetDateTime(4),
                FechaFin = lector.GetDateTime(5),
                Diagnostico = lector.GetString(6),
                TipoServicio = (TipoServicio)lector.GetByte(7),
                Estatus = (EstatusOrden)lector.GetByte(8),
                Subtotal = lector.GetDecimal(9),
                Descuento = lector.GetDecimal(10),
                Recargo = lector.GetDecimal(11),
                Impuesto = lector.GetDecimal(12),
                Total = lector.GetDecimal(13),
                FechaCreacion = lector.GetDateTime(14),
                FechaCierre = lector.IsDBNull(15) ? null : lector.GetDateTime(15),
                ClienteNombre = lector.GetString(16),
                ClienteEsMiembro = lector.GetBoolean(17),
                VehiculoDescripcion = $"{lector.GetString(18)} {lector.GetString(19)} {lector.GetInt32(20)} ({lector.GetString(21)})",
                TecnicoNombre = lector.GetString(22)
            });
        }

        return ordenes;
    }
}
