using System.Data;
using System.Diagnostics;
using System.Globalization;
using AnalisisVentas.Data.Entities.Csv;
using AnalisisVentas.Data.Interfaces;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace AnalisisVentas.Data.Persistence.Dwh;

/// <summary>
/// Carga la dimensión <b>DimDate</b>: calcula el rango de fechas presente en
/// orders.csv (mín/máx OrderDate), genera una fila por día, la carga a
/// stg.DimDate y ejecuta stg.usp_LoadDimDate (MERGE por DateKey). Es idempotente:
/// las fechas ya existentes no se duplican.
/// </summary>
public sealed class DimDateLoader(
    IFileReaderRepository<OrderCsv> ordersCsv,
    IConfiguration configuration,
    ILogger<DimDateLoader> logger) : DimensionLoaderBase(configuration), IDimensionLoader
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public string Dimension => "DimDate";

    public async Task<LoadResult> LoadAsync(CancellationToken cancellationToken)
    {
        var sw = Stopwatch.StartNew();

        var orders = await ordersCsv.ReadAllAsync(cancellationToken);
        if (orders.Count == 0)
        {
            logger.LogWarning("DimDate: no hay filas en orders.csv para calcular el rango. Se omite.");
            return LoadResult.Empty(Dimension);
        }

        var min = orders.Min(o => o.OrderDate).Date;
        var max = orders.Max(o => o.OrderDate).Date;
        var table = BuildTable(min, max, out var generated);

        await using var connection = new SqlConnection(GetConnectionString());
        await connection.OpenAsync(cancellationToken);
        await BulkLoadStagingAsync(connection, "stg.DimDate", table, cancellationToken);
        var (inserted, updated) = await ExecMergeAsync(connection, "stg.usp_LoadDimDate", cancellationToken);

        sw.Stop();
        logger.LogInformation("DimDate cargada: {Ins} nuevas fechas ({Src} días en rango {Min:yyyy-MM-dd}..{Max:yyyy-MM-dd}) en {Ms} ms.",
            inserted, generated, min, max, sw.ElapsedMilliseconds);
        return new LoadResult(Dimension, generated, inserted, updated, sw.Elapsed);
    }

    private static DataTable BuildTable(DateTime min, DateTime max, out int generated)
    {
        var table = new DataTable();
        table.Columns.Add("DateKey", typeof(int));
        table.Columns.Add("FullDate", typeof(DateTime));
        table.Columns.Add("Day", typeof(byte));
        table.Columns.Add("Month", typeof(byte));
        table.Columns.Add("MonthName", typeof(string));
        table.Columns.Add("Quarter", typeof(byte));
        table.Columns.Add("QuarterName", typeof(string));
        table.Columns.Add("Year", typeof(short));
        table.Columns.Add("YearMonth", typeof(string));
        table.Columns.Add("YearQuarter", typeof(string));
        table.Columns.Add("DayOfWeek", typeof(byte));
        table.Columns.Add("DayName", typeof(string));
        table.Columns.Add("IsWeekend", typeof(bool));

        generated = 0;
        for (var d = min; d <= max; d = d.AddDays(1))
        {
            var quarter = (byte)((d.Month - 1) / 3 + 1);
            var isoDow = (int)d.DayOfWeek; // 0=Sunday..6=Saturday
            table.Rows.Add(
                int.Parse(d.ToString("yyyyMMdd", Inv)),
                d,
                (byte)d.Day,
                (byte)d.Month,
                d.ToString("MMMM", Inv)[..Math.Min(10, d.ToString("MMMM", Inv).Length)],
                quarter,
                $"Q{quarter}",
                (short)d.Year,
                d.ToString("yyyy-MM", Inv),
                $"{d.Year}-Q{quarter}",
                (byte)isoDow,
                d.ToString("dddd", Inv)[..Math.Min(10, d.ToString("dddd", Inv).Length)],
                d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday);
            generated++;
        }
        return table;
    }
}
