# Sistema de Análisis de Opiniones

## Estado del proyecto

La solución implementa extracción, carga dimensional y carga incremental de `FACT_Opiniones` y `FACT_Satisfaccion`. Los registros con claves dimensionales no resueltas se rechazan sin inventar relaciones y se resumen por motivo.

## Tecnologías

.NET 8, C#, Worker Service, ASP.NET Core Web API, ADO.NET / Microsoft.Data.SqlClient, CsvHelper, IHttpClientFactory, System.Text.Json y SQL Server. El sistema transaccional anterior conserva Entity Framework Core.

## Estructura de la solución

| Proyecto | Responsabilidad |
|---|---|
| `SistemaAnalisisOpiniones.Data` | Modelo y acceso EF Core del sistema transaccional anterior. |
| `SistemaAnalisisOpiniones.Extraction` | `IExtractor<T>`, `CsvExtractor`, `DatabaseExtractor`, `ApiExtractor`, `ValidatedCsvReader`, `CsvFileService`, `ExtractionOrchestrator` y `JsonStagingWriter`. |
| `SistemaAnalisisOpiniones.Load` | Worker principal de extracción, cargadores de dimensiones y Facts, configuración, DI y modos de verificación. Conserva el ETL anterior como modo heredado. |
| `SistemaAnalisisOpiniones.Api` | API REST propia: `GET /api/comentarios`, con acceso ADO.NET. |

Load referencia Data y Extraction. Extraction y Api no dependen de Data; el consumidor se comunica con la API mediante HTTP.

## Fuentes y pipeline

| Origen | Extracción | Registros comprobados |
|---|---|---:|
| `surveys_part1.csv` | `CsvExtractor`, utilizando el lector CSV compartido. | 500 |
| `dbo.resenas_web` | `DatabaseExtractor`, mediante ADO.NET / SqlDataReader. | 200 |
| `dbo.comentarios_sociales` | Web API → `ApiExtractor` / IHttpClientFactory. | 200 |
| **Total** | | **900** |

`ExtractionOrchestrator` inicia las tres ramas concurrentemente mediante `Task.WhenAll`. Un único escritor genera dentro de Load:

```text
Staging/
├── encuestas.jsonl
├── resenas.jsonl
└── comentarios.jsonl
```

Cada línea representa un DTO JSON. Se conservaron 88 clientes NULL en comentarios. La escritura es progresiva y cada archivo se reemplaza solo cuando termina su fuente. Ante fallo se conserva su archivo anterior. No hay publicación conjunta de los tres archivos: comprobar el éxito global antes de consumir el conjunto.

Staging es almacenamiento temporal reproducible, excluido de Git, y **no representa carga al Data Warehouse**.

## Alcance

El proyecto implementa extracción y carga de `DM_Producto`, `DM_Cliente`, `DM_Fecha`, `DM_Fuente` y `DM_Clasificacion`, además de las Facts `FACT_Opiniones` y `FACT_Satisfaccion`. Las cargas de Facts usan TVP, procedimientos almacenados incrementales y la clave lógica `ID_Fuente_dim + ID_Origen`.

El ETL transaccional anterior permanece disponible únicamente mediante el argumento explícito `--run-legacy-etl`.

## Configuración y requisitos

Se requiere SDK .NET 8 y SQL Server con la base relacional `sistema_analisis_opiniones`, sus tablas y datos de origen. Los scripts de `Sql` documentan el modelo transaccional; los seis CSV se conservan en Load. Los conteos indicados corresponden a los datos utilizados en las pruebas.

Revisar la configuración externa antes de ejecutar:

- `ConnectionStrings:SistemaAnalisisOpiniones`: conexión relacional, configurada en Load y Api.
- `CsvFiles`: carpeta y nombres de CSV; las encuestas utilizan `Csv/surveys_part1.csv`.
- `ExternalApis:Comentarios`: URL base y timeout HTTP, actualmente 100 segundos.
- `ExtractionStaging`: carpeta de salida y nombres de archivos JSONL.

