using TiendaMascotas.Core.Models;
using TiendaMascotas.Core.Services;
using TiendaMascotas.Data.Repositories;

namespace TiendaMascotas.Tests;

public sealed class ReportTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly FixedClock _clock = new();
    private readonly SaleService _sales;
    private readonly ReportService _reports;

    public ReportTests()
    {
        var products = new ProductService(
            new ProductRepository(_db.Connections), new CategoryRepository(_db.Connections));
        _sales = new SaleService(products, new SaleRepository(_db.Connections), _clock);
        _reports = new ReportService(new ReportRepository(_db.Connections), _clock);
    }

    public void Dispose() => _db.Dispose();

    private void Sell(PaymentMethod method, params (string Code, int Quantity)[] items)
    {
        var cart = new Cart();
        foreach (var (code, quantity) in items)
            _sales.AddItem(cart, code, quantity);
        _sales.Register(cart, method, method == PaymentMethod.Cash ? cart.TotalCents : null);
    }

    [Fact]
    public void El_reporte_coincide_con_las_ventas_del_dia()
    {
        Sell(PaymentMethod.Cash, ("ALI-001", 2), ("ACC-003", 4));
        Sell(PaymentMethod.Cash, ("ALI-003", 1));
        Sell(PaymentMethod.Card, ("ACC-001", 1), ("HIG-002", 5));
        Sell(PaymentMethod.Wallet, ("HIG-003", 3), ("ALI-001", 1), ("ALI-007", 1));

        var report = _reports.GetToday();

        Assert.Equal(4, report.SaleCount);
        Assert.Equal(6900 + 1250 + 13500 + 6640, report.TotalCents);
        Assert.Equal(
        [
            new MethodTotal(PaymentMethod.Wallet, 1, 6640),
            new MethodTotal(PaymentMethod.Cash, 2, 8150),
            new MethodTotal(PaymentMethod.Card, 1, 13500)
        ], report.ByMethod);
        // Siete productos vendidos: quedan cinco y los empates se ordenan por código.
        Assert.Equal(["HIG-002", "ACC-003", "ALI-001", "HIG-003", "ACC-001"], report.TopProducts.Select(p => p.Code));
        Assert.Equal([5, 4, 3, 3, 1], report.TopProducts.Select(p => p.Quantity));
    }

    [Fact]
    public void Solo_cuenta_las_ventas_de_ese_dia()
    {
        _clock.Now = new DateTime(2026, 12, 2, 23, 59, 59);
        Sell(PaymentMethod.Card, ("ACC-001", 1));
        _clock.Now = new DateTime(2026, 12, 3, 0, 0, 0);
        Sell(PaymentMethod.Card, ("ACC-003", 1));
        _clock.Now = new DateTime(2026, 12, 3, 23, 59, 59);
        Sell(PaymentMethod.Card, ("ACC-003", 1));
        _clock.Now = new DateTime(2026, 12, 4, 0, 0, 0);
        Sell(PaymentMethod.Card, ("ACC-001", 1));

        _clock.Now = new DateTime(2026, 12, 3, 12, 0, 0);
        Assert.Equal(2, _reports.GetToday().SaleCount);
        Assert.Equal(1600, _reports.GetToday().TotalCents);
    }

    [Fact]
    public void Un_dia_sin_ventas_da_cero()
    {
        var report = _reports.GetToday();

        Assert.Equal(0, report.SaleCount);
        Assert.Equal(0, report.TotalCents);
        Assert.Empty(report.TopProducts);
    }
}
