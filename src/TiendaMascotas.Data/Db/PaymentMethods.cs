using TiendaMascotas.Core.Models;

namespace TiendaMascotas.Data.Db;

internal static class PaymentMethods
{
    public static string ToSql(PaymentMethod method) => method switch
    {
        PaymentMethod.Cash => "EFECTIVO",
        PaymentMethod.Card => "TARJETA",
        PaymentMethod.Wallet => "BILLETERA",
        _ => throw new ArgumentOutOfRangeException(nameof(method))
    };

    public static PaymentMethod FromSql(string text) => text switch
    {
        "EFECTIVO" => PaymentMethod.Cash,
        "TARJETA" => PaymentMethod.Card,
        "BILLETERA" => PaymentMethod.Wallet,
        _ => throw new InvalidOperationException($"Método de pago desconocido: {text}.")
    };
}
