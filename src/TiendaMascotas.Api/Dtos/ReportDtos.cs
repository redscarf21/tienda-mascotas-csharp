using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;

namespace TiendaMascotas.Api.Dtos;

/// <summary>Producto de la alerta de vencimiento.</summary>
public record ExpiringProductResponse : ProductResponse
{
    /// <summary>Copia los datos del producto, para no repetir su conversión.</summary>
    [SetsRequiredMembers]
    public ExpiringProductResponse(ProductResponse product, int daysLeft) : base(product)
    {
        IsExpired = daysLeft < 0;
        DaysLeft = daysLeft;
    }

    // Después de los datos del producto.
    [JsonPropertyName("vencido"), JsonPropertyOrder(1)]
    public required bool IsExpired { get; init; }

    /// <summary>Negativo si ya venció.</summary>
    [JsonPropertyName("diasParaVencer"), JsonPropertyOrder(1)]
    public required int DaysLeft { get; init; }
}

public record DailyReportResponse
{
    [JsonPropertyName("fecha")]
    public required DateOnly Date { get; init; }

    [JsonPropertyName("cantidadVentas")]
    public required int SaleCount { get; init; }

    [JsonPropertyName("total")]
    public required decimal Total { get; init; }

    [JsonPropertyName("porMetodo")]
    public required IReadOnlyList<MethodTotalResponse> ByMethod { get; init; }

    [JsonPropertyName("masVendidos")]
    public required IReadOnlyList<TopProductResponse> TopProducts { get; init; }
}

public record MethodTotalResponse
{
    [JsonPropertyName("metodoPago")]
    public required string Method { get; init; }

    [JsonPropertyName("cantidadVentas")]
    public required int SaleCount { get; init; }

    [JsonPropertyName("total")]
    public required decimal Total { get; init; }
}

public record TopProductResponse
{
    [JsonPropertyName("codigo")]
    public required string Code { get; init; }

    [JsonPropertyName("nombre")]
    public required string Name { get; init; }

    [JsonPropertyName("cantidad")]
    public required int Quantity { get; init; }
}

public record CashClosingRequest
{
    [JsonPropertyName("efectivoInicial")]
    [Required(ErrorMessage = "El efectivo inicial es obligatorio.")]
    [ValidAmount(AllowZero = true)]
    public Amount? Initial { get; init; }

    [JsonPropertyName("efectivoContado")]
    [Required(ErrorMessage = "El efectivo contado es obligatorio.")]
    [ValidAmount(AllowZero = true)]
    public Amount? Counted { get; init; }
}

public record CashClosingResponse
{
    [JsonPropertyName("id")]
    public required long Id { get; init; }

    [JsonPropertyName("fechaHora")]
    public required DateTime Date { get; init; }

    [JsonPropertyName("efectivoInicial")]
    public required decimal Initial { get; init; }

    [JsonPropertyName("efectivoEsperado")]
    public required decimal Expected { get; init; }

    [JsonPropertyName("efectivoContado")]
    public required decimal Counted { get; init; }

    /// <summary>Negativa si falta dinero, positiva si sobra.</summary>
    [JsonPropertyName("diferencia")]
    public required decimal Difference { get; init; }
}
