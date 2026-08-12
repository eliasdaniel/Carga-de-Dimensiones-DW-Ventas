# AnalisisVentas — Proceso de Extracción ETL (.NET 8)

Solución de la **Actividad 1: Creación de la Arquitectura y Desarrollo del Proceso de
Extracción**. Implementa la fase **E (Extracción)** de un pipeline ETL que alimenta el
Data Warehouse analítico **`DW_Ventas`** (esquema en estrella: `DimCliente`, `DimFecha`,
`DimProducto`, `FactVenta`).

El servicio lee **varias fuentes** de forma concurrente y deja los datos en un área de
**staging** (archivos JSON) listos para las fases de transformación y carga.

## Estructura de la solución

Tres proyectos agrupados en carpetas de solución (igual que el patrón de referencia):

```
AnalisisVentas.sln
├─ Api/
│   └─ AnalisisVentas.Api          Web API de consulta (ExtraccionController)
├─ Data/
│   └─ AnalisisVentas.Data         Entities (por fuente) · Interfaces · Persistence/Repositories
└─ Proccess/
    └─ AnalisisVentas.WkService    Worker Service (.NET 8) — orquesta la extracción
```

La capa **Data** concentra el acceso a fuentes con el patrón *repository* sobre la interfaz
común `IFileReaderRepository<T>`; el **WkService** orquesta la extracción; y la **Api**
expone el estado del staging (capa de consumo/visualización).

## Fuentes de datos

| Fuente | Repositorio | Tecnología | Qué extrae |
|--------|-------------|------------|------------|
| CSV (4 archivos) | `CsvFileReaderRepository<T>` | CsvHelper | `customers`, `products`, `orders`, `order_details` |
| Excel (opcional) | `ExcelVentaFileReaderRepository` | ClosedXML | ventas desde una hoja `.xlsx` |
| BD relacional (OLTP) | `VentaDbReaderRepository` | ADO.NET (`Microsoft.Data.SqlClient`) | pedidos desde la BD operacional |
| API REST | `ProductoApiReaderRepository` | `IHttpClientFactory` | catálogo de productos |

Los CSV de ejemplo están en [`SampleData/`](SampleData/) y se copian a la salida del
Worker al compilar.

## Requisitos

- **.NET SDK 8.0+** (probado también con SDK 10 compilando `net8.0`).
- SQL Server (opcional, solo si se habilita la fuente BD real).

## Configuración

Toda la configuración está **centralizada** en
`Proccess/AnalisisVentas.WkService/appsettings.json` (sección `Sources`). **Las credenciales
NO se guardan en el repositorio.** Usar `dotnet user-secrets` o variables de entorno:

```bash
cd Proccess/AnalisisVentas.WkService
dotnet user-secrets set "ConnectionStrings:SourceOltp" "Server=...;Database=VentasOLTP;Encrypt=True;TrustServerCertificate=True"
```

El API key (si la API lo requiere) se lee de la variable de entorno indicada en
`Sources:Api:ApiKeyEnvVar` (por defecto `PRODUCTS_API_KEY`).

## Ejecución

```bash
dotnet build AnalisisVentas.sln -c Release

cd Proccess/AnalisisVentas.WkService
$env:DOTNET_ENVIRONMENT="Development"   # PowerShell
dotnet run -c Release
```

En modo `Development` el servicio hace **una sola corrida** (`RunOnceAndExit=true`) con la
fuente de BD deshabilitada, ideal para probar sin infraestructura. En producción corre en
bucle según `Etl:Interval`.

### API de consulta

Con el proyecto `AnalisisVentas.Api` en ejecución:

- `GET /api/extraccion/staging` — lista los lotes escritos en staging con su conteo.
- `GET /api/extraccion/health` — comprobación de salud.

## Atributos de calidad

- **Rendimiento** — lectura asíncrona en streaming, todas las fuentes en paralelo con
  `Task.WhenAll`, `IHttpClientFactory` para reutilizar conexiones. Cada fuente se cronometra
  con `Stopwatch` (en la prueba se procesaron ~87 mil filas en ~2,7 s).
- **Escalabilidad** — cada fuente es un `IFileReaderRepository<T>` independiente; agregar
  una fuente es implementar la interfaz y registrar una línea en `DependencyInjection`.
- **Seguridad** — credenciales fuera del código (user-secrets / variables de entorno),
  conexiones cifradas, API key inyectada en runtime. `.gitignore` excluye secretos, logs y
  datos de staging.
- **Mantenibilidad** — separación por proyectos y capas, interfaces para abstraer fuentes y
  staging, configuración por Options, logging estructurado con Serilog.
