using Microsoft.AspNetCore.Mvc;
using TiendaMascotas.Api.Dtos;
using TiendaMascotas.Api.Mapeos;
using TiendaMascotas.Core.Services;

namespace TiendaMascotas.Api.Controllers;

[ApiController]
[Route("api/reportes")]
public class ReportsController(ReportService reports) : ControllerBase
{
    /// <summary>Sin fecha, el reporte es de hoy.</summary>
    [HttpGet("ventas-del-dia")]
    public ActionResult<DailyReportResponse> GetDaily([FromQuery(Name = "fecha"), IsoDate] string? date = null) =>
        (date is null ? reports.GetToday() : reports.GetDaily(IsoDateAttribute.Parse(date))).ToResponse();
}
