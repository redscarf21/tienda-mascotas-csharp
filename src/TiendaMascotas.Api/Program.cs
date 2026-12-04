using TiendaMascotas.Api;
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
builder.Services.AddControllers(options => options.ModelBindingMessageProvider.UseSpanish());
builder.Services.AddProblemDetails();
builder.Services.AddStore();

var app = builder.Build();

app.Services.GetRequiredService<DatabaseInitializer>()
    .Initialize(app.Services.GetRequiredService<IClock>().Today());

// Da formato ProblemDetails a las respuestas de error sin cuerpo.
app.UseStatusCodePages();
app.MapControllers();
app.Run();
