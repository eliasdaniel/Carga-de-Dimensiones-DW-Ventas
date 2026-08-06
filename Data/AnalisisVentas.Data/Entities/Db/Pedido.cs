namespace AnalisisVentas.Data.Entities.Db;

/// <summary>
/// Línea de pedido consultada desde la BD operacional (OLTP). Es el registro que
/// devuelve el repositorio de BD: incluye los nombres ya unidos (JOIN) de cliente
/// y producto para facilitar la posterior transformación hacia el DW.
/// </summary>
public sealed class Pedido
{
    public int OrderNumber { get; set; }
    public DateTime OrderDate { get; set; }
    public int ClienteId { get; set; }
    public string? ClienteNombre { get; set; }
    public int ProductoId { get; set; }
    public string? ProductoNombre { get; set; }
    public int Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
    public string Estado { get; set; } = string.Empty;
}
