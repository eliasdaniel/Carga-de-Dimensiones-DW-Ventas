using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace AnalisisVentas.Api.Controllers;

/// <summary>
/// Endpoint de consulta del proceso de extracción. Expone un resumen de los
/// lotes que el Worker ha dejado en el área de staging, útil para un dashboard
/// o para monitoreo. (Capa de visualización de la arquitectura ETL.)
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class ExtraccionController(IConfiguration configuration, ILogger<ExtraccionController> logger) : ControllerBase
{
    private string StagingDir => configuration["Staging:Directory"] ?? "staging";

    /// <summary>Lista los archivos de staging generados por el Worker, con su conteo de registros.</summary>
    [HttpGet("staging")]
    public async Task<IActionResult> GetStagingSummary(CancellationToken cancellationToken)
    {
        if (!Directory.Exists(StagingDir))
        {
            logger.LogInformation("Directorio de staging '{Dir}' aún no existe.", StagingDir);
            return Ok(Array.Empty<object>());
        }

        var summaries = new List<object>();
        foreach (var file in Directory.EnumerateFiles(StagingDir, "*.json").OrderByDescending(f => f))
        {
            int count;
            try
            {
                await using var stream = System.IO.File.OpenRead(file);
                using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
                count = doc.RootElement.ValueKind == JsonValueKind.Array ? doc.RootElement.GetArrayLength() : 0;
            }
            catch (JsonException)
            {
                count = -1; // archivo ilegible
            }

            var info = new FileInfo(file);
            summaries.Add(new
            {
                file = info.Name,
                records = count,
                sizeBytes = info.Length,
                modifiedUtc = info.LastWriteTimeUtc
            });
        }

        return Ok(summaries);
    }

    /// <summary>Comprobación de salud del servicio.</summary>
    [HttpGet("health")]
    public IActionResult Health() => Ok(new { status = "ok", utc = DateTime.UtcNow });
}
