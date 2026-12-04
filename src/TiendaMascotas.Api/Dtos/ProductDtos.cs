using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace TiendaMascotas.Api.Dtos;

/// <summary>Datos para crear o actualizar un producto. El stock no está: solo cambia con movimientos.</summary>
public record ProductRequest
{
    [JsonPropertyName("codigo")]
    [Required(ErrorMessage = "El código es obligatorio.")]
    [StringLength(100, ErrorMessage = "El código admite hasta {1} caracteres.")]
    public string? Code { get; init; }

    [JsonPropertyName("nombre")]
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre admite hasta {1} caracteres.")]
    public string? Name { get; init; }

    [JsonPropertyName("presentacion")]
    [StringLength(60, ErrorMessage = "La presentación admite hasta {1} caracteres.")]
    public string? Presentation { get; init; }

    [JsonPropertyName("categoriaId")]
    [Required(ErrorMessage = "La categoría es obligatoria.")]
    public long? CategoryId { get; init; }

    [JsonPropertyName("precio")]
    [Required(ErrorMessage = "El precio es obligatorio.")]
    [ValidAmount]
    public Amount? Price { get; init; }

    [JsonPropertyName("stockMinimo")]
    [Required(ErrorMessage = "El stock mínimo es obligatorio.")]
    [Range(0, int.MaxValue, ErrorMessage = "El stock mínimo no puede ser negativo.")]
    public int? MinStock { get; init; }

    [JsonPropertyName("fechaVencimiento")]
    public DateOnly? ExpirationDate { get; init; }
}

public record ProductResponse
{
    [JsonPropertyName("id")]
    public required long Id { get; init; }

    [JsonPropertyName("codigo")]
    public required string Code { get; init; }

    [JsonPropertyName("nombre")]
    public required string Name { get; init; }

    [JsonPropertyName("presentacion")]
    public required string? Presentation { get; init; }

    [JsonPropertyName("categoriaId")]
    public required long CategoryId { get; init; }

    [JsonPropertyName("precio")]
    public required decimal Price { get; init; }

    [JsonPropertyName("stockMinimo")]
    public required int MinStock { get; init; }

    [JsonPropertyName("fechaVencimiento")]
    public required DateOnly? ExpirationDate { get; init; }

    [JsonPropertyName("stock")]
    public required int Stock { get; init; }

    [JsonPropertyName("activo")]
    public required bool IsActive { get; init; }
}

public record ProductPageResponse
{
    [JsonPropertyName("items")]
    public required IReadOnlyList<ProductResponse> Items { get; init; }

    [JsonPropertyName("pagina")]
    public required int Page { get; init; }

    [JsonPropertyName("tamano")]
    public required int Size { get; init; }

    [JsonPropertyName("total")]
    public required int Total { get; init; }
}
