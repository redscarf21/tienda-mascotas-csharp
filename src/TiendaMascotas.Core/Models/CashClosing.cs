namespace TiendaMascotas.Core.Models;

public record CashClosing(
    long Id, DateTime Date, long InitialCents, long ExpectedCents, long CountedCents)
{
    /// <summary>Negativa si falta dinero, positiva si sobra.</summary>
    public long DifferenceCents => CountedCents - ExpectedCents;
}
