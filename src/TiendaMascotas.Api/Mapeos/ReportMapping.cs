using TiendaMascotas.Api.Dtos;
using TiendaMascotas.Core.Models;

namespace TiendaMascotas.Api.Mapeos;

public static class ReportMapping
{
    public static ExpiringProductResponse ToExpiringResponse(this Product product, int daysLeft) =>
        new(product.ToResponse(), daysLeft);

    public static DailyReportResponse ToResponse(this DailyReport report) => new()
    {
        Date = report.Date,
        SaleCount = report.SaleCount,
        Total = Soles.FromCents(report.TotalCents),
        ByMethod = [.. report.ByMethod.Select(method => new MethodTotalResponse
        {
            Method = method.Method.ToText(),
            SaleCount = method.SaleCount,
            Total = Soles.FromCents(method.TotalCents)
        })],
        TopProducts = [.. report.TopProducts.Select(top => new TopProductResponse
        {
            Code = top.Code,
            Name = top.Name,
            Quantity = top.Quantity
        })]
    };

    public static CashClosingResponse ToResponse(this CashClosing closing) => new()
    {
        Id = closing.Id,
        Date = closing.Date,
        Initial = Soles.FromCents(closing.InitialCents),
        Expected = Soles.FromCents(closing.ExpectedCents),
        Counted = Soles.FromCents(closing.CountedCents),
        Difference = Soles.FromCents(closing.DifferenceCents)
    };
}
