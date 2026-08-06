namespace AnalisisVentas.Data.Configuration;

/// <summary>
/// Configuración centralizada de las fuentes de datos, enlazada desde
/// appsettings.json (sección "Sources") con el patrón Options. Centralizar
/// rutas, endpoints y nombres de conexión evita valores hardcodeados y mejora
/// la <b>seguridad</b> (credenciales fuera del código) y la <b>mantenibilidad</b>.
/// </summary>
public sealed class SourceOptions
{
    public const string SectionName = "Sources";

    public CsvOptions Csv { get; set; } = new();
    public ExcelOptions Excel { get; set; } = new();
    public DatabaseOptions Database { get; set; } = new();
    public ApiOptions Api { get; set; } = new();
}

public sealed class CsvOptions
{
    public bool Enabled { get; set; } = true;
    /// <summary>Carpeta que contiene los archivos CSV del export relacional de ventas.</summary>
    public string Directory { get; set; } = "SampleData";
    public string Delimiter { get; set; } = ",";
    public string CustomersFile { get; set; } = "customers.csv";
    public string ProductsFile { get; set; } = "products.csv";
    public string OrdersFile { get; set; } = "orders.csv";
    public string OrderDetailsFile { get; set; } = "order_details.csv";
}

public sealed class ExcelOptions
{
    public bool Enabled { get; set; } = true;
    public string FilePath { get; set; } = "SampleData/ventas.xlsx";
    public string SheetName { get; set; } = "Ventas";
}

public sealed class DatabaseOptions
{
    public bool Enabled { get; set; } = true;
    /// <summary>Nombre de la cadena de conexión (sección ConnectionStrings) de la BD OLTP.</summary>
    public string ConnectionStringName { get; set; } = "SourceOltp";
    public string Query { get; set; } = string.Empty;
    public int CommandTimeoutSeconds { get; set; } = 60;
}

public sealed class ApiOptions
{
    public bool Enabled { get; set; } = true;
    public string BaseUrl { get; set; } = string.Empty;
    public string ProductsResource { get; set; } = "products";
    public int TimeoutSeconds { get; set; } = 30;
    /// <summary>Variable de entorno / user-secret que contiene el API key.</summary>
    public string? ApiKeyEnvVar { get; set; }
}
