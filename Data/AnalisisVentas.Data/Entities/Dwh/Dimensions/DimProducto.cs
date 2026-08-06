namespace AnalisisVentas.Data.Entities.Dwh.Dimensions;

/// <summary>Dimensión Producto del DW (DimProduct).</summary>
public sealed class DimProducto
{
    public int ProductKey { get; set; }
    public int? ProductAltKey { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? Category { get; set; }
    public decimal? Price { get; set; }
}
