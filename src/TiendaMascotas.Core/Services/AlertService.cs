using TiendaMascotas.Core.Interfaces;
using TiendaMascotas.Core.Models;

namespace TiendaMascotas.Core.Services;

public class AlertService(IAlertRepository alerts, IClock clock)
{
    public const int WarningDays = 30;
    public const int MaxWarningDays = 365;

    public IReadOnlyList<Product> GetLowStock() => alerts.GetLowStock();

    /// <summary>Vencidos y los que vencen dentro de esos días, contando hoy.</summary>
    public IReadOnlyList<Product> GetExpiredOrExpiring(int days = WarningDays)
    {
        if (days is < 0 or > MaxWarningDays)
            throw new BusinessException($"Los días van de 0 a {MaxWarningDays}.");
        return alerts.GetExpiringUntil(clock.Today().AddDays(days));
    }

    /// <summary>Negativo si ya venció. Null si el producto no vence.</summary>
    public int? DaysLeft(Product product) => product.ExpirationDate?.DayNumber - clock.Today().DayNumber;

    public bool IsExpired(Product product) => product.IsExpired(clock.Today());
}
