using TiendaMascotas.Api.Dtos;
using TiendaMascotas.Core.Models;

namespace TiendaMascotas.Api.Mapeos;

public static class SaleMapping
{
    /// <summary>Recibe un texto ya validado.</summary>
    public static PaymentMethod ToPaymentMethod(this string text) => text switch
    {
        "EFECTIVO" => PaymentMethod.Cash,
        "TARJETA" => PaymentMethod.Card,
        "BILLETERA" => PaymentMethod.Wallet,
        _ => throw new ArgumentOutOfRangeException(nameof(text))
    };

    public static string ToText(this PaymentMethod method) => method switch
    {
        PaymentMethod.Cash => "EFECTIVO",
        PaymentMethod.Card => "TARJETA",
        PaymentMethod.Wallet => "BILLETERA",
        _ => throw new ArgumentOutOfRangeException(nameof(method))
    };

    public static SaleResponse ToResponse(this Sale sale) => new()
    {
        Id = sale.Id,
        Date = sale.Date,
        Method = sale.Method.ToText(),
        Items = [.. sale.Lines.Select(line => new SaleItemResponse
        {
            Code = line.Code,
            Name = line.Name,
            Quantity = line.Quantity,
            UnitPrice = Soles.FromCents(line.UnitPriceCents),
            Subtotal = Soles.FromCents(line.SubtotalCents)
        })],
        Total = Soles.FromCents(sale.TotalCents),
        Received = Soles.FromCents(sale.ReceivedCents),
        Change = Soles.FromCents(sale.ChangeCents)
    };
}
