using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using TiendaMascotas.Api.Dtos;
using TiendaMascotas.Api.Mapeos;
using TiendaMascotas.Core;
using TiendaMascotas.Core.Services;

namespace TiendaMascotas.Api.Controllers;

[ApiController]
[Route("api/productos")]
public class ProductsController(ProductService products, StockService stock) : ControllerBase
{
    internal const string BodyRequired = "El cuerpo de la petición es obligatorio.";

    [HttpGet]
    public ActionResult<ProductPageResponse> GetPage(
        [FromQuery(Name = "buscar"), StringLength(100, ErrorMessage = "La búsqueda admite hasta {1} caracteres.")]
        string? search = null,
        [FromQuery(Name = "incluirInactivos")]
        bool includeInactive = false,
        [FromQuery(Name = "pagina"), Range(1, int.MaxValue, ErrorMessage = "La página mínima es 1.")]
        int page = 1,
        [FromQuery(Name = "tamano"), Range(1, ProductService.MaxPageSize, ErrorMessage = "El tamaño de página va de {1} a {2}.")]
        int size = 20)
    {
        var result = products.GetPage(search, includeInactive, page, size);
        return new ProductPageResponse
        {
            Items = [.. result.Items.Select(product => product.ToResponse())],
            Page = page,
            Size = size,
            Total = result.Total
        };
    }

    // Sin restricción en la ruta, un id que no es número responde 400 y no 404.
    [HttpGet("{id}")]
    public ActionResult<ProductResponse> GetById(long id) => Find(id);

    [HttpPost]
    public ActionResult<ProductResponse> Create([Required(ErrorMessage = BodyRequired)] ProductRequest request)
    {
        var id = products.Create(request.ToProduct());
        return CreatedAtAction(nameof(GetById), new { id }, Find(id));
    }

    [HttpPut("{id}")]
    public ActionResult<ProductResponse> Update(long id, [Required(ErrorMessage = BodyRequired)] ProductRequest request)
    {
        products.Update(request.ToProduct(id));
        return Find(id);
    }

    /// <summary>Baja lógica: el producto queda inactivo.</summary>
    [HttpDelete("{id}")]
    public IActionResult Deactivate(long id)
    {
        products.Deactivate(id);
        return NoContent();
    }

    [HttpPost("{id}/entradas")]
    public ActionResult<ProductResponse> AddEntry(long id, [Required(ErrorMessage = BodyRequired)] StockEntryRequest request) =>
        stock.AddEntry(id, request.Quantity!.Value).ToResponse();

    [HttpPost("{id}/ajustes")]
    public ActionResult<ProductResponse> Adjust(long id, [Required(ErrorMessage = BodyRequired)] StockAdjustmentRequest request) =>
        stock.Adjust(id, request.Quantity!.Value, request.Reason!).ToResponse();

    private ProductResponse Find(long id) =>
        products.GetById(id)?.ToResponse() ?? throw new NotFoundException($"No existe un producto con el id {id}.");
}
