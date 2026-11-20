using System.Text.Json;
using Microsoft.Extensions.Options;
using SistemaAnalisisOpiniones.Load.Configuration;

namespace SistemaAnalisisOpiniones.Load.Services;

public sealed class FileResult(string file, bool consolidation = false)
{
    public string Archivo { get; } = file;
    public int Procesados { get; set; }
    public int Validos { get; set; }
    public int Insertados { get; set; }
    public int Rechazados { get; set; }
    public int Duplicados { get; set; }
    public string? Error { get; set; }
    public int NoConsolidados => consolidation ? Rechazados : 0;
}

public sealed record Rejection(string Archivo, long Fila, string Motivo);
public sealed class EtlReport(
    ILogger<EtlReport> logger,
    IOptions<EtlOptions> options,
    IHostEnvironment env)
{
    public List<FileResult> Files { get; } = [];
    public List<Rejection> Rejections { get; } = [];

    public FileResult Start(string file, bool consolidation = false)
    {
        var r = new FileResult(file, consolidation);
        Files.Add(r);
        return r;
    }

    public void Reject(FileResult r, long row, string reason)
    {
        r.Rechazados++;
        Rejections.Add(new(r.Archivo, row, reason));
        logger.LogWarning("Rechazado {Archivo}, fila {Fila}: {Motivo}", r.Archivo, row, reason);
    }

    public void Print(FileResult r) =>
        logger.LogInformation(
        "Archivo: {Archivo}; Procesados: {Procesados}; Válidos: {Validos}; Insertados: {Insertados}; Rechazados: {Rechazados}; Duplicados: {Duplicados}; Error: {Error}",
        r.Archivo,
        r.Procesados,
        r.Validos,
        r.Insertados,
        r.Rechazados,
        r.Duplicados,
        r.Error);

    public async Task SaveAsync(CancellationToken ct)
    {
        var totals = new
        {
            Procesados = Files.Sum(x => x.Procesados),
            Validos = Files.Sum(x => x.Validos),
            Insertados = Files.Sum(x => x.Insertados),
            Rechazados = Files.Sum(x => x.Rechazados),
            Duplicados = Files.Sum(x => x.Duplicados)
        };
        logger.LogInformation("Totales (CSV y consolidación): {Totales}", JsonSerializer.Serialize(totals));
        var dir = Path.Combine(env.ContentRootPath, options.Value.ReportDirectory);
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, $"etl-{DateTimeOffset.UtcNow:yyyyMMdd-HHmmss-fffffff}.json");
        await File.WriteAllTextAsync(
            path,
            JsonSerializer.Serialize(new { Files, Totales = totals, Rejections },
                new JsonSerializerOptions { WriteIndented = true }),
            ct);
        logger.LogInformation("Informe: {Path}", path);
    }
}
