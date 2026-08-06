namespace AnalisisVentas.Data.Entities.Dwh.Facts;

/// <summary>Tabla de hechos de ventas del DW (FactSales).</summary>
public sealed class FactVenta
{
    public int DateKey { get; set; }
    public int CustomerKey { get; set; }
    public int ProductKey { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }
    public int OrderNumber { get; set; }
    public string Status { get; set; } = string.Empty;
}
