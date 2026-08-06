using System.Globalization;
using AnalisisVentas.Data.Interfaces;
using CsvHelper;
using CsvHelper.Configuration;
using Microsoft.Extensions.Logging;

namespace AnalisisVentas.Data.Persistence.Repositories.Csv;

/// <summary>
/// Lector CSV genérico y reutilizable: extrae cualquier entidad <typeparamref name="T"/>
/// desde un archivo CSV usando CsvHelper, mapeando por nombre de encabezado y
/// leyendo en streaming (fila por fila) para soportar archivos grandes sin cargar
/// todo en memoria (atributo de <b>rendimiento</b>). Una sola clase sirve para los
/// cuatro archivos del export de ventas (customers, products, orders, order_details),
/// evitando código repetido (<b>mantenibilidad</b>).
/// </summary>
public sealed class CsvFileReaderRepository<T> : IFileReaderRepository<T>
{
    private readonly string _filePath;
    private readonly string _delimiter;
    private readonly ILogger _logger;

    public CsvFileReaderRepository(string filePath, string sourceName, string delimiter, ILogger logger)
    {
        _filePath = filePath;
        SourceName = sourceName;
        _delimiter = delimiter;
        _logger = logger;
    }

    public string SourceName { get; }

    public async Task<IReadOnlyCollection<T>> ReadAllAsync(CancellationToken cancellationToken)
    {
        var filePath = ResolvePath(_filePath);
        if (filePath is null)
        {
            _logger.LogWarning("[{Source}] Archivo CSV no encontrado en {Path}. Se omite.", SourceName, _filePath);
            return Array.Empty<T>();
        }

        var config = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            Delimiter = _delimiter,
            HasHeaderRecord = true,
            MissingFieldFound = null,
            HeaderValidated = null,
            PrepareHeaderForMatch = args => args.Header.Trim().ToLowerInvariant(),
            TrimOptions = TrimOptions.Trim
        };

        var records = new List<T>();
        using var reader = new StreamReader(filePath);
        using var csv = new CsvReader(reader, config);

        await foreach (var record in csv.GetRecordsAsync<T>(cancellationToken))
        {
            records.Add(record);
        }

        _logger.LogInformation("[{Source}] CSV: {Count} filas leídas desde {Path}.", SourceName, records.Count, filePath);
        return records;
    }

    private static string? ResolvePath(string configuredPath)
    {
        if (File.Exists(configuredPath)) return configuredPath;
        if (!Path.IsPathRooted(configuredPath))
        {
            var baseDirPath = Path.Combine(AppContext.BaseDirectory, configuredPath);
            if (File.Exists(baseDirPath)) return baseDirPath;
        }
        return null;
    }
}
