namespace AnalisisVentas.Data.Entities.Dwh.Dimensions;

/// <summary>Dimensión Fecha del DW (DimDate).</summary>
public sealed class DimFecha
{
    public int DateKey { get; set; }
    public DateTime FullDate { get; set; }
    public byte Day { get; set; }
    public byte Month { get; set; }
    public string MonthName { get; set; } = string.Empty;
    public byte Quarter { get; set; }
    public short Year { get; set; }
    public byte DayOfWeek { get; set; }
    public string DayName { get; set; } = string.Empty;
    public bool IsWeekend { get; set; }
}
