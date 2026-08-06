using AnalisisVentas.Data.Configuration;
using AnalisisVentas.Data.Entities.Db;
using AnalisisVentas.Data.Interfaces;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AnalisisVentas.Data.Persistence.Repositories.Db;

/// <summary>
/// Lee pedidos desde la base de datos relacional operacional (OLTP) usando
/// ADO.NET (Microsoft.Data.SqlClient) con lectura asíncrona en streaming.
/// La cadena de conexión se resuelve por nombre desde configuración segura,
/// nunca se escribe en el código (atributo de <b>seguridad</b>).
/// </summary>
public sealed class VentaDbReaderRepository(
    IOptions<SourceOptions> options,
    IConfiguration configuration,
    ILogger<VentaDbReaderRepository> logger) : IFileReaderRepository<Pedido>
{
    private readonly DatabaseOptions _db = options.Value.Database;

    public string SourceName => "db-oltp-ventas";

    public async Task<IReadOnlyCollection<Pedido>> ReadAllAsync(CancellationToken cancellationToken)
    {
        if (!_db.Enabled)
        {
            logger.LogInformation("Fuente BD deshabilitada por configuración.");
            return Array.Empty<Pedido>();
        }

        var connectionString = configuration.GetConnectionString(_db.ConnectionStringName);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            logger.LogWarning("No hay cadena de conexión '{Name}'. Se omite la fuente BD.", _db.ConnectionStringName);
            return Array.Empty<Pedido>();
        }

        if (string.IsNullOrWhiteSpace(_db.Query))
        {
            logger.LogWarning("No hay consulta SQL configurada para la fuente BD. Se omite.");
            return Array.Empty<Pedido>();
        }

        var records = new List<Pedido>();

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = new SqlCommand(_db.Query, connection) { CommandTimeout = _db.CommandTimeoutSeconds };
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            records.Add(new Pedido
            {
                OrderNumber = reader.GetInt32(reader.GetOrdinal("OrderNumber")),
                OrderDate = reader.GetDateTime(reader.GetOrdinal("OrderDate")),
                ClienteId = reader.GetInt32(reader.GetOrdinal("ClienteId")),
                ClienteNombre = GetNullableString(reader, "ClienteNombre"),
                ProductoId = reader.GetInt32(reader.GetOrdinal("ProductoId")),
                ProductoNombre = GetNullableString(reader, "ProductoNombre"),
                Cantidad = reader.GetInt32(reader.GetOrdinal("Cantidad")),
                PrecioUnitario = reader.GetDecimal(reader.GetOrdinal("PrecioUnitario")),
                Estado = reader.GetString(reader.GetOrdinal("Estado"))
            });
        }

        logger.LogInformation("BD: {Count} pedidos extraídos desde OLTP.", records.Count);
        return records;
    }

    private static string? GetNullableString(SqlDataReader reader, string column)
    {
        var ordinal = reader.GetOrdinal(column);
        return reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
    }
}
