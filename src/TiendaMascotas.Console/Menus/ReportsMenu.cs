using TiendaMascotas.Core;
using TiendaMascotas.Core.Services;

namespace TiendaMascotas.ConsoleApp.Menus;

public class ReportsMenu(ReportService reports, bool debug)
{
    public void Run() => new Menu("Reportes", "Volver", debug,
        new MenuOption("1", "Ventas del día", ShowToday)).Run();

    private void ShowToday()
    {
        var report = reports.GetToday();
        Console.WriteLine($"Ventas del {Tables.Date(report.Date)}");
        Console.WriteLine($"Número de ventas: {report.SaleCount}");
        Console.WriteLine($"Total vendido: {Money.Format(report.TotalCents)}");
        if (report.SaleCount == 0)
            return;

        Console.WriteLine();
        Console.WriteLine("Por método de pago:");
        foreach (var m in report.ByMethod)
            Console.WriteLine($"  {Tables.Method(m.Method),-10} {m.SaleCount,4} {Money.Format(m.TotalCents),14}");

        Console.WriteLine();
        Console.WriteLine("Productos más vendidos:");
        foreach (var p in report.TopProducts)
            Console.WriteLine($"  {Tables.Cut(p.Code, 10),-10} {Tables.Cut(p.Name, 36),-36} {p.Quantity,6}");
    }
}
