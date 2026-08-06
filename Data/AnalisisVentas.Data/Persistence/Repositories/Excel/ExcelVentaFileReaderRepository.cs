using AnalisisVentas.Data.Configuration;
using AnalisisVentas.Data.Entities.Excel;
using AnalisisVentas.Data.Interfaces;
using ClosedXML.Excel;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AnalisisVentas.Data.Persistence.Repositories.Excel;

/// <summary>
/// Lee ventas desde una hoja de cálculo Excel (.xlsx) usando ClosedXML.
/// Espera una fila de encabezados y columnas homónimas a las del CSV.
/// </summary>
public sealed class ExcelVentaFileReaderRepository(
    IOptions<SourceOptions> options,
    ILogger<ExcelVentaFileReaderRepository> logger) : IFileReaderRepository<VentaExcel>
{
    private readonly ExcelOptions _excel = options.Value.Excel;

    public string SourceName => "excel-ventas";

    public Task<IReadOnlyCollection<VentaExcel>> ReadAllAsync(CancellationToken cancellationToken)
    {
        if (!_excel.Enabled)
        {
            logger.LogInformation("Fuente Excel deshabilitada por configuración.");
            return Task.FromResult<IReadOnlyCollection<VentaExcel>>(Array.Empty<VentaExcel>());
        }

        var filePath = ResolvePath(_excel.FilePath);
        if (filePath is null)
        {
            logger.LogWarning("Archivo Excel no encontrado en {Path}. Se omite la fuente.", _excel.FilePath);
            return Task.FromResult<IReadOnlyCollection<VentaExcel>>(Array.Empty<VentaExcel>());
        }

        var records = new List<VentaExcel>();
        using var workbook = new XLWorkbook(filePath);
        var ws = workbook.Worksheets.Contains(_excel.SheetName)
            ? workbook.Worksheet(_excel.SheetName)
            : workbook.Worksheet(1);

        // Fila 1 = encabezados; se recorre desde la fila 2.
        foreach (var row in ws.RowsUsed().Skip(1))
        {
            cancellationToken.ThrowIfCancellationRequested();
            records.Add(new VentaExcel
            {
                OrderNumber = row.Cell(1).GetValue<int>(),
                OrderDate = row.Cell(2).GetValue<DateTime>(),
                CustomerAltKey = row.Cell(3).GetValue<int>(),
                ProductAltKey = row.Cell(4).GetValue<int>(),
                Quantity = row.Cell(5).GetValue<int>(),
                UnitPrice = row.Cell(6).GetValue<decimal>(),
                Status = row.Cell(7).GetString()
            });
        }

        logger.LogInformation("Excel: {Count} filas leídas desde {Path}.", records.Count, filePath);
        return Task.FromResult<IReadOnlyCollection<VentaExcel>>(records);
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
