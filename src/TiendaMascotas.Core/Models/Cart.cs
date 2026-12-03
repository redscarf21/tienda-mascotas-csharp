namespace TiendaMascotas.Core.Models;

/// <summary>Ítems elegidos que todavía no son una venta. Cada producto ocupa una sola línea.</summary>
public class Cart
{
    private readonly List<SaleLine> _lines = [];

    public IReadOnlyList<SaleLine> Lines => _lines;
    public bool IsEmpty => _lines.Count == 0;
    public long TotalCents => _lines.Sum(line => line.SubtotalCents);

    public int QuantityOf(long productId) => _lines.Find(line => line.ProductId == productId)?.Quantity ?? 0;

    internal void Add(Product product, int quantity)
    {
        var index = _lines.FindIndex(line => line.ProductId == product.Id);
        if (index >= 0)
            _lines[index] = _lines[index] with { Quantity = _lines[index].Quantity + quantity };
        else
            _lines.Add(new SaleLine(product.Id, product.Code, product.Name, quantity, product.PriceCents));
    }

    public bool Remove(string code) =>
        _lines.RemoveAll(line => string.Equals(line.Code, code.Trim(), StringComparison.OrdinalIgnoreCase)) > 0;
}
