using Microsoft.Data.Sqlite;
using TiendaMascotas.Data.Db;

namespace TiendaMascotas.Tests;

public sealed class DatabaseTests : IDisposable
{
    private readonly TestDatabase _db = new();

    public void Dispose() => _db.Dispose();

    [Fact]
    public void Crea_las_seis_tablas()
    {
        var names = _db.Text("""
            SELECT group_concat(name, ',') FROM
                (SELECT name FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%' ORDER BY name);
            """);

        Assert.Equal("categorias,cierres_caja,detalle_venta,movimientos_stock,productos,ventas", names);
    }

    [Fact]
    public void Carga_los_datos_de_ejemplo()
    {
        Assert.Equal(3, _db.Scalar("SELECT COUNT(*) FROM categorias"));
        Assert.Equal(15, _db.Scalar("SELECT COUNT(*) FROM productos"));
        Assert.Equal("2026-12-18", _db.Text("SELECT fecha_vencimiento FROM productos WHERE codigo = 'ALI-007'"));
    }

    [Fact]
    public void El_stock_inicial_coincide_con_los_movimientos()
    {
        Assert.Equal(0, _db.Scalar("""
            SELECT COUNT(*) FROM productos p WHERE p.stock <>
                (SELECT COALESCE(SUM(m.cantidad), 0) FROM movimientos_stock m WHERE m.producto_id = p.id);
            """));
    }

    [Fact]
    public void Inicializar_dos_veces_no_duplica_datos()
    {
        new DatabaseInitializer(_db.Connections).Initialize(TestDatabase.Today);

        Assert.Equal(15, _db.Scalar("SELECT COUNT(*) FROM productos"));
    }

    [Fact]
    public void Una_base_con_otras_tablas_se_rechaza()
    {
        _db.Execute("CREATE TABLE otra (id INTEGER);");

        Assert.Throws<InvalidOperationException>(
            () => new DatabaseInitializer(_db.Connections).Initialize(TestDatabase.Today));
    }

    [Theory]
    [InlineData("UPDATE productos SET stock = -1 WHERE id = 1")]
    [InlineData("UPDATE productos SET precio_centimos = 0 WHERE id = 1")]
    [InlineData("UPDATE productos SET categoria_id = 99 WHERE id = 1")]
    [InlineData("UPDATE productos SET codigo = 'ALI-002' WHERE id = 1")]
    [InlineData("INSERT INTO ventas (fecha_hora, metodo_pago, total_centimos) VALUES ('x', 'CHEQUE', 1)")]
    public void Las_restricciones_rechazan_datos_invalidos(string sql)
    {
        Assert.Throws<SqliteException>(() => _db.Execute(sql));
    }
}
