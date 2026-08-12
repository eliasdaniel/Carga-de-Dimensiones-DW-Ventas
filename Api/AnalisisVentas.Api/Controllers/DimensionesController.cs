using AnalisisVentas.Data.Persistence.Dwh;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AnalisisVentas.Api.Controllers;

/// <summary>
/// Consulta de las dimensiones del DW mediante <b>Entity Framework Core</b>
/// (lado de lectura/verificación). Sirve para validar la carga y como base de
/// un dashboard.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class DimensionesController(DwVentasDbContext db) : ControllerBase
{
    /// <summary>Devuelve el conteo de filas de cada dimensión.</summary>
    [HttpGet("resumen")]
    public async Task<IActionResult> Resumen(CancellationToken ct)
    {
        var resumen = new
        {
            DimCustomer = await db.DimClientes.CountAsync(ct),
            DimProduct = await db.DimProductos.CountAsync(ct),
            DimDate = await db.DimFechas.CountAsync(ct),
            FactSales = await db.FactVentas.CountAsync(ct)
        };
        return Ok(resumen);
    }

    /// <summary>Muestra los primeros N clientes cargados (verificación rápida).</summary>
    [HttpGet("clientes")]
    public async Task<IActionResult> Clientes([FromQuery] int top = 10, CancellationToken ct = default)
    {
        var clientes = await db.DimClientes
            .Where(c => c.CustomerKey > 0)                 // excluye semillas -1/0
            .OrderBy(c => c.CustomerKey)
            .Take(Math.Clamp(top, 1, 200))
            .Select(c => new { c.CustomerKey, c.CustomerAltKey, c.FullName, c.City, c.Country })
            .ToListAsync(ct);
        return Ok(clientes);
    }

    /// <summary>Muestra los primeros N productos cargados.</summary>
    [HttpGet("productos")]
    public async Task<IActionResult> Productos([FromQuery] int top = 10, CancellationToken ct = default)
    {
        var productos = await db.DimProductos
            .Where(p => p.ProductKey > 0)
            .OrderBy(p => p.ProductKey)
            .Take(Math.Clamp(top, 1, 200))
            .Select(p => new { p.ProductKey, p.ProductAltKey, p.ProductName, p.Category, p.Price })
            .ToListAsync(ct);
        return Ok(productos);
    }
}
