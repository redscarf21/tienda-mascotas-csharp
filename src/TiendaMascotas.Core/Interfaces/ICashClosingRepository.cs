using TiendaMascotas.Core.Models;

namespace TiendaMascotas.Core.Interfaces;

public interface ICashClosingRepository
{
    /// <summary>Guarda el cierre y le asigna las ventas en efectivo que aún no tenían uno.</summary>
    CashClosing Close(DateTime date, long initialCents, long countedCents);
}
