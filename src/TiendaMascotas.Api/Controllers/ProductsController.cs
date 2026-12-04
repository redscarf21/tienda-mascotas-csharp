using Microsoft.AspNetCore.Mvc;
using TiendaMascotas.Api.Dtos;
using TiendaMascotas.Api.Mapeos;
using TiendaMascotas.Core.Services;

namespace TiendaMascotas.Api.Controllers;

[ApiController]
[Route("api/productos")]
public class ProductsController(ProductService products) : ControllerBase
{
    [HttpGet]
    public ActionResult<ProductPageResponse> GetPage([FromQuery] ProductQuery query)
    {
        var page = products.GetPage(query.Search, query.IncludeInactive, query.Page, query.Size);
        return new ProductPageResponse
        {
            Items = [.. page.Items.Select(product => product.ToResponse())],
            Page = query.Page,
            Size = query.Size,
            Total = page.Total
        };
    }

    // Sin restricción en la ruta, un id que no es número responde 400 y no 404.
    [HttpGet("{id}")]
    public ActionResult<ProductResponse> GetById(long id) =>
        products.GetById(id) is { } product ? product.ToResponse() : NotFound();
}
