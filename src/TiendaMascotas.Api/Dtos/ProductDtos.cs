using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using TiendaMascotas.Core.Services;

namespace TiendaMascotas.Api.Dtos;

public record ProductQuery
{
    [FromQuery(Name = "buscar")]
    [StringLength(100, ErrorMessage = "La búsqueda admite hasta {1} caracteres.")]
    public string? Search { get; init; }

    [FromQuery(Name = "incluirInactivos")]
    public bool IncludeInactive { get; init; }

    [FromQuery(Name = "pagina")]
    [Range(1, int.MaxValue, ErrorMessage = "La página mínima es 1.")]
    public int Page { get; init; } = 1;

    [FromQuery(Name = "tamano")]
    [Range(1, ProductService.MaxPageSize, ErrorMessage = "El tamaño de página va de {1} a {2}.")]
    public int Size { get; init; } = 20;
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
