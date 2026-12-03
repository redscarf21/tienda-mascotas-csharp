using TiendaMascotas.Core.Services;

namespace TiendaMascotas.ConsoleApp.Menus;

public class AlertsMenu(AlertService alerts, bool debug)
{
    public void Run() => new Menu("Alertas", "Volver", debug,
        new("1", "Stock bajo", () => Tables.Products(alerts.GetLowStock())),
        new("2", "Por vencer o vencidos", ShowExpiring)).Run();

    private void ShowExpiring()
    {
        var products = alerts.GetExpiredOrExpiring();
        if (products.Count == 0)
        {
            Console.WriteLine($"No hay productos vencidos ni que venzan en {AlertService.WarningDays} días.");
            return;
        }

        Console.WriteLine($"{"Vence",-11} {"Estado",-11} {"Código",-10} {"Producto",-36} {"Stock",6}");
        foreach (var p in products)
        {
            var status = alerts.IsExpired(p) ? "VENCIDO" : "Por vencer";
            Console.WriteLine(
                $"{Tables.Date(p.ExpirationDate),-11} {status,-11} {Tables.Cut(p.Code, 10),-10} " +
                $"{Tables.Cut(p.Name, 36),-36} {p.Stock,6}");
        }
    }
}
