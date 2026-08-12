using System.Diagnostics;
using AnalisisVentas.Data.Entities.Api;
using AnalisisVentas.Data.Entities.Csv;
using AnalisisVentas.Data.Entities.Db;
using AnalisisVentas.Data.Entities.Excel;
using AnalisisVentas.Data.Interfaces;
using AnalisisVentas.Data.Persistence.Dwh;

namespace AnalisisVentas.WkService;

/// <summary>
/// Servicio de fondo (BackgroundService) que ejecuta el proceso de extracción.
/// En cada corrida lee todas las fuentes <b>en paralelo</b> (Task.WhenAll), mide
/// cada una con <see cref="Stopwatch"/> (validación de <b>rendimiento</b>), aísla
/// los fallos por fuente (resiliencia) y vuelca los resultados al área de staging.
/// </summary>
public sealed class Worker(
    IFileReaderRepository<CustomerCsv> customersCsv,
    IFileReaderRepository<ProductCsv> productsCsv,
    IFileReaderRepository<OrderCsv> ordersCsv,
    IFileReaderRepository<OrderDetailCsv> orderDetailsCsv,
    IFileReaderRepository<VentaExcel> excel,
    IFileReaderRepository<Pedido> db,
    IFileReaderRepository<ProductoApi> api,
    IStagingWriter stagingWriter,
    IEnumerable<IDimensionLoader> dimensionLoaders,
    IEnumerable<IFactLoader> factLoaders,
    IHostApplicationLifetime lifetime,
    IConfiguration configuration,
    ILogger<Worker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.TryParse(configuration["Etl:Interval"], out var i) ? i : TimeSpan.FromMinutes(5);
        var runOnce = bool.TryParse(configuration["Etl:RunOnceAndExit"], out var r) && r;
        // Modo: Extract | Load | Full (por defecto Full = extracción + carga de dimensiones).
        var mode = configuration["Etl:Mode"] ?? "Full";

        logger.LogInformation("Worker iniciado. Modo: {Mode}. Intervalo: {Interval}. RunOnceAndExit: {RunOnce}.",
            mode, interval, runOnce);

        using var timer = new PeriodicTimer(interval);
        do
        {
            await RunOnceAsync(mode, stoppingToken);
            if (runOnce)
            {
                logger.LogInformation("RunOnceAndExit=true: finalizando el Worker tras una corrida.");
                lifetime.StopApplication();
                break;
            }
        }
        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task RunOnceAsync(string mode, CancellationToken cancellationToken)
    {
        var overall = Stopwatch.StartNew();

        if (!string.Equals(mode, "Load", StringComparison.OrdinalIgnoreCase))
            await RunExtractionAsync(cancellationToken);

        if (!string.Equals(mode, "Extract", StringComparison.OrdinalIgnoreCase))
        {
            await RunDimensionLoadAsync(cancellationToken);
            await RunFactLoadAsync(cancellationToken); // los hechos van DESPUÉS de las dimensiones
        }

        overall.Stop();
        logger.LogInformation("=== Corrida ({Mode}) finalizada en {Ms} ms ===", mode, overall.ElapsedMilliseconds);
    }

    /// <summary>Fase E: extrae todas las fuentes en paralelo y las deja en staging.</summary>
    private async Task RunExtractionAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("--- Fase de EXTRACCIÓN ---");
        var tasks = new[]
        {
            RunSourceAsync(customersCsv, cancellationToken),
            RunSourceAsync(productsCsv, cancellationToken),
            RunSourceAsync(ordersCsv, cancellationToken),
            RunSourceAsync(orderDetailsCsv, cancellationToken),
            RunSourceAsync(excel, cancellationToken),
            RunSourceAsync(db, cancellationToken),
            RunSourceAsync(api, cancellationToken)
        };
        var results = await Task.WhenAll(tasks);
        logger.LogInformation("Extracción: fuentes OK {Ok}/{Total}.", results.Count(x => x), results.Length);
    }

    /// <summary>Fase L: carga las dimensiones del DW (ADO.NET + procedimientos MERGE).</summary>
    private async Task RunDimensionLoadAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("--- Fase de CARGA DE DIMENSIONES ---");
        // Las dimensiones se cargan de forma secuencial (orden claro y trazable).
        foreach (var loader in dimensionLoaders)
        {
            try
            {
                var r = await loader.LoadAsync(cancellationToken);
                logger.LogInformation("[{Dim}] insertadas={Ins} actualizadas={Upd} (origen={Src}) en {Ms} ms.",
                    r.Dimension, r.Inserted, r.Updated, r.SourceRows, r.Elapsed.TotalMilliseconds);
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                logger.LogError(ex, "[{Dim}] FALLO en la carga.", loader.Dimension);
            }
        }
    }

    /// <summary>Fase L (hechos): limpia y carga las tablas de hechos tras las dimensiones.</summary>
    private async Task RunFactLoadAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("--- Fase de CARGA DE HECHOS ---");
        foreach (var loader in factLoaders)
        {
            try
            {
                var r = await loader.LoadAsync(cancellationToken);
                logger.LogInformation("[{Fact}] insertadas={Ins} (origen={Src}) en {Ms} ms.",
                    r.Dimension, r.Inserted, r.SourceRows, r.Elapsed.TotalMilliseconds);
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                logger.LogError(ex, "[{Fact}] FALLO en la carga.", loader.Fact);
            }
        }
    }

    private async Task<bool> RunSourceAsync<T>(IFileReaderRepository<T> reader, CancellationToken cancellationToken)
    {
        var sw = Stopwatch.StartNew();
        try
        {
            var records = await reader.ReadAllAsync(cancellationToken);
            await stagingWriter.WriteAsync(reader.SourceName, records, cancellationToken);
            sw.Stop();
            logger.LogInformation("[{Source}] OK - {Count} registros en {Ms} ms.",
                reader.SourceName, records.Count, sw.ElapsedMilliseconds);
            return true;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            sw.Stop();
            logger.LogError(ex, "[{Source}] FALLO tras {Ms} ms.", reader.SourceName, sw.ElapsedMilliseconds);
            return false;
        }
    }
}
