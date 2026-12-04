using TiendaMascotas.Api.Dtos;
using TiendaMascotas.Core.Models;

namespace TiendaMascotas.Api.Mapeos;

public static class ProductMapping
{
    /// <summary>Recibe una petición ya validada.</summary>
    public static Product ToProduct(this ProductRequest request, long id = 0) => new()
    {
        Id = id,
        Code = request.Code!,
        Name = request.Name!,
        Presentation = request.Presentation,
        CategoryId = request.CategoryId!.Value,
        PriceCents = request.Price!.Value.Cents!.Value,
        MinStock = request.MinStock!.Value,
        ExpirationDate = request.ExpirationDate
    };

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
