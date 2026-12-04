using System.Data;
using System.Diagnostics;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using SistemaAnalisisOpiniones.Load.Services;

namespace SistemaAnalisisOpiniones.Load.Facts;

public sealed class FactLoader(
    IOptions<FactLoaderOptions> loaderOptions,
    IKeywordClassifier classifier,
    ILogger<FactLoader> logger) : IFactLoader
{
    private const string ProductNotResolved = "PRODUCTO_NO_RESUELTO";
    private const string ClientNotResolved = "CLIENTE_NO_RESUELTO";
    private const string DateNotResolved = "FECHA_NO_RESUELTA";
    private const string SourceNotResolved = "FUENTE_NO_RESUELTA";
    private const string ClassificationNotResolved = "CLASIFICACION_NO_RESUELTA";
    private const string InvalidScore = "PUNTAJE_INVALIDO";

    public async Task<FactLoadResult> LoadAsync(CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        logger.LogInformation("Inicio de carga de Facts.");

        try
        {
            var options = loaderOptions.Value;
            var warehouseDatabase = GetWarehouseDatabase(options);
            await using var sourceConnection = new SqlConnection(options.SourceConnectionString);
            await sourceConnection.OpenAsync(cancellationToken);

            var sourceRecords = await ReadSourceRecordsAsync(
                sourceConnection, warehouseDatabase, cancellationToken);
            var classifications = await ReadClassificationsAsync(
                sourceConnection, warehouseDatabase, cancellationToken);

            var opinionRows = new List<FactOpinionRow>();
            var satisfactionRows = new List<FactSatisfactionRow>();
            var rejections = new List<FactRejection>();
            var opinionRead = 0;
            var satisfactionRead = 0;

            foreach (var source in sourceRecords)
            {
                cancellationToken.ThrowIfCancellationRequested();
                opinionRead++;

                string? baseReason = ResolveBaseReason(source);
                if (baseReason is null)
                {
                    int? classificationId = source.ClassificationId;
                    if (source.SourceType == SourceType.Social)
                    {
                        string classification = classifier.Classify(source.SocialComment ?? string.Empty);
                        classifications.TryGetValue(classification, out int resolvedClassification);
                        classificationId = resolvedClassification == 0 ? null : resolvedClassification;
                    }

                    if (classificationId is null)
                    {
                        rejections.Add(CreateRejection("FACT_Opiniones", source, ClassificationNotResolved));
                    }
                    else
                    {
                        opinionRows.Add(new FactOpinionRow(
                            source.ProductId!.Value,
                            source.ClientId,
                            source.DateId!.Value,
                            source.SourceId!.Value,
                            classificationId.Value,
                            source.OriginId,
                            1));
                    }
                }
                else
                {
                    rejections.Add(CreateRejection("FACT_Opiniones", source, baseReason));
                }

                if (source.SourceType == SourceType.Social || source.Score is null)
                    continue;

                satisfactionRead++;
                if (baseReason is not null)
                {
                    rejections.Add(CreateRejection("FACT_Satisfaccion", source, baseReason));
                }
                else if (source.Score is < 1 or > 5)
                {
                    rejections.Add(CreateRejection("FACT_Satisfaccion", source, InvalidScore));
                }
                else
                {
                    decimal score = source.Score.Value;
                    satisfactionRows.Add(new FactSatisfactionRow(
                        source.ProductId!.Value,
                        source.ClientId,
                        source.DateId!.Value,
                        source.SourceId!.Value,
                        source.OriginId,
                        score,
                        score >= 4,
                        1));
                }
            }

            FactWriteSummary opinionWrite;
            FactWriteSummary satisfactionWrite;
            if (opinionRows.Count == 0 && satisfactionRows.Count == 0)
            {
                (long opinionTotal, long satisfactionTotal) = await ReadFinalTotalsAsync(
                    sourceConnection, warehouseDatabase, cancellationToken);
                opinionWrite = new FactWriteSummary(0, 0, 0, opinionTotal);
                satisfactionWrite = new FactWriteSummary(0, 0, 0, satisfactionTotal);
            }
            else
            {
                await using var warehouseConnection = new SqlConnection(options.WarehouseConnectionString);
                await warehouseConnection.OpenAsync(cancellationToken);
                opinionWrite = opinionRows.Count == 0
                    ? new FactWriteSummary(0, 0, 0,
                        await ReadCountAsync(warehouseConnection, "dbo.FACT_Opiniones", cancellationToken))
                    : await WriteOpinionsAsync(warehouseConnection, opinionRows, cancellationToken);
                satisfactionWrite = satisfactionRows.Count == 0
                    ? new FactWriteSummary(0, 0, 0,
                        await ReadCountAsync(warehouseConnection, "dbo.FACT_Satisfaccion", cancellationToken))
                    : await WriteSatisfactionAsync(warehouseConnection, satisfactionRows, cancellationToken);
            }

            foreach (var group in rejections.GroupBy(item => new { item.Fact, item.Reason }))
            {
                logger.LogWarning("{Fact}: rechazados={Count}; motivo={Reason}.",
                    group.Key.Fact, group.Count(), group.Key.Reason);
            }

            stopwatch.Stop();
            var result = new FactLoadResult(
                CreateSummary("FACT_Opiniones", opinionRead, opinionRows.Count, opinionWrite),
                CreateSummary("FACT_Satisfaccion", satisfactionRead, satisfactionRows.Count, satisfactionWrite),
                rejections,
                stopwatch.Elapsed);
            logger.LogInformation("Carga de Facts completada en {Milliseconds:F2} ms.",
                stopwatch.Elapsed.TotalMilliseconds);
            return result;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("Carga de Facts cancelada.");
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Carga de Facts fallida tras {Milliseconds:F2} ms.",
                stopwatch.Elapsed.TotalMilliseconds);
            throw;
        }
    }

    private static string GetWarehouseDatabase(FactLoaderOptions options)
    {
        var source = new SqlConnectionStringBuilder(options.SourceConnectionString);
        var warehouse = new SqlConnectionStringBuilder(options.WarehouseConnectionString);
        if (!string.Equals(source.DataSource, warehouse.DataSource, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Origen y Data Warehouse deben estar en la misma instancia SQL Server.");
        if (string.IsNullOrWhiteSpace(warehouse.InitialCatalog))
            throw new InvalidOperationException("La conexión del Data Warehouse no define la base de datos.");
        return $"[{warehouse.InitialCatalog.Replace("]", "]]", StringComparison.Ordinal)}]";
    }

    private static async Task<List<SourceFactRecord>> ReadSourceRecordsAsync(
        SqlConnection connection,
        string warehouseDatabase,
        CancellationToken cancellationToken)
    {
        string query = BuildExtractionQuery(warehouseDatabase);
        await using var command = new SqlCommand(query, connection);
        await using var reader = await command.ExecuteReaderAsync(
            CommandBehavior.SequentialAccess, cancellationToken);
        var records = new List<SourceFactRecord>();
        while (await reader.ReadAsync(cancellationToken))
        {
            records.Add(new SourceFactRecord(
                ParseSourceType(reader.GetString(0)),
                reader.GetString(1),
                reader.GetBoolean(2),
                reader.IsDBNull(3) ? null : reader.GetInt32(3),
                reader.IsDBNull(4) ? null : reader.GetInt32(4),
                reader.IsDBNull(5) ? null : reader.GetInt32(5),
                reader.IsDBNull(6) ? null : reader.GetInt32(6),
                reader.IsDBNull(7) ? null : reader.GetInt32(7),
                reader.IsDBNull(8) ? null : reader.GetString(8),
                reader.IsDBNull(9) ? null : reader.GetInt16(9)));
        }

        return records;
    }

    private static async Task<Dictionary<string, int>> ReadClassificationsAsync(
        SqlConnection connection,
        string warehouseDatabase,
        CancellationToken cancellationToken)
    {
        string query = $"SELECT ID_Clasificacion_dim, Clasificacion FROM {warehouseDatabase}.dbo.DM_Clasificacion;";
        await using var command = new SqlCommand(query, connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var classifications = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        while (await reader.ReadAsync(cancellationToken))
            classifications.Add(reader.GetString(1), reader.GetInt32(0));
        return classifications;
    }

    private static string BuildExtractionQuery(string warehouseDatabase) => $$"""
        WITH OrigenFacts AS
        (
            SELECT
                N'ENCUESTA' AS TipoOrigen,
                CONVERT(varchar(50), e.id_encuesta) AS ID_Origen,
                e.id_producto_origen AS ProductoOrigen,
                e.id_cliente_origen AS ClienteOrigen,
                e.fecha,
                e.fuente_origen AS Canal,
                CONVERT(varchar(100), NULL) AS Plataforma,
                e.clasificacion_origen AS Clasificacion,
                CONVERT(varchar(max), NULL) AS ComentarioSocial,
                e.puntaje_satisfaccion AS Puntaje
            FROM dbo.encuestas e

            UNION ALL

            SELECT
                N'RESENA',
                r.id_review,
                CONVERT(varchar(50), TRY_CONVERT(int, STUFF(r.id_producto_origen, 1, 1, ''))),
                CONVERT(varchar(50), TRY_CONVERT(int, STUFF(r.id_cliente_origen, 1, 1, ''))),
                r.fecha,
                N'SitioWeb',
                NULL,
                CASE
                    WHEN r.rating >= 4 THEN N'Positiva'
                    WHEN r.rating = 3 THEN N'Neutra'
                    WHEN r.rating <= 2 THEN N'Negativa'
                END,
                NULL,
                r.rating
            FROM dbo.resenas_web r

            UNION ALL

            SELECT
                N'SOCIAL',
                s.id_comment,
                CONVERT(varchar(50), TRY_CONVERT(int, STUFF(s.id_producto_origen, 1, 1, ''))),
                CASE WHEN s.id_cliente_origen IS NULL THEN NULL
                     ELSE CONVERT(varchar(50), TRY_CONVERT(int, STUFF(s.id_cliente_origen, 1, 1, '')))
                END,
                s.fecha,
                N'RedSocial',
                s.fuente_origen,
                NULL,
                s.comentario,
                NULL
            FROM dbo.comentarios_sociales s
        )
        SELECT
            o.TipoOrigen,
            o.ID_Origen,
            CONVERT(bit, CASE WHEN o.ClienteOrigen IS NULL THEN 0 ELSE 1 END),
            p.ID_Producto_dim,
            c.ID_Cliente_dim,
            d.ID_Fecha,
            f.ID_Fuente_dim,
            k.ID_Clasificacion_dim,
            o.ComentarioSocial,
            o.Puntaje
        FROM OrigenFacts o
        LEFT JOIN {{warehouseDatabase}}.dbo.DM_Producto p
            ON p.ID_Producto_origen = o.ProductoOrigen
        LEFT JOIN {{warehouseDatabase}}.dbo.DM_Cliente c
            ON c.ID_Cliente_origen = o.ClienteOrigen
        LEFT JOIN {{warehouseDatabase}}.dbo.DM_Fecha d
            ON d.Fecha = o.fecha
        LEFT JOIN {{warehouseDatabase}}.dbo.DM_Fuente f
            ON f.Canal = o.Canal
           AND ISNULL(f.Plataforma, '') = ISNULL(o.Plataforma, '')
        LEFT JOIN {{warehouseDatabase}}.dbo.DM_Clasificacion k
            ON k.Clasificacion = o.Clasificacion
        ORDER BY o.TipoOrigen, o.ID_Origen;
        """;

    private static string? ResolveBaseReason(SourceFactRecord source)
    {
        if (source.ProductId is null)
            return ProductNotResolved;
        if (source.HasClientSource && source.ClientId is null)
            return ClientNotResolved;
        if (source.DateId is null)
            return DateNotResolved;
        if (source.SourceId is null)
            return SourceNotResolved;
        return null;
    }

    private static FactRejection CreateRejection(
        string fact,
        SourceFactRecord source,
        string reason) => new(fact, source.SourceType.ToString().ToUpperInvariant(), source.OriginId, reason);

    private static FactLoadSummary CreateSummary(
        string fact,
        int read,
        int valid,
        FactWriteSummary write) => new(
            fact,
            read,
            valid,
            read - valid,
            write.Inserted,
            write.Updated,
            write.Unchanged,
            write.FinalTotal);

    private static async Task<FactWriteSummary> WriteOpinionsAsync(
        SqlConnection connection,
        IReadOnlyCollection<FactOpinionRow> rows,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(rows);
        if (rows.Count == 0)
            throw new ArgumentException("La colección de opiniones no puede estar vacía.", nameof(rows));

        DataTable table = ToOpinionDataTable(rows);
        await using var command = new SqlCommand("dbo.SP_Cargar_FACT_Opiniones", connection)
        {
            CommandType = CommandType.StoredProcedure
        };
        SqlParameter parameter = command.Parameters.AddWithValue("@Opiniones", table);
        parameter.SqlDbType = SqlDbType.Structured;
        parameter.TypeName = "dbo.TYPE_FACT_Opiniones";
        return await ReadWriteSummaryAsync(command, cancellationToken);
    }

    private static async Task<FactWriteSummary> WriteSatisfactionAsync(
        SqlConnection connection,
        IReadOnlyCollection<FactSatisfactionRow> rows,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(rows);
        if (rows.Count == 0)
            throw new ArgumentException("La colección de satisfacción no puede estar vacía.", nameof(rows));

        DataTable table = ToSatisfactionDataTable(rows);
        await using var command = new SqlCommand("dbo.SP_Cargar_FACT_Satisfaccion", connection)
        {
            CommandType = CommandType.StoredProcedure
        };
        SqlParameter parameter = command.Parameters.AddWithValue("@Satisfacciones", table);
        parameter.SqlDbType = SqlDbType.Structured;
        parameter.TypeName = "dbo.TYPE_FACT_Satisfaccion";
        return await ReadWriteSummaryAsync(command, cancellationToken);
    }

    private static DataTable ToOpinionDataTable(IReadOnlyCollection<FactOpinionRow> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        if (rows.Count == 0)
            throw new ArgumentException("La colección de opiniones no puede estar vacía.", nameof(rows));

        var table = new DataTable();
        table.Columns.Add("ID_Producto_dim", typeof(int));
        table.Columns.Add("ID_Cliente_dim", typeof(int)).AllowDBNull = true;
        table.Columns.Add("ID_Fecha", typeof(int));
        table.Columns.Add("ID_Fuente_dim", typeof(int));
        table.Columns.Add("ID_Clasificacion_dim", typeof(int));
        table.Columns.Add("ID_Origen", typeof(string));
        table.Columns.Add("Cantidad_Opinion", typeof(int));
        foreach (var row in rows)
        {
            table.Rows.Add(row.ProductId, row.ClientId.HasValue ? row.ClientId.Value : DBNull.Value,
                row.DateId, row.SourceId, row.ClassificationId, row.OriginId, row.OpinionCount);
        }
        return table;
    }

    private static DataTable ToSatisfactionDataTable(IReadOnlyCollection<FactSatisfactionRow> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        if (rows.Count == 0)
            throw new ArgumentException("La colección de satisfacción no puede estar vacía.", nameof(rows));

        var table = new DataTable();
        table.Columns.Add("ID_Producto_dim", typeof(int));
        table.Columns.Add("ID_Cliente_dim", typeof(int)).AllowDBNull = true;
        table.Columns.Add("ID_Fecha", typeof(int));
        table.Columns.Add("ID_Fuente_dim", typeof(int));
        table.Columns.Add("ID_Origen", typeof(string));
        table.Columns.Add("Puntaje_Normalizado", typeof(decimal));
        table.Columns.Add("Es_Satisfecho", typeof(bool));
        table.Columns.Add("Cantidad_Evaluacion", typeof(int));
        foreach (var row in rows)
        {
            table.Rows.Add(row.ProductId, row.ClientId.HasValue ? row.ClientId.Value : DBNull.Value,
                row.DateId, row.SourceId, row.OriginId, row.NormalizedScore,
                row.IsSatisfied, row.EvaluationCount);
        }
        return table;
    }

    private static async Task<FactWriteSummary> ReadWriteSummaryAsync(
        SqlCommand command,
        CancellationToken cancellationToken)
    {
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
            throw new InvalidOperationException("El procedimiento de Fact no devolvió un resumen.");
        return new FactWriteSummary(reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2), reader.GetInt64(3));
    }

    private static async Task<long> ReadCountAsync(
        SqlConnection connection,
        string table,
        CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand($"SELECT COUNT_BIG(*) FROM {table};", connection);
        return Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken));
    }

    private static async Task<(long Opinions, long Satisfaction)> ReadFinalTotalsAsync(
        SqlConnection connection,
        string warehouseDatabase,
        CancellationToken cancellationToken)
    {
        string query = $"SELECT (SELECT COUNT_BIG(*) FROM {warehouseDatabase}.dbo.FACT_Opiniones), " +
                       $"(SELECT COUNT_BIG(*) FROM {warehouseDatabase}.dbo.FACT_Satisfaccion);";
        await using var command = new SqlCommand(query, connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
            throw new InvalidOperationException("No fue posible obtener los conteos finales de las Facts.");
        return (reader.GetInt64(0), reader.GetInt64(1));
    }

    private static SourceType ParseSourceType(string value) => value switch
    {
        "ENCUESTA" => SourceType.Survey,
        "RESENA" => SourceType.Review,
        "SOCIAL" => SourceType.Social,
        _ => throw new InvalidDataException($"Tipo de origen no reconocido: {value}.")
    };

    private enum SourceType
    {
        Survey,
        Review,
        Social
    }

    private sealed record SourceFactRecord(
        SourceType SourceType,
        string OriginId,
        bool HasClientSource,
        int? ProductId,
        int? ClientId,
        int? DateId,
        int? SourceId,
        int? ClassificationId,
        string? SocialComment,
        short? Score);

    private sealed record FactWriteSummary(int Inserted, int Updated, int Unchanged, long FinalTotal);
}
