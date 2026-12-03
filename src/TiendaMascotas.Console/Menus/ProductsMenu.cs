using TiendaMascotas.Core.Models;
using TiendaMascotas.Core.Services;

namespace TiendaMascotas.ConsoleApp.Menus;

public class ProductsMenu(ProductService products, CategoryService categories, bool debug)
{
    public void Run() => new Menu("Productos", "Volver", debug,
        new("1", "Listar", () => Tables.Products(products.GetActive())),
        new("2", "Buscar", () => Tables.Products(products.Search(ConsoleInput.Text("Código o nombre")))),
        new("3", "Crear", Create),
        new("4", "Editar", Edit),
        new("5", "Desactivar", Deactivate),
        new("6", "Categorías", RunCategories)).Run();

    private void Create()
    {
        var product = new Product
        {
            Code = ConsoleInput.Text("Código"),
            Name = ConsoleInput.Text("Nombre"),
            Presentation = ConsoleInput.Read("Presentación (opcional)"),
            CategoryId = AskCategory(),
            PriceCents = ConsoleInput.Amount("Precio en soles"),
            MinStock = ConsoleInput.Integer("Stock mínimo"),
            ExpirationDate = ConsoleInput.NewExpirationDate("Vencimiento")
        };
        products.Create(product);
        Console.WriteLine("Producto creado con stock 0. Registra su stock en el menú Stock.");
    }

    private void Edit()
    {
        var current = products.GetActiveByCode(ConsoleInput.Text("Código"));
        Console.WriteLine("Deja vacío un dato para conservarlo.");

        products.Update(current with
        {
            Code = Keep("Código", current.Code),
            Name = Keep("Nombre", current.Name),
            Presentation = KeepPresentation(current.Presentation),
            CategoryId = AskCategory(current.CategoryId),
            PriceCents = ConsoleInput.Amount("Precio en soles", current.PriceCents),
            MinStock = ConsoleInput.Integer("Stock mínimo", current.MinStock),
            ExpirationDate = ConsoleInput.ExpirationDate("Vencimiento", Tables.Date(current.ExpirationDate))
        });
        Console.WriteLine("Producto actualizado.");
    }

    private void Deactivate()
    {
        var product = products.GetActiveByCode(ConsoleInput.Text("Código"));
        if (!ConsoleInput.Confirm($"¿Desactivar {product.Name}?"))
            throw new CancelledException();
        products.Deactivate(product.Code);
        Console.WriteLine("Producto desactivado.");
    }

    private void RunCategories() => new Menu("Categorías", "Volver", debug,
        new("1", "Listar", ShowCategories),
        new("2", "Crear", () =>
        {
            categories.Create(ConsoleInput.Text("Nombre"));
            Console.WriteLine("Categoría creada.");
        }),
        new("3", "Renombrar", () =>
        {
            categories.Rename(AskCategory(), ConsoleInput.Text("Nombre nuevo"));
            Console.WriteLine("Categoría renombrada.");
        }),
        new("4", "Eliminar", () =>
        {
            categories.Delete(AskCategory());
            Console.WriteLine("Categoría eliminada.");
        })).Run();

    private void ShowCategories()
    {
        foreach (var category in categories.GetAll())
            Console.WriteLine($"{category.Id}. {category.Name}");
    }

    private int AskCategory(long? current = null)
    {
        ShowCategories();
        return ConsoleInput.Integer("Número de categoría", (int?)current);
    }

    private static string Keep(string label, string current)
    {
        var text = ConsoleInput.Read($"{label} [{current}]");
        return text.Length == 0 ? current : text;
    }

    private static string? KeepPresentation(string? current) =>
        ConsoleInput.Read($"Presentación (- la borra) [{current ?? "-"}]") switch
        {
            "" => current,
            "-" => null,
            var text => text
        };
}
