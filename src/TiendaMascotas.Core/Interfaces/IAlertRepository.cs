using TiendaMascotas.Core.Models;

namespace TiendaMascotas.Core.Interfaces;

public interface IAlertRepository
{
    IReadOnlyList<Product> GetLowStock();

    /// <summary>Productos activos que vencen hasta esa fecha, incluidos los ya vencidos.</summary>
    IReadOnlyList<Product> GetExpiringUntil(DateOnly limit);
}
