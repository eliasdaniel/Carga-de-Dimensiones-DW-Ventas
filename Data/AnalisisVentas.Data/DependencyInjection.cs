using AnalisisVentas.Data.Configuration;
using AnalisisVentas.Data.Entities.Api;
using AnalisisVentas.Data.Entities.Csv;
using AnalisisVentas.Data.Entities.Db;
using AnalisisVentas.Data.Entities.Excel;
using AnalisisVentas.Data.Interfaces;
using AnalisisVentas.Data.Persistence.Repositories.Api;
using AnalisisVentas.Data.Persistence.Repositories.Csv;
using AnalisisVentas.Data.Persistence.Repositories.Db;
using AnalisisVentas.Data.Persistence.Repositories.Excel;
using AnalisisVentas.Data.Persistence.Dwh;
using AnalisisVentas.Data.Persistence.Staging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AnalisisVentas.Data;

/// <summary>
/// Raíz de composición de la capa de datos. Registra la configuración de fuentes,
/// el cliente HTTP, los repositorios de lectura de cada fuente y el escritor de
/// staging. Agregar una fuente nueva se reduce a implementar
/// <c>IFileReaderRepository&lt;T&gt;</c> y añadir una línea aquí (principio OCP).
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddVentasDataServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<SourceOptions>()
            .Bind(configuration.GetSection(SourceOptions.SectionName));

        // --- Cliente HTTP tipado para la API REST ---
        var apiOptions = configuration.GetSection(SourceOptions.SectionName)
            .GetSection(nameof(SourceOptions.Api)).Get<ApiOptions>() ?? new ApiOptions();

        services.AddHttpClient(ProductoApiReaderRepository.HttpClientName, client =>
        {
            if (!string.IsNullOrWhiteSpace(apiOptions.BaseUrl))
                client.BaseAddress = new Uri(apiOptions.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(apiOptions.TimeoutSeconds);
        });

        // --- Fuente CSV: 4 archivos del export relacional (lector genérico) ---
        services.AddSingleton<IFileReaderRepository<CustomerCsv>>(sp => Csv<CustomerCsv>(sp, o => o.CustomersFile, "csv-customers"));
        services.AddSingleton<IFileReaderRepository<ProductCsv>>(sp => Csv<ProductCsv>(sp, o => o.ProductsFile, "csv-products"));
        services.AddSingleton<IFileReaderRepository<OrderCsv>>(sp => Csv<OrderCsv>(sp, o => o.OrdersFile, "csv-orders"));
        services.AddSingleton<IFileReaderRepository<OrderDetailCsv>>(sp => Csv<OrderDetailCsv>(sp, o => o.OrderDetailsFile, "csv-order-details"));

        // --- Otras fuentes ---
        services.AddSingleton<IFileReaderRepository<VentaExcel>, ExcelVentaFileReaderRepository>();
        services.AddSingleton<IFileReaderRepository<Pedido>, VentaDbReaderRepository>();
        services.AddSingleton<IFileReaderRepository<ProductoApi>, ProductoApiReaderRepository>();

        // --- Staging ---
        services.AddSingleton<IStagingWriter, FileStagingWriter>();

        // --- Fase LOAD: cargadores de dimensiones (ADO.NET + SP MERGE) ---
        services.AddSingleton<IDimensionLoader, DimCustomerLoader>();
        services.AddSingleton<IDimensionLoader, DimProductLoader>();
        services.AddSingleton<IDimensionLoader, DimDateLoader>();

        // --- Fase LOAD: cargadores de hechos (limpieza previa + JOIN a dimensiones) ---
        services.AddSingleton<IFactLoader, FactSalesLoader>();

        // --- EF Core: contexto de lectura/verificación del DW ---
        services.AddDbContext<DwVentasDbContext>(o =>
            o.UseSqlServer(configuration.GetConnectionString("DwVentas")));

        return services;
    }

    private static CsvFileReaderRepository<T> Csv<T>(IServiceProvider sp, Func<CsvOptions, string> file, string sourceName)
    {
        var csv = sp.GetRequiredService<IOptions<SourceOptions>>().Value.Csv;
        var logger = sp.GetRequiredService<ILogger<CsvFileReaderRepository<T>>>();
        var path = Path.Combine(csv.Directory, file(csv));
        return new CsvFileReaderRepository<T>(path, sourceName, csv.Delimiter, logger);
    }
}
