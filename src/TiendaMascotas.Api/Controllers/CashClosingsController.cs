using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using TiendaMascotas.Api.Dtos;
using TiendaMascotas.Api.Mapeos;
using TiendaMascotas.Core.Services;

namespace TiendaMascotas.Api.Controllers;

[ApiController]
[Route("api/cierres-caja")]
public class CashClosingsController(CashClosingService closings) : ControllerBase
{
    /// <summary>Sin Location: la API no tiene una ruta para consultar un cierre.</summary>
    [HttpPost]
    public ActionResult<CashClosingResponse> Close(
        [Required(ErrorMessage = ProductsController.BodyRequired)] CashClosingRequest request) =>
        StatusCode(StatusCodes.Status201Created,
            closings.Close(request.Initial!.Value.Cents!.Value, request.Counted!.Value.Cents!.Value).ToResponse());
}
