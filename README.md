# AnalisisVentas 

## Estructura de la solución

Tres proyectos agrupados en carpetas de solución (igual que el patrón de referencia):

```
AnalisisVentas.sln
├─ Api/
│   └─ AnalisisVentas.Api          Web API de consulta (ExtraccionController)
├─ Data/
│   └─ AnalisisVentas.Data         Entities  · Interfaces · Persistence/Repositories
└─ Proccess/
    └─ AnalisisVentas.WkService    Worker Service  — orquesta la extracción
```

La capa **Data** concentra el acceso a fuentes con el patrón *repository* sobre la interfaz
común `IFileReaderRepository<T>`; el **WkService** orquesta la extracción; y la **Api**
expone el estado del staging capa de consumo visual.

## Fuentes de datos

| Fuente | Repositorio | Tecnología |
|--------|-------------|------------|
| CSV (4 archivos) | `CsvFileReaderRepository<T>` | CsvHelper |
| BD relacional (OLTP) | `VentaDbReaderRepository` | ADO.NET (`Microsoft.Data.SqlClient`) |
| API REST | `ProductoApiReaderRepository` | `IHttpClientFactory` | 


## Requisitos

- **.NET SDK 8.0+** (probado también con SDK 10 compilando `net8.0`).
- SQL Server (opcional, solo si se habilita la fuente BD real).

