using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using TiendaMascotas.Core.Interfaces;
using TiendaMascotas.Core.Models;
using TiendaMascotas.Data.Db;

namespace TiendaMascotas.Api.Tests;

public sealed class ErrorTests : IDisposable
{
    private const string Secret = "detalle-interno-secreto";
    private readonly ApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    public async Task Un_error_inesperado_responde_500_sin_detalles_internos(string environment)
    {
        using var factory = _factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            builder.ConfigureTestServices(services => services.AddScoped<ICategoryRepository, BrokenCategories>());
        });

        var response = await factory.CreateClient().PostAsJsonAsync("/api/productos",
            new { codigo = "A", nombre = "B", categoriaId = 1, precio = 1, stockMinimo = 1 });

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var text = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain(Secret, text);
        Assert.DoesNotContain("Exception", text);
        Assert.Equal("Error interno", JsonDocument.Parse(text).RootElement.GetProperty("title").GetString());
    }

    [Fact]
    public async Task Una_base_ocupada_responde_503_sin_detalles_internos()
    {
        using var factory = _factory.WithWebHostBuilder(builder => builder.UseSetting("Database:TimeoutSeconds", "1"));
        var client = factory.CreateClient();
        using var connection = new ConnectionFactory(_factory.DatabasePath).Open();
        using var lockCommand = connection.CreateCommand();
        lockCommand.CommandText = "BEGIN EXCLUSIVE;";
        lockCommand.ExecuteNonQuery();

        var watch = System.Diagnostics.Stopwatch.StartNew();
        var response = await client.DeleteAsync("/api/productos/1");

        // Sin la espera configurada serían 30 segundos.
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(15));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var text = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("SQLite", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(_factory.DatabasePath, text);
    }

    [Fact]
    public async Task Todos_los_errores_tienen_titulo_y_detalle_en_espanol()
    {
        var client = _factory.CreateClient();
        foreach (var (url, title) in new[] { ("/nada", "No encontrado"), ("/api/productos/99", "No encontrado"), ("/api/productos/x", "Petición no válida") })
        {
            var problem = await (await client.GetAsync(url)).Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(title, problem.GetProperty("title").GetString());
            Assert.NotEmpty(problem.GetProperty("detail").GetString()!);
        }
    }

    private sealed class BrokenCategories : ICategoryRepository
    {
        public IReadOnlyList<Category> GetAll() => throw new InvalidOperationException(Secret);
        public long Add(string name) => throw new NotSupportedException();
        public bool Rename(long id, string name) => throw new NotSupportedException();
        public bool Delete(long id) => throw new NotSupportedException();
    }
}
