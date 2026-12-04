namespace TiendaMascotas.Core.Models;

/// <summary>Una página de productos y cuántos hay en total.</summary>
public record ProductPage(IReadOnlyList<Product> Items, int Total);
