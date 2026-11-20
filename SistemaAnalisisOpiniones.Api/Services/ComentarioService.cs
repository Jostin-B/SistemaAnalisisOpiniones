using System.Data;
using System.Diagnostics;
using Microsoft.Data.SqlClient;
using SistemaAnalisisOpiniones.Api.Models;

namespace SistemaAnalisisOpiniones.Api.Services;

public sealed class ComentarioService(
    IConfiguration configuration,
    ILogger<ComentarioService> logger) : IComentarioService
{
    public async Task<IReadOnlyList<ComentarioDto>> GetAsync(CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        logger.LogInformation("Inicio de consulta de comentarios sociales.");

        try
        {
            var connectionString = configuration.GetConnectionString("SistemaAnalisisOpiniones")
                ?? throw new InvalidOperationException("Falta la conexión relacional configurada.");

            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);

            const string query = """
                SELECT
                    id_comment,
                    id_cliente_origen,
                    id_producto_origen,
                    fuente_origen,
                    fecha,
                    comentario
                FROM dbo.comentarios_sociales;
                """;

            await using var command = new SqlCommand(query, connection);
            await using SqlDataReader reader = await command.ExecuteReaderAsync(
                CommandBehavior.SequentialAccess, cancellationToken);

            var comments = new List<ComentarioDto>();
            while (await reader.ReadAsync(cancellationToken))
            {
                cancellationToken.ThrowIfCancellationRequested();
                comments.Add(new ComentarioDto
                {
                    IdComment = reader.GetString(0),
                    IdClienteOrigen = reader.IsDBNull(1) ? null : reader.GetString(1),
                    IdProductoOrigen = reader.GetString(2),
                    FuenteOrigen = reader.IsDBNull(3) ? null : reader.GetString(3),
                    Fecha = reader.GetDateTime(4),
                    Comentario = reader.GetString(5)
                });
            }

            stopwatch.Stop();
            logger.LogInformation(
                "Consulta completada: {Cantidad} comentarios; duración: {Milisegundos:F2} ms.",
                comments.Count, stopwatch.Elapsed.TotalMilliseconds);
            return comments;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            logger.LogInformation("Consulta cancelada tras {Milisegundos:F2} ms.", stopwatch.Elapsed.TotalMilliseconds);
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error al consultar comentarios tras {Milisegundos:F2} ms.",
                stopwatch.Elapsed.TotalMilliseconds);
            throw;
        }
    }
}
