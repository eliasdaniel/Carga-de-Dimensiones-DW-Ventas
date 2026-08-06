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
/// Carga la dimensión <b>DimCustomer</b> desde customers.csv:
/// lee el CSV, arma el FullName, carga a stg.DimCustomer con SqlBulkCopy y
/// ejecuta stg.usp_LoadDimCustomer (MERGE idempotente).
/// </summary>
public sealed class DimCustomerLoader(
    IFileReaderRepository<CustomerCsv> customersCsv,
    IConfiguration configuration,
    ILogger<DimCustomerLoader> logger) : DimensionLoaderBase(configuration), IDimensionLoader
{
    public string Dimension => "DimCustomer";

    public async Task<LoadResult> LoadAsync(CancellationToken cancellationToken)
    {
        var sw = Stopwatch.StartNew();

        var clientes = await customersCsv.ReadAllAsync(cancellationToken);
        if (clientes.Count == 0)
        {
            logger.LogWarning("DimCustomer: no hay filas en customers.csv. Se omite.");
            return LoadResult.Empty(Dimension);
        }

        var table = BuildTable(clientes);

        await using var connection = new SqlConnection(GetConnectionString());
        await connection.OpenAsync(cancellationToken);
        await BulkLoadStagingAsync(connection, "stg.DimCustomer", table, cancellationToken);
        var (inserted, updated) = await ExecMergeAsync(connection, "stg.usp_LoadDimCustomer", cancellationToken);

        sw.Stop();
        logger.LogInformation("DimCustomer cargada: {Ins} nuevas, {Upd} actualizadas ({Src} origen) en {Ms} ms.",
            inserted, updated, clientes.Count, sw.ElapsedMilliseconds);
        return new LoadResult(Dimension, clientes.Count, inserted, updated, sw.Elapsed);
    }

    private static DataTable BuildTable(IReadOnlyCollection<CustomerCsv> clientes)
    {
        var table = new DataTable();
        table.Columns.Add("CustomerAltKey", typeof(int));
        table.Columns.Add("FullName", typeof(string));
        table.Columns.Add("Email", typeof(string));
        table.Columns.Add("Phone", typeof(string));
        table.Columns.Add("City", typeof(string));
        table.Columns.Add("Country", typeof(string));

        foreach (var c in clientes)
        {
            // --- Limpieza / normalización (fase de Transformación) ---
            var fullNameClean = DataCleaner.CleanText($"{c.FirstName} {c.LastName}", 30);
            var fullName = fullNameClean is DBNull ? "N/A" : fullNameClean; // FullName es NOT NULL
            var email = DataCleaner.CleanEmail(c.Email, 40);        // inválido -> NULL
            var phone = DataCleaner.CleanPhone(c.Phone, 15);        // formato + dígitos
            var city = DataCleaner.RemoveParenthetical(c.City, 50);    // quita (...)
            var country = DataCleaner.RemoveParenthetical(c.Country, 50); // quita (...)

            table.Rows.Add(c.CustomerID, fullName, email, phone, city, country);
        }
        return table;
    }
}
