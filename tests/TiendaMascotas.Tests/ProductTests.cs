using TiendaMascotas.Core;
using TiendaMascotas.Core.Models;
using TiendaMascotas.Core.Services;
using TiendaMascotas.Data.Repositories;

namespace TiendaMascotas.Tests;

public sealed class ProductTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly ProductService _products;
    private readonly CategoryService _categories;

    public ProductTests()
    {
        var categories = new CategoryRepository(_db.Connections);
        _products = new ProductService(new ProductRepository(_db.Connections), categories);
        _categories = new CategoryService(categories);
    }

    public void Dispose() => _db.Dispose();

    private static Product NewProduct() => new()
    {
        Code = "new-001",
        Name = "Hueso Ñandú",
        Presentation = "Bolsa de 2 unidades",
        CategoryId = 1,
        PriceCents = 1250,
        MinStock = 3,
        ExpirationDate = new DateOnly(2027, 2, 28)
    };

    [Fact]
    public void Crea_y_lee_un_producto_con_todos_sus_datos()
    {
        var id = _products.Create(NewProduct() with { Stock = 50 });

        var saved = _products.GetActiveByCode(" New-001 ");

        Assert.Equal(NewProduct() with { Id = id, Code = "NEW-001", CategoryName = "Alimento" }, saved);
    }

    [Fact]
    public void Un_producto_puede_no_tener_fecha_ni_presentacion()
    {
        _products.Create(NewProduct() with { ExpirationDate = null, Presentation = "  " });

        var saved = _products.GetActiveByCode("NEW-001");

        Assert.Null(saved.ExpirationDate);
        Assert.Null(saved.Presentation);
    }

    [Fact]
    public void Codigo_duplicado_al_crear_da_un_mensaje_claro()
    {
        var error = Assert.ThrowsAny<BusinessException>(
            () => _products.Create(NewProduct() with { Code = "ali-001" }));

        Assert.Equal("Ya existe un producto con el código ALI-001.", error.Message);
        Assert.Equal(15, _db.Scalar("SELECT COUNT(*) FROM productos"));
    }

    [Fact]
    public void Codigo_duplicado_al_editar_se_rechaza()
    {
        var product = _products.GetActiveByCode("ALI-002");

        Assert.ThrowsAny<BusinessException>(() => _products.Update(product with { Code = "ALI-001" }));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-100)]
    public void El_precio_debe_ser_mayor_que_cero(long price) =>
        Assert.ThrowsAny<BusinessException>(() => _products.Create(NewProduct() with { PriceCents = price }));

    [Fact]
    public void Rechaza_textos_vacios_o_largos_y_datos_invalidos()
    {
        Assert.ThrowsAny<BusinessException>(() => _products.Create(NewProduct() with { Code = " " }));
        Assert.ThrowsAny<BusinessException>(() => _products.Create(NewProduct() with { Name = "" }));
        Assert.ThrowsAny<BusinessException>(() => _products.Create(NewProduct() with { Name = new string('a', 101) }));
        Assert.ThrowsAny<BusinessException>(
            () => _products.Create(NewProduct() with { Presentation = new string('a', 61) }));
        Assert.ThrowsAny<BusinessException>(() => _products.Create(NewProduct() with { CategoryId = 99 }));
        Assert.ThrowsAny<BusinessException>(() => _products.Create(NewProduct() with { MinStock = -1 }));
        _products.Create(NewProduct() with { Name = new string('a', 100), Presentation = new string('a', 60) });
    }

    [Fact]
    public void Editar_cambia_los_datos_sin_tocar_el_stock()
    {
        var product = _products.GetActiveByCode("ALI-001");

        _products.Update(product with { Name = "Otro nombre", PriceCents = 999, Stock = 1000 });

        var saved = _products.GetActiveByCode("ALI-001");
        Assert.Equal("Otro nombre", saved.Name);
        Assert.Equal(999, saved.PriceCents);
        Assert.Equal(20, saved.Stock);
    }

    [Fact]
    public void Un_producto_desactivado_no_aparece_pero_sigue_en_la_base()
    {
        _products.Deactivate("ALI-001");

        Assert.DoesNotContain(_products.GetActive(), p => p.Code == "ALI-001");
        Assert.Empty(_products.Search("ALI-001"));
        Assert.ThrowsAny<BusinessException>(() => _products.GetActiveByCode("ALI-001"));
        Assert.Equal(1, _db.Scalar("SELECT COUNT(*) FROM productos WHERE codigo = 'ALI-001' AND activo = 0"));
    }

    [Theory]
    [InlineData("hig-00", 3)]
    [InlineData("PELUNZO", 3)]
    [InlineData("%", 0)]
    [InlineData("' OR 1=1 --", 0)]
    public void Busca_por_codigo_o_nombre(string text, int expected) =>
        Assert.Equal(expected, _products.Search(text).Count);

    [Fact]
    public void Crea_renombra_y_elimina_una_categoria()
    {
        var id = _categories.Create("Acuarios");
        _categories.Rename(id, "Peces");
        Assert.Contains(new Category(id, "Peces"), _categories.GetAll());

        _categories.Delete(id);
        Assert.Equal(3, _categories.GetAll().Count);
    }

    [Fact]
    public void No_se_repite_ni_se_elimina_una_categoria_en_uso()
    {
        Assert.ThrowsAny<BusinessException>(() => _categories.Create("Alimento"));
        Assert.ThrowsAny<BusinessException>(() => _categories.Rename(2, "Alimento"));
        Assert.ThrowsAny<BusinessException>(() => _categories.Delete(1));
        Assert.ThrowsAny<BusinessException>(() => _categories.Delete(99));
    }
}
