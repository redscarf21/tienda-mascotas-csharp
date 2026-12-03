namespace TiendaMascotas.Core.Models;

public enum StockMovementType
{
    Entry,
    Sale,
    Adjustment
}

/// <summary>La cantidad lleva signo: positiva suma, negativa resta.</summary>
public record StockMovement(
    long ProductId, StockMovementType Type, int Quantity, DateTime Date, string? Reason = null);
