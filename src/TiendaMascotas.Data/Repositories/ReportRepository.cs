using TiendaMascotas.Core.Interfaces;
using TiendaMascotas.Core.Models;
using TiendaMascotas.Data.Db;

namespace TiendaMascotas.Data.Repositories;

public class ReportRepository(ConnectionFactory connections) : IReportRepository
{
    public DailyReport GetDaily(DateOnly date)
    {
        // Un rango sobre fecha_hora aprovecha su índice; date(fecha_hora) no podría.
        (string, object?)[] day =
        [
            ("@desde", date.ToDateTime(TimeOnly.MinValue).ToSql()),
            ("@hasta", date.AddDays(1).ToDateTime(TimeOnly.MinValue).ToSql())
        ];

        using var connection = connections.Open();

        var byMethod = new List<MethodTotal>();
        using (var command = connection.Command("""
            SELECT metodo_pago, COUNT(*), SUM(total_centimos)
            FROM ventas
            WHERE fecha_hora >= @desde AND fecha_hora < @hasta
            GROUP BY metodo_pago
            ORDER BY metodo_pago;
            """, day))
        using (var reader = command.ExecuteReader())
        {
            while (reader.Read())
                byMethod.Add(new MethodTotal(
                    PaymentMethods.FromSql(reader.GetString(0)), reader.GetInt32(1), reader.GetInt64(2)));
        }

        var top = new List<TopProduct>();
        using (var command = connection.Command("""
            SELECT p.codigo, p.nombre, SUM(d.cantidad) AS unidades
            FROM detalle_venta d
            JOIN ventas v ON v.id = d.venta_id
            JOIN productos p ON p.id = d.producto_id
            WHERE v.fecha_hora >= @desde AND v.fecha_hora < @hasta
            GROUP BY p.id
            ORDER BY unidades DESC, p.codigo
            LIMIT 5;
            """, day))
        using (var reader = command.ExecuteReader())
        {
            while (reader.Read())
                top.Add(new TopProduct(reader.GetString(0), reader.GetString(1), reader.GetInt32(2)));
        }

        return new DailyReport(date, byMethod, top);
    }
}
