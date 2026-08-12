namespace AnalisisVentas.Data.Persistence.Dwh;

/// <summary>
/// Contrato de un cargador de tabla de hechos. Reutiliza <see cref="LoadResult"/>
/// para reportar filas de origen e insertadas. La implementación debe ejecutar
/// primero el proceso de limpieza (truncado) y luego la carga.
/// </summary>
public interface IFactLoader
{
    string Fact { get; }
    Task<LoadResult> LoadAsync(CancellationToken cancellationToken);
}
