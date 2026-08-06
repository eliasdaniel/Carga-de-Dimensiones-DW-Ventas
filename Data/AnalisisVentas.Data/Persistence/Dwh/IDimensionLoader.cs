namespace AnalisisVentas.Data.Persistence.Dwh;

/// <summary>Resultado de la carga de una dimensión (para trazabilidad y métricas).</summary>
public sealed record LoadResult(string Dimension, int SourceRows, int Inserted, int Updated, TimeSpan Elapsed)
{
    public static LoadResult Empty(string dim) => new(dim, 0, 0, 0, TimeSpan.Zero);
}

/// <summary>
/// Contrato de un cargador de dimensión del DW. Cada implementación lee su
/// fuente, la deja en staging (SqlBulkCopy) y ejecuta el procedimiento MERGE.
/// Abstraer la carga permite agregar dimensiones sin tocar el orquestador (OCP).
/// </summary>
public interface IDimensionLoader
{
    string Dimension { get; }
    Task<LoadResult> LoadAsync(CancellationToken cancellationToken);
}
