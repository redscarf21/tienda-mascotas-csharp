using TiendaMascotas.Core.Models;

namespace TiendaMascotas.Core.Interfaces;

public interface ISaleRepository
{
    /// <summary>Guarda la venta completa y descuenta el stock en una transacción. Devuelve su número.</summary>
    long Register(Sale sale);
}
