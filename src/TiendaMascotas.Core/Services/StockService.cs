using TiendaMascotas.Core.Interfaces;
using TiendaMascotas.Core.Models;

namespace TiendaMascotas.Core.Services;

public class StockService(ProductService products, IStockRepository stock, IClock clock)
{
    public const int MaxQuantity = 100_000;

    public Product AddEntry(string code, int quantity) =>
        AddEntry(() => products.GetActiveByCode(code), quantity);

    public Product AddEntry(long id, int quantity) =>
        AddEntry(() => products.GetActiveById(id), quantity);

    /// <summary>Cantidad positiva si sobran unidades, negativa si faltan.</summary>
    public Product Adjust(string code, int quantity, string reason) =>
        Adjust(() => products.GetActiveByCode(code), quantity, reason);

    public Product Adjust(long id, int quantity, string reason) =>
        Adjust(() => products.GetActiveById(id), quantity, reason);

    private Product AddEntry(Func<Product> find, int quantity)
    {
        if (quantity <= 0)
            throw new BusinessException("La cantidad debe ser mayor que cero.");
        CheckLimit(quantity);

        return Apply(find, StockMovementType.Entry, quantity, null);
    }

    private Product Adjust(Func<Product> find, int quantity, string reason)
    {
        if (quantity == 0)
            throw new BusinessException("El ajuste no puede ser cero.");
        CheckLimit(quantity);

        return Apply(find, StockMovementType.Adjustment, quantity, Validation.RequiredText(reason, "motivo"));
    }

    private Product Apply(Func<Product> find, StockMovementType type, int quantity, string? reason)
    {
        var product = find();
        if (!stock.Apply(new StockMovement(product.Id, type, quantity, clock.Now, reason)))
            throw new ConflictException($"El stock no puede quedar negativo. Stock actual: {product.Stock}.");
        return find();
    }

    private static void CheckLimit(int quantity)
    {
        if (quantity is > MaxQuantity or < -MaxQuantity)
            throw new BusinessException($"La cantidad máxima por operación es {MaxQuantity}.");
    }
}
