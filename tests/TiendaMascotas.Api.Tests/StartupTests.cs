using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using TiendaMascotas.Core.Interfaces;
using TiendaMascotas.Core.Services;

namespace TiendaMascotas.Api.Tests;

public sealed class StartupTests : IDisposable
{
    private readonly ApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task Arranca_y_responde_404_con_ProblemDetails()
    {
        var response = await _factory.CreateClient().GetAsync("/no-existe");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public void Crea_la_base_en_la_ruta_configurada()
    {
        Assert.False(File.Exists(_factory.DatabasePath));

        _factory.CreateClient();

        Assert.True(File.Exists(_factory.DatabasePath));
        using var scope = _factory.Services.CreateScope();
        Assert.Equal(15, scope.ServiceProvider.GetRequiredService<ProductService>().GetActive().Count);
    }

    [Fact]
    public void Usa_la_fecha_fija_de_las_pruebas()
    {
        Assert.Equal(ApiFactory.Now, _factory.Services.GetRequiredService<IClock>().Now);
    }

    [Fact]
    public void Cada_prueba_usa_su_propia_base()
    {
        using var other = new ApiFactory();
        Assert.NotEqual(_factory.DatabasePath, other.DatabasePath);
    }

    [Fact]
    public void No_arranca_sin_la_ruta_de_la_base()
    {
        using var factory = _factory.WithWebHostBuilder(builder => builder.UseSetting("Database:Path", " "));

        var error = Assert.ThrowsAny<Exception>(factory.CreateClient);
        Assert.Contains("Database:Path", error.ToString());
    }

    [Fact]
    public async Task Rechaza_un_host_desconocido()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/");
        request.Headers.Host = "otro.example";

        var response = await _factory.CreateClient().SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
