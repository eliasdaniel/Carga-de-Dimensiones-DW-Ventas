using AnalisisVentas.Data;
using AnalisisVentas.WkService;
using Serilog;

var builder = Host.CreateApplicationBuilder(args);

// Logging estructurado con Serilog (consola + archivo diario para trazabilidad).
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .CreateLogger();
builder.Services.AddSerilog();

// Composición de la capa de datos (fuentes CSV/Excel/BD/API y staging).
builder.Services.AddVentasDataServices(builder.Configuration);

// Servicio de fondo que ejecuta las corridas de extracción.
builder.Services.AddHostedService<Worker>();

var host = builder.Build();

try
{
    Log.Information("=== AnalisisVentas Worker iniciando ===");
    host.Run();
    return 0;
}
catch (Exception ex)
{
    Log.Fatal(ex, "El Worker terminó de forma inesperada.");
    return 1;
}
finally
{
    Log.CloseAndFlush();
}
