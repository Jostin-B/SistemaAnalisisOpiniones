using System.Diagnostics;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using SistemaAnalisisOpiniones.Extraction.Abstractions;
using SistemaAnalisisOpiniones.Extraction.Models;

namespace SistemaAnalisisOpiniones.Extraction.Extractors;

public sealed class ApiExtractor(
    IHttpClientFactory clientFactory,
    ILogger<ApiExtractor> logger) : IExtractor<ComentarioExtractDto>
{
    public const string ClientName = "ComentariosApi";
    private const string Endpoint = "api/comentarios";

    public string SourceName => "API REST - Comentarios Sociales";

    public async IAsyncEnumerable<ComentarioExtractDto> ExtractAsync(
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        long count = 0;
        var completed = false;
        logger.LogInformation("Inicio de extracción: {Fuente}; endpoint: {Endpoint}", SourceName, Endpoint);

        try
        {
            List<ComentarioExtractDto> comments;
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                using var client = clientFactory.CreateClient(ClientName);
                using var response = await client.GetAsync(Endpoint, cancellationToken);
                response.EnsureSuccessStatusCode();
                comments = await response.Content.ReadFromJsonAsync<List<ComentarioExtractDto>>(
                    cancellationToken: cancellationToken)
                    ?? throw new JsonException("La API devolvió null en lugar de un array de comentarios.");

                if (comments.Any(comment => comment is null))
                    throw new JsonException("La API devolvió un elemento null en el array de comentarios.");
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                logger.LogInformation("Solicitud cancelada: {Endpoint}", Endpoint);
                throw;
            }
            catch (OperationCanceledException ex)
            {
                logger.LogError(ex, "Tiempo de espera agotado al consultar {Endpoint}", Endpoint);
                throw;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error al extraer desde {Endpoint}", Endpoint);
                throw;
            }

            foreach (var comment in comments)
            {
                cancellationToken.ThrowIfCancellationRequested();
                count++;
                yield return comment;
            }

            completed = true;
        }
        finally
        {
            stopwatch.Stop();
            logger.LogInformation(
                "Fin de extracción: {Fuente}; Completada: {Completada}; Registros: {Registros}; Duración: {Milisegundos:F2} ms",
                SourceName, completed, count, stopwatch.Elapsed.TotalMilliseconds);
        }
    }
}
