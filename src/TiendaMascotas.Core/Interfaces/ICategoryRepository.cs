using TiendaMascotas.Core.Models;

namespace TiendaMascotas.Core.Interfaces;

public interface ICategoryRepository
{
    IReadOnlyList<Category> GetAll();
    long Add(string name);
    bool Rename(long id, string name);
    bool Delete(long id);
}
