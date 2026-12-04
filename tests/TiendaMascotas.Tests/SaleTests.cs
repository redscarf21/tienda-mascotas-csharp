using Microsoft.Data.Sqlite;
using TiendaMascotas.Core;
using TiendaMascotas.Core.Models;
using TiendaMascotas.Core.Services;
using TiendaMascotas.Data.Repositories;

namespace TiendaMascotas.Tests;

public sealed class SaleTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly FixedClock _clock = new();
    private readonly ProductService _products;
    private readonly SaleService _sales;
    private readonly Cart _cart = new();

    public SaleTests()
    {
        _products = new ProductService(
            new ProductRepository(_db.Connections), new CategoryRepository(_db.Connections));
        _sales = new SaleService(_products, new SaleRepository(_db.Connections), _clock);
    }

    public void Dispose() => _db.Dispose();

    private int Stock(string code) => _products.GetActiveByCode(code).Stock;

    private void AssertNothingSaved()
    {
        Assert.Equal(0, _db.Scalar("SELECT COUNT(*) FROM ventas"));
        Assert.Equal(0, _db.Scalar("SELECT COUNT(*) FROM detalle_venta"));
        Assert.Equal(0, _db.Scalar("SELECT COUNT(*) FROM movimientos_stock WHERE tipo = 'VENTA'"));
        Assert.Equal(20, Stock("ALI-001"));
    }

    [Fact]
    public void Total_de_12_50_y_recibido_de_20_dan_vuelto_de_7_50()
    {
        _sales.AddItem(_cart, "ALI-003", 1);

        var sale = _sales.Register(_cart, PaymentMethod.Cash, 2000);

        Assert.Equal(1250, sale.TotalCents);
        Assert.Equal(750, sale.ChangeCents);
        Assert.Equal("EFECTIVO|1250|2000", _db.Text(
            "SELECT metodo_pago || '|' || total_centimos || '|' || monto_recibido_centimos FROM ventas"));
    }

    [Fact]
    public void Una_venta_descuenta_el_stock_y_guarda_detalle_y_movimientos()
    {
        _sales.AddItem(_cart, "ali-001", 2);
        _sales.AddItem(_cart, "ACC-001", 1);

        var sale = _sales.Register(_cart, PaymentMethod.Card);

        Assert.Equal(6200, sale.TotalCents);
        Assert.Null(sale.ChangeCents);
        Assert.Equal(18, Stock("ALI-001"));
        Assert.Equal(7, Stock("ACC-001"));
        Assert.Equal(2, _db.Scalar($"SELECT COUNT(*) FROM detalle_venta WHERE venta_id = {sale.Id}"));
        Assert.Equal(-3, _db.Scalar($"SELECT SUM(cantidad) FROM movimientos_stock WHERE venta_id = {sale.Id}"));
        Assert.Equal(1, _db.Scalar("SELECT COUNT(*) FROM ventas WHERE monto_recibido_centimos IS NULL"));
    }

    [Fact]
    public void El_mismo_producto_dos_veces_suma_cantidades()
    {
        _sales.AddItem(_cart, "ALI-001", 2);
        _sales.AddItem(_cart, "ali-001", 3);

        Assert.Equal(5, Assert.Single(_cart.Lines).Quantity);
    }

    [Fact]
    public void Stock_insuficiente_rechaza_el_item_sin_cambiar_nada()
    {
        _sales.AddItem(_cart, "ALI-001", 15);

        Assert.ThrowsAny<BusinessException>(() => _sales.AddItem(_cart, "ALI-001", 6));
        Assert.ThrowsAny<BusinessException>(() => _sales.AddItem(_cart, "ALI-001", int.MaxValue));

        Assert.Equal(15, Assert.Single(_cart.Lines).Quantity);
        AssertNothingSaved();
    }

    [Fact]
    public void Se_puede_vender_todo_el_stock()
    {
        _sales.AddItem(_cart, "ALI-001", 20);
        _sales.Register(_cart, PaymentMethod.Wallet);

        Assert.Equal(0, Stock("ALI-001"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void La_cantidad_debe_ser_mayor_que_cero(int quantity)
    {
        Assert.ThrowsAny<BusinessException>(() => _sales.AddItem(_cart, "ALI-001", quantity));
        Assert.True(_cart.IsEmpty);
    }

    [Fact]
    public void Un_producto_vencido_se_rechaza_con_un_mensaje_claro()
    {
        var error = Assert.ThrowsAny<BusinessException>(() => _sales.AddItem(_cart, "ALI-005", 1));

        Assert.Contains("venció el 2026-12-02", error.Message);
        Assert.True(_cart.IsEmpty);
    }

    [Fact]
    public void Un_producto_que_vence_hoy_se_vende_y_manana_no()
    {
        _sales.AddItem(_cart, "ALI-004", 1);
        _sales.Register(_cart, PaymentMethod.Card);

        _clock.Now = _clock.Now.AddDays(1);
        Assert.ThrowsAny<BusinessException>(() => _sales.AddItem(new Cart(), "ALI-004", 1));
    }

    [Fact]
    public void Si_vence_mientras_esta_en_el_carrito_no_se_guarda_la_venta()
    {
        _sales.AddItem(_cart, "ALI-004", 1);
        _clock.Now = _clock.Now.AddDays(1);

        Assert.ThrowsAny<BusinessException>(() => _sales.Register(_cart, PaymentMethod.Card));
        AssertNothingSaved();
    }

    [Fact]
    public void Un_producto_sin_fecha_nunca_se_bloquea()
    {
        _clock.Now = _clock.Now.AddYears(50);

        _sales.AddItem(_cart, "ACC-001", 1);

        Assert.Single(_cart.Lines);
    }

    [Fact]
    public void Un_producto_inactivo_o_inexistente_se_rechaza()
    {
        _products.Deactivate("ACC-001");

        Assert.ThrowsAny<BusinessException>(() => _sales.AddItem(_cart, "ACC-001", 1));
        Assert.ThrowsAny<BusinessException>(() => _sales.AddItem(_cart, "NADA", 1));
    }

    [Fact]
    public void No_se_cobra_menos_que_el_total_en_efectivo()
    {
        _sales.AddItem(_cart, "ALI-001", 1);

        Assert.ThrowsAny<BusinessException>(() => _sales.Register(_cart, PaymentMethod.Cash, 1849));
        Assert.ThrowsAny<BusinessException>(() => _sales.Register(_cart, PaymentMethod.Cash));
        AssertNothingSaved();

        Assert.Equal(0, _sales.Register(_cart, PaymentMethod.Cash, 1850).ChangeCents);
    }

    [Fact]
    public void Una_venta_sin_items_no_se_guarda()
    {
        Assert.ThrowsAny<BusinessException>(() => _sales.Register(_cart, PaymentMethod.Card));
        AssertNothingSaved();
    }

    [Fact]
    public void Se_conserva_el_precio_del_momento_de_la_venta()
    {
        _sales.AddItem(_cart, "ALI-001", 1);
        _sales.Register(_cart, PaymentMethod.Card);

        _products.Update(_products.GetActiveByCode("ALI-001") with { PriceCents = 9999 });

        Assert.Equal(1850, _db.Scalar("SELECT precio_unitario_centimos FROM detalle_venta"));
    }

    [Fact]
    public void Si_la_segunda_linea_falla_se_deshace_la_primera()
    {
        _sales.AddItem(_cart, "ALI-001", 2);
        _sales.AddItem(_cart, "ACC-001", 8);
        _db.Execute("UPDATE productos SET stock = 7 WHERE codigo = 'ACC-001'");

        Assert.ThrowsAny<BusinessException>(() => _sales.Register(_cart, PaymentMethod.Card));

        AssertNothingSaved();
        Assert.Equal(7, Stock("ACC-001"));
    }

    [Fact]
    public void Un_error_de_la_base_tambien_deshace_la_venta()
    {
        _db.Execute("""
            CREATE TRIGGER falla BEFORE INSERT ON movimientos_stock
            BEGIN SELECT RAISE(ABORT, 'falla de prueba'); END;
            """);
        _sales.AddItem(_cart, "ALI-001", 2);

        Assert.Throws<SqliteException>(() => _sales.Register(_cart, PaymentMethod.Card));

        AssertNothingSaved();
    }

    [Fact]
    public void Se_puede_quitar_un_item_del_carrito()
    {
        _sales.AddItem(_cart, "ALI-001", 2);

        Assert.True(_cart.Remove(" ali-001 "));
        Assert.False(_cart.Remove("ALI-001"));
        Assert.True(_cart.IsEmpty);
    }
}
