using SistemaAnalisisOpiniones.Extraction.Orchestration;
using SistemaAnalisisOpiniones.Load.Services;

namespace SistemaAnalisisOpiniones.Load;

public sealed class Worker(
    IServiceScopeFactory scopes,
    IHostApplicationLifetime lifetime,
    ILogger<Worker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var orchestrator = scope.ServiceProvider.GetRequiredService<ExtractionOrchestrator>();
            var result = await orchestrator.RunAsync(stoppingToken);

            foreach (var source in new[] { result.Csv, result.Database, result.Api })
            {
                logger.LogInformation(
                    "{Fuente}: éxito={Exito}; registros={Registros}; duración={Milisegundos:F2} ms; archivo={Archivo}",
                    source.SourceName,
                    source.Success,
                    source.Records,
                    source.Duration.TotalMilliseconds,
                    source.OutputPath ?? "(no publicado)");
            }

            logger.LogInformation(
                "TOTAL: {Total}; éxito={Exito}; duración global={Milisegundos:F2} ms.",
                result.TotalRecords,
                result.Success,
                result.Duration.TotalMilliseconds);
            Environment.ExitCode = result.Success ? 0 : 1;
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            logger.LogWarning("Extracción cancelada.");
            Environment.ExitCode = 130;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Extracción no completada.");
            Environment.ExitCode = 1;
        }
        finally
        {
            lifetime.StopApplication();
        }
    }
}

public sealed class LegacyEtlWorker(
    IServiceScopeFactory scopes,
    IHostApplicationLifetime lifetime,
    ILogger<LegacyEtlWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<IEtlOrchestrator>().RunAsync(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            logger.LogWarning("ETL heredado cancelado.");
            Environment.ExitCode = 130;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "ETL heredado no completado.");
            Environment.ExitCode = 1;
        }
        finally
        {
            lifetime.StopApplication();
        }
    }
}
