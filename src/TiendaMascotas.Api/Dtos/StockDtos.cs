using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using TiendaMascotas.Core.Services;

namespace TiendaMascotas.Api.Dtos;

public record StockEntryRequest
{
    [JsonPropertyName("cantidad")]
    [Required(ErrorMessage = "La cantidad es obligatoria.")]
    [Range(1, StockService.MaxQuantity, ErrorMessage = "La cantidad va de {1} a {2}.")]
    public int? Quantity { get; init; }
}

/// <summary>Cantidad con signo: positiva si sobran unidades, negativa si faltan.</summary>
public record StockAdjustmentRequest
{
    [JsonPropertyName("cantidad")]
    [Required(ErrorMessage = "La cantidad es obligatoria.")]
    [Range(-StockService.MaxQuantity, StockService.MaxQuantity, ErrorMessage = "La cantidad va de {1} a {2}, sin el cero.")]
    [DeniedValues(0, ErrorMessage = "El ajuste no puede ser cero.")]
    public int? Quantity { get; init; }

    [JsonPropertyName("motivo")]
    [Required(ErrorMessage = "El motivo es obligatorio.")]
    [StringLength(100, ErrorMessage = "El motivo admite hasta {1} caracteres.")]
    public string? Reason { get; init; }
}
