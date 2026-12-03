using TiendaMascotas.Core.Interfaces;
using TiendaMascotas.Core.Models;

namespace TiendaMascotas.Core.Services;

public class CategoryService(ICategoryRepository categories)
{
    public IReadOnlyList<Category> GetAll() => categories.GetAll();

    public long Create(string name) => categories.Add(Validation.RequiredText(name, "nombre"));

    public void Rename(long id, string name)
    {
        if (!categories.Rename(id, Validation.RequiredText(name, "nombre")))
            throw new BusinessException("La categoría no existe.");
    }

    public void Delete(long id)
    {
        if (!categories.Delete(id))
            throw new BusinessException("La categoría no existe.");
    }
}
