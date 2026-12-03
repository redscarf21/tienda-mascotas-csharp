using TiendaMascotas.Core.Models;

namespace TiendaMascotas.Core.Interfaces;

public interface IStockRepository
{
    /// <summary>Cambia el stock y guarda el movimiento, o no hace nada y devuelve false.</summary>
    bool Apply(StockMovement movement);
}
