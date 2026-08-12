using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace AnalisisVentas.Data.Persistence.Dwh;

/// <summary>
/// Base común para los cargadores de dimensión. Centraliza el acceso a SQL Server
/// con <b>ADO.NET</b>: truncado de staging, carga masiva con <see cref="SqlBulkCopy"/>
/// y ejecución del procedimiento almacenado MERGE. La cadena de conexión se
/// resuelve por nombre desde configuración segura (nunca en código).
/// </summary>
public abstract class DimensionLoaderBase(IConfiguration configuration)
{
    protected const string ConnectionStringName = "DwVentas";

    protected string GetConnectionString()
    {
        var cs = configuration.GetConnectionString(ConnectionStringName);
        if (string.IsNullOrWhiteSpace(cs))
            throw new InvalidOperationException(
                $"No hay cadena de conexión '{ConnectionStringName}'. Configúrela con user-secrets o variables de entorno.");
        return cs;
    }

    /// <summary>Trunca la tabla de staging y carga el DataTable con SqlBulkCopy.</summary>
    protected static async Task BulkLoadStagingAsync(
        SqlConnection connection, string stagingTable, DataTable data, CancellationToken ct)
    {
        await using (var truncate = new SqlCommand($"TRUNCATE TABLE {stagingTable};", connection))
        {
            await truncate.ExecuteNonQueryAsync(ct);
        }

        using var bulk = new SqlBulkCopy(connection)
        {
            DestinationTableName = stagingTable,
            BatchSize = 5000,
            BulkCopyTimeout = 120
        };
        foreach (DataColumn col in data.Columns)
            bulk.ColumnMappings.Add(col.ColumnName, col.ColumnName);

        await bulk.WriteToServerAsync(data, ct);
    }

    /// <summary>Ejecuta el SP de MERGE y devuelve (insertadas, actualizadas).</summary>
    protected static async Task<(int inserted, int updated)> ExecMergeAsync(
        SqlConnection connection, string storedProcedure, CancellationToken ct)
    {
        await using var cmd = new SqlCommand(storedProcedure, connection)
        {
            CommandType = CommandType.StoredProcedure,
            CommandTimeout = 300
        };
        await using var reader = await cmd.ExecuteReaderAsync(ct);

        int inserted = 0, updated = 0;
        if (await reader.ReadAsync(ct))
        {
            inserted = reader.IsDBNull(0) ? 0 : reader.GetInt32(0);
            updated = reader.IsDBNull(1) ? 0 : reader.GetInt32(1);
        }
        return (inserted, updated);
    }

    /// <summary>Ejecuta un SP que no devuelve resultado (p. ej. la limpieza previa).</summary>
    protected static async Task ExecNonQuerySpAsync(
        SqlConnection connection, string storedProcedure, CancellationToken ct)
    {
        await using var cmd = new SqlCommand(storedProcedure, connection)
        {
            CommandType = CommandType.StoredProcedure,
            CommandTimeout = 300
        };
        await cmd.ExecuteNonQueryAsync(ct);
    }

    /// <summary>Ejecuta un SP que devuelve una única columna con un conteo.</summary>
    protected static async Task<int> ExecCountSpAsync(
        SqlConnection connection, string storedProcedure, CancellationToken ct)
    {
        await using var cmd = new SqlCommand(storedProcedure, connection)
        {
            CommandType = CommandType.StoredProcedure,
            CommandTimeout = 300
        };
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        if (await reader.ReadAsync(ct))
            return reader.IsDBNull(0) ? 0 : reader.GetInt32(0);
        return 0;
    }
}
