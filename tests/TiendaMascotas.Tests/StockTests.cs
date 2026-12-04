using TiendaMascotas.Core;
using TiendaMascotas.Core.Services;
using TiendaMascotas.Data.Repositories;

namespace TiendaMascotas.Tests;

public sealed class StockTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly ProductService _products;
    private readonly StockService _stock;

    public StockTests()
    {
        _products = new ProductService(
            new ProductRepository(_db.Connections), new CategoryRepository(_db.Connections));
        _stock = new StockService(_products, new StockRepository(_db.Connections), new FixedClock());
    }

    public void Dispose() => _db.Dispose();

    private long Movements() => _db.Scalar("SELECT COUNT(*) FROM movimientos_stock");

    [Fact]
    public void Una_entrada_sube_el_stock_y_guarda_el_movimiento()
    {
        Assert.Equal(27, _stock.AddEntry("ali-001", 7).Stock);

        Assert.Equal("ENTRADA|7|2026-12-03T10:30:00", _db.Text("""
            SELECT tipo || '|' || cantidad || '|' || fecha_hora FROM movimientos_stock ORDER BY id DESC LIMIT 1
            """));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    [InlineData(StockService.MaxQuantity + 1)]
    public void Una_entrada_con_cantidad_invalida_no_cambia_nada(int quantity)
    {
        var before = Movements();

        Assert.ThrowsAny<BusinessException>(() => _stock.AddEntry("ALI-001", quantity));

        Assert.Equal(20, _products.GetActiveByCode("ALI-001").Stock);
        Assert.Equal(before, Movements());
    }

    [Fact]
    public void Un_ajuste_guarda_su_motivo()
    {
        Assert.Equal(18, _stock.Adjust("ALI-001", -2, " Bolsas rotas ").Stock);

        Assert.Equal("AJUSTE|-2|Bolsas rotas", _db.Text("""
            SELECT tipo || '|' || cantidad || '|' || motivo FROM movimientos_stock ORDER BY id DESC LIMIT 1
            """));
    }

    [Fact]
    public void Un_ajuste_puede_dejar_el_stock_en_cero_pero_no_negativo()
    {
        Assert.ThrowsAny<BusinessException>(() => _stock.Adjust("ALI-001", -21, "Merma"));
        Assert.Equal(20, _products.GetActiveByCode("ALI-001").Stock);

        Assert.Equal(0, _stock.Adjust("ALI-001", -20, "Merma").Stock);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void El_motivo_del_ajuste_es_obligatorio(string reason)
    {
        var before = Movements();

        Assert.ThrowsAny<BusinessException>(() => _stock.Adjust("ALI-001", 1, reason));

        Assert.Equal(before, Movements());
    }

    [Fact]
    public void Un_ajuste_de_cero_se_rechaza() =>
        Assert.ThrowsAny<BusinessException>(() => _stock.Adjust("ALI-001", 0, "Nada"));

    [Fact]
    public void Un_producto_inactivo_o_inexistente_se_rechaza()
    {
        _products.Deactivate("ALI-001");

        Assert.ThrowsAny<BusinessException>(() => _stock.AddEntry("ALI-001", 1));
        Assert.ThrowsAny<BusinessException>(() => _stock.AddEntry("NADA", 1));
    }
}
