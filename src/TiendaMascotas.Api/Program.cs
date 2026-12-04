using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using TiendaMascotas.Api;
using TiendaMascotas.Api.Middleware;
using TiendaMascotas.Core.Interfaces;
using TiendaMascotas.Core.Services;
using TiendaMascotas.Data.Db;

var builder = WebApplication.CreateBuilder(args);

// Comprueba al arrancar que todos los servicios se pueden crear.
builder.Host.UseDefaultServiceProvider(options =>
{
    options.ValidateOnBuild = true;
    options.ValidateScopes = true;
});

builder.Services
    .AddControllers(options =>
    {
        options.ModelBindingMessageProvider.UseSpanish();
        // Los errores usan los nombres del JSON y no los del código.
        options.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider());
        options.AllowEmptyInputInBodyModelBinding = false;
    })
    .AddJsonOptions(options =>
    {
        options.AllowInputFormatterExceptionMessages = false;
        // Un número entre comillas no se acepta, ni un campo repetido.
        options.JsonSerializerOptions.NumberHandling = JsonNumberHandling.Strict;
        options.JsonSerializerOptions.AllowDuplicateProperties = false;
    })
    .ConfigureApiBehaviorOptions(options => options.InvalidModelStateResponseFactory = Problems.Validation);

builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = Problems.Customize);
builder.Services.AddExceptionHandler<ErrorHandler>();
builder.Services.AddStore();

var app = builder.Build();

app.Services.GetRequiredService<DatabaseInitializer>()
    .Initialize(app.Services.GetRequiredService<IClock>().Today());

app.UseExceptionHandler();
// Da formato ProblemDetails a las respuestas de error sin cuerpo.
app.UseStatusCodePages();
app.MapControllers();
app.Run();
