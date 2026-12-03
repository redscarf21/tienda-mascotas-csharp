using TiendaMascotas.Core;
using TiendaMascotas.Core.Services;

namespace TiendaMascotas.ConsoleApp.Menus;

public class CashClosingMenu(CashClosingService closings, bool debug)
{
    public void Run() => Menu.RunSafely(Close, debug);

    private void Close()
    {
        Console.WriteLine("=== Cierre de caja ===");
        var initial = ConsoleInput.Amount("Efectivo inicial");
        var counted = ConsoleInput.Amount("Efectivo contado");
        if (!ConsoleInput.Confirm("¿Cerrar la caja?"))
            throw new CancelledException();

        var closing = closings.Close(initial, counted);
        Console.WriteLine();
        Console.WriteLine($"Cierre {closing.Id}");
        Console.WriteLine($"{"Efectivo inicial",-20} {Money.Format(closing.InitialCents),14}");
        Console.WriteLine($"{"Ventas en efectivo",-20} {Money.Format(closing.ExpectedCents - closing.InitialCents),14}");
        Console.WriteLine($"{"Efectivo esperado",-20} {Money.Format(closing.ExpectedCents),14}");
        Console.WriteLine($"{"Efectivo contado",-20} {Money.Format(closing.CountedCents),14}");
        Console.WriteLine($"{"Diferencia",-20} {Money.Format(closing.DifferenceCents),14}  {Meaning(closing.DifferenceCents)}");
    }

    private static string Meaning(long difference) => difference switch
    {
        < 0 => "(falta dinero)",
        > 0 => "(sobra dinero)",
        _ => "(cuadra)"
    };
}
