using TiendaMascotas.Core;
using TiendaMascotas.Core.Models;

namespace TiendaMascotas.ConsoleApp.Menus;

public static class Tables
{
    public static void Products(IReadOnlyList<Product> products)
    {
        if (products.Count == 0)
        {
            Console.WriteLine("No hay productos para mostrar.");
            return;
        }

        Console.WriteLine($"{"Código",-10} {"Producto",-36} {"Presentación",-18} {"Precio",12} {"Stock",6} {"Mín.",5}  Vence");
        foreach (var p in products)
        {
            Console.WriteLine(
                $"{Cut(p.Code, 10),-10} {Cut(p.Name, 36),-36} {Cut(p.Presentation ?? "-", 18),-18} " +
                $"{Money.Format(p.PriceCents),12} {p.Stock,6} {p.MinStock,5}  {Date(p.ExpirationDate)}");
        }
    }

    public static string Date(DateOnly? date) => date?.ToString("yyyy-MM-dd") ?? "-";

    public static string Method(PaymentMethod method) => method switch
    {
        PaymentMethod.Cash => "Efectivo",
        PaymentMethod.Card => "Tarjeta",
        _ => "Billetera"
    };

    public static string Cut(string text, int length) => text.Length <= length ? text : text[..(length - 3)] + "...";
}
