using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SistemaAnalisisOpiniones.Extraction.Abstractions;
using SistemaAnalisisOpiniones.Extraction.Configuration;
using SistemaAnalisisOpiniones.Extraction.Models;

namespace SistemaAnalisisOpiniones.Extraction.Staging;

public sealed class JsonStagingWriter(
    IOptions<ExtractionStagingOptions> options,
    IHostEnvironment environment,
    ILogger<JsonStagingWriter> logger) : IStagingWriter
{
    public async Task<StagingWriteResult> WriteAsync<T>(
        string sourceName,
        IAsyncEnumerable<T> records,
        string outputFileName,
        CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        string? temporaryPath = null;
        long count = 0;
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(outputFileName)
                || outputFileName != Path.GetFileName(outputFileName)
                || outputFileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
                || outputFileName is "." or "..")
                throw new ArgumentException("El archivo staging debe ser un nombre simple válido.", nameof(outputFileName));

            var directory = Path.GetFullPath(Path.Combine(environment.ContentRootPath, options.Value.BasePath));
            Directory.CreateDirectory(directory);
            var outputPath = Path.Combine(directory, outputFileName);
            temporaryPath = Path.Combine(directory, $".{outputFileName}.{Guid.NewGuid():N}.tmp");
            logger.LogInformation("Inicio staging: {Fuente}; UTC: {Inicio:O}; destino: {Ruta}",
                sourceName, DateTimeOffset.UtcNow, outputPath);

            await using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write,
                FileShare.None, 65536, FileOptions.Asynchronous | FileOptions.SequentialScan))
            await using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
            {
                await foreach (var record in records.WithCancellation(cancellationToken))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var json = JsonSerializer.Serialize(record);
                    await writer.WriteLineAsync(json.AsMemory(), cancellationToken);
                    count++;
                }

                await writer.FlushAsync(cancellationToken);
            }

            cancellationToken.ThrowIfCancellationRequested();
            File.Move(temporaryPath, outputPath, overwrite: true);
            temporaryPath = null;
            stopwatch.Stop();
            logger.LogInformation("Fin staging: {Fuente}; registros: {Registros}; duración: {Milisegundos:F2} ms; ruta: {Ruta}",
                sourceName, count, stopwatch.Elapsed.TotalMilliseconds, outputPath);
            return new StagingWriteResult(sourceName, outputPath, count, stopwatch.Elapsed);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Staging fallido: {Fuente}; filas provisionales: {Registros}. No se reemplazó el archivo final.",
                sourceName, count);
            throw;
        }
        finally
        {
            if (temporaryPath is not null)
            {
                try
                {
                    File.Delete(temporaryPath);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    logger.LogWarning(ex, "No se pudo eliminar el provisional {Ruta}", temporaryPath);
                }
            }
        }
    }
}
