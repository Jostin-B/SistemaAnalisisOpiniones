using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SistemaAnalisisOpiniones.Extraction.Abstractions;
using SistemaAnalisisOpiniones.Extraction.Configuration;
using SistemaAnalisisOpiniones.Extraction.Models;

namespace SistemaAnalisisOpiniones.Extraction.Orchestration;

public sealed class ExtractionOrchestrator(
    IExtractor<EncuestaExtractDto> csv,
    IExtractor<ResenaExtractDto> database,
    IExtractor<ComentarioExtractDto> api,
    IStagingWriter writer,
    IOptions<ExtractionStagingOptions> options,
    ILogger<ExtractionOrchestrator> logger)
{
    public async Task<ExtractionRunResult> RunAsync(CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        var stopwatch = Stopwatch.StartNew();
        logger.LogInformation("Inicio de extracción concurrente de CSV, BD y API.");

        var csvTask = RunSourceAsync(csv, settings.EncuestasFile, cancellationToken);
        var databaseTask = RunSourceAsync(database, settings.ResenasFile, cancellationToken);
        var apiTask = RunSourceAsync(api, settings.ComentariosFile, cancellationToken);

        var results = await Task.WhenAll(csvTask, databaseTask, apiTask);
        stopwatch.Stop();
        var result = new ExtractionRunResult(results[0], results[1], results[2], stopwatch.Elapsed);
        logger.LogInformation("Fin global; éxito: {Exito}; registros publicados: {Total}; duración: {Milisegundos:F2} ms",
            result.Success, result.TotalRecords, result.Duration.TotalMilliseconds);
        return result;
    }

    private async Task<StagingWriteResult> RunSourceAsync<T>(
        IExtractor<T> extractor,
        string outputFile,
        CancellationToken cancellationToken)
    {
        await Task.Yield();
        var stopwatch = Stopwatch.StartNew();
        try
        {
            return await writer.WriteAsync(extractor.SourceName,
                extractor.ExtractAsync(cancellationToken), outputFile, cancellationToken);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            logger.LogError(ex, "Fuente fallida: {Fuente}", extractor.SourceName);
            return new StagingWriteResult(extractor.SourceName, null, 0, stopwatch.Elapsed, ex);
        }
    }
}
