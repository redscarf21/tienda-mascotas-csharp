using TiendaMascotas.Core.Interfaces;
using TiendaMascotas.Core.Models;

namespace TiendaMascotas.Core.Services;

public class StockService(ProductService products, IStockRepository stock, IClock clock)
{
    public const int MaxQuantity = 100_000;

    public Product AddEntry(string code, int quantity)
    {
        if (quantity <= 0)
            throw new BusinessException("La cantidad debe ser mayor que cero.");
        CheckLimit(quantity);

        return Apply(code, StockMovementType.Entry, quantity, null);
    }

    /// <summary>Cantidad positiva si sobran unidades, negativa si faltan.</summary>
    public Product Adjust(string code, int quantity, string reason)
    {
        if (quantity == 0)
            throw new BusinessException("El ajuste no puede ser cero.");
        CheckLimit(quantity);

        return Apply(code, StockMovementType.Adjustment, quantity, Validation.RequiredText(reason, "motivo"));
    }

    private Product Apply(string code, StockMovementType type, int quantity, string? reason)
    {
        var product = products.GetActiveByCode(code);
        if (!stock.Apply(new StockMovement(product.Id, type, quantity, clock.Now, reason)))
            throw new BusinessException($"El stock no puede quedar negativo. Stock actual: {product.Stock}.");
        return products.GetActiveByCode(code);
    }

    private static void CheckLimit(int quantity)
    {
        if (quantity is > MaxQuantity or < -MaxQuantity)
            throw new BusinessException($"La cantidad máxima por operación es {MaxQuantity}.");
    }
}
