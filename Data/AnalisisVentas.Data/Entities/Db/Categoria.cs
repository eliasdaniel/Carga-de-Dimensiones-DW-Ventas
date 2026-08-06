namespace AnalisisVentas.Data.Entities.Db;

/// <summary>Categoría de producto en la base de datos operacional (OLTP).</summary>
public sealed class Categoria
{
    public int CategoriaId { get; set; }
    public string Nombre { get; set; } = string.Empty;
}
