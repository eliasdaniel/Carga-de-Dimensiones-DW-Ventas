using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AnalisisVentas.Data.Configuration;
using AnalisisVentas.Data.Entities.Api;
using AnalisisVentas.Data.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AnalisisVentas.Data.Persistence.Repositories.Api;

/// <summary>
/// Consume una API REST (catálogo de productos) usando
/// <see cref="IHttpClientFactory"/>, que reutiliza el pool de conexiones y evita
/// el agotamiento de sockets (<b>rendimiento</b>/<b>escalabilidad</b>). El API key
/// se lee de una variable de entorno, nunca del código (<b>seguridad</b>).
/// </summary>
public sealed class ProductoApiReaderRepository(
    IHttpClientFactory httpClientFactory,
    IOptions<SourceOptions> options,
    ILogger<ProductoApiReaderRepository> logger) : IFileReaderRepository<ProductoApi>
{
    public const string HttpClientName = "productos-api";

    private readonly ApiOptions _api = options.Value.Api;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString
    };

    public string SourceName => "api-productos";

    public async Task<IReadOnlyCollection<ProductoApi>> ReadAllAsync(CancellationToken cancellationToken)
    {
        if (!_api.Enabled || string.IsNullOrWhiteSpace(_api.BaseUrl))
        {
            logger.LogInformation("Fuente API deshabilitada o sin BaseUrl. Se omite.");
            return Array.Empty<ProductoApi>();
        }

        var client = httpClientFactory.CreateClient(HttpClientName);

        if (!string.IsNullOrWhiteSpace(_api.ApiKeyEnvVar))
        {
            var apiKey = Environment.GetEnvironmentVariable(_api.ApiKeyEnvVar);
            if (!string.IsNullOrWhiteSpace(apiKey))
                client.DefaultRequestHeaders.Add("X-Api-Key", apiKey);
        }

        var dtos = await client.GetFromJsonAsync<List<ProductDto>>(
            _api.ProductsResource, JsonOptions, cancellationToken) ?? [];

        var records = dtos.Select(d => new ProductoApi
        {
            ProductAltKey = d.Id,
            ProductName = d.Title ?? string.Empty,
            Category = d.Category,
            Price = d.Price
        }).ToList();

        logger.LogInformation("API: {Count} productos recuperados desde {Base}{Resource}.",
            records.Count, _api.BaseUrl, _api.ProductsResource);

        return records;
    }

    /// <summary>DTO de transporte que refleja el JSON de la API (desacoplado del dominio).</summary>
    private sealed class ProductDto
    {
        public int Id { get; set; }
        public string? Title { get; set; }
        public string? Category { get; set; }
        public decimal Price { get; set; }
    }
}
