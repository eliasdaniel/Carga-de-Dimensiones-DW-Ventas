namespace AnalisisVentas.Data.Interfaces;

/// <summary>
/// Persiste los registros extraídos en el área de <b>staging</b> (archivos
/// temporales o tablas staging) antes de las fases de transformación y carga.
/// Al ser una abstracción, el destino se puede cambiar sin tocar los lectores.
/// </summary>
public interface IStagingWriter
{
    Task WriteAsync<T>(string sourceName, IReadOnlyCollection<T> records, CancellationToken cancellationToken);
}
