using SistemaAnalisisOpiniones.Extraction.Services;
using SistemaAnalisisOpiniones.Load.Services;

namespace SistemaAnalisisOpiniones.Load.Processors;

public interface ICsvProcessor
{
    Task RunAsync(CancellationToken ct);
}

public abstract class CsvProcessor<TRecord, TEntity>(
    IValidatedCsvReader reader,
    EtlReport report,
    BatchWriter writer) : ICsvProcessor where TEntity : class
{
    protected abstract string FileName { get; }
    protected virtual bool Identity => false;

    protected abstract Task PrepareAsync(CancellationToken ct);

    protected abstract TEntity? Transform(TRecord record);

    public async Task RunAsync(CancellationToken ct)
    {
        var result = report.Start(FileName);
        try
        {
            var rows = new List<(long Row, TRecord Record)>();
            await foreach (var item in reader.ReadAsync<TRecord>(FileName, ct))
            {
                result.Procesados++;
                if (item.Error is not null)
                    report.Reject(result, item.Row, item.Error);
                else
                    rows.Add((item.Row, item.Record!));
            }
            await PrepareAsync(ct);
            var entities = new List<(long, TEntity)>();
            foreach (var (row, record) in rows)
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    var entity = Transform(record);
                    result.Validos++;
                    if (entity is null)
                        result.Duplicados++;
                    else
                        entities.Add((row, entity));
                }
                catch (InvalidDataException ex)
                {
                    report.Reject(result, row, ex.Message);
                }
            }

            await writer.WriteAsync(entities, result, ct, Identity);
        }
        catch (Exception ex) when (ex is IOException or CsvHelper.CsvHelperException)
        {
            result.Error = ex is CsvHelper.CsvHelperException ? "Estructura CSV inválida." : ex.Message;
        }
        finally
        {
            report.Print(result);
        }
    }
}
