namespace TiendaMascotas.Core.Models;

public enum PaymentMethod
{
    Cash,
    Card,
    Wallet
}

public record SaleLine(long ProductId, string Code, string Name, int Quantity, long UnitPriceCents)
{
    public long SubtotalCents => Quantity * UnitPriceCents;
}

public record Sale
{
    public long Id { get; init; }
    public required DateTime Date { get; init; }
    public required PaymentMethod Method { get; init; }
    public required IReadOnlyList<SaleLine> Lines { get; init; }

    /// <summary>Solo tiene valor en efectivo.</summary>
    public long? ReceivedCents { get; init; }

    public long TotalCents => Lines.Sum(line => line.SubtotalCents);
    public long? ChangeCents => ReceivedCents - TotalCents;
}
