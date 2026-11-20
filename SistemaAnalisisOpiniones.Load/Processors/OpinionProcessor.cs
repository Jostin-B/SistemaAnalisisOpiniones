using Microsoft.EntityFrameworkCore;
using SistemaAnalisisOpiniones.Data.Models;
using SistemaAnalisisOpiniones.Load.Services;

namespace SistemaAnalisisOpiniones.Load.Processors;

public interface IOpinionProcessor
{
    Task RunAsync(CancellationToken ct);
}

public sealed class OpinionProcessor(
    SistemaAnalisisOpinionesContext db,
    EtlReport report,
    BatchWriter writer,
    OpinionNormalization normalizer,
    IKeywordClassifier classifier) : IOpinionProcessor
{
    public async Task RunAsync(CancellationToken ct)
    {
        var clients = (await db.Clientes.AsNoTracking().Select(x => x.IdCliente).ToListAsync(ct)).ToHashSet();
        var products = (await db.Productos.AsNoTracking().Select(x => x.IdProducto).ToListAsync(ct)).ToHashSet();
        var sourceTypes = (await db.FuenteDatos.AsNoTracking().Select(
            x => new { x.IdFuente, x.IdTipoFuenteNavigation.NombreTipoFuente })
            .ToListAsync(ct)).ToDictionary(x => x.IdFuente, x => x.NombreTipoFuente, StringComparer.OrdinalIgnoreCase);
        var sources = sourceTypes.Keys.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var classes = (await db.Clasificacions.AsNoTracking().ToListAsync(ct)).ToDictionary(
            x => x.NombreClasificacion, StringComparer.OrdinalIgnoreCase);
        var existing = await db.Opiniones.AsNoTracking().Select(x => new { x.IdEncuesta, x.IdReview, x.IdComment })
            .ToListAsync(ct);
        var surveyKeys = existing.Where(x => x.IdEncuesta != null).Select(x => x.IdEncuesta!.Value).ToHashSet();
        var webKeys = existing.Where(x => x.IdReview != null).Select(x => x.IdReview).ToHashSet(
            StringComparer.OrdinalIgnoreCase);
        var socialKeys = existing.Where(x => x.IdComment != null).Select(x => x.IdComment).ToHashSet(
            StringComparer.OrdinalIgnoreCase);
        var records = new List<(
            string Kind,
            string Key,
            string? Client,
            string Product,
            string Source,
            string Classification,
            DateOnly Date,
            string Comment,
            short? Score,
            long? Survey,
            string? Review,
            string? Social)>();

        records.AddRange((await db.Encuestas.AsNoTracking().ToListAsync(ct)).Select(x => (
            "Encuestas",
            x.IdEncuesta.ToString(),
            (string?)x.IdClienteOrigen,
            x.IdProductoOrigen,
            x.FuenteOrigen,
            x.ClasificacionOrigen,
            x.Fecha,
            x.Comentario,
            x.PuntajeSatisfaccion,
            (long?)x.IdEncuesta,
            (string?)null,
            (string?)null)));

        records.AddRange((await db.ResenasWebs.AsNoTracking().ToListAsync(ct)).Select(x => (
            "Reseñas",
            x.IdReview,
            (string?)x.IdClienteOrigen,
            x.IdProductoOrigen,
            "Web",
            x.Rating is >= 4 and <= 5
                ? "Positiva"
                : x.Rating == 3 ? "Neutra" : x.Rating is >= 1 and <= 2 ? "Negativa" : "",
            x.Fecha,
            x.Comentario,
            x.Rating,
            (long?)null,
            (string?)x.IdReview,
            (string?)null)));

        records.AddRange((await db.ComentariosSociales.AsNoTracking().ToListAsync(ct)).Select(x => (
            "Sociales",
            x.IdComment,
            (string?)x.IdClienteOrigen,
            x.IdProductoOrigen,
            x.FuenteOrigen,
            classifier.Classify(x.Comentario),
            x.Fecha,
            x.Comentario,
            (short?)null,
            (long?)null,
            (string?)null,
            (string?)x.IdComment)));

        foreach (var group in records.GroupBy(x => x.Kind))
        {
            var result = report.Start($"Opiniones/{group.Key}", true);
            var batch = new List<(long, Opinione)>();
            foreach (var r in group)
            {
                ct.ThrowIfCancellationRequested();
                result.Procesados++;
                if ((r.Survey.HasValue && surveyKeys.Contains(r.Survey.Value))
                    || (r.Review != null && webKeys.Contains(r.Review))
                    || (r.Social != null && socialKeys.Contains(r.Social)))
                {
                    result.Validos++;
                    result.Duplicados++;
                    continue;
                }

                var errors = new List<string>();
                int? client = null, product = null;
                string? source = null;
                try
                {
                    client = normalizer.Identifier(r.Client, clients, true, r.Social != null);
                }
                catch (InvalidDataException ex)
                {
                    errors.Add(ex.Message);
                }

                try
                {
                    product = normalizer.Identifier(r.Product, products, false);
                }
                catch (InvalidDataException ex)
                {
                    errors.Add(ex.Message);
                }

                try
                {
                    source = normalizer.Source(r.Source, sources, sourceTypes);
                }
                catch (InvalidDataException ex)
                {
                    errors.Add(ex.Message);
                }

                if (!classes.TryGetValue(r.Classification, out var classification))
                    errors.Add("Clasificación inválida.");
                if (errors.Count > 0)
                {
                    report.Reject(result, result.Procesados, $"Origen {r.Key}: {string.Join("; ", errors)}");
                    continue;
                }

                result.Validos++;
                batch.Add((result.Procesados, new Opinione
                {
                    IdCliente = client,
                    IdProducto = product!.Value,
                    IdFuente = source!,
                    IdClasificacion = classification!.IdClasificacion,
                    IdEncuesta = r.Survey,
                    IdReview = r.Review!,
                    IdComment = r.Social!,
                    Fecha = r.Date,
                    Comentario = r.Comment,
                    PuntajeSatisfaccion = r.Score
                }));
            }

            await writer.WriteAsync(batch, result, ct);
            report.Print(result);
        }
    }
}
