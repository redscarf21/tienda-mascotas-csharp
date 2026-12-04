using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace TiendaMascotas.Api.Dtos;

public record SaleRequest
{
    public const int MaxItems = 100;

    [JsonPropertyName("metodoPago")]
    [Required(ErrorMessage = "El método de pago es obligatorio.")]
    [RegularExpression("EFECTIVO|TARJETA|BILLETERA", ErrorMessage = "El método de pago es EFECTIVO, TARJETA o BILLETERA.")]
    public string? Method { get; init; }

    /// <summary>Solo en efectivo. Esa regla la comprueba el servicio.</summary>
    [JsonPropertyName("montoRecibido")]
    [ValidAmount]
    public Amount? Received { get; init; }

    [JsonPropertyName("items")]
    [Required(ErrorMessage = "Los ítems son obligatorios.")]
    [Length(1, MaxItems, ErrorMessage = "La venta lleva de {1} a {2} ítems.")]
    [NoNullItems(ErrorMessage = "Ningún ítem puede ser null.")]
    public IReadOnlyList<SaleItemRequest>? Items { get; init; }
}

public record SaleItemRequest
{
    [JsonPropertyName("codigo")]
    [Required(ErrorMessage = "El código es obligatorio.")]
    [StringLength(100, ErrorMessage = "El código admite hasta {1} caracteres.")]
    public string? Code { get; init; }

    [JsonPropertyName("cantidad")]
    [Required(ErrorMessage = "La cantidad es obligatoria.")]
    [Range(1, int.MaxValue, ErrorMessage = "La cantidad debe ser mayor que cero.")]
    public int? Quantity { get; init; }
}

public record SaleResponse
{
    [JsonPropertyName("id")]
    public required long Id { get; init; }

    [JsonPropertyName("fechaHora")]
    public required DateTime Date { get; init; }

    [JsonPropertyName("metodoPago")]
    public required string Method { get; init; }

    [JsonPropertyName("items")]
    public required IReadOnlyList<SaleItemResponse> Items { get; init; }

    [JsonPropertyName("total")]
    public required decimal Total { get; init; }

    [JsonPropertyName("montoRecibido")]
    public required decimal? Received { get; init; }

    [JsonPropertyName("vuelto")]
    public required decimal? Change { get; init; }
}

public record SaleItemResponse
{
    [JsonPropertyName("codigo")]
    public required string Code { get; init; }

    [JsonPropertyName("nombre")]
    public required string Name { get; init; }

    [JsonPropertyName("cantidad")]
    public required int Quantity { get; init; }

    [JsonPropertyName("precioUnitario")]
    public required decimal UnitPrice { get; init; }

    [JsonPropertyName("subtotal")]
    public required decimal Subtotal { get; init; }
}
