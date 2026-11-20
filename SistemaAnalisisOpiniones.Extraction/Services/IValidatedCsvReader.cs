namespace SistemaAnalisisOpiniones.Extraction.Services;

public interface IValidatedCsvReader
{
    IAsyncEnumerable<CsvReadResult<T>> ReadAsync<T>(
        string file,
        CancellationToken cancellationToken = default);
}
