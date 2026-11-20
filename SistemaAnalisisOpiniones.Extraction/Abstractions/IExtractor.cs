namespace SistemaAnalisisOpiniones.Extraction.Abstractions;

public interface IExtractor<T>
{
    string SourceName { get; }

    IAsyncEnumerable<T> ExtractAsync(CancellationToken cancellationToken = default);
}
