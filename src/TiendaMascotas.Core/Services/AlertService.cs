using TiendaMascotas.Core.Interfaces;
using TiendaMascotas.Core.Models;

namespace TiendaMascotas.Core.Services;

public class AlertService(IAlertRepository alerts, IClock clock)
{
    public const int WarningDays = 30;

    public IReadOnlyList<Product> GetLowStock() => alerts.GetLowStock();

    public IReadOnlyList<Product> GetExpiredOrExpiring() =>
        alerts.GetExpiringUntil(clock.Today().AddDays(WarningDays));

    public bool IsExpired(Product product) => product.IsExpired(clock.Today());
}
