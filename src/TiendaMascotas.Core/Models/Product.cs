namespace TiendaMascotas.Core.Models;

public record Product
{
    public long Id { get; init; }
    public required string Code { get; init; }
    public required string Name { get; init; }
    public string? Presentation { get; init; }
    public required long CategoryId { get; init; }
    public string CategoryName { get; init; } = "";
    public required long PriceCents { get; init; }
    public int Stock { get; init; }
    public int MinStock { get; init; }
    public DateOnly? ExpirationDate { get; init; }
    public bool IsActive { get; init; } = true;

    /// <summary>Si vence hoy, todavía se puede vender.</summary>
    public bool IsExpired(DateOnly today) => ExpirationDate < today;
}
