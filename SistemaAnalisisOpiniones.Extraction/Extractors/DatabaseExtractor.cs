using System.Data;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SistemaAnalisisOpiniones.Extraction.Abstractions;
using SistemaAnalisisOpiniones.Extraction.Configuration;
using SistemaAnalisisOpiniones.Extraction.Models;

namespace SistemaAnalisisOpiniones.Extraction.Extractors;

public sealed class DatabaseExtractor(
    IOptions<DatabaseExtractionOptions> options,
    ILogger<DatabaseExtractor> logger) : IExtractor<ResenaExtractDto>
{
    public string SourceName => "Base de Datos Relacional - Reseñas Web";

    public async IAsyncEnumerable<ResenaExtractDto> ExtractAsync(
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        long count = 0;
        var completed = false;
        logger.LogInformation("Inicio de extracción: {Fuente}", SourceName);

        try
        {
            await using var enumerator = ReadRowsAsync(cancellationToken).GetAsyncEnumerator(cancellationToken);
            while (true)
            {
                bool hasRow;
                try
                {
                    hasRow = await enumerator.MoveNextAsync();
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    logger.LogInformation("Extracción cancelada: {Fuente}", SourceName);
                    throw;
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Error de extracción: {Fuente}", SourceName);
                    throw;
                }

                if (!hasRow)
                {
                    completed = true;
                    break;
                }

                count++;
                yield return enumerator.Current;
            }
        }
        finally
        {
            stopwatch.Stop();
            logger.LogInformation(
                "Fin de extracción: {Fuente}; Completada: {Completada}; Registros: {Registros}; Duración: {Milisegundos:F2} ms",
                SourceName, completed, count, stopwatch.Elapsed.TotalMilliseconds);
        }
    }

    private async IAsyncEnumerable<ResenaExtractDto> ReadRowsAsync(
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await using var connection = new SqlConnection(options.Value.ConnectionString);
        await connection.OpenAsync(cancellationToken);

        const string query = """
            SELECT
                id_review,
                id_cliente_origen,
                id_producto_origen,
                fecha,
                comentario,
                rating
            FROM dbo.resenas_web;
            """;

        await using var command = new SqlCommand(query, connection);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(
            CommandBehavior.SequentialAccess, cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return new ResenaExtractDto
            {
                IdReview = reader.GetString(0),
                IdClienteOrigen = reader.IsDBNull(1) ? null : reader.GetString(1),
                IdProductoOrigen = reader.IsDBNull(2) ? null : reader.GetString(2),
                Fecha = reader.GetDateTime(3),
                Comentario = reader.GetString(4),
                Rating = reader.IsDBNull(5) ? null : reader.GetInt16(5)
            };
        }
    }
}
