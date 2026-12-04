namespace TiendaMascotas.Api.Mapeos;

/// <summary>Conversión entre céntimos (dominio) y soles (API).</summary>
public static class Soles
{
    // Multiplicar por 0.01 conserva dos decimales: 1600 da 16.00 y no 16.
    public static decimal FromCents(long cents) => cents * 0.01m;

    public static decimal? FromCents(long? cents) => cents * 0.01m;
}
