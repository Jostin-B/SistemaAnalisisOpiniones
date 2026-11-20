using Microsoft.EntityFrameworkCore;
using SistemaAnalisisOpiniones.Data.Models;
using SistemaAnalisisOpiniones.Load.Processors;

namespace SistemaAnalisisOpiniones.Load.Services;

public interface IEtlOrchestrator
{
    Task RunAsync(CancellationToken ct);
}

public sealed class EtlOrchestrator(
    SistemaAnalisisOpinionesContext db,
    IEnumerable<ICsvProcessor> processors,
    IOpinionProcessor opinions,
    EtlReport report) : IEtlOrchestrator
{
    public async Task RunAsync(CancellationToken ct)
    {
        await db.Database.OpenConnectionAsync(ct);
        bool locked = false;
        try
        {
            await db.Database.ExecuteSqlRawAsync(
                "DECLARE @result int; EXEC @result=sys.sp_getapplock @Resource=N'SistemaAnalisisOpiniones.ETL', @LockMode='Exclusive', @LockOwner='Session', @LockTimeout=0; IF @result<0 THROW 51000, 'Ya existe un ETL en ejecución.', 1;",
                ct);
            locked = true;
            int index = 0;
            foreach (var processor in processors)
            {
                if (index++ == 3)
                    await EnsureClassificationsAsync(ct);
                await processor.RunAsync(ct);
            }

            await opinions.RunAsync(ct);
            if (report.Files.Any(x => x.Error != null))
                throw new InvalidOperationException(
                    "La carga no se completó: uno o más archivos presentan errores de lectura o estructura.");
            Environment.ExitCode = 0;
        }
        finally
        {
            try
            {
                await report.SaveAsync(CancellationToken.None);
            }
            finally
            {
                try
                {
                    if (locked)
                        await db.Database.ExecuteSqlRawAsync(
                            "EXEC sys.sp_releaseapplock @Resource=N'SistemaAnalisisOpiniones.ETL', @LockOwner='Session';",
                            CancellationToken.None);
                }
                finally
                {
                    await db.Database.CloseConnectionAsync();
                }
            }
        }
    }

    private async Task EnsureClassificationsAsync(CancellationToken ct)
    {
        var existing = (await db.Clasificacions.AsNoTracking().Select(x => x.NombreClasificacion).ToListAsync(ct))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        db.Clasificacions.AddRange(new[] { "Positiva", "Negativa", "Neutra" }.Where(x => !existing.Contains(x))
            .Select(x => new Clasificacion { NombreClasificacion = x }));
        await db.SaveChangesAsync(ct);
        db.ChangeTracker.Clear();
    }
}
