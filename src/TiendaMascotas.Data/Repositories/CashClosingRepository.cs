using TiendaMascotas.Core.Interfaces;
using TiendaMascotas.Core.Models;
using TiendaMascotas.Data.Db;

namespace TiendaMascotas.Data.Repositories;

public class CashClosingRepository(ConnectionFactory connections) : ICashClosingRepository
{
    public CashClosing Close(DateTime date, long initialCents, long countedCents)
    {
        using var connection = connections.Open();
        // Sumar y marcar van juntos: ninguna venta puede entrar entre un paso y otro.
        using var transaction = connection.BeginTransaction();

        var cashSales = connection.Scalar("""
            SELECT COALESCE(SUM(total_centimos), 0) FROM ventas
            WHERE metodo_pago = 'EFECTIVO' AND cierre_id IS NULL;
            """);
        var closing = new CashClosing(0, date, initialCents, initialCents + cashSales, countedCents);

        var id = connection.Scalar("""
            INSERT INTO cierres_caja
                (fecha_hora, efectivo_inicial_centimos, efectivo_esperado_centimos,
                 efectivo_contado_centimos, diferencia_centimos)
            VALUES (@fecha, @inicial, @esperado, @contado, @diferencia)
            RETURNING id;
            """,
            ("@fecha", date.ToSql()),
            ("@inicial", closing.InitialCents),
            ("@esperado", closing.ExpectedCents),
            ("@contado", closing.CountedCents),
            ("@diferencia", closing.DifferenceCents));

        connection.Run("""
            UPDATE ventas SET cierre_id = @cierre
            WHERE metodo_pago = 'EFECTIVO' AND cierre_id IS NULL;
            """, ("@cierre", id));

        transaction.Commit();
        // La fecha tal como quedó guardada: sin fracciones de segundo ni zona horaria.
        return closing with { Id = id, Date = SqliteExtensions.ToDateTime(date.ToSql()) };
    }
}
