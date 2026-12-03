using TiendaMascotas.Core;
using TiendaMascotas.Core.Models;
using TiendaMascotas.Core.Services;

namespace TiendaMascotas.ConsoleApp.Menus;

public class SaleMenu(SaleService sales, bool debug)
{
    private Cart _cart = new();

    public void Run()
    {
        _cart = new Cart();
        new Menu("Nueva venta", "Volver (descarta el carrito)", debug,
            new("1", "Agregar ítem", AddItem),
            new("2", "Ver carrito", ShowCart),
            new("3", "Quitar ítem", RemoveItem),
            new("4", "Cobrar", Charge)).Run();
    }

    private void AddItem()
    {
        sales.AddItem(_cart, ConsoleInput.Text("Código"), ConsoleInput.Integer("Cantidad"));
        ShowCart();
    }

    private void RemoveItem()
    {
        Console.WriteLine(_cart.Remove(ConsoleInput.Text("Código"))
            ? "Ítem quitado."
            : "Ese producto no está en el carrito.");
    }

    private void ShowCart()
    {
        if (_cart.IsEmpty)
        {
            Console.WriteLine("El carrito está vacío.");
            return;
        }

        Console.WriteLine($"{"Código",-10} {"Producto",-36} {"Cant.",6} {"Precio",12} {"Subtotal",14}");
        foreach (var line in _cart.Lines)
        {
            Console.WriteLine(
                $"{Tables.Cut(line.Code, 10),-10} {Tables.Cut(line.Name, 36),-36} {line.Quantity,6} " +
                $"{Money.Format(line.UnitPriceCents),12} {Money.Format(line.SubtotalCents),14}");
        }
        Console.WriteLine($"Total: {Money.Format(_cart.TotalCents)}");
    }

    private void Charge()
    {
        ShowCart();
        if (_cart.IsEmpty)
            return;

        var method = AskMethod();
        long? received = method == PaymentMethod.Cash ? AskReceived() : null;
        if (!ConsoleInput.Confirm("¿Registrar la venta?"))
            throw new CancelledException();

        var sale = sales.Register(_cart, method, received);
        _cart = new Cart();
        Console.WriteLine($"Venta {sale.Id} registrada. Total: {Money.Format(sale.TotalCents)}.");
        if (sale.ChangeCents is { } change)
            Console.WriteLine($"Vuelto: {Money.Format(change)}.");
    }

    private static PaymentMethod AskMethod()
    {
        while (true)
        {
            Console.WriteLine("1. Efectivo  2. Tarjeta  3. Billetera");
            switch (ConsoleInput.Text("Método de pago"))
            {
                case "1": return PaymentMethod.Cash;
                case "2": return PaymentMethod.Card;
                case "3": return PaymentMethod.Wallet;
                default: Console.WriteLine("Elige 1, 2 o 3."); break;
            }
        }
    }

    private long AskReceived()
    {
        while (true)
        {
            var received = ConsoleInput.Amount("Monto recibido");
            if (received >= _cart.TotalCents)
                return received;
            Console.WriteLine($"No alcanza. El total es {Money.Format(_cart.TotalCents)}.");
        }
    }
}
