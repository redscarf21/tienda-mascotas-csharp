using TiendaMascotas.Api.Dtos;
using TiendaMascotas.Core.Models;

namespace TiendaMascotas.Api.Mapeos;

public static class ProductMapping
{
    public static ProductResponse ToResponse(this Product product) => new()
    {
        Id = product.Id,
        Code = product.Code,
        Name = product.Name,
        Presentation = product.Presentation,
        CategoryId = product.CategoryId,
        Price = Soles.FromCents(product.PriceCents),
        MinStock = product.MinStock,
        ExpirationDate = product.ExpirationDate,
        Stock = product.Stock,
        IsActive = product.IsActive
    };
}
