namespace AnalisisVentas.Data.Entities.Dwh.Dimensions;

/// <summary>Dimensión Cliente del DW (DimCustomer). SCD tipo 2.</summary>
public sealed class DimCliente
{
    public int CustomerKey { get; set; }
    public int? CustomerAltKey { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? City { get; set; }
    public string? Country { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public bool IsCurrent { get; set; }
}
