using System.Data;
using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using SistemaAnalisisOpiniones.Extraction.Configuration;
using SistemaAnalisisOpiniones.Extraction.Models;

namespace SistemaAnalisisOpiniones.Load.Dimensions;

public sealed class DimensionLoader(
    IOptions<DimensionLoaderOptions> loaderOptions,
    IOptions<ExtractionStagingOptions> stagingOptions,
    IHostEnvironment environment,
    ILogger<DimensionLoader> logger) : IDimensionLoader
{
    private static readonly CultureInfo SpanishCulture = CultureInfo.GetCultureInfo("es-ES");
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<DimensionLoadResult> LoadAsync(CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        logger.LogInformation("Inicio de carga de dimensiones.");

        try
        {
            var stagingTask = ReadStagingAsync(cancellationToken);
            await using var sourceConnection = new SqlConnection(loaderOptions.Value.SourceConnectionString);
            await sourceConnection.OpenAsync(cancellationToken);
            var products = await ReadProductsAsync(sourceConnection, cancellationToken);
            var clients = await ReadClientsAsync(sourceConnection, cancellationToken);
            var staging = await stagingTask;

            var dates = staging.Surveys.Select(item => ParseDate(item.Fecha))
                .Concat(staging.Reviews.Select(item => DateOnly.FromDateTime(item.Fecha)))
                .Concat(staging.Comments.Select(item => DateOnly.FromDateTime(item.Fecha)))
                .Distinct()
                .Order()
                .Select(CreateDateDimension)
                .ToList();
            var classifications = staging.Surveys
                .Select(item => item.Clasificacion.Trim())
                .Where(value => value.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Order(StringComparer.OrdinalIgnoreCase)
                .Select(value => new ClassificationDimension(value))
                .ToList();

            await using var warehouseConnection = new SqlConnection(loaderOptions.Value.WarehouseConnectionString);
            await warehouseConnection.OpenAsync(cancellationToken);
            var summaries = new List<DimensionLoadSummary>
            {
                await LoadProductsAsync(warehouseConnection, products, cancellationToken),
                await LoadClientsAsync(warehouseConnection, clients, cancellationToken),
                await LoadDatesAsync(warehouseConnection, dates, cancellationToken),
                await LoadSourcesAsync(warehouseConnection, ApprovedSources(), cancellationToken),
                await LoadClassificationsAsync(warehouseConnection, classifications, cancellationToken)
            };

            stopwatch.Stop();
            logger.LogInformation("Carga de dimensiones completada en {Milliseconds:F2} ms.",
                stopwatch.Elapsed.TotalMilliseconds);
            return new DimensionLoadResult(summaries, stopwatch.Elapsed);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("Carga de dimensiones cancelada.");
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Carga de dimensiones fallida tras {Milliseconds:F2} ms.",
                stopwatch.Elapsed.TotalMilliseconds);
            throw;
        }
    }

    private async Task<StagingData> ReadStagingAsync(CancellationToken cancellationToken)
    {
        var settings = stagingOptions.Value;
        var directory = Path.GetFullPath(Path.Combine(environment.ContentRootPath, settings.BasePath));
        var surveysTask = ReadJsonLinesAsync<EncuestaExtractDto>(
            Path.Combine(directory, settings.EncuestasFile), cancellationToken);
        var reviewsTask = ReadJsonLinesAsync<ResenaExtractDto>(
            Path.Combine(directory, settings.ResenasFile), cancellationToken);
        var commentsTask = ReadJsonLinesAsync<ComentarioExtractDto>(
            Path.Combine(directory, settings.ComentariosFile), cancellationToken);
        await Task.WhenAll(surveysTask, reviewsTask, commentsTask);
        return new StagingData(await surveysTask, await reviewsTask, await commentsTask);
    }

    private static async Task<List<T>> ReadJsonLinesAsync<T>(string path, CancellationToken cancellationToken)
    {
        if (!File.Exists(path))
            throw new FileNotFoundException("No existe el archivo staging requerido.", path);

        var records = new List<T>();
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read,
            65536, FileOptions.Asynchronous | FileOptions.SequentialScan);
        using var reader = new StreamReader(stream);
        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(line))
                continue;
            records.Add(JsonSerializer.Deserialize<T>(line, JsonOptions)
                ?? throw new JsonException($"Registro JSON nulo en {Path.GetFileName(path)}."));
        }

        return records;
    }

    private static async Task<List<ProductDimension>> ReadProductsAsync(
        SqlConnection connection,
        CancellationToken cancellationToken)
    {
        const string query = """
            SELECT p.id_producto, p.nombre, c.nombre_categoria
            FROM dbo.productos p
            INNER JOIN dbo.categoria c ON c.id_categoria = p.id_categoria
            ORDER BY p.id_producto;
            """;
        await using var command = new SqlCommand(query, connection);
        await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SequentialAccess, cancellationToken);
        var records = new List<ProductDimension>();
        while (await reader.ReadAsync(cancellationToken))
        {
            records.Add(new ProductDimension(
                reader.GetInt32(0).ToString(CultureInfo.InvariantCulture),
                reader.GetString(1), reader.GetString(2)));
        }

        return records;
    }

    private static async Task<List<ClientDimension>> ReadClientsAsync(
        SqlConnection connection,
        CancellationToken cancellationToken)
    {
        const string query = """
            SELECT id_cliente, nombre, email
            FROM dbo.cliente
            ORDER BY id_cliente;
            """;
        await using var command = new SqlCommand(query, connection);
        await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SequentialAccess, cancellationToken);
        var records = new List<ClientDimension>();
        while (await reader.ReadAsync(cancellationToken))
        {
            records.Add(new ClientDimension(
                reader.GetInt32(0).ToString(CultureInfo.InvariantCulture),
                reader.GetString(1), reader.IsDBNull(2) ? null : reader.GetString(2)));
        }

        return records;
    }

    private async Task<DimensionLoadSummary> LoadProductsAsync(
        SqlConnection connection, IReadOnlyCollection<ProductDimension> records,
        CancellationToken cancellationToken) =>
        await LoadDimensionAsync(connection, "DM_Producto", "dbo.SP_Cargar_DM_Producto", records,
            (parameters, record) =>
            {
                AddVarchar(parameters, "@ID_Producto_origen", 50, record.SourceId);
                AddVarchar(parameters, "@Nombre_producto", 150, record.Name);
                AddVarchar(parameters, "@Categoria", 100, record.Category);
            }, cancellationToken);

    private async Task<DimensionLoadSummary> LoadClientsAsync(
        SqlConnection connection, IReadOnlyCollection<ClientDimension> records,
        CancellationToken cancellationToken) =>
        await LoadDimensionAsync(connection, "DM_Cliente", "dbo.SP_Cargar_DM_Cliente", records,
            (parameters, record) =>
            {
                AddVarchar(parameters, "@ID_Cliente_origen", 50, record.SourceId);
                AddVarchar(parameters, "@Nombre", 150, record.Name);
                AddVarchar(parameters, "@Email", 150, record.Email);
            }, cancellationToken);

    private async Task<DimensionLoadSummary> LoadDatesAsync(
        SqlConnection connection, IReadOnlyCollection<DateDimension> records,
        CancellationToken cancellationToken) =>
        await LoadDimensionAsync(connection, "DM_Fecha", "dbo.SP_Cargar_DM_Fecha", records,
            (parameters, record) =>
            {
                parameters.Add("@Fecha", SqlDbType.Date).Value = record.Date.ToDateTime(TimeOnly.MinValue);
                parameters.Add("@Dia", SqlDbType.Int).Value = record.Day;
                parameters.Add("@Mes", SqlDbType.Int).Value = record.Month;
                AddVarchar(parameters, "@Nombre_mes", 20, record.MonthName);
                parameters.Add("@Trimestre", SqlDbType.Int).Value = record.Quarter;
                parameters.Add("@Anio", SqlDbType.Int).Value = record.Year;
            }, cancellationToken);

    private async Task<DimensionLoadSummary> LoadSourcesAsync(
        SqlConnection connection, IReadOnlyCollection<SourceDimension> records,
        CancellationToken cancellationToken) =>
        await LoadDimensionAsync(connection, "DM_Fuente", "dbo.SP_Cargar_DM_Fuente", records,
            (parameters, record) =>
            {
                AddVarchar(parameters, "@Tipo_fuente", 50, record.Type);
                AddVarchar(parameters, "@Canal", 50, record.Channel);
                AddVarchar(parameters, "@Plataforma", 100, record.Platform);
            }, cancellationToken);

    private async Task<DimensionLoadSummary> LoadClassificationsAsync(
        SqlConnection connection, IReadOnlyCollection<ClassificationDimension> records,
        CancellationToken cancellationToken) =>
        await LoadDimensionAsync(connection, "DM_Clasificacion", "dbo.SP_Cargar_DM_Clasificacion", records,
            (parameters, record) => AddVarchar(parameters, "@Clasificacion", 30, record.Name),
            cancellationToken);

    private async Task<DimensionLoadSummary> LoadDimensionAsync<T>(
        SqlConnection connection, string dimension, string procedure, IReadOnlyCollection<T> records,
        Action<SqlParameterCollection, T> configureParameters, CancellationToken cancellationToken)
    {
        var inserted = 0;
        var updated = 0;
        var unchanged = 0;
        foreach (var record in records)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await using var command = new SqlCommand(procedure, connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            configureParameters(command.Parameters, record);
            var action = Convert.ToString(await command.ExecuteScalarAsync(cancellationToken),
                CultureInfo.InvariantCulture);
            switch (action)
            {
                case "INSERTADO":
                    inserted++;
                    break;
                case "ACTUALIZADO":
                    updated++;
                    break;
                case "SIN_CAMBIOS":
                    unchanged++;
                    break;
                default:
                    throw new InvalidDataException(
                        $"{procedure} devolvió un resultado desconocido: {action ?? "NULL"}.");
            }
        }

        var finalTotal = await CountDimensionAsync(connection, dimension, cancellationToken);
        logger.LogInformation(
            "{Dimension}: insertados={Inserted}; actualizados={Updated}; sin cambios={Unchanged}; total={Total}.",
            dimension, inserted, updated, unchanged, finalTotal);
        return new DimensionLoadSummary(dimension, inserted, updated, unchanged, finalTotal);
    }

    private static async Task<long> CountDimensionAsync(
        SqlConnection connection, string dimension, CancellationToken cancellationToken)
    {
        var query = dimension switch
        {
            "DM_Producto" => "SELECT COUNT_BIG(*) FROM dbo.DM_Producto;",
            "DM_Cliente" => "SELECT COUNT_BIG(*) FROM dbo.DM_Cliente;",
            "DM_Fecha" => "SELECT COUNT_BIG(*) FROM dbo.DM_Fecha;",
            "DM_Fuente" => "SELECT COUNT_BIG(*) FROM dbo.DM_Fuente;",
            "DM_Clasificacion" => "SELECT COUNT_BIG(*) FROM dbo.DM_Clasificacion;",
            _ => throw new ArgumentOutOfRangeException(nameof(dimension), dimension, null)
        };
        await using var command = new SqlCommand(query, connection);
        return Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
    }

    private static void AddVarchar(SqlParameterCollection parameters, string name, int size, string? value) =>
        parameters.Add(name, SqlDbType.VarChar, size).Value = (object?)value ?? DBNull.Value;

    private static DateOnly ParseDate(string value) =>
        DateOnly.TryParseExact(value.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var date)
            ? date
            : throw new InvalidDataException($"Fecha de encuesta inválida: {value}.");

    private static DateDimension CreateDateDimension(DateOnly date) =>
        new(date, date.Day, date.Month,
            SpanishCulture.DateTimeFormat.GetMonthName(date.Month).ToLower(SpanishCulture),
            ((date.Month - 1) / 3) + 1, date.Year);

    private static List<SourceDimension> ApprovedSources() =>
    [
        new("CSV", "EncuestaInterna", null),
        new("Web", "SitioWeb", null),
        new("Red Social", "RedSocial", "Facebook"),
        new("Red Social", "RedSocial", "Instagram"),
        new("Red Social", "RedSocial", "Twitter")
    ];

    private sealed record ProductDimension(string SourceId, string Name, string Category);
    private sealed record ClientDimension(string SourceId, string Name, string? Email);
    private sealed record DateDimension(DateOnly Date, int Day, int Month, string MonthName, int Quarter, int Year);
    private sealed record SourceDimension(string Type, string Channel, string? Platform);
    private sealed record ClassificationDimension(string Name);
    private sealed record StagingData(
        List<EncuestaExtractDto> Surveys,
        List<ResenaExtractDto> Reviews,
        List<ComentarioExtractDto> Comments);
}