Las rutas relativas se resuelven desde el directorio de contenido de la aplicación. Load y Api admiten variables de entorno y User Secrets; en Development comparten el identificador de User Secrets existente. No guardar contraseñas en archivos versionados.

## Compilación y ejecución

Desde la raíz de la solución:

```bash
dotnet restore SistemaAnalisisOpiniones.sln
dotnet build SistemaAnalisisOpiniones.sln
```

### Web API

En Visual Studio, seleccionar `SistemaAnalisisOpiniones.Api` como proyecto de inicio y el perfil `http`. Alternativamente, desde la carpeta de Api:

```bash
dotnet run --no-build --launch-profile http
```

En Development dispone de Swagger en `http://localhost:5187/swagger`. Endpoint: `GET http://localhost:5187/api/comentarios`.

### Ejecución normal

Primero mantener la API ejecutándose en otra terminal. Después, desde `SistemaAnalisisOpiniones.Load`:

```bash
dotnet run
```

El Worker ejecuta una vez el pipeline de extracción actual, genera los tres archivos JSONL, muestra conteos y tiempos y finaliza la aplicación. Devuelve 0 si todas las fuentes terminan correctamente y 1 si alguna falla.

### Verificación opcional

El pipeline también puede ejecutarse directamente, sin iniciar el Worker:

```bash
dotnet run --no-build --no-launch-profile -- --verify-extraction-pipeline
```

También existen `--verify-csv-extraction`, `--verify-database-extraction` y `--verify-api-extraction` para verificaciones individuales. El último requiere la API.

### ETL heredado

El ETL transaccional anterior no forma parte del flujo principal de esta actividad. Solo se inicia de forma explícita:

```bash
dotnet run -- --run-legacy-etl
```

Este modo puede escribir en la base transaccional.

### Carga de dimensiones

Con los tres JSONL de staging disponibles, desde `SistemaAnalisisOpiniones.Load`:

```bash
dotnet run --no-build --no-launch-profile -- --load-dimensions
```

`DimensionLoader` obtiene Producto y Cliente de las tablas maestras transaccionales, obtiene Fecha y Clasificación de staging y aplica el mapeo aprobado de Fuente. La escritura usa ADO.NET y procedimientos almacenados en `DW_Analisis_Opiniones`.

Producto y Cliente usan dimensión Tipo 1. Cada procedimiento informa `INSERTADO`, `ACTUALIZADO` o `SIN_CAMBIOS`; las demás dimensiones evitan duplicados por su clave de negocio.

### Carga de Facts

Después de desplegar los scripts `03`, `07` y `08` de `Sql/DW`, ejecutar desde `SistemaAnalisisOpiniones.Load`:

```bash
dotnet run --no-build --no-launch-profile -- --load-facts
```

`FACT_Opiniones` recibe encuestas, reseñas web y comentarios sociales. `FACT_Satisfaccion` recibe únicamente encuestas y reseñas con puntaje. Un puntaje de 4 o 5 se considera satisfecho. La clasificación social reutiliza `KeywordClassifier` en C#.

La consola informa registros leídos, válidos, rechazados, insertados, actualizados, sin cambios y totales finales. Los rechazos se agrupan por motivo sin mostrar nombres, correos ni comentarios.

## Atributos de calidad

### Rendimiento

async/await, SqlDataReader, IAsyncEnumerable, Task.WhenAll, escritura progresiva JSONL y medición con Stopwatch. La API y su consumidor materializan listas: la rama HTTP no es streaming completo.

### Escalabilidad

IExtractor<T> permite implementaciones independientes. Una fuente adicional requiere ampliar DI, la orquestación y su resultado, sin modificar los extractores existentes.

### Mantenibilidad

DI, separación de responsabilidades, DTO específicos y servicios desacoplados. Existe un único lector CSV, compartido con el ETL anterior mediante Extraction, sin copy-paste.

### Seguridad

Configuración externa, ausencia de credenciales hardcodeadas en clases y User Secrets disponible. La API actual es de desarrollo local, sin autenticación.

Los scripts `04_Verificacion.sql` y `09_Prueba_Actualizacion_Facts.sql` permiten validar integridad, idempotencia y actualización controlada con rollback.
