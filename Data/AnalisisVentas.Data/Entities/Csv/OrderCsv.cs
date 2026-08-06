namespace AnalisisVentas.Data.Entities.Csv;

/// <summary>Cabecera de pedido cruda leída desde orders.csv.</summary>
public sealed class OrderCsv
{
    public int OrderID { get; set; }
    public int CustomerID { get; set; }
    public DateTime OrderDate { get; set; }
    public string Status { get; set; } = string.Empty;
}
