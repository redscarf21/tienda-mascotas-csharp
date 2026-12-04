using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using TiendaMascotas.Api.Dtos;
using TiendaMascotas.Api.Mapeos;
using TiendaMascotas.Core;
using TiendaMascotas.Core.Models;
using TiendaMascotas.Core.Services;

namespace TiendaMascotas.Api.Controllers;

[ApiController]
[Route("api/ventas")]
public class SalesController(SaleService sales) : ControllerBase
{
    [HttpPost]
    public ActionResult<SaleResponse> Register([Required(ErrorMessage = ProductsController.BodyRequired)] SaleRequest request)
    {
        // Las mismas reglas que la consola: el carrito junta los ítems y el servicio decide.
        var cart = new Cart();
        foreach (var item in request.Items!)
            sales.AddItem(cart, item.Code!, item.Quantity!.Value);

        var id = sales.Register(cart, request.Method!.ToPaymentMethod(), request.Received?.Cents).Id;
        return CreatedAtAction(nameof(GetById), new { id }, Find(id));
    }

    [HttpGet("{id}")]
    public ActionResult<SaleResponse> GetById(long id) => Find(id);

    [HttpGet]
    public ActionResult<IReadOnlyList<SaleResponse>> GetByDay(
        [FromQuery(Name = "fecha"), Required(ErrorMessage = "La fecha es obligatoria."), IsoDate] string? date) =>
        sales.GetByDay(IsoDateAttribute.Parse(date!)).Select(sale => sale.ToResponse()).ToList();

    private SaleResponse Find(long id) =>
        sales.GetById(id)?.ToResponse() ?? throw new NotFoundException($"No existe una venta con el id {id}.");
}
