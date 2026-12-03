using TiendaMascotas.Core.Interfaces;
using TiendaMascotas.Core.Models;

namespace TiendaMascotas.Core.Services;

public class ProductService(IProductRepository products, ICategoryRepository categories)
{
    public IReadOnlyList<Product> GetActive() => products.GetActive();

    public IReadOnlyList<Product> Search(string text) =>
        products.SearchActive(Validation.RequiredText(text, "búsqueda"));

    public Product GetActiveByCode(string code)
    {
        code = Validation.Code(code);
        var product = products.GetByCode(code)
            ?? throw new BusinessException($"No existe un producto con el código {code}.");
        if (!product.IsActive)
            throw new BusinessException($"El producto {code} está inactivo.");
        return product;
    }

    /// <summary>Un producto nuevo empieza sin stock; el stock entra como movimiento.</summary>
    public long Create(Product product) => products.Add(Validate(product) with { Stock = 0, IsActive = true });

    public void Update(Product product)
    {
        if (!products.Update(Validate(product)))
            throw new BusinessException("El producto no existe o está inactivo.");
    }

    public void Deactivate(string code) => products.Deactivate(GetActiveByCode(code).Id);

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
