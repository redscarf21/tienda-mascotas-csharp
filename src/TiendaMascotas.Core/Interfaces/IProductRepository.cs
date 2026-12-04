using TiendaMascotas.Core.Models;

namespace TiendaMascotas.Core.Interfaces;

public interface IProductRepository
{
    IReadOnlyList<Product> GetActive();
    IReadOnlyList<Product> SearchActive(string text);
    /// <summary>Página de productos. Sin texto, no filtra por nombre ni código.</summary>
    ProductPage GetPage(string? text, bool includeInactive, int page, int size);

    Product? GetById(long id);

    Product? GetByCode(string code);
    long Add(Product product);
    bool Update(Product product);
    bool Deactivate(long id);
}
