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
                throw new BusinessException($"{line.Name} ya no se puede vender en esa cantidad. No se guardó la venta.");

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
}
