using AnalisisVentas.Data;

var builder = WebApplication.CreateBuilder(args);

// Servicios: controladores + capa de datos (incluye el DbContext EF del DW).
builder.Services.AddControllers();
builder.Services.AddVentasDataServices(builder.Configuration);

var app = builder.Build();

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
