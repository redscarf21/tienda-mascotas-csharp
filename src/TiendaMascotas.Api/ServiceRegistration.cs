using TiendaMascotas.Core.Interfaces;
using TiendaMascotas.Core.Services;
using TiendaMascotas.Data.Db;
using TiendaMascotas.Data.Repositories;

namespace TiendaMascotas.Api;

public static class ServiceRegistration
{
    // Único lugar de la API donde se eligen las clases concretas de cada interfaz.
    public static IServiceCollection AddStore(this IServiceCollection services)
    {
        // La ruta se lee al crear el objeto, para que las pruebas puedan cambiarla.
        services.AddSingleton(provider => new ConnectionFactory(
            GetDatabasePath(provider),
            provider.GetRequiredService<IConfiguration>().GetValue("Database:TimeoutSeconds", 5)));
        services.AddSingleton<DatabaseInitializer>();
        services.AddSingleton<IClock, SystemClock>();

        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IAlertRepository, ProductRepository>();
        services.AddScoped<IStockRepository, StockRepository>();
        services.AddScoped<ISaleRepository, SaleRepository>();
        services.AddScoped<IReportRepository, ReportRepository>();
        services.AddScoped<ICashClosingRepository, CashClosingRepository>();

        services.AddScoped<CategoryService>();
        services.AddScoped<ProductService>();
        services.AddScoped<StockService>();
        services.AddScoped<SaleService>();
        services.AddScoped<AlertService>();
        services.AddScoped<ReportService>();
        services.AddScoped<CashClosingService>();
        return services;
    }

    private static string GetDatabasePath(IServiceProvider provider)
    {
        var path = provider.GetRequiredService<IConfiguration>()["Database:Path"];
        if (string.IsNullOrWhiteSpace(path))
            throw new InvalidOperationException("Falta la ruta de la base en Database:Path.");
        // Una ruta relativa parte de la carpeta de la API, no de donde se ejecute.
        return Path.Combine(provider.GetRequiredService<IHostEnvironment>().ContentRootPath, path);
    }
}
