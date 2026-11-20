using System.Diagnostics;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SistemaAnalisisOpiniones.Extraction.Abstractions;
using SistemaAnalisisOpiniones.Extraction.Configuration;
using SistemaAnalisisOpiniones.Extraction.CsvModels;
using SistemaAnalisisOpiniones.Extraction.Models;
using SistemaAnalisisOpiniones.Extraction.Services;

namespace SistemaAnalisisOpiniones.Extraction.Extractors;

public sealed class CsvExtractor(
    IValidatedCsvReader reader,
    IOptions<CsvFilesOptions> options,
    ILogger<CsvExtractor> logger) : IExtractor<EncuestaExtractDto>
{
    public string SourceName => "CSV - Encuestas Internas";

    public async IAsyncEnumerable<EncuestaExtractDto> ExtractAsync(
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var file = options.Value.Encuestas;
        var stopwatch = Stopwatch.StartNew();
        long count = 0;
        long rejected = 0;
        var completed = false;
        logger.LogInformation("Inicio de extracción: {Fuente}; archivo: {Archivo}", SourceName, file);

        try
        {
            await foreach (var item in ReadRowsAsync(file, cancellationToken))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (item.Error is not null)
                {
                    rejected++;
                    logger.LogWarning("Fila rechazada en {Archivo}, fila {Fila}: {Motivo}",
                        file, item.Row, item.Error);
                    continue;
                }

                var record = item.Record!;
                var survey = new EncuestaExtractDto
                {
                    IdOpinion = record.IdOpinion,
                    IdCliente = record.IdCliente,
                    IdProducto = record.IdProducto,
                    Fecha = record.Fecha,
                    Comentario = record.Comentario,
                    Clasificacion = record.Clasificacion,
                    Puntaje = record.Puntaje,
                    Fuente = record.Fuente
                };

                count++;
                yield return survey;
            }

            completed = true;
        }
        finally
        {
            stopwatch.Stop();
            logger.LogInformation(
                "Fin de extracción: {Fuente}; Completada: {Completada}; Registros: {Registros}; Rechazados: {Rechazados}; Duración: {Milisegundos:F2} ms",
                SourceName, completed, count, rejected, stopwatch.Elapsed.TotalMilliseconds);
        }
    }

    private async IAsyncEnumerable<CsvReadResult<EncuestaCsvRecord>> ReadRowsAsync(
        string file,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await using var enumerator = reader.ReadAsync<EncuestaCsvRecord>(file, cancellationToken)
            .GetAsyncEnumerator(cancellationToken);

        while (true)
        {
            bool hasRow;
            try
            {
                hasRow = await enumerator.MoveNextAsync();
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                logger.LogInformation("Extracción CSV cancelada: {Archivo}", file);
                throw;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error al extraer encuestas de {Archivo}", file);
                throw;
            }

            if (!hasRow)
                yield break;

            yield return enumerator.Current;
        }
    }
}
