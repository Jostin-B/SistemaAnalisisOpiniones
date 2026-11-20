using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SistemaAnalisisOpiniones.Data.Models;
using SistemaAnalisisOpiniones.Extraction.Configuration;
using SistemaAnalisisOpiniones.Extraction.CsvModels;
using SistemaAnalisisOpiniones.Extraction.Services;
using SistemaAnalisisOpiniones.Load.CsvModels;
using SistemaAnalisisOpiniones.Load.Services;
using SistemaAnalisisOpiniones.Load.Validators;

namespace SistemaAnalisisOpiniones.Load.Processors;

internal sealed class SourceDuplicates
{
    private readonly Dictionary<string, string> values = new(StringComparer.OrdinalIgnoreCase);

    public void Seed<T>(IEnumerable<T> items, Func<T, string> key)
    {
        foreach (var item in items)
            values[key(item)] = JsonSerializer.Serialize(item);
    }

    public T? Check<T>(string key, T entity)
        where T : class
    {
        var json = JsonSerializer.Serialize(entity);
        if (values.TryGetValue(key, out var old))
        {
            if (old != json)
                throw new InvalidDataException("Identificador de origen repetido con datos diferentes.");
            return null;
        }

        values.Add(key, json);
        return entity;
    }
}

public sealed class EncuestaProcessor(
    IValidatedCsvReader reader,
    EtlReport report,
    BatchWriter writer,
    SistemaAnalisisOpinionesContext db,
    IOptions<CsvFilesOptions> files,
    IRecordValidator v) : CsvProcessor<EncuestaCsvRecord, Encuesta>(reader, report, writer)
{
    protected override string FileName => files.Value.Encuestas;

    private readonly SourceDuplicates duplicates = new();

    protected override async Task PrepareAsync(CancellationToken ct) =>
        duplicates.Seed(await db.Encuestas.AsNoTracking().ToListAsync(ct), x => x.IdEncuesta.ToString());

    protected override Encuesta? Transform(EncuestaCsvRecord r)
    {
        var classification = v.Text(r.Clasificacion, "Clasificación", 50);
        if (!new[]
        {
            "Positiva",
            "Negativa",
            "Neutra"
        }.Contains(classification, StringComparer.OrdinalIgnoreCase))
            throw new InvalidDataException("Clasificación no reconocida.");
        var e = new Encuesta
        {
            IdEncuesta = v.LongId(r.IdOpinion, "IdOpinion"),
            IdClienteOrigen = v.SourceId(r.IdCliente, true),
            IdProductoOrigen = v.SourceId(r.IdProducto, false),
            Fecha = v.Date(r.Fecha),
            Comentario = v.Text(r.Comentario, "Comentario"),
            ClasificacionOrigen = classification,
            PuntajeSatisfaccion = v.Score(r.Puntaje),
            FuenteOrigen = v.Text(r.Fuente, "Fuente", 100)
        };
        return duplicates.Check(e.IdEncuesta.ToString(), e);
    }
}

public sealed class ResenaWebProcessor(
    IValidatedCsvReader reader,
    EtlReport report,
    BatchWriter writer,
    SistemaAnalisisOpinionesContext db,
    IOptions<CsvFilesOptions> files,
    IRecordValidator v) : CsvProcessor<ResenaCsvRecord, ResenasWeb>(reader, report, writer)
{
    protected override string FileName => files.Value.ResenasWeb;

    private readonly SourceDuplicates duplicates = new();

    protected override async Task PrepareAsync(CancellationToken ct) =>
        duplicates.Seed(await db.ResenasWebs.AsNoTracking().ToListAsync(ct), x => x.IdReview);

    protected override ResenasWeb? Transform(ResenaCsvRecord r)
    {
        var e = new ResenasWeb
        {
            IdReview = v.Text(r.IdReview, "IdReview", 20),
            IdClienteOrigen = v.SourceId(r.IdCliente, true),
            IdProductoOrigen = v.SourceId(r.IdProducto, false),
            Fecha = v.Date(r.Fecha),
            Comentario = v.Text(r.Comentario, "Comentario"),
            Rating = v.Score(r.Rating)
        };
        return duplicates.Check(e.IdReview, e);
    }
}

public sealed class ComentarioSocialProcessor(
    IValidatedCsvReader reader,
    EtlReport report,
    BatchWriter writer,
    SistemaAnalisisOpinionesContext db,
    IOptions<CsvFilesOptions> files,
    IRecordValidator v) : CsvProcessor<SocialCsvRecord, ComentariosSociale>(reader, report, writer)
{
    protected override string FileName => files.Value.ComentariosSociales;

    private readonly SourceDuplicates duplicates = new();

    protected override async Task PrepareAsync(CancellationToken ct) =>
        duplicates.Seed(await db.ComentariosSociales.AsNoTracking().ToListAsync(ct), x => x.IdComment);

    protected override ComentariosSociale? Transform(SocialCsvRecord r)
    {
        var client = v.SourceId(r.IdCliente, true, true);
        var e = new ComentariosSociale
        {
            IdComment = v.Text(r.IdComment, "IdComment", 20),
            IdClienteOrigen = client.Length == 0 ? null! : client,
            IdProductoOrigen = v.SourceId(r.IdProducto, false),
            FuenteOrigen = v.Text(r.Fuente, "Fuente", 50),
            Fecha = v.Date(r.Fecha),
            Comentario = v.Text(r.Comentario, "Comentario")
        };
        return duplicates.Check(e.IdComment, e);
    }
}
