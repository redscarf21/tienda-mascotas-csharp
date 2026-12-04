using TiendaMascotas.Core;
using TiendaMascotas.Core.Interfaces;
using TiendaMascotas.Core.Models;
using TiendaMascotas.Data.Db;

namespace TiendaMascotas.Data.Repositories;

public class SaleRepository(ConnectionFactory connections) : ISaleRepository
{
    public long Register(Sale sale)
    {
        using var connection = connections.Open();
        // Si algo falla antes de Commit, se deshace todo lo hecho aquí.
        using var transaction = connection.BeginTransaction();

        var saleId = connection.Scalar("""
            INSERT INTO ventas (fecha_hora, metodo_pago, total_centimos, monto_recibido_centimos)
            VALUES (@fecha, @metodo, @total, @recibido)
            RETURNING id;
            """,
            ("@fecha", sale.Date.ToSql()),
            ("@metodo", PaymentMethods.ToSql(sale.Method)),
            ("@total", sale.TotalCents),
            ("@recibido", sale.ReceivedCents));

        foreach (var line in sale.Lines)
        {
            // Se vuelve a comprobar todo: el producto pudo cambiar desde que entró al carrito.
            var changed = connection.Run("""
                UPDATE productos SET stock = stock - @cantidad
                WHERE id = @id AND activo = 1 AND stock >= @cantidad
                  AND (fecha_vencimiento IS NULL OR fecha_vencimiento >= @hoy);
                """,
                ("@cantidad", line.Quantity),
                ("@id", line.ProductId),
                ("@hoy", DateOnly.FromDateTime(sale.Date).ToSql()));
            if (changed == 0)
                throw new ConflictException($"{line.Name} ya no se puede vender en esa cantidad. No se guardó la venta.");

            connection.Run("""
                INSERT INTO detalle_venta (venta_id, producto_id, cantidad, precio_unitario_centimos)
                VALUES (@venta, @producto, @cantidad, @precio);
                """,
                ("@venta", saleId),
                ("@producto", line.ProductId),
                ("@cantidad", line.Quantity),
                ("@precio", line.UnitPriceCents));

            StockRepository.InsertMovement(connection,
                new StockMovement(line.ProductId, StockMovementType.Sale, -line.Quantity, sale.Date), saleId);
        }

        transaction.Commit();
        return saleId;
    }

    public Sale? GetById(long id) => Query("v.id = @id", ("@id", id)).SingleOrDefault();

    public IReadOnlyList<Sale> GetByDay(DateOnly date) =>
        Query("v.fecha_hora >= @desde AND v.fecha_hora <= @hasta", date.DayRange());

    // Una sola consulta: la venta y su detalle se leen en el mismo momento.
    private List<Sale> Query(string filter, params (string, object?)[] parameters)
    {
        using var connection = connections.Open();
        using var command = connection.Command($"""
            SELECT v.id, v.fecha_hora, v.metodo_pago, v.monto_recibido_centimos,
                   p.id, p.codigo, p.nombre, d.cantidad, d.precio_unitario_centimos
            FROM ventas v
            JOIN detalle_venta d ON d.venta_id = v.id
            JOIN productos p ON p.id = d.producto_id
            WHERE {filter}
            ORDER BY v.fecha_hora, v.id, d.id;
            """, parameters);
        using var reader = command.ExecuteReader();

        var sales = new List<Sale>();
        var lines = new List<SaleLine>();
        while (reader.Read())
        {
            var id = reader.GetInt64(0);
            if (sales.Count == 0 || sales[^1].Id != id)
            {
                lines = [];
                sales.Add(new Sale
                {
                    Id = id,
                    Date = SqliteExtensions.ToDateTime(reader.GetString(1)),
                    Method = PaymentMethods.FromSql(reader.GetString(2)),
                    ReceivedCents = reader.IsDBNull(3) ? null : reader.GetInt64(3),
                    Lines = lines
                });
            }
            lines.Add(new SaleLine(
                reader.GetInt64(4), reader.GetString(5), reader.GetString(6), reader.GetInt32(7), reader.GetInt64(8)));
        }
        return sales;
    }
}
