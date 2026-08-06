namespace AnalisisVentas.Data.Interfaces;

/// <summary>
/// Contrato común para leer/extraer datos de una fuente (CSV, Excel, BD o API).
/// Abstraer cada fuente detrás de esta interfaz permite agregar nuevas fuentes
/// sin modificar el Worker ni el orquestador (principios DIP y OCP de SOLID),
/// lo que da <b>escalabilidad</b> y <b>mantenibilidad</b>.
/// </summary>
/// <typeparam name="T">Tipo de registro que produce la fuente.</typeparam>
public interface IFileReaderRepository<T>
{
    /// <summary>Nombre lógico de la fuente (para logs y nombres de staging).</summary>
    string SourceName { get; }

    /// <summary>Lee de forma asíncrona todos los registros disponibles en la fuente.</summary>
    Task<IReadOnlyCollection<T>> ReadAllAsync(CancellationToken cancellationToken);
}
