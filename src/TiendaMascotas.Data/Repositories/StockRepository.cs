using Microsoft.Data.Sqlite;
using TiendaMascotas.Core.Interfaces;
using TiendaMascotas.Core.Models;
using TiendaMascotas.Data.Db;

namespace TiendaMascotas.Data.Repositories;

public class StockRepository(ConnectionFactory connections) : IStockRepository
{
    public bool Apply(StockMovement movement)
    {
        using var connection = connections.Open();
        // Si se sale sin Commit, la transacción se deshace.
        using var transaction = connection.BeginTransaction();

        // La condición va en el UPDATE: comprobar y cambiar es un solo paso.
        var changed = connection.Run("""
            UPDATE productos SET stock = stock + @cantidad
            WHERE id = @id AND activo = 1 AND stock + @cantidad >= 0;
            """, ("@cantidad", movement.Quantity), ("@id", movement.ProductId));
        if (changed == 0)
            return false;

        InsertMovement(connection, movement);
        transaction.Commit();
        return true;
    }

    internal static void InsertMovement(SqliteConnection connection, StockMovement movement, long? saleId = null)
    {
        connection.Run("""
            INSERT INTO movimientos_stock (producto_id, tipo, cantidad, fecha_hora, motivo, venta_id)
            VALUES (@producto, @tipo, @cantidad, @fecha, @motivo, @venta);
            """,
            ("@producto", movement.ProductId),
            ("@tipo", TypeToSql(movement.Type)),
            ("@cantidad", movement.Quantity),
            ("@fecha", movement.Date.ToSql()),
            ("@motivo", movement.Reason),
            ("@venta", saleId));
    }

    private static string TypeToSql(StockMovementType type) => type switch
    {
        StockMovementType.Entry => "ENTRADA",
        StockMovementType.Sale => "VENTA",
        StockMovementType.Adjustment => "AJUSTE",
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };
}
