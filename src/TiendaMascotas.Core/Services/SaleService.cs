using TiendaMascotas.Core.Interfaces;
using TiendaMascotas.Core.Models;

namespace TiendaMascotas.Core.Services;

public class SaleService(ProductService products, ISaleRepository sales, IClock clock)
{
    /// <summary>Si el ítem no se puede vender, el carrito queda como estaba.</summary>
    public void AddItem(Cart cart, string code, int quantity)
    {
        if (quantity <= 0)
            throw new BusinessException("La cantidad debe ser mayor que cero.");

        var product = products.GetActiveByCode(code);
        if (product.IsExpired(clock.Today()))
            throw new ConflictException($"{product.Name} venció el {product.ExpirationDate:yyyy-MM-dd} y no se puede vender.");

        // Se resta en vez de sumar para no pasar el límite de int.
        var available = product.Stock - cart.QuantityOf(product.Id);
        if (quantity > available)
            throw new ConflictException($"Stock insuficiente de {product.Name}. Puedes agregar hasta {Math.Max(available, 0)}.");

        cart.Add(product, quantity);
    }

    public Sale Register(Cart cart, PaymentMethod method, long? receivedCents = null)
    {
        if (cart.IsEmpty)
            throw new BusinessException("La venta no tiene ítems.");

        if (method == PaymentMethod.Cash)
        {
            if (receivedCents is null)
                throw new BusinessException("Falta el monto recibido.");
            if (receivedCents < cart.TotalCents)
                throw new BusinessException($"El monto recibido no alcanza. El total es {Money.Format(cart.TotalCents)}.");
        }
        else if (receivedCents is not null)
        {
            throw new BusinessException("El monto recibido solo se registra en efectivo.");
        }

        var sale = new Sale
        {
            Date = clock.Now,
            Method = method,
            Lines = [.. cart.Lines],
            ReceivedCents = receivedCents
        };
        return sale with { Id = sales.Register(sale) };
    }

    /// <summary>Si no existe, devuelve null.</summary>
    public Sale? GetById(long id) => sales.GetById(id);

    public IReadOnlyList<Sale> GetByDay(DateOnly date) => sales.GetByDay(date);
}
