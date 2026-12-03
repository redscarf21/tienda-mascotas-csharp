using TiendaMascotas.Core.Models;

namespace TiendaMascotas.Core.Interfaces;

public interface IProductRepository
{
    IReadOnlyList<Product> GetActive();
    IReadOnlyList<Product> SearchActive(string text);
    Product? GetByCode(string code);
    long Add(Product product);
    bool Update(Product product);
    bool Deactivate(long id);
}
