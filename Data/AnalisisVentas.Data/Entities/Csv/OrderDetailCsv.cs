namespace AnalisisVentas.Data.Entities.Csv;

/// <summary>Línea de detalle de pedido cruda leída desde order_details.csv.</summary>
public sealed class OrderDetailCsv
{
    public int OrderID { get; set; }
    public int ProductID { get; set; }
    public int Quantity { get; set; }
    public decimal TotalPrice { get; set; }
}
