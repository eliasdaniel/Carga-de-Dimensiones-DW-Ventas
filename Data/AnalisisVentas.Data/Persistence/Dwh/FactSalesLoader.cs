using System.Data;
using System.Diagnostics;
using AnalisisVentas.Data.Entities.Csv;
using AnalisisVentas.Data.Interfaces;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace AnalisisVentas.Data.Persistence.Dwh;

/// <summary>
/// Carga la tabla de hechos <b>FactSales</b> (grain = línea de pedido):
/// carga orders y order_details a staging con SqlBulkCopy, ejecuta el
/// <b>proceso de limpieza</b> (usp_CleanFactTables, que trunca FactSales) y
/// luego usp_LoadFactSales, que inserta resolviendo las claves sustitutas
/// mediante JOIN con DimDate, DimCustomer y DimProduct.
/// </summary>
public sealed class FactSalesLoader(
    IFileReaderRepository<OrderCsv> ordersCsv,
    IFileReaderRepository<OrderDetailCsv> orderDetailsCsv,
    IConfiguration configuration,
    ILogger<FactSalesLoader> logger) : DimensionLoaderBase(configuration), IFactLoader
{
    public string Fact => "FactSales";

    public async Task<LoadResult> LoadAsync(CancellationToken cancellationToken)
    {
        var sw = Stopwatch.StartNew();

        var orders = await ordersCsv.ReadAllAsync(cancellationToken);
        var details = await orderDetailsCsv.ReadAllAsync(cancellationToken);
        if (details.Count == 0)
        {
            logger.LogWarning("FactSales: no hay order_details. Se omite.");
            return LoadResult.Empty(Fact);
        }

        var ordersTable = BuildOrdersTable(orders);
        var detailsTable = BuildDetailsTable(details);

        await using var connection = new SqlConnection(GetConnectionString());
        await connection.OpenAsync(cancellationToken);

        // 1) Staging (ADO.NET / SqlBulkCopy)
        await BulkLoadStagingAsync(connection, "stg.Orders", ordersTable, cancellationToken);
        await BulkLoadStagingAsync(connection, "stg.OrderDetails", detailsTable, cancellationToken);

        // 2) Proceso de limpieza previo (trunca FactSales)
        await ExecNonQuerySpAsync(connection, "stg.usp_CleanFactTables", cancellationToken);

        // 3) Carga de hechos (resuelve las surrogate keys por JOIN)
        var inserted = await ExecCountSpAsync(connection, "stg.usp_LoadFactSales", cancellationToken);

        sw.Stop();
        logger.LogInformation("FactSales cargada: {Ins} filas insertadas (de {Src} líneas de pedido) en {Ms} ms.",
            inserted, details.Count, sw.ElapsedMilliseconds);
        return new LoadResult(Fact, details.Count, inserted, 0, sw.Elapsed);
    }

    private static DataTable BuildOrdersTable(IReadOnlyCollection<OrderCsv> orders)
    {
        var t = new DataTable();
        t.Columns.Add("OrderID", typeof(int));
        t.Columns.Add("CustomerID", typeof(int));
        t.Columns.Add("OrderDate", typeof(DateTime));
        t.Columns.Add("Status", typeof(string));
        foreach (var o in orders)
            t.Rows.Add(o.OrderID, o.CustomerID, o.OrderDate, o.Status);
        return t;
    }

    private static DataTable BuildDetailsTable(IReadOnlyCollection<OrderDetailCsv> details)
    {
        var t = new DataTable();
        t.Columns.Add("OrderID", typeof(int));
        t.Columns.Add("ProductID", typeof(int));
        t.Columns.Add("Quantity", typeof(int));
        t.Columns.Add("TotalPrice", typeof(decimal));
        foreach (var d in details)
            t.Rows.Add(d.OrderID, d.ProductID, d.Quantity, d.TotalPrice);
        return t;
    }
}
