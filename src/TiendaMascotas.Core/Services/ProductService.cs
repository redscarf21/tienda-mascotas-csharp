using TiendaMascotas.Core.Interfaces;
using TiendaMascotas.Core.Models;

namespace TiendaMascotas.Core.Services;

public class ProductService(IProductRepository products, ICategoryRepository categories)
{
    public const int MaxPageSize = 100;

    public IReadOnlyList<Product> GetActive() => products.GetActive();

    public IReadOnlyList<Product> Search(string text) =>
        products.SearchActive(Validation.RequiredText(text, "búsqueda"));

    /// <summary>Lista paginada. Sin texto, incluye todos los nombres.</summary>
    public ProductPage GetPage(string? text, bool includeInactive, int page, int size)
    {
        if (page < 1)
            throw new BusinessException("La página mínima es 1.");
        if (size is < 1 or > MaxPageSize)
            throw new BusinessException($"El tamaño de página va de 1 a {MaxPageSize}.");
        return products.GetPage(Validation.OptionalText(text, "búsqueda", Validation.MaxTextLength), includeInactive, page, size);
    }

    /// <summary>Devuelve también los inactivos. Si no existe, devuelve null.</summary>
    public Product? GetById(long id) => products.GetById(id);

    public Product GetActiveById(long id) =>
        products.GetById(id) is { IsActive: true } product ? product : throw Missing();

    public Product GetActiveByCode(string code)
    {
        code = Validation.Code(code);
        var product = products.GetByCode(code)
            ?? throw new NotFoundException($"No existe un producto con el código {code}.");
        if (!product.IsActive)
            throw new ConflictException($"El producto {code} está inactivo.");
        return product;
    }

    /// <summary>Un producto nuevo empieza sin stock; el stock entra como movimiento.</summary>
    public long Create(Product product) => products.Add(Validate(product) with { Stock = 0, IsActive = true });

    public void Update(Product product)
    {
        if (!products.Update(Validate(product)))
            throw Missing();
    }

    public void Deactivate(string code) => Deactivate(GetActiveByCode(code).Id);

    public void Deactivate(long id)
    {
        if (!products.Deactivate(id))
            throw Missing();
    }

    private static NotFoundException Missing() => new("El producto no existe o está inactivo.");

    private Product Validate(Product product)
    {
        if (product.PriceCents <= 0)
            throw new BusinessException("El precio debe ser mayor que cero.");
        if (product.MinStock < 0)
            throw new BusinessException("El stock mínimo no puede ser negativo.");
        if (categories.GetAll().All(c => c.Id != product.CategoryId))
            throw new BusinessException("La categoría no existe.");

        return product with
        {
            Code = Validation.Code(product.Code),
            Name = Validation.RequiredText(product.Name, "nombre"),
            Presentation = Validation.OptionalText(
                product.Presentation, "presentación", Validation.MaxPresentationLength)
        };
    }
}
