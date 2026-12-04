using Microsoft.Data.Sqlite;
using TiendaMascotas.Core;
using TiendaMascotas.Core.Models;
using TiendaMascotas.Core.Services;
using TiendaMascotas.Data.Repositories;

namespace TiendaMascotas.Tests;

public sealed class CashClosingTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly SaleService _sales;
    private readonly CashClosingService _closings;

    public CashClosingTests()
    {
        var clock = new FixedClock();
        var products = new ProductService(
            new ProductRepository(_db.Connections), new CategoryRepository(_db.Connections));
        _sales = new SaleService(products, new SaleRepository(_db.Connections), clock);
        _closings = new CashClosingService(new CashClosingRepository(_db.Connections), clock);
    }

    public void Dispose() => _db.Dispose();

    // Cada venta es de S/ 12.50.
    private void Sell(PaymentMethod method)
    {
        var cart = new Cart();
        _sales.AddItem(cart, "ALI-003", 1);
        _sales.Register(cart, method, method == PaymentMethod.Cash ? 2000 : null);
    }

    [Fact]
    public void Funciona_con_cero_ventas()
    {
        var closing = _closings.Close(5000, 5000);

        Assert.Equal(5000, closing.ExpectedCents);
        Assert.Equal(0, closing.DifferenceCents);
    }

    [Fact]
    public void El_esperado_suma_solo_las_ventas_en_efectivo()
    {
        Sell(PaymentMethod.Cash);
        Sell(PaymentMethod.Cash);
        Sell(PaymentMethod.Card);
        Sell(PaymentMethod.Wallet);

        var closing = _closings.Close(5000, 7500);

        // Se suma el total de la venta, no lo recibido: el vuelto sale de la caja.
        Assert.Equal(7500, closing.ExpectedCents);
        Assert.Equal(2, _db.Scalar($"SELECT COUNT(*) FROM ventas WHERE cierre_id = {closing.Id}"));
        Assert.Equal(2, _db.Scalar("SELECT COUNT(*) FROM ventas WHERE cierre_id IS NULL"));
    }

    [Fact]
    public void Las_ventas_cerradas_no_entran_en_otro_cierre()
    {
        Sell(PaymentMethod.Cash);
        var first = _closings.Close(0, 1250);
        Sell(PaymentMethod.Cash);

        var second = _closings.Close(1000, 2250);

        Assert.Equal(2250, second.ExpectedCents);
        Assert.Equal(1, _db.Scalar($"SELECT COUNT(*) FROM ventas WHERE cierre_id = {first.Id}"));
        Assert.Equal(1, _db.Scalar($"SELECT COUNT(*) FROM ventas WHERE cierre_id = {second.Id}"));
    }

    [Theory]
    [InlineData(6000, -250)]
    [InlineData(6500, 250)]
    [InlineData(6250, 0)]
    public void La_diferencia_puede_ser_negativa_o_positiva(long counted, long expected)
    {
        Sell(PaymentMethod.Cash);

        Assert.Equal(expected, _closings.Close(5000, counted).DifferenceCents);
        Assert.Equal(expected, _db.Scalar("SELECT diferencia_centimos FROM cierres_caja"));
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    public void Los_montos_negativos_se_rechazan(long initial, long counted) =>
        Assert.ThrowsAny<BusinessException>(() => _closings.Close(initial, counted));

    [Fact]
    public void Si_falla_al_marcar_las_ventas_no_queda_un_cierre()
    {
        Sell(PaymentMethod.Cash);
        _db.Execute("""
            CREATE TRIGGER falla BEFORE UPDATE ON ventas
            BEGIN SELECT RAISE(ABORT, 'falla de prueba'); END;
            """);

        Assert.Throws<SqliteException>(() => _closings.Close(0, 0));

        Assert.Equal(0, _db.Scalar("SELECT COUNT(*) FROM cierres_caja"));
    }
}
