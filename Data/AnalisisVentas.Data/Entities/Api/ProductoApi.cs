namespace AnalisisVentas.Data.Entities.Api;

/// <summary>
/// Producto obtenido desde una API REST externa (catálogo de productos).
/// Sirve para enriquecer la dimensión de producto del Data Warehouse.
/// </summary>
public sealed class ProductoApi
{
    public int ProductAltKey { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? Category { get; set; }
    public decimal Price { get; set; }
}
