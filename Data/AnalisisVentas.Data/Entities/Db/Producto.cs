namespace AnalisisVentas.Data.Entities.Db;

/// <summary>Producto en la base de datos operacional (OLTP).</summary>
public sealed class Producto
{
    public int ProductoId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public int CategoriaId { get; set; }
    public decimal Precio { get; set; }
}
