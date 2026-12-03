namespace TiendaMascotas.Core.Models;

public record MethodTotal(PaymentMethod Method, int SaleCount, long TotalCents);

public record TopProduct(string Code, string Name, int Quantity);

public record DailyReport(DateOnly Date, IReadOnlyList<MethodTotal> ByMethod, IReadOnlyList<TopProduct> TopProducts)
{
    public int SaleCount => ByMethod.Sum(m => m.SaleCount);
    public long TotalCents => ByMethod.Sum(m => m.TotalCents);
}
