using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using TiendaMascotas.Api.Dtos;
using TiendaMascotas.Api.Mapeos;
using TiendaMascotas.Core.Services;

namespace TiendaMascotas.Api.Controllers;

[ApiController]
[Route("api/alertas")]
public class AlertsController(AlertService alerts) : ControllerBase
{
    [HttpGet("stock-bajo")]
    public ActionResult<IReadOnlyList<ProductResponse>> GetLowStock() =>
        alerts.GetLowStock().Select(product => product.ToResponse()).ToList();

    /// <summary>Vencidos y los que vencen dentro de esos días, contando hoy.</summary>
    [HttpGet("por-vencer")]
    public ActionResult<IReadOnlyList<ExpiringProductResponse>> GetExpiring(
        [FromQuery(Name = "dias"), Range(0, AlertService.MaxWarningDays, ErrorMessage = "Los días van de {1} a {2}.")]
        int days = AlertService.WarningDays) =>
        // Solo aparecen productos con fecha, así que DaysLeft siempre tiene valor.
        alerts.GetExpiredOrExpiring(days).Select(product => product.ToExpiringResponse(alerts.DaysLeft(product)!.Value)).ToList();
}
