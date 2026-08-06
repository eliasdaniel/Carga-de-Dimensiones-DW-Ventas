namespace AnalisisVentas.Data.Entities.Excel;

/// <summary>
/// Registro crudo de una venta leído desde una hoja de cálculo Excel
/// (por ejemplo, metas de venta o ventas registradas manualmente por sucursal).
/// </summary>
public sealed class VentaExcel
{
    public int OrderNumber { get; set; }
    public DateTime OrderDate { get; set; }
    public int CustomerAltKey { get; set; }
    public int ProductAltKey { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public string Status { get; set; } = string.Empty;
}
