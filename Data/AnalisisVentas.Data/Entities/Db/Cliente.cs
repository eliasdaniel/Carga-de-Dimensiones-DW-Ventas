namespace AnalisisVentas.Data.Entities.Db;

/// <summary>Cliente en la base de datos relacional operacional (OLTP).</summary>
public sealed class Cliente
{
    public int ClienteId { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Ciudad { get; set; }
    public string? Pais { get; set; }
}
