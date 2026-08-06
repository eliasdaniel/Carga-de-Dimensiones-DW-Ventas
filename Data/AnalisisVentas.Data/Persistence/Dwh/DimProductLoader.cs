using System.Data;
using System.Diagnostics;
using AnalisisVentas.Data.Entities.Csv;
using AnalisisVentas.Data.Interfaces;
using AnalisisVentas.Data.Persistence.Cleaning;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace AnalisisVentas.Data.Persistence.Dwh;

/// <summary>
/// Carga la dimensión <b>DimProduct</b> desde products.csv: carga a
/// stg.DimProduct con SqlBulkCopy y ejecuta stg.usp_LoadDimProduct (MERGE).
/// El procedimiento recorta Category a 10 caracteres (esquema del DW).
/// </summary>
public sealed class DimProductLoader(
    IFileReaderRepository<ProductCsv> productsCsv,
    IConfiguration configuration,
    ILogger<DimProductLoader> logger) : DimensionLoaderBase(configuration), IDimensionLoader
{
    public string Dimension => "DimProduct";

    public async Task<LoadResult> LoadAsync(CancellationToken cancellationToken)
    {
        var sw = Stopwatch.StartNew();

        var productos = await productsCsv.ReadAllAsync(cancellationToken);
        if (productos.Count == 0)
        {
            logger.LogWarning("DimProduct: no hay filas en products.csv. Se omite.");
            return LoadResult.Empty(Dimension);
        }

        var table = BuildTable(productos);

        await using var connection = new SqlConnection(GetConnectionString());
        await connection.OpenAsync(cancellationToken);
        await BulkLoadStagingAsync(connection, "stg.DimProduct", table, cancellationToken);
        var (inserted, updated) = await ExecMergeAsync(connection, "stg.usp_LoadDimProduct", cancellationToken);

        sw.Stop();
        logger.LogInformation("DimProduct cargada: {Ins} nuevas, {Upd} actualizadas ({Src} origen) en {Ms} ms.",
            inserted, updated, productos.Count, sw.ElapsedMilliseconds);
        return new LoadResult(Dimension, productos.Count, inserted, updated, sw.Elapsed);
    }

    private static DataTable BuildTable(IReadOnlyCollection<ProductCsv> productos)
    {
        var table = new DataTable();
        table.Columns.Add("ProductAltKey", typeof(int));
        table.Columns.Add("ProductName", typeof(string));
        table.Columns.Add("Category", typeof(string));
        table.Columns.Add("Price", typeof(decimal));

        foreach (var p in productos)
        {
            // --- Limpieza / normalización ---
            var nameClean = DataCleaner.CleanText(p.ProductName, 50);
            var name = nameClean is DBNull ? "N/A" : nameClean;       // ProductName es NOT NULL
            var category = DataCleaner.CleanText(p.Category, 50);      // el SP recorta a 10
            object price = p.Price < 0 ? DBNull.Value : p.Price;      // precio negativo -> inválido

            table.Rows.Add(p.ProductID, name, category, price);
        }
        return table;
    }
}
