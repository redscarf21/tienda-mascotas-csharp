using TiendaMascotas.Core.Interfaces;
using TiendaMascotas.Core.Models;

namespace TiendaMascotas.Core.Services;

public class CashClosingService(ICashClosingRepository closings, IClock clock)
{
    public CashClosing Close(long initialCents, long countedCents)
    {
        if (initialCents < 0 || countedCents < 0)
            throw new BusinessException("Los montos de la caja no pueden ser negativos.");

        return closings.Close(clock.Now, initialCents, countedCents);
    }
}
