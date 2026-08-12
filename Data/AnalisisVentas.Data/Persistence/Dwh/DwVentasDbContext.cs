using AnalisisVentas.Data.Entities.Dwh.Dimensions;
using AnalisisVentas.Data.Entities.Dwh.Facts;
using Microsoft.EntityFrameworkCore;

namespace AnalisisVentas.Data.Persistence.Dwh;

/// <summary>
/// Contexto de Entity Framework Core para el Data Warehouse DW_Ventas.
/// Se usa para <b>consultas de lectura y verificación</b> de las dimensiones
/// (conteos, muestras, endpoints del Api). La carga masiva se hace con ADO.NET
/// (SqlBulkCopy) + procedimientos almacenados por rendimiento; EF Core queda
/// para el lado de consumo, que es donde aporta más productividad.
/// </summary>
public sealed class DwVentasDbContext(DbContextOptions<DwVentasDbContext> options) : DbContext(options)
{
    public DbSet<DimCliente> DimClientes => Set<DimCliente>();
    public DbSet<DimProducto> DimProductos => Set<DimProducto>();
    public DbSet<DimFecha> DimFechas => Set<DimFecha>();
    public DbSet<FactVenta> FactVentas => Set<FactVenta>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DimCliente>(e =>
        {
            e.ToTable("DimCustomer");
            e.HasKey(x => x.CustomerKey);
            e.Property(x => x.CustomerKey).HasColumnName("CustomerKey");
        });

        modelBuilder.Entity<DimProducto>(e =>
        {
            e.ToTable("DimProduct");
            e.HasKey(x => x.ProductKey);
        });

        modelBuilder.Entity<DimFecha>(e =>
        {
            e.ToTable("DimDate");
            e.HasKey(x => x.DateKey);
            // El modelo de lectura mapea un subconjunto de columnas del DW
            // (QuarterName, YearMonth, YearQuarter no se necesitan en consultas).
        });

        // FactSales no tiene clave primaria: entidad sin clave (solo lectura).
        modelBuilder.Entity<FactVenta>(e =>
        {
            e.ToTable("FactSales");
            e.HasNoKey();
        });
    }
}
