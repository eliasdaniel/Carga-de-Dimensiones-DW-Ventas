namespace AnalisisVentas.Data.Entities.Csv;

/// <summary>Producto crudo leído desde products.csv.</summary>
public sealed class ProductCsv
{
    public int ProductID { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? Category { get; set; }
    public decimal Price { get; set; }
    public int Stock { get; set; }
}
