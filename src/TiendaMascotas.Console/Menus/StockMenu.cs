using TiendaMascotas.Core.Services;

namespace TiendaMascotas.ConsoleApp.Menus;

public class StockMenu(ProductService products, StockService stock, bool debug)
{
    public void Run() => new Menu("Stock", "Volver", debug,
        new("1", "Registrar entrada", AddEntry),
        new("2", "Ajustar", Adjust)).Run();

    private void AddEntry()
    {
        var code = AskProduct();
        var updated = stock.AddEntry(code, ConsoleInput.Integer("Cantidad que entra"));
        Console.WriteLine($"Stock nuevo: {updated.Stock}.");
    }

    private void Adjust()
    {
        var code = AskProduct();
        var quantity = ConsoleInput.Integer("Diferencia (por ejemplo -2 o 3)");
        var updated = stock.Adjust(code, quantity, ConsoleInput.Text("Motivo"));
        Console.WriteLine($"Stock nuevo: {updated.Stock}.");
    }

    private string AskProduct()
    {
        var product = products.GetActiveByCode(ConsoleInput.Text("Código"));
        Console.WriteLine($"{product.Name}. Stock actual: {product.Stock}.");
        return product.Code;
    }
}
