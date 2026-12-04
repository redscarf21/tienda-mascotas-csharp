using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using TiendaMascotas.Core.Interfaces;

namespace TiendaMascotas.Api.Tests;

/// <summary>API en memoria con una base temporal y una fecha fija. La base se borra al terminar.</summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public static readonly DateTime Now = new(2026, 12, 3, 10, 30, 0);

    public string DatabasePath { get; } = Path.Combine(Path.GetTempPath(), $"tienda-api-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Database:Path", DatabasePath);
        builder.ConfigureTestServices(services => services.AddSingleton<IClock>(new FixedClock(Now)));
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        File.Delete(DatabasePath);
    }

    private sealed class FixedClock(DateTime now) : IClock
    {
        public DateTime Now => now;
    }
}
