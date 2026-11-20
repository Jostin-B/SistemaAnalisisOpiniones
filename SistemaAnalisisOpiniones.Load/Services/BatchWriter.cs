using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SistemaAnalisisOpiniones.Data.Models;
using SistemaAnalisisOpiniones.Load.Configuration;

namespace SistemaAnalisisOpiniones.Load.Services;

#pragma warning disable EF1002
public sealed class BatchWriter(
    SistemaAnalisisOpinionesContext db,
    IOptions<EtlOptions> options,
    EtlReport report)
{
    public async Task WriteAsync<T>(
        List<(long Row, T Entity)> records,
        FileResult result,
        CancellationToken ct,
        bool identity = false)
        where T : class
    {
        foreach (var batch in records.Chunk(Math.Clamp(options.Value.BatchSize, 1, 2000)))
        {
            try
            {
                await SaveAsync(batch.Select(x => x.Entity), identity, ct);
                result.Insertados += batch.Length;
            }
            catch (DbUpdateException)
            {
                foreach (var item in batch)
                {
                    try
                    {
                        await SaveAsync([item.Entity], identity, ct);
                        result.Insertados++;
                    }
                    catch (DbUpdateException ex)
                    {
                        result.Validos--;
                        report.Reject(result, item.Row, $"Restricción SQL: {ex.GetBaseException().Message}");
                    }
                }
            }
        }
    }

    private async Task SaveAsync<T>(IEnumerable<T> records, bool identity, CancellationToken ct)
        where T : class
    {
        var entityType = db.Model.FindEntityType(typeof(T))!;
        var table =
            $"[{(entityType.GetSchema() ?? "dbo").Replace("]", "]]")}].[{entityType.GetTableName()!.Replace("]", "]]")}]";
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        bool enabled = false;
        var list = records.ToList();
        var newCategories = list.OfType<Producto>().Select(x => x.IdCategoriaNavigation).Where(x => x.IdCategoria == 0)
            .Distinct()
            .ToList();
        var newTypes = list.OfType<FuenteDato>().Select(x => x.IdTipoFuenteNavigation).Where(x => x.IdTipoFuente == 0)
            .Distinct()
            .ToList();
        try
        {
            if (identity)
            {
                await db.Database.ExecuteSqlRawAsync($"SET IDENTITY_INSERT {table} ON", ct);
                enabled = true;
            }

            foreach (var record in list)
            {
                if (record is Producto p && p.IdCategoriaNavigation.IdCategoria > 0)
                    db.Entry(p.IdCategoriaNavigation).State = EntityState.Unchanged;
                if (record is FuenteDato f && f.IdTipoFuenteNavigation.IdTipoFuente > 0)
                    db.Entry(f.IdTipoFuenteNavigation).State = EntityState.Unchanged;
            }

            db.Set<T>().AddRange(list);
            await db.SaveChangesAsync(ct);
            if (enabled)
            {
                await db.Database.ExecuteSqlRawAsync($"SET IDENTITY_INSERT {table} OFF", ct);
                enabled = false;
            }

            await tx.CommitAsync(ct);
        }
        catch
        {
            await tx.RollbackAsync(CancellationToken.None);
            db.ChangeTracker.Clear();
            foreach (var category in newCategories)
            {
                category.IdCategoria = 0;
                category.Productos.Clear();
            }

            foreach (var type in newTypes)
            {
                type.IdTipoFuente = 0;
                type.FuenteDatos.Clear();
            }

            foreach (var product in list.OfType<Producto>())
                product.IdCategoria = product.IdCategoriaNavigation.IdCategoria;
            foreach (var source in list.OfType<FuenteDato>())
                source.IdTipoFuente = source.IdTipoFuenteNavigation.IdTipoFuente;
            foreach (var opinion in list.OfType<Opinione>())
                opinion.IdOpinion = 0;
            throw;
        }
        finally
        {
            db.ChangeTracker.Clear();
            if (enabled)
                await db.Database.ExecuteSqlRawAsync($"SET IDENTITY_INSERT {table} OFF", CancellationToken.None);
        }
    }
}
