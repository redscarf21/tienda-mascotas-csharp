using TiendaMascotas.Core;
using TiendaMascotas.Core.Services;
using TiendaMascotas.Data.Repositories;

namespace TiendaMascotas.Tests;

public sealed class ProductPageTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly ProductService _products;

    public ProductPageTests() =>
        _products = new ProductService(new ProductRepository(_db.Connections), new CategoryRepository(_db.Connections));

    public void Dispose() => _db.Dispose();

    [Theory]
    [InlineData(0, 10)]
    [InlineData(-1, 10)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public void Rechaza_paginas_fuera_de_rango(int page, int size)
    {
        Assert.ThrowsAny<BusinessException>(() => _products.GetPage(null, false, page, size));
    }

    [Fact]
    public void El_total_no_depende_de_la_pagina()
    {
        var page = _products.GetPage(null, false, 2, 10);

        Assert.Equal(5, page.Items.Count);
        Assert.Equal(15, page.Total);
    }

    [Fact]
    public void Busca_por_id_y_devuelve_null_si_no_existe()
    {
        var product = _products.GetActiveByCode("ALI-001");

        Assert.Equal(product, _products.GetById(product.Id));
        Assert.Null(_products.GetById(999));
    }
}
