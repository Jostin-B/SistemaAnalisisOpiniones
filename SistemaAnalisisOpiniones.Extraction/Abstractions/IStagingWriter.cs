using SistemaAnalisisOpiniones.Extraction.Models;

namespace SistemaAnalisisOpiniones.Extraction.Abstractions;

public interface IStagingWriter
{
    Task<StagingWriteResult> WriteAsync<T>(
        string sourceName,
        IAsyncEnumerable<T> records,
        string outputFileName,
        CancellationToken cancellationToken = default);
}
